using System.Globalization;
using Ecorex.Application.Common;

namespace Ecorex.Application.Reporting;

/// <summary>
/// Resuelve los valores RELATIVOS ("hoy", "hoy-N", "hoy+N") de los filtros sobre campos FECHA justo antes de consultar
/// (v0.16.451), con el dia de hoy en la zona del tenant (regla 9). Asi un widget "fecha de recepcion &gt;= hoy" queda
/// guardado tal cual y cambia solo al dia siguiente. Puro.
/// - Contenedores, formularios (clave form:), externas: el valor pasa a "yyyy-MM-dd" (esas fuentes comparan por dia).
/// - Nativas (marcas de tiempo): se traduce a limites de DIA COMPLETO en la zona del tenant: "&gt; hoy" = desde manana
///   00:00, "&lt;= hoy" = antes de manana 00:00, "= hoy" = [hoy 00:00, manana 00:00).
/// Los valores fijos y los campos que no son fecha no se tocan (un texto "hoy" sigue siendo texto).
/// </summary>
public static class ReportFechasRelativas
{
    /// <summary>True si algun filtro trae un valor relativo (para no calcular la zona si no hace falta).</summary>
    public static bool HayRelativas(IEnumerable<ReportFilter> filtros) =>
        filtros.Any(f => f.Values.Any(FechaRelativa.EsRelativa));

    public static IReadOnlyList<ReportFilter> Resolver(
        IReadOnlyList<ReportFilter> filtros, ReportSourceDescriptor fuente, DateOnly hoy, TimeZoneInfo? zona)
    {
        if (!HayRelativas(filtros))
        {
            return filtros;
        }

        var r = new List<ReportFilter>(filtros.Count + 2);
        foreach (var f in filtros)
        {
            var campo = fuente.FindField(f.FieldKey);
            if (campo is null || campo.Type != ReportFieldType.Date || !f.Values.Any(FechaRelativa.EsRelativa))
            {
                r.Add(f);
                continue;
            }

            // Formularios: Native en el catalogo, pero sus fechas son dias (sin hora) como en los contenedores.
            if (fuente.Kind != ReportSourceKind.Native || Sources.FormResponseReportReader.Handles(fuente.Key))
            {
                r.Add(f with { Values = f.Values.Select(v => FechaRelativa.Resolver(v, hoy) is DateOnly d ? Dia(d) : v).ToList() });
                continue;
            }

            r.AddRange(Nativo(f, hoy, zona));
        }

        return r;
    }

    private static IEnumerable<ReportFilter> Nativo(ReportFilter f, DateOnly hoy, TimeZoneInfo? zona)
    {
        DateOnly? Rel(int i) => f.Values.Count > i ? FechaRelativa.Resolver(f.Values[i], hoy) : null;
        string? Raw(int i) => f.Values.Count > i ? f.Values[i] : null;
        ReportFilter F(ReportFilterOperator op, string? v) => new(f.FieldKey, op, new[] { v });

        var a = Rel(0);
        switch (f.Operator)
        {
            case ReportFilterOperator.GreaterThanOrEqual when a is DateOnly d:
                yield return F(ReportFilterOperator.GreaterThanOrEqual, Inicio(d, zona));
                break;
            case ReportFilterOperator.GreaterThan when a is DateOnly d:
                yield return F(ReportFilterOperator.GreaterThanOrEqual, Inicio(d.AddDays(1), zona));
                break;
            case ReportFilterOperator.LessThan when a is DateOnly d:
                yield return F(ReportFilterOperator.LessThan, Inicio(d, zona));
                break;
            case ReportFilterOperator.LessThanOrEqual when a is DateOnly d:
                yield return F(ReportFilterOperator.LessThan, Inicio(d.AddDays(1), zona));
                break;
            case ReportFilterOperator.Equals when a is DateOnly d:
                yield return F(ReportFilterOperator.GreaterThanOrEqual, Inicio(d, zona));
                yield return F(ReportFilterOperator.LessThan, Inicio(d.AddDays(1), zona));
                break;
            case ReportFilterOperator.Between:
                yield return a is DateOnly desde
                    ? F(ReportFilterOperator.GreaterThanOrEqual, Inicio(desde, zona))
                    : F(ReportFilterOperator.GreaterThanOrEqual, Raw(0));
                yield return Rel(1) is DateOnly hasta
                    ? F(ReportFilterOperator.LessThan, Inicio(hasta.AddDays(1), zona))
                    : F(ReportFilterOperator.LessThanOrEqual, Raw(1));
                break;
            default:
                yield return f with { Values = f.Values.Select(v => FechaRelativa.Resolver(v, hoy) is DateOnly x ? Inicio(x, zona) : v).ToList() };
                break;
        }
    }

    private static string Dia(DateOnly d) => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    /// <summary>00:00 del dia en la zona (con su offset; respeta horario de verano). Sin zona: el dia calendario.</summary>
    public static string Inicio(DateOnly dia, TimeZoneInfo? zona)
    {
        if (zona is null)
        {
            return Dia(dia);
        }

        var local = dia.ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified);
        return new DateTimeOffset(local, zona.GetUtcOffset(local)).ToString("yyyy-MM-dd'T'HH:mm:sszzz", CultureInfo.InvariantCulture);
    }
}
