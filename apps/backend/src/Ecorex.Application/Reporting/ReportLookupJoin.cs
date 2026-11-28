using Ecorex.Application.Reporting.Panels;

namespace Ecorex.Application.Reporting;

/// <summary>Un cruce ya validado contra el catalogo: campos resueltos a su clave real.</summary>
public sealed record ReportLookupResuelto(
    ReportLookup Spec,
    ReportSourceDescriptor Fuente,
    string CampoPrincipal,
    string CampoClave,
    IReadOnlyList<ReportLookupBring> Traer,
    string? CampoDedupe,
    bool ConservarUltimo,
    IReadOnlyList<string> CamposFecha);

/// <summary>Plan de una consulta con cruces: descriptor UNIDO (campos principales + alias) y cruces resueltos.</summary>
public sealed record ReportLookupPlan(ReportSourceDescriptor Descriptor, ReportSourceDescriptor Principal, IReadOnlyList<ReportLookupResuelto> Cruces)
{
    public bool EsAlias(string campo) => Principal.FindField(campo) is null && Descriptor.FindField(campo) is not null;
}

/// <summary>
/// Cruce declarativo de fuentes (lookup) en memoria, con la MISMA semantica que los paneles por spec
/// (<c>SpecPanelRenderer</c>, ADR-0068): clave normalizada (trim + KeyTransform "beforeDash" en ambos lados),
/// dedupe opcional del lookup (latest por TransactionDate/SubmittedAt/CreatedAt, o first) y primera coincidencia
/// gana. Puro: recibe descriptores y datasets ya consultados (tenant-safe via el filtro global de cada fuente).
/// </summary>
public static class ReportLookupJoin
{
    /// <summary>Tope de cruces por consulta (cada uno es una lectura tabular de su fuente).</summary>
    public const int MaxCruces = 3;

    /// <summary>Marcas de tiempo conocidas para elegir la fila mas reciente al deduplicar (orden de preferencia).</summary>
    public static readonly string[] CamposFechaConocidos = { "TransactionDate", "SubmittedAt", "CreatedAt" };

    public static readonly string[] Transformaciones = { "beforeDash" };

    /// <summary>Valida los cruces y arma el descriptor unido. Lanza <see cref="ReportValidationException"/> si algo no cuadra.</summary>
    public static ReportLookupPlan Planear(
        ReportSourceDescriptor principal, IReadOnlyList<(ReportLookup Spec, ReportSourceDescriptor? Fuente)> cruces)
    {
        if (cruces.Count == 0)
        {
            throw new ReportValidationException("La consulta no tiene cruces.");
        }

        if (cruces.Count > MaxCruces)
        {
            throw new ReportValidationException($"Una consulta admite hasta {MaxCruces} cruces con otras fuentes.");
        }

        if (principal.Kind == ReportSourceKind.External)
        {
            throw new ReportValidationException("Las fuentes externas no admiten cruces con otras fuentes.");
        }

        var campos = new List<ReportField>(principal.Fields);
        var resueltos = new List<ReportLookupResuelto>(cruces.Count);
        foreach (var (spec, fuente) in cruces)
        {
            if (fuente is null)
            {
                throw new ReportValidationException($"La fuente del cruce '{spec.SourceKey}' no existe en esta empresa.");
            }

            if (fuente.Kind == ReportSourceKind.External)
            {
                throw new ReportValidationException("Las fuentes externas no admiten cruces con otras fuentes.");
            }

            var campoPrincipal = Buscar(principal, spec.MainKey)
                ?? throw new ReportValidationException($"El campo '{spec.MainKey}' no existe en '{principal.DisplayName}' (cruce).");
            var campoClave = Buscar(fuente, spec.Key)
                ?? throw new ReportValidationException($"El campo '{spec.Key}' no existe en '{fuente.DisplayName}' (cruce).");
            var dedupe = string.IsNullOrWhiteSpace(spec.ReduceBy)
                ? null
                : Buscar(fuente, spec.ReduceBy!)
                    ?? throw new ReportValidationException($"El campo '{spec.ReduceBy}' no existe en '{fuente.DisplayName}' (cruce).");

            if (!string.IsNullOrWhiteSpace(spec.KeyTransform)
                && !Transformaciones.Contains(spec.KeyTransform!.Trim(), StringComparer.OrdinalIgnoreCase))
            {
                throw new ReportValidationException($"Normalizacion de clave desconocida: '{spec.KeyTransform}'.");
            }

            var keep = (spec.ReduceKeep ?? "latest").Trim();
            if (!keep.Equals("latest", StringComparison.OrdinalIgnoreCase) && !keep.Equals("first", StringComparison.OrdinalIgnoreCase))
            {
                throw new ReportValidationException($"Dedupe desconocido: '{spec.ReduceKeep}' (usa latest o first).");
            }

            if (spec.Bring.Count == 0)
            {
                throw new ReportValidationException($"El cruce con '{fuente.DisplayName}' no trae ningun campo.");
            }

            var traer = new List<ReportLookupBring>(spec.Bring.Count);
            foreach (var b in spec.Bring)
            {
                var origen = Buscar(fuente, b.Field)
                    ?? throw new ReportValidationException($"El campo '{b.Field}' no existe en '{fuente.DisplayName}' (cruce).");
                var alias = string.IsNullOrWhiteSpace(b.Alias) ? origen.Key : b.Alias.Trim();
                if (campos.Any(c => string.Equals(c.Key, alias, StringComparison.OrdinalIgnoreCase)))
                {
                    throw new ReportValidationException($"El alias '{alias}' del cruce ya es un campo de la consulta: usa otro nombre.");
                }

                campos.Add(new ReportField(
                    alias,
                    string.Equals(alias, origen.Key, StringComparison.OrdinalIgnoreCase) ? $"{origen.DisplayName} ({fuente.DisplayName})" : alias,
                    origen.Type,
                    CanFilter: true,
                    CanGroup: true,
                    CanAggregate: origen.CanAggregate));
                traer.Add(new ReportLookupBring(origen.Key, alias));
            }

            var fechas = CamposFechaConocidos
                .Select(k => fuente.FindField(k)?.Key)
                .Where(k => k is not null)
                .Select(k => k!)
                .ToList();
            resueltos.Add(new ReportLookupResuelto(
                spec, fuente, campoPrincipal.Key, campoClave.Key, traer, dedupe?.Key,
                !keep.Equals("first", StringComparison.OrdinalIgnoreCase), fechas));
        }

        return new ReportLookupPlan(principal with { Fields = campos }, principal, resueltos);
    }

    /// <summary>Consulta tabular que necesita un cruce de su fuente: clave + campos traidos + dedupe + fechas.</summary>
    public static ReportQuerySpec ConsultaDelCruce(ReportLookupResuelto c)
    {
        var campos = new List<string> { c.CampoClave };
        campos.AddRange(c.Traer.Select(t => t.Field));
        if (c.CampoDedupe is not null)
        {
            campos.Add(c.CampoDedupe);
            campos.AddRange(c.CamposFecha);
        }

        return new ReportQuerySpec
        {
            SourceKey = c.Fuente.Key,
            Fields = campos.Distinct(StringComparer.OrdinalIgnoreCase).ToList()
        };
    }

    /// <summary>
    /// Une las filas de la fuente principal con cada cruce. Devuelve filas alineadas con
    /// <see cref="ReportLookupPlan.Descriptor"/> (campos principales no leidos quedan en null).
    /// </summary>
    public static List<object?[]> Unir(ReportLookupPlan plan, ReportDataSet principal, IReadOnlyList<ReportDataSet> datosCruces)
    {
        var campos = plan.Descriptor.Fields;
        var posicion = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < campos.Count; i++)
        {
            posicion[campos[i].Key] = i;
        }

        // Columna del dataset principal -> posicion en la fila unida.
        var copia = new List<(int Origen, int Destino)>();
        for (var c = 0; c < principal.Columns.Count; c++)
        {
            if (posicion.TryGetValue(principal.Columns[c].Key, out var d))
            {
                copia.Add((c, d));
            }
        }

        var mapas = plan.Cruces.Select((c, i) => Mapa(c, i < datosCruces.Count ? datosCruces[i] : null)).ToList();
        var filas = new List<object?[]>(principal.Rows.Count);
        foreach (var raw in principal.Rows)
        {
            var fila = new object?[campos.Count];
            foreach (var (o, d) in copia)
            {
                fila[d] = o < raw.Count ? raw[o] : null;
            }

            for (var k = 0; k < plan.Cruces.Count; k++)
            {
                var cruce = plan.Cruces[k];
                var clave = Clave(fila[posicion[cruce.CampoPrincipal]], cruce.Spec.KeyTransform);
                if (clave.Length == 0 || !mapas[k].TryGetValue(clave, out var traidos))
                {
                    continue;
                }

                for (var t = 0; t < cruce.Traer.Count; t++)
                {
                    fila[posicion[cruce.Traer[t].Alias]] = traidos[t];
                }
            }

            filas.Add(fila);
        }

        return filas;
    }

    /// <summary>Clave normalizada del lookup -> valores de los campos traidos (en el orden de Traer).</summary>
    public static Dictionary<string, object?[]> Mapa(ReportLookupResuelto cruce, ReportDataSet? ds)
    {
        var mapa = new Dictionary<string, object?[]>(StringComparer.OrdinalIgnoreCase);
        if (ds is null)
        {
            return mapa;
        }

        var col = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < ds.Columns.Count; i++)
        {
            col.TryAdd(ds.Columns[i].Key, i);
        }

        object? Val(IReadOnlyList<object?> r, string campo) =>
            col.TryGetValue(campo, out var i) && i < r.Count ? r[i] : null;

        IEnumerable<IReadOnlyList<object?>> filas = ds.Rows;
        if (cruce.CampoDedupe is { } dedupe)
        {
            // Una fila por grupo (revisiones de la misma referencia): la mas reciente o la primera vista.
            filas = ds.Rows
                .GroupBy(r => PanelDataEngine.Norm(Val(r, dedupe)))
                .Select(g => cruce.ConservarUltimo ? g.OrderByDescending(r => Marca(r, cruce.CamposFecha, Val)).First() : g.First())
                .ToList();
        }

        foreach (var r in filas)
        {
            var clave = Clave(Val(r, cruce.CampoClave), cruce.Spec.KeyTransform);
            if (clave.Length == 0 || mapa.ContainsKey(clave))
            {
                continue;
            }

            mapa[clave] = cruce.Traer.Select(t => Val(r, t.Field)).ToArray();
        }

        return mapa;
    }

    /// <summary>Clave comparable: texto recortado y normalizado (beforeDash) igual que el panel.</summary>
    public static string Clave(object? valor, string? transformacion) =>
        PanelDataEngine.TransformKey(PanelDataEngine.Norm(valor), transformacion);

    private static DateTimeOffset Marca(
        IReadOnlyList<object?> fila, IReadOnlyList<string> campos, Func<IReadOnlyList<object?>, string, object?> val)
    {
        foreach (var c in campos)
        {
            if (PanelDataEngine.AsDate(val(fila, c)) is DateTimeOffset d)
            {
                return d;
            }
        }

        return DateTimeOffset.MinValue;
    }

    /// <summary>Campo por clave o, si no, por nombre visible (el panel admite ambos).</summary>
    public static ReportField? Buscar(ReportSourceDescriptor d, string claveONombre) =>
        d.FindField(claveONombre)
        ?? d.Fields.FirstOrDefault(f => string.Equals(f.DisplayName, claveONombre, StringComparison.OrdinalIgnoreCase));
}
