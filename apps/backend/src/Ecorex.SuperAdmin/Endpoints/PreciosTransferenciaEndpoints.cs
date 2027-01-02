using Ecorex.Application.PreciosTransferencia;
using Ecorex.Application.Storage;

namespace Ecorex.SuperAdmin.Endpoints;

/// <summary>
/// Descargas de Precios de Transferencia. El cliente solo tiene permitido lo que cuelga de /pt-portal: nada de este modulo
/// enlaza a /archivo/{id}, que entrega cualquier archivo de la empresa a quien conozca su id.
/// </summary>
public static class PreciosTransferenciaEndpoints
{
    public static void MapPreciosTransferencia(this IEndpointRouteBuilder app)
    {
        app.MapGet("/pt-portal/archivo/{id:guid}", async (Guid id, HttpContext http, IPtFormulariosService formularios, CancellationToken ct)
            => Entregar(http, await formularios.ArchivoAsync(id, http.Connection.RemoteIpAddress?.ToString(), ct))).RequireAuthorization("TenantMember");
        app.MapGet("/pt-portal/plantilla/{encargoId:guid}", async (Guid encargoId, HttpContext http, IPtFormulariosService formularios, CancellationToken ct)
            => Entregar(http, await formularios.PlantillaAsync(encargoId, ct))).RequireAuthorization("TenantMember");
        // Enlace personal de 15 minutos: el servicio comprueba persona, encargo y vencimiento, y lo anota antes de entregar (RN-PT-97).
        app.MapGet("/pt-portal/entregable/{id:guid}", async (Guid id, HttpContext http, IPtFormulariosService formularios, CancellationToken ct)
            => Entregar(http, await formularios.DescargarAsync(id, http.Connection.RemoteIpAddress?.ToString(), ct), "El enlace venci\u00f3 o no es suyo. Vuelva al portal y pida otro.")).RequireAuthorization("TenantMember");
        // Fuera de /pt-portal: es de la firma y el invitado externo no lo alcanza. El servicio exige ademas un rol del modulo.
        app.MapGet("/precios-transferencia/paquete/{id:guid}", async (Guid id, HttpContext http, IPtEncargosService encargos, CancellationToken ct)
            => Entregar(http, await encargos.PaqueteArchivoAsync(id, ct))).RequireAuthorization("TenantMember");
        app.MapGet("/precios-transferencia/documento/{id:guid}", async (Guid id, bool? maestro, HttpContext http, IPtEncargosService encargos, CancellationToken ct)
            => Entregar(http, await encargos.DocumentoWordAsync(id, ct, maestro == true))).RequireAuthorization("TenantMember");
        app.MapGet("/precios-transferencia/pais-por-pais/{id:guid}", async (Guid id, HttpContext http, IPtEncargosService encargos, CancellationToken ct)
            => Entregar(http, await encargos.CbcExcelAsync(id, ct))).RequireAuthorization("TenantMember");
        app.MapGet("/precios-transferencia/pais-por-pais/{id:guid}/xml", async (Guid id, HttpContext http, IPtEncargosService encargos, CancellationToken ct)
            => Entregar(http, await encargos.CbcXmlAsync(id, ct))).RequireAuthorization("TenantMember");
    }

    private static IResult Entregar(HttpContext http, FileStorageStream? f, string? siNo = null)
    {
        // Sin permiso responde igual que si no existiera: no confirma que el id es de otro cliente.
        if (f is null) { return siNo is null ? Results.NotFound() : Results.Text(siNo, "text/plain", System.Text.Encoding.UTF8, StatusCodes.Status404NotFound); }
        http.Response.Headers.CacheControl = "private, no-store";
        http.Response.Headers.XContentTypeOptions = "nosniff";
        return Results.File(f.Content, f.ContentType, f.FileName);
    }
}
