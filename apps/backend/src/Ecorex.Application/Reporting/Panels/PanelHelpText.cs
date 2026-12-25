using System.Globalization;

namespace Ecorex.Application.Reporting.Panels;

/// <summary>
/// Ficha tecnica AUTOMATICA de un KPI (ADR-0254): de donde sale el dato, derivado 100% del spec (sin texto libre
/// del autor). Lineas cortas: Mide, Filtro, Excluye (WhenNot), Base (100%) en percentOfTotal, Fecha (IgnoreDateRange > DateField >
/// daterange del panel) y Ambito (Where fijo del panel). Los nombres de campo se traducen con <c>label</c> (catalogo
/// de la fuente); si no hay traduccion se muestra el nombre tal cual. Puro (sin EF ni Blazor), testeable.
/// </summary>
public static class PanelHelpText
{
    public static IReadOnlyList<string> ForKpi(PanelKpi kpi, PanelSpec spec, Func<string, string>? label = null)
    {
        label ??= static s => s;
        var lines = new List<string> { "Mide: " + Measure(kpi, label) };

        lines.Add(kpi.When.Count == 0 ? "Filtro: sin filtro propio" : "Filtro: " + WhereToText(kpi.When, label));

        if (kpi.WhenNot.Count > 0)
        {
            lines.Add("Excluye: " + WhereToText(kpi.WhenNot, label));
        }

        if (string.Equals(kpi.Agg, "percentOfTotal", StringComparison.OrdinalIgnoreCase))
        {
            lines.Add("Base (100%): " + (kpi.DenWhen.Count == 0 ? "todo el panel" : WhereToText(kpi.DenWhen, label)));
        }

        if (DateText(kpi.IgnoreDateRange, kpi.DateField, spec, label) is string fecha)
        {
            lines.Add("Fecha: " + fecha);
        }

        if (spec.Where.Count > 0)
        {
            lines.Add("Ambito: " + WhereToText(spec.Where, label));
        }

        return lines;
    }

    /// <summary>Que mide el KPI segun su agregacion.</summary>
    internal static string Measure(PanelKpi kpi, Func<string, string> label)
    {
        var field = string.IsNullOrWhiteSpace(kpi.Field) ? null : label(kpi.Field!);
        return (kpi.Agg ?? "count").ToLowerInvariant() switch
        {
            "sum" => field is null ? "Suma" : "Suma de " + field,
            "avg" => field is null ? "Promedio" : "Promedio de " + field,
            "countdistinct" => field is null ? "Conteo distinto" : "Conteo distinto de " + field,
            "percentoftotal" => field is null
                ? "Porcentaje de registros sobre un total"
                : "Porcentaje de " + field + " sobre un total",
            _ => "Conteo de registros",
        };
    }

    /// <summary>Condiciones legibles unidas con " y ": "Etapa = Cierre y Motivo de cierre = NEGOCIO GANADO".</summary>
    public static string WhereToText(IEnumerable<PanelWhere> conds, Func<string, string>? label = null)
    {
        label ??= static s => s;
        return string.Join(" y ", conds.Select(c => CondText(c, label)));
    }

    private static string CondText(PanelWhere c, Func<string, string> label)
    {
        var f = label(c.Field);
        var v = c.Value?.Trim() ?? "";
        v = v.Equals("true", StringComparison.OrdinalIgnoreCase) ? "Si"
            : v.Equals("false", StringComparison.OrdinalIgnoreCase) ? "No" : v;
        return (c.Op ?? "eq").ToLowerInvariant() switch
        {
            "ne" => v.Length == 0 ? f + " no vacio" : f + " distinto de " + v,
            "contains" => f + " contiene " + v,
            "gt" => f + " > " + v,
            "gte" => f + " >= " + v,
            "lt" => f + " < " + v,
            "lte" => f + " <= " + v,
            "lastdays" => int.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out var n)
                ? f + " en los ultimos " + n + (n == 1 ? " dia" : " dias")
                : f + " en los ultimos dias",
            _ => v.Length == 0 ? f + " vacio" : f + " = " + v,
        };
    }

    /// <summary>Como se fecha el KPI/widget (misma precedencia que <see cref="PanelDataEngine.BaseSet"/>). Null si
    /// no aplica (el panel no tiene filtro de fecha y el tile no declara DateField ni IgnoreDateRange).</summary>
    public static string? DateText(bool ignoreDateRange, string? dateField, PanelSpec spec, Func<string, string>? label = null)
    {
        label ??= static s => s;
        if (ignoreDateRange)
        {
            return "valor presente (no depende del filtro de fecha del panel)";
        }

        if (!string.IsNullOrWhiteSpace(dateField))
        {
            return "se mide por " + label(dateField!);
        }

        var panelDates = spec.Filters
            .Where(f => string.Equals(f.Control, "daterange", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(f.Field))
            .Select(f => label(f.Field))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        return panelDates.Count == 0 ? null : "se mide por " + string.Join(" y ", panelDates);
    }
}
