using System.Globalization;
using System.Text.Json;
using Ecorex.Application.Common;
using Ecorex.Application.Reporting;
using Ecorex.Application.Reporting.Sources;

namespace Ecorex.Application.Analisis;

/// <summary>
/// Filtros GLOBALES de una hoja (ADR-0158 Ola 3), guardados en <c>AnalisisHoja.FiltrosJson</c>: rango de
/// fechas, vendedor y tablero. Se inyectan a cada widget sobre el campo que le corresponde en SU fuente
/// (ver <see cref="HojaFiltroBinder"/>); un widget cuya fuente no tiene ese campo lo ignora.
///
/// El rango puede ser RELATIVO (v0.16.451): <see cref="DesdeRel"/>/<see cref="HastaRel"/> = "hoy", "hoy-1", "hoy-30"...
/// Si estan, mandan sobre la fecha fija del mismo extremo y se resuelven en cada consulta con el dia de la zona del
/// tenant (<see cref="Resuelta"/>): la hoja "ultimos 7 dias" se mueve sola cada dia.
/// </summary>
public sealed record HojaFiltros
{
    public DateOnly? Desde { get; init; }

    public DateOnly? Hasta { get; init; }

    /// <summary>Desde relativo ("hoy", "hoy-N", "hoy+N"); manda sobre <see cref="Desde"/>.</summary>
    public string? DesdeRel { get; init; }

    /// <summary>Hasta relativo ("hoy", "hoy-N", "hoy+N"); manda sobre <see cref="Hasta"/>.</summary>
    public string? HastaRel { get; init; }

    public string? Vendedor { get; init; }

    public string? Tablero { get; init; }

    public bool Vacio => Desde is null && Hasta is null && !TieneRelativas
        && string.IsNullOrWhiteSpace(Vendedor) && string.IsNullOrWhiteSpace(Tablero);

    /// <summary>Cuantos filtros hay puestos (desde, hasta, vendedor, tablero); para el resumen del acordeon. Puro.</summary>
    public int Cuantos() =>
        (Desde is not null || FechaRelativa.EsRelativa(DesdeRel) ? 1 : 0)
        + (Hasta is not null || FechaRelativa.EsRelativa(HastaRel) ? 1 : 0)
        + (string.IsNullOrWhiteSpace(Vendedor) ? 0 : 1)
        + (string.IsNullOrWhiteSpace(Tablero) ? 0 : 1);

    /// <summary>True si algun extremo del rango es relativo (valido).</summary>
    public bool TieneRelativas => FechaRelativa.EsRelativa(DesdeRel) || FechaRelativa.EsRelativa(HastaRel);

    /// <summary>
    /// Los mismos filtros con el rango relativo ya convertido a fechas fijas contra <paramref name="hoy"/> (el dia de
    /// la zona del tenant). Sin relativos devuelve la misma instancia. Puro.
    /// </summary>
    public HojaFiltros Resuelta(DateOnly hoy)
    {
        if (!TieneRelativas)
        {
            return DesdeRel is null && HastaRel is null ? this : this with { DesdeRel = null, HastaRel = null };
        }

        return this with
        {
            Desde = FechaRelativa.Resolver(DesdeRel, hoy) ?? Desde,
            Hasta = FechaRelativa.Resolver(HastaRel, hoy) ?? Hasta,
            DesdeRel = null,
            HastaRel = null
        };
    }

    public static HojaFiltros Leer(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return new HojaFiltros();
        }

        try
        {
            return JsonSerializer.Deserialize<HojaFiltros>(json, AnalisisJson.Options) ?? new HojaFiltros();
        }
        catch (JsonException)
        {
            return new HojaFiltros();
        }
    }

    /// <summary>
    /// Estos filtros acotados por <paramref name="fijos"/> (los guardados en la hoja, cuando se ve por el enlace
    /// publico): el resultado NUNCA es mas amplio que los fijos. Vendedor/tablero fijos mandan; el rango queda
    /// dentro del rango fijo (desde = el mas tardio, hasta = el mas temprano). Si el rango pedido queda fuera,
    /// se devuelve vacio (desde > hasta) en vez de ampliar. Los rangos RELATIVOS de ambos lados se resuelven antes
    /// contra <paramref name="hoy"/> (dia de la zona del tenant): un fijo "desde hoy-7" sigue acotando. Puro.
    /// </summary>
    public HojaFiltros DentroDe(HojaFiltros fijos, DateOnly hoy)
    {
        static DateOnly? Mayor(DateOnly? a, DateOnly? b) => a is null ? b : b is null ? a : (a > b ? a : b);
        static DateOnly? Menor(DateOnly? a, DateOnly? b) => a is null ? b : b is null ? a : (a < b ? a : b);
        static string? Texto(string? fijo, string? propio) => !string.IsNullOrWhiteSpace(fijo) ? fijo : propio;

        var propio = Resuelta(hoy);
        fijos = fijos.Resuelta(hoy);
        return new HojaFiltros
        {
            Desde = Mayor(propio.Desde, fijos.Desde),
            Hasta = Menor(propio.Hasta, fijos.Hasta),
            Vendedor = Texto(fijos.Vendedor, propio.Vendedor),
            Tablero = Texto(fijos.Tablero, propio.Tablero)
        };
    }

    public string? ToJson()
    {
        static string? Rel(string? v) => FechaRelativa.TryParse(v, out var dias) ? FechaRelativa.Texto(dias) : null;
        var desdeRel = Rel(DesdeRel);
        var hastaRel = Rel(HastaRel);
        var limpio = this with
        {
            // El extremo relativo manda: no se guarda ademas una fecha fija que nunca se usaria.
            DesdeRel = desdeRel,
            HastaRel = hastaRel,
            Desde = desdeRel is null ? Desde : null,
            Hasta = hastaRel is null ? Hasta : null,
            Vendedor = string.IsNullOrWhiteSpace(Vendedor) ? null : Vendedor.Trim(),
            Tablero = string.IsNullOrWhiteSpace(Tablero) ? null : Tablero.Trim()
        };
        return limpio.Vacio ? null : JsonSerializer.Serialize(limpio, AnalisisJson.Options);
    }
}

/// <summary>
/// Enlace "parametro de hoja -> campo de la fuente". Orden de resolucion: (1) lo que el widget declara en
/// <c>ContextBindingsJson</c> ({"fecha":"CampoX","vendedor":"CampoY","tablero":"CampoZ"}; "" = no aplicar),
/// (2) el mapa conocido de las fuentes nativas, (3) convencion por nombre (primer campo fecha; campo cuyo
/// nombre contiene "vendedor"/"tablero"). Puro.
/// </summary>
public static class HojaFiltroBinder
{
    public const string Fecha = "fecha";
    public const string Vendedor = "vendedor";
    public const string Tablero = "tablero";

    public static readonly string[] Parametros = { Fecha, Vendedor, Tablero };

    private static readonly Dictionary<string, Dictionary<string, string>> Conocidos = new(StringComparer.OrdinalIgnoreCase)
    {
        [TaskItemReportSource.SourceKey] = new() { [Fecha] = "CreatedAt", [Vendedor] = "Vendedor", [Tablero] = "Board" },
        [TerceroReportSource.SourceKey] = new() { [Fecha] = "CreatedAt", [Vendedor] = "Vendedor" },
        [TerceroNotaReportSource.SourceKey] = new() { [Fecha] = "Fecha", [Vendedor] = "Vendedor" },
        [WorkLogReportSource.SourceKey] = new() { [Fecha] = "Fecha", [Tablero] = "Tablero" }
    };

    public static Dictionary<string, string> LeerBindings(string? json)
    {
        var r = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (string.IsNullOrWhiteSpace(json))
        {
            return r;
        }

        try
        {
            var d = JsonSerializer.Deserialize<Dictionary<string, string?>>(json);
            foreach (var (k, v) in d ?? new())
            {
                r[k] = v ?? string.Empty;
            }
        }
        catch (JsonException)
        {
            // Bindings corruptos: se usa la convencion.
        }

        return r;
    }

    /// <summary>Campo de la fuente para el parametro, o null si el widget no lo entiende.</summary>
    public static string? Resolver(string parametro, ReportSourceDescriptor fuente, string? bindingsJson)
    {
        var propios = LeerBindings(bindingsJson);
        if (propios.TryGetValue(parametro, out var explicito))
        {
            return string.IsNullOrWhiteSpace(explicito) ? null : Valido(parametro, fuente, explicito);
        }

        if (Conocidos.TryGetValue(fuente.Key, out var mapa) && mapa.TryGetValue(parametro, out var conocido))
        {
            return Valido(parametro, fuente, conocido);
        }

        return parametro switch
        {
            Fecha => fuente.Fields.FirstOrDefault(f => f.Type == ReportFieldType.Date && f.CanFilter)?.Key,
            _ => fuente.Fields.FirstOrDefault(f => f.CanFilter && f.Type == ReportFieldType.Text
                && (f.Key.Contains(parametro, StringComparison.OrdinalIgnoreCase)
                    || f.DisplayName.Contains(parametro, StringComparison.OrdinalIgnoreCase)))?.Key
        };
    }

    private static string? Valido(string parametro, ReportSourceDescriptor fuente, string campo)
    {
        var f = fuente.FindField(campo);
        if (f is null || !f.CanFilter)
        {
            return null;
        }

        return parametro == Fecha && f.Type != ReportFieldType.Date ? null : f.Key;
    }

    /// <summary>
    /// Filtros extra que la hoja agrega a un widget de esa fuente. Con <paramref name="zona"/>, en las fuentes
    /// NATIVAS (marcas de tiempo) los limites del rango son las 00:00 de la zona del tenant expresadas con su
    /// offset (regla 9); en los contenedores (fechas sin hora) el limite sigue siendo el dia calendario.
    /// </summary>
    public static IReadOnlyList<ReportFilter> Filtros(HojaFiltros? hoja, ReportSourceDescriptor fuente, string? bindingsJson, TimeZoneInfo? zona = null)
    {
        var r = new List<ReportFilter>();
        if (hoja is null || hoja.Vacio)
        {
            return r;
        }

        if ((hoja.Desde is not null || hoja.Hasta is not null) && Resolver(Fecha, fuente, bindingsJson) is string campoFecha)
        {
            // Rango cerrado por dias completos: Hasta incluye todo ese dia (se usa el dia siguiente como tope).
            if (hoja.Desde is DateOnly desde)
            {
                r.Add(new ReportFilter(campoFecha, ReportFilterOperator.GreaterThanOrEqual, new[] { Limite(desde, fuente, zona) }));
            }

            if (hoja.Hasta is DateOnly hasta)
            {
                r.Add(new ReportFilter(campoFecha, ReportFilterOperator.LessThan, new[] { Limite(hasta.AddDays(1), fuente, zona) }));
            }
        }

        if (!string.IsNullOrWhiteSpace(hoja.Vendedor) && Resolver(Vendedor, fuente, bindingsJson) is string campoVendedor)
        {
            r.Add(new ReportFilter(campoVendedor, ReportFilterOperator.Contains, new[] { hoja.Vendedor.Trim() }));
        }

        if (!string.IsNullOrWhiteSpace(hoja.Tablero) && Resolver(Tablero, fuente, bindingsJson) is string campoTablero)
        {
            r.Add(new ReportFilter(campoTablero, ReportFilterOperator.Contains, new[] { hoja.Tablero.Trim() }));
        }

        return r;
    }

    /// <summary>Inicio del dia: en la zona del tenant (con offset, respeta horario de verano) o dia calendario.</summary>
    public static string Limite(DateOnly dia, ReportSourceDescriptor fuente, TimeZoneInfo? zona)
    {
        if (zona is null || fuente.Kind != ReportSourceKind.Native)
        {
            return dia.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }

        var local = dia.ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified);
        var inicio = new DateTimeOffset(local, zona.GetUtcOffset(local));
        return inicio.ToString("yyyy-MM-dd'T'HH:mm:sszzz", CultureInfo.InvariantCulture);
    }
}
