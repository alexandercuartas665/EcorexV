using Ecorex.Application.Actividades;
using Ecorex.Application.Common;
using Ecorex.Application.Organization;
using Ecorex.Application.Requerimientos;
using Ecorex.Application.Tenancy;
using Ecorex.Application.Workflows;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Integration.Tests;

/// <summary>
/// Portal de cotizacion (ADR-0218): cuando el proveedor responde, la tarjeta pasa a la columna configurada. Solo
/// avanza dentro de su tablero, y la respuesta del proveedor se guarda siempre, se mueva o no la tarjeta.
/// </summary>
public abstract class RfqPortalMueveTarjetaTestsBase
{
    private const string Enviada = "En cotizacion";
    private const string Respondida = "Respuesta recibida";
    private const string EnRevision = "En revision";
    private const string Cierre = "Cotizacion registrada";

    private readonly TenantIsolationDbFixture _fixture;

    protected RfqPortalMueveTarjetaTestsBase(TenantIsolationDbFixture fixture) => _fixture = fixture;

    [Theory]
    [InlineData(Enviada, Respondida, Respondida)]       // lo normal: avanza
    [InlineData(Enviada, null, Enviada)]                // sin configurar: como siempre, no se mueve
    [InlineData(EnRevision, Respondida, EnRevision)]    // Compras ya iba mas adelante: no retrocede
    [InlineData(Cierre, Respondida, Cierre)]            // ya cerrada: no se reabre
    [InlineData(Enviada, Cierre, Enviada)]              // una columna de cierre no es destino valido
    [InlineData(Enviada, "OTRO TABLERO", Enviada)]      // columna de otro tablero: no salta
    public async Task AlResponder_LaTarjetaSoloAvanzaDentroDeSuTablero(string inicial, string? configurada, string esperada)
    {
        var seed = await SeedAsync(inicial, configurada);

        Assert.True((await EnviarAsync(seed)).Ok);

        await using var ctx = _fixture.CreateContext(seed.TenantId);
        var tarjeta = await ctx.TaskItems.AsNoTracking().SingleAsync(t => t.Id == seed.TaskId);
        Assert.Equal(seed.Columnas[esperada], tarjeta.ColumnId);
        Assert.Equal(inicial == esperada ? null : seed.Columnas[inicial], tarjeta.PreviousColumnId);   // "viene de" del lector movil
        Assert.Equal(RfqEstado.Respondida, (await ctx.RequerimientoRfqs.AsNoTracking().SingleAsync()).Estado);
        Assert.Equal(1, await ctx.RequerimientoCotizaciones.CountAsync());
        Assert.Equal(inicial == esperada ? 0 : 1, await MovimientosAsync(ctx, seed.TaskId));
    }

    [Fact]
    public async Task SiElProveedorCorrige_NoRepiteElMovimiento()
    {
        var seed = await SeedAsync(Enviada, Respondida);
        Assert.True((await EnviarAsync(seed)).Ok);
        Assert.True((await EnviarAsync(seed)).Ok);

        await using var ctx = _fixture.CreateContext(seed.TenantId);
        Assert.Equal(seed.Columnas[Respondida], (await ctx.TaskItems.AsNoTracking().SingleAsync(t => t.Id == seed.TaskId)).ColumnId);
        Assert.Equal(1, await MovimientosAsync(ctx, seed.TaskId));
    }

    [Fact]
    public async Task GuardarElMapeo_ConservaLaColumna_YLaListaNoOfreceCierres()
    {
        var seed = await SeedAsync(Enviada, Respondida);
        await using var ctx = _fixture.CreateContext(seed.TenantId);
        var config = Config(ctx, new TestTenantContext(seed.TenantId));
        await config.SetRfqFormMapAsync(await config.GetRfqFormMapAsync());
        Assert.Equal(seed.Columnas[Respondida], (await config.GetRfqFormMapAsync()).ColumnaRespondidaId);

        var ids = (await config.ListColumnasTableroAsync()).Select(c => c.Id).ToList();
        Assert.Contains(seed.Columnas[Respondida], ids);
        Assert.DoesNotContain(seed.Columnas[Cierre], ids);
    }

    // ---- Helpers ----

    private static Task<int> MovimientosAsync(IApplicationDbContext ctx, Guid taskId)
        => ctx.TaskItemActivities.CountAsync(a => a.TaskItemId == taskId && a.Text.Contains("el proveedor respondio"));

    private static RequerimientoConfigService Config(IApplicationDbContext ctx, ITenantContext tenant)
        => new(ctx, tenant, new ActividadCatalogoService(ctx, tenant), new Ecorex.Application.Forms.FormDefinitionService(
            ctx, tenant, new Ecorex.Application.MenuConfig.MenuConfigService(ctx, tenant), new SequenceService(ctx, tenant)));

    private async Task<RfqPortalResultado> EnviarAsync(SeedData seed)
    {
        await using var ctx = _fixture.CreateContext(seed.TenantId);
        var tenant = new TestTenantContext(seed.TenantId);
        var seq = new SequenceService(ctx, tenant);
        var engine = new WorkflowEngine(ctx, tenant, new NoOpWorkflowRuleHook(), new NoOpTaskBroadcaster());
        var tasks = new TaskItemService(ctx, tenant, seq, engine, new NoOpEmailSender(), new NodeAssigneeResolver(ctx));
        var config = Config(ctx, tenant);
        var req = new RequerimientoService(ctx, tenant, tasks, config, null!, seq);
        // El envio de la respuesta no arma enlaces.
        var portal = new RfqPortalService(ctx, null!, req, config, new NoOpTaskBroadcaster());
        var cond = new RfqCondiciones(RfqPortal.FletePorProducto, RfqPortal.EntregaPlanta, true, null, "contado", null, null, 15, null);
        var linea = new RfqPortalRespuestaLinea(seed.LineaId, RfqPortal.DispCompleto, null, 12500m, 19m,
            DateTimeOffset.UtcNow.AddDays(5), RfqPortal.EntregaPlanta, 0m, null, null);
        return await portal.EnviarAsync(seed.Token, new RfqPortalEnvio(new[] { linea }, cond));
    }

    private async Task<SeedData> SeedAsync(string columnaInicial, string? columnaConfigurada)
    {
        var tenantId = Guid.CreateVersion7();
        await using (var ctx = _fixture.CreateContext(tenantId: null))
        {
            ctx.Tenants.Add(new Tenant { Id = tenantId, Name = "Portal RFQ" });
            await ctx.SaveChangesAsync();
        }
        await using (var ctx = _fixture.CreateContext(tenantId))
        {
            var columnas = new Dictionary<string, Guid>();
            TaskBoard Tablero(string nombre, params string[] cols)
            {
                var b = new TaskBoard { TenantId = tenantId, Name = nombre, Kind = TaskBoardKind.Activities, Code = "T-" + Guid.NewGuid().ToString("N")[..8] };
                ctx.TaskBoards.Add(b);
                for (var i = 0; i < cols.Length; i++)
                {
                    var c = new TaskBoardColumn { TenantId = tenantId, BoardId = b.Id, Name = cols[i], SortOrder = i, IsDone = cols[i] == Cierre };
                    ctx.TaskBoardColumns.Add(c);
                    columnas[cols[i]] = c.Id;
                }
                return b;
            }
            var tablero = Tablero("Cotizaciones", Enviada, Respondida, EnRevision, Cierre);
            Tablero("Otro", "Primera", "OTRO TABLERO");

            var proveedor = new Tercero { TenantId = tenantId, Nombre = "Aceros Uno", Tipo = TerceroTipo.Empresa, Perfiles = TerceroPerfil.Proveedor };
            ctx.Terceros.Add(proveedor);
            var item = new Item { TenantId = tenantId, Sku = "TUB-14", Name = "Tubo 1/4" };
            ctx.Items.Add(item);
            var categoria = new ActividadCategoria { TenantId = tenantId, Codigo = "CAT-R", Nombre = "Compras" };
            ctx.ActividadCategorias.Add(categoria);
            var proceso = new ActividadSubcategoria { TenantId = tenantId, CategoriaId = categoria.Id, Codigo = "CAT-R-01", Nombre = "Cotizacion" };
            ctx.ActividadSubcategorias.Add(proceso);
            await ctx.SaveChangesAsync();

            var tenant = new TestTenantContext(tenantId);
            var engine = new WorkflowEngine(ctx, tenant, new NoOpWorkflowRuleHook(), new NoOpTaskBroadcaster());
            var tarea = await new TaskItemService(ctx, tenant, new SequenceService(ctx, tenant), engine, new NoOpEmailSender(), new NodeAssigneeResolver(ctx))
                .CreateAsync(new CreateTaskItemRequest("RFQ-0001", null, BoardId: tablero.Id, ColumnId: columnas[columnaInicial], SubcategoriaId: proceso.Id), Guid.Empty, "Compras");
            Assert.True(tarea.IsOk, tarea.Error);
            var taskId = tarea.Value!.Item.Id;

            var rfq = new RequerimientoRfq { TenantId = tenantId, Numero = "RFQ-0001", ProveedorId = proveedor.Id, TaskItemId = taskId, Estado = RfqEstado.Enviada };
            var linea = new RequerimientoRfqLinea
            {
                TenantId = tenantId,
                RfqId = rfq.Id,
                ItemId = item.Id,
                ClaveProducto = item.Id.ToString(),
                Descripcion = "Tubo 1/4",
                Cantidad = 3,
                UnidadMedida = "Und",
            };
            rfq.Lineas.Add(linea);
            ctx.RequerimientoRfqs.Add(rfq);
            var token = Guid.NewGuid().ToString("N");
            ctx.RequerimientoRfqTokens.Add(new RequerimientoRfqToken { TenantId = tenantId, Token = token, TaskItemId = taskId, ExpiresAt = DateTimeOffset.UtcNow.AddDays(5) });
            await ctx.SaveChangesAsync();

            if (columnaConfigurada is not null)
            {
                await Config(ctx, tenant).SetRfqFormMapAsync(new RfqFormMapDto(null, null, null, null, null, null, null,
                    ColumnaRespondidaId: columnas[columnaConfigurada]));
            }
            return new SeedData(tenantId, taskId, linea.Id, token, columnas);
        }
    }

    private sealed record SeedData(Guid TenantId, Guid TaskId, Guid LineaId, string Token, Dictionary<string, Guid> Columnas);

    private sealed class TestTenantContext(Guid? tenantId) : ITenantContext
    {
        public Guid? TenantId { get; } = tenantId;
        public Guid? UserId => null;
    }
}

/// <summary>Matriz dual, motor PostgreSQL.</summary>
public sealed class RfqPortalMueveTarjetaTests_Postgres(PostgresTenantIsolationFixture fixture)
    : RfqPortalMueveTarjetaTestsBase(fixture), IClassFixture<PostgresTenantIsolationFixture>;

/// <summary>Matriz dual, motor SQL Server.</summary>
public sealed class RfqPortalMueveTarjetaTests_SqlServer(SqlServerTenantIsolationFixture fixture)
    : RfqPortalMueveTarjetaTestsBase(fixture), IClassFixture<SqlServerTenantIsolationFixture>;
