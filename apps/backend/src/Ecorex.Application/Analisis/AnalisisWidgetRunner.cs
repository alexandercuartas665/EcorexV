using System.Text.Json;
using Ecorex.Application.Reporting;
using Ecorex.Application.Reporting.Sources;
using Ecorex.Domain.Enums;

namespace Ecorex.Application.Analisis;

/// <summary>Resultado de ejecutar un widget: la forma a pintar o un error legible (nunca excepcion).</summary>
/// <param name="FueraDeContexto">El anfitrion paso un contexto (p.ej. un tercero) que este widget no pudo
/// aplicar a su fuente: muestra datos GENERALES, no los del registro. La tarjeta lo advierte.</param>
public sealed record AnalisisWidgetResultado(WidgetShape? Forma, string? Error, bool FueraDeContexto = false)
{
    /// <summary>Avisos no fatales (p.ej. una serie del combinado recortada por el tope de filas).</summary>
    public IReadOnlyList<string> Avisos { get; init; } = Array.Empty<string>();

    /// <summary>Selecciones por clic (Ola 7c) que este widget NO pudo aplicar: su fuente no tiene un campo
    /// equivalente. Muestra sus datos sin ese filtro y la tarjeta lo advierte.</summary>
    public IReadOnlyList<string> CrucesSinAplicar { get; init; } = Array.Empty<string>();

    public bool Ok => Error is null && Forma is not null;
}

/// <summary>
/// Registros detras de un elemento tocado de un grafico (ADR-0158 Ola 7c): filas de la fuente del widget con
/// sus filtros + los de la hoja + las demas selecciones + el elemento tocado. Hasta
/// <see cref="AnalisisCruce.MaxFilasDetalle"/> filas (<see cref="Recortado"/> = habia mas).
/// </summary>
public sealed record AnalisisDetalle(IReadOnlyList<ReportColumn> Columnas, IReadOnlyList<IReadOnlyList<object?>> Filas, string? Error = null)
{
    public bool Recortado { get; init; }

    /// <summary>"tarea" / "tercero": cada fila se puede abrir; el Id va en la columna <see cref="EnlaceIndice"/>.</summary>
    public string? EnlaceTipo { get; init; }

    public int EnlaceIndice { get; init; } = -1;

    public bool Ok => Error is null;

    public static AnalisisDetalle Fallo(string error) =>
        new(Array.Empty<ReportColumn>(), Array.Empty<IReadOnlyList<object?>>(), error);
}

/// <summary>
/// Ejecuta un widget (ADR-0158 D1): spec del motor de reportes -> <see cref="IReportDataSource"/> -> forma
/// segun el tipo; o indicador curado -> su forma. Un widget roto devuelve error y NO tumba la hoja.
/// </summary>
public interface IAnalisisWidgetRunner
{
    /// <param name="hoja">Filtros globales de la hoja (null = sin filtros). Cada widget los aplica sobre su fuente.</param>
    /// <param name="contexto">Parametros del modulo anfitrion cuando el widget va embebido (ADR-0158 D9).</param>
    /// <param name="cruces">Selecciones hechas tocando graficos de la hoja (Ola 7c). Las del propio widget se ignoran.</param>
    Task<AnalisisWidgetResultado> RunAsync(
        AnalisisWidgetDto widget, ReportContext ctx, CancellationToken ct = default, HojaFiltros? hoja = null,
        IReadOnlyDictionary<string, string>? contexto = null, IReadOnlyList<SeleccionCruzada>? cruces = null);

    /// <summary>Registros detras de un elemento tocado del grafico del widget (Ola 7c). Nunca lanza: error legible.</summary>
    Task<AnalisisDetalle> DetalleAsync(
        AnalisisWidgetDto widget, IReadOnlyList<CondicionCruzada> condiciones, ReportContext ctx, CancellationToken ct = default,
        HojaFiltros? hoja = null, IReadOnlyDictionary<string, string>? contexto = null, IReadOnlyList<SeleccionCruzada>? cruces = null);
}

public sealed class AnalisisWidgetRunner : IAnalisisWidgetRunner
{
    /// <summary>Barras/dona: categorias visibles antes de agrupar el resto en "Otros".</summary>
    public const int TopCategoriasPorDefecto = 8;

    /// <summary>Tope de filas de una consulta tabular (igual al de las fuentes): si se alcanza, se avisa.</summary>
    public const int TopeFilasTabular = 50_000;

    private readonly IReportDataSource _data;
    private readonly IIndicadorCuradoRegistry _curados;
    private readonly IReportCatalog? _catalog;
    private readonly IAnalisisZonaHoraria? _zona;
    private readonly TimeProvider _reloj;

    public AnalisisWidgetRunner(
        IReportDataSource data, IIndicadorCuradoRegistry curados, IReportCatalog? catalog = null, IAnalisisZonaHoraria? zona = null,
        TimeProvider? reloj = null)
    {
        _data = data;
        _curados = curados;
        _catalog = catalog;
        _zona = zona;
        _reloj = reloj ?? TimeProvider.System;
    }

    public async Task<AnalisisWidgetResultado> RunAsync(
        AnalisisWidgetDto widget, ReportContext ctx, CancellationToken ct = default, HojaFiltros? hoja = null,
        IReadOnlyDictionary<string, string>? contexto = null, IReadOnlyList<SeleccionCruzada>? cruces = null)
    {
        try
        {
            // Zona del tenant en el contexto (regla 9): las fuentes la usan para derivar el "mes" de una
            // fecha en la hora local del tenant, no en UTC. El servicio la cachea por circuito (una query).
            if (ctx.TenantZone is null && _zona is not null)
            {
                ctx = ctx with { TenantZone = await _zona.ObtenerAsync(ct) };
            }

            // Rango relativo de la hoja ("ultimos 7 dias"): se fija contra el dia de HOY en la zona del tenant.
            hoja = hoja?.Resuelta(AnalisisFechas.Hoy(_reloj.GetUtcNow(), ctx.TenantZone));

            // Ola 7c: las selecciones por clic de OTROS widgets de la hoja filtran este.
            var extras = new FiltrosExtra(hoja, contexto, widget.ContextBindingsJson, cruces, widget.Id, ctx.TenantZone);

            if (string.Equals(widget.IndicadorKey, CombinadoDiseno.IndicadorKey, StringComparison.Ordinal))
            {
                return await RunCombinadoAsync(widget, ctx, extras, ct);
            }

            if (!string.IsNullOrWhiteSpace(widget.IndicadorKey))
            {
                var curado = _curados.Find(widget.IndicadorKey);
                if (curado is null)
                {
                    return new(null, "El indicador ya no existe.");
                }

                var (extra, fuera, sin) = await FiltrosExtraAsync(curado.SourceKey, extras, ct);
                var forma = await curado.QueryAsync(new IndicadorContexto(ctx, extra), ct);
                return new(Adaptar(forma, widget), null, fuera) { CrucesSinAplicar = sin };
            }

            var spec = AnalisisJson.DeserializeSpec(widget.SpecJson);
            if (spec is null)
            {
                return new(null, "La consulta del widget no es valida.");
            }

            // Ola 7b: calendario y KPI con periodo agregan sobre el campo de fecha en memoria (una consulta).
            var periodo = WidgetConfig.Leer(widget.ConfigJson).Periodo;
            if (WidgetDisenoMapper.UsaCampoFecha(widget.Tipo) || (WidgetDisenoMapper.EsEscalar(widget.Tipo) && KpiPeriodos.EsValido(periodo)))
            {
                return await RunPorFechaAsync(spec, widget, periodo, ctx, extras, ct);
            }

            var (filtrosHoja, fueraDeContexto, sinAplicar) = await FiltrosExtraAsync(spec.SourceKey, extras, ct);
            if (filtrosHoja.Count > 0)
            {
                spec = spec with { Filters = spec.Filters.Concat(filtrosHoja).ToList() };
            }

            // Agregado SIN dimension (KPI "total"): casi todas las fuentes exigen exactamente un grupo, asi
            // que se pide el campo en modo tabular (con el mismo tope de filas) y se agrega aqui.
            if (spec.GroupBy.Count == 0 && spec.Aggregates.Count == 1)
            {
                var valor = await AgregarSinGrupoAsync(spec, ctx, ct);
                return new(Adaptar(new EscalarShape(valor, widget.Titulo), widget), null, fueraDeContexto) { CrucesSinAplicar = sinAplicar };
            }

            var ds = await _data.QueryAsync(spec, ctx, ct);
            return new(Adaptar(AFormar(ds, widget), widget), null, fueraDeContexto) { CrucesSinAplicar = sinAplicar };
        }
        catch (ReportValidationException ex)
        {
            return new(null, ex.Message);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception)
        {
            return new(null, "No se pudieron cargar los datos del widget.");
        }
    }

    /// <summary>
    /// Widget combinado (Ola 5): consulta cada serie EN SERIE (mismo contexto, sin paralelismo sobre el
    /// DbContext), con los filtros de hoja/contexto que apliquen a SU fuente, y cruza en memoria.
    /// </summary>
    private async Task<AnalisisWidgetResultado> RunCombinadoAsync(
        AnalisisWidgetDto widget, ReportContext ctx, FiltrosExtra extras, CancellationToken ct)
    {
        var config = WidgetConfig.Leer(widget.ConfigJson);
        if (config.Combinado is not { Series.Count: > 0 } diseno)
        {
            return new(null, "El widget combinado no tiene series.");
        }

        var datos = new List<ReportDataSet>(diseno.Series.Count);
        var fuera = false;
        var sinAplicar = new List<string>();
        foreach (var serie in diseno.Series.Take(CombinadoDiseno.MaxSeries))
        {
            var (extra, ignorado, sin) = await FiltrosExtraAsync(serie.SourceKey, extras, ct);
            fuera |= ignorado;
            sinAplicar.AddRange(sin.Except(sinAplicar));
            datos.Add(await _data.QueryAsync(CombinadoDiseno.SpecDe(serie, extra), ctx, ct));
        }

        var tabla = CombinadoMotor.Combinar(diseno, datos);
        var forma = CombinadoMotor.AForma(tabla, diseno, widget.Tipo, Top(widget.ConfigJson), widget.Titulo);
        return new(Adaptar(forma, widget), null, fuera) { Avisos = tabla.Avisos, CrucesSinAplicar = sinAplicar };
    }

    /// <summary>
    /// Calendario / KPI con periodo (Ola 7b): trae en UNA consulta tabular el campo de fecha (y el medido)
    /// del rango necesario, con los filtros del widget, de la hoja (sin su rango: este widget maneja sus
    /// fechas) y del contexto; luego agrupa por dia/ventana en la zona del tenant.
    /// </summary>
    private async Task<AnalisisWidgetResultado> RunPorFechaAsync(
        ReportQuerySpec spec, AnalisisWidgetDto widget, string? periodo, ReportContext ctx, FiltrosExtra extras, CancellationToken ct)
    {
        var hoja = extras.Hoja;
        var fuente = _catalog is null ? null : await _catalog.GetSourceAsync(spec.SourceKey, ct);
        var campoFecha = fuente is null ? null : HojaFiltroBinder.Resolver(HojaFiltroBinder.Fecha, fuente, widget.ContextBindingsJson);
        if (fuente is null || campoFecha is null)
        {
            return new(null, "Esta fuente no tiene un campo de fecha para este widget.");
        }

        var zona = ctx.TenantZone;
        var hoy = AnalisisFechas.Hoy(_reloj.GetUtcNow(), zona);
        var calendario = WidgetDisenoMapper.UsaCampoFecha(widget.Tipo);
        var plan = calendario ? null : KpiPeriodos.Planear(periodo, hoja, hoy);
        var rango = AnalisisFechas.RangoCalendario(hoja, hoy);
        var desde = plan?.Desde ?? rango.Desde;
        var hastaEx = plan?.HastaExclusivo ?? rango.Hasta.AddDays(1);

        var hojaSinRango = hoja is null ? null : hoja with { Desde = null, Hasta = null };
        var (extra, fuera, sinAplicar) = await FiltrosExtraAsync(spec.SourceKey, extras with { Hoja = hojaSinRango }, ct);
        var agg = spec.Aggregates.FirstOrDefault() ?? new ReportAggregate(string.Empty, ReportAggregateFunction.Count);
        var campoValor = agg.Function == ReportAggregateFunction.Count || string.IsNullOrWhiteSpace(agg.FieldKey) ? null : agg.FieldKey;

        var filtros = spec.Filters.Concat(extra).ToList();
        filtros.Add(new ReportFilter(campoFecha, ReportFilterOperator.GreaterThanOrEqual, new[] { HojaFiltroBinder.Limite(desde, fuente, zona) }));
        filtros.Add(new ReportFilter(campoFecha, ReportFilterOperator.LessThan, new[] { HojaFiltroBinder.Limite(hastaEx, fuente, zona) }));

        var ds = await _data.QueryAsync(spec with
        {
            Fields = campoValor is null ? new[] { campoFecha } : new[] { campoFecha, campoValor },
            GroupBy = Array.Empty<string>(),
            Aggregates = Array.Empty<ReportAggregate>(),
            Sort = Array.Empty<ReportSort>(),
            Filters = filtros
        }, ctx, ct);

        var filas = new List<(DateOnly Dia, object? Valor)>(ds.RowCount);
        foreach (var r in ds.Rows)
        {
            if (AnalisisFechas.Dia(r.Count > 0 ? r[0] : null, zona) is DateOnly dia)
            {
                // Conteo: cada fila vale 1; medida: el valor del campo (los nulos no suman).
                filas.Add((dia, campoValor is null ? 1 : r.Count > 1 ? r[1] : null));
            }
        }

        WidgetShape forma = plan is null
            ? AnalisisFechas.PorDia(rango.Desde, rango.Hasta, filas, agg.Function)
            : AnalisisFechas.Kpi(widget.Titulo, plan, filas, agg.Function);
        var avisos = ds.RowCount >= TopeFilasTabular
            ? new[] { $"Se leyeron {TopeFilasTabular:N0} registros (el tope): el resultado puede estar incompleto. Acota con filtros." }
            : Array.Empty<string>();
        return new(Adaptar(forma, widget), null, fuera) { Avisos = avisos, CrucesSinAplicar = sinAplicar };
    }

    public async Task<AnalisisDetalle> DetalleAsync(
        AnalisisWidgetDto widget, IReadOnlyList<CondicionCruzada> condiciones, ReportContext ctx, CancellationToken ct = default,
        HojaFiltros? hoja = null, IReadOnlyDictionary<string, string>? contexto = null, IReadOnlyList<SeleccionCruzada>? cruces = null)
    {
        try
        {
            if (ctx.TenantZone is null && _zona is not null)
            {
                ctx = ctx with { TenantZone = await _zona.ObtenerAsync(ct) };
            }

            // Rango relativo de la hoja ("ultimos 7 dias"): se fija contra el dia de HOY en la zona del tenant.
            hoja = hoja?.Resuelta(AnalisisFechas.Hoy(_reloj.GetUtcNow(), ctx.TenantZone));

            var spec = AnalisisCruce.AdmiteSeleccion(widget) ? AnalisisJson.DeserializeSpec(widget.SpecJson) : null;
            if (spec is null || _catalog is null || condiciones.Count == 0)
            {
                return AnalisisDetalle.Fallo("Este widget no permite ver sus registros.");
            }

            var fuente = await _catalog.GetSourceAsync(spec.SourceKey, ct);
            if (fuente is null)
            {
                return AnalisisDetalle.Fallo("La fuente del widget ya no existe.");
            }

            if (fuente.Kind == ReportSourceKind.External)
            {
                return AnalisisDetalle.Fallo("Las fuentes externas no permiten ver registros individuales.");
            }

            // El elemento tocado, sobre la propia fuente del widget.
            var seleccion = new SeleccionCruzada(widget.Id, spec.SourceKey, AnalisisCruce.Resolver(condiciones, fuente, widget.ContextBindingsJson));
            if (AnalisisCruce.Filtros(seleccion, fuente, widget.ContextBindingsJson, ctx.TenantZone) is not { } delPunto)
            {
                return AnalisisDetalle.Fallo("Ese elemento del grafico no se puede abrir en registros.");
            }

            // Mismos filtros con los que se calculo el grafico: los del widget + hoja + contexto + otras selecciones.
            var (extra, _, _) = await FiltrosExtraAsync(
                spec.SourceKey, new FiltrosExtra(hoja, contexto, widget.ContextBindingsJson, cruces, widget.Id, ctx.TenantZone), ct);
            var campos = AnalisisCruce.CamposDetalle(fuente, spec);
            var fecha = campos.FirstOrDefault(c => fuente.FindField(c)?.Type == ReportFieldType.Date);
            var ds = await _data.QueryAsync(spec with
            {
                Fields = campos,
                GroupBy = Array.Empty<string>(),
                Aggregates = Array.Empty<ReportAggregate>(),
                Sort = fecha is null ? Array.Empty<ReportSort>() : new[] { new ReportSort(fecha, Descending: true) },
                Filters = spec.Filters.Concat(extra).Concat(delPunto).ToList(),
                Top = AnalisisCruce.MaxFilasDetalle + 1
            }, ctx, ct);

            var enlace = AnalisisCruce.CampoEnlace(fuente);
            var indice = -1;
            for (var i = 0; enlace is { } e && i < ds.Columns.Count; i++)
            {
                if (string.Equals(ds.Columns[i].Key, e.Campo, StringComparison.OrdinalIgnoreCase))
                {
                    indice = i;
                    break;
                }
            }
            return new AnalisisDetalle(ds.Columns, ds.Rows.Take(AnalisisCruce.MaxFilasDetalle).ToList())
            {
                Recortado = ds.RowCount > AnalisisCruce.MaxFilasDetalle,
                EnlaceTipo = indice >= 0 ? enlace!.Value.Tipo : null,
                EnlaceIndice = indice
            };
        }
        catch (ReportValidationException ex)
        {
            return AnalisisDetalle.Fallo(ex.Message);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception)
        {
            return AnalisisDetalle.Fallo("No se pudieron cargar los registros.");
        }
    }

    /// <summary>Dataset -> forma segun el tipo visual del widget. Puro, testeable.</summary>
    public static WidgetShape AFormar(ReportDataSet ds, AnalisisWidgetDto widget) => widget.Tipo switch
    {
        AnalisisTipoWidget.Kpi or AnalisisTipoWidget.Velocimetro => WidgetShapes.ToEscalar(ds, widget.Titulo),
        AnalisisTipoWidget.Barras or AnalisisTipoWidget.Dona or AnalisisTipoWidget.Semaforo or AnalisisTipoWidget.Embudo
            or AnalisisTipoWidget.BarrasHorizontales or AnalisisTipoWidget.BarrasLinea =>
            WidgetShapes.ToCategorias(ds, Top(widget.ConfigJson), PorPeriodo(widget)),
        // Apiladas y mapa de arbol: con dos agrupaciones son series (pila / segundo nivel); con una, categorias.
        AnalisisTipoWidget.BarrasApiladas or AnalisisTipoWidget.Treemap =>
            WidgetShapes.TieneDosGrupos(ds) ? WidgetShapes.ToSerie(ds) : WidgetShapes.ToCategorias(ds, Top(widget.ConfigJson), PorPeriodo(widget)),
        AnalisisTipoWidget.Linea or AnalisisTipoWidget.Area => WidgetShapes.ToSerie(ds),
        AnalisisTipoWidget.Heatmap => WidgetShapes.ToHeatmap(ds),
        _ => WidgetShapes.ToTabla(ds)
    };

    /// <summary>Agrupado por PERIODO (ADR-0206): las categorias conservan el orden cronologico del dataset.</summary>
    private static bool PorPeriodo(AnalisisWidgetDto widget) => AnalisisJson.DeserializeSpec(widget.SpecJson)?.GroupPeriod is not null;

    /// <summary>
    /// Forma -> lo que pide el tipo (p.ej. KPI sobre un curado de categorias = total) y tono del KPI
    /// segun los umbrales del ConfigJson.
    /// </summary>
    public static WidgetShape Adaptar(WidgetShape forma, AnalisisWidgetDto widget)
    {
        var adaptada = forma is CategoriasShape c && WidgetDisenoMapper.EsEscalar(widget.Tipo)
            ? new EscalarShape(c.Total, widget.Titulo)
            : forma;

        if (adaptada is EscalarShape kpi && WidgetConfig.Leer(widget.ConfigJson).TonoPorUmbral(kpi.Valor) is string tono)
        {
            return kpi with { Tono = tono };
        }

        return adaptada;
    }

    /// <summary>Lee "top" del ConfigJson (ej. {"top":5}); por defecto <see cref="TopCategoriasPorDefecto"/>.</summary>
    public static int Top(string? configJson) =>
        WidgetConfig.Leer(configJson).Top is int n and > 0 ? n : TopCategoriasPorDefecto;

    /// <summary>Agrega en memoria los valores de un campo (Count/Sum/Avg/Min/Max), ignorando nulos. Puro.</summary>
    public static decimal? Agregar(ReportAggregateFunction fn, IEnumerable<object?> valores)
    {
        if (fn == ReportAggregateFunction.Count)
        {
            return valores.Count();
        }

        var nums = valores.Select(InMemoryReportEngine.ToDecimal).Where(v => v is not null).Select(v => v!.Value).ToList();
        if (nums.Count == 0)
        {
            return fn == ReportAggregateFunction.Sum ? 0m : null;
        }

        return fn switch
        {
            ReportAggregateFunction.Sum => nums.Sum(),
            ReportAggregateFunction.Avg => Math.Round(nums.Average(), 4),
            ReportAggregateFunction.Min => nums.Min(),
            ReportAggregateFunction.Max => nums.Max(),
            _ => null
        };
    }

    private async Task<decimal?> AgregarSinGrupoAsync(ReportQuerySpec spec, ReportContext ctx, CancellationToken ct)
    {
        var agg = spec.Aggregates[0];

        // Contenedor: el total se calcula EN LA BD sobre todas las filas (v0.16.451), sin el tope de los listados.
        if (ContainerReportReader.Handles(spec.SourceKey) && spec.Lookups is not { Count: > 0 })
        {
            var total = await _data.QueryAsync(spec with { GroupBy = Array.Empty<string>(), Sort = Array.Empty<ReportSort>(), GroupPeriod = null }, ctx, ct);
            var valor = total.RowCount > 0 && total.Rows[0].Count > 0 ? InMemoryReportEngine.ToDecimal(total.Rows[0][0]) : null;
            return valor ?? (agg.Function is ReportAggregateFunction.Sum or ReportAggregateFunction.Count ? 0m : null);
        }

        var campo = agg.Function == ReportAggregateFunction.Count || string.IsNullOrWhiteSpace(agg.FieldKey)
            ? await CampoCualquieraAsync(spec, ct)
            : agg.FieldKey;
        var ds = await _data.QueryAsync(spec with { Fields = new[] { campo }, Aggregates = Array.Empty<ReportAggregate>(), Sort = Array.Empty<ReportSort>() }, ctx, ct);
        return Agregar(agg.Function, ds.Rows.Select(r => r.Count > 0 ? r[0] : null));
    }

    /// <summary>Para contar filas basta proyectar un campo: el primero de la fuente (o el del primer filtro).</summary>
    private async Task<string> CampoCualquieraAsync(ReportQuerySpec spec, CancellationToken ct)
    {
        if (_catalog is not null && await _catalog.GetSourceAsync(spec.SourceKey, ct) is { Fields.Count: > 0 } d)
        {
            return d.Fields[0].Key;
        }

        return spec.Filters.FirstOrDefault()?.FieldKey
            ?? throw new ReportValidationException("No se pudo determinar un campo para contar filas.");
    }

    /// <summary>Lo que se agrega a la consulta de un widget ademas de su propio spec.</summary>
    private sealed record FiltrosExtra(
        HojaFiltros? Hoja, IReadOnlyDictionary<string, string>? Contexto, string? BindingsJson,
        IReadOnlyList<SeleccionCruzada>? Cruces, Guid WidgetId, TimeZoneInfo? Zona);

    /// <summary>
    /// Filtros de la hoja + del contexto de embebido + de las selecciones por clic de OTROS widgets, sobre los
    /// campos de la fuente. Devuelve tambien las selecciones que esta fuente no pudo aplicar.
    /// </summary>
    private async Task<(IReadOnlyList<ReportFilter> Filtros, bool FueraDeContexto, IReadOnlyList<string> SinAplicar)> FiltrosExtraAsync(
        string sourceKey, FiltrosExtra x, CancellationToken ct)
    {
        var hoja = x.Hoja;
        var hayHoja = hoja is { Vacio: false };
        var hayContexto = x.Contexto is { Count: > 0 };
        var otras = x.Cruces?.Where(c => c.OrigenWidgetId != x.WidgetId).ToList() ?? new List<SeleccionCruzada>();
        if ((!hayHoja && !hayContexto && otras.Count == 0) || _catalog is null)
        {
            return (Array.Empty<ReportFilter>(), hayContexto, otras.Select(c => c.Etiqueta).ToList());
        }

        var fuente = await _catalog.GetSourceAsync(sourceKey, ct);
        if (fuente is null)
        {
            return (Array.Empty<ReportFilter>(), hayContexto, otras.Select(c => c.Etiqueta).ToList());
        }

        var zona = hayHoja && _zona is not null && (hoja!.Desde is not null || hoja.Hasta is not null)
            ? await _zona.ObtenerAsync(ct)
            : null;
        var filtros = hayHoja ? HojaFiltroBinder.Filtros(hoja, fuente, x.BindingsJson, zona).ToList() : new List<ReportFilter>();
        var (delContexto, ignorado) = AnalisisContexto.Filtros(x.Contexto, fuente, x.BindingsJson);
        filtros.AddRange(delContexto);

        var sinAplicar = new List<string>();
        if (otras.Count > 0)
        {
            var zonaCruce = x.Zona ?? (_zona is null ? null : await _zona.ObtenerAsync(ct));
            foreach (var sel in otras)
            {
                if (AnalisisCruce.Filtros(sel, fuente, x.BindingsJson, zonaCruce) is { } delCruce)
                {
                    filtros.AddRange(delCruce);
                }
                else
                {
                    sinAplicar.Add(sel.Etiqueta);
                }
            }
        }

        return (filtros, ignorado, sinAplicar);
    }
}

/// <summary>
/// Widgets de ejemplo con spec FIJO (ADR-0158 Ola 2, antes del picker de la Ola 3). Cubren las tres
/// fuentes (Tareas, Directorio, Horas) y los dos indicadores curados.
/// </summary>
public static class AnalisisEjemplos
{
    public sealed record Ejemplo(string Key, string Nombre, AnalisisNuevoWidget Widget);

    private static readonly ReportAggregate Conteo = new(string.Empty, ReportAggregateFunction.Count);

    public static readonly IReadOnlyList<Ejemplo> Catalogo = new[]
    {
        new Ejemplo("tareas-abiertas", "KPI - Tareas abiertas", new AnalisisNuevoWidget(
            AnalisisTipoWidget.Kpi, "Tareas abiertas",
            new ReportQuerySpec
            {
                SourceKey = TaskItemReportSource.SourceKey,
                Filters = new[]
                {
                    ReportFilter.Eq("IsArchived", "false"),
                    ReportFilter.In("Status", "Pending", "Active", "InProgress", "Suspended")
                },
                GroupBy = new[] { "Status" },
                Aggregates = new[] { Conteo }
            }, null)),
        new Ejemplo("tareas-por-etapa", "Barras - Tareas por etapa", new AnalisisNuevoWidget(
            AnalisisTipoWidget.Barras, "Tareas por etapa",
            new ReportQuerySpec
            {
                SourceKey = TaskItemReportSource.SourceKey,
                Filters = new[] { ReportFilter.Eq("IsArchived", "false") },
                GroupBy = new[] { "Stage" },
                Aggregates = new[] { Conteo },
                Sort = new[] { new ReportSort("Count", Descending: true) }
            }, null, ColSpan: 2)),
        new Ejemplo("semaforo", "Dona - Semaforo de vencimiento", new AnalisisNuevoWidget(
            AnalisisTipoWidget.Dona, "Semaforo de vencimiento", null, SemaforoVencimientoIndicador.IndicadorKey)),
        new Ejemplo("tiempo-etapa", "Barras - Dias promedio por etapa", new AnalisisNuevoWidget(
            AnalisisTipoWidget.Barras, "Dias promedio en cada etapa", null, TiempoPorEtapaIndicador.IndicadorKey, ColSpan: 2)),
        new Ejemplo("clientes", "KPI - Clientes en el directorio", new AnalisisNuevoWidget(
            AnalisisTipoWidget.Kpi, "Clientes en el directorio",
            new ReportQuerySpec
            {
                SourceKey = TerceroReportSource.SourceKey,
                Filters = new[] { ReportFilter.Eq("EsCliente", "true") },
                GroupBy = new[] { "Tipo" },
                Aggregates = new[] { Conteo }
            }, null)),
        new Ejemplo("directorio-perfil", "Dona - Directorio por perfil", new AnalisisNuevoWidget(
            AnalisisTipoWidget.Dona, "Directorio por perfil",
            new ReportQuerySpec
            {
                SourceKey = TerceroReportSource.SourceKey,
                GroupBy = new[] { "Perfiles" },
                Aggregates = new[] { Conteo },
                Sort = new[] { new ReportSort("Count", Descending: true) }
            }, null)),
        new Ejemplo("horas-total", "KPI - Horas trabajadas", new AnalisisNuevoWidget(
            AnalisisTipoWidget.Kpi, "Horas trabajadas",
            new ReportQuerySpec
            {
                SourceKey = WorkLogReportSource.SourceKey,
                GroupBy = new[] { "Mes" },
                Aggregates = new[] { new ReportAggregate("Horas", ReportAggregateFunction.Sum) }
            }, null)),
        new Ejemplo("horas-usuario", "Barras - Horas por usuario", new AnalisisNuevoWidget(
            AnalisisTipoWidget.Barras, "Horas por usuario",
            new ReportQuerySpec
            {
                SourceKey = WorkLogReportSource.SourceKey,
                GroupBy = new[] { "Usuario" },
                Aggregates = new[] { new ReportAggregate("Horas", ReportAggregateFunction.Sum) },
                Sort = new[] { new ReportSort("Sum_Horas", Descending: true) }
            }, null, ColSpan: 2))
    };

    public static Ejemplo? Find(string key) => Catalogo.FirstOrDefault(e => e.Key == key);
}
