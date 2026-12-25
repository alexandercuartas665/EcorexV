using Ecorex.Application.Analisis;
using Ecorex.Application.Common;
using Ecorex.Application.Reporting;
using Ecorex.Application.Reporting.Sources;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Ecorex.Infrastructure.Persistence;

namespace Ecorex.Integration.Tests;

/// <summary>
/// Widget de libro con CRUCE declarativo (lookup) en matriz dual PostgreSQL / SQL Server: "monto por estado"
/// igual al panel "Pipeline comercial" de AGRO. La etapa vive en la tarea (native:taskitem) y el monto en el
/// modulo COT (form:COT, tot_total); se cruza Numero con Referencia "T00016-1" (beforeDash) quedandose con la
/// revision mas reciente. Incluye el aislamiento: otro tenant no ve el monto ni las tareas.
/// </summary>
public abstract class AnalisisCruceFuentesTestsBase
{
    private readonly TenantIsolationDbFixture _fixture;

    protected AnalisisCruceFuentesTestsBase(TenantIsolationDbFixture fixture) => _fixture = fixture;

    /// <summary>El cruce del panel: Numero -> COT.Reference (beforeDash), latest por Reference, trae tot_total.</summary>
    private static readonly ReportLookup CruceCot = new()
    {
        SourceKey = "form:COT",
        MainKey = "Numero",
        Key = "Reference",
        KeyTransform = "beforeDash",
        ReduceBy = "Reference",
        ReduceKeep = "latest",
        Bring = new[] { new ReportLookupBring("tot_total", "MontoCotizacion") }
    };

    private static ReportQuerySpec MontoPorEtapa(params ReportFilter[] extra) => new()
    {
        SourceKey = TaskItemReportSource.SourceKey,
        Filters = new[] { ReportFilter.Eq("Board", "GESTION COMERCIAL") }.Concat(extra).ToList(),
        GroupBy = new[] { "Stage" },
        Aggregates = new[] { new ReportAggregate("MontoCotizacion", ReportAggregateFunction.Sum) },
        Sort = new[] { new ReportSort("Sum_MontoCotizacion", Descending: true) },
        Lookups = new[] { CruceCot }
    };

    [Fact]
    public async Task MontoPorEtapa_cruza_tareas_con_cotizaciones_como_el_panel()
    {
        var tenantId = await SeedAsync("Cruce COT");

        var ds = await QueryAsync(tenantId, MontoPorEtapa());

        var porEtapa = ds.Rows.ToDictionary(r => (string)r[0]!, r => Convert.ToDecimal(r[1]));
        // Seguimiento: T1 (revision mas reciente 150, no 100) + T4 sin cotizacion (no suma).
        Assert.Equal(150m, porEtapa["Seguimiento"]);
        // Cierre: T2 (300) + T3 (50). La tarea del otro tablero (999) queda fuera por el filtro.
        Assert.Equal(350m, porEtapa["Cierre"]);
        Assert.Equal(2, ds.Rows.Count);
        Assert.Equal("Cierre", ds.Rows[0][0]);   // orden por la medida, de mayor a menor
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Cruce_toma_la_ultima_version_aunque_llegue_en_otro_orden(bool viejaPrimero)
    {
        // ADR-0261: T4 tiene T4-1 (700) y T4-2 (40, creada despues). Se insertan en los dos ordenes.
        var tenantId = await SeedAsync("Cruce versiones " + viejaPrimero);
        var hoy = DateTimeOffset.UtcNow;
        var versiones = new[] { (Ref: "T4-1", Monto: 700, Creada: hoy.AddDays(-9)), (Ref: "T4-2", Monto: 40, Creada: hoy.AddDays(-2)) };
        foreach (var v in viejaPrimero ? versiones : versiones.Reverse())
        {
            await using var ctx = _fixture.CreateContext(tenantId);
            var cotId = ctx.FormDefinitions.Single(d => d.Code == "COT").Id;
            var r = new FormResponse
            {
                TenantId = tenantId,
                DefinitionId = cotId,
                Reference = v.Ref,
                Status = FormResponseStatus.Submitted,
                Data = "{\"tot_total\":{\"value\":\"" + v.Monto + "\",\"type\":\"number\"}}",
                SubmittedAt = hoy
            };
            ctx.FormResponses.Add(r);
            await ctx.SaveChangesAsync();
            r.CreatedAt = v.Creada; // el alta sella la fecha: se corrige despues
            await ctx.SaveChangesAsync();
        }

        var ds = await QueryAsync(tenantId, MontoPorEtapa());

        var porEtapa = ds.Rows.ToDictionary(r => (string)r[0]!, r => Convert.ToDecimal(r[1]));
        Assert.Equal(190m, porEtapa["Seguimiento"]); // T1 150 + T4 40 (no 700)

        // El lector entrega las respuestas en orden de creacion.
        var filas = await QueryAsync(tenantId, new ReportQuerySpec { SourceKey = "form:COT", Fields = new[] { "Reference" } });
        Assert.Equal(new[] { "T4-1", "T4-2" }, filas.Rows.Take(2).Select(f => (string)f[0]!));
    }

    [Fact]
    public async Task Widget_de_libro_con_cruce_pinta_barras_y_kpi_y_filtra_por_alias()
    {
        var tenantId = await SeedAsync("Cruce widget");

        await RunWithRunnerAsync(tenantId, async runner =>
        {
            var barras = await runner.RunAsync(Widget(AnalisisTipoWidget.BarrasHorizontales, MontoPorEtapa()), new ReportContext(tenantId));
            Assert.True(barras.Ok, barras.Error);
            var items = Assert.IsType<CategoriasShape>(barras.Forma).Items.ToDictionary(i => i.Etiqueta, i => i.Valor);
            Assert.Equal(350m, items["Cierre"]);
            Assert.Equal(150m, items["Seguimiento"]);

            // KPI sin agrupar: suma total del monto cruzado (150 + 300 + 50).
            var kpi = await runner.RunAsync(Widget(AnalisisTipoWidget.Kpi, MontoPorEtapa() with { GroupBy = Array.Empty<string>(), Sort = Array.Empty<ReportSort>() }),
                new ReportContext(tenantId));
            Assert.True(kpi.Ok, kpi.Error);
            Assert.Equal(500m, Assert.IsType<EscalarShape>(kpi.Forma).Valor);

            // Filtro sobre el alias (se aplica despues del cruce): solo montos >= 200.
            var filtrado = await runner.RunAsync(Widget(AnalisisTipoWidget.Barras,
                MontoPorEtapa(new ReportFilter("MontoCotizacion", ReportFilterOperator.GreaterThanOrEqual, new[] { "200" }))), new ReportContext(tenantId));
            Assert.True(filtrado.Ok, filtrado.Error);
            var solo = Assert.Single(Assert.IsType<CategoriasShape>(filtrado.Forma).Items);
            Assert.Equal("Cierre", solo.Etiqueta);
            Assert.Equal(300m, solo.Valor);
        });
    }

    [Fact]
    public async Task Cruce_invalido_da_error_legible_y_el_spec_viaja_en_json()
    {
        var tenantId = await SeedAsync("Cruce invalido");

        var malo = MontoPorEtapa() with { Lookups = new[] { CruceCot with { Key = "NoExiste" } } };
        var ex = await Assert.ThrowsAsync<ReportValidationException>(() => QueryAsync(tenantId, malo));
        Assert.Contains("NoExiste", ex.Message);

        // El spec con cruce sobrevive la ida y vuelta del JSON del widget (lo que se guarda en la BD).
        var vuelta = AnalisisJson.DeserializeSpec(AnalisisJson.Serialize(MontoPorEtapa()));
        Assert.NotNull(vuelta);
        var cruce = Assert.Single(vuelta!.Lookups!);
        Assert.Equal("beforeDash", cruce.KeyTransform);
        Assert.Equal("MontoCotizacion", Assert.Single(cruce.Bring).Alias);
        // Sin cruces el JSON no cambia (no aparece "lookups"): los widgets viejos quedan identicos.
        Assert.DoesNotContain("lookups", AnalisisJson.Serialize(MontoPorEtapa() with { Lookups = null }));
    }

    [Fact]
    public async Task Cruce_no_ve_datos_de_otro_tenant()
    {
        var a = await SeedAsync("Cruce A");
        var b = await SeedTenantRowAsync("Cruce B");

        // El modulo COT es del tenant A: desde B el catalogo no lo ve, asi que el cruce se rechaza (no lee datos de A).
        var ex = await Assert.ThrowsAsync<ReportValidationException>(() => QueryAsync(b, MontoPorEtapa()));
        Assert.Contains("form:COT", ex.Message);

        var deA = await QueryAsync(a, MontoPorEtapa());
        Assert.Equal(2, deA.Rows.Count);
    }

    // ---- Helpers ----

    private static AnalisisWidgetDto Widget(AnalisisTipoWidget tipo, ReportQuerySpec spec) =>
        new(Guid.NewGuid(), Guid.NewGuid(), tipo, "Monto por estado", AnalisisJson.Serialize(spec), null, null, 0, 2, 1);

    private Task<ReportDataSet> QueryAsync(Guid tenantId, ReportQuerySpec spec) =>
        RunAsync(tenantId, ds => ds.QueryAsync(spec, new ReportContext(tenantId)));

    private async Task<T> RunAsync<T>(Guid tenantId, Func<IReportDataSource, Task<T>> action)
    {
        var (data, _) = Build(tenantId, out var ctx);
        await using (ctx)
        {
            return await action(data);
        }
    }

    private async Task RunWithRunnerAsync(Guid tenantId, Func<IAnalisisWidgetRunner, Task> action)
    {
        var (data, catalog) = Build(tenantId, out var ctx);
        await using (ctx)
        {
            var registry = new IndicadorCuradoRegistry(Array.Empty<IIndicadorCurado>());
            await action(new AnalisisWidgetRunner(data, registry, catalog));
        }
    }

    private (ReportDataSource Data, ReportCatalog Catalog) Build(Guid tenantId, out EcorexDbContext ctx)
    {
        ctx = _fixture.CreateContext(tenantId);
        var factory = new ApplicationDbContextFactory(() => _fixture.CreateContext(tenantId));
        var tenantCtx = new TestTenantContext(tenantId);
        var native = new IReportableSource[] { new TaskItemReportSource(ctx, factory) };
        var containers = new ContainerReportReader(ctx);
        var external = ExternalTestDoubles.Reader(ctx);
        var forms = new FormResponseReportReader(ctx);
        var catalog = new ReportCatalog(native, containers, external, forms, tenantCtx, ctx);
        return (new ReportDataSource(catalog, native, containers, external, forms, tenantCtx), catalog);
    }

    private async Task<Guid> SeedTenantRowAsync(string name)
    {
        var tenantId = Guid.CreateVersion7();
        await using var ctx = _fixture.CreateContext(tenantId: null);
        ctx.Tenants.Add(new Tenant { Id = tenantId, Name = name });
        await ctx.SaveChangesAsync();
        return tenantId;
    }

    /// <summary>
    /// Tablero GESTION COMERCIAL (Seguimiento / Cierre) + otro tablero; tareas T1..T5 y el modulo COT con
    /// respuestas: T1 dos revisiones (100 y luego 150), T2 300, T3 50, T5 (otro tablero) 999; T4 sin cotizacion.
    /// </summary>
    private async Task<Guid> SeedAsync(string name)
    {
        var tenantId = await SeedTenantRowAsync(name);
        var now = DateTimeOffset.UtcNow;
        await using var ctx = _fixture.CreateContext(tenantId);

        var comercial = new TaskBoard { TenantId = tenantId, Name = "GESTION COMERCIAL", Kind = TaskBoardKind.Activities };
        var otro = new TaskBoard { TenantId = tenantId, Name = "ORDENES DE TRABAJO", Kind = TaskBoardKind.Activities };
        ctx.TaskBoards.AddRange(comercial, otro);
        var seguimiento = new TaskBoardColumn { TenantId = tenantId, BoardId = comercial.Id, Name = "Seguimiento", SortOrder = 0 };
        var cierre = new TaskBoardColumn { TenantId = tenantId, BoardId = comercial.Id, Name = "Cierre", SortOrder = 1, IsDone = true };
        var recibido = new TaskBoardColumn { TenantId = tenantId, BoardId = otro.Id, Name = "Recibido", SortOrder = 0 };
        ctx.TaskBoardColumns.AddRange(seguimiento, cierre, recibido);

        TaskItem Tarea(string numero, TaskBoard b, TaskBoardColumn c) => new()
        {
            Id = Guid.CreateVersion7(),
            TenantId = tenantId,
            Number = numero,
            Title = numero,
            Status = TaskItemStatus.Active,
            Priority = TaskPriority.Medium,
            BoardId = b.Id,
            ColumnId = c.Id,
            ColumnEnteredAt = now.AddDays(-1)
        };

        ctx.TaskItems.AddRange(
            Tarea("T1", comercial, seguimiento),
            Tarea("T2", comercial, cierre),
            Tarea("T3", comercial, cierre),
            Tarea("T4", comercial, seguimiento),
            Tarea("T5", otro, recibido));

        var cot = new FormDefinition { TenantId = tenantId, Code = "COT", Title = "Cotizacion", Status = FormStatus.Active, IsModule = true };
        ctx.FormDefinitions.Add(cot);
        ctx.FormQuestions.AddRange(
            new FormQuestion { TenantId = tenantId, DefinitionId = cot.Id, FieldCode = "tot_total", Label = "Total", ControlType = FormControlType.Number, SortOrder = 0 },
            new FormQuestion { TenantId = tenantId, DefinitionId = cot.Id, FieldCode = "cliente_nombre", Label = "Cliente", ControlType = FormControlType.Text, SortOrder = 1 });

        FormResponse Cot(string referencia, decimal total, int horasAtras) => new()
        {
            TenantId = tenantId,
            DefinitionId = cot.Id,
            Reference = referencia,
            Status = FormResponseStatus.Submitted,
            Data = "{\"tot_total\":{\"value\":\"" + total.ToString(System.Globalization.CultureInfo.InvariantCulture)
                + "\",\"type\":\"number\"},\"cliente_nombre\":{\"value\":\"ACME\",\"type\":\"text\"}}",
            SubmittedAt = now.AddHours(-horasAtras)
        };

        ctx.FormResponses.AddRange(
            Cot("T1-1", 100m, 5),
            Cot("T1-1", 150m, 1),   // revision mas reciente de la misma referencia: gana
            Cot("T2-1", 300m, 3),
            Cot("T3-2", 50m, 2),
            Cot("T5-1", 999m, 2));

        await ctx.SaveChangesAsync();
        return tenantId;
    }

    private sealed class TestTenantContext(Guid? tenantId, Guid? userId = null) : ITenantContext
    {
        public Guid? TenantId { get; } = tenantId;
        public Guid? UserId { get; } = userId;
    }
}

/// <summary>Matriz dual, motor PostgreSQL.</summary>
public sealed class AnalisisCruceFuentesTests_Postgres
    : AnalisisCruceFuentesTestsBase, IClassFixture<PostgresTenantIsolationFixture>
{
    public AnalisisCruceFuentesTests_Postgres(PostgresTenantIsolationFixture fixture) : base(fixture)
    {
    }
}

/// <summary>Matriz dual, motor SQL Server.</summary>
public sealed class AnalisisCruceFuentesTests_SqlServer
    : AnalisisCruceFuentesTestsBase, IClassFixture<SqlServerTenantIsolationFixture>
{
    public AnalisisCruceFuentesTests_SqlServer(SqlServerTenantIsolationFixture fixture) : base(fixture)
    {
    }
}
