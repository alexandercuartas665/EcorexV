using System.Globalization;
using System.Security.Claims;
using Ecorex.Application.Historicos;
using Ecorex.Domain.Entities;
using Ecorex.SuperAdmin.Auth;
using Ecorex.SuperAdmin.Components.Pages.Mantenimientos;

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

    /// <summary>La hora con la que se muestran las corridas.</summary>
    public static readonly TimeZoneInfo Zona = ZonaDe("America/Bogota");

    private static TimeZoneInfo ZonaDe(string id)
    {
        try { return TimeZoneInfo.FindSystemTimeZoneById(id); }
        catch (TimeZoneNotFoundException) { return TimeZoneInfo.CreateCustomTimeZone(id, TimeSpan.FromHours(-5), id, id); }
    }

    public static string N(long v) => v.ToString("#,##0", Co);

    /// <summary>"12 millones", "4,8 millones" o el numero tal cual.</summary>
    public static string Corto(long v) => v >= 1_000_000 ? (v / 1_000_000m).ToString("0.#", Co) + (v == 1_000_000 ? " mill\u00f3n" : " millones") : N(v);

    public static string Mes(DateOnly d) => d.ToString("MMM yyyy", Co);

    public static string Pct(long parte, long total)
        => (total <= 0 ? 0 : Math.Clamp(parte * 100m / total, parte > 0 ? 0.5m : 0, 100)).ToString("0.##", CultureInfo.InvariantCulture);

    /// <summary>"de hoy", "de ayer" o "hace 9 dias".</summary>
    public static string Hace(int dias) => dias switch { 0 => "de hoy", 1 => "de ayer", _ => $"hace {N(dias)} d\u00edas" };

    /// <summary>Que dato esta viejo, de cuando es y a cuantos articulos afecta.</summary>
    public static string DatosViejos(ExistenciaDto e)
    {
        var viejas = e.Bodegas.Where(b => b.Viejo).ToList();
        var de = viejas.Count == 1 && viejas[0].Nombre is { } n ? $"Las existencias de {n} son" : viejas.Count > 1 ? $"Las existencias de {N(viejas.Count)} bodegas son" : "Las existencias son";
        var cuando = viejas.Count > 1 ? $"de hace {N(viejas.Min(b => b.Dias))} d\u00edas o m\u00e1s" : $"del {MttoFmt.Fecha(viejas[0].Dato)}";
        return $"{de} {cuando}. La compra sugerida de {N(e.ArticulosViejos)} {(e.ArticulosViejos == 1 ? "art\u00edculo" : "art\u00edculos")} puede estar equivocada.";
    }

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
