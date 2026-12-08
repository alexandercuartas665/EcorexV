using System.Globalization;
using Ecorex.Application.Mantenimientos;
using Ecorex.Domain.Entities;
using Ecorex.SuperAdmin.Auth;

namespace Ecorex.SuperAdmin.Components.Pages.Mantenimientos;

/// <summary>
/// Ejecuta cada operacion del modulo de Mantenimientos (ADR-0225) en un scope de DI PROPIO con el tenant del usuario
/// (patron de Formacion / ADR-0138): las pantallas y sus modales nunca comparten el DbContext del circuito, y una
/// escritura rechazada no deja entidades rastreadas para la siguiente.
/// </summary>
public sealed class MttoRunner(IServiceScopeFactory scopes, Guid tenantId, Guid userId)
{
    public async Task<T> Run<T>(Func<IMantenimientoService, Task<T>> action)
    {
        using var ambient = AmbientTenantContext.Begin(tenantId, userId);
        await using var scope = scopes.CreateAsyncScope();
        return await action(scope.ServiceProvider.GetRequiredService<IMantenimientoService>());
    }

    public async Task<T> Cfg<T>(Func<IMantenimientoConfigService, Task<T>> action)
    {
        using var ambient = AmbientTenantContext.Begin(tenantId, userId);
        await using var scope = scopes.CreateAsyncScope();
        return await action(scope.ServiceProvider.GetRequiredService<IMantenimientoConfigService>());
    }

    public async Task<T> Prog<T>(Func<IMttoProgramacionService, Task<T>> action)
    {
        using var ambient = AmbientTenantContext.Begin(tenantId, userId);
        await using var scope = scopes.CreateAsyncScope();
        return await action(scope.ServiceProvider.GetRequiredService<IMttoProgramacionService>());
    }

    public async Task<T> Docs<T>(Func<IMttoDocumentosService, Task<T>> action)
    {
        using var ambient = AmbientTenantContext.Begin(tenantId, userId);
        await using var scope = scopes.CreateAsyncScope();
        return await action(scope.ServiceProvider.GetRequiredService<IMttoDocumentosService>());
    }

    public async Task<T> Kit<T>(Func<IMttoKitService, Task<T>> action)
    {
        using var ambient = AmbientTenantContext.Begin(tenantId, userId);
        await using var scope = scopes.CreateAsyncScope();
        return await action(scope.ServiceProvider.GetRequiredService<IMttoKitService>());
    }
}

/// <summary>Textos y formatos de pantalla del modulo (es-CO). Solo ASCII: tildes con escapes.</summary>
public static class MttoFmt
{
    public static readonly CultureInfo Co = CultureInfo.GetCultureInfo("es-CO");

    public static string Estado(MttoEquipoEstado e) => e switch
    {
        MttoEquipoEstado.Operativo => "Operativo",
        MttoEquipoEstado.EnObservacion => "En observaci\u00f3n",
        MttoEquipoEstado.EnMantenimiento => "En mantenimiento",
        MttoEquipoEstado.FueraDeServicio => "Fuera de servicio",
        _ => e.ToString()
    };

    public static string EstadoTono(MttoEquipoEstado e) => e switch
    {
        MttoEquipoEstado.Operativo => "t-green",
        MttoEquipoEstado.EnObservacion => "t-amber",
        MttoEquipoEstado.EnMantenimiento => "t-blue",
        _ => "t-rose"
    };

    public static string Custodia(MttoCustodia c) => c switch
    {
        MttoCustodia.EnSitio => "En sitio",
        MttoCustodia.PorRecoger => "Por recoger",
        MttoCustodia.EnTaller => "En taller",
        MttoCustodia.ListoParaEntregar => "Listo para entregar",
        _ => c.ToString()
    };

    public static string CustodiaTono(MttoCustodia c) => c switch
    {
        MttoCustodia.EnSitio => "t-slate",
        MttoCustodia.PorRecoger => "t-amber",
        MttoCustodia.EnTaller => "t-blue",
        _ => "t-green"
    };

    public static string CustodiaIcono(MttoCustodia c) => c switch
    {
        MttoCustodia.PorRecoger => "truck",
        MttoCustodia.EnTaller => "wrench",
        MttoCustodia.ListoParaEntregar => "send",
        _ => "mappin"
    };

    public static string Movimiento(MttoMovimientoTipo t) => t switch
    {
        MttoMovimientoTipo.Recepcion => "Recibido en el taller",
        MttoMovimientoTipo.RecogidaProgramada => "Recogida programada",
        MttoMovimientoTipo.Recogida => "Recogido en sitio",
        MttoMovimientoTipo.RecogidaCancelada => "Recogida cancelada",
        MttoMovimientoTipo.ListoParaEntregar => "Listo para entregar",
        MttoMovimientoTipo.Entrega => "Entregado",
        _ => t.ToString()
    };

    /// <summary>Fecha y hora local (Bogota) de un movimiento.</summary>
    /// <summary>Tamano de archivo legible (KB / MB).</summary>
    public static string Tamano(long bytes) => bytes switch
    {
        < 1024 => bytes + " B",
        < 1024 * 1024 => (bytes / 1024d).ToString("0", Co) + " KB",
        _ => (bytes / (1024d * 1024d)).ToString("0.0", Co) + " MB"
    };

    public static string FechaHora(DateTimeOffset d)
    {
        DateTimeOffset local;
        try { local = TimeZoneInfo.ConvertTimeBySystemTimeZoneId(d, "America/Bogota"); }
        catch (TimeZoneNotFoundException) { local = d.ToOffset(TimeSpan.FromHours(-5)); }
        return local.ToString("dd MMM yyyy HH:mm", Co);
    }

    /// <summary>Estado de la animacion: corre, va lento (en intervencion) o detenido.</summary>
    public static string AnimState(MttoEquipoEstado e) => e switch
    {
        MttoEquipoEstado.EnMantenimiento => "slow",
        MttoEquipoEstado.FueraDeServicio => "stop",
        _ => "run"
    };

    public static string Criticidad(MttoCriticidad c) => c switch
    {
        MttoCriticidad.Alta => "Alta",
        MttoCriticidad.Media => "Media",
        _ => "Baja"
    };

    public static string Intervencion(MttoIntervencionTipo t) => t switch
    {
        MttoIntervencionTipo.Preventivo => "Preventivo",
        MttoIntervencionTipo.Correctivo => "Correctivo",
        MttoIntervencionTipo.Inspeccion => "Inspecci\u00f3n",
        MttoIntervencionTipo.Instalacion => "Instalaci\u00f3n",
        MttoIntervencionTipo.Mejora => "Mejora",
        MttoIntervencionTipo.Calibracion => "Calibraci\u00f3n",
        _ => t.ToString()
    };

    public static string IntervencionTono(MttoIntervencionTipo t) => t switch
    {
        MttoIntervencionTipo.Preventivo => "t-green",
        MttoIntervencionTipo.Correctivo => "t-rose",
        MttoIntervencionTipo.Inspeccion => "t-blue",
        MttoIntervencionTipo.Instalacion => "t-violet",
        MttoIntervencionTipo.Calibracion => "t-violet",
        _ => "t-amber"
    };

    public static string TipoCampo(string type) => type switch
    {
        "Text" => "Texto",
        "Number" => "N\u00famero",
        "Date" => "Fecha",
        "Bool" => "S\u00ed / No",
        "Select" => "Lista",
        "MultiSelect" => "Lista m\u00faltiple",
        "Url" => "Enlace",
        "Calculated" => "Calculado",
        "ReadOnly" => "Solo lectura",
        "User" => "Usuario",
        _ => type
    };

    public static string IconoCampo(string type) => type switch
    {
        "Number" => "hash",
        "Date" => "calendar",
        "Bool" => "toggle",
        "Select" => "listc",
        "MultiSelect" => "multi",
        "Url" => "link",
        "Calculated" => "calc",
        "ReadOnly" => "lock",
        "User" => "user",
        _ => "txt"
    };

    public static string Fecha(DateOnly? d) => d is DateOnly x ? x.ToString("dd MMM yyyy", Co) : "-";

    /// <summary>Numero guardado (invariante) a decimal para ordenar, sumar y exportar; null si vacio.</summary>
    public static decimal? Num(string? v) => !string.IsNullOrEmpty(v) && MttoCampos.TryNumber(v, out var d) ? d : null;

    /// <summary>Hoy en la zona del producto (America/Bogota): la fecha de una intervencion no puede ser futura.</summary>
    public static DateOnly Hoy()
    {
        try { return DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeBySystemTimeZoneId(DateTime.UtcNow, "America/Bogota")); }
        catch (TimeZoneNotFoundException) { return DateOnly.FromDateTime(DateTime.UtcNow.AddHours(-5)); }
    }

    public static string Dinero(decimal v) => "$ " + v.ToString("#,##0", Co);

    /// <summary>Valor de un campo para mostrar (Si/No, numero es-CO con unidad, fecha, usuario por nombre).</summary>
    public static string Valor(MttoCampoDto c, string? v, IReadOnlyDictionary<Guid, string>? usuarios = null)
    {
        if (string.IsNullOrEmpty(v)) { return string.Empty; }
        switch (c.Type)
        {
            case "Bool":
                return v == "true" ? "S\u00ed" : "No";
            case "Number":
            case "Calculated":
                if (decimal.TryParse(v, NumberStyles.Number, CultureInfo.InvariantCulture, out var n))
                {
                    var s = n.ToString("#,##0.##", Co);
                    return string.IsNullOrEmpty(c.Unidad) ? s : s + " " + c.Unidad;
                }
                return v;
            case "Date":
                return DateOnly.TryParseExact(v, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d)
                    ? d.ToString("dd/MM/yyyy", Co) : v;
            case "User":
                return Guid.TryParse(v, out var g) && usuarios is not null && usuarios.TryGetValue(g, out var nombre) ? nombre : v;
            default:
                return string.IsNullOrEmpty(c.Unidad) ? v : v + " " + c.Unidad;
        }
    }

    public static string Iniciales(string? nombre)
    {
        var partes = (nombre ?? "?").Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return string.Concat(partes.Take(2).Select(p => char.ToUpperInvariant(p[0])));
    }

    private static readonly string[] Paleta = ["#2563EB", "#16A34A", "#C77A06", "#7C3AED", "#E11D48", "#0891B2", "#64748B"];

    public static string ColorDe(string? s)
    {
        var h = 0;
        foreach (var ch in s ?? string.Empty) { h = (h * 31 + ch) & 0x7fffffff; }
        return Paleta[h % Paleta.Length];
    }
}

/// <summary>Que hace el modal de custodia (G3).</summary>
public enum MttoCustodiaModo
{
    Recibir,
    Recoger,
    Entregar,
    /// <summary>Llenar el acta pendiente de un movimiento.</summary>
    Acta
}
