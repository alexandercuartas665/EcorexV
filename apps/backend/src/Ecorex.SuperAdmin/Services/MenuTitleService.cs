using Ecorex.Application.Common;
using Ecorex.Application.MenuConfig;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.SuperAdmin.Services;

/// <summary>
/// Titulo de una pantalla segun el nombre que el tenant le dio en el MENU (Administrador de Menu). Resuelve la
/// vista del usuario igual que NavMenu (la asignada o la IsDefault del tenant) en un scope AISLADO (no toca el
/// DbContext del circuito, que la pagina usa en paralelo). Si no se puede resolver devuelve null y la pagina
/// usa su titulo fijo.
/// </summary>
public sealed class MenuTitleService
{
    private readonly IServiceScopeFactory _scopes;
    private readonly AuthenticationStateProvider _auth;
    private readonly ILogger<MenuTitleService> _logger;

    public MenuTitleService(IServiceScopeFactory scopes, AuthenticationStateProvider auth, ILogger<MenuTitleService> logger)
    {
        _scopes = scopes;
        _auth = auth;
        _logger = logger;
    }

    /// <summary>Nombre del elemento del menu del usuario cuya ruta es <paramref name="route"/>; null si no esta.</summary>
    public async Task<string?> ForRouteAsync(string route, CancellationToken cancellationToken = default)
    {
        try
        {
            var user = (await _auth.GetAuthenticationStateAsync()).User;
            if (!Guid.TryParse(user.FindFirst("tenant_id")?.Value, out var tenantId)) { return null; }

            await using var scope = _scopes.CreateAsyncScope();
            Guid? viewId = null;
            if (Guid.TryParse(user.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value, out var platformUserId))
            {
                var db = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();
                viewId = await db.TenantUsers.AsNoTracking()
                    .Where(u => u.PlatformUserId == platformUserId)
                    .Select(u => u.MenuViewId)
                    .FirstOrDefaultAsync(cancellationToken);
            }
            var menu = await scope.ServiceProvider.GetRequiredService<IMenuConfigService>()
                .GetMenuForTenantUserAsync(tenantId, viewId, cancellationToken);
            return MenuItemTitle.Find(menu, route);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex, "No se pudo resolver el titulo del menu para {Route}.", route);
            return null;
        }
    }
}
