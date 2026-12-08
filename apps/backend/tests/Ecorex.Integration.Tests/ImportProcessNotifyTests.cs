extern alias superadmin;
using Ecorex.Application.Analisis;
using Ecorex.Application.Common;
using Ecorex.Application.DataContainers;
using Ecorex.Application.Notifications;
using Ecorex.Application.Workflows;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Ecorex.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using superadmin::Ecorex.SuperAdmin.Agents;

namespace Ecorex.Integration.Tests;

/// <summary>
/// ADR-0226 en matriz dual PostgreSQL / SQL Server: "Avisar al terminar" de una programacion de importacion.
/// - Corrida ok con "solo si termino bien" -> UN aviso; repetir no manda otro (idempotente por NotifiedAt) y el
///   resultado queda anotado en el detalle de la corrida.
/// - "Solo si hay cambios" con 0 insertadas y 0 actualizadas -> ningun aviso.
/// - El cierre de la bitacora (ImportRunLog.CloseAsync) dispara el aviso.
/// - Aislamiento: el servicio de otro tenant no ve ni avisa la corrida.
/// - {libro.enlace}: el enlace publico generado se guarda cifrado y el aviso lo pone vigente.
/// - Flujo programado: la corrida simple avisa; un tramo de una secuencia en curso no.
/// </summary>
public abstract class ImportProcessNotifyTestsBase
{
    private readonly TenantIsolationDbFixture _fixture;

    protected ImportProcessNotifyTestsBase(TenantIsolationDbFixture fixture) => _fixture = fixture;

    private static ImportNotifyConfig Grupo(ImportNotifyCuando cuando, Guid? libroId = null, string? mensaje = null) => new()
    {
        Cuando = cuando,
        Canal = NotifyChannel.WhatsAppGrupo,
        LineaId = Guid.CreateVersion7(),
        GrupoJid = "120363000000000000@g.us",
        Mensaje = mensaje ?? "{proceso.nombre} {corrida.resultado}: +{corrida.insertadas} ~{corrida.actualizadas}",
        LibroId = libroId
    };

    [Fact]
    public async Task CorridaOk_SoloOk_UnAviso_EsIdempotente_YQuedaEnElDetalle()
    {
        var t = await SeedTenantAsync("Aviso OK");
        var proc = await SeedProcessAsync(t, Grupo(ImportNotifyCuando.SoloOk));
        var run = await SeedRunAsync(t, proc, ImportRunResult.Ok, 5, 2);
        var sender = new FakeSender();
        var svc = NewService(t, sender);

        var r = await svc.NotifyImportRunAsync(run);
        Assert.NotNull(r);
        Assert.True(r!.Ok, r.Detalle);
        var msg = Assert.Single(sender.Grupos);
        Assert.Equal("Cargue diario exitosa: +5 ~2", msg);

        Assert.Null(await svc.NotifyImportRunAsync(run)); // segundo cierre / reintento: no repite
        Assert.Single(sender.Grupos);

        await using var ctx = _fixture.CreateContext(t);
        var saved = await ctx.ImportRuns.AsNoTracking().SingleAsync(x => x.Id == run);
        Assert.NotNull(saved.NotifiedAt);
        Assert.Contains("Aviso:", saved.Detail);
        Assert.Equal(ImportRunResult.Ok, saved.Result);
    }

    [Fact]
    public async Task SoloConCambios_SinCambios_NoAvisa()
    {
        var t = await SeedTenantAsync("Aviso sin cambios");
        var proc = await SeedProcessAsync(t, Grupo(ImportNotifyCuando.SoloConCambios));
        var run = await SeedRunAsync(t, proc, ImportRunResult.Ok, 0, 0);
        var sender = new FakeSender();

        Assert.Null(await NewService(t, sender).NotifyImportRunAsync(run));
        Assert.Empty(sender.Grupos);

        await using var ctx = _fixture.CreateContext(t);
        Assert.Null((await ctx.ImportRuns.AsNoTracking().SingleAsync(x => x.Id == run)).NotifiedAt);
    }

    [Fact]
    public async Task CierreDeLaBitacora_DisparaElAviso_YFalloSoloSiFallo()
    {
        var t = await SeedTenantAsync("Aviso cierre");
        var procOk = await SeedProcessAsync(t, Grupo(ImportNotifyCuando.SoloOk, mensaje: "ok {corrida.total}"));
        var procFallo = await SeedProcessAsync(t, Grupo(ImportNotifyCuando.SoloFallo, mensaje: "fallo {corrida.detalle}"));
        var sender = new FakeSender();
        var svc = NewService(t, sender);

        await using (var ctx = _fixture.CreateContext(t))
        {
            var log = new ImportRunLog(ctx, NullLogger<ImportRunLog>.Instance, svc);
            await log.OpenAsync(procOk, ImportRunTrigger.Scheduled, DateTimeOffset.UtcNow, "corr-ok");
            await log.OpenAsync(procFallo, ImportRunTrigger.Scheduled, DateTimeOffset.UtcNow, "corr-fallo");
            await log.CloseAsync("corr-ok", true, 3, 4, 0, "listo");
            await log.CloseAsync("corr-fallo", false, 0, 0, 0, "timeout del agente");
            await log.CloseAsync("corr-ok", true, 3, 4, 0, "listo"); // respuesta tardia duplicada
        }

        Assert.Equal(new[] { "ok 7", "fallo timeout del agente" }, sender.Grupos);
    }

    [Fact]
    public async Task OtroTenant_NoVeNiAvisaLaCorrida()
    {
        var a = await SeedTenantAsync("Aviso A");
        var b = await SeedTenantAsync("Aviso B");
        var proc = await SeedProcessAsync(a, Grupo(ImportNotifyCuando.Siempre));
        var run = await SeedRunAsync(a, proc, ImportRunResult.Ok, 1, 0);
        var sender = new FakeSender();

        var svcB = NewService(b, sender);
        Assert.Null(await svcB.NotifyImportRunAsync(run));
        Assert.Null(await svcB.GetAsync(proc));
        Assert.Equal("La programacion no existe.", await svcB.SaveAsync(proc, Grupo(ImportNotifyCuando.Siempre)));
        Assert.Empty(sender.Grupos);

        await using var ctx = _fixture.CreateContext(a);
        Assert.Null((await ctx.ImportRuns.AsNoTracking().SingleAsync(x => x.Id == run)).NotifiedAt);
    }

    [Fact]
    public async Task LibroEnlace_SeGuardaCifrado_YElAvisoLoPoneVigente()
    {
        var t = await SeedTenantAsync("Aviso libro");
        Guid libroId;
        await using (var ctx = _fixture.CreateContext(t))
        {
            var libro = new AnalisisLibro { TenantId = t, Nombre = "Ventas AGRO" };
            ctx.AnalisisLibros.Add(libro);
            await ctx.SaveChangesAsync();
            libroId = libro.Id;
        }

        var protector = new MarkProtector();
        var compartir = new AnalisisCompartirService(Factory(t), null, protector);
        var enlace = await compartir.GenerarEnlaceAsync(libroId, null, new AnalisisActor(null, true));
        Assert.True(enlace.Ok, enlace.Error);

        await using (var ctx = _fixture.CreateContext(t))
        {
            var tok = await ctx.AnalisisLibroTokens.AsNoTracking().SingleAsync(x => x.LibroId == libroId && x.RevokedAt == null);
            Assert.Equal("enc:" + enlace.Token, tok.TokenProtected); // nunca en claro
        }

        var proc = await SeedProcessAsync(t, Grupo(ImportNotifyCuando.SoloOk, libroId, "{libro.nombre}: {libro.enlace}"));
        var run = await SeedRunAsync(t, proc, ImportRunResult.Ok, 1, 0);
        var sender = new FakeSender();
        var r = await NewService(t, sender, protector).NotifyImportRunAsync(run);
        Assert.True(r!.Ok, r.Detalle);
        Assert.Equal($"Ventas AGRO: https://app.test/a/{enlace.Token}", Assert.Single(sender.Grupos));

        // Rotar revoca el anterior: la prueba usa el enlace NUEVO.
        var nuevo = await compartir.GenerarEnlaceAsync(libroId, null, new AnalisisActor(null, true));
        var prueba = await NewService(t, sender, protector).SendTestAsync(proc, Grupo(ImportNotifyCuando.SoloOk, libroId, "{libro.enlace}"));
        Assert.True(prueba.Ok, prueba.Detalle);
        Assert.Equal($"https://app.test/a/{nuevo.Token}", sender.Grupos[^1]);
    }

    [Fact]
    public async Task FlujoProgramado_CorridaSimpleAvisa_TramoDeSecuenciaNo()
    {
        var t = await SeedTenantAsync("Aviso flujo");
        Guid flowId, procId;
        await using (var ctx = _fixture.CreateContext(t))
        {
            var model = new DataModel { TenantId = t, Name = "DIAN " + Guid.NewGuid().ToString("N")[..6] };
            ctx.DataModels.Add(model);
            var flow = new ScrapeFlow { TenantId = t, Name = "Dron DIAN", StartUrl = "https://example.test" };
            ctx.ScrapeFlows.Add(flow);
            var proc = new ImportProcess
            {
                TenantId = t,
                ModelId = model.Id,
                FlowId = flow.Id,
                Name = "DIAN diario",
                NotifyJson = ImportNotifyRules.Serialize(Grupo(ImportNotifyCuando.SoloOk, mensaje: "{proceso.nombre} {corrida.insertadas}"))
            };
            ctx.ImportProcesses.Add(proc);
            await ctx.SaveChangesAsync();
            flowId = flow.Id;
            procId = proc.Id;
        }

        var tramo = await SeedFlowRunAsync(t, flowId, ImportRunTrigger.Scheduled, 4);
        var manual = await SeedFlowRunAsync(t, flowId, ImportRunTrigger.Manual, 9);
        var simple = await SeedFlowRunAsync(t, flowId, ImportRunTrigger.Scheduled, 6);
        var sender = new FakeSender();
        var svc = NewService(t, sender);

        Assert.Null(await svc.NotifyFlowRunAsync(tramo, secuenciaEnCurso: true));
        Assert.Null(await svc.NotifyFlowRunAsync(manual, secuenciaEnCurso: false));
        var r = await svc.NotifyFlowRunAsync(simple, secuenciaEnCurso: false);
        Assert.True(r!.Ok, r.Detalle);
        Assert.Equal("DIAN diario 6", Assert.Single(sender.Grupos));
        Assert.Null(await svc.NotifyFlowRunAsync(simple, secuenciaEnCurso: false));
        Assert.Single(sender.Grupos);
        Assert.NotEqual(Guid.Empty, procId);
    }

    // ---------------------------------------------------------------------------------------------------------

    private ApplicationDbContextFactory Factory(Guid tenantId) => new(() => _fixture.CreateContext(tenantId));

    private ImportProcessNotifyService NewService(Guid tenantId, FakeSender sender, ISecretProtector? protector = null)
        => new(Factory(tenantId), sender, new FakeLinks(), protector);

    private async Task<Guid> SeedTenantAsync(string name)
    {
        var tenantId = Guid.CreateVersion7();
        await using var ctx = _fixture.CreateContext(tenantId: null);
        ctx.Tenants.Add(new Tenant { Id = tenantId, Name = name, TimeZoneId = "America/Bogota" });
        await ctx.SaveChangesAsync();
        return tenantId;
    }

    private async Task<Guid> SeedProcessAsync(Guid tenantId, ImportNotifyConfig cfg)
    {
        await using var ctx = _fixture.CreateContext(tenantId);
        var model = new DataModel { TenantId = tenantId, Name = "Ventas " + Guid.NewGuid().ToString("N")[..6] };
        ctx.DataModels.Add(model);
        var process = new ImportProcess
        {
            TenantId = tenantId,
            ModelId = model.Id,
            Name = "Cargue diario",
            NotifyJson = ImportNotifyRules.Serialize(cfg)
        };
        ctx.ImportProcesses.Add(process);
        await ctx.SaveChangesAsync();
        return process.Id;
    }

    private async Task<Guid> SeedRunAsync(Guid tenantId, Guid processId, ImportRunResult result, int ins, int upd)
    {
        await using var ctx = _fixture.CreateContext(tenantId);
        var now = DateTimeOffset.UtcNow;
        var run = new ImportRun
        {
            TenantId = tenantId,
            ProcessId = processId,
            FiredAt = now.AddMinutes(-3),
            FinishedAt = now,
            Trigger = ImportRunTrigger.Scheduled,
            Result = result,
            Inserted = ins,
            Updated = upd,
            CorrelationId = "c" + Guid.NewGuid().ToString("N")[..10],
            Detail = "listo"
        };
        ctx.ImportRuns.Add(run);
        await ctx.SaveChangesAsync();
        return run.Id;
    }

    private async Task<Guid> SeedFlowRunAsync(Guid tenantId, Guid flowId, ImportRunTrigger trigger, int ins)
    {
        await using var ctx = _fixture.CreateContext(tenantId);
        var now = DateTimeOffset.UtcNow;
        var run = new ScrapeFlowRun
        {
            TenantId = tenantId,
            FlowId = flowId,
            FiredAt = now.AddMinutes(-1),
            FinishedAt = now,
            Trigger = trigger,
            Result = ImportRunResult.Ok,
            Inserted = ins,
            StepCount = 3,
            CorrelationId = "n" + Guid.NewGuid().ToString("N")[..10]
        };
        ctx.ScrapeFlowRuns.Add(run);
        await ctx.SaveChangesAsync();
        return run.Id;
    }

    /// <summary>Cifrado de mentira pero distinguible: prueba que se guarda el valor PROTEGIDO, no el claro.</summary>
    private sealed class MarkProtector : ISecretProtector
    {
        public string Protect(string plaintext) => "enc:" + plaintext;

        public string Unprotect(string ciphertext) => ciphertext.StartsWith("enc:", StringComparison.Ordinal) ? ciphertext[4..] : throw new InvalidOperationException();
    }

    private sealed class FakeLinks : INotifyLinkBuilder
    {
        public string? BuildTaskLink(Guid taskId) => null;

        public string? BuildDecisionLink(string token) => null;

        public string? BuildSignatureLink(string token) => null;

        public string? ToAbsoluteUrl(string? pathOrUrl) => pathOrUrl is null ? null : "https://app.test" + pathOrUrl;
    }

    /// <summary>Doble del despachador de canales: registra los textos a grupos y no envia nada.</summary>
    private sealed class FakeSender : INotificationChannelSender
    {
        public List<string> Grupos { get; } = new();

        public Task<bool> SendEmailAsync(string toEmail, string subject, string htmlBody, CancellationToken cancellationToken = default)
            => Task.FromResult(true);

        public Task<WhatsAppSendOutcome> SendWhatsAppTemplateAsync(Guid lineId, string phone, string templateName, string? language,
            IReadOnlyDictionary<string, string> tokens, Guid actorUserId, string? attachmentBase64 = null, string? attachmentMime = null,
            string? attachmentFileName = null, string? headerMediaTypeOverride = null, string? headerMediaUrlOverride = null,
            string? headerMediaFileNameOverride = null, IReadOnlyDictionary<string, string>? decisionLinksByButtonLabel = null,
            CancellationToken cancellationToken = default)
            => Task.FromResult(new WhatsAppSendOutcome(true, null));

        public Task<bool> SendWhatsAppGroupAsync(Guid lineId, string groupJid, string text, Guid actorUserId, CancellationToken cancellationToken = default)
        {
            lock (Grupos) { Grupos.Add(text); }
            return Task.FromResult(true);
        }

        public Task<bool> SendWhatsAppDocumentAsync(Guid lineId, string phone, string base64, string? mimeType, string? fileName,
            string? caption, Guid actorUserId, CancellationToken cancellationToken = default)
            => Task.FromResult(true);

        public Task<bool> SendTelegramAsync(string chatId, string text, CancellationToken cancellationToken = default)
            => Task.FromResult(true);
    }
}

public sealed class ImportProcessNotifyTests_Postgres
    : ImportProcessNotifyTestsBase, IClassFixture<PostgresTenantIsolationFixture>
{
    public ImportProcessNotifyTests_Postgres(PostgresTenantIsolationFixture fixture) : base(fixture)
    {
    }
}

public sealed class ImportProcessNotifyTests_SqlServer
    : ImportProcessNotifyTestsBase, IClassFixture<SqlServerTenantIsolationFixture>
{
    public ImportProcessNotifyTests_SqlServer(SqlServerTenantIsolationFixture fixture) : base(fixture)
    {
    }
}
