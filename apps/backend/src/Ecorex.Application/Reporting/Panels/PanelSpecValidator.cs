namespace Ecorex.Application.Reporting.Panels;

// Validador del PanelSpec contra el catalogo tenant-safe (ADR-0066/0068). Es el limite de seguridad de la
// AUTORIA: un spec solo puede referenciar fuentes y campos de NEGOCIO que existen en el catalogo del
// tenant (mas los alias traidos por lookup y los campos derivados que el propio spec declara). No toca
// la BD: valida sobre los descriptores ya publicados por IReportCatalog. Devuelve mensajes claros para
// que el editor los muestre. Puro y testeable.
//
// Una fuente puede referenciarse por CLAVE (PanelSource.Source, ej. "native:taskitem", "form:COT") o por
// nombre de negocio (PanelSource.Container = DisplayName). Los campos se referencian por DisplayName O por
// Key (tolerante), para que un spec autorizado con nombres tecnicos estables funcione igual entre entornos.

public static class PanelSpecValidator
{
    private static readonly HashSet<string> KnownWidgets =
        new(new[] { "line", "bar", "donut", "pareto", "matrix", "table" }, StringComparer.OrdinalIgnoreCase);

    private static readonly HashSet<string> KnownAggs =
        new(new[] { "sum", "count", "countdistinct", "avg" }, StringComparer.OrdinalIgnoreCase);

    private static readonly HashSet<string> KnownFormats =
        new(new[] { "money", "moneym", "percent", "int", "date", "datetime" }, StringComparer.OrdinalIgnoreCase);

    private static readonly HashSet<string> KnownDerivedOps =
        new(new[] { "year", "yyyymm", "month", "date", "dow", "weekday" }, StringComparer.OrdinalIgnoreCase);

    private static readonly HashSet<string> KnownControls =
        new(new[] { "dropdown", "daterange", "text" }, StringComparer.OrdinalIgnoreCase);

    private static readonly HashSet<string> KnownWhereOps =
        new(new[] { "eq", "ne", "contains", "gt", "gte", "lt", "lte", "lastDays" }, StringComparer.OrdinalIgnoreCase);

    private static readonly HashSet<string> KnownKeyTransforms =
        new(new[] { "beforedash" }, StringComparer.OrdinalIgnoreCase);

    private static readonly HashSet<string> KnownReduceKeep =
        new(new[] { "latest", "first" }, StringComparer.OrdinalIgnoreCase);

    /// <summary>Valida el spec contra las fuentes del catalogo. Lista vacia = valido.</summary>
    public static IReadOnlyList<string> Validate(PanelSpec spec, IReadOnlyList<ReportSourceDescriptor> catalog)
    {
        var errors = new List<string>();

        if (spec is null)
        {
            return new[] { "El PanelSpec es nulo o no se pudo interpretar como JSON." };
        }

        // 1) Fuente principal (por Source/clave o Container/nombre).
        var mainRef = SourceRef(spec.Sources?.Main);
        if (string.IsNullOrWhiteSpace(mainRef))
        {
            errors.Add("sources.main es obligatorio (source/clave o container/nombre de la fuente principal).");
            return errors;
        }

        var main = FindByRef(catalog, spec.Sources!.Main.Source, spec.Sources.Main.Container);
        if (main is null)
        {
            errors.Add($"La fuente principal '{mainRef}' no existe en el catalogo de este tenant.");
            return errors;
        }

        var mainFields = NamesOf(main);

        // 2) Lookups + campos traidos (alias disponibles).
        var available = new HashSet<string>(mainFields, StringComparer.OrdinalIgnoreCase);
        var lookupsByName = new Dictionary<string, ReportSourceDescriptor>(StringComparer.OrdinalIgnoreCase);
        foreach (var lk in spec.Sources?.Lookups ?? new List<PanelLookup>())
        {
            var lkRef = SourceRef(lk);
            if (string.IsNullOrWhiteSpace(lkRef))
            {
                errors.Add("Un lookup no tiene 'source' ni 'container'.");
                continue;
            }

            var src = FindByRef(catalog, lk.Source, lk.Container);
            if (src is null)
            {
                errors.Add($"El lookup '{lkRef}' no existe en el catalogo de este tenant.");
                continue;
            }

            if (!string.IsNullOrWhiteSpace(lk.Container))
            {
                lookupsByName[lk.Container] = src;
            }

            var lkFields = NamesOf(src);

            // MainKey autocontenido del lookup; si falta, cae al Join (compatibilidad) cuando Join.Lookup
            // apunta a este lookup. Sin ninguno de los dos, el lookup no se aplicaria.
            var effMainKey = !string.IsNullOrWhiteSpace(lk.MainKey)
                ? lk.MainKey
                : (spec.Join is not null
                    && string.Equals(spec.Join.Lookup, lk.Container, StringComparison.OrdinalIgnoreCase)
                        ? spec.Join.MainKey
                        : null);
            if (string.IsNullOrWhiteSpace(effMainKey))
            {
                errors.Add($"El lookup '{lkRef}' no declara 'mainKey' y no hay un join que lo cruce: no se aplicaria.");
            }
            else if (!mainFields.Contains(effMainKey))
            {
                errors.Add($"El lookup '{lkRef}' usa mainKey '{effMainKey}', que no es un campo de la fuente principal.");
            }

            if (!string.IsNullOrWhiteSpace(lk.Key) && !lkFields.Contains(lk.Key))
            {
                errors.Add($"El lookup '{lkRef}' no tiene el campo clave '{lk.Key}'.");
            }

            if (!string.IsNullOrWhiteSpace(lk.KeyTransform) && !KnownKeyTransforms.Contains(lk.KeyTransform))
            {
                errors.Add($"El lookup '{lkRef}' tiene un keyTransform desconocido: '{lk.KeyTransform}' (beforeDash).");
            }

            if (lk.Reduce is not null)
            {
                if (string.IsNullOrWhiteSpace(lk.Reduce.By))
                {
                    errors.Add($"El reduce del lookup '{lkRef}' no declara 'by'.");
                }
                else if (!lkFields.Contains(lk.Reduce.By))
                {
                    errors.Add($"El reduce del lookup '{lkRef}' usa by '{lk.Reduce.By}', que no es un campo del lookup.");
                }

                if (!string.IsNullOrWhiteSpace(lk.Reduce.Keep) && !KnownReduceKeep.Contains(lk.Reduce.Keep))
                {
                    errors.Add($"El reduce del lookup '{lkRef}' tiene un keep desconocido: '{lk.Reduce.Keep}' (latest|first).");
                }
            }

            foreach (var bring in lk.Bring)
            {
                if (!lkFields.Contains(bring.Key))
                {
                    errors.Add($"El lookup '{lkRef}' no tiene el campo '{bring.Key}' que se intenta traer.");
                }

                if (!string.IsNullOrWhiteSpace(bring.Value))
                {
                    // El alias no debe pisar un campo ya disponible (de la principal o de otro lookup): una
                    // colision silenciosa mezclaria datos de dos fuentes bajo el mismo nombre logico.
                    if (!available.Add(bring.Value))
                    {
                        errors.Add($"El alias '{bring.Value}' del lookup '{lkRef}' choca con un campo ya existente (fuente principal u otro lookup).");
                    }
                }
            }
        }

        // 3) Join.
        if (spec.Join is not null)
        {
            if (!string.IsNullOrWhiteSpace(spec.Join.MainKey) && !mainFields.Contains(spec.Join.MainKey))
            {
                errors.Add($"join.mainKey '{spec.Join.MainKey}' no es un campo de la fuente principal.");
            }

            if (!string.IsNullOrWhiteSpace(spec.Join.Lookup) && !lookupsByName.ContainsKey(spec.Join.Lookup))
            {
                errors.Add($"join.lookup '{spec.Join.Lookup}' no coincide con ningun lookup declarado.");
            }
        }

        // 4) Derivados (buckets de fecha) -> agregan nombres disponibles.
        foreach (var d in spec.Derived)
        {
            if (string.IsNullOrWhiteSpace(d.Name))
            {
                errors.Add("Un campo derivado no tiene 'name'.");
                continue;
            }

            if (!mainFields.Contains(d.From))
            {
                errors.Add($"El derivado '{d.Name}' usa 'from' = '{d.From}', que no es un campo de la fuente principal.");
            }
            else
            {
                var field = main.Fields.FirstOrDefault(f =>
                    string.Equals(f.DisplayName, d.From, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(f.Key, d.From, StringComparison.OrdinalIgnoreCase));
                if (field is not null && field.Type != ReportFieldType.Date)
                {
                    errors.Add($"El derivado '{d.Name}' exige un campo de fecha; '{d.From}' es {field.Type}.");
                }
            }

            if (!KnownDerivedOps.Contains(d.Op ?? ""))
            {
                errors.Add($"El derivado '{d.Name}' tiene una operacion desconocida: '{d.Op}' (year|yyyymm|month|date|dow).");
            }

            available.Add(d.Name);
        }

        // 5) Where FIJO (ADR-0068): se aplica siempre; el campo debe existir y el operador ser conocido.
        foreach (var w in spec.Where)
        {
            if (!available.Contains(w.Field))
            {
                errors.Add($"El where sobre '{w.Field}' no es un campo disponible (fuente, alias de lookup o derivado).");
            }

            if (!KnownWhereOps.Contains(w.Op ?? ""))
            {
                errors.Add($"El where sobre '{w.Field}' tiene un operador desconocido: '{w.Op}' (eq|ne|contains|gt|gte|lt|lte|lastDays).");
            }

            RequireLastDaysValue(errors, $"El where sobre '{w.Field}'", w);
        }

        // 6) Filtros.
        foreach (var f in spec.Filters)
        {
            var flabel = string.IsNullOrWhiteSpace(f.Label) ? f.Field : f.Label!;
            if (f.QueryParam)
            {
                // queryParam (ADR-0066): NO filtra por columna; enlaza a un parametro Input del dataset
                // externo Main. Su 'field' no tiene que ser una columna del resultado (los parametros que
                // cambian la agregacion NO son columnas). Solo es valido sobre una fuente principal EXTERNA.
                if (main.Kind != ReportSourceKind.External)
                {
                    errors.Add($"El filtro '{flabel}' es queryParam pero la fuente principal no es externa (solo aplica a fuentes ADR-0064).");
                }

                if (string.IsNullOrWhiteSpace(f.Param) && string.IsNullOrWhiteSpace(f.Field))
                {
                    errors.Add($"El filtro queryParam '{flabel}' necesita 'param' (o 'field') con el nombre del parametro del dataset.");
                }

                if (f.Control.Equals("daterange", StringComparison.OrdinalIgnoreCase)
                    && string.IsNullOrWhiteSpace(f.ParamTo) && string.IsNullOrWhiteSpace(f.Param))
                {
                    errors.Add($"El filtro queryParam '{flabel}' de tipo daterange necesita 'param' (fecha inicial) y/o 'paramTo' (fecha final).");
                }
            }
            else if (!available.Contains(f.Field))
            {
                errors.Add($"El filtro sobre '{f.Field}' no es un campo disponible (fuente, alias de lookup o derivado).");
            }

            if (!KnownControls.Contains(f.Control ?? ""))
            {
                errors.Add($"El filtro sobre '{flabel}' tiene un control desconocido: '{f.Control}' (dropdown|daterange|text).");
            }

            // Origen de opciones desde un dataset de lookup: la fuente debe existir en el catalogo y traer el
            // campo de VALUE (codigo). Asi el dropdown ofrece codigo->etiqueta estable (no distinct del Main).
            if (f.Options is not null
                && (!string.IsNullOrWhiteSpace(f.Options.Source) || !string.IsNullOrWhiteSpace(f.Options.Container)))
            {
                var optSrc = FindByRef(catalog, f.Options.Source, f.Options.Container);
                if (optSrc is null)
                {
                    errors.Add($"El filtro '{flabel}' declara opciones desde una fuente que no existe en el catalogo del tenant.");
                }
                else
                {
                    var optFields = NamesOf(optSrc);
                    if (string.IsNullOrWhiteSpace(f.Options.Value))
                    {
                        errors.Add($"El filtro '{flabel}' declara opciones pero no dice cual es el campo de valor (options.value).");
                    }
                    else if (!optFields.Contains(f.Options.Value))
                    {
                        errors.Add($"El filtro '{flabel}': el campo de valor '{f.Options.Value}' no existe en la fuente de opciones.");
                    }

                    if (!string.IsNullOrWhiteSpace(f.Options.Label) && !optFields.Contains(f.Options.Label))
                    {
                        errors.Add($"El filtro '{flabel}': el campo de etiqueta '{f.Options.Label}' no existe en la fuente de opciones.");
                    }
                }
            }
        }

        // 7) KPIs (+ When condicional).
        foreach (var k in spec.Kpis)
        {
            // percentOfTotal (ADR-0089) es una agregacion SOLO de KPI (razon num/den*100): no esta en el set
            // compartido con widgets. Su sub-agg es sum-si-hay-campo / count-si-no, asi que el Field es
            // OPCIONAL (se valida como 'count': existe si viene, no se exige si falta).
            var isPercentOfTotal = string.Equals(k.Agg, "percentOfTotal", StringComparison.OrdinalIgnoreCase);
            if (!isPercentOfTotal && !KnownAggs.Contains(k.Agg ?? ""))
            {
                errors.Add($"El KPI '{k.Label}' tiene una agregacion desconocida: '{k.Agg}'.");
            }

            RequireMeasureField(errors, $"El KPI '{k.Label}'", isPercentOfTotal ? "count" : k.Agg, k.Field, available);

            if (!KnownFormats.Contains(k.Format ?? ""))
            {
                errors.Add($"El KPI '{k.Label}' tiene un formato desconocido: '{k.Format}' (money|moneyM|percent|int).");
            }

            if (!string.IsNullOrWhiteSpace(k.DateField) && !available.Contains(k.DateField))
            {
                errors.Add($"El KPI '{k.Label}' usa dateField '{k.DateField}', que no es un campo disponible.");
            }

            // ADR-0251: ignorar la fecha y rebindearla a otro campo se contradicen.
            if (k.IgnoreDateRange && !string.IsNullOrWhiteSpace(k.DateField))
            {
                errors.Add($"El KPI '{k.Label}' tiene ignoreDateRange y dateField a la vez: usa solo uno.");
            }

            foreach (var w in k.When)
            {
                if (!available.Contains(w.Field))
                {
                    errors.Add($"El KPI '{k.Label}' tiene un when sobre '{w.Field}', que no es un campo disponible.");
                }

                if (!KnownWhereOps.Contains(w.Op ?? ""))
                {
                    errors.Add($"El KPI '{k.Label}' tiene un when con operador desconocido: '{w.Op}'.");
                }

                RequireLastDaysValue(errors, $"El KPI '{k.Label}'", w);
            }

            // ADR-0260: exclusion propia, mismas reglas que el When.
            foreach (var w in k.WhenNot)
            {
                if (!available.Contains(w.Field))
                {
                    errors.Add($"El KPI '{k.Label}' tiene un whenNot sobre '{w.Field}', que no es un campo disponible.");
                }

                if (!KnownWhereOps.Contains(w.Op ?? ""))
                {
                    errors.Add($"El KPI '{k.Label}' tiene un whenNot con operador desconocido: '{w.Op}'.");
                }

                RequireLastDaysValue(errors, $"El KPI '{k.Label}' (whenNot)", w);
            }

            // ADR-0249: el denominador propio solo tiene sentido en percentOfTotal; sus campos deben existir.
            if (k.DenWhen.Count > 0 && !isPercentOfTotal)
            {
                errors.Add($"El KPI '{k.Label}' tiene denWhen, que solo aplica a la agregacion percentOfTotal.");
            }

            foreach (var w in k.DenWhen)
            {
                if (!available.Contains(w.Field))
                {
                    errors.Add($"El KPI '{k.Label}' tiene un denWhen sobre '{w.Field}', que no es un campo disponible.");
                }

                if (!KnownWhereOps.Contains(w.Op ?? ""))
                {
                    errors.Add($"El KPI '{k.Label}' tiene un denWhen con operador desconocido: '{w.Op}'.");
                }

                RequireLastDaysValue(errors, $"El KPI '{k.Label}' (denWhen)", w);
            }
        }

        // 8) Widgets.
        foreach (var w in spec.Widgets)
        {
            var label = string.IsNullOrWhiteSpace(w.Title) ? w.Type : w.Title;
            if (!KnownWidgets.Contains(w.Type ?? ""))
            {
                errors.Add($"El widget '{label}' tiene un tipo desconocido: '{w.Type}'.");
                continue;
            }

            // ADR-0210: el DateField (rebind del daterange) debe ser un campo disponible.
            if (!string.IsNullOrWhiteSpace(w.DateField) && !available.Contains(w.DateField))
            {
                errors.Add($"El widget '{label}' usa dateField '{w.DateField}', que no es un campo disponible.");
            }

            if (w.IgnoreDateRange && !string.IsNullOrWhiteSpace(w.DateField))
            {
                errors.Add($"El widget '{label}' tiene ignoreDateRange y dateField a la vez: usa solo uno.");
            }

            // When propio del widget: mismas reglas que el When del KPI.
            foreach (var cond in w.When)
            {
                if (!available.Contains(cond.Field))
                {
                    errors.Add($"El widget '{label}' tiene un when sobre '{cond.Field}', que no es un campo disponible.");
                }

                if (!KnownWhereOps.Contains(cond.Op ?? ""))
                {
                    errors.Add($"El widget '{label}' tiene un when con operador desconocido: '{cond.Op}'.");
                }

                RequireLastDaysValue(errors, $"El widget '{label}'", cond);
            }

            // ADR-0260: exclusion propia, mismas reglas que el When.
            foreach (var cond in w.WhenNot)
            {
                if (!available.Contains(cond.Field))
                {
                    errors.Add($"El widget '{label}' tiene un whenNot sobre '{cond.Field}', que no es un campo disponible.");
                }

                if (!KnownWhereOps.Contains(cond.Op ?? ""))
                {
                    errors.Add($"El widget '{label}' tiene un whenNot con operador desconocido: '{cond.Op}'.");
                }

                RequireLastDaysValue(errors, $"El widget '{label}' (whenNot)", cond);
            }

            switch (w.Type!.ToLowerInvariant())
            {
                case "matrix":
                    RequireField(errors, $"El widget '{label}'", "rowDim", w.RowDim, available);
                    RequireField(errors, $"El widget '{label}'", "colDim", w.ColDim, available);
                    RequireMeasureField(errors, $"El widget '{label}'", w.Agg, w.Field, available);
                    break;
                case "table":
                    RequireField(errors, $"El widget '{label}'", "groupBy", w.GroupBy, available);
                    if (w.Columns.Count == 0)
                    {
                        errors.Add($"El widget tabla '{label}' no declara columnas.");
                    }

                    foreach (var col in w.Columns)
                    {
                        if (!string.IsNullOrWhiteSpace(col.Agg))
                        {
                            RequireMeasureField(errors, $"La columna '{col.Label}'", col.Agg, col.AggField, available);
                        }
                        else if (!string.IsNullOrWhiteSpace(col.Field) && !available.Contains(col.Field))
                        {
                            errors.Add($"La columna '{col.Label}' usa el campo '{col.Field}', que no esta disponible.");
                        }
                    }

                    if (!string.IsNullOrWhiteSpace(w.OrderBy) && PanelDataEngine.FindColumnIndex(w.Columns, w.OrderBy) < 0)
                    {
                        errors.Add($"El widget tabla '{label}' ordena por '{w.OrderBy}', que no es el Label ni el Field de ninguna de sus columnas.");
                    }

                    if (!string.IsNullOrWhiteSpace(w.OrderDir)
                        && !string.Equals(w.OrderDir.Trim(), "asc", StringComparison.OrdinalIgnoreCase)
                        && !string.Equals(w.OrderDir.Trim(), "desc", StringComparison.OrdinalIgnoreCase))
                    {
                        errors.Add($"El widget tabla '{label}' tiene OrderDir '{w.OrderDir}': solo se acepta asc o desc.");
                    }

                    break;
                default: // line | bar | donut | pareto
                    RequireField(errors, $"El widget '{label}'", "dim", w.Dim, available);
                    RequireMeasureField(errors, $"El widget '{label}'", w.Agg, w.Field, available);
                    break;
            }
        }

        return errors;
    }

    /// <summary>lastDays exige un entero mayor que 0 en Value (los ultimos N dias).</summary>
    private static void RequireLastDaysValue(List<string> errors, string who, PanelWhere w)
    {
        if (string.Equals(w.Op, "lastDays", StringComparison.OrdinalIgnoreCase)
            && !(int.TryParse((w.Value ?? "").Trim(), out var n) && n > 0))
        {
            errors.Add($"{who} usa lastDays sobre '{w.Field}' con un valor invalido: '{w.Value}' (entero mayor que 0).");
        }
    }

    private static void RequireField(List<string> errors, string who, string prop, string? value, HashSet<string> available)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            errors.Add($"{who} requiere '{prop}'.");
        }
        else if (!available.Contains(value))
        {
            errors.Add($"{who} usa {prop} = '{value}', que no es un campo disponible.");
        }
    }

    private static void RequireMeasureField(List<string> errors, string who, string? agg, string? field, HashSet<string> available)
    {
        var op = (agg ?? "count").Trim().ToLowerInvariant();
        // count no exige campo; el resto si.
        if (op == "count")
        {
            if (!string.IsNullOrWhiteSpace(field) && !available.Contains(field))
            {
                errors.Add($"{who} referencia el campo '{field}', que no esta disponible.");
            }

            return;
        }

        if (string.IsNullOrWhiteSpace(field))
        {
            errors.Add($"{who} usa la agregacion '{agg}', que exige un campo.");
        }
        else if (!available.Contains(field))
        {
            errors.Add($"{who} usa el campo '{field}', que no esta disponible.");
        }
    }

    // ---- Resolucion de fuentes y campos ----

    private static string? SourceRef(PanelSource? s)
        => s is null ? null : (!string.IsNullOrWhiteSpace(s.Source) ? s.Source : s.Container);

    private static string? SourceRef(PanelLookup lk)
        => !string.IsNullOrWhiteSpace(lk.Source) ? lk.Source : lk.Container;

    /// <summary>Nombres referenciables de una fuente: DisplayName Y Key de cada campo (tolerante).</summary>
    private static HashSet<string> NamesOf(ReportSourceDescriptor descriptor)
    {
        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var f in descriptor.Fields)
        {
            set.Add(f.DisplayName);
            set.Add(f.Key);
        }

        return set;
    }

    /// <summary>Resuelve una fuente por su CLAVE (source) y, si no, por su nombre de negocio (container).</summary>
    public static ReportSourceDescriptor? FindByRef(IReadOnlyList<ReportSourceDescriptor> catalog, string? source, string? container)
    {
        if (!string.IsNullOrWhiteSpace(source))
        {
            var byKey = catalog.FirstOrDefault(s => string.Equals(s.Key, source, StringComparison.Ordinal))
                ?? catalog.FirstOrDefault(s => string.Equals(s.Key, source, StringComparison.OrdinalIgnoreCase));
            if (byKey is not null)
            {
                return byKey;
            }
        }

        var name = !string.IsNullOrWhiteSpace(container) ? container : source;
        return string.IsNullOrWhiteSpace(name) ? null : FindSource(catalog, name!);
    }

    /// <summary>Resuelve una fuente por su nombre de negocio (DisplayName) entre nativas, contenedores,
    /// modulos de formulario y fuentes EXTERNAS concedidas/propias del tenant (ADR-0064/0068). Preferencia:
    /// coincidencia exacta; luego case-insensitive. El catalogo ya es tenant-safe (IReportCatalog solo
    /// publica lo del tenant activo), y las externas se agregan al final del catalogo, asi que ante una
    /// colision de nombre gana la fuente nativa/contenedor previa.</summary>
    public static ReportSourceDescriptor? FindSource(IReadOnlyList<ReportSourceDescriptor> catalog, string name)
    {
        return catalog.FirstOrDefault(s => string.Equals(s.DisplayName, name, StringComparison.Ordinal))
            ?? catalog.FirstOrDefault(s => string.Equals(s.DisplayName, name, StringComparison.OrdinalIgnoreCase));
    }
}
