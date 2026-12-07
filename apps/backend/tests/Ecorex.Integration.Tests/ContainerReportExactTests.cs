using Ecorex.Application.Common;
using Ecorex.Application.Reporting;
using Ecorex.Application.Reporting.Sources;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;

namespace Ecorex.Integration.Tests;

/// <summary>
/// Contenedores con resultados EXACTOS sobre todas las filas (adenda ADR-0194, v0.16.451), en matriz dual:
/// - los agregados (conteo, suma, por grupo, total y por periodo) se calculan en la BD y NO dependen del tope de los
///   listados (aqui el tope se baja a 5 filas para demostrarlo con pocos datos);
/// - todos los operadores (en, distinto, rangos de numero y fecha, entre, vacio) filtran en la BD y los valores mal
///   formados quedan fuera sin romper la consulta;
/// - un filtro de fecha relativo ("&gt;= hoy") se resuelve con el reloj y la zona del tenant en cada consulta;
/// - aislamiento: otro tenant no ve el contenedor ni sus filas.
/// </summary>
public abstract class ContainerReportExactTestsBase
{
    private const int Cap = 5;
    private readonly TenantIsolationDbFixture _fixture;

    protected ContainerReportExactTestsBase(TenantIsolationDbFixture fixture) => _fixture = fixture;

    // Estado, fecha de recepcion (formato del importador), valor (texto crudo)
    private static readonly (string? Estado, string? Fecha, string? Valor)[] Procesos =
    {
        ("Publicado", "2026-12-10T00:00:00.000", "100"),
        ("Publicado", "2026-12-07T00:00:00.000", "50.5"),
        ("Publicado", "2026-12-06T00:00:00.000", "10"),
        ("Publicado", "2026-11-30", "200"),
        ("Borrador", "2026-12-20T00:00:00.000", "1,500"),   // numero mal formado: no suma
        ("Borrador", "no es fecha", "7"),                  // fecha mal formada: fuera de rangos
        ("Cerrado", "2026-10-01T00:00:00.000", "30"),
        ("Cerrado", null, null),                           // sin celdas de fecha ni valor
        ("Adjudicado", "2026-12-07T15:30:00.000", "-5"),
        (null, "2026-12-08", "12")                         // sin estado
    };

    [Fact]
    public async Task Agregados_CuentanTodasLasFilas_AunqueSuperenElTopeDeListados()
    {
        var s = await SeedAsync("Exact Agg");

        // El listado si respeta el tope...
        var lista = await QueryAsync(s.TenantId, new ReportQuerySpec { SourceKey = s.Key, Fields = new[] { s.Estado } });
        Assert.Equal(Cap, lista.RowCount);

        // ...pero el total (KPI sin dimension) cuenta las 10 filas.
        var total = await QueryAsync(s.TenantId, new ReportQuerySpec
        {
            SourceKey = s.Key,
            Aggregates = new[] { new ReportAggregate(string.Empty, ReportAggregateFunction.Count) }
        });
        Assert.Equal(10L, Convert.ToInt64(total.Rows.Single()[0]));

        // Dona por estado: conteos exactos; la suma ignora el "1,500" mal formado.
        var porEstado = await QueryAsync(s.TenantId, new ReportQuerySpec
        {
            SourceKey = s.Key,
            GroupBy = new[] { s.Estado },
            Aggregates = new[]
            {
                new ReportAggregate(s.Estado, ReportAggregateFunction.Count),
                new ReportAggregate(s.Valor, ReportAggregateFunction.Sum),
                new ReportAggregate(s.Valor, ReportAggregateFunction.Max)
            }
        });
        var g = porEstado.Rows.ToDictionary(r => (string?)r[0] ?? "(sin)", r => r);
        Assert.Equal(4L, Convert.ToInt64(g["Publicado"][1]));
        Assert.Equal(360.5m, Convert.ToDecimal(g["Publicado"][2]));
        Assert.Equal(200m, Convert.ToDecimal(g["Publicado"][3]));
        Assert.Equal(2L, Convert.ToInt64(g["Borrador"][1]));
        Assert.Equal(7m, Convert.ToDecimal(g["Borrador"][2]));
        Assert.Equal(2L, Convert.ToInt64(g["Cerrado"][1]));
        Assert.Equal(1L, Convert.ToInt64(g["(sin)"][1]));
        Assert.Equal(10L, porEstado.Rows.Sum(r => Convert.ToInt64(r[1])));

        // Total de una suma sin dimension.
        var suma = await QueryAsync(s.TenantId, new ReportQuerySpec
        {
            SourceKey = s.Key,
            Aggregates = new[] { new ReportAggregate(s.Valor, ReportAggregateFunction.Sum) }
        });
        Assert.Equal(404.5m, Convert.ToDecimal(suma.Rows.Single()[0]));
    }

    [Fact]
    public async Task Operadores_SeAplicanEnLaBd_ConFechasYNumerosConvertidos()
    {
        var s = await SeedAsync("Exact Ops");

        Task<long> Count(params ReportFilter[] filters) => CountAsync(s, filters);

        Assert.Equal(6L, await Count(ReportFilter.In(s.Estado, "publicado", "Cerrado")));
        Assert.Equal(6L, await Count(new ReportFilter(s.Estado, ReportFilterOperator.NotEquals, new[] { "publicado" })));
        Assert.Equal(1L, await Count(new ReportFilter(s.Estado, ReportFilterOperator.IsNull, Array.Empty<string?>())));

        // Fecha por DIA: >= 2026-12-07 incluye el 07 con hora; la fecha mal formada y la vacia quedan fuera.
        Assert.Equal(5L, await Count(new ReportFilter(s.Fecha, ReportFilterOperator.GreaterThanOrEqual, new[] { "2026-12-07" })));
        Assert.Equal(3L, await Count(new ReportFilter(s.Fecha, ReportFilterOperator.LessThan, new[] { "2026-12-07" })));
        Assert.Equal(2L, await Count(new ReportFilter(s.Fecha, ReportFilterOperator.Equals, new[] { "2026-12-07" })));
        Assert.Equal(5L, await Count(ReportFilter.Between(s.Fecha, "2026-12-06", "2026-12-10")));
        Assert.Equal(3L, await Count(ReportFilter.In(s.Fecha, "2026-12-07", "2026-10-01")));

        // Numero: "1,500" no es numero; "-5" si.
        Assert.Equal(3L, await Count(new ReportFilter(s.Valor, ReportFilterOperator.GreaterThanOrEqual, new[] { "50" })));
        Assert.Equal(1L, await Count(new ReportFilter(s.Valor, ReportFilterOperator.LessThan, new[] { "0" })));
        Assert.Equal(5L, await Count(ReportFilter.Between(s.Valor, "10", "100")));
        Assert.Equal(2L, await Count(ReportFilter.In(s.Valor, "7", "12.0")));

        // Combinados (Activas del caso SECOP): Publicado Y fecha >= 2026-12-07.
        Assert.Equal(2L, await Count(
            ReportFilter.Eq(s.Estado, "Publicado"),
            new ReportFilter(s.Fecha, ReportFilterOperator.GreaterThanOrEqual, new[] { "2026-12-07" })));

        // Valor de filtro ilegible: la consulta queda vacia (no ignora el filtro).
        Assert.Equal(0L, await Count(new ReportFilter(s.Fecha, ReportFilterOperator.GreaterThan, new[] { "manana" })));
    }

    [Fact]
    public async Task Filtros_EnBd_DevuelvenLoMismoQueElMotorEnMemoria()
    {
        var s = await SeedAsync("Exact Parity");
        var filtros = new[]
        {
            ReportFilter.In(s.Estado, "publicado", "adjudicado"),
            new ReportFilter(s.Fecha, ReportFilterOperator.GreaterThanOrEqual, new[] { "2026-12-01" }),
            ReportFilter.Between(s.Fecha, "2026-11-01", "2026-12-06"),
            new ReportFilter(s.Valor, ReportFilterOperator.LessThanOrEqual, new[] { "50.5" })
        };

        // Todo el contenedor en memoria (sin tope) y el mismo filtro por el motor en memoria.
        var todo = await QueryAsync(s.TenantId, new ReportQuerySpec { SourceKey = s.Key, Fields = new[] { s.Estado, s.Fecha, s.Valor } }, cap: 1000);
        var descriptor = new ReportSourceDescriptor(s.Key, "Procesos", ReportSourceKind.Container, new[]
        {
            new ReportField(s.Estado, "Estado", ReportFieldType.Text, true, true, false),
            new ReportField(s.Fecha, "Fecha", ReportFieldType.Date, true, true, false),
            new ReportField(s.Valor, "Valor", ReportFieldType.Decimal, true, true, true)
        });

        foreach (var f in filtros)
        {
            var idx = f.FieldKey == s.Estado ? 0 : f.FieldKey == s.Fecha ? 1 : 2;
            var type = descriptor.Fields[idx].Type;
            var enMemoria = todo.Rows.Count(r => InMemoryReportEngine.Matches(r[idx], f, type));
            Assert.Equal((long)enMemoria, await CountAsync(s, f));
        }
    }

    [Fact]
    public async Task AgruparPorMes_EnBd_JuntaLosDiasExactos()
    {
        var s = await SeedAsync("Exact Period");

        var ds = await QueryAsync(s.TenantId, new ReportQuerySpec
        {
            SourceKey = s.Key,
            GroupBy = new[] { s.Fecha },
            GroupPeriod = ReportDatePeriod.Month,
            Aggregates = new[] { new ReportAggregate(s.Fecha, ReportAggregateFunction.Count), new ReportAggregate(s.Valor, ReportAggregateFunction.Sum) }
        });

        var meses = ds.Rows.Where(r => r[0] is not null).ToDictionary(r => (string)r[0]!, r => (Count: Convert.ToInt64(r[1]), Sum: r[2]));
        Assert.Equal(new[] { "2026-10", "2026-11", "2026-12" }, meses.Keys.ToArray());
        Assert.Equal(6L, meses["2026-12"].Count);
        Assert.Equal(167.5m, Convert.ToDecimal(meses["2026-12"].Sum)); // 100 + 50.5 + 10 - 5 + 12 ("1,500" no suma)
        Assert.Equal(2L, Convert.ToInt64(ds.Rows.Single(r => r[0] is null)[1])); // fecha mal formada + sin fecha
    }

    [Fact]
    public async Task FechaRelativa_MayorIgualHoy_CambiaSoloAlDiaSiguiente()
    {
        var s = await SeedAsync("Exact Relative");
        var activas = new ReportQuerySpec
        {
            SourceKey = s.Key,
            Filters = new[] { ReportFilter.Eq(s.Estado, "Publicado"), new ReportFilter(s.Fecha, ReportFilterOperator.GreaterThanOrEqual, new[] { "hoy" }) },
            Aggregates = new[] { new ReportAggregate(string.Empty, ReportAggregateFunction.Count) }
        };
        var bogota = TimeZoneInfo.FindSystemTimeZoneById(OperatingSystem.IsWindows() ? "SA Pacific Standard Time" : "America/Bogota");

        // 2026-12-08 03:00 UTC = 2026-12-07 22:00 en Bogota: "hoy" es el 07 -> 10 y 07.
        var el7 = await QueryAsync(s.TenantId, activas, clock: new FixedClock(new DateTimeOffset(2026, 12, 8, 3, 0, 0, TimeSpan.Zero)), zone: bogota);
        Assert.Equal(2L, Convert.ToInt64(el7.Rows.Single()[0]));

        // Al dia siguiente (08 en Bogota) el 07 ya vencio: solo queda el 10.
        var el8 = await QueryAsync(s.TenantId, activas, clock: new FixedClock(new DateTimeOffset(2026, 12, 8, 12, 0, 0, TimeSpan.Zero)), zone: bogota);
        Assert.Equal(1L, Convert.ToInt64(el8.Rows.Single()[0]));
    }

    [Fact]
    public async Task Widget_KpiActivas_ConMayorIgualHoy_YHojaRelativa()
    {
        var s = await SeedAsync("Exact Widget");
        var spec = new ReportQuerySpec
        {
            SourceKey = s.Key,
            Filters = new[] { ReportFilter.Eq(s.Estado, "Publicado"), new ReportFilter(s.Fecha, ReportFilterOperator.GreaterThanOrEqual, new[] { "hoy" }) },
            Aggregates = new[] { new ReportAggregate(string.Empty, ReportAggregateFunction.Count) }
        };
        var widget = new Ecorex.Application.Analisis.AnalisisWidgetDto(Guid.NewGuid(), Guid.NewGuid(), AnalisisTipoWidget.Kpi,
            "Activas", Ecorex.Application.Analisis.AnalisisJson.Serialize(spec), null, null, 0, 1, 1);
        var reloj = new FixedClock(new DateTimeOffset(2026, 12, 7, 17, 0, 0, TimeSpan.Zero)); // 07 en cualquier zona de America

        async Task<decimal?> KpiAsync(Ecorex.Application.Analisis.HojaFiltros? hoja)
        {
            await using var ctx = _fixture.CreateContext(s.TenantId);
            var tenantCtx = new TestTenantContext(s.TenantId);
            var native = new IReportableSource[] { new TaskItemReportSource(ctx) };
            var containers = new ContainerReportReader(ctx, Cap);
            var external = ExternalTestDoubles.Reader(ctx);
            var forms = new FormResponseReportReader(ctx);
            var catalog = new ReportCatalog(native, containers, external, forms, tenantCtx, ctx);
            var data = new ReportDataSource(catalog, native, containers, external, forms, tenantCtx, clock: reloj);
            var runner = new Ecorex.Application.Analisis.AnalisisWidgetRunner(
                data, new Ecorex.Application.Analisis.IndicadorCuradoRegistry(Array.Empty<Ecorex.Application.Analisis.IIndicadorCurado>()), catalog, reloj: reloj);
            var r = await runner.RunAsync(widget, new ReportContext(s.TenantId, TenantZone: TimeZoneInfo.Utc), hoja: hoja);
            Assert.Null(r.Error);
            return Assert.IsType<Ecorex.Application.Analisis.EscalarShape>(r.Forma).Valor;
        }

        Assert.Equal(2m, await KpiAsync(null));

        // Hoja "hasta ayer" (relativa): con el widget en >= hoy no queda nada.
        Assert.Equal(0m, await KpiAsync(new Ecorex.Application.Analisis.HojaFiltros { HastaRel = "hoy-1" }));
    }

    [Fact]
    public async Task OtroTenant_NoVeElContenedorNiSusFilas()
    {
        var a = await SeedAsync("Exact Tenant A");
        var b = await SeedAsync("Exact Tenant B");

        var spec = new ReportQuerySpec
        {
            SourceKey = a.Key,
            Aggregates = new[] { new ReportAggregate(string.Empty, ReportAggregateFunction.Count) }
        };
        await Assert.ThrowsAsync<ReportValidationException>(() => QueryAsync(b.TenantId, spec));

        // Aun leyendo directo con el lector (sin catalogo), el filtro global deja vacio el contenedor ajeno.
        await using var ctx = _fixture.CreateContext(b.TenantId);
        var descriptor = new ReportSourceDescriptor(a.Key, "x", ReportSourceKind.Container,
            new[] { new ReportField(a.Estado, "Estado", ReportFieldType.Text, true, true, false) });
        var ds = await new ContainerReportReader(ctx).QueryAsync(descriptor, spec, new ReportContext(b.TenantId));
        Assert.Equal(0L, Convert.ToInt64(ds.Rows.Single()[0]));
        var grouped = await new ContainerReportReader(ctx).QueryAsync(descriptor, spec with { GroupBy = new[] { a.Estado } }, new ReportContext(b.TenantId));
        Assert.Empty(grouped.Rows);
    }

    // ---- Helpers ----

    private async Task<long> CountAsync(Seed s, params ReportFilter[] filters)
    {
        var ds = await QueryAsync(s.TenantId, new ReportQuerySpec
        {
            SourceKey = s.Key,
            Filters = filters,
            Aggregates = new[] { new ReportAggregate(string.Empty, ReportAggregateFunction.Count) }
        });
        return Convert.ToInt64(ds.Rows.Single()[0]);
    }

    private async Task<ReportDataSet> QueryAsync(Guid tenantId, ReportQuerySpec spec, int cap = Cap, TimeProvider? clock = null, TimeZoneInfo? zone = null)
    {
        await using var ctx = _fixture.CreateContext(tenantId);
        var tenantCtx = new TestTenantContext(tenantId);
        var native = new IReportableSource[] { new TaskItemReportSource(ctx) };
        var containers = new ContainerReportReader(ctx, cap);
        var external = ExternalTestDoubles.Reader(ctx);
        var forms = new FormResponseReportReader(ctx);
        var catalog = new ReportCatalog(native, containers, external, forms, tenantCtx, ctx);
        var datasource = new ReportDataSource(catalog, native, containers, external, forms, tenantCtx, clock: clock);
        return await datasource.QueryAsync(spec, new ReportContext(tenantId, TenantZone: zone));
    }

    private async Task<Seed> SeedAsync(string tenantName)
    {
        var tenantId = Guid.CreateVersion7();
        await using (var ctx = _fixture.CreateContext(tenantId: null))
        {
            ctx.Tenants.Add(new Tenant { Id = tenantId, Name = tenantName });
            await ctx.SaveChangesAsync();
        }

        var modelId = Guid.CreateVersion7();
        var containerId = Guid.CreateVersion7();
        var estado = Guid.CreateVersion7();
        var fecha = Guid.CreateVersion7();
        var valor = Guid.CreateVersion7();

        await using (var ctx = _fixture.CreateContext(tenantId))
        {
            ctx.DataModels.Add(new DataModel { Id = modelId, TenantId = tenantId, Name = "SECOP " + tenantName });
            ctx.DataContainers.Add(new DataContainer { Id = containerId, TenantId = tenantId, ModelId = modelId, Name = "Procesos" });
            void Col(Guid id, string name, DataContainerColumnType type, int order) => ctx.DataContainerColumns.Add(new DataContainerColumn
            {
                Id = id,
                TenantId = tenantId,
                ContainerId = containerId,
                Name = name,
                Type = type,
                SortOrder = order
            });
            Col(estado, "Estado", DataContainerColumnType.Text, 0);
            Col(fecha, "Fecha recepcion", DataContainerColumnType.Date, 1);
            Col(valor, "Valor", DataContainerColumnType.Decimal, 2);

            foreach (var (e, f, v) in Procesos)
            {
                var rowId = Guid.CreateVersion7();
                ctx.DataContainerRows.Add(new DataContainerRow { Id = rowId, TenantId = tenantId, ContainerId = containerId });
                void Cell(Guid col, string? value)
                {
                    if (value is not null)
                    {
                        ctx.DataContainerCells.Add(new DataContainerCell { Id = Guid.CreateVersion7(), TenantId = tenantId, RowId = rowId, ColumnId = col, Value = value });
                    }
                }
                Cell(estado, e);
                Cell(fecha, f);
                Cell(valor, v);
            }

            await ctx.SaveChangesAsync();
        }

        return new Seed(tenantId, ContainerReportReader.KeyFor(containerId), estado.ToString(), fecha.ToString(), valor.ToString());
    }

    private sealed record Seed(Guid TenantId, string Key, string Estado, string Fecha, string Valor);

    private sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private sealed class TestTenantContext(Guid? tenantId) : ITenantContext
    {
        public Guid? TenantId { get; } = tenantId;
        public Guid? UserId { get; } = null;
    }
}

/// <summary>Matriz dual, motor PostgreSQL.</summary>
public sealed class ContainerReportExactTests_Postgres
    : ContainerReportExactTestsBase, IClassFixture<PostgresTenantIsolationFixture>
{
    public ContainerReportExactTests_Postgres(PostgresTenantIsolationFixture fixture) : base(fixture)
    {
    }
}

/// <summary>Matriz dual, motor SQL Server.</summary>
public sealed class ContainerReportExactTests_SqlServer
    : ContainerReportExactTestsBase, IClassFixture<SqlServerTenantIsolationFixture>
{
    public ContainerReportExactTests_SqlServer(SqlServerTenantIsolationFixture fixture) : base(fixture)
    {
    }
}
