using System.Globalization;
using System.Security.Claims;
using Ecorex.Application.Historicos;
using Ecorex.Domain.Entities;
using Ecorex.SuperAdmin.Auth;

namespace Ecorex.SuperAdmin.Components.Pages.Pronosticos;

/// <summary>Cada operacion del modulo en su propio scope, con el tenant de la persona (mismo patron que MttoRunner).</summary>
public sealed class PronosticoRunner(IServiceScopeFactory scopes, Guid tenantId, Guid userId)
{
    public Guid UserId => userId;

    public static PronosticoRunner De(ClaimsPrincipal user, IServiceScopeFactory scopes)
    {
        Guid.TryParse(user.FindFirst("tenant_id")?.Value, out var t);
        Guid.TryParse(user.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var u);
        return new PronosticoRunner(scopes, t, u);
    }

    public Task<T> Hist<T>(Func<IHistoricoService, Task<T>> accion) => En(accion);

    public async Task<T> En<TServicio, T>(Func<TServicio, Task<T>> accion) where TServicio : notnull
    {
        using var ambient = AmbientTenantContext.Begin(tenantId, userId);
        await using var scope = scopes.CreateAsyncScope();
        return await accion(scope.ServiceProvider.GetRequiredService<TServicio>());
    }
}

/// <summary>Textos y formatos de pantalla (es-CO).</summary>
public static class PronosticoFmt
{
    public static readonly CultureInfo Co = CultureInfo.GetCultureInfo("es-CO");

    public static string N(long v) => v.ToString("#,##0", Co);

    /// <summary>"12 millones", "4,8 millones" o el numero tal cual.</summary>
    public static string Corto(long v) => v >= 1_000_000 ? (v / 1_000_000m).ToString("0.#", Co) + (v == 1_000_000 ? " mill\u00f3n" : " millones") : N(v);

    public static string Mes(DateOnly d) => d.ToString("MMM yyyy", Co);

    public static string Pct(long parte, long total)
        => (total <= 0 ? 0 : Math.Clamp(parte * 100m / total, parte > 0 ? 0.5m : 0, 100)).ToString("0.##", CultureInfo.InvariantCulture);

    public static (string Texto, string Tono) Estado(HistoricoCargaEstado e) => e switch
    {
        HistoricoCargaEstado.Revisando => ("Leyendo el archivo", "t-blue"),
        HistoricoCargaEstado.Revisada => ("Por confirmar", "t-amber"),
        HistoricoCargaEstado.EnCola => ("En espera", "t-blue"),
        HistoricoCargaEstado.Cargando => ("Cargando", "t-blue"),
        HistoricoCargaEstado.Lista => ("Lista", "t-green"),
        HistoricoCargaEstado.Fallida => ("Se detuvo", "t-rose"),
        _ => ("Cancelada", "t-slate")
    };
}
