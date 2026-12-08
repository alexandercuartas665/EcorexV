using System.Text.Json;
using Ecorex.Application.Analisis;
using Ecorex.Application.Common;
using Ecorex.Application.DataContainers;
using Ecorex.Application.Notifications;
using Ecorex.Application.Workflows;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Integration.Tests;

/// <summary>
/// MCP del aviso "Al terminar" de una importacion + enlace publico del libro (ADR-0226) en matriz dual
/// PostgreSQL / SQL Server. Capa delgada sobre IImportProcessNotifyService / IAnalisisCompartirService: se prueba el
/// cableado (exposicion, parseo de args, guardas de confirmacion hacia afuera, {libro.enlace} vigente en la prueba,
/// quitar) y el aislamiento entre tenants; las reglas del aviso ya las cubre ImportProcessNotifyTests.
/// </summary>
public abstract partial class McpTablerosTestsBase
{
    [Fact]
    public async Task AvisoImportacion_GuardaProbarConConfirmacion_YEnlaceDelLibro()
    {
        var seed = await SeedTenantAsync("Mcp Aviso Importacion");
        await using var ctx = _fixture.CreateContext(seed.TenantId);
        var tenantCtx = new TestTenantContext(seed.TenantId, seed.OwnerPlatformId);
        var owner = Actor(seed, owner: true);
        var sender = new AvisoSender();
        var protector = new AvisoProtector();
        var links = new AvisoLinks();
        var factory = _fixture.CreateFactory(seed.TenantId);

        // Sin los servicios las herramientas no existen.
        var (_, _, sin) = Build(ctx, tenantCtx, withContainers: true, withReports: true);
        var namesSin = sin.GetSpecs().Select(s => s.Name).ToList();
        Assert.DoesNotContain("guardar_aviso_importacion", namesSin);
        Assert.DoesNotContain("enlace_publico_libro", namesSin);

        var (_, _, ts) = Build(ctx, tenantCtx, withContainers: true, withReports: true,
            importNotify: new ImportProcessNotifyService(factory, sender, links, protector),
            analisisShare: new AnalisisCompartirService(factory, null, protector), links: links);
        var specs = ts.GetSpecs();
        var names = specs.Select(s => s.Name).ToList();
        foreach (var t in new[] { "ver_aviso_importacion", "guardar_aviso_importacion", "probar_aviso_importacion", "enlace_publico_libro" })
        {
            Assert.Contains(t, names);
            using var schema = JsonDocument.Parse(specs.First(s => s.Name == t).ParametersJsonSchema);
            Assert.Equal("object", schema.RootElement.GetProperty("type").GetString());
        }
        Assert.Equal(namesSin.Count + 4, names.Count);
        Assert.Contains("ver_aviso_importacion", ts.ReadOnlyTools);
        Assert.DoesNotContain("guardar_aviso_importacion", ts.ReadOnlyTools);
        Assert.DoesNotContain("enlace_publico_libro", ts.ReadOnlyTools);
        Assert.All(ts.ReadOnlyTools, n => Assert.Contains(n, names));

        // Contenedor + tabla + conector + programacion, linea Evolution y libro.
        Payload(await ts.ExecuteAsync("crear_contenedor_datos", Args(new { nombre = "SECOP Aviso" }), owner));
        Payload(await ts.ExecuteAsync("agregar_tabla", Args(new
        {
            contenedor = "SECOP Aviso",
            nombre = "Procesos",
            columnas = new[] { new { nombre = "id_proceso", tipo = "texto", requerido = false } }
        }), owner));
        Payload(await ts.ExecuteAsync("guardar_conector", Args(new { contenedor = "SECOP Aviso", nombre = "Socrata", tipo = "api", destino = "Procesos", endpoint = "https://example.test/api" }), owner));
        Payload(await ts.ExecuteAsync("guardar_programacion_importacion", Args(new { contenedor = "SECOP Aviso", nombre = "Recientes diaria", tipo = "cron", cron = "0 5 * * *", conector = "Socrata" }), owner));
        var line = new WhatsAppLine { TenantId = seed.TenantId, InstanceName = "linea-aviso", PhoneNumber = "573001112233", Provider = WhatsAppProvider.Evolution };
        ctx.WhatsAppLines.Add(line);
        await ctx.SaveChangesAsync();
        Payload(await ts.ExecuteAsync("crear_libro_indicadores", Args(new { nombre = "SECOP Panorama" }), owner));

        var ver0 = Payload(await ts.ExecuteAsync("ver_aviso_importacion", Args(new { contenedor = "SECOP Aviso", programacion = "Recientes diaria" }), owner));
        Assert.True(SinValor(ver0, "aviso"));
        Assert.Contains(ver0.GetProperty("lineas_whatsapp").EnumerateArray(), l => l.GetProperty("nombre").GetString() == "linea-aviso");

        // Enlace del libro: estado sin enlace, generar exige confirmar, con confirmar devuelve la URL absoluta.
        var est0 = Payload(await ts.ExecuteAsync("enlace_publico_libro", Args(new { libro = "SECOP Panorama" }), owner));
        Assert.False(est0.GetProperty("enlace_activo").GetBoolean());
        Assert.True((await ts.ExecuteAsync("enlace_publico_libro", Args(new { libro = "SECOP Panorama", accion = "generar" }), owner)).IsError);
        var gen = Payload(await ts.ExecuteAsync("enlace_publico_libro", Args(new { libro = "SECOP Panorama", accion = "generar", confirmar = true }), owner));
        var url = gen.GetProperty("url").GetString()!;
        Assert.StartsWith("https://app.test/a/", url);
        Assert.True(Payload(await ts.ExecuteAsync("enlace_publico_libro", Args(new { libro = "SECOP Panorama" }), owner)).GetProperty("enlace_activo").GetBoolean());

        var baseArgs = new
        {
            contenedor = "SECOP Aviso",
            programacion = "Recientes diaria",
            cuando = "con_cambios",
            canal = "whatsapp_grupo",
            linea = "linea-aviso",
            grupo = "120363000000000000@g.us",
            mensaje = "SECOP {hoy}: {corrida.insertadas} nuevos. {libro.enlace}",
            libro = "SECOP Panorama"
        };

        // Activo sin confirmar: rechazado y no guarda nada. Canal invalido y grupo faltante: errores de config.
        Assert.True((await ts.ExecuteAsync("guardar_aviso_importacion", Args(baseArgs), owner)).IsError);
        Assert.Null(await ProcessNotifyJsonAsync(ctx, "Recientes diaria"));
        Assert.True((await ts.ExecuteAsync("guardar_aviso_importacion", Args(new { contenedor = "SECOP Aviso", programacion = "Recientes diaria", canal = "fax", confirmar = true }), owner)).IsError);
        Assert.True((await ts.ExecuteAsync("guardar_aviso_importacion", Args(new { contenedor = "SECOP Aviso", programacion = "Recientes diaria", canal = "whatsapp_grupo", linea = "linea-aviso", confirmar = true }), owner)).IsError);

        // Inactivo no exige confirmar; luego activarlo con confirmar conserva lo demas.
        var inactivo = Payload(await ts.ExecuteAsync("guardar_aviso_importacion", Args(new
        {
            baseArgs.contenedor,
            baseArgs.programacion,
            baseArgs.cuando,
            baseArgs.canal,
            baseArgs.linea,
            baseArgs.grupo,
            baseArgs.mensaje,
            baseArgs.libro,
            activo = false
        }), owner));
        Assert.False(inactivo.GetProperty("aviso").GetProperty("activo").GetBoolean());
        var activo = Payload(await ts.ExecuteAsync("guardar_aviso_importacion", Args(new { contenedor = "SECOP Aviso", programacion = "Recientes diaria", activo = true, confirmar = true }), owner));
        var aviso = activo.GetProperty("aviso");
        Assert.True(aviso.GetProperty("activo").GetBoolean());
        Assert.Equal("con_cambios", aviso.GetProperty("cuando").GetString());
        Assert.Equal("whatsapp_grupo", aviso.GetProperty("canal").GetString());
        Assert.Equal("linea-aviso", aviso.GetProperty("linea").GetString());
        Assert.True(aviso.GetProperty("libro").GetProperty("tiene_enlace").GetBoolean());
        var cfg = ImportNotifyRules.Parse(await ProcessNotifyJsonAsync(ctx, "Recientes diaria"));
        Assert.NotNull(cfg);
        Assert.Equal(line.Id, cfg!.LineaId);
        Assert.Equal(ImportNotifyCuando.SoloConCambios, cfg.Cuando);

        // Probar: exige confirmar; con confirmar manda UN mensaje al grupo con el enlace vigente.
        Assert.True((await ts.ExecuteAsync("probar_aviso_importacion", Args(new { contenedor = "SECOP Aviso", programacion = "Recientes diaria" }), owner)).IsError);
        Assert.Empty(sender.Grupos);
        var prueba = Payload(await ts.ExecuteAsync("probar_aviso_importacion", Args(new { contenedor = "SECOP Aviso", programacion = "Recientes diaria", confirmar = true }), owner));
        Assert.Equal(1, prueba.GetProperty("enviados").GetInt32());
        var msg = Assert.Single(sender.Grupos);
        Assert.Contains("3 nuevos", msg);
        Assert.EndsWith(url, msg);

        // Aislamiento: otro tenant no ve la programacion ni el libro.
        var otro = await SeedTenantAsync("Mcp Aviso Otro");
        await using (var ctxB = _fixture.CreateContext(otro.TenantId))
        {
            var tenantB = new TestTenantContext(otro.TenantId, otro.OwnerPlatformId);
            var factoryB = _fixture.CreateFactory(otro.TenantId);
            var (_, _, tsB) = Build(ctxB, tenantB, withContainers: true, withReports: true,
                importNotify: new ImportProcessNotifyService(factoryB, sender, links, protector),
                analisisShare: new AnalisisCompartirService(factoryB, null, protector), links: links);
            var ownerB = Actor(otro, owner: true);
            Assert.True((await tsB.ExecuteAsync("ver_aviso_importacion", Args(new { contenedor = "SECOP Aviso", programacion = "Recientes diaria" }), ownerB)).IsError);
            Assert.True((await tsB.ExecuteAsync("enlace_publico_libro", Args(new { libro = "SECOP Panorama" }), ownerB)).IsError);
        }

        // Quitar el aviso.
        Payload(await ts.ExecuteAsync("guardar_aviso_importacion", Args(new { contenedor = "SECOP Aviso", programacion = "Recientes diaria", quitar = true }), owner));
        Assert.Null(await ProcessNotifyJsonAsync(ctx, "Recientes diaria"));
        Assert.True(SinValor(Payload(await ts.ExecuteAsync("ver_aviso_importacion", Args(new { contenedor = "SECOP Aviso", programacion = "Recientes diaria" }), owner)), "aviso"));
    }

    /// <summary>La salida del MCP omite los null: ausente o null = sin valor.</summary>
    private static bool SinValor(JsonElement e, string prop) => !e.TryGetProperty(prop, out var v) || v.ValueKind == JsonValueKind.Null;

    private static async Task<string?> ProcessNotifyJsonAsync(Ecorex.Infrastructure.Persistence.EcorexDbContext ctx, string name)
        => await ctx.ImportProcesses.AsNoTracking().Where(p => p.Name == name).Select(p => p.NotifyJson).SingleAsync();

    private sealed class AvisoProtector : ISecretProtector
    {
        public string Protect(string plaintext) => "enc:" + plaintext;

        public string Unprotect(string ciphertext) => ciphertext.StartsWith("enc:", StringComparison.Ordinal) ? ciphertext[4..] : throw new InvalidOperationException();
    }

    private sealed class AvisoLinks : INotifyLinkBuilder
    {
        public string? BuildTaskLink(Guid taskId) => null;

        public string? BuildDecisionLink(string token) => null;

        public string? BuildSignatureLink(string token) => null;

        public string? ToAbsoluteUrl(string? pathOrUrl) => pathOrUrl is null ? null : "https://app.test" + pathOrUrl;
    }

    /// <summary>Doble del despachador de canales: registra los textos a grupos y no envia nada.</summary>
    private sealed class AvisoSender : INotificationChannelSender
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
