using Ecorex.Application.Auth;
using Microsoft.AspNetCore.StaticAssets;

namespace Ecorex.SuperAdmin.Auth;

/// <summary>
/// Cierra la aplicacion para los usuarios externos (ADR-0270): solo consultan su portal y lo comun que hace falta para
/// que una pagina funcione. Es una lista de lo permitido, asi que una ruta nueva nace cerrada para ellos. Las paginas
/// se piden siempre por aqui, tambien al navegar dentro de la aplicacion: el enrutador se ejecuta en el servidor.
/// </summary>
public static class ExternalAccessMiddleware
{
    // Ingreso y salida, y el canal de las paginas interactivas.
    private static readonly PathString[] Common =
    [
        "/_blazor", "/_framework", "/auth/login", "/auth/logout", "/auth/empresa", "/auth/forgot", "/auth/reset",
        "/login", "/elegir-empresa", "/recuperar", "/restablecer", "/connect/google", "/signin-google", "/Error"
    ];

    public static bool IsAllowed(ExternalPortal? portal, string method, PathString path)
        => Common.Any(common => path.StartsWithSegments(common))
            || (portal is not null && (HttpMethods.IsGet(method) || HttpMethods.IsHead(method))
                && path.StartsWithSegments(portal.RoutePrefix));

    /// <summary>Va justo despues de UseAuthentication, antes de cualquier modulo.</summary>
    public static IApplicationBuilder UseExternalAccess(this IApplicationBuilder app)
    {
        var portals = app.ApplicationServices.GetRequiredService<ExternalPortalRegistry>();
        return app.Use((context, next) =>
        {
            if (context.User.FindFirst(ExternalAccessRules.ClaimType)?.Value is not { } key) { return next(context); }

            var portal = portals.Find(key);
            if (IsAllowed(portal, context.Request.Method, context.Request.Path)
                || context.GetEndpoint()?.Metadata.GetMetadata<StaticAssetDescriptor>() is not null)
            {
                return next(context);
            }

            // Una pagina lleva al portal; lo demas (datos, descargas, canales en vivo) se niega.
            if (portal is not null && HttpMethods.IsGet(context.Request.Method)
                && context.Request.Headers.Accept.ToString().Contains("text/html", StringComparison.OrdinalIgnoreCase))
            {
                context.Response.Redirect(portal.RoutePrefix);
            }
            else
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
            }
            return Task.CompletedTask;
        });
    }
}
