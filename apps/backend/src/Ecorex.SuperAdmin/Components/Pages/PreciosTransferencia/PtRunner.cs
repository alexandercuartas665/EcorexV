using System.Globalization;
using Ecorex.Application.PreciosTransferencia;
using Ecorex.SuperAdmin.Auth;

namespace Ecorex.SuperAdmin.Components.Pages.PreciosTransferencia;

/// <summary>
/// Ejecuta cada operacion de Precios de Transferencia (ADR-0264) en un scope de DI propio con el tenant del usuario
/// (patron ADR-0138): la pantalla no comparte el DbContext del circuito.
/// </summary>
public sealed class PtRunner(IServiceScopeFactory scopes, Guid tenantId, Guid userId)
{
    public async Task<T> Run<T>(Func<IPtParametrosService, Task<T>> action)
    {
        using var ambient = AmbientTenantContext.Begin(tenantId, userId);
        await using var scope = scopes.CreateAsyncScope();
        return await action(scope.ServiceProvider.GetRequiredService<IPtParametrosService>());
    }
}

/// <summary>Formatos de pantalla del modulo (es-CO).</summary>
public static class PtFmt
{
    public static string Fecha(DateOnly? d) => d is DateOnly x ? x.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture) : "\u2014";

    public static string Fecha(DateTimeOffset? d)
    {
        if (d is not DateTimeOffset x) { return "\u2014"; }
        DateTimeOffset local;
        try { local = TimeZoneInfo.ConvertTimeBySystemTimeZoneId(x, "America/Bogota"); }
        catch (TimeZoneNotFoundException) { local = x.ToOffset(TimeSpan.FromHours(-5)); }
        return local.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
    }
}
