using System.Text.Json;
using System.Text.Json.Serialization;

namespace Ecorex.Application.Reporting.Panels;

// ADR-0066 - Renderizador de panel GENERICO por spec. El PanelSpec es el DATO que reemplaza a un
// componente Blazor compilado: describe fuentes, join/lookup, campos derivados, filtros, KPIs y
// widgets. Referencia SOLO nombres de negocio del catalogo tenant-safe (DisplayName de la fuente),
// alias traidos por lookup y nombres de campos derivados. No lleva SQL ni columnas fisicas. Un solo
// componente (SpecPanelRenderer) lo interpreta: una consulta tabular por fuente + pivoteo en memoria.
//
// Enums viajan como texto (agg, format, op, control, type) para que el editor JSON sea amable y el
// esquema sea estable frente a reordenamientos.

/// <summary>La definicion declarativa de un panel (dashboard multi-grafico) como DATO.</summary>
public sealed class PanelSpec
{
    /// <summary>Titulo del panel (informativo; la galeria muestra el Name del ReportDefinition).</summary>
    public string Title { get; set; } = "";

    /// <summary>Fuentes: la principal (una consulta) + lookups para join en memoria.</summary>
    public PanelSources Sources { get; set; } = new();

    /// <summary>Join en memoria de la fuente principal con un lookup (codigo -> nombre).</summary>
    public PanelJoin? Join { get; set; }

    /// <summary>Campos derivados en memoria (buckets de fecha: year / yyyymm / month / date / dow).</summary>
    public List<PanelDerived> Derived { get; set; } = new();

    /// <summary>Filtros FIJOS del spec (ADR-0068): se aplican SIEMPRE, no son controles de UI. Acotan el
    /// panel a un subconjunto (p.ej. Tablero eq "GESTION COMERCIAL"). Ops: eq | ne | contains | gt | gte |
    /// lt | lte. Se evaluan tras el join/derivados y antes de poblar los dropdowns.</summary>
    public List<PanelWhere> Where { get; set; } = new();

    /// <summary>Filtros que se auto-pueblan (distinct) o por tipo (dropdown / daterange / text).</summary>
    public List<PanelFilter> Filters { get; set; } = new();

    /// <summary>Indicadores clave: agregacion + campo + formato.</summary>
    public List<PanelKpi> Kpis { get; set; } = new();

    /// <summary>Graficos y tablas del panel.</summary>
    public List<PanelWidget> Widgets { get; set; } = new();

    public static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public string ToJson() => JsonSerializer.Serialize(this, JsonOptions);

    /// <summary>Deserializa un PanelSpec. Devuelve null si el JSON es invalido (no lanza).</summary>
    public static PanelSpec? FromJson(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<PanelSpec>(json, JsonOptions);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}

public sealed class PanelSources
{
    /// <summary>Fuente principal (una sola consulta tabular).</summary>
    public PanelSource Main { get; set; } = new();

    /// <summary>Lookups para enriquecer en memoria (codigo -> nombre).</summary>
    public List<PanelLookup> Lookups { get; set; } = new();
}

public sealed class PanelSource
{
    /// <summary>Nombre de negocio de la fuente en el catalogo del tenant (DisplayName: un contenedor o
    /// una entidad nativa como "Actividades"). El renderizador la resuelve por nombre en el tenant.</summary>
    public string Container { get; set; } = "";

    /// <summary>Alternativa/preferente a <see cref="Container"/>: la CLAVE de la fuente en el catalogo
    /// (ej. "native:taskitem", "form:COT", "container:{guid}"). Estable entre entornos (util para modulos:
    /// el code no cambia, el titulo si). Si viene, se resuelve por clave; si no, por DisplayName.</summary>
    public string? Source { get; set; }
}

public sealed class PanelLookup
{
    /// <summary>Nombre de negocio del contenedor/entidad de lookup en el catalogo.</summary>
    public string Container { get; set; } = "";

    /// <summary>Alternativa/preferente a <see cref="Container"/>: la CLAVE de la fuente (ej. "form:COT").</summary>
    public string? Source { get; set; }

    /// <summary>Campo de la fuente PRINCIPAL que cruza con <see cref="Key"/> de ESTE lookup (DisplayName o
    /// Key del campo). Deja cada lookup autocontenido (MainKey -> Key, trae Bring), permitiendo 2+ lookups.
    /// Si falta, por compatibilidad se usa <see cref="PanelJoin.MainKey"/> cuando <see cref="PanelJoin.Lookup"/>
    /// apunta a este lookup (asi el reporte SIIGO actual, que solo usa Join, no se rompe).</summary>
    public string? MainKey { get; set; }

    /// <summary>Campo clave del lookup con el que se cruza (DisplayName o Key del campo).</summary>
    public string Key { get; set; } = "";

    /// <summary>Normalizacion de la clave del lookup antes de comparar con <see cref="MainKey"/> (ADR-0068).
    /// "beforeDash" toma lo anterior al primer '-' (ej. "T00016-1" -> "T00016"), para cruzar el numero de
    /// tarea con la referencia de una respuesta de formulario. Vacio = sin transformacion.</summary>
    public string? KeyTransform { get; set; }

    /// <summary>Dedupe del lookup antes de cruzar (ADR-0068): si una clave tiene varias filas (revisiones),
    /// conserva una sola. Ej. { By: "Reference", Keep: "latest" } se queda con la mas reciente. Con KeyTransform se
    /// conserva UNA por clave ya transformada: la version creada de ultima (ADR-0261).</summary>
    public PanelReduce? Reduce { get; set; }

    /// <summary>Campos a traer del lookup: campoOrigen -> aliasDestino (nombre logico en la fila). El origen
    /// puede referirse al DisplayName o al Key del campo. Un alias numerico se puede AGREGAR (Sum) despues.</summary>
    public Dictionary<string, string> Bring { get; set; } = new();
}

/// <summary>Dedupe de un lookup por una clave, conservando una fila (ADR-0068).</summary>
public sealed class PanelReduce
{
    /// <summary>Campo del lookup por el que se agrupa para deduplicar (DisplayName o Key).</summary>
    public string By { get; set; } = "";

    /// <summary>Cual conservar por grupo: "latest" (mayor fecha) | "first" (la primera vista). Default latest.</summary>
    public string Keep { get; set; } = "latest";
}

/// <summary>Filtro FIJO del spec (ADR-0068): campo + operador + valor. No es un control de UI.</summary>
public sealed class PanelWhere
{
    /// <summary>Campo sobre el que aplica (de la fuente, un alias de lookup o un derivado).</summary>
    public string Field { get; set; } = "";

    /// <summary>Operador: eq | ne | contains | gt | gte | lt | lte | lastDays. lastDays: Value = N (entero > 0);
    /// la fecha del campo cae en los ultimos N dias CALENDARIO del tenant contando hoy (7 = hoy + 6 anteriores),
    /// evaluado en la zona horaria del tenant al renderizar (fecha relativa, rodante).</summary>
    public string Op { get; set; } = "eq";

    /// <summary>Valor de comparacion (texto; para gt/lt se interpreta numerico o fecha si aplica).</summary>
    public string? Value { get; set; }
}

public sealed class PanelJoin
{
    /// <summary>Campo de la fuente principal que hace de clave del cruce (DisplayName).</summary>
    public string MainKey { get; set; } = "";

    /// <summary>Nombre del lookup (coincide con PanelLookup.Container) contra el que se cruza.</summary>
    public string Lookup { get; set; } = "";
}

public sealed class PanelDerived
{
    /// <summary>Nombre logico del campo derivado (se usa en filtros/widgets como cualquier campo).</summary>
    public string Name { get; set; } = "";

    /// <summary>Campo de fecha de origen (DisplayName de la fuente principal).</summary>
    public string From { get; set; } = "";

    /// <summary>Operacion: year | yyyymm | month | date | dow (dia de la semana en espanol).</summary>
    public string Op { get; set; } = "";
}

public sealed class PanelFilter
{
    /// <summary>Campo sobre el que filtra (de la fuente, un alias de lookup o un derivado). Para un filtro
    /// <see cref="QueryParam"/> puede omitirse: en ese caso se usa como etiqueta y el enlace real es
    /// <see cref="Param"/>.</summary>
    public string Field { get; set; } = "";

    /// <summary>Control: dropdown (distinct auto) | daterange | text (contiene).</summary>
    public string Control { get; set; } = "dropdown";

    /// <summary>Etiqueta opcional; si falta se usa el nombre del campo.</summary>
    public string? Label { get; set; }

    // ---- Re-consulta de una fuente EXTERNA (ADR-0064/0066) ----
    // Un filtro NORMAL acota EN MEMORIA una columna del resultado. Pero un parametro que cambia la
    // AGREGACION en el SQL (grupo/marca/rango de fechas de Director Comercial) NO es una columna: hay que
    // RE-CONSULTAR el dataset externo con ese valor. Los siguientes campos habilitan ese modo.

    /// <summary>Cuando true, este filtro NO filtra en memoria: enlaza a un PARAMETRO Input del dataset
    /// externo Main y, al cambiarlo, el panel RE-CONSULTA la fuente con ese valor. Solo aplica si la fuente
    /// principal es EXTERNA. Por defecto false (filtro clasico en memoria).</summary>
    public bool QueryParam { get; set; }

    /// <summary>Nombre del PARAMETRO Input del dataset externo al que enlaza (ej. "grupo_inven"). Si falta,
    /// se usa <see cref="Field"/>. En un control 'daterange' es el parametro del extremo INFERIOR
    /// (ej. fecha_ini); el extremo superior va en <see cref="ParamTo"/>.</summary>
    public string? Param { get; set; }

    /// <summary>Parametro del extremo SUPERIOR de un 'daterange' (ej. fecha_fin). Ignorado en otros controles.</summary>
    public string? ParamTo { get; set; }

    /// <summary>Tipo logico de la entrada (informativo): "date" | "string". El binder convierte por el tipo
    /// DECLARADO del parametro; esto solo guia el control por defecto.</summary>
    public string? Type { get; set; }

    /// <summary>dropdown: permite elegir VARIOS valores (multi-valor SSRS, v0.15.173). Los codigos elegidos
    /// viajan como una lista al parametro (un valor por linea). Por defecto false (un solo valor).</summary>
    public bool Multi { get; set; }

    /// <summary>Origen de las OPCIONES de un dropdown: un dataset de lookup (codigo -> etiqueta). Si falta,
    /// las opciones se derivan por 'distinct' de la fuente principal (util para filtros en memoria; para un
    /// <see cref="QueryParam"/> conviene un lookup estable).</summary>
    public PanelFilterOptions? Options { get; set; }
}

/// <summary>Origen de opciones de un dropdown de filtro: un dataset de lookup (codigo -> etiqueta). El VALUE
/// (codigo) es el que viaja al parametro; el Label es solo presentacion.</summary>
public sealed class PanelFilterOptions
{
    /// <summary>Clave de la fuente del catalogo que lista las opciones (preferente; ej. "external:{guid}").</summary>
    public string? Source { get; set; }

    /// <summary>Alternativa a <see cref="Source"/>: nombre de negocio de la fuente de opciones.</summary>
    public string? Container { get; set; }

    /// <summary>Campo cuyo valor es el CODIGO que viaja al parametro (ValueField).</summary>
    public string Value { get; set; } = "";

    /// <summary>Campo a mostrar (LabelField). Si falta, se muestra el codigo.</summary>
    public string? Label { get; set; }
}

public sealed class PanelKpi
{
    public string Label { get; set; } = "";

    /// <summary>Agregacion: sum | count | countDistinct | avg | percentOfTotal. percentOfTotal (ADR-0089,
    /// SOLO KPI) devuelve numerador/denominador*100: numerador = subconjunto que cumple <see cref="When"/>,
    /// denominador = subconjunto que cumple <see cref="DenWhen"/> (vacio = conjunto filtrado completo del
    /// panel); sub-agg sum-si-hay-Field / count-si-no. Usa Format "percent". Denominador 0 -> 0%.</summary>
    public string Agg { get; set; } = "count";

    /// <summary>Campo objeto de la agregacion (no requerido para count ni para percentOfTotal-por-conteo).</summary>
    public string? Field { get; set; }

    /// <summary>Formato: money | moneyM | percent | int.</summary>
    public string Format { get; set; } = "int";

    /// <summary>KPI CONDICIONAL opcional (ADR-0068): agrega SOLO las filas que cumplen estas condiciones
    /// (todas, AND). Vacio = sobre todas las filas del panel.</summary>
    public List<PanelWhere> When { get; set; } = new();

    /// <summary>EXCLUSION propia (ADR-0260): quita del conjunto base las filas que cumplen TODAS estas condiciones
    /// (NOT(A y B)). Se aplica antes de <see cref="When"/> y <see cref="DenWhen"/>, asi que en percentOfTotal
    /// afecta numerador y denominador. Ej. [Etapa=Seguimiento, IsArchived=true] quita solo las archivadas de
    /// Seguimiento y deja las archivadas de Cierre. Vacio = no excluye nada (comportamiento previo).</summary>
    public List<PanelWhere> WhenNot { get; set; } = new();

    /// <summary>SOLO percentOfTotal (ADR-0249): condiciones (AND) que definen el DENOMINADOR, evaluadas sobre el
    /// mismo conjunto base del KPI (respeta DateField). Ej. When=[Etapa=Cierre, CloseReason=GANADO] +
    /// DenWhen=[Etapa=Cierre] da "% ganadas sobre cierres". Vacio = conjunto filtrado completo del panel
    /// (comportamiento previo). El numerador sigue siendo When. En otras agregaciones se ignora.</summary>
    public List<PanelWhere> DenWhen { get; set; } = new();

    /// <summary>Campo de FECHA propio (ADR-0210, rebind): si se declara, los filtros daterange del panel se
    /// evaluan contra ESTE campo en lugar del campo del filtro (REEMPLAZA la fecha, no suma una segunda
    /// condicion). Ej. "ColumnEnteredAt" para contar cierres por fecha de entrada a la etapa aunque el panel
    /// filtre por "Creada". Null = usa el filtro tal cual (comportamiento previo).</summary>
    public string? DateField { get; set; }

    /// <summary>Ignora el daterange del panel (ADR-0251): el KPI parte del conjunto con TODOS los demas filtros
    /// (dropdowns + Where fijo) pero SIN ningun rango de fecha, para mostrar un valor PRESENTE (p.ej. lo que esta en
    /// Seguimiento hoy, creado cuando sea). No se combina con <see cref="DateField"/> (el validador lo rechaza).
    /// False = comportamiento previo.</summary>
    public bool IgnoreDateRange { get; set; }
}

public sealed class PanelWidget
{
    /// <summary>Tipo: line | bar | donut | pareto | matrix | table.</summary>
    public string Type { get; set; } = "bar";

    public string Title { get; set; } = "";

    /// <summary>Dimension (group by) para line/bar/donut/pareto.</summary>
    public string? Dim { get; set; }

    /// <summary>Agregacion de la medida: sum | count | countDistinct | avg.</summary>
    public string? Agg { get; set; }

    /// <summary>Campo de la medida (no requerido para count).</summary>
    public string? Field { get; set; }

    /// <summary>Limite de categorias (top N por medida). Null = todas.</summary>
    public int? TopN { get; set; }

    /// <summary>Divisor de la medida (p.ej. 1000000 para "millones").</summary>
    public double? Scale { get; set; }

    /// <summary>bar: horizontal | vertical (por defecto vertical).</summary>
    public string? Orientation { get; set; }

    /// <summary>pareto: dibuja la linea de acumulado %.</summary>
    public bool Cumulative { get; set; }

    /// <summary>matrix: pinta heatmap de intensidad por celda.</summary>
    public bool Heatmap { get; set; }

    /// <summary>matrix: dimension de fila.</summary>
    public string? RowDim { get; set; }

    /// <summary>matrix: dimension de columna.</summary>
    public string? ColDim { get; set; }

    /// <summary>Ancho en la grilla: full | half (por defecto half).</summary>
    public string? Width { get; set; }

    /// <summary>Orden de la dimension. line: asc por defecto (serie temporal). bar: por defecto valor desc;
    /// "asc"/"desc" ordena por la dimension (p.ej. dias o meses en orden cronologico) y entonces TopN no recorta.</summary>
    public string? SortDim { get; set; }

    /// <summary>Filtro condicional PROPIO del widget (mismo formato y semantica que <see cref="PanelKpi.When"/>):
    /// el widget agrega SOLO las filas del conjunto filtrado del panel que cumplen todas estas condiciones (AND).
    /// Vacio = sobre todo el conjunto filtrado del panel. Permite graficas de un subconjunto (p.ej. solo la
    /// etapa Cierre, o los ultimos 7 dias con lastDays) dentro de un panel mixto sin crear otro reporte.</summary>
    public List<PanelWhere> When { get; set; } = new();

    /// <summary>EXCLUSION propia (ADR-0260), misma semantica que <see cref="PanelKpi.WhenNot"/>: quita las filas
    /// que cumplen TODAS estas condiciones y se combina con <see cref="When"/> (AND). Aplica a todos los tipos de
    /// widget. Vacio = no excluye nada (comportamiento previo).</summary>
    public List<PanelWhere> WhenNot { get; set; } = new();

    /// <summary>Campo de FECHA propio (ADR-0210, rebind): si se declara, los filtros daterange del panel se
    /// evaluan contra ESTE campo en lugar del campo del filtro (REEMPLAZA la fecha, no suma una segunda
    /// condicion). Ej. "ColumnEnteredAt" para contar cierres por fecha de entrada a la etapa aunque el panel
    /// filtre por "Creada". Null = usa el filtro tal cual (comportamiento previo).</summary>
    public string? DateField { get; set; }

    /// <summary>Ignora el daterange del panel (ADR-0251): el widget parte del conjunto con TODOS los demas filtros
    /// (dropdowns + Where fijo) pero SIN ningun rango de fecha, para mostrar un valor PRESENTE (p.ej. lo que esta en
    /// Seguimiento hoy, creado cuando sea). No se combina con <see cref="DateField"/> (el validador lo rechaza).
    /// False = comportamiento previo.</summary>
    public bool IgnoreDateRange { get; set; }

    /// <summary>table: campo por el que se agrupan las filas.</summary>
    public string? GroupBy { get; set; }

    /// <summary>Formato de la etiqueta de valor del widget (money | moneyM | percent | int).</summary>
    public string? Format { get; set; }

    /// <summary>Alto en px del grafico (opcional; el renderizador tiene un default por tipo).</summary>
    public int? Height { get; set; }

    /// <summary>table: columnas computadas.</summary>
    public List<PanelColumn> Columns { get; set; } = new();

    /// <summary>table: columna por la que se ordenan las filas (Label o Field de una columna, directa o agregada).
    /// Compara por tipo (fecha, numero o texto; vacios al final). Se aplica ANTES de TopN. Null = orden de
    /// siempre (primera columna agregada desc).</summary>
    public string? OrderBy { get; set; }

    /// <summary>table: direccion de <see cref="OrderBy"/>: asc | desc (desc por defecto).</summary>
    public string? OrderDir { get; set; }
}

public sealed class PanelColumn
{
    public string Label { get; set; } = "";

    /// <summary>Campo directo a mostrar (primer valor del grupo). Excluyente con Agg.</summary>
    public string? Field { get; set; }

    /// <summary>Agregacion sobre el grupo: sum | count | countDistinct | avg.</summary>
    public string? Agg { get; set; }

    /// <summary>Campo de la agregacion (no requerido para count).</summary>
    public string? AggField { get; set; }

    /// <summary>Formato: money | moneyM | percent | int | date | datetime. Los de fecha aplican TAMBIEN a
    /// columnas de campo directo (date -> yyyy-MM-dd, datetime -> yyyy-MM-dd HH:mm).</summary>
    public string? Format { get; set; }
}
