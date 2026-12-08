using System.Globalization;
using System.Text.Json;
using Ecorex.Application.Common;
using Ecorex.Application.DataContainers;
using Ecorex.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Application.Forms.Lookups;

/// <summary>
/// Adaptador de lookup sobre un contenedor de datos generico (ola F1, doc 01 D4). SourceRef es el
/// id del contenedor (tabla). El valor guardado es el id de la FILA; DisplayField y el mapa de
/// autollenado usan NOMBRES de columna del contenedor. Reusa <see cref="IDataContainerService"/>
/// (tenant-scoped por el filtro global) para no re-consultar celdas a mano.
/// </summary>
public sealed class DataContainerLookupSource : IFormLookupSource
{
    // Tope de filas que se traen para paginar en memoria (los contenedores no son catalogos
    // masivos como Directorio/Inventario). Si un contenedor supera esto, la pagina se acota.
    private const int FetchCap = 500;

    private readonly IDataContainerService _containers;
    private readonly IApplicationDbContext _db;

    public DataContainerLookupSource(IDataContainerService containers, IApplicationDbContext db)
    {
        _containers = containers;
        _db = db;
    }

    public FormSourceKind Kind => FormSourceKind.DataContainer;

    public async Task<FormLookupPage> SearchAsync(FormLookupRequest request, CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(request.SourceRef, out var containerId))
        {
            return new FormLookupPage(Array.Empty<FormLookupItem>(), 0, false);
        }

        var nameToCol = await GetColumnMapAsync(containerId, cancellationToken);
        if (nameToCol is null) { return new FormLookupPage(Array.Empty<FormLookupItem>(), 0, false); }

        // Filtros de igualdad ya resueltos (fijos + cascada resuelta por el renderer). Se aplican
        // ANTES de paginar para que el total refleje lo filtrado. Una columna desconocida no matchea
        // nada (lista vacia), nunca se ignora en silencio. Sin EqFilters (columna de GRILLA) se toma el
        // filtro plano del FilterJson, cuyos tokens {columna} ya sustituyo el renderer con la fila.
        var eqFilters = request.EqFilters ?? GridFilters(request.FilterJson);
        var eq = ResolveEqColumns(eqFilters, nameToCol);

        // Con filtro se trae mas para no perder filas que caigan despues del tope (p.ej. articulos de
        // una familia en un catalogo grande); la pagina sigue acotada abajo. La busqueda (texto tecleado,
        // o si no hay, un valor del filtro de igualdad como pre-filtro) se resuelve EN LA BD antes del tope,
        // asi un catalogo de miles de filas no queda truncado a las primeras FetchCap.
        var search = !string.IsNullOrWhiteSpace(request.Query) ? request.Query : NarrowingValue(eq);
        var rows = await _containers.ListRowsAsync(containerId, search, parentRowId: null,
            take: eq is { Count: > 0 } ? FetchCap * 10 : FetchCap, ct: cancellationToken);
        if (eq is not null)
        {
            if (eq.Count == 0) { return new FormLookupPage(Array.Empty<FormLookupItem>(), 0, false); }
            rows = rows
                .Where(r => eq.All(f =>
                    ValuesEqual(r.ValuesByColumnId.TryGetValue(f.ColId, out var v) ? v : null, f.Expected)))
                .ToList();
        }

        var total = rows.Count;
        var page = rows
            .Skip(Math.Max(0, request.Skip))
            .Take(Math.Clamp(request.Take, 1, 100))
            .Select(r => ToItem(r.Id, r.ValuesByColumnId, nameToCol, request.DisplayField, request.Fields))
            .ToList();

        return new FormLookupPage(page, total, request.Skip + page.Count < total);
    }

    public async Task<FormLookupItem?> ResolveAsync(string sourceRef, string value, IReadOnlyList<string> fields, CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(sourceRef, out var containerId) || !Guid.TryParse(value, out var rowId))
        {
            return null;
        }

        var nameToCol = await GetColumnMapAsync(containerId, cancellationToken);
        if (nameToCol is null) { return null; }

        // Valida que la fila EXISTA, sea de ESE contenedor y del tenant (filtro global).
        var exists = await _db.DataContainerRows.AsNoTracking()
            .AnyAsync(r => r.Id == rowId && r.ContainerId == containerId, cancellationToken);
        if (!exists) { return null; }

        var cells = await _db.DataContainerCells.AsNoTracking()
            .Where(c => c.RowId == rowId)
            .Select(c => new { c.ColumnId, c.Value })
            .ToListAsync(cancellationToken);
        var values = cells.ToDictionary(c => c.ColumnId, c => c.Value);

        return ToItem(rowId, values, nameToCol, displayField: null, fields);
    }

    public async Task<string?> MatchAsync(string sourceRef, IReadOnlyDictionary<string, string> match, string returnField, CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(sourceRef, out var containerId) || match.Count == 0 || string.IsNullOrWhiteSpace(returnField))
        {
            return null;
        }
        var nameToCol = await GetColumnMapAsync(containerId, cancellationToken);
        if (nameToCol is null || !nameToCol.TryGetValue(returnField, out var returnColId))
        {
            return null;
        }

        // Traduce nombres de columna de match -> ids; una columna desconocida = no puede matchear.
        var matchCols = new List<(Guid ColId, string Expected)>();
        foreach (var (col, expected) in match)
        {
            if (!nameToCol.TryGetValue(col, out var cid)) { return null; }
            matchCols.Add((cid, expected));
        }

        // Pre-filtro EN LA BD por uno de los valores esperados (contiene, sin distinguir mayusculas) y luego
        // igualdad exacta en memoria: sin esto solo se miraban las primeras FetchCap filas del contenedor.
        var rows = await _containers.ListRowsAsync(containerId, NarrowingValue(matchCols), parentRowId: null,
            take: FetchCap * 10, ct: cancellationToken);
        foreach (var row in rows)
        {
            var hit = true;
            foreach (var (colId, expected) in matchCols)
            {
                var cell = row.ValuesByColumnId.TryGetValue(colId, out var v) ? v : null;
                if (!ValuesEqual(cell, expected)) { hit = false; break; }
            }
            if (hit)
            {
                return row.ValuesByColumnId.TryGetValue(returnColId, out var rv) ? rv : null;
            }
        }
        return null;
    }

    /// <summary>Filtro de una columna de grilla: forma plana {"col":"valor"} u objeto "fixed". Un valor vacio
    /// (token {columna} de una celda aun sin llenar, p.ej. sin familia) NO filtra: se ofrece todo el
    /// catalogo. Null si no hay filtro util. JSON invalido = sin filtro.</summary>
    internal static IReadOnlyDictionary<string, string>? GridFilters(string? filterJson)
    {
        if (string.IsNullOrWhiteSpace(filterJson)) { return null; }
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        try
        {
            using var doc = JsonDocument.Parse(filterJson);
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object) { return null; }
            var src = root.TryGetProperty("fixed", out var fx) && fx.ValueKind == JsonValueKind.Object ? fx : root;
            foreach (var p in src.EnumerateObject())
            {
                if (p.Value.ValueKind != JsonValueKind.String) { continue; }
                var v = p.Value.GetString()?.Trim();
                if (!string.IsNullOrEmpty(v)) { map[p.Name] = v; }
            }
        }
        catch (JsonException) { return null; }
        return map.Count == 0 ? null : map;
    }

    // Traduce los filtros de igualdad (nombre de columna -> valor esperado) a ids de columna. Devuelve
    // null si no hay filtros. Si alguna columna no existe en la tabla, devuelve lista VACIA: no hay como
    // satisfacer el filtro, asi que la busqueda no debe traer nada (en vez de ignorarlo).
    private static IReadOnlyList<(Guid ColId, string Expected)>? ResolveEqColumns(
        IReadOnlyDictionary<string, string>? filters, Dictionary<string, Guid> nameToCol)
    {
        if (filters is null || filters.Count == 0) { return null; }
        var list = new List<(Guid, string)>(filters.Count);
        foreach (var (col, expected) in filters)
        {
            if (!nameToCol.TryGetValue(col, out var cid)) { return Array.Empty<(Guid, string)>(); }
            list.Add((cid, expected));
        }
        return list;
    }

    /// <summary>Valor para pre-filtrar en la BD (busqueda "contiene") antes de la igualdad exacta en memoria.
    /// Prefiere un valor NO numerico: la igualdad numerica acepta 3 == 3.0 y "3.0" no esta contenido en "3".
    /// Null si no hay filtros o solo hay numeros (entonces no se pre-filtra).</summary>
    internal static string? NarrowingValue(IReadOnlyList<(Guid ColId, string Expected)>? filters)
    {
        if (filters is null) { return null; }
        foreach (var (_, expected) in filters)
        {
            var v = expected?.Trim();
            if (!string.IsNullOrEmpty(v) && !decimal.TryParse(v, NumberStyles.Any, CultureInfo.InvariantCulture, out _))
            {
                return v;
            }
        }
        return null;
    }

    // Igualdad EXACTA (decision del usuario): numerica si ambos lados son numero (3 == 3.0), si no
    // texto case-insensitive (asi "<3" == "<3"). Espacios al borde no cuentan.
    private static bool ValuesEqual(string? a, string? b)
    {
        var x = (a ?? string.Empty).Trim();
        var y = (b ?? string.Empty).Trim();
        if (decimal.TryParse(x, NumberStyles.Any, CultureInfo.InvariantCulture, out var nx)
            && decimal.TryParse(y, NumberStyles.Any, CultureInfo.InvariantCulture, out var ny))
        {
            return nx == ny;
        }
        return string.Equals(x, y, StringComparison.OrdinalIgnoreCase);
    }

    public async Task<IReadOnlyList<FormLookupSourceOption>> ListSourcesAsync(CancellationToken cancellationToken = default)
    {
        var all = await _containers.ListAsync(cancellationToken);
        return all.Select(c => new FormLookupSourceOption(c.Id.ToString(), c.Name)).ToList();
    }

    public async Task<IReadOnlyList<FormLookupFieldMeta>> DescribeFieldsAsync(string? sourceRef, CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(sourceRef, out var containerId)) { return Array.Empty<FormLookupFieldMeta>(); }
        var detail = await _containers.GetAsync(containerId, cancellationToken);
        if (detail is null) { return Array.Empty<FormLookupFieldMeta>(); }

        var list = new List<FormLookupFieldMeta> { new("id", "Id (fila)") };
        foreach (var col in detail.Columns.OrderBy(c => c.SortOrder))
        {
            list.Add(new FormLookupFieldMeta(col.Name, col.Name));
        }
        return list;
    }

    private async Task<Dictionary<string, Guid>?> GetColumnMapAsync(Guid containerId, CancellationToken cancellationToken)
    {
        var detail = await _containers.GetAsync(containerId, cancellationToken);
        if (detail is null) { return null; }
        var map = new Dictionary<string, Guid>(StringComparer.OrdinalIgnoreCase);
        foreach (var col in detail.Columns) { map[col.Name] = col.Id; }
        return map;
    }

    private static FormLookupItem ToItem(
        Guid rowId, IReadOnlyDictionary<Guid, string?> valuesByCol, Dictionary<string, Guid> nameToCol,
        string? displayField, IReadOnlyList<string> fields)
    {
        string? ValueOf(string fieldName)
        {
            if (string.Equals(fieldName, "id", StringComparison.OrdinalIgnoreCase)) { return rowId.ToString(); }
            return nameToCol.TryGetValue(fieldName, out var colId) && valuesByCol.TryGetValue(colId, out var v) ? v : null;
        }

        var display = !string.IsNullOrEmpty(displayField) ? ValueOf(displayField) : null;
        if (string.IsNullOrEmpty(display))
        {
            // Fallback: primera columna con valor, o el id.
            display = valuesByCol.Values.FirstOrDefault(v => !string.IsNullOrEmpty(v)) ?? rowId.ToString();
        }

        var picked = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        foreach (var key in fields) { picked[key] = ValueOf(key); }

        return new FormLookupItem(rowId.ToString(), display!, picked);
    }
}
