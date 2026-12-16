using Ecorex.Application.Directorio.CargaMasiva;
using Ecorex.SuperAdmin.Auth;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Net.Http.Headers;

namespace Ecorex.SuperAdmin.Endpoints;

/// <summary>
/// Carga masiva de contactos por ENLACE (ADR-0247), para agentes con codigo y sistemas externos (la persona usa la pagina
/// /subir-contactos/{token}).
/// - PUT  /api/contactos/carga/{token}             cuerpo = el archivo (CSV, Excel o JSON); nombre en ?nombre= o X-File-Name.
/// - POST /api/contactos/carga/{token}             igual, o multipart/form-data con un archivo.
/// - GET  /api/contactos/carga/{token}             en que va (simulacion, avance, resultado).
/// - GET  /api/contactos/carga/{token}/errores.csv filas que no entran, para corregir.
/// Subir solo SIMULA: guardar exige confirmar desde la herramienta, con los permisos del usuario. Sin sesion: el acceso lo
/// gobierna el token. Descifrarlo es la unica lectura sin empresa; luego todo corre con la del enlace.
/// </summary>
public static class ContactBulkEndpoints
{
    public const string Route = "/api/contactos/carga/{token}";

    public static WebApplication MapContactBulkEndpoints(this WebApplication app)
    {
        app.MapPut(Route, SubirAsync).DisableAntiforgery().AllowAnonymous().WithTags("contactos");
        app.MapPost(Route, SubirAsync).DisableAntiforgery().AllowAnonymous().WithTags("contactos");
        app.MapGet(Route, (string token, HttpContext http, IServiceScopeFactory scopes, CancellationToken ct) =>
            ConEnlaceAsync(token, http, scopes, paraSubir: false, async (svc, ticket) =>
                await svc.VerAsync(ticket.CargaId, ct) is { } v ? Results.Json(ContactBulkSalida.Estado(v)) : Falla("El enlace no es valido.", 404)))
            .AllowAnonymous().WithTags("contactos");
        app.MapGet(Route + "/errores.csv", (string token, HttpContext http, IServiceScopeFactory scopes, CancellationToken ct) =>
            ConEnlaceAsync(token, http, scopes, paraSubir: false, async (svc, ticket) =>
                await svc.ReporteAsync(ticket.CargaId, ct) is { } csv ? Results.File(csv, "text/csv; charset=utf-8", "contactos-por-corregir.csv") : Falla("El enlace no es valido.", 404)))
            .AllowAnonymous().WithTags("contactos");
        return app;
    }

    private static Task<IResult> SubirAsync(string token, HttpContext http, IServiceScopeFactory scopes, CancellationToken ct)
        => ConEnlaceAsync(token, http, scopes, paraSubir: true, async (svc, ticket) =>
        {
            var tope = http.Features.Get<IHttpMaxRequestBodySizeFeature>();
            if (tope is { IsReadOnly: false }) { tope.MaxRequestBodySize = ContactBulkArchivo.TopeBytes + 1024 * 1024; }
            try
            {
                var (cuerpo, nombre, problema) = await ArchivoAsync(http.Request, ct);
                if (cuerpo is null) { return Falla(problema!, 400); }
                var (vista, error) = await svc.SubirAsync(ticket, cuerpo, nombre, ct);
                return vista is null ? Falla(error!, 400) : Results.Json(ContactBulkSalida.Estado(vista));
            }
            catch (BadHttpRequestException ex) when (ex.StatusCode == StatusCodes.Status413PayloadTooLarge)
            {
                return Falla("El archivo es demasiado grande.", 413);
            }
        });

    /// <summary>El archivo: el cuerpo tal cual o, si es multipart, su primer archivo.</summary>
    private static async Task<(Stream? Cuerpo, string? Nombre, string? Problema)> ArchivoAsync(HttpRequest req, CancellationToken ct)
    {
        if (!MediaTypeHeaderValue.TryParse(req.ContentType, out var mt) || !mt.MediaType.Equals("multipart/form-data", StringComparison.OrdinalIgnoreCase))
        {
            var nombre = req.Query["nombre"].ToString();
            return (req.Body, string.IsNullOrWhiteSpace(nombre) ? req.Headers["X-File-Name"].ToString() : nombre, null);
        }
        var limite = HeaderUtilities.RemoveQuotes(mt.Boundary).Value;
        if (string.IsNullOrWhiteSpace(limite) || limite.Length > 200) { return (null, null, "El multipart no trae boundary valido."); }
        var lector = new MultipartReader(limite, req.Body);
        while (await lector.ReadNextSectionAsync(ct) is { } parte)
        {
            if (ContentDispositionHeaderValue.TryParse(parte.ContentDisposition, out var cd) && cd.IsFileDisposition())
            {
                return (parte.Body, cd.FileNameStar.HasValue ? cd.FileNameStar.Value : HeaderUtilities.RemoveQuotes(cd.FileName).Value, null);
            }
        }
        return (null, null, "El formulario no trae ningun archivo.");
    }

    private static async Task<IResult> ConEnlaceAsync(string token, HttpContext http, IServiceScopeFactory scopes, bool paraSubir,
        Func<IContactBulkImportService, ContactBulkTicket, Task<IResult>> hacer)
    {
        http.Response.Headers["X-Content-Type-Options"] = "nosniff";
        http.Response.Headers.CacheControl = "no-store";
        ContactBulkTicket ticket;
        using (var s = scopes.CreateScope())
        {
            var (t, motivo) = s.ServiceProvider.GetRequiredService<IContactBulkImportService>().LeerEnlace(token, paraSubir);
            if (t is null) { return Falla(motivo!, 400); }
            ticket = t;
        }
        using var ambiente = AmbientTenantContext.Begin(ticket.TenantId, ticket.PlatformUserId);
        using var scope = scopes.CreateScope();
        return await hacer(scope.ServiceProvider.GetRequiredService<IContactBulkImportService>(), ticket);
    }

    private static IResult Falla(string error, int codigo) => Results.Json(new { ok = false, error }, statusCode: codigo);
}
