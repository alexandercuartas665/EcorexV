using Ecorex.Application.Common;
using Ecorex.Application.Integraciones.Maqueta;
using Ecorex.Application.Mcp;
using Ecorex.Application.Notifications;
using Ecorex.Application.Tenancy;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Ecorex.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Integration.Tests;

/// <summary>
/// Sugerencias de los visitantes de un enlace de maqueta (ADR-0261) sobre PostgreSQL: limpieza del contenido externo,
/// aislamiento entre enlaces y empresas, aviso, y paso a tarjeta. La creacion de la tarjeta en si la cubre
/// MaquetaSolicitudesTests; aqui se comprueba lo que se le entrega.
/// </summary>
public sealed class MockupSuggestionsTests_Postgres : IClassFixture<PostgresTenantIsolationFixture>
{
    private static readonly byte[] Png = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3 };

    private readonly TenantIsolationDbFixture _fixture;
    private readonly MockupProjectsTestsBase.MemoryFileStorage _files = new();
    private readonly FakeRequests _requests = new();

    public MockupSuggestionsTests_Postgres(PostgresTenantIsolationFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task Enviar_LimpiaElContenido_GuardaCaptura_YAvisaUnaSolaVez()
    {
        var s = await SeedAsync();
        await using var ctx = _fixture.CreateContext(s.TenantId);
        var svc = Build(ctx, s.TenantId);

        var sent = await svc.SubmitAsync(s.LinkId, new MockupSuggestionInput("  Ana\n Perez ", " Mover el boton\r\na la derecha\u0000 ", "manuales/a.html",
            "Admision", "#guardar", "button", "Guardar", "390x844", Png));
        Assert.True(sent.IsOk, sent.Error);
        Assert.Equal(("Ana Perez", "Mover el boton\na la derecha", "pendiente"), (sent.Value!.Author, sent.Value.Text, sent.Value.State));

        var row = Assert.Single(await svc.ListAsync(s.ProjectId, true));
        Assert.Equal(("manuales/a.html", "#guardar", 3), (row.File, row.Selector, row.VersionNumber!.Value));
        var stored = await _files.ReadAsync(Guid.Parse(row.CaptureUrl!["/archivo/".Length..]));
        Assert.Equal("image/png", stored!.ContentType);
        Assert.Empty(await svc.ListAsync(s.ProjectId, false));

        // Segunda sugerencia: la campana sigue con UN aviso mientras no se lea.
        Assert.True((await svc.SubmitAsync(s.LinkId, Input("otra"))).IsOk);
        var notice = await ctx.Notifications.AsNoTracking().SingleAsync();
        Assert.Equal((s.UserId, "/maqueta/demo?panel=sugerencias"), (notice.RecipientTenantUserId, notice.LinkRoute));
        Assert.Equal(2, (await svc.CountPendingAsync(true))[s.ProjectId]);
        Assert.Empty(await svc.CountPendingAsync(false));
    }

    [Fact]
    public async Task Enviar_RechazaVacios_YDescartaLoPeligroso()
    {
        var s = await SeedAsync();
        await using var ctx = _fixture.CreateContext(s.TenantId);
        var svc = Build(ctx, s.TenantId);

        Assert.Equal(TaskCoreStatus.Invalid, (await svc.SubmitAsync(s.LinkId, Input(" "))).Status);
        Assert.Equal(TaskCoreStatus.Invalid, (await svc.SubmitAsync(s.LinkId, Input("x") with { Author = "\n" })).Status);
        Assert.Equal(TaskCoreStatus.Invalid, (await svc.SubmitAsync(s.LinkId, Input(new string('x', MockupSuggestionService.MaxTextLength + 1)))).Status);

        // Ruta que se sale de la maqueta y "captura" que es HTML: la sugerencia entra sin ninguna de las dos.
        var sent = await svc.SubmitAsync(s.LinkId, Input("hola") with { File = "../../logout.html", Capture = "<html><script>"u8.ToArray() });
        Assert.True(sent.IsOk, sent.Error);
        var row = Assert.Single(await svc.ListAsync(s.ProjectId, true));
        Assert.Null(row.File);
        Assert.Null(row.CaptureUrl);
    }

    [Theory]
    [InlineData("index.html", true)]
    [InlineData("manuales/a b.HTM", true)]
    [InlineData("../inicio.html", false)]
    [InlineData("a/../../b.html", false)]
    [InlineData("/inicio.html", false)]
    [InlineData("a//b.html", false)]
    [InlineData("a\\..\\b.html", false)]
    [InlineData("%2e%2e/b.html", false)]
    [InlineData("javascript:alert(1).html", false)]
    [InlineData("a.html?x=.html", false)]
    [InlineData("app.js", false)]
    [InlineData("", false)]
    public void Pantalla_SoloDentroDeLaMaqueta(string file, bool ok)
        => Assert.Equal(ok ? file : null, MockupSuggestionService.SafePageFile(file));

    [Fact]
    public async Task ElEnlace_DebePermitirlas_YEstarVigente_YTieneTope()
    {
        var s = await SeedAsync();
        await using var ctx = _fixture.CreateContext(s.TenantId);
        var svc = Build(ctx, s.TenantId);
        var link = ctx.MockupShareLinks.Where(l => l.Id == s.LinkId);

        await link.ExecuteUpdateAsync(u => u.SetProperty(l => l.AllowSuggestions, false));
        Assert.Equal(TaskCoreStatus.NotFound, (await svc.SubmitAsync(s.LinkId, Input("x"))).Status);
        await link.ExecuteUpdateAsync(u => u.SetProperty(l => l.AllowSuggestions, true).SetProperty(l => l.ExpiresAt, DateTimeOffset.UtcNow.AddMinutes(-1)));
        Assert.Equal(TaskCoreStatus.NotFound, (await svc.SubmitAsync(s.LinkId, Input("x"))).Status);
        await link.ExecuteUpdateAsync(u => u.SetProperty(l => l.ExpiresAt, DateTimeOffset.UtcNow.AddDays(1)));

        ctx.MockupSuggestions.AddRange(Enumerable.Range(0, MockupSuggestionService.MaxPendingPerLink)
            .Select(i => new MockupSuggestion { TenantId = s.TenantId, MockupShareLinkId = s.LinkId, MockupProjectId = s.ProjectId, AuthorName = "A", Body = "t" + i }));
        await ctx.SaveChangesAsync();
        Assert.Equal(TaskCoreStatus.Conflict, (await svc.SubmitAsync(s.LinkId, Input("x"))).Status);
    }

    [Fact]
    public async Task CadaEnlaceVeLoSuyo_YOtraEmpresaNada()
    {
        var a = await SeedAsync();
        var b = await SeedAsync();
        await using var ctxA = _fixture.CreateContext(a.TenantId);
        var svcA = Build(ctxA, a.TenantId);
        var other = NewLink(a.TenantId, a.ProjectId, null);
        ctxA.MockupShareLinks.Add(other);
        await ctxA.SaveChangesAsync();
        var sent = (await svcA.SubmitAsync(a.LinkId, Input("solo mio"))).Value!;

        Assert.Single(await svcA.ListForLinkAsync(a.LinkId));
        Assert.Empty(await svcA.ListForLinkAsync(other.Id));

        await using var ctxB = _fixture.CreateContext(b.TenantId);
        var svcB = Build(ctxB, b.TenantId);
        Assert.Equal(TaskCoreStatus.NotFound, (await svcB.SubmitAsync(a.LinkId, Input("intruso"))).Status);
        Assert.Empty(await svcB.ListForLinkAsync(a.LinkId));
        Assert.Empty(await svcB.ListAsync(a.ProjectId, true));
        Assert.Equal(TaskCoreStatus.NotFound, (await svcB.AcceptAsync(sent.Id, "t", null, Actor(b))).Status);
        Assert.Equal(TaskCoreStatus.NotFound, (await svcB.DiscardAsync(sent.Id, Actor(b))).Status);
    }

    [Fact]
    public async Task Aceptar_CreaLaTarjeta_YElVisitanteVeElEstado()
    {
        var s = await SeedAsync();
        await using var ctx = _fixture.CreateContext(s.TenantId);
        var svc = Build(ctx, s.TenantId);
        var sent = (await svc.SubmitAsync(s.LinkId, Input("Cambiar el color") with { Capture = Png })).Value!;
        var task = await SeedTaskAsync(ctx, s.TenantId);
        _requests.TaskId = task.Id;

        Assert.Equal(TaskCoreStatus.Forbidden, (await svc.AcceptAsync(sent.Id, "Color", "Alta", Actor(s) with { IsOwnerOrAdmin = false })).Status);
        Assert.Equal(TaskCoreStatus.Invalid, (await svc.AcceptAsync(sent.Id, " ", "Alta", Actor(s))).Status);

        // Descartada por error: todavia se puede aceptar.
        Assert.True((await svc.DiscardAsync(sent.Id, Actor(s))).IsOk);
        Assert.Equal("descartada", Assert.Single(await svc.ListForLinkAsync(s.LinkId)).State);

        // Si la tarjeta no se pudo crear, la sugerencia no queda como aceptada.
        _requests.Fail = true;
        Assert.False((await svc.AcceptAsync(sent.Id, "Color", "Alta", Actor(s))).IsOk);
        Assert.Equal(MockupSuggestionStatus.Discarded, Assert.Single(await svc.ListAsync(s.ProjectId, true)).Status);
        _requests.Fail = false;

        Assert.True((await svc.AcceptAsync(sent.Id, "Color", "Alta", Actor(s))).IsOk);
        var r = _requests.Last!;
        Assert.Equal(("maqueta-demo", "sug-" + sent.Id.ToString("N"), "Maqueta Demo - Ajustes"), (r.Origen, r.IdLocal, r.Tablero));
        Assert.Equal(("Color", "Alta", "Sugerencia externa", "Ana"), (r.Titulo, r.Prioridad, r.Categoria, r.Autor));
        Assert.Equal(Convert.ToBase64String(Png), r.Captura!.Base64);
        Assert.StartsWith("Cambiar el color", r.Descripcion);
        Assert.Contains("sin verificar", r.Descripcion);

        Assert.Equal(TaskCoreStatus.Conflict, (await svc.AcceptAsync(sent.Id, "Color", "Alta", Actor(s))).Status);
        Assert.Equal(TaskCoreStatus.Conflict, (await svc.DiscardAsync(sent.Id, Actor(s))).Status);
        Assert.Equal(task.Number, Assert.Single(await svc.ListAsync(s.ProjectId, true)).TaskNumber);

        Assert.Equal("en-curso", Assert.Single(await svc.ListForLinkAsync(s.LinkId)).State);
        await ctx.TaskItems.Where(t => t.Id == task.Id).ExecuteUpdateAsync(u => u.SetProperty(t => t.Status, TaskItemStatus.Done));
        Assert.Equal("resuelta", Assert.Single(await svc.ListForLinkAsync(s.LinkId)).State);
    }

    // ---- Helpers ----

    private sealed record Seed(Guid TenantId, Guid UserId, Guid PlatformUserId, Guid ProjectId, Guid LinkId);

    private static MockupSuggestionInput Input(string text) => new("Ana", text, "index.html", "Inicio", null, null, null, null, null);

    private static McpActor Actor(Seed s) => new(s.TenantId, s.UserId, s.PlatformUserId, "Jefe", true, Guid.Empty);

    private MockupSuggestionService Build(EcorexDbContext ctx, Guid tenantId)
        => new(ctx, new TestTenantContext(tenantId), _files, _requests, new NotificationService(ctx), new AuditWriter(ctx));

    private static MockupShareLink NewLink(Guid tenantId, Guid projectId, Guid? notify) => new()
    {
        TenantId = tenantId,
        MockupProjectId = projectId,
        Label = "Cliente",
        TokenHash = Guid.NewGuid().ToString("N"),
        TokenProtected = "x",
        PasswordHash = "x",
        ExpiresAt = DateTimeOffset.UtcNow.AddDays(1),
        AllowSuggestions = true,
        SuggestionsNotifyUserId = notify
    };

    private async Task<Seed> SeedAsync()
    {
        var tenantId = Guid.CreateVersion7();
        var platform = new PlatformUser { Email = $"{tenantId:N}@demo.test", DisplayName = "Jefe", PasswordHash = "x" };
        await using (var admin = _fixture.CreateContext(tenantId: null))
        {
            admin.Tenants.Add(new Tenant { Id = tenantId, Name = "Sugerencias " + tenantId });
            admin.PlatformUsers.Add(platform);
            await admin.SaveChangesAsync();
        }
        await using var ctx = _fixture.CreateContext(tenantId);
        var user = new TenantUser { TenantId = tenantId, PlatformUserId = platform.Id, Email = platform.Email, TenantRole = TenantRole.Owner, Status = PlatformUserStatus.Active };
        var project = new MockupProject { TenantId = tenantId, Slug = "demo", Name = "Demo" };
        ctx.AddRange(user, project);
        await ctx.SaveChangesAsync();
        var version = new MockupVersion { TenantId = tenantId, MockupProjectId = project.Id, Number = 3, ZipFileId = Guid.NewGuid() };
        ctx.MockupVersions.Add(version);
        await ctx.SaveChangesAsync();
        project.CurrentVersionId = version.Id;
        var link = NewLink(tenantId, project.Id, platform.Id);
        ctx.MockupShareLinks.Add(link);
        await ctx.SaveChangesAsync();
        return new Seed(tenantId, user.Id, platform.Id, project.Id, link.Id);
    }

    private static async Task<TaskItem> SeedTaskAsync(EcorexDbContext ctx, Guid tenantId)
    {
        var type = new ActivityType { TenantId = tenantId, Category = "Maqueta", Name = "Solicitud de ajuste" };
        ctx.ActivityTypes.Add(type);
        var task = new TaskItem { TenantId = tenantId, Number = "T00001", Title = "Color", ActivityTypeId = type.Id };
        ctx.TaskItems.Add(task);
        await ctx.SaveChangesAsync();
        return task;
    }

    private sealed class TestTenantContext(Guid? tenantId) : ITenantContext
    {
        public Guid? TenantId { get; } = tenantId;
        public Guid? UserId { get; } = Guid.NewGuid();
    }

    /// <summary>Doble del creador de tarjetas: guarda lo que recibio y devuelve una tarea ya sembrada.</summary>
    private sealed class FakeRequests : IMaquetaSolicitudService
    {
        public MaquetaSolicitudRequest? Last { get; private set; }
        public Guid TaskId { get; set; }
        public bool Fail { get; set; }

        public Task<TaskCoreResult<MaquetaSolicitudResult>> RecibirAsync(MaquetaSolicitudRequest request, McpActor actor, CancellationToken cancellationToken = default)
        {
            Last = request;
            return Task.FromResult(Fail
                ? TaskCoreResult<MaquetaSolicitudResult>.Invalid("sin tablero")
                : TaskCoreResult<MaquetaSolicitudResult>.Ok(new MaquetaSolicitudResult(TaskId, "T00001", null, true, true)));
        }

        public Task<McpActor?> ResolveSessionActorAsync(Guid platformUserId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }
}
