using System.Globalization;
using Ecorex.Application.PreciosTransferencia;
using Ecorex.Domain.Entities;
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

    /// <summary>Clientes y encargos (ADR-0266).</summary>
    public async Task<T> Enc<T>(Func<IPtEncargosService, Task<T>> action)
    {
        using var ambient = AmbientTenantContext.Begin(tenantId, userId);
        await using var scope = scopes.CreateAsyncScope();
        return await action(scope.ServiceProvider.GetRequiredService<IPtEncargosService>());
    }

    /// <summary>Flujos, tablero y conceptos del modulo (ADR-0268).</summary>
    public async Task<T> Kit<T>(Func<IPtKitService, Task<T>> action)
    {
        using var ambient = AmbientTenantContext.Begin(tenantId, userId);
        await using var scope = scopes.CreateAsyncScope();
        return await action(scope.ServiceProvider.GetRequiredService<IPtKitService>());
    }

    /// <summary>Preferencias de pantalla del usuario.</summary>
    public async Task<T> Prefs<T>(Func<Ecorex.Application.Preferences.IUserTablePrefsService, Task<T>> action)
    {
        using var ambient = AmbientTenantContext.Begin(tenantId, userId);
        await using var scope = scopes.CreateAsyncScope();
        return await action(scope.ServiceProvider.GetRequiredService<Ecorex.Application.Preferences.IUserTablePrefsService>());
    }

    /// <summary>Formularios de captura y compuerta C-ARR (ADR-0269).</summary>
    public async Task<T> Form<T>(Func<IPtFormulariosService, Task<T>> action)
    {
        using var ambient = AmbientTenantContext.Begin(tenantId, userId);
        await using var scope = scopes.CreateAsyncScope();
        return await action(scope.ServiceProvider.GetRequiredService<IPtFormulariosService>());
    }
}

/// <summary>Formatos de pantalla del modulo (es-CO).</summary>
public static class PtFmt
{
    public static string Fecha(DateOnly? d) => d is DateOnly x ? x.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture) : "\u2014";

    public static string Fecha(DateTimeOffset? d) => Local(d, "dd/MM/yyyy");
    public static string FechaHora(DateTimeOffset? d) => Local(d, "dd/MM/yyyy HH:mm");

    private static string Local(DateTimeOffset? d, string formato)
    {
        if (d is not DateTimeOffset x) { return "\u2014"; }
        DateTimeOffset local;
        try { local = TimeZoneInfo.ConvertTimeBySystemTimeZoneId(x, "America/Bogota"); }
        catch (TimeZoneNotFoundException) { local = x.ToOffset(TimeSpan.FromHours(-5)); }
        return local.ToString(formato, CultureInfo.InvariantCulture);
    }

    private static readonly CultureInfo Co = CultureInfo.GetCultureInfo("es-CO");

    /// <summary>Numero sin decimales con separador de miles; vacio si es cero (para campos de captura).</summary>
    public static string Campo(decimal? n) => n is null or 0 ? string.Empty : Num(n.Value);
    public static string Num(decimal n) => Math.Round(n, MidpointRounding.AwayFromZero).ToString("N0", Co);
    public static string Pesos(decimal n) => "$ " + Num(n);
    public static string Uvt(decimal n) => "$ " + n.ToString("#,##0.##", Co);

    public static string Tono(PtEncargoEstado e) => e switch
    {
        PtEncargoEstado.EnRecoleccion or PtEncargoEstado.EnRevisionCalidad or PtEncargoEstado.Suspendido => "t-amber",
        PtEncargoEstado.EnValidacion or PtEncargoEstado.EmisionAprobada => "t-violet",
        PtEncargoEstado.ArranqueAprobado or PtEncargoEstado.EnElaboracion => "t-blue",
        PtEncargoEstado.Entregado => "t-green",
        PtEncargoEstado.Cancelado => "t-rose",
        _ => "t-slate",
    };

    public static (string Tono, string Texto) Programa(PtProgramaEstado e) => e switch
    {
        PtProgramaEstado.Programada => ("t-violet", "Programada"),
        PtProgramaEstado.Pausada => ("t-slate", "Pausada"),
        PtProgramaEstado.Disparada => ("t-blue", "Disparada"),
        PtProgramaEstado.Cumplida => ("t-green", "Cumplida"),
        PtProgramaEstado.PorRevisar => ("t-amber", "Por revisar"),
        _ => ("t-slate", "Omitida"),
    };

    public static string Tono(PtFormEstado e) => e switch
    {
        PtFormEstado.EnDiligenciamiento => "t-amber",
        PtFormEstado.Enviado => "t-blue",
        PtFormEstado.Devuelto => "t-rose",
        PtFormEstado.Aceptado => "t-green",
        _ => "t-slate",
    };

    /// <summary>Color estable por cliente para distinguirlo en las listas.</summary>
    public static string Color(string nit) => Colores[(nit.Length == 0 ? 0 : nit[^1]) % Colores.Length];
    private static readonly string[] Colores = ["#2563EB", "#E11D48", "#16A34A", "#C77A06", "#7C3AED", "#0891B2", "#64748B", "#DB2777", "#0EA5E9", "#84CC16"];
}
