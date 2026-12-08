using Ecorex.Application.Medios;
using Ecorex.SuperAdmin.Auth;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Net.Http.Headers;

namespace Ecorex.SuperAdmin.Endpoints;

/// <summary>
/// Subida por ENLACE para agentes con codigo (ADR-0228): el protocolo MCP no transporta archivos, asi que la IA pide
/// un enlace con la herramienta solicitar_subida y lo usa aqui (la persona usa la pagina /subir/{token}).
/// - PUT  /api/subir/{token}  cuerpo = el binario; nombre en ?nombre= o en el encabezado X-File-Name.
/// - POST /api/subir/{token}  multipart/form-data con uno o varios archivos.
/// Sin sesion: el acceso lo gobierna el token (Data Protection, proposito propio, vence, tope de archivos). Descifrar
/// el token es la UNICA lectura sin tenant; luego AmbientTenantContext.Begin + scope DI propio, y el filtro global aisla
/// todo lo demas. Tope por IP en el limitador global (Program.cs). Responde JSON con lo subido y lo que fallo.
/// </summary>
public static class MediaUploadEndpoints
{
    public const string Route = "/api/subir/{token}";

    /// <summary>Tope del cuerpo de la peticion: el video mas grande de la biblioteca mas holgura del multipart.</summary>
    private const long MaxBody = 520L * 1024 * 1024;

    public static WebApplication MapMediaUploadEndpoints(this WebApplication app)
    {
        app.MapPut(Route, (string token, HttpContext http, IServiceScopeFactory scopes, CancellationToken ct) =>
                HandleAsync(token, http, scopes, multipart: false, ct))
            .DisableAntiforgery().AllowAnonymous().WithTags("medios");
        app.MapPost(Route, (string token, HttpContext http, IServiceScopeFactory scopes, CancellationToken ct) =>
                HandleAsync(token, http, scopes, multipart: true, ct))
            .DisableAntiforgery().AllowAnonymous().WithTags("medios");
        return app;
    }

    private static async Task<IResult> HandleAsync(string token, HttpContext http, IServiceScopeFactory scopes, bool multipart,
        CancellationToken ct)
    {
        http.Response.Headers["X-Content-Type-Options"] = "nosniff";
        http.Response.Headers.CacheControl = "no-store";

        UploadTicket ticket;
        using (var probe = scopes.CreateScope())
        {
            var (t, motivo) = probe.ServiceProvider.GetRequiredService<IMediaIntakeService>().LeerEnlace(token);
            if (t is null) { return Results.Json(new { ok = false, error = motivo }, statusCode: StatusCodes.Status400BadRequest); }
            ticket = t;
        }

        var size = http.Features.Get<IHttpMaxRequestBodySizeFeature>();
        if (size is { IsReadOnly: false }) { size.MaxRequestBodySize = MaxBody; }

        using var ambient = AmbientTenantContext.Begin(ticket.TenantId, ticket.PlatformUserId);
        using var scope = scopes.CreateScope();
        var intake = scope.ServiceProvider.GetRequiredService<IMediaIntakeService>();

        var subidos = new List<object>();
        var errores = new List<object>();
        try
        {
            if (multipart)
            {
                if (!MediaTypeHeaderValue.TryParse(http.Request.ContentType, out var mt) || !mt.MediaType.Equals("multipart/form-data", StringComparison.OrdinalIgnoreCase))
                {
                    return Results.Json(new { ok = false, error = "Usa multipart/form-data con el archivo (o PUT con el binario en el cuerpo)." },
                        statusCode: StatusCodes.Status415UnsupportedMediaType);
                }
                var boundary = HeaderUtilities.RemoveQuotes(mt.Boundary).Value;
                if (string.IsNullOrWhiteSpace(boundary) || boundary.Length > 200)
                {
                    return Results.Json(new { ok = false, error = "El multipart no trae boundary valido." }, statusCode: StatusCodes.Status400BadRequest);
                }
                var reader = new MultipartReader(boundary, http.Request.Body);
                MultipartSection? section;
                var vistos = 0;
                while ((section = await reader.ReadNextSectionAsync(ct)) is not null)
                {
                    if (!ContentDispositionHeaderValue.TryParse(section.ContentDisposition, out var cd) || !cd.IsFileDisposition()) { continue; }
                    if (++vistos > IMediaIntakeService.MaxArchivosPorEnlace) { break; }
                    var nombre = cd.FileNameStar.HasValue ? cd.FileNameStar.Value : cd.FileName.Value;
                    var res = await intake.SubirConEnlaceAsync(token, section.Body, nombre, section.ContentType, ct);
                    Collect(res, nombre, subidos, errores);
                }
                if (vistos == 0)
                {
                    return Results.Json(new { ok = false, error = "El formulario no trae ningun archivo." }, statusCode: StatusCodes.Status400BadRequest);
                }
            }
            else
            {
                var nombre = http.Request.Query["nombre"].ToString();
                if (string.IsNullOrWhiteSpace(nombre)) { nombre = http.Request.Headers["X-File-Name"].ToString(); }
                var res = await intake.SubirConEnlaceAsync(token, http.Request.Body, nombre, http.Request.ContentType, ct);
                Collect(res, nombre, subidos, errores);
            }
        }
        catch (BadHttpRequestException ex) when (ex.StatusCode == StatusCodes.Status413PayloadTooLarge)
        {
            return Results.Json(new { ok = false, error = "El archivo es demasiado grande." }, statusCode: StatusCodes.Status413PayloadTooLarge);
        }

        var estado = await intake.VerEnlaceAsync(token, ct);
        var body = new { ok = subidos.Count > 0, enlace = ticket.Id, subidos, errores, restantes = estado.Restantes };
        return Results.Json(body, statusCode: subidos.Count > 0 ? StatusCodes.Status200OK : StatusCodes.Status400BadRequest);
    }

    private static void Collect(MediaIntakeResult res, string? nombre, List<object> subidos, List<object> errores)
    {
        if (res.Ok && res.Item is { } i)
        {
            subidos.Add(new
            {
                id = i.Id,
                destino = MediaDestinos.Key(i.Destino),
                nombre = i.Nombre,
                tipo = i.Tipo,
                url = i.Url,
                ancho = i.Ancho,
                alto = i.Alto,
            });
        }
        else
        {
            errores.Add(new { archivo = string.IsNullOrWhiteSpace(nombre) ? null : nombre, error = res.Error });
        }
    }
}
