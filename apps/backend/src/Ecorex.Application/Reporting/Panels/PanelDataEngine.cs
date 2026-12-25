using System.Globalization;

namespace Ecorex.Application.Reporting.Panels;

// Motor de pivoteo EN MEMORIA del renderizador generico (ADR-0066). Puro y sin dependencias de UI ni
// EF: recibe filas ya materializadas (una consulta tabular por fuente + join/derivados aplicados) y
// calcula KPIs, series de graficos, matriz y tablas. Es el nucleo NUMERICO que reproduce 1:1 lo que
// hoy hacen a mano OcsDashboardPanel / ActivitiesDashboardPanel / SiigoVentasDashboardPanel, por eso
// se aisla aqui: es testeable sin Docker ni Blazor. Cultura invariante para que PG y SQL Server
// coincidan.

/// <summary>Una fila logica del panel: valores por nombre de campo (fuente + alias de lookup + derivados).</summary>
public sealed class PanelRow : Dictionary<string, object?>
{
    public PanelRow() : base(StringComparer.OrdinalIgnoreCase) { }
}

/// <summary>Un corte (categoria + valor agregado) de un widget.</summary>
public sealed record PanelSlice(string Key, double Value);

/// <summary>Como ordenar los cortes de un widget.</summary>
public enum PanelSliceOrder
{
    ValueDesc,
    DimAsc,
    DimDesc
}

/// <summary>Resultado de una matriz cruzada (para tabla con heatmap).</summary>
public sealed class PanelMatrix
{
    public required IReadOnlyList<string> RowKeys { get; init; }
    public required IReadOnlyList<string> ColKeys { get; init; }
    public required IReadOnlyDictionary<(string Row, string Col), double> Cells { get; init; }
    public double Max { get; init; }

    public double Cell(string row, string col) => Cells.TryGetValue((row, col), out var v) ? v : 0d;
    public double RowTotal(string row) => ColKeys.Sum(c => Cell(row, c));
    public double ColTotal(string col) => RowKeys.Sum(r => Cell(r, col));
    public double Grand => Cells.Values.Sum();
}

public static class PanelDataEngine
{
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    // ---- Conversores robustos (los valores llegan tipados de la fuente, o como texto del EAV) ----

    public static string Norm(object? v) => (v?.ToString() ?? "").Trim();

    public static decimal? AsDecimal(object? v)
    {
        switch (v)
        {
            case null:
                return null;
            case decimal d:
                return d;
            case double db:
                return (decimal)db;
            case float f:
                return (decimal)f;
            case long l:
                return l;
            case int i:
                return i;
            case short s:
                return s;
        }

        var raw = v.ToString();
        return decimal.TryParse(raw, NumberStyles.Any, Inv, out var r) ? r : null;
    }

    public static DateTimeOffset? AsDate(object? v)
    {
        switch (v)
        {
            case null:
                return null;
            case DateTimeOffset dto:
                return dto;
            case DateTime dt:
                return new DateTimeOffset(dt, TimeSpan.Zero);
        }

        return DateTimeOffset.TryParse(v.ToString(), Inv, DateTimeStyles.AssumeUniversal, out var r) ? r : null;
    }

    // Nombres de dia de la semana en espanol (ASCII), indexados por DayOfWeek (Domingo = 0).
    private static readonly string[] DowEs =
        { "Domingo", "Lunes", "Martes", "Miercoles", "Jueves", "Viernes", "Sabado" };

    /// <summary>Deriva un bucket de fecha. Devuelve null si el valor no es una fecha.
    /// Ops: year | yyyymm | month | date | dow (nombre del dia de la semana en espanol).</summary>
    public static string? Derive(object? dateValue, string op)
    {
        var d = AsDate(dateValue);
        if (d is null)
        {
            return null;
        }

        var v = d.Value;
        return (op ?? "").Trim().ToLowerInvariant() switch
        {
            "year" => v.Year.ToString(Inv),
            "yyyymm" => v.ToString("yyyy-MM", Inv),
            "month" => v.ToString("MM", Inv),
            "date" => v.ToString("yyyy-MM-dd", Inv),
            "dow" or "weekday" => DowEs[(int)v.DayOfWeek],
            _ => null
        };
    }

    // ---- Normalizacion de clave de cruce + filtros fijos (ADR-0068) ----

    /// <summary>Transforma una clave de cruce antes de comparar. "beforeDash" toma lo anterior al primer
    /// '-' (ej. "T00016-1" -> "T00016"). Vacio/desconocido = sin cambio.</summary>
    public static string TransformKey(string? raw, string? transform)
    {
        var s = raw ?? "";
        return (transform ?? "").Trim().ToLowerInvariant() switch
        {
            "beforedash" => s.Split('-', 2)[0],
            _ => s
        };
    }

    /// <summary>Numero de version de una referencia: lo que sigue al ultimo '-' ("T1-2" -> 2). Sin numero -> 0.</summary>
    internal static int VersionSuffix(string reference)
        => reference.LastIndexOf('-') is var i and >= 0
            && int.TryParse(reference.AsSpan(i + 1), NumberStyles.None, Inv, out var n) ? n : 0;

    /// <summary>
    /// Dedupe de un lookup (paneles y libros, ADR-0068 + ADR-0261): una fila por grupo.
    /// SIN KeyTransform agrupa por <paramref name="by"/> y gana la de mayor marca de tiempo (la primera de
    /// <paramref name="dateFields"/> que tenga valor).
    /// CON KeyTransform varias referencias son VERSIONES de la misma clave ("T1-1", "T1-2" -> "T1"): se agrupa por la
    /// clave YA transformada y gana la version CREADA de ultima (CreatedAt). No se usa la fecha de envio o de
    /// transaccion porque re-guardar una version vieja la haria ganar; solo desempatan o suplen si no hay CreatedAt.
    /// Al copiar una tarea todas sus versiones quedan con la MISMA fecha de creacion: ahi decide el mayor sufijo.
    /// <paramref name="keepLatest"/> false conserva la primera fila que llega de cada grupo. Puro (sin EF).
    /// </summary>
    /// <param name="value">Lee un campo de la fila.</param>
    /// <param name="by">Campo del Reduce.</param>
    /// <param name="key">Campo clave del lookup (al que se aplica <paramref name="transform"/>).</param>
    public static List<T> ReduceLookup<T>(IEnumerable<T> rows, Func<T, string, object?> value, string by, string key,
        string? transform, bool keepLatest, IReadOnlyList<string> dateFields)
    {
        DateTimeOffset Stamp(T row) => dateFields
            .Select(f => AsDate(value(row, f)))
            .FirstOrDefault(d => d is not null) ?? DateTimeOffset.MinValue;

        var versiones = !string.IsNullOrWhiteSpace(transform);
        if (!versiones || !string.Equals(by, key, StringComparison.OrdinalIgnoreCase))
        {
            rows = rows
                .GroupBy(r => Norm(value(r, by)))
                .Select(g => keepLatest ? g.OrderByDescending(Stamp).First() : g.First())
                .ToList();
        }

        if (!versiones)
        {
            return rows.ToList();
        }

        var creada = dateFields.FirstOrDefault(f => string.Equals(f, "CreatedAt", StringComparison.OrdinalIgnoreCase));
        return rows
            .GroupBy(r => TransformKey(Norm(value(r, key)), transform), StringComparer.OrdinalIgnoreCase)
            .Select(g => keepLatest
                ? g.OrderByDescending(r => (creada is null ? null : AsDate(value(r, creada))) ?? Stamp(r))
                    .ThenByDescending(r => VersionSuffix(Norm(value(r, key))))
                    .ThenByDescending(Stamp).First()
                : g.First())
            .ToList();
    }

    /// <summary>Evalua una condicion fija (Where/When) sobre una fila. Ops: eq | ne | contains | gt | gte |
    /// lt | lte | lastDays. Para gt/lt intenta numero y luego fecha. lastDays usa la zona del tenant
    /// (<paramref name="zone"/>, UTC si falta) y <paramref name="now"/> (ahora si falta). Puro (sin EF).</summary>
    public static bool Matches(PanelRow row, string field, string? op, string? value,
        TimeZoneInfo? zone = null, DateTimeOffset? now = null)
    {
        var cell = row.GetValueOrDefault(field);
        var target = value ?? "";
        switch ((op ?? "eq").Trim().ToLowerInvariant())
        {
            case "lastdays":
                return InLastDays(cell, target, zone, now);
            case "eq":
                return string.Equals(Norm(cell), target, StringComparison.OrdinalIgnoreCase);
            case "ne":
                return !string.Equals(Norm(cell), target, StringComparison.OrdinalIgnoreCase);
            case "contains":
                return Norm(cell).Contains(target, StringComparison.OrdinalIgnoreCase);
            case "gt" or "gte" or "lt" or "lte":
                {
                    var a = AsDecimal(cell);
                    var b = AsDecimal(target);
                    if (a is not null && b is not null)
                    {
                        return CompareOp(a.Value.CompareTo(b.Value), op!);
                    }

                    var da = AsDate(cell);
                    var db = AsDate(target);
                    return da is not null && db is not null && CompareOp(da.Value.CompareTo(db.Value), op!);
                }
            default:
                return true;
        }
    }

    /// <summary>Filtros daterange ACTIVOS del panel (ADR-0210): <see cref="From"/> y <see cref="To"/> son dias
    /// inclusivos (To se evalua como &lt; To + 1 dia); cualquiera puede faltar.</summary>
    public sealed record PanelDateRange(string Field, DateTimeOffset? From, DateTimeOffset? To);

    /// <summary>Aplica los daterange activos (AND). Con <paramref name="overrideField"/> cada rango se evalua
    /// contra ESE campo en lugar del suyo: es el REBIND del DateField de un tile/KPI, que debe partir del
    /// conjunto SIN daterange para que la fecha del filtro se REEMPLACE y no se sume. Puro (sin EF).</summary>
    public static List<PanelRow> ApplyDateRanges(IEnumerable<PanelRow> rows, IReadOnlyCollection<PanelDateRange> ranges,
        string? overrideField = null)
    {
        IEnumerable<PanelRow> q = rows;
        foreach (var r in ranges)
        {
            var field = string.IsNullOrWhiteSpace(overrideField) ? r.Field : overrideField!;
            if (r.From is DateTimeOffset from)
            {
                q = q.Where(row => AsDate(row.GetValueOrDefault(field)) is DateTimeOffset d && d >= from);
            }

            if (r.To is DateTimeOffset to)
            {
                var toEnd = to.AddDays(1);
                q = q.Where(row => AsDate(row.GetValueOrDefault(field)) is DateTimeOffset d && d < toEnd);
            }
        }

        return q.ToList();
    }

    /// <summary>Conjunto base de un tile/KPI. Precedencia: <paramref name="ignoreDateRange"/> (ADR-0251) = el
    /// conjunto SIN daterange (los demas filtros siguen); si no, con <paramref name="dateField"/> y rangos activos
    /// (ADR-0210) = el conjunto sin daterange con los rangos reevaluados contra ese campo; si no, el filtrado del
    /// panel. Puro (sin EF).</summary>
    public static List<PanelRow> BaseSet(List<PanelRow> filtered, List<PanelRow> filteredNoDate,
        IReadOnlyCollection<PanelDateRange> ranges, bool ignoreDateRange, string? dateField)
    {
        if (ignoreDateRange)
        {
            return filteredNoDate;
        }

        return string.IsNullOrWhiteSpace(dateField) || ranges.Count == 0
            ? filtered
            : ApplyDateRanges(filteredNoDate, ranges, dateField);
    }

    /// <summary>Subconjunto de filas que cumple TODAS las condiciones (AND): el When de un KPI o de un widget.
    /// Sin condiciones devuelve todas las filas.</summary>
    public static List<PanelRow> Subset(IEnumerable<PanelRow> rows, IReadOnlyCollection<PanelWhere> conds,
        TimeZoneInfo? zone = null, DateTimeOffset? now = null)
        => rows.Where(r => conds.All(c => Matches(r, c.Field, c.Op, c.Value, zone, now))).ToList();

    /// <summary>Complemento de <see cref="Subset"/> (ADR-0260): quita las filas que cumplen TODAS las condiciones
    /// (NOT(A y B)), el WhenNot de un KPI o de un widget. Sin condiciones no quita nada.</summary>
    public static IReadOnlyList<PanelRow> Exclude(IReadOnlyList<PanelRow> rows, IReadOnlyCollection<PanelWhere> conds,
        TimeZoneInfo? zone = null, DateTimeOffset? now = null)
        => conds.Count == 0
            ? rows
            : rows.Where(r => !conds.All(c => Matches(r, c.Field, c.Op, c.Value, zone, now))).ToList();

    /// <summary>Filas que agrega un widget: su conjunto base (<see cref="BaseSet"/>) menos las que cumplen
    /// <see cref="PanelWidget.WhenNot"/>, y de esas las que cumplen <see cref="PanelWidget.When"/>. Es el mismo
    /// conjunto para todos los tipos de widget.</summary>
    public static IReadOnlyList<PanelRow> WidgetRows(IReadOnlyList<PanelRow> wbase, PanelWidget w,
        TimeZoneInfo? zone = null, DateTimeOffset? now = null)
    {
        var rows = Exclude(wbase, w.WhenNot, zone, now);
        return w.When.Count == 0 ? rows : Subset(rows, w.When, zone, now);
    }

    /// <summary>Fecha RELATIVA: true si la fecha de <paramref name="cell"/> cae en los ultimos N dias calendario
    /// del tenant contando hoy (N = <paramref name="days"/>; 7 = hoy y los 6 anteriores). Fechas futuras no
    /// cuentan. N invalido (no entero o menor que 1) o celda sin fecha -> false.</summary>
    public static bool InLastDays(object? cell, string? days, TimeZoneInfo? zone, DateTimeOffset? now = null)
    {
        if (!int.TryParse((days ?? "").Trim(), NumberStyles.Integer, Inv, out var n) || n < 1)
        {
            return false;
        }

        var date = AsDate(cell);
        if (date is null)
        {
            return false;
        }

        var tz = zone ?? TimeZoneInfo.Utc;
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now ?? DateTimeOffset.UtcNow, tz).DateTime);
        var day = LocalDay(date.Value, tz);
        return day <= today && day > today.AddDays(-n);
    }

    /// <summary>Dia calendario de una fecha en la zona del tenant. Una fecha SIN hora (medianoche UTC: campos
    /// de solo fecha, "2026-11-24") ya es un dia calendario y no se convierte (si no, en Bogota caeria el dia
    /// anterior); un instante con hora (timestamptz) se lleva a la zona del tenant.</summary>
    private static DateOnly LocalDay(DateTimeOffset value, TimeZoneInfo tz)
        => value.Offset == TimeSpan.Zero && value.TimeOfDay == TimeSpan.Zero
            ? DateOnly.FromDateTime(value.DateTime)
            : DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(value, tz).DateTime);

    private static bool CompareOp(int c, string op) => op.Trim().ToLowerInvariant() switch
    {
        "gt" => c > 0,
        "gte" => c >= 0,
        "lt" => c < 0,
        "lte" => c <= 0,
        _ => false
    };

    // ---- Agregaciones ----

    /// <summary>Agrega un conjunto de filas: count / sum / countDistinct / avg. countDistinct y count
    /// ignoran el campo cuando no aplica. Devuelve 0 si no hay datos numericos.</summary>
    public static decimal Aggregate(IEnumerable<PanelRow> rows, string? agg, string? field)
    {
        var op = (agg ?? "count").Trim().ToLowerInvariant();
        switch (op)
        {
            case "count":
                return rows.Count();
            case "countdistinct":
                {
                    var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    foreach (var r in rows)
                    {
                        var s = Norm(field is null ? null : r.GetValueOrDefault(field));
                        if (s.Length > 0)
                        {
                            set.Add(s);
                        }
                    }

                    return set.Count;
                }
            case "sum":
                {
                    if (field is null)
                    {
                        return 0m;
                    }

                    decimal total = 0m;
                    foreach (var r in rows)
                    {
                        total += AsDecimal(r.GetValueOrDefault(field)) ?? 0m;
                    }

                    return total;
                }
            case "avg":
                {
                    if (field is null)
                    {
                        return 0m;
                    }

                    var vals = rows.Select(r => AsDecimal(r.GetValueOrDefault(field))).Where(x => x.HasValue)
                        .Select(x => x!.Value).ToList();
                    return vals.Count == 0 ? 0m : Math.Round(vals.Sum() / vals.Count, 0);
                }
            default:
                return rows.Count();
        }
    }

    /// <summary>Porcentaje del total (ADR-0089): razon numerador/denominador * 100. Ambos lados se agregan
    /// con la MISMA sub-agregacion, elegida por el campo: <c>sum</c> si hay <paramref name="field"/>,
    /// <c>count</c> si no. Uso tipico: el numerador es el subconjunto que cumple el When del KPI y el
    /// denominador es el conjunto filtrado COMPLETO del panel (asi "Cierre / total" da el % de conversion).
    /// Denominador 0 -> 0 (sin division por cero). Puro y testeable.</summary>
    public static decimal PercentOfTotal(IEnumerable<PanelRow> numerator, IEnumerable<PanelRow> denominator, string? field)
    {
        var subAgg = string.IsNullOrWhiteSpace(field) ? "count" : "sum";
        var num = Aggregate(numerator, subAgg, field);
        var den = Aggregate(denominator, subAgg, field);
        return den == 0m ? 0m : num / den * 100m;
    }

    /// <summary>Valor de un KPI sobre su conjunto base (el filtrado del panel, o el de su DateField, ADR-0210).
    /// Numerador = filas que cumplen <see cref="PanelKpi.When"/>. Si el KPI es percentOfTotal, el denominador
    /// son las filas del MISMO conjunto base que cumplen <see cref="PanelKpi.DenWhen"/> (vacio = todo el
    /// conjunto base, comportamiento previo). DenWhen no se usa en otras agregaciones.
    /// <see cref="PanelKpi.WhenNot"/> (ADR-0260) recorta ese conjunto base antes, para ambos lados.</summary>
    public static decimal KpiValue(IReadOnlyList<PanelRow> kbase, PanelKpi k, TimeZoneInfo? zone = null,
        DateTimeOffset? now = null)
    {
        kbase = Exclude(kbase, k.WhenNot, zone, now);
        var numerator = k.When.Count == 0 ? kbase : Subset(kbase, k.When, zone, now);
        if (!string.Equals(k.Agg, "percentOfTotal", StringComparison.OrdinalIgnoreCase))
        {
            return Aggregate(numerator, k.Agg, k.Field);
        }

        var denominator = k.DenWhen.Count == 0 ? kbase : Subset(kbase, k.DenWhen, zone, now);
        return PercentOfTotal(numerator, denominator, k.Field);
    }

    /// <summary>Agrupa por una dimension y agrega la medida; aplica escala (divisor), orden y top N.</summary>
    public static List<PanelSlice> GroupAggregate(
        IEnumerable<PanelRow> rows, string dim, string? agg, string? field,
        double scale = 1d, int? topN = null, PanelSliceOrder order = PanelSliceOrder.ValueDesc,
        bool includeBlank = false, string blankLabel = "(sin)")
    {
        var groups = new Dictionary<string, List<PanelRow>>(StringComparer.OrdinalIgnoreCase);
        var display = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var r in rows)
        {
            var keyRaw = Norm(r.GetValueOrDefault(dim));
            if (keyRaw.Length == 0)
            {
                if (!includeBlank)
                {
                    continue;
                }

                keyRaw = blankLabel;
            }

            if (!groups.TryGetValue(keyRaw, out var list))
            {
                groups[keyRaw] = list = new List<PanelRow>();
                display[keyRaw] = keyRaw;
            }

            list.Add(r);
        }

        var slices = groups.Select(kv =>
        {
            var value = (double)Aggregate(kv.Value, agg, field);
            if (scale is not 0d and not 1d)
            {
                value /= scale;
            }

            return new PanelSlice(display[kv.Key], value);
        });

        slices = order switch
        {
            PanelSliceOrder.DimAsc => slices.OrderBy(s => s.Key, StringComparer.Ordinal),
            PanelSliceOrder.DimDesc => slices.OrderByDescending(s => s.Key, StringComparer.Ordinal),
            _ => slices.OrderByDescending(s => s.Value)
        };

        var list2 = slices.ToList();
        if (topN is int n && n >= 0 && order == PanelSliceOrder.ValueDesc)
        {
            list2 = list2.Take(n).ToList();
        }

        return list2;
    }

    /// <summary>Pareto: top N por medida (desc) + porcentaje acumulado sobre el gran total (todas las
    /// categorias, no solo el top). Devuelve categorias, barras (escaladas) y acumulado en %.</summary>
    public static (List<string> Cats, List<double> Bars, List<double> Cum) Pareto(
        IEnumerable<PanelRow> rows, string dim, string? agg, string? field, double scale = 1d, int? topN = 20)
    {
        var all = GroupAggregate(rows, dim, agg, field, scale: 1d, topN: null, order: PanelSliceOrder.ValueDesc,
            includeBlank: true, blankLabel: "(sin)");
        var grand = all.Sum(s => s.Value);
        var top = topN is int n && n >= 0 ? all.Take(n).ToList() : all;

        var cats = new List<string>(top.Count);
        var bars = new List<double>(top.Count);
        var cum = new List<double>(top.Count);
        var running = 0d;
        foreach (var s in top)
        {
            running += s.Value;
            cats.Add(s.Key);
            bars.Add(scale is not 0d and not 1d ? s.Value / scale : s.Value);
            cum.Add(grand > 0d ? running / grand * 100d : 0d);
        }

        return (cats, bars, cum);
    }

    /// <summary>Matriz cruzada rowDim x colDim con una agregacion por celda. Filas ordenadas por total
    /// desc (top), columnas por total desc.</summary>
    public static PanelMatrix Matrix(
        IEnumerable<PanelRow> rows, string rowDim, string colDim, string? agg, string? field,
        int rowTop = 10)
    {
        var cells = new Dictionary<(string, string), double>();
        var rowTotals = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
        var colTotals = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
        var buckets = new Dictionary<(string, string), List<PanelRow>>();

        foreach (var r in rows)
        {
            var rk = Norm(r.GetValueOrDefault(rowDim));
            var ck = Norm(r.GetValueOrDefault(colDim));
            if (rk.Length == 0 || ck.Length == 0)
            {
                continue;
            }

            if (!buckets.TryGetValue((rk, ck), out var list))
            {
                buckets[(rk, ck)] = list = new List<PanelRow>();
            }

            list.Add(r);
        }

        foreach (var kv in buckets)
        {
            var value = (double)Aggregate(kv.Value, agg, field);
            cells[kv.Key] = value;
            rowTotals[kv.Key.Item1] = rowTotals.GetValueOrDefault(kv.Key.Item1) + value;
            colTotals[kv.Key.Item2] = colTotals.GetValueOrDefault(kv.Key.Item2) + value;
        }

        var rowKeys = rowTotals.OrderByDescending(kv => kv.Value).Select(kv => kv.Key).Take(rowTop).ToList();
        var colKeys = colTotals.OrderByDescending(kv => kv.Value).Select(kv => kv.Key).ToList();
        var max = cells.Count > 0 ? cells.Values.Max() : 0d;

        return new PanelMatrix { RowKeys = rowKeys, ColKeys = colKeys, Cells = cells, Max = max };
    }

    /// <summary>Filas de una tabla agrupada. Cada columna es un campo directo (primer valor del grupo)
    /// o una agregacion. Ordena por la primera columna agregada (desc) si existe. Devuelve, por fila,
    /// el valor CRUDO de cada columna (decimal para agregadas, string para directas) para que el
    /// formateo lo aplique la capa de presentacion. Con <paramref name="orderBy"/> (Label o Field de una
    /// columna) ordena por esa columna segun su tipo (fecha / numero / texto, vacios al final) en la direccion
    /// <paramref name="orderDir"/> (asc | desc, desc por defecto), siempre ANTES de recortar con TopN.</summary>
    public static List<List<object?>> TableRows(
        IEnumerable<PanelRow> rows, string groupBy, IReadOnlyList<PanelColumn> columns, int? topN,
        string? orderBy = null, string? orderDir = null)
    {
        var groups = new Dictionary<string, List<PanelRow>>(StringComparer.OrdinalIgnoreCase);
        foreach (var r in rows)
        {
            var key = Norm(r.GetValueOrDefault(groupBy));
            if (!groups.TryGetValue(key, out var list))
            {
                groups[key] = list = new List<PanelRow>();
            }

            list.Add(r);
        }

        var firstAggIdx = -1;
        for (var i = 0; i < columns.Count; i++)
        {
            if (!string.IsNullOrWhiteSpace(columns[i].Agg))
            {
                firstAggIdx = i;
                break;
            }
        }

        var result = new List<List<object?>>();
        foreach (var g in groups)
        {
            var cells = new List<object?>(columns.Count);
            foreach (var col in columns)
            {
                if (!string.IsNullOrWhiteSpace(col.Agg))
                {
                    cells.Add(Aggregate(g.Value, col.Agg, col.AggField));
                }
                else
                {
                    var f = col.Field ?? groupBy;
                    cells.Add(g.Value.Count > 0 ? g.Value[0].GetValueOrDefault(f) : null);
                }
            }

            result.Add(cells);
        }

        var orderIdx = FindColumnIndex(columns, orderBy);
        if (orderIdx >= 0)
        {
            var desc = !string.Equals((orderDir ?? "").Trim(), "asc", StringComparison.OrdinalIgnoreCase);
            result = SortByColumn(result, orderIdx, ColumnSortKind(result, orderIdx, columns[orderIdx]), desc);
        }
        else if (firstAggIdx >= 0)
        {
            result = result
                .OrderByDescending(row => row[firstAggIdx] is decimal d ? d : 0m)
                .ToList();
        }

        if (topN is int n && n >= 0)
        {
            result = result.Take(n).ToList();
        }

        return result;
    }

    /// <summary>Indice de la columna cuyo Label o Field coincide con <paramref name="name"/> (sin distinguir
    /// mayusculas; gana el Label). -1 si no hay nombre o no coincide ninguna.</summary>
    public static int FindColumnIndex(IReadOnlyList<PanelColumn> columns, string? name)
    {
        var n = (name ?? "").Trim();
        if (n.Length == 0)
        {
            return -1;
        }

        for (var i = 0; i < columns.Count; i++)
        {
            if (string.Equals((columns[i].Label ?? "").Trim(), n, StringComparison.OrdinalIgnoreCase))
            {
                return i;
            }
        }

        for (var i = 0; i < columns.Count; i++)
        {
            if (string.Equals((columns[i].Field ?? "").Trim(), n, StringComparison.OrdinalIgnoreCase))
            {
                return i;
            }
        }

        return -1;
    }

    private enum SortKind { Date, Number, Text }

    /// <summary>Tipo de comparacion de una columna: por el Format si lo declara (date/datetime = fecha;
    /// money/moneyM/percent/int = numero); si no, por los datos: agregada = numero; si todos los valores no
    /// vacios son numeros = numero; si todos son fechas = fecha; si no, texto. Numero antes que fecha para
    /// que un "2024" o un "15" no se lean como fecha.</summary>
    private static SortKind ColumnSortKind(List<List<object?>> rows, int idx, PanelColumn col)
    {
        switch ((col.Format ?? "").Trim().ToLowerInvariant())
        {
            case "date":
            case "datetime":
                return SortKind.Date;
            case "money":
            case "moneym":
            case "percent":
            case "int":
                return SortKind.Number;
        }

        if (!string.IsNullOrWhiteSpace(col.Agg))
        {
            return SortKind.Number;
        }

        var values = rows.Select(r => r[idx]).Where(v => Norm(v).Length > 0).ToList();
        if (values.Count == 0)
        {
            return SortKind.Text;
        }

        if (values.All(v => AsDecimal(v).HasValue))
        {
            return SortKind.Number;
        }

        return values.All(v => AsDate(v).HasValue) ? SortKind.Date : SortKind.Text;
    }

    /// <summary>Orden estable por la columna <paramref name="idx"/>; los vacios (o no convertibles al tipo)
    /// quedan SIEMPRE al final, en asc y en desc.</summary>
    private static List<List<object?>> SortByColumn(List<List<object?>> rows, int idx, SortKind kind, bool desc)
    {
        IOrderedEnumerable<List<object?>> ordered;
        switch (kind)
        {
            case SortKind.Date:
                ordered = rows.OrderBy(r => AsDate(r[idx]).HasValue ? 0 : 1);
                ordered = desc
                    ? ordered.ThenByDescending(r => AsDate(r[idx]) ?? DateTimeOffset.MinValue)
                    : ordered.ThenBy(r => AsDate(r[idx]) ?? DateTimeOffset.MinValue);
                break;
            case SortKind.Number:
                ordered = rows.OrderBy(r => AsDecimal(r[idx]).HasValue ? 0 : 1);
                ordered = desc
                    ? ordered.ThenByDescending(r => AsDecimal(r[idx]) ?? 0m)
                    : ordered.ThenBy(r => AsDecimal(r[idx]) ?? 0m);
                break;
            default:
                var cmp = StringComparer.Create(CultureInfo.GetCultureInfo("es-CO"), CompareOptions.IgnoreCase);
                ordered = rows.OrderBy(r => Norm(r[idx]).Length > 0 ? 0 : 1);
                ordered = desc
                    ? ordered.ThenByDescending(r => Norm(r[idx]), cmp)
                    : ordered.ThenBy(r => Norm(r[idx]), cmp);
                break;
        }

        return ordered.ToList();
    }

    // ---- Formato de valores (dinero / millones / porcentaje / entero) ----

    public static string Format(decimal value, string? format)
    {
        switch ((format ?? "int").Trim().ToLowerInvariant())
        {
            case "money":
                return "$" + value.ToString("N0", Inv);
            case "moneym":
                return "$" + (value / 1_000_000m).ToString("N0", Inv) + " M";
            case "percent":
                return value.ToString("0.#", Inv) + "%";
            default:
                return value.ToString("N0", Inv);
        }
    }

    // ---- Formato de columnas de tabla que NO son agregadas (campo directo) ----
    // Aplica el 'format' de la columna a un valor crudo. Cubre fechas ("date"/"datetime") y los
    // formatos numericos ya conocidos; si el valor no encaja con el formato, cae a Norm (texto plano).
    // Cultura invariante para que PG y SQL Server coincidan. Null/vacio -> celda vacia.

    /// <summary>Texto a MOSTRAR de una celda de campo directo, respetando col.Format.</summary>
    public static string FormatValue(object? raw, string? format)
    {
        if (raw is null) { return ""; }
        var f = (format ?? "").Trim().ToLowerInvariant();
        switch (f)
        {
            case "date":
            case "datetime":
                {
                    var d = AsDate(raw);
                    if (d is null) { return Norm(raw); }
                    return f == "datetime"
                        ? d.Value.ToString("yyyy-MM-dd HH:mm", Inv)
                        : d.Value.ToString("yyyy-MM-dd", Inv);
                }
            case "money":
            case "moneym":
            case "percent":
            case "int":
                {
                    var dec = AsDecimal(raw);
                    return dec.HasValue ? Format(dec.Value, f) : Norm(raw);
                }
            default:
                return Norm(raw);
        }
    }

    /// <summary>Valor REAL (numero/fecha nativos) de una celda para exportar a Excel, respetando col.Format.
    /// Asi Excel puede ordenar y sumar; si no encaja con el formato, exporta el texto normalizado.</summary>
    public static object? ExportValue(object? raw, string? format)
    {
        if (raw is null) { return null; }
        var f = (format ?? "").Trim().ToLowerInvariant();
        switch (f)
        {
            case "date":
            case "datetime":
                {
                    var d = AsDate(raw);
                    return d?.DateTime ?? (object?)Norm(raw);
                }
            case "money":
            case "moneym":
            case "percent":
            case "int":
                {
                    var dec = AsDecimal(raw);
                    return dec.HasValue ? dec.Value : (object?)Norm(raw);
                }
            default:
                // Sin formato: si ya viene tipado nativo, exportar tal cual; si no, texto.
                return raw is decimal or double or float or int or long or short or DateTime or DateTimeOffset
                    ? raw
                    : Norm(raw);
        }
    }
}
