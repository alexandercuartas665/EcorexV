using Ecorex.Application.Common;
using Ecorex.Application.Reporting.External;
using Ecorex.Application.Reporting.Sources;

namespace Ecorex.Application.Reporting;

/// <summary>
/// El CONTRATO CENTRAL del motor: traduce un spec declarativo + el tenant activo en filas ya
/// filtradas. Es el UNICO camino a los datos para el visor/editor y los dashboards; ninguno toca la
/// BD por su cuenta ni recibe una cadena de conexion.
///
/// Devuelve un <see cref="ReportDataSet"/> neutro que alimenta por igual al visor Bold (JSON/Web data
/// source) y a ECharts (series del "option").
/// </summary>
public interface IReportDataSource
{
    Task<ReportDataSet> QueryAsync(ReportQuerySpec spec, ReportContext ctx, CancellationToken ct = default);
}

/// <summary>
/// Despachador y VALIDADOR. Es el choke point de seguridad: (1) resuelve la fuente contra el catalogo,
/// (2) valida que TODO campo referenciado por el spec existe en la fuente y admite la operacion pedida
/// (limite de seguridad: nada fuera del catalogo), (3) delega en la fuente nativa o en el lector de
/// contenedor. El aislamiento tenant lo garantiza el filtro global del DbContext (fail-closed), no la
/// confianza en el ctx.
/// </summary>
public sealed class ReportDataSource : IReportDataSource
{
    private readonly IReportCatalog _catalog;
    private readonly IEnumerable<IReportableSource> _nativeSources;
    private readonly ContainerReportReader _containers;
    private readonly ExternalReportReader _external;
    private readonly Sources.FormResponseReportReader _forms;
    private readonly ITenantContext _tenantContext;
    private readonly Analisis.IAnalisisZonaHoraria? _zona;
    private readonly TimeProvider _clock;

    public ReportDataSource(
        IReportCatalog catalog,
        IEnumerable<IReportableSource> nativeSources,
        ContainerReportReader containers,
        ExternalReportReader external,
        Sources.FormResponseReportReader forms,
        ITenantContext tenantContext,
        Analisis.IAnalisisZonaHoraria? zona = null,
        TimeProvider? clock = null)
    {
        _catalog = catalog;
        _nativeSources = nativeSources;
        _containers = containers;
        _external = external;
        _forms = forms;
        _tenantContext = tenantContext;
        _zona = zona;
        _clock = clock ?? TimeProvider.System;
    }

    public async Task<ReportDataSet> QueryAsync(ReportQuerySpec spec, ReportContext ctx, CancellationToken ct = default)
    {
        if (_tenantContext.TenantId is not Guid tenantId)
        {
            // Fail-closed: sin tenant activo no hay datos (coherente con el filtro global).
            throw new ReportValidationException("No hay tenant activo: la consulta de reporte queda cerrada.");
        }

        // El ctx del llamador es informativo; la fuente de verdad del tenant es el contexto EF.
        var effectiveCtx = ctx with { TenantId = tenantId };

        var descriptor = await _catalog.GetSourceAsync(spec.SourceKey, ct)
            ?? throw new ReportValidationException($"Fuente reportable desconocida: '{spec.SourceKey}'.");

        // Cruces declarativos (lookup): se resuelven aqui, igual para todo consumidor (libros, MCP, ...).
        if (spec.Lookups is { Count: > 0 })
        {
            return await QueryWithLookupsAsync(spec, descriptor, effectiveCtx, tenantId, ct);
        }

        ValidateAgainstCatalog(spec, descriptor);
        spec = await ResolverRelativasAsync(spec, descriptor, effectiveCtx, ct);

        // Agrupar por PERIODO (ADR-0206): la fuente entrega la consulta tabular (fecha + medidos) y se agrupa aqui,
        // igual para toda fuente y motor. ValidateAgainstCatalog ya exigio un solo campo de agrupacion tipo fecha.
        // Los contenedores agrupan por dia EN LA BD (todas las filas, sin tope) y se juntan en periodos (v0.16.451).
        if (spec.GroupPeriod is ReportDatePeriod period && spec.GroupBy.Count == 1)
        {
            if (descriptor.Kind == ReportSourceKind.Container)
            {
                return await _containers.QueryByPeriodAsync(descriptor, spec, period, ct);
            }

            var tabular = await DispatchAsync(descriptor, ReportPeriodGrouping.TabularFor(spec), effectiveCtx, tenantId, ct);
            return ReportPeriodGrouping.Aggregate(tabular, spec, descriptor.FindField(spec.GroupBy[0])!, period, effectiveCtx.TenantZone);
        }

        return await DispatchAsync(descriptor, spec, effectiveCtx, tenantId, ct);
    }

    /// <summary>
    /// Consulta con cruces (ADR-0158, monto x etapa): valida el spec contra el descriptor UNIDO (campos de la fuente
    /// + alias de los cruces), lee la fuente principal en modo tabular con SUS filtros (los de alias se aplican
    /// despues), lee cada lookup, une en memoria con la semantica del panel y agrupa/agrega con el motor comun.
    /// Cada lectura pasa por su propia fuente (filtro global de tenant), asi que el cruce nunca sale del tenant.
    /// </summary>
    private async Task<ReportDataSet> QueryWithLookupsAsync(
        ReportQuerySpec spec, ReportSourceDescriptor principal, ReportContext effectiveCtx, Guid tenantId, CancellationToken ct)
    {
        var cruces = new List<(ReportLookup, ReportSourceDescriptor?)>(spec.Lookups!.Count);
        foreach (var l in spec.Lookups!)
        {
            cruces.Add((l, string.IsNullOrWhiteSpace(l.SourceKey) ? null : await _catalog.GetSourceAsync(l.SourceKey, ct)));
        }

        var plan = ReportLookupJoin.Planear(principal, cruces);
        var core = spec with { Lookups = null };
        ValidateAgainstCatalog(core, plan.Descriptor);
        core = await ResolverRelativasAsync(core, plan.Descriptor, effectiveCtx, ct);

        var filtrosPrincipal = core.Filters.Where(f => !plan.EsAlias(f.FieldKey)).ToList();
        var filtrosAlias = core.Filters.Where(f => plan.EsAlias(f.FieldKey)).ToList();

        // Campos de la fuente principal que hacen falta para agrupar/medir/ordenar/proyectar y para cruzar.
        var necesarios = new List<string>();
        void Add(string? k)
        {
            if (!string.IsNullOrWhiteSpace(k) && principal.FindField(k) is { } f
                && !necesarios.Contains(f.Key, StringComparer.OrdinalIgnoreCase))
            {
                necesarios.Add(f.Key);
            }
        }

        if (!core.IsAggregated && core.Fields.Count == 0)
        {
            foreach (var f in principal.Fields) { Add(f.Key); }
        }

        foreach (var k in core.Fields) { Add(k); }
        foreach (var k in core.GroupBy) { Add(k); }
        foreach (var a in core.Aggregates) { Add(a.FieldKey); }
        foreach (var s in core.Sort) { Add(s.FieldKey); }
        foreach (var c in plan.Cruces) { Add(c.CampoPrincipal); }

        var datosPrincipal = await DispatchAsync(principal, new ReportQuerySpec
        {
            SourceKey = principal.Key,
            Fields = necesarios,
            Filters = filtrosPrincipal,
            Inputs = core.Inputs
        }, effectiveCtx, tenantId, ct);

        var datosCruces = new List<ReportDataSet>(plan.Cruces.Count);
        foreach (var c in plan.Cruces)
        {
            datosCruces.Add(await DispatchAsync(c.Fuente, ReportLookupJoin.ConsultaDelCruce(c), effectiveCtx, tenantId, ct));
        }

        var filas = ReportLookupJoin.Unir(plan, datosPrincipal, datosCruces);
        var resto = core with { Filters = filtrosAlias };

        if (resto.GroupPeriod is ReportDatePeriod period && resto.GroupBy.Count == 1)
        {
            var tabular = Sources.InMemoryReportEngine.Run(plan.Descriptor, filas, ReportPeriodGrouping.TabularFor(resto));
            return ReportPeriodGrouping.Aggregate(tabular, resto, plan.Descriptor.FindField(resto.GroupBy[0])!, period, effectiveCtx.TenantZone);
        }

        return Sources.InMemoryReportEngine.Run(plan.Descriptor, filas, resto);
    }

    /// <summary>
    /// Fechas relativas ("hoy", "hoy-7") en los filtros de campos fecha: se resuelven aqui, en cada consulta, con el dia
    /// de la zona del tenant (la del contexto o, si no viene, la del tenant activo; UTC en ultimo caso).
    /// </summary>
    private async Task<ReportQuerySpec> ResolverRelativasAsync(
        ReportQuerySpec spec, ReportSourceDescriptor descriptor, ReportContext ctx, CancellationToken ct)
    {
        if (!ReportFechasRelativas.HayRelativas(spec.Filters))
        {
            return spec;
        }

        var zona = ctx.TenantZone ?? (_zona is null ? null : await _zona.ObtenerAsync(ct));
        var hoy = FechaRelativa.Hoy(_clock.GetUtcNow(), zona);
        return spec with { Filters = ReportFechasRelativas.Resolver(spec.Filters, descriptor, hoy, zona) };
    }

    private async Task<ReportDataSet> DispatchAsync(
        ReportSourceDescriptor descriptor, ReportQuerySpec spec, ReportContext effectiveCtx, Guid tenantId, CancellationToken ct)
    {
        if (descriptor.Kind == ReportSourceKind.Container)
        {
            return await _containers.QueryAsync(descriptor, spec, effectiveCtx, ct);
        }

        // Fuente de MODULO de formulario (ADR-0068): clave "form:{code}". Tenant-safe via filtro global.
        if (Sources.FormResponseReportReader.Handles(descriptor.Key))
        {
            return await _forms.QueryAsync(descriptor, spec, effectiveCtx, ct);
        }

        if (descriptor.Kind == ReportSourceKind.External)
        {
            // Fuente externa gobernada (ADR-0064): el reader re-verifica la concesion del tenant, descifra
            // en memoria y ejecuta el dataset curado de solo lectura. El alcance viaja por contexto de
            // confianza; los campos externos son CanFilter=false (no hay filtros libres de COLUMNA), pero un
            // panel SI puede re-consultar cambiando los PARAMETROS del dataset via spec.Inputs (ADR-0066):
            // el binder enlaza solo parametros declarados y tipados (misma proteccion anti-inyeccion).
            var externalId = ExternalReportReader.ParseId(descriptor.Key)
                ?? throw new ReportValidationException($"Clave externa invalida: '{descriptor.Key}'.");
            var runCtx = new ExternalRunContext(tenantId, effectiveCtx.UserId);
            return await _external.QueryAsync(externalId, runCtx, spec.Inputs, ct);
        }

        var source = _nativeSources.FirstOrDefault(s =>
            string.Equals(s.Describe().Key, descriptor.Key, StringComparison.OrdinalIgnoreCase))
            ?? throw new ReportValidationException($"No hay proveedor para la fuente nativa '{descriptor.Key}'.");

        return await source.QueryAsync(spec, effectiveCtx, ct);
    }

    /// <summary>
    /// Limite de seguridad: rechaza cualquier referencia a campos que no existan en la fuente o que no
    /// admitan la operacion pedida. Corre ANTES de tocar la BD.
    /// </summary>
    private static void ValidateAgainstCatalog(ReportQuerySpec spec, ReportSourceDescriptor descriptor)
    {
        ReportField Require(string key)
        {
            return descriptor.FindField(key)
                ?? throw new ReportValidationException(
                    $"El campo '{key}' no existe en la fuente '{descriptor.DisplayName}' (no es reportable).");
        }

        foreach (var key in spec.Fields)
        {
            Require(key);
        }

        foreach (var f in spec.Filters)
        {
            var field = Require(f.FieldKey);
            if (!field.CanFilter)
            {
                throw new ReportValidationException($"El campo '{field.DisplayName}' no admite filtro.");
            }

            if (f.Operator is ReportFilterOperator.IsNull or ReportFilterOperator.IsNotNull
                && descriptor.Kind is ReportSourceKind.Native or ReportSourceKind.External
                && !Sources.FormResponseReportReader.Handles(descriptor.Key))
            {
                throw new ReportValidationException(
                    $"El filtro 'vacio / con valor' sobre '{field.DisplayName}' solo aplica a contenedores y formularios.");
            }
        }

        foreach (var key in spec.GroupBy)
        {
            var field = Require(key);
            if (!field.CanGroup)
            {
                throw new ReportValidationException($"El campo '{field.DisplayName}' no admite agrupacion.");
            }
        }

        // Sin agrupacion el periodo no aplica (p.ej. el detalle tabular que pide un widget): se ignora.
        if (spec.GroupPeriod is not null && spec.GroupBy.Count > 0)
        {
            if (spec.GroupBy.Count != 1)
            {
                throw new ReportValidationException("Agrupar por periodo necesita exactamente un campo de agrupacion (la fecha).");
            }
            var dateField = Require(spec.GroupBy[0]);
            if (dateField.Type != ReportFieldType.Date)
            {
                throw new ReportValidationException(
                    $"El campo '{dateField.DisplayName}' no es una fecha: el periodo solo aplica a campos de tipo fecha.");
            }
            if (descriptor.Kind == ReportSourceKind.External)
            {
                throw new ReportValidationException("Las fuentes externas no admiten agrupar por periodo.");
            }
        }

        foreach (var agg in spec.Aggregates)
        {
            if (agg.Function == ReportAggregateFunction.Count)
            {
                // Count no exige un campo numerico; si referencia uno, basta que exista.
                if (!string.IsNullOrWhiteSpace(agg.FieldKey))
                {
                    Require(agg.FieldKey);
                }

                continue;
            }

            var field = Require(agg.FieldKey);
            if (!field.CanAggregate)
            {
                throw new ReportValidationException(
                    $"El campo '{field.DisplayName}' no es numerico: no admite {agg.Function}.");
            }
        }

        foreach (var s in spec.Sort)
        {
            // El orden puede referirse a un campo de la fuente o a una columna de salida agregada.
            if (descriptor.FindField(s.FieldKey) is not null)
            {
                continue;
            }

            var isAggOutput = s.FieldKey.Equals("Count", StringComparison.OrdinalIgnoreCase)
                || spec.Aggregates.Any(a => $"{a.Function}_{a.FieldKey}".Equals(s.FieldKey, StringComparison.OrdinalIgnoreCase));
            if (!isAggOutput)
            {
                throw new ReportValidationException($"No se puede ordenar por '{s.FieldKey}': no es un campo ni una salida del reporte.");
            }
        }
    }
}
