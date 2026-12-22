using System.Globalization;
using System.Text.Json;
using Ecorex.Application.Forms;
using Ecorex.Domain.Enums;

namespace Ecorex.Application.Forms.Calc;

/// <summary>
/// Columna de un GridDetail. Ademas de las propiedades de calculo (ola F2, doc 01 D5): formula por
/// fila (<see cref="Calc"/>), agregado de columna (<see cref="Agg"/>) y roll-up al encabezado
/// (<see cref="Rollup"/>), una columna declara su tipo de captura (D3): <see cref="Kind"/> "text"
/// (por defecto) o "select" con su lista <see cref="Options"/>, y si es <see cref="Required"/>. Se
/// parsea del OptionsJson de la pregunta; columnas viejas [{id,label}] siguen valiendo (todo lo
/// demas es opcional y cae a texto no-requerido).
/// </summary>
public sealed record FormGridColumn(
    string Id,
    string Label,
    string? Calc,
    FormAggregate Agg,
    string? Rollup,
    string Kind = "text",
    IReadOnlyList<FormOption>? Options = null,
    bool Required = false,
    string? AggWhen = null,
    // Ancho de la columna en px (DATO, en options_json). Null = el renderer usa un default por
    // tipo. Con esto la sesion de datos ajusta anchos sin tocar codigo.
    int? Width = null,
    // Formato de presentacion del valor (currency | percent | integer | decimal | document). Null =
    // sin formato (texto crudo). Solo afecta como se MUESTRA; el valor guardado sigue siendo el numero.
    string? Format = null,
    // CAP 1 (subtotales agrupados): si esta columna tiene agregado (Agg) y se declara GroupBy = id de
    // OTRA columna clave, ademas del total completo se calculan SUBTOTALES por grupo (SUMIF/COUNTIF...
    // por el valor de la columna clave). Se exponen en FormGridComputation.GroupSubtotals y los consume
    // el cross-grid (CAP 2) y el render agrupado (CAP 3). Null = solo total completo (comportamiento previo).
    string? GroupBy = null,
    // CAP 3 (render agrupado): marca esta columna como la CLAVE por la que la grilla se pinta AGRUPADA
    // (encabezado de grupo + filas + fila de subtotal por grupo), en pantalla y en impresion. A lo sumo una
    // columna por grilla la lleva. Es SOLO presentacion (el calculo no cambia). False = grilla plana (default).
    bool GroupRender = false,
    // Columna de GESTIONES (ADR-0085, Kind="gestion"): pildoras que abren subformularios LIGADOS A LA FILA.
    // Cada pildora apunta a una def-detalle por CODIGO. Null/vacio si la columna no es de tipo gestion.
    IReadOnlyList<FormGridPill>? Pills = null,
    // Valor MINIMO permitido en la celda (DATO, en options_json: "min"). Null = sin minimo. Con min=0 se
    // bloquean negativos. El renderer lo aplica en captura (input type=number min) y al guardar (clampa).
    decimal? Min = null,
    // Columna CONSECUTIVA/auto-numerada (Kind="seq", DATO en options_json: "seq"): read-only, se recalcula
    // segun la POSICION de la fila y se guarda en la celda (para que imprima con {{col.id}}). Formato:
    // "num" = 1,2,3...; cualquier otro (o null) = letras A,B,C...Z,AA,AB... Null si la columna no es seq.
    string? Seq = null,
    // Columna OCULTA (DATO en options_json: "hidden": true): existe en la definicion y su valor se CONSERVA y
    // viaja en cada fila (round-trip al guardar), pero NO se pinta al usuario (ni encabezado ni celda) ni se
    // exporta a Excel. Sirve para llevar una CLAVE tecnica por fila -p.ej. la clave de producto de una RFQ- sin
    // que el proveedor la vea o la altere. False = columna normal (comportamiento previo).
    bool Hidden = false,
    // Columna de ACTIVIDADES por linea (Kind="activities", ADR-0216): campo del formulario (o del formulario PADRE
    // cuando la grilla vive en un modal de gestion) cuyo valor precarga la "Asignacion" de una actividad nueva
    // (ej. "asesor"). Null = se precarga con el nombre del usuario en sesion.
    string? AssigneeFrom = null,
    // Columna que NO se imprime (DATO en options_json: "printHidden": true): al llenar se ve y se usa normalmente;
    // solo desaparece del documento impreso. Es lo contrario de Hidden. Ej.: la clave tecnica de un buscador.
    bool PrintHidden = false,
    // Columna de ACTIVIDADES (ADR-0257): campos del mini formulario ("fields" en options_json). Null = los de fabrica
    // (objetivo, fecha de realizacion y asignacion a un usuario). Ver FormGridActivities.FieldsOf.
    IReadOnlyList<FormGridActivityField>? ActivityFields = null,
    // Columna de ACTIVIDADES (ADR-0258): CODIGO del formulario hijo con que se llena cada actividad ("def" en
    // options_json). Null = mini formulario de ActivityFields.
    string? ActivityDefCode = null)
{
    /// <summary>La columna captura de una lista fija (Select).</summary>
    public bool IsSelect => string.Equals(Kind, "select", StringComparison.OrdinalIgnoreCase);

    /// <summary>La columna captura VARIAS opciones de una lista (MultiCheck). Valor de celda = arreglo JSON de ids.</summary>
    public bool IsMultiCheck => string.Equals(Kind, "multicheck", StringComparison.OrdinalIgnoreCase)
        || string.Equals(Kind, "multi", StringComparison.OrdinalIgnoreCase);

    /// <summary>La columna es de gestiones (pildoras que abren subformularios por fila).</summary>
    public bool IsGestion => string.Equals(Kind, "gestion", StringComparison.OrdinalIgnoreCase);

    /// <summary>La columna es CONSECUTIVA (auto-numerada por posicion de fila): read-only, se guarda para imprimir.</summary>
    public bool IsSeq => string.Equals(Kind, "seq", StringComparison.OrdinalIgnoreCase);

    /// <summary>La columna lleva el plan de ACTIVIDADES de la linea (ADR-0216): la celda es un arreglo JSON
    /// de <see cref="FormGridActivity"/>; se edita con un desplegable + mini formulario, no con un input.</summary>
    public bool IsActivities => string.Equals(Kind, "activities", StringComparison.OrdinalIgnoreCase);

    /// <summary>La columna captura una FECHA (input type=date; se guarda en ISO "yyyy-MM-dd").</summary>
    public bool IsDate => string.Equals(Kind, "date", StringComparison.OrdinalIgnoreCase);

    /// <summary>El consecutivo es NUMERICO (1,2,3...). Por defecto (o cualquier otro valor) es de LETRAS.</summary>
    public bool SeqIsNumeric => string.Equals(Seq, "num", StringComparison.OrdinalIgnoreCase);
}

/// <summary>Una pildora de la columna "gestion": abre la def-detalle <see cref="DefCode"/> ligada a la fila.</summary>
public sealed record FormGridPill(string Label, string DefCode, string? Color);

/// <summary>
/// Resultado del recalculo de una tabla. Ademas de las filas computadas y los roll-ups, expone
/// que FILAS quedaron FUERA del agregado por la condicion <c>aggWhen</c> (C4): el calculo es el
/// unico que sabe evaluarla, y el renderer necesita el dato para marcar la fila visualmente sin
/// volver a interpretar formulas.
/// </summary>
public sealed record FormGridComputation(
    List<Dictionary<string, string?>> Rows,
    Dictionary<string, string?> Rollups,
    IReadOnlyList<int> ExcludedRowIndexes,
    IReadOnlyDictionary<string, IReadOnlyList<int>> ExcludedRowIndexesByColumn,
    // CAP 1: subtotales por grupo de las columnas con Agg + GroupBy. columnaId -> (claveDeGrupo -> subtotal).
    // La clave de grupo es el valor NORMALIZADO de la columna clave (numero si aplica, si no texto en minusculas),
    // igual criterio de match que el resolve (VLOOKUP). Vacio si ninguna columna declara GroupBy.
    IReadOnlyDictionary<string, IReadOnlyDictionary<string, string?>> GroupSubtotals);

/// <summary>
/// Calculo de tablas (GridDetail) compartido por el renderer (UX inmediata) y el servidor
/// (revalidacion al guardar; fuente de verdad). Reusa <see cref="FormExpressionEvaluator"/> para
/// las formulas por fila; los agregados y el roll-up son aritmetica pura, sin SQL ni reflexion.
/// </summary>
public static class FormGridCalculator
{
    public static IReadOnlyList<FormGridColumn> ParseColumns(string? optionsJson)
    {
        var list = new List<FormGridColumn>();
        if (string.IsNullOrWhiteSpace(optionsJson)) { return list; }
        try
        {
            using var doc = JsonDocument.Parse(optionsJson);
            if (doc.RootElement.ValueKind != JsonValueKind.Array) { return list; }
            foreach (var el in doc.RootElement.EnumerateArray())
            {
                if (el.ValueKind != JsonValueKind.Object) { continue; }
                var id = el.TryGetProperty("id", out var pid) ? pid.GetString() : null;
                if (string.IsNullOrWhiteSpace(id)) { continue; }
                // El titulo visible se lee de "label"; si falta, se acepta el alias "name" (el agente lo usa por
                // analogia con otros esquemas) antes de caer al id. Asi el encabezado muestra "Tipo de Material"
                // y no "tipo_material" cuando la columna trae name en vez de label.
                var label = el.TryGetProperty("label", out var pl) && !string.IsNullOrWhiteSpace(pl.GetString()) ? pl.GetString()!
                    : el.TryGetProperty("name", out var pn) && !string.IsNullOrWhiteSpace(pn.GetString()) ? pn.GetString()!
                    : id;
                // Tolerancia de ALIAS camelCase: un autor (o el agente de IA) puede escribir la columna con las claves
                // del campo ("calcExpression"/"aggregate"/"controlType") en vez de las cortas ("calc"/"agg"/"type").
                // Solo se cae al alias cuando falta la clave canonica, asi que las columnas correctas no cambian y una
                // grilla escrita en camelCase deja de quedarse muda (calc/rollup no se perdian en silencio).
                var calc = el.TryGetProperty("calc", out var pc) ? pc.GetString()
                    : el.TryGetProperty("calcExpression", out var pce) ? pce.GetString() : null;
                var rollup = el.TryGetProperty("rollup", out var pr) ? pr.GetString() : null;
                var agg = FormAggregate.None;
                if ((el.TryGetProperty("agg", out var pa) || el.TryGetProperty("aggregate", out pa))
                    && Enum.TryParse<FormAggregate>(pa.GetString(), ignoreCase: true, out var parsed)) { agg = parsed; }
                // C4: condicion de INCLUSION del agregado ("aggWhen": "{sin_stock}=0"). Ausente =
                // se suman todas las filas, o sea el comportamiento de siempre.
                var aggWhen = el.TryGetProperty("aggWhen", out var paw) ? paw.GetString() : null;

                // D3: tipo de captura y, si es lista, sus opciones. "type" en el JSON por consistencia
                // con el campo (que usa control_type); aqui es solo "text" o "select".
                var kind = el.TryGetProperty("type", out var pt) ? (pt.GetString() ?? "text")
                    : el.TryGetProperty("controlType", out var pct) ? (pct.GetString() ?? "text") : "text";
                var required = el.TryGetProperty("required", out var prq) && prq.ValueKind == JsonValueKind.True;
                // Ancho por columna (px). Se acepta "width" o el alias corto "w". Solo si es un
                // numero positivo razonable; cualquier otra cosa se ignora y cae al default por tipo.
                int? width = null;
                if ((el.TryGetProperty("width", out var pw) || el.TryGetProperty("w", out pw))
                    && pw.ValueKind == JsonValueKind.Number && pw.TryGetInt32(out var wv) && wv is > 0 and <= 2000)
                {
                    width = wv;
                }
                var format = el.TryGetProperty("format", out var pfmt) ? pfmt.GetString() : null;
                // Minimo por columna ("min"): numero (o texto numerico) en cultura invariante. min=0 = sin
                // negativos. Cualquier otra cosa se ignora (sin minimo).
                decimal? min = null;
                if (el.TryGetProperty("min", out var pmin))
                {
                    if (pmin.ValueKind == JsonValueKind.Number && pmin.TryGetDecimal(out var mnv)) { min = mnv; }
                    else if (pmin.ValueKind == JsonValueKind.String
                        && decimal.TryParse(pmin.GetString(), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var mns)) { min = mns; }
                }
                // Columna consecutiva (Kind="seq"): formato del auto-numerado ("num" o "alpha"; default letras).
                var seq = el.TryGetProperty("seq", out var pseq) ? pseq.GetString() : null;
                // CAP 1: id de la columna clave por la que se agrupan los subtotales de ESTA columna agregada.
                var groupBy = el.TryGetProperty("groupBy", out var pgb) ? pgb.GetString() : null;
                // CAP 3: esta columna es la CLAVE de agrupacion visual de la grilla (opt-in de presentacion).
                var groupRender = el.TryGetProperty("groupRender", out var pgr) && pgr.ValueKind == JsonValueKind.True;
                // Columna oculta: se conserva el valor por fila pero no se pinta ni se exporta (clave tecnica).
                var hidden = el.TryGetProperty("hidden", out var phid) && phid.ValueKind == JsonValueKind.True;
                // Columna visible al llenar pero ausente del documento impreso.
                var printHidden = el.TryGetProperty("printHidden", out var pph) && pph.ValueKind == JsonValueKind.True;
                // ADR-0216: campo que precarga la "Asignacion" de las actividades de la linea.
                var assigneeFrom = el.TryGetProperty("assigneeFrom", out var paf) && paf.ValueKind == JsonValueKind.String ? paf.GetString() : null;
                List<FormOption>? options = null;
                if (el.TryGetProperty("options", out var po) && po.ValueKind == JsonValueKind.Array)
                {
                    options = new List<FormOption>();
                    foreach (var oe in po.EnumerateArray())
                    {
                        if (oe.ValueKind != JsonValueKind.Object) { continue; }
                        var oid = oe.TryGetProperty("id", out var poid) ? poid.GetString() : null;
                        if (string.IsNullOrWhiteSpace(oid)) { continue; }
                        var olabel = oe.TryGetProperty("label", out var pol) ? pol.GetString() ?? oid : oid;
                        // desc: ayuda de la opcion (la usa el catalogo de actividades, ADR-0216). Opcional.
                        var odesc = oe.TryGetProperty("desc", out var pod) && pod.ValueKind == JsonValueKind.String ? pod.GetString() : null;
                        options.Add(new FormOption(oid!, olabel, null, string.IsNullOrWhiteSpace(odesc) ? null : odesc));
                    }
                }

                // ADR-0085: pildoras de la columna "gestion" (def por codigo + color).
                List<FormGridPill>? pills = null;
                if (el.TryGetProperty("pills", out var pp) && pp.ValueKind == JsonValueKind.Array)
                {
                    pills = new List<FormGridPill>();
                    foreach (var pe in pp.EnumerateArray())
                    {
                        if (pe.ValueKind != JsonValueKind.Object) { continue; }
                        // Pildora oculta: se conserva en la config (editable en el diseñador) pero NO se renderiza.
                        if (pe.TryGetProperty("hidden", out var ph) && ph.ValueKind == JsonValueKind.True) { continue; }
                        var pdef = pe.TryGetProperty("def", out var pd) ? pd.GetString() : null;
                        if (string.IsNullOrWhiteSpace(pdef)) { continue; }
                        var plabel = pe.TryGetProperty("label", out var ppl) ? ppl.GetString() ?? pdef : pdef;
                        var pcolor = pe.TryGetProperty("color", out var pcol) ? pcol.GetString() : null;
                        pills.Add(new FormGridPill(plabel!, pdef!.Trim(), string.IsNullOrWhiteSpace(pcolor) ? null : pcolor));
                    }
                }

                list.Add(new FormGridColumn(
                    id!, label,
                    string.IsNullOrWhiteSpace(calc) ? null : calc,
                    agg,
                    string.IsNullOrWhiteSpace(rollup) ? null : rollup,
                    string.IsNullOrWhiteSpace(kind) ? "text" : kind.Trim().ToLowerInvariant(),
                    options,
                    required,
                    string.IsNullOrWhiteSpace(aggWhen) ? null : aggWhen,
                    width,
                    string.IsNullOrWhiteSpace(format) ? null : format.Trim().ToLowerInvariant(),
                    string.IsNullOrWhiteSpace(groupBy) ? null : groupBy.Trim(),
                    groupRender,
                    pills,
                    min,
                    string.IsNullOrWhiteSpace(seq) ? null : seq.Trim().ToLowerInvariant(),
                    hidden,
                    string.IsNullOrWhiteSpace(assigneeFrom) ? null : assigneeFrom.Trim(),
                    printHidden,
                    FormGridActivities.ParseFields(el),
                    el.TryGetProperty("def", out var pad) && pad.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(pad.GetString())
                        ? pad.GetString()!.Trim() : null));
            }
        }
        catch (JsonException) { /* columnas invalidas: tabla vacia */ }
        return list;
    }

    /// <summary>Consecutivo de LETRAS bijectivo (base 26): 0-&gt;A, 25-&gt;Z, 26-&gt;AA, 27-&gt;AB, 51-&gt;AZ, 52-&gt;BA...</summary>
    private static string SeqAlpha(int index)
    {
        var n = index + 1;
        var s = string.Empty;
        while (n > 0)
        {
            n--;
            s = (char)('A' + (n % 26)) + s;
            n /= 26;
        }
        return s;
    }

    /// <summary>Agrega los valores numericos de una columna segun el tipo de agregado.</summary>
    public static decimal? Aggregate(FormAggregate agg, IEnumerable<string?> rawValues)
    {
        var nums = rawValues
            .Where(v => !string.IsNullOrWhiteSpace(v))
            .Select(ParseNumber)
            .Where(n => n.HasValue).Select(n => n!.Value).ToList();
        return agg switch
        {
            FormAggregate.Sum => nums.Sum(),
            FormAggregate.Count => nums.Count,
            FormAggregate.Avg => nums.Count == 0 ? null : nums.Average(),
            FormAggregate.Min => nums.Count == 0 ? null : nums.Min(),
            FormAggregate.Max => nums.Count == 0 ? null : nums.Max(),
            _ => null,
        };
    }

    /// <summary>
    /// C4: decide si una fila ENTRA en el agregado de una columna. Condicion vacia = entra (es el
    /// comportamiento historico). Condicion INVALIDA tambien entra: preferimos fallar "abierto" a
    /// que un error de tipeo en la formula reduzca un total de dinero en silencio.
    /// </summary>
    public static bool RowIsIncluded(
        string? aggWhen,
        IReadOnlyDictionary<string, string?> row,
        IReadOnlyDictionary<string, string?>? headerValues = null)
    {
        if (string.IsNullOrWhiteSpace(aggWhen)) { return true; }
        var result = FormExpressionEvaluator.Evaluate(aggWhen, row, headerValues);
        return result is null || result.Value != 0m;
    }

    /// <summary>Agrega los valores numericos de una columna respetando su condicion <c>aggWhen</c>.</summary>
    public static decimal? Aggregate(
        FormGridColumn column,
        IEnumerable<Dictionary<string, string?>> rows,
        IReadOnlyDictionary<string, string?>? headerValues = null)
        => Aggregate(
            column.Agg,
            rows.Where(r => RowIsIncluded(column.AggWhen, r, headerValues)).Select(r => r.GetValueOrDefault(column.Id)));

    /// <summary>
    /// Recalcula las filas: evalua las columnas con formula por fila (in place) y devuelve las
    /// filas computadas mas el mapa de roll-ups (campo del encabezado -> total de columna).
    /// Envoltorio de <see cref="Compute"/> que se conserva para no romper a los llamadores.
    /// </summary>
    public static (List<Dictionary<string, string?>> Rows, Dictionary<string, string?> Rollups) Recompute(
        IReadOnlyList<Dictionary<string, string?>> rows,
        IReadOnlyList<FormGridColumn> columns,
        IReadOnlyDictionary<string, string?>? headerValues = null)
    {
        var computation = Compute(rows, columns, headerValues);
        return (computation.Rows, computation.Rollups);
    }

    /// <summary>
    /// Recalcula las filas y devuelve ademas que filas quedaron excluidas del agregado (C4).
    /// <paramref name="headerValues"/> resuelve las referencias <c>{#campo}</c> al encabezado del
    /// formulario (C3): asi el IVA de la cotizacion, editable por documento, entra a la formula de
    /// una columna sin duplicarlo en cada fila.
    /// </summary>
    public static FormGridComputation Compute(
        IReadOnlyList<Dictionary<string, string?>> rows,
        IReadOnlyList<FormGridColumn> columns,
        IReadOnlyDictionary<string, string?>? headerValues = null)
    {
        var result = rows.Select(r => new Dictionary<string, string?>(r, StringComparer.Ordinal)).ToList();
        foreach (var row in result)
        {
            foreach (var col in columns.Where(c => c.Calc is not null))
            {
                var res = FormExpressionEvaluator.Evaluate(col.Calc, row, headerValues);
                row[col.Id] = res?.ToString(CultureInfo.InvariantCulture);
            }
        }

        // Columnas CONSECUTIVAS (Kind="seq"): el valor deriva de la POSICION de la fila (no de una formula).
        // Se ESCRIBE en la celda (por col.Id) para que persista en el JSON y se imprima con {{col.id}}; al re-
        // ejecutarse Compute en cada alta/baja/reordenamiento, el consecutivo se recalcula automaticamente.
        if (columns.Any(c => c.IsSeq))
        {
            for (var i = 0; i < result.Count; i++)
            {
                foreach (var col in columns.Where(c => c.IsSeq))
                {
                    result[i][col.Id] = col.SeqIsNumeric
                        ? (i + 1).ToString(CultureInfo.InvariantCulture)
                        : SeqAlpha(i);
                }
            }
        }

        // Las exclusiones se calculan DESPUES de las formulas de fila: una condicion tipica
        // ("{sin_stock}=0") mira justamente una columna calculada.
        var excludedByColumn = new Dictionary<string, IReadOnlyList<int>>(StringComparer.Ordinal);
        var excludedAny = new SortedSet<int>();
        foreach (var col in columns.Where(c => !string.IsNullOrWhiteSpace(c.AggWhen)))
        {
            var excluded = new List<int>();
            for (var i = 0; i < result.Count; i++)
            {
                if (!RowIsIncluded(col.AggWhen, result[i], headerValues)) { excluded.Add(i); }
            }
            excludedByColumn[col.Id] = excluded;
            foreach (var i in excluded) { excludedAny.Add(i); }
        }

        var rollups = new Dictionary<string, string?>(StringComparer.Ordinal);
        foreach (var col in columns.Where(c => c.Agg != FormAggregate.None && !string.IsNullOrWhiteSpace(c.Rollup)))
        {
            var total = Aggregate(col, result, headerValues);
            rollups[col.Rollup!] = total?.ToString(CultureInfo.InvariantCulture);
        }

        // CAP 1: subtotales por grupo de cada columna con Agg + GroupBy (SUMIF/COUNTIF por la columna clave).
        var groupSubtotals = new Dictionary<string, IReadOnlyDictionary<string, string?>>(StringComparer.Ordinal);
        foreach (var col in columns.Where(c => c.Agg != FormAggregate.None && !string.IsNullOrWhiteSpace(c.GroupBy)))
        {
            groupSubtotals[col.Id] = GroupAggregate(col.Agg, result, col.Id, col.GroupBy!, col.AggWhen, headerValues);
        }
        return new FormGridComputation(result, rollups, excludedAny.ToList(), excludedByColumn, groupSubtotals);
    }

    /// <summary>
    /// CAP 1/CAP 2: agrega una columna AGRUPANDO por el valor de otra columna clave (SUMIF por grupo).
    /// Devuelve claveDeGrupoNORMALIZADA -&gt; subtotal (string invariant). Respeta la condicion aggWhen.
    /// La normalizacion de la clave (<see cref="NormalizeKey"/>) es la MISMA que usa el match del resolve,
    /// para que un cross-grid pueda emparejar "grupo" con la misma semantica exacta.
    /// </summary>
    public static IReadOnlyDictionary<string, string?> GroupAggregate(
        FormAggregate agg,
        IReadOnlyList<Dictionary<string, string?>> rows,
        string valueColumnId,
        string groupByColumnId,
        string? aggWhen = null,
        IReadOnlyDictionary<string, string?>? headerValues = null)
    {
        var byGroup = new Dictionary<string, List<string?>>(StringComparer.Ordinal);
        foreach (var row in rows)
        {
            if (!string.IsNullOrWhiteSpace(aggWhen) && !RowIsIncluded(aggWhen, row, headerValues)) { continue; }
            var key = NormalizeKey(row.GetValueOrDefault(groupByColumnId));
            if (!byGroup.TryGetValue(key, out var bucket)) { bucket = new List<string?>(); byGroup[key] = bucket; }
            bucket.Add(row.GetValueOrDefault(valueColumnId));
        }
        var outMap = new Dictionary<string, string?>(StringComparer.Ordinal);
        foreach (var (key, values) in byGroup)
        {
            outMap[key] = Aggregate(agg, values)?.ToString(CultureInfo.InvariantCulture);
        }
        return outMap;
    }

    /// <summary>Normaliza una clave de match/grupo: numero invariante si parsea (asi "3" y "3.0" coinciden),
    /// si no el texto recortado en minusculas (case-insensitive). Mismo criterio para agrupar y para el
    /// emparejamiento cross-grid, para que los subtotales y el VLOOKUP casen igual.</summary>
    public static string NormalizeKey(string? raw)
    {
        var s = (raw ?? string.Empty).Trim();
        if (s.Length == 0) { return string.Empty; }
        return ParseNumber(s) is decimal n ? n.ToString(CultureInfo.InvariantCulture) : s.ToLowerInvariant();
    }

    /// <summary>Parseo numerico del motor de grillas (quita espacios y separadores de miles, cultura invariante).
    /// Publico para reusarlo en otras reglas (p.ej. gridDerive de la conversion de formularios). Null si no es numero.</summary>
    public static decimal? ParseNumber(string? v)
        => decimal.TryParse((v ?? "").Replace(" ", "").Replace(",", ""), NumberStyles.Any, CultureInfo.InvariantCulture, out var n) ? n : null;
}
