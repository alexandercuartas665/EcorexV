using Ecorex.Application.PreciosTransferencia;

namespace Ecorex.SuperAdmin.Endpoints;

/// <summary>
/// Descargas de Precios de Transferencia. El cliente solo tiene permitido lo que cuelga de /pt-portal: nada de este modulo
/// enlaza a /archivo/{id}, que entrega cualquier archivo de la empresa a quien conozca su id.
/// </summary>
public static class PreciosTransferenciaEndpoints
{
    public static void MapPreciosTransferencia(this IEndpointRouteBuilder app)
        => app.MapGet("/pt-portal/archivo/{id:guid}", async (Guid id, HttpContext http, IPtFormulariosService formularios, CancellationToken ct) =>
        {
            // Sin permiso responde igual que si no existiera: no confirma que el id es de otro cliente.
            if (await formularios.ArchivoAsync(id, ct) is not { } f) { return Results.NotFound(); }
            http.Response.Headers.CacheControl = "private, no-store";
            http.Response.Headers.XContentTypeOptions = "nosniff";
            return Results.File(f.Content, f.ContentType, f.FileName);
        }).RequireAuthorization("TenantMember");
}
