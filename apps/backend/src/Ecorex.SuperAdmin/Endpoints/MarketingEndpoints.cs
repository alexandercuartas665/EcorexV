using Ecorex.Application.Marketing;
using Ecorex.Application.Storage;

namespace Ecorex.SuperAdmin.Endpoints;

/// <summary>
/// Entrega de medios del Estudio de contenido (ADR-0217).
/// - /marketing/medio/{fileId}: imagen o video para verlo DENTRO de la app (sesion + permiso Ver de "marketing"),
///   por streaming con rangos HTTP (adelantar un video sin cargarlo en memoria). Tenant-scoped.
/// - /mk/{fileId}{ext}: la MISMA pieza por una ruta PUBLICA y anonima para que los canales (Evolution descarga el
///   medio del estado; despues Meta) la bajen sin sesion. Solo sirve archivos del modulo "marketing"; la llave es
///   un Guid no adivinable. Contenido inmutable -> cache larga.
/// </summary>
public static class MarketingEndpoints
{
    public const string ModuleKey = "marketing";
    public const string ViewPolicy = "Perm:marketing:View";
    public const string CreatePolicy = "Perm:marketing:Create";
    public const string EditPolicy = "Perm:marketing:Edit";
    public const string DeletePolicy = "Perm:marketing:Delete";

    public static void MapMarketingEndpoints(WebApplication app)
    {
        app.MapGet("/marketing/medio/{fileId:guid}", async (Guid fileId, HttpContext http, IFileStorageService files, CancellationToken ct) =>
        {
            var meta = await files.GetAsync(fileId, ct);
            if (meta is null || meta.Module != MarketingRules.FileModule) { return Results.NotFound(); }
            var file = await files.OpenReadAsync(fileId, ct);
            if (file is null) { return Results.NotFound(); }
            http.Response.Headers["X-Content-Type-Options"] = "nosniff";
            http.Response.Headers.CacheControl = "private, max-age=3600";
            var dl = http.Request.Query.ContainsKey("dl");
            return Results.File(file.Content, file.ContentType, fileDownloadName: dl ? file.FileName : null, enableRangeProcessing: true);
        }).RequireAuthorization(ViewPolicy);

        app.MapMethods("/mk/{name}", new[] { HttpMethods.Get, HttpMethods.Head }, async (string name, HttpContext http, IFileStorageService files, CancellationToken ct) =>
        {
            var stem = Path.GetFileNameWithoutExtension(name ?? string.Empty);
            if (stem.Length != 32 || !Guid.TryParseExact(stem, "N", out var fileId)) { return Results.NotFound(); }
            var file = await files.OpenReadPublicAsync(fileId, MarketingRules.FileModule, ct);
            if (file is null) { return Results.NotFound(); }
            http.Response.Headers.CacheControl = "public, max-age=31536000, immutable";
            http.Response.Headers["X-Content-Type-Options"] = "nosniff";
            return Results.File(file.Content, file.ContentType, enableRangeProcessing: true);
        }).AllowAnonymous();
    }
}
