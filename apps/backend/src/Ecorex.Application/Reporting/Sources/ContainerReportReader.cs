using System.Linq.Expressions;
using Ecorex.Application.Common;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Application.Reporting.Sources;

/// <summary>
/// Lee una fuente reportable de tipo CONTENEDOR (DataModel/DataContainer, modelo EAV). La clave de la
/// fuente es "container:{guid}". Como <c>DataContainerRows</c> lleva el filtro global tenant, un tenant
/// que pida el contenedor de otro obtiene VACIO (el contenedor mismo es invisible y sus filas quedan
/// filtradas): aislamiento por construccion.
///
/// Desde v0.16.451 (adenda ADR-0194) TODO corre en la BD sobre todas las filas: cada filtro (texto, numero, fecha,
/// booleano; =, distinto, contiene, en, &gt;, &gt;=, &lt;, &lt;=, entre, vacio) es un EXISTS sobre las celdas, y las
/// agregaciones (conteo, suma, promedio, minimo, maximo; por grupo o total; por periodo de fecha) son GROUP BY en el
/// servidor. Las celdas guardan texto: fechas y numeros se comparan con las funciones de conversion segura
/// (<see cref="ContainerValueFunctions"/>) que la migracion crea en ambos motores; lo mal formado queda fuera. El tope
/// <see cref="MaterializeCap"/> aplica SOLO a los listados (modo tabular), nunca a los totales.
/// </summary>
public sealed class ContainerReportReader
{
    public const string KeyPrefix = "container:";

    /// <summary>Tope de filas de un LISTADO (modo tabular). Los agregados no tienen tope: cuentan todas las filas.</summary>
    public const int MaterializeCap = 50_000;

    private readonly IApplicationDbContext _db;
    private readonly int _listCap;

    /// <param name="listCap">Tope de filas de los listados (por defecto <see cref="MaterializeCap"/>; las pruebas lo bajan
    /// para demostrar que los agregados NO dependen de el).</param>
    public ContainerReportReader(IApplicationDbContext db, int listCap = MaterializeCap)
    {
        _db = db;
        _listCap = listCap > 0 ? listCap : MaterializeCap;
    }

    public static bool Handles(string sourceKey) => sourceKey.StartsWith(KeyPrefix, StringComparison.OrdinalIgnoreCase);

    public static string KeyFor(Guid containerId) => KeyPrefix + containerId;

    public static Guid? ParseId(string sourceKey) =>
        Guid.TryParse(sourceKey.AsSpan(KeyPrefix.Length), out var id) ? id : null;

    /// <summary>Mapea el tipo de columna del contenedor al tipo logico reportable. Null si no es escalar.</summary>
    public static ReportFieldType? MapType(DataContainerColumnType type) => type switch
    {
        DataContainerColumnType.Text => ReportFieldType.Text,
        DataContainerColumnType.Number => ReportFieldType.Number,
        DataContainerColumnType.Decimal => ReportFieldType.Decimal,
        DataContainerColumnType.Date => ReportFieldType.Date,
        DataContainerColumnType.Boolean => ReportFieldType.Boolean,
        _ => null // Submodel / Reference / RelationMany: no son escalares reportables en v1.
    };

    /// <summary>Construye el descriptor de catalogo de un contenedor a partir de sus columnas escalares.</summary>
    public async Task<ReportSourceDescriptor?> DescribeAsync(Guid containerId, CancellationToken ct = default)
    {
        var container = await _db.DataContainers.AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == containerId, ct);
        if (container is null)
        {
            return null;
        }

        var fields = await BuildFieldsAsync(containerId, ct);
        return new ReportSourceDescriptor(KeyFor(containerId), container.Name, ReportSourceKind.Container, fields);
    }

    private async Task<IReadOnlyList<ReportField>> BuildFieldsAsync(Guid containerId, CancellationToken ct)
    {
        var cols = await _db.DataContainerColumns.AsNoTracking()
            .Where(c => c.ContainerId == containerId)
            .OrderBy(c => c.SortOrder)
            .ToListAsync(ct);

        var fields = new List<ReportField>();
        foreach (var c in cols)
        {
            var t = MapType(c.Type);
            if (t is null)
            {
                continue;
            }

            var isNumeric = t is ReportFieldType.Number or ReportFieldType.Decimal;
            fields.Add(new ReportField(c.Id.ToString(), c.Name, t.Value, CanFilter: true, CanGroup: true, CanAggregate: isNumeric));
        }

        return fields;
    }

    public async Task<ReportDataSet> QueryAsync(ReportSourceDescriptor descriptor, ReportQuerySpec spec, ReportContext ctx, CancellationToken ct = default)
    {
        var colTypes = ColumnTypes(descriptor);
        var q = FilteredRows(descriptor, spec.Filters, colTypes);

        return spec.IsAggregated
            ? await AggregateAsync(descriptor, spec, q, ct)
            : await TabularAsync(descriptor, spec, q, colTypes, ct);
    }

    /// <summary>
    /// Agrupar por PERIODO (ADR-0206) en la BD: agrupa por DIA (clave yyyy-MM-dd de la fecha) en el servidor y luego
    /// junta los dias en semana/mes/trimestre/anio en memoria (a lo sumo unos cientos de dias). Conteo, suma, minimo y
    /// maximo se combinan exactos; el promedio sale de suma/cantidad. Mismas columnas y orden que
    /// <see cref="ReportPeriodGrouping.Aggregate"/>.
    /// </summary>
    public async Task<ReportDataSet> QueryByPeriodAsync(ReportSourceDescriptor descriptor, ReportQuerySpec spec, ReportDatePeriod period, CancellationToken ct = default)
    {
        var colTypes = ColumnTypes(descriptor);
        var q = FilteredRows(descriptor, spec.Filters, colTypes);
        var groupField = descriptor.FindField(spec.GroupBy[0])
            ?? throw new ReportValidationException($"Campo de agrupacion desconocido: '{spec.GroupBy[0]}'.");
        var aggregates = AggregatesOf(spec, groupField, descriptor);

        var days = await GroupStatsAsync(q, ColumnId(groupField.Key), dayKey: true, NumericFields(aggregates), ct);

        var buckets = new Dictionary<string, GroupStat>(StringComparer.Ordinal);
        GroupStat? noDate = null;
        foreach (var d in days)
        {
            var key = d.Key is null ? null : ReportPeriodGrouping.BucketKey(d.Key, period);
            if (key is null)
            {
                noDate = noDate is null ? d.WithKey(null) : noDate.Merge(d);
                continue;
            }

            buckets[key] = buckets.TryGetValue(key, out var acc) ? acc.Merge(d) : d.WithKey(key);
        }

        var columns = ReportPeriodGrouping.Columns(spec, groupField, period);
        var rows = buckets.Values.Append(noDate).Where(g => g is not null)
            .Select(g => RowOf(g!, aggregates))
            .ToList();
        return ReportPeriodGrouping.Finish(columns, rows, spec);
    }

    // ---- Filtros (todos en la BD) ----

    private static Dictionary<string, ReportFieldType> ColumnTypes(ReportSourceDescriptor descriptor) =>
        descriptor.Fields.ToDictionary(f => f.Key, f => f.Type, StringComparer.OrdinalIgnoreCase);

    private static Guid ColumnId(string fieldKey) =>
        Guid.TryParse(fieldKey, out var id) ? id : throw new ReportValidationException($"Campo de contenedor invalido: '{fieldKey}'.");

    private IQueryable<DataContainerRow> FilteredRows(
        ReportSourceDescriptor descriptor, IEnumerable<ReportFilter> filters, Dictionary<string, ReportFieldType> colTypes)
    {
        var containerId = ParseId(descriptor.Key)
            ?? throw new ReportValidationException($"Clave de contenedor invalida: '{descriptor.Key}'.");

        IQueryable<DataContainerRow> q = _db.DataContainerRows.AsNoTracking()
            .Where(r => r.ContainerId == containerId);

        foreach (var f in filters)
        {
            var type = colTypes.TryGetValue(f.FieldKey, out var t) ? t : ReportFieldType.Text;
            q = ContainerFilterTranslator.Apply(q, ColumnId(f.FieldKey), type, f);
        }

        return q;
    }

    // ---- Listado (con tope) ----

    private async Task<ReportDataSet> TabularAsync(
        ReportSourceDescriptor descriptor, ReportQuerySpec spec, IQueryable<DataContainerRow> q,
        Dictionary<string, ReportFieldType> colTypes, CancellationToken ct)
    {
        var fields = spec.Fields.Count > 0
            ? spec.Fields.Select(k => descriptor.FindField(k)
                ?? throw new ReportValidationException($"Campo desconocido: '{k}'.")).ToList()
            : descriptor.Fields.ToList();

        var columns = fields.Select(f => new ReportColumn(f.Key, f.DisplayName, f.Type)).ToList();

        // Orden en la BD (antes del tope): el primero del spec manda. Fecha y numero ordenan por su valor convertido.
        IOrderedQueryable<DataContainerRow>? ordered = null;
        foreach (var s in spec.Sort)
        {
            if (!Guid.TryParse(s.FieldKey, out var colId))
            {
                continue;
            }

            ordered = (colTypes.TryGetValue(s.FieldKey, out var t) ? t : ReportFieldType.Text) switch
            {
                ReportFieldType.Number or ReportFieldType.Decimal => Order(q, ordered,
                    r => r.Cells.Where(c => c.ColumnId == colId).Select(c => ContainerValueFunctions.Number(c.Value)).FirstOrDefault(), s.Descending),
                ReportFieldType.Date => Order(q, ordered,
                    r => r.Cells.Where(c => c.ColumnId == colId).Select(c => ContainerValueFunctions.DateKey(c.Value)).FirstOrDefault(), s.Descending),
                _ => Order(q, ordered,
                    r => r.Cells.Where(c => c.ColumnId == colId).Select(c => c.Value).FirstOrDefault(), s.Descending)
            };
        }

        // Desempate estable (Id v7 ~ orden de llegada) para que el tope sea determinista.
        q = ordered is null ? q.OrderBy(r => r.Id) : ordered.ThenBy(r => r.Id);

        var limit = spec.Top is int top && top >= 0 ? Math.Min(top, _listCap) : _listCap;
        var wanted = fields.Select(f => ColumnId(f.Key)).Distinct().ToList();

        var rawRows = await q.Take(limit)
            .Select(r => new { r.Id, Cells = r.Cells.Where(c => wanted.Contains(c.ColumnId)).Select(c => new { c.ColumnId, c.Value }).ToList() })
            .ToListAsync(ct);

        var data = rawRows
            .Select(r =>
            {
                var byCol = new Dictionary<Guid, string?>();
                foreach (var c in r.Cells) { byCol.TryAdd(c.ColumnId, c.Value); }
                return (IReadOnlyList<object?>)fields
                    .Select(f => ReportValueConverter.Convert(byCol.GetValueOrDefault(ColumnId(f.Key)), f.Type))
                    .ToList();
            })
            .ToList();

        return new ReportDataSet(columns, data);
    }

    private static IOrderedQueryable<DataContainerRow> Order<TKey>(
        IQueryable<DataContainerRow> q, IOrderedQueryable<DataContainerRow>? ordered,
        Expression<Func<DataContainerRow, TKey>> key, bool descending)
    {
        if (ordered is null)
        {
            return descending ? q.OrderByDescending(key) : q.OrderBy(key);
        }

        return descending ? ordered.ThenByDescending(key) : ordered.ThenBy(key);
    }

    // ---- Agregados (en la BD, sin tope) ----

    private async Task<ReportDataSet> AggregateAsync(
        ReportSourceDescriptor descriptor, ReportQuerySpec spec, IQueryable<DataContainerRow> q, CancellationToken ct)
    {
        if (spec.GroupBy.Count > 1)
        {
            throw new ReportValidationException("Un contenedor soporta un solo campo de agrupacion.");
        }

        var groupField = spec.GroupBy.Count == 1
            ? descriptor.FindField(spec.GroupBy[0]) ?? throw new ReportValidationException($"Campo de agrupacion desconocido: '{spec.GroupBy[0]}'.")
            : null;
        var aggregates = AggregatesOf(spec, groupField, descriptor);

        var columns = new List<ReportColumn>();
        if (groupField is not null)
        {
            columns.Add(new ReportColumn(groupField.Key, groupField.DisplayName, groupField.Type));
        }

        foreach (var agg in aggregates)
        {
            var type = agg.Function == ReportAggregateFunction.Count ? ReportFieldType.Number : ReportFieldType.Decimal;
            columns.Add(new ReportColumn($"{agg.Function}_{agg.FieldKey}", ReportPeriodGrouping.AggregateLabel(agg.Function), type));
        }

        if (groupField is null)
        {
            // Total sin dimension (KPI): una sola fila con los agregados.
            var total = await TotalStatsAsync(q, NumericFields(aggregates), ct);
            var cells = RowOf(total, aggregates).Skip(1).ToList();
            return new ReportDataSet(columns, new List<IReadOnlyList<object?>> { cells });
        }

        var groups = await GroupStatsAsync(q, ColumnId(groupField.Key), dayKey: false, NumericFields(aggregates), ct);

        // Orden por defecto: la clave del grupo (sin valor al final); luego el pedido (el primero manda).
        IEnumerable<IReadOnlyList<object?>> rows = groups
            .OrderBy(g => g.Key is null).ThenBy(g => g.Key, StringComparer.Ordinal)
            .Select(g => RowOf(g, aggregates));
        foreach (var s in spec.Sort.Reverse())
        {
            var idx = columns.FindIndex(c => c.Key.Equals(s.FieldKey, StringComparison.OrdinalIgnoreCase));
            if (idx < 0) { continue; }
            rows = s.Descending
                ? rows.OrderByDescending(r => r[idx], InMemoryReportEngine.ValueComparer.Instance)
                : rows.OrderBy(r => r[idx], InMemoryReportEngine.ValueComparer.Instance);
        }

        return new ReportDataSet(columns, rows.ToList());
    }

    private static List<ReportAggregate> AggregatesOf(ReportQuerySpec spec, ReportField? groupField, ReportSourceDescriptor descriptor)
    {
        var aggregates = spec.Aggregates.Count > 0
            ? spec.Aggregates.ToList()
            : new List<ReportAggregate> { new(groupField?.Key ?? string.Empty, ReportAggregateFunction.Count) };

        foreach (var agg in aggregates.Where(a => a.Function != ReportAggregateFunction.Count))
        {
            var field = descriptor.FindField(agg.FieldKey)
                ?? throw new ReportValidationException($"Campo de agregacion desconocido: '{agg.FieldKey}'.");
            if (!field.CanAggregate)
            {
                throw new ReportValidationException($"El campo '{field.DisplayName}' no es numerico: no admite {agg.Function}.");
            }
        }

        return aggregates;
    }

    private static List<Guid> NumericFields(IEnumerable<ReportAggregate> aggregates) =>
        aggregates.Where(a => a.Function != ReportAggregateFunction.Count)
            .Select(a => ColumnId(a.FieldKey)).Distinct().ToList();

    /// <summary>Fila de salida: [clave, agregado1, agregado2, ...]. Count = filas del grupo; el resto sobre los valores numericos.</summary>
    private static IReadOnlyList<object?> RowOf(GroupStat g, IReadOnlyList<ReportAggregate> aggregates)
    {
        var cells = new List<object?>(aggregates.Count + 1) { g.Key };
        foreach (var agg in aggregates)
        {
            if (agg.Function == ReportAggregateFunction.Count)
            {
                cells.Add(g.Rows);
                continue;
            }

            var f = g.Fields.GetValueOrDefault(ColumnId(agg.FieldKey));
            if (f is null || f.Values == 0)
            {
                cells.Add(null);
                continue;
            }

            cells.Add(agg.Function switch
            {
                ReportAggregateFunction.Sum => f.Sum,
                ReportAggregateFunction.Avg => Math.Round(f.Sum / f.Values, 4),
                ReportAggregateFunction.Min => f.Min,
                ReportAggregateFunction.Max => f.Max,
                _ => null
            });
        }

        return cells;
    }

    /// <summary>Conteo y estadisticas por campo de TODAS las filas filtradas (sin agrupar).</summary>
    private async Task<GroupStat> TotalStatsAsync(IQueryable<DataContainerRow> q, IReadOnlyList<Guid> numericFields, CancellationToken ct)
    {
        var stat = new GroupStat(null, await q.LongCountAsync(ct));
        foreach (var fid in numericFields)
        {
            var values = from r in q
                         join vc in _db.DataContainerCells.Where(c => c.ColumnId == fid) on r.Id equals vc.RowId
                         select ContainerValueFunctions.Number(vc.Value);
            var n = await values.LongCountAsync(v => v != null, ct);
            stat.Fields[fid] = n == 0
                ? new FieldStat(0, 0m, null, null)
                : new FieldStat(n, await values.SumAsync(ct) ?? 0m, await values.MinAsync(ct), await values.MaxAsync(ct));
        }

        return stat;
    }

    /// <summary>
    /// Conteo por grupo (GROUP BY en la BD) y, por cada campo numerico, suma/cantidad/minimo/maximo por grupo. La
    /// clave es el texto de la celda de agrupacion o, con <paramref name="dayKey"/>, su dia (yyyy-MM-dd). Una consulta
    /// para el conteo y una por campo medido; se unen por la clave (ver <see cref="KeyIndex"/>).
    /// </summary>
    private async Task<List<GroupStat>> GroupStatsAsync(
        IQueryable<DataContainerRow> q, Guid groupColumnId, bool dayKey, IReadOnlyList<Guid> numericFields, CancellationToken ct)
    {
        var keyed = Keyed(q, groupColumnId, dayKey);

        var counts = await keyed.GroupBy(k => k.Key)
            .Select(g => new { g.Key, Rows = g.LongCount() })
            .ToListAsync(ct);
        var stats = counts.Select(c => new GroupStat(c.Key, c.Rows)).ToList();
        var index = new KeyIndex(stats);

        foreach (var fid in numericFields)
        {
            var values = from k in keyed
                         join vc in _db.DataContainerCells.Where(c => c.ColumnId == fid) on k.RowId equals vc.RowId
                         select new KeyedValue { Key = k.Key, Value = ContainerValueFunctions.Number(vc.Value) };

            var perGroup = await values.GroupBy(v => v.Key)
                .Select(g => new
                {
                    g.Key,
                    Values = g.LongCount(v => v.Value != null),
                    Sum = g.Sum(v => v.Value),
                    Min = g.Min(v => v.Value),
                    Max = g.Max(v => v.Value)
                })
                .ToListAsync(ct);

            foreach (var p in perGroup)
            {
                if (index.Find(p.Key) is GroupStat target)
                {
                    target.Fields[fid] = new FieldStat(p.Values, p.Sum ?? 0m, p.Min, p.Max);
                }
            }
        }

        return stats;
    }

    /// <summary>Cada fila filtrada con la clave de su grupo (LEFT JOIN a la celda: sin celda = grupo sin valor).</summary>
    private IQueryable<KeyedRow> Keyed(IQueryable<DataContainerRow> q, Guid groupColumnId, bool dayKey)
    {
        var groupCells = _db.DataContainerCells.Where(c => c.ColumnId == groupColumnId);
        return dayKey
            ? from r in q
              join gc in groupCells on r.Id equals gc.RowId into gj
              from gc in gj.DefaultIfEmpty()
              select new KeyedRow { RowId = r.Id, Key = ContainerValueFunctions.DateKey(gc == null ? null : gc.Value) }
            : from r in q
              join gc in groupCells on r.Id equals gc.RowId into gj
              from gc in gj.DefaultIfEmpty()
              select new KeyedRow { RowId = r.Id, Key = gc == null ? null : gc.Value };
    }

    private sealed class KeyedRow
    {
        public Guid RowId { get; init; }

        public string? Key { get; init; }
    }

    private sealed class KeyedValue
    {
        public string? Key { get; init; }

        public decimal? Value { get; init; }
    }

    /// <summary>Estadisticas de un campo numerico dentro de un grupo.</summary>
    private sealed record FieldStat(long Values, decimal Sum, decimal? Min, decimal? Max)
    {
        public FieldStat Merge(FieldStat o) => new(
            Values + o.Values, Sum + o.Sum,
            Min is null ? o.Min : o.Min is null ? Min : Math.Min(Min.Value, o.Min.Value),
            Max is null ? o.Max : o.Max is null ? Max : Math.Max(Max.Value, o.Max.Value));
    }

    /// <summary>Un grupo: su clave, cuantas filas tiene y las estadisticas de cada campo medido.</summary>
    private sealed class GroupStat
    {
        public GroupStat(string? key, long rows)
        {
            Key = key;
            Rows = rows;
        }

        public string? Key { get; }

        public long Rows { get; }

        public Dictionary<Guid, FieldStat> Fields { get; } = new();

        public GroupStat WithKey(string? key)
        {
            var g = new GroupStat(key, Rows);
            foreach (var (k, v) in Fields) { g.Fields[k] = v; }
            return g;
        }

        public GroupStat Merge(GroupStat o)
        {
            var g = new GroupStat(Key, Rows + o.Rows);
            foreach (var (k, v) in Fields) { g.Fields[k] = v; }
            foreach (var (k, v) in o.Fields) { g.Fields[k] = g.Fields.TryGetValue(k, out var mine) ? mine.Merge(v) : v; }
            return g;
        }
    }

    /// <summary>
    /// Une las consultas por clave de grupo. Primero exacto; si no, sin distinguir mayusculas ni espacios finales: en
    /// SQL Server la intercalacion por defecto agrupa "Publicado" y "publicado " juntos y cada consulta puede devolver
    /// una de las dos grafias. En PostgreSQL (sensible) siempre acierta el exacto.
    /// </summary>
    private sealed class KeyIndex
    {
        private readonly Dictionary<string, GroupStat> _exact = new(StringComparer.Ordinal);
        private readonly Dictionary<string, GroupStat> _loose = new(StringComparer.OrdinalIgnoreCase);
        private GroupStat? _null;

        public KeyIndex(IEnumerable<GroupStat> stats)
        {
            foreach (var s in stats)
            {
                if (s.Key is null) { _null = s; continue; }
                _exact.TryAdd(s.Key, s);
                _loose.TryAdd(s.Key.TrimEnd(), s);
            }
        }

        public GroupStat? Find(string? key)
        {
            if (key is null) { return _null; }
            return _exact.TryGetValue(key, out var s) ? s : _loose.GetValueOrDefault(key.TrimEnd());
        }
    }
}
