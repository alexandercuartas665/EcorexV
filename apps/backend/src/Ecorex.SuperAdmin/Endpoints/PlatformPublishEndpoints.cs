using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Ecorex.Application.Common;
using Ecorex.Application.Integraciones.Cerebro;
using Ecorex.Application.Integraciones.Maqueta;
using Ecorex.Application.Platform;
using Ecorex.Application.Tenancy;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Ecorex.SuperAdmin.Auth;
using Ecorex.SuperAdmin.Cerebros;
using Ecorex.SuperAdmin.Maqueta;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.SuperAdmin.Endpoints;

/// <summary>
/// API de PLATAFORMA (ADR-0213): publicar cerebros plantilla y subir maquetas a una empresa SIN abrir la consola.
///
/// - AUTH: Authorization: Bearer &lt;token de plataforma&gt; (PlatformApiToken, scope "platform:publish"), emitido por un
///   operador de plataforma en el Super Admin ("Tokens de plataforma"). Un token de tenant (MCP personal, config API)
///   NUNCA se acepta aqui. El token actua como el operador que lo emitio: toda accion se audita a su nombre y, ademas,
///   cada llamada deja una entrada "platform.api.*" con el token usado.
/// - CEREBROS: envuelve lo mismo que hace la pagina /cerebros-plantilla (IBrainTemplateService.SaveAsync para crear,
///   ImportVaultAsync y BrainTemplatePublisher.PublishAsync). La siembra sigue corriendo dentro del contexto de CADA
///   empresa. Crear una plantilla desde cero (opcionalmente marcada como guia MCP de un tema) evita abrir la consola.
/// - MAQUETAS: sube una version a UNA empresa (la que se indica en la ruta) dentro de AmbientTenantContext.Begin de esa
///   empresa: el filtro global aisla todo; no hay escrituras cross-tenant crudas. Si el proyecto no existe, lo crea.
/// - Rutas (todas JSON; error 4xx/5xx = {error}):
///   GET  /api/platform/cerebros-plantilla
///   POST /api/platform/cerebros-plantilla                        (JSON: nombre + descripcion/bloqueado/destino/destinos/guia_mcp/tema)
///   POST /api/platform/cerebros-plantilla/{plantilla}/importar   (ZIP del vault: application/zip o multipart)
///   POST /api/platform/cerebros-plantilla/{plantilla}/publicar
///   GET  /api/platform/empresas
///   POST /api/platform/empresas/{empresa}/maquetas               (ZIP + slug/nombre/descripcion/notas)
///   {plantilla} = id o slug del nombre; {empresa} = id, nombre o slug del nombre.
/// </summary>
public static class PlatformPublishEndpoints
{
    public const string Prefix = "/api/platform";

    private const string Realm = "ecorex-platform";

    /// <summary>Tope del ZIP de un vault de cerebro (un vault real pesa ~100 KB).</summary>
    public const long MaxVaultBytes = 25L * 1024 * 1024;

    /// <summary>Empresas a las que se puede apuntar (mismas que reciben siembra de cerebros).</summary>
    private static readonly TenantStatus[] UsableStatuses =
        { TenantStatus.Trial, TenantStatus.Active, TenantStatus.PendingPayment, TenantStatus.PastDue };

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public static WebApplication MapPlatformPublishEndpoints(this WebApplication app)
    {
        var g = app.MapGroup(Prefix).DisableAntiforgery().AllowAnonymous().WithTags("platform");
        g.MapGet("/cerebros-plantilla", ListTemplatesAsync);
        g.MapPost("/cerebros-plantilla", CreateTemplateAsync);
        g.MapPost("/cerebros-plantilla/{plantilla}/importar", ImportVaultAsync);
        g.MapPost("/cerebros-plantilla/{plantilla}/publicar", PublishTemplateAsync);
        g.MapGet("/empresas", ListTenantsAsync);
        g.MapPost("/empresas/{empresa}/maquetas", UploadMockupAsync);
        return app;
    }

    // ---------------------------------------------------------------- cerebros plantilla

    private static async Task<IResult> ListTemplatesAsync(HttpContext http, IServiceScopeFactory scopes, CancellationToken ct)
    {
        var (actor, fail) = await AuthorizeAsync(http, scopes, ct);
        if (actor is null) { return fail!; }
        await using var scope = scopes.CreateAsyncScope();
        var items = await scope.ServiceProvider.GetRequiredService<IBrainTemplateService>().ListAsync(ct);
        return Results.Json(new
        {
            plantillas = items.Select(t => new
            {
                id = t.Id,
                nombre = t.Name,
                slug = Slugify(t.Name),
                version = t.PublishedVersion,
                publicada = t.PublishedAt,
                notas = t.Notes,
                bloqueado = t.IsLocked,
                destino = t.TargetMode,
                guia_mcp = t.IsMcpGuide,
                tema = t.IsMcpGuide ? (t.McpGuideTopic ?? "general") : null
            })
        }, Json);
    }

    /// <summary>Cuerpo JSON para crear un cerebro plantilla desde cero.</summary>
    public sealed record CreateTemplateRequest(string? Nombre, string? Descripcion, bool? Bloqueado, string? Destino,
        IReadOnlyList<Guid>? Destinos, bool? GuiaMcp, string? Tema);

    private static async Task<IResult> CreateTemplateAsync(CreateTemplateRequest? req, HttpContext http, IServiceScopeFactory scopes,
        ILoggerFactory logs, CancellationToken ct)
    {
        var (actor, fail) = await AuthorizeAsync(http, scopes, ct);
        if (actor is null) { return fail!; }
        req ??= new CreateTemplateRequest(null, null, null, null, null, null, null);
        var nombre = (req.Nombre ?? string.Empty).Trim();
        if (nombre.Length == 0) { return Error("Falta 'nombre'.", StatusCodes.Status400BadRequest); }
        var slug = Slugify(nombre);

        // Anti-duplicado por slug: la API nunca crea una segunda plantilla con el mismo nombre; devuelve el id existente.
        await using (var scope = scopes.CreateAsyncScope())
        {
            var existing = await scope.ServiceProvider.GetRequiredService<IBrainTemplateService>().ListAsync(ct);
            var dup = existing.FirstOrDefault(t => Slugify(t.Name) == slug);
            if (dup is not null)
            {
                return Error($"Ya existe un cerebro plantilla '{dup.Name}' (id {dup.Id}). Usa /importar y /publicar sobre el.",
                    StatusCodes.Status409Conflict);
            }
        }

        var destino = string.IsNullOrWhiteSpace(req.Destino) ? BrainTemplateTargets.All : req.Destino.Trim().ToLowerInvariant();
        var input = new BrainTemplateInput(nombre, req.Descripcion, CategoryName: null, CategoryColor: null,
            IsLocked: req.Bloqueado ?? true, destino, req.Destinos);
        var marcaGuia = req.GuiaMcp == true;

        Guid id;
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            var brains = scope.ServiceProvider.GetRequiredService<IBrainTemplateService>();
            var saved = await brains.SaveAsync(null, input, actor.PlatformUserId, ct);
            if (!saved.IsOk) { return FromResult(saved.Status, saved.Error, "No se pudo crear la plantilla."); }
            id = saved.Value;
            if (marcaGuia)
            {
                var guide = await brains.SetMcpGuideAsync(id, true, req.Tema, actor.PlatformUserId, ct);
                if (!guide.IsOk) { return FromResult(guide.Status, guide.Error, "No se pudo marcar como guia MCP."); }
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logs.CreateLogger("Ecorex.Platform").LogError(ex, "Fallo al crear el cerebro plantilla '{Nombre}'", nombre);
            return Error("No se pudo crear la plantilla.", StatusCodes.Status500InternalServerError);
        }

        var tema = marcaGuia ? (McpGuideTopics.Normalize(req.Tema) ?? McpGuideTopics.General) : null;
        await AuditApiAsync(scopes, actor, "platform.api.cerebro.crear", nameof(BrainTemplate), id, null,
            new { nombre, destino, guia_mcp = marcaGuia, tema }, ct);
        return Results.Json(new { plantilla = id, nombre, slug, destino, guia_mcp = marcaGuia, tema }, Json,
            statusCode: StatusCodes.Status201Created);
    }

    private static async Task<IResult> ImportVaultAsync(string plantilla, HttpContext http, IServiceScopeFactory scopes,
        ILoggerFactory logs, CancellationToken ct)
    {
        var (actor, fail) = await AuthorizeAsync(http, scopes, ct);
        if (actor is null) { return fail!; }
        var (templateId, notFound) = await ResolveTemplateAsync(plantilla, scopes, ct);
        if (templateId is null) { return notFound!; }

        var body = await ReadZipAsync(http, MaxVaultBytes, ct);
        if (body.Fail is not null) { return body.Fail; }

        TaskCoreResult<int> res;
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            res = await scope.ServiceProvider.GetRequiredService<IBrainTemplateService>()
                .ImportVaultAsync(templateId.Value, body.Zip!, actor.PlatformUserId, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logs.CreateLogger("Ecorex.Platform").LogError(ex, "Fallo al importar el vault del cerebro plantilla {TemplateId}", templateId);
            return Error("No se pudo importar el vault.", StatusCodes.Status500InternalServerError);
        }
        if (!res.IsOk) { return FromResult(res.Status, res.Error, "Vault invalido."); }

        await AuditApiAsync(scopes, actor, "platform.api.cerebro.importar", nameof(BrainTemplate), templateId, null,
            new { notas = res.Value }, ct);
        return Results.Json(new { plantilla = templateId, notas_importadas = res.Value }, Json);
    }

    private static async Task<IResult> PublishTemplateAsync(string plantilla, HttpContext http, IServiceScopeFactory scopes,
        ILoggerFactory logs, CancellationToken ct)
    {
        var (actor, fail) = await AuthorizeAsync(http, scopes, ct);
        if (actor is null) { return fail!; }
        var (templateId, notFound) = await ResolveTemplateAsync(plantilla, scopes, ct);
        if (templateId is null) { return notFound!; }

        TaskCoreResult<BrainTemplatePublishResult> res;
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            res = await scope.ServiceProvider.GetRequiredService<BrainTemplatePublisher>()
                .PublishAsync(templateId.Value, actor.PlatformUserId, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logs.CreateLogger("Ecorex.Platform").LogError(ex, "Fallo al publicar el cerebro plantilla {TemplateId}", templateId);
            return Error("No se pudo publicar.", StatusCodes.Status500InternalServerError);
        }
        if (!res.IsOk || res.Value is null) { return FromResult(res.Status, res.Error, "No se pudo publicar."); }

        var r = res.Value;
        var resumen = r.Tenants.GroupBy(t => t.Outcome).ToDictionary(g => g.Key, g => g.Count());
        await AuditApiAsync(scopes, actor, "platform.api.cerebro.publicar", nameof(BrainTemplate), templateId, null,
            new { version = r.Version, empresas = r.Tenants.Count, resumen }, ct);
        return Results.Json(new
        {
            plantilla = templateId,
            version = r.Version,
            resumen,
            empresas = r.Tenants.Select(t => new
            {
                id = t.TenantId,
                nombre = t.TenantName,
                resultado = t.Outcome,
                cerebro = t.BrainSlug,
                nuevas = t.Created,
                actualizadas = t.Updated,
                archivadas = t.Archived,
                error = t.Error
            })
        }, Json);
    }

    // ---------------------------------------------------------------- empresas y maquetas

    private static async Task<IResult> ListTenantsAsync(HttpContext http, IServiceScopeFactory scopes, CancellationToken ct)
    {
        var (actor, fail) = await AuthorizeAsync(http, scopes, ct);
        if (actor is null) { return fail!; }
        await using var scope = scopes.CreateAsyncScope();
        var rows = await scope.ServiceProvider.GetRequiredService<IApplicationDbContext>().Tenants.AsNoTracking()
            .Where(t => UsableStatuses.Contains(t.Status))
            .OrderBy(t => t.Name)
            .Select(t => new { t.Id, t.Name, t.Status })
            .ToListAsync(ct);
        return Results.Json(new
        {
            empresas = rows.Select(t => new { id = t.Id, nombre = t.Name, slug = Slugify(t.Name), estado = t.Status.ToString() })
        }, Json);
    }

    private static async Task<IResult> UploadMockupAsync(string empresa, HttpContext http, IServiceScopeFactory scopes,
        ILoggerFactory logs, CancellationToken ct)
    {
        var (actor, fail) = await AuthorizeAsync(http, scopes, ct);
        if (actor is null) { return fail!; }
        var (tenant, tenantFail) = await ResolveTenantAsync(empresa, scopes, ct);
        if (tenant is null) { return tenantFail!; }

        var body = await ReadZipAsync(http, MockupService.MaxZipBytes, ct);
        if (body.Fail is not null) { return body.Fail; }

        string? Field(string key)
        {
            if (body.Form is not null && body.Form.TryGetValue(key, out var f) && !string.IsNullOrWhiteSpace(f)) { return f.ToString().Trim(); }
            var q = http.Request.Query[key].ToString();
            return string.IsNullOrWhiteSpace(q) ? null : q.Trim();
        }
        var name = Field("nombre");
        var slug = (Field("slug") ?? (name is null ? null : MockupService.SlugFrom(name)))?.ToLowerInvariant();
        if (!MockupService.IsValidSlug(slug))
        {
            return Error("Falta un slug valido (minusculas, numeros y guiones, max 40) o un nombre para derivarlo.",
                StatusCodes.Status400BadRequest);
        }
        var description = Field("descripcion");
        var notes = Field("notas");

        using var ambient = AmbientTenantContext.Begin(tenant.Value.Id, actor.PlatformUserId);
        await using var scope = scopes.CreateAsyncScope();
        var mockups = scope.ServiceProvider.GetRequiredService<IMockupService>();
        bool created = false;
        TaskCoreResult<MockupVersionDto> res;
        try
        {
            if (await mockups.GetProjectAsync(slug!, ct) is null)
            {
                var project = await mockups.CreateProjectAsync(name ?? slug!, slug, description, isOwnerOrAdmin: true, ct);
                if (!project.IsOk) { return FromResult(project.Status, project.Error, "No se pudo crear el proyecto de maqueta."); }
                created = true;
            }
            res = await mockups.UploadVersionAsync(slug!, body.Zip!, notes, $"{actor.DisplayName} (via API de plataforma)",
                isOwnerOrAdmin: true, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logs.CreateLogger("Ecorex.Platform").LogError(ex, "Fallo al subir la maqueta {Slug} a la empresa {TenantId}", slug, tenant.Value.Id);
            return Error("No se pudo guardar la maqueta.", StatusCodes.Status500InternalServerError);
        }
        if (!res.IsOk || res.Value is null) { return FromResult(res.Status, res.Error, "Version invalida."); }

        var v = res.Value;
        await AuditApiAsync(scopes, actor, "platform.api.maqueta.subir", nameof(MockupVersion), v.Id, tenant.Value.Id,
            new { empresa = tenant.Value.Name, proyecto = slug, version = v.Number, creado = created }, ct);
        var editor = $"{http.Request.Scheme}://{http.Request.Host}{MaquetaHub.PathPrefix}/{slug}";
        return Results.Json(new
        {
            empresa = tenant.Value.Name,
            proyecto = slug,
            creado = created,
            version = v.Number,
            archivos = v.FileCount,
            entrada = v.EntryPath,
            editor,
            url = $"{editor}/{v.EntryPath}"
        }, Json, statusCode: StatusCodes.Status201Created);
    }

    // ---------------------------------------------------------------- helpers

    /// <summary>Resuelve el Bearer a su operador. null + 401 si falta, es invalido, revocado o de otro alcance.</summary>
    private static async Task<(PlatformActor? Actor, IResult? Fail)> AuthorizeAsync(HttpContext http, IServiceScopeFactory scopes,
        CancellationToken ct)
    {
        var bearer = ExtractBearer(http.Request);
        if (bearer is null) { return (null, Unauthorized(http, "falta Authorization: Bearer <token de plataforma>")); }
        await using var scope = scopes.CreateAsyncScope();
        var actor = await scope.ServiceProvider.GetRequiredService<IPlatformApiTokenService>()
            .ResolveAsync(bearer, PlatformApiToken.ScopePlatformPublish, ct);
        return actor is null
            ? (null, Unauthorized(http, "token invalido, revocado, de otro alcance o de un usuario que ya no es operador de plataforma"))
            : (actor, null);
    }

    private static async Task<(Guid? Id, IResult? Fail)> ResolveTemplateAsync(string reference, IServiceScopeFactory scopes, CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var items = await scope.ServiceProvider.GetRequiredService<IBrainTemplateService>().ListAsync(ct);
        var r = (reference ?? string.Empty).Trim();
        if (Guid.TryParse(r, out var id))
        {
            return items.Any(t => t.Id == id) ? (id, null) : (null, Error("La plantilla no existe.", StatusCodes.Status404NotFound));
        }
        var key = Slugify(r);
        var matches = items.Where(t => Slugify(t.Name) == key).ToList();
        return matches.Count switch
        {
            1 => (matches[0].Id, null),
            0 => (null, Error($"No hay un cerebro plantilla '{r}'. Usa GET {Prefix}/cerebros-plantilla.", StatusCodes.Status404NotFound)),
            _ => (null, Error($"'{r}' coincide con varias plantillas: usa el id.", StatusCodes.Status409Conflict))
        };
    }

    private static async Task<((Guid Id, string Name)? Tenant, IResult? Fail)> ResolveTenantAsync(string reference,
        IServiceScopeFactory scopes, CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var rows = await scope.ServiceProvider.GetRequiredService<IApplicationDbContext>().Tenants.AsNoTracking()
            .Where(t => UsableStatuses.Contains(t.Status))
            .Select(t => new { t.Id, t.Name })
            .ToListAsync(ct);
        var r = (reference ?? string.Empty).Trim();
        var matches = Guid.TryParse(r, out var id)
            ? rows.Where(t => t.Id == id).ToList()
            : rows.Where(t => string.Equals(t.Name, r, StringComparison.OrdinalIgnoreCase) || Slugify(t.Name) == Slugify(r)).ToList();
        return matches.Count switch
        {
            1 => ((matches[0].Id, matches[0].Name), null),
            0 => (null, Error($"No hay una empresa activa '{r}'. Usa GET {Prefix}/empresas.", StatusCodes.Status404NotFound)),
            _ => (null, Error($"'{r}' coincide con varias empresas: usa el id.", StatusCodes.Status409Conflict))
        };
    }

    /// <summary>Lee el ZIP del cuerpo: multipart (primer archivo) o binario (application/zip / octet-stream).</summary>
    private static async Task<(byte[]? Zip, IFormCollection? Form, IResult? Fail)> ReadZipAsync(HttpContext http, long maxBytes, CancellationToken ct)
    {
        var sizeFeature = http.Features.Get<Microsoft.AspNetCore.Http.Features.IHttpMaxRequestBodySizeFeature>();
        if (sizeFeature is { IsReadOnly: false }) { sizeFeature.MaxRequestBodySize = maxBytes + (1024 * 1024); }
        if (http.Request.ContentLength is { } len && len > maxBytes + (1024 * 1024))
        {
            return (null, null, Error("El ZIP es demasiado grande.", StatusCodes.Status413PayloadTooLarge));
        }
        try
        {
            if (http.Request.HasFormContentType)
            {
                var form = await http.Request.ReadFormAsync(ct);
                var file = form.Files.FirstOrDefault();
                if (file is null) { return (null, form, Error("Falta el archivo ZIP.", StatusCodes.Status400BadRequest)); }
                using var ms = new MemoryStream();
                await file.CopyToAsync(ms, ct);
                return (ms.ToArray(), form, null);
            }
            using var raw = new MemoryStream();
            await http.Request.Body.CopyToAsync(raw, ct);
            if (raw.Length == 0) { return (null, null, Error("Falta el archivo ZIP en el cuerpo.", StatusCodes.Status400BadRequest)); }
            return (raw.ToArray(), null, null);
        }
        catch (BadHttpRequestException)
        {
            return (null, null, Error("El ZIP es demasiado grande.", StatusCodes.Status413PayloadTooLarge));
        }
    }

    /// <summary>Entrada de auditoria de la llamada a la API (que token la hizo), aparte de la del servicio.</summary>
    private static async Task AuditApiAsync(IServiceScopeFactory scopes, PlatformActor actor, string action, string entity, Guid? entityId,
        Guid? tenantId, object data, CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var audit = scope.ServiceProvider.GetRequiredService<IAuditWriter>();
        audit.Write(actor.PlatformUserId, action, entity, entityId, previousValue: null,
            newValue: new { token = actor.TokenId, datos = data }, tenantId: tenantId, reason: "platform-api");
        await scope.ServiceProvider.GetRequiredService<IApplicationDbContext>().SaveChangesAsync(ct);
    }

    /// <summary>Slug estable de un nombre: sin tildes, minusculas, todo lo que no sea letra o numero -> guion.</summary>
    public static string Slugify(string? value)
    {
        var norm = (value ?? string.Empty).Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(norm.Length);
        foreach (var ch in norm)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) == UnicodeCategory.NonSpacingMark) { continue; }
            var c = char.ToLowerInvariant(ch);
            sb.Append(c is >= 'a' and <= 'z' or >= '0' and <= '9' ? c : '-');
        }
        return Regex.Replace(sb.ToString(), "-{2,}", "-").Trim('-');
    }

    private static IResult FromResult(TaskCoreStatus status, string? error, string fallback)
    {
        var code = status switch
        {
            TaskCoreStatus.NotFound => StatusCodes.Status404NotFound,
            TaskCoreStatus.Conflict => StatusCodes.Status409Conflict,
            TaskCoreStatus.Forbidden => StatusCodes.Status403Forbidden,
            _ => StatusCodes.Status400BadRequest
        };
        return Error(error ?? fallback, code);
    }

    private static IResult Unauthorized(HttpContext http, string message)
    {
        http.Response.Headers.WWWAuthenticate = $"Bearer realm=\"{Realm}\"";
        return Error(message, StatusCodes.Status401Unauthorized);
    }

    private static IResult Error(string message, int status) => Results.Json(new { error = message }, Json, statusCode: status);

    private static string? ExtractBearer(HttpRequest req)
    {
        var header = req.Headers.Authorization.ToString();
        const string p = "Bearer ";
        if (string.IsNullOrWhiteSpace(header) || !header.StartsWith(p, StringComparison.OrdinalIgnoreCase)) { return null; }
        var t = header[p.Length..].Trim();
        return t.Length == 0 ? null : t;
    }
}
