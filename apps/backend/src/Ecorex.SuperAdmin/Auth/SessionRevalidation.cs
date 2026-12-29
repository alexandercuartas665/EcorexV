using System.Security.Claims;
using Ecorex.Application.Auth;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Server.Circuits;
using Microsoft.Extensions.Caching.Memory;

namespace Ecorex.SuperAdmin.Auth;

/// <summary>
/// La cookie dura hasta 30 dias: aqui se comprueba cada minuto que su duena siga activa. Lo usan las peticiones
/// (<see cref="ValidateCookieAsync"/>) y las paginas abiertas (<see cref="SessionCircuitHandler"/>).
/// </summary>
public sealed class SessionRevalidator(IServiceScopeFactory scopes, IMemoryCache cache, ILogger<SessionRevalidator> logger)
{
    public static readonly TimeSpan Interval = TimeSpan.FromMinutes(1);

    /// <summary>
    /// Principal vigente (el mismo, o uno con los roles al dia), o null si la sesion ya no vale. Si la base no responde
    /// se conserva la sesion: una caida corta no debe sacar a todo el mundo.
    /// </summary>
    public async Task<ClaimsPrincipal?> CheckAsync(ClaimsPrincipal principal, CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(principal.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var userId)) { return null; }
        var tenantId = Guid.TryParse(principal.FindFirst("tenant_id")?.Value, out var tid) ? tid : (Guid?)null;
        var key = (typeof(SessionRevalidator), userId, tenantId);
        if (!cache.TryGetValue(key, out SessionAccess? access))
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                access = await scope.ServiceProvider.GetRequiredService<ISessionAccessService>().GetAsync(userId, tenantId, cancellationToken);
            }
            catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
            {
                logger.LogWarning(ex, "No se pudo revalidar la sesion; se conserva hasta el proximo intento.");
                return principal;
            }
            // Un "no" no se guarda: quien es reactivado puede volver a entrar de inmediato.
            if (access is not null) { cache.Set(key, access, Interval); }
        }
        return access is null ? null : WithCurrentRoles(principal, access);
    }

    /// <summary>El mismo principal si sus roles no cambiaron; si cambiaron, uno nuevo con los vigentes.</summary>
    public static ClaimsPrincipal WithCurrentRoles(ClaimsPrincipal principal, SessionAccess access)
    {
        var platformRole = access.PlatformRole?.ToString();
        var tenantRole = access.TenantRole?.ToString();
        if (principal.FindFirst("platform_role")?.Value == platformRole && principal.FindFirst("tenant_role")?.Value == tenantRole
            && PortalOf(principal) == access.ExternalPortal)
        {
            return principal;
        }
        var claims = principal.Claims.Where(c => c.Type is not ("platform_role" or "tenant_role" or ExternalAccessRules.ClaimType)).ToList();
        if (platformRole is not null) { claims.Add(new Claim("platform_role", platformRole)); }
        if (tenantRole is not null) { claims.Add(new Claim("tenant_role", tenantRole)); }
        if (access.ExternalPortal is not null) { claims.Add(new Claim(ExternalAccessRules.ClaimType, access.ExternalPortal)); }
        return new ClaimsPrincipal(new ClaimsIdentity(claims, principal.Identity?.AuthenticationType));
    }

    /// <summary>Portal al que esta limitada la sesion (ADR-0270), o null si es de un usuario interno.</summary>
    public static string? PortalOf(ClaimsPrincipal principal) => principal.FindFirst(ExternalAccessRules.ClaimType)?.Value;

    public static async Task ValidateCookieAsync(CookieValidatePrincipalContext context)
    {
        if (context.Principal is not { } principal) { return; }
        var current = await context.HttpContext.RequestServices.GetRequiredService<SessionRevalidator>()
            .CheckAsync(principal, context.HttpContext.RequestAborted);
        if (current is null)
        {
            context.RejectPrincipal();
            await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        }
        else if (!ReferenceEquals(current, principal))
        {
            context.ReplacePrincipal(current);
            context.ShouldRenew = true;
        }
    }
}

/// <summary>
/// Pagina ya abierta: no vuelve a pasar por la cookie mientras no se navegue. Al perder el acceso, o al pasar de interno
/// a externo (o al reves), se lleva al ingreso o a su nueva pagina de inicio y
/// el servidor deja de atender lo que esa pagina envie, aunque el navegador ignore la redireccion.
/// </summary>
public sealed class SessionCircuitHandler(
    SessionRevalidator revalidator, AuthenticationStateProvider auth, NavigationManager navigation,
    ILogger<SessionCircuitHandler> logger) : CircuitHandler, IDisposable
{
    private readonly CancellationTokenSource _stop = new();
    private volatile bool _ended;
    private string _exit = "/login";

    public override Task OnCircuitOpenedAsync(Circuit circuit, CancellationToken cancellationToken)
    {
        _ = WatchAsync(_stop.Token);
        return Task.CompletedTask;
    }

    public override Task OnConnectionUpAsync(Circuit circuit, CancellationToken cancellationToken)
    {
        if (_ended) { Leave(); }
        return Task.CompletedTask;
    }

    public override Func<CircuitInboundActivityContext, Task> CreateInboundActivityHandler(Func<CircuitInboundActivityContext, Task> next)
        => context => _ended ? Task.CompletedTask : next(context);

    private async Task WatchAsync(CancellationToken stop)
    {
        try
        {
            var user = (await auth.GetAuthenticationStateAsync()).User;
            if (user.Identity?.IsAuthenticated != true) { return; } // paginas publicas
            using var timer = new PeriodicTimer(SessionRevalidator.Interval);
            while (await timer.WaitForNextTickAsync(stop))
            {
                var current = await revalidator.CheckAsync(user, stop);
                if (current is not null && SessionRevalidator.PortalOf(current) == SessionRevalidator.PortalOf(user)) { continue; }
                // Sigue teniendo acceso, pero a otra cosa: la carga completa lo deja en su portal o en su inicio.
                if (current is not null) { _exit = "/inicio"; }
                _ended = true;
                Leave();
                return;
            }
        }
        catch (OperationCanceledException) { /* circuito cerrado */ }
        catch (Exception ex) { logger.LogError(ex, "Se detuvo la revalidacion de la sesion de una pagina abierta."); }
    }

    private void Leave()
    {
        try { navigation.NavigateTo(_exit, forceLoad: true); }
        catch (Exception ex) { logger.LogDebug(ex, "La pagina no pudo salir; sus acciones ya no se atienden."); }
    }

    public void Dispose()
    {
        _stop.Cancel();
        _stop.Dispose();
    }
}
