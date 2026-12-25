namespace Ecorex.Application.Reporting;

// La DEFINICION declarativa de una consulta (el "spec"). Es un dato, no codigo: la arma el usuario
// arrastrando campos, o la genera la IA por instruccion (Ola 4). Referencia SOLO nombres logicos del
// catalogo; el query-builder (IReportDataSource) lo traduce a EF parametrizado y tenant-safe.

/// <summary>Un filtro sobre un campo del catalogo. Los valores viajan como texto y se convierten
/// segun el tipo logico del campo al traducir a EF.</summary>
public sealed record ReportFilter(
    string FieldKey,
    ReportFilterOperator Operator,
    IReadOnlyList<string?> Values)
{
    public static ReportFilter Eq(string field, string? value) =>
        new(field, ReportFilterOperator.Equals, new[] { value });

    public static ReportFilter Between(string field, string? from, string? to) =>
        new(field, ReportFilterOperator.Between, new[] { from, to });

    public static ReportFilter In(string field, params string?[] values) =>
        new(field, ReportFilterOperator.In, values);
}

/// <summary>Una agregacion sobre un campo (con group by declarado aparte en el spec).</summary>
public sealed record ReportAggregate(string FieldKey, ReportAggregateFunction Function);

/// <summary>Orden por un campo.</summary>
public sealed record ReportSort(string FieldKey, bool Descending = false);

/// <summary>Un campo que se trae del lookup: clave del campo en la fuente del lookup -> alias en la fila unida.</summary>
public sealed record ReportLookupBring(string Field, string Alias);

/// <summary>
/// Cruce DECLARATIVO con otra fuente del catalogo (misma semantica que <c>PanelLookup</c> de los paneles,
/// ADR-0068): por cada fila de la fuente principal busca la fila del lookup cuya <see cref="Key"/> coincide con
/// <see cref="MainKey"/> y le agrega los campos de <see cref="Bring"/> con su alias. Los alias se usan en el
/// resto de la consulta (agrupar, sumar, filtrar) como cualquier campo. Ej.: monto (form:COT.tot_total) por
/// etapa de la tarea (native:taskitem), cruzando Numero con Reference "T00016-1" via beforeDash.
/// </summary>
public sealed record ReportLookup
{
    /// <summary>Clave de la fuente del lookup en el catalogo (ej. "form:COT").</summary>
    public required string SourceKey { get; init; }

    /// <summary>Campo de la fuente PRINCIPAL que cruza (clave o nombre visible).</summary>
    public required string MainKey { get; init; }

    /// <summary>Campo del LOOKUP con el que se cruza (clave o nombre visible).</summary>
    public required string Key { get; init; }

    /// <summary>Normalizacion de ambas claves antes de comparar: "beforeDash" (lo anterior al primer '-') o nada.</summary>
    public string? KeyTransform { get; init; }

    /// <summary>Dedupe del lookup: si varias filas comparten este campo (revisiones), se conserva una. Con
    /// KeyTransform se conserva una por clave ya transformada (ADR-0261).</summary>
    public string? ReduceBy { get; init; }

    /// <summary>Cual conservar al deduplicar: "latest" (la mas reciente, por defecto) o "first".</summary>
    public string? ReduceKeep { get; init; }

    public IReadOnlyList<ReportLookupBring> Bring { get; init; } = Array.Empty<ReportLookupBring>();
}

/// <summary>
/// Especificacion declarativa de una consulta de reporte. Sin SQL: solo nombres logicos del catalogo.
///
/// Dos modos:
/// - TABULAR: <see cref="GroupBy"/> vacio -> devuelve <see cref="Fields"/> tal cual, filtrado/ordenado.
/// - AGREGADO: <see cref="GroupBy"/> con al menos un campo -> agrupa y devuelve las columnas de
///   agrupacion + una columna por cada <see cref="Aggregates"/>.
/// </summary>
public sealed record ReportQuerySpec
{
    /// <summary>Clave de la fuente en el catalogo (ej. "native:taskitem" o "container:{guid}").</summary>
    public required string SourceKey { get; init; }

    /// <summary>Campos a proyectar en modo tabular. Ignorado en modo agregado (se usan GroupBy+Aggregates).</summary>
    public IReadOnlyList<string> Fields { get; init; } = Array.Empty<string>();

    public IReadOnlyList<ReportFilter> Filters { get; init; } = Array.Empty<ReportFilter>();

    public IReadOnlyList<string> GroupBy { get; init; } = Array.Empty<string>();

    public IReadOnlyList<ReportAggregate> Aggregates { get; init; } = Array.Empty<ReportAggregate>();

    public IReadOnlyList<ReportSort> Sort { get; init; } = Array.Empty<ReportSort>();

    /// <summary>Limite de filas (opcional). Guarda razonable contra resultados enormes.</summary>
    public int? Top { get; init; }

    /// <summary>Valores de PARAMETROS Input para una fuente EXTERNA (ADR-0064): nombre del parametro -> valor
    /// (multi-valor = varios codigos separados por salto de linea o coma, v0.15.173). Solo lo consume la
    /// fuente externa (el binder enlaza SOLO parametros declarados; claves desconocidas se ignoran). Null =
    /// la fuente usa los DefaultValue de sus parametros (comportamiento clasico). Las fuentes no externas lo
    /// ignoran por completo.</summary>
    public IReadOnlyDictionary<string, string?>? Inputs { get; init; }

    /// <summary>
    /// Periodo de calendario (ADR-0206) que se aplica al UNICO campo de <see cref="GroupBy"/> cuando es una FECHA:
    /// agrupa por dia/semana/mes/trimestre/anio en vez del valor exacto ("ventas por mes"). Null = valor exacto.
    /// </summary>
    public ReportDatePeriod? GroupPeriod { get; init; }

    /// <summary>
    /// Cruces con otras fuentes (ver <see cref="ReportLookup"/>). Null = consulta de una sola fuente (lo clasico).
    /// Con cruces, la fuente principal y cada lookup se leen en modo tabular y se unen/agrupan en memoria.
    /// </summary>
    public IReadOnlyList<ReportLookup>? Lookups { get; init; }

    public bool IsAggregated => GroupBy.Count > 0 || Aggregates.Count > 0;
}

/// <summary>
/// Contexto de ejecucion de un reporte. Lleva el tenant y el usuario. NOTA: el aislamiento real NO
/// depende de este objeto sino del filtro global tenant del DbContext (fail-closed): aunque un
/// llamador mintiera aqui, la consulta seguiria acotada al tenant activo del contexto EF. Este ctx es
/// informativo y para politicas futuras.
///
/// <see cref="TenantZone"/> (opcional): zona horaria del tenant para derivar claves de calendario
/// (p.ej. el "mes" de una fecha) en la hora local del tenant y no en UTC (regla 9). Si es null se usa
/// UTC, que es el comportamiento historico; los consumidores de analisis la pueblan desde Tenant.TimeZoneId.
/// </summary>
public sealed record ReportContext(Guid TenantId, Guid? UserId = null, TimeZoneInfo? TenantZone = null);

/// <summary>
/// Error de VALIDACION del spec contra el catalogo (fuente inexistente, campo fuera del catalogo,
/// operacion no admitida por el campo). Es el limite de seguridad: se rechaza antes de tocar la BD.
/// </summary>
public sealed class ReportValidationException : Exception
{
    public ReportValidationException(string message) : base(message) { }
}
