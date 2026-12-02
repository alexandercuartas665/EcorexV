using Ecorex.Application.Automatizaciones.ConciliacionDian;
using Ecorex.Application.Common;
using Ecorex.Application.Organization;
using Ecorex.Application.Tenancy;
using Ecorex.Application.Workflows;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Ecorex.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Integration.Tests;

/// <summary>
/// "Crear tarea" de una factura del conciliador DIAN sobre el DbContext de LARGA VIDA de un circuito (caso SOLDARCO
/// 2026-12-02: la tarea se creaba pero la factura quedaba sin ligar por DbUpdateConcurrencyException y otro usuario
/// la volvia a crear). Matriz dual:
/// - Una entidad Modified y VIEJA heredada en el contexto no impide crear ni ligar, y el contexto queda sano
///   (el siguiente SaveChanges no falla).
/// - El vinculo factura->tarea se lee FRESCO: una segunda creacion de la misma factura se rechaza (anti-duplicado).
/// </summary>
public abstract class ConciliacionCrearTareaTestsBase
{
    private readonly TenantIsolationDbFixture _fixture;

    protected ConciliacionCrearTareaTestsBase(TenantIsolationDbFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task CrearTarea_ConEntidadViejaPendienteEnElCircuito_CreaLigaYDejaElContextoSano()
    {
        var seed = await SeedAsync("Conciliacion crear tarea");

        // Una tarea previa que el "circuito" tiene rastreada.
        Guid previaId;
        await using (var ctx = _fixture.CreateContext(seed.TenantId))
        {
            var created = await BuildTasks(ctx, seed).CreateAsync(
                new CreateTaskItemRequest("Tarea previa", ActivityTypeId: null, SubcategoriaId: seed.SubcategoriaId),
                seed.PlatformUserId, "Tester");
            Assert.True(created.IsOk, created.Error);
            previaId = created.Value!.Item.Id;
        }

        await using var circuito = _fixture.CreateContext(seed.TenantId);
        // El circuito la carga y la modifica SIN guardar...
        var previa = await circuito.TaskItems.SingleAsync(t => t.Id == previaId);
        previa.Title = "Cambio viejo del circuito";
        // ...mientras otra pantalla la guarda (sube la Version): la copia del circuito queda VIEJA.
        await using (var otra = _fixture.CreateContext(seed.TenantId))
        {
            var fila = await otra.TaskItems.SingleAsync(t => t.Id == previaId);
            fila.Title = "Cambio de otra pantalla";
            await otra.SaveChangesAsync();
        }

        var svc = BuildConciliacion(circuito, seed);
        var renglon = Renglon(Guid.CreateVersion7(), "FEVQ-1");
        var (ok, res) = await svc.CrearTareaAsync(renglon, Salida(seed), seed.TenantUserId, seed.PlatformUserId, "Tester");

        Assert.True(ok, res);
        Assert.StartsWith("T", res);

        // La factura quedo ligada a la tarea (lectura fresca).
        await using (var fresco = _fixture.CreateContext(seed.TenantId))
        {
            var cfg = BuildCfg(fresco, seed);
            Assert.Equal(res, await cfg.GetSolicitadaAsync(renglon.Id));
            Assert.NotNull(await cfg.ResolveTaskIdByNumberAsync(res));
            // El cambio viejo del circuito se descarto: gana lo que guardo la otra pantalla.
            var enBd = await fresco.TaskItems.AsNoTracking().SingleAsync(t => t.Id == previaId);
            Assert.Equal("Cambio de otra pantalla", enBd.Title);
        }

        // El circuito NO quedo envenenado: el siguiente SaveChanges no reintenta la entidad vieja.
        Assert.Empty(circuito.DescribirPendientes());
        await circuito.SaveChangesAsync();
    }

    [Fact]
    public async Task CrearTarea_FacturaYaLigadaDesdeOtraPantalla_NoDuplica()
    {
        var seed = await SeedAsync("Conciliacion anti-duplicado");
        var renglon = Renglon(Guid.CreateVersion7(), "FEVQ-2");

        string primera;
        await using (var pantallaA = _fixture.CreateContext(seed.TenantId))
        {
            var (ok, res) = await BuildConciliacion(pantallaA, seed)
                .CrearTareaAsync(renglon, Salida(seed), seed.TenantUserId, seed.PlatformUserId, "Usuario A");
            Assert.True(ok, res);
            primera = res;
        }

        // Otra pantalla, con la lista cargada ANTES de que existiera la tarea, intenta crearla de nuevo.
        await using (var pantallaB = _fixture.CreateContext(seed.TenantId))
        {
            var (ok, res) = await BuildConciliacion(pantallaB, seed)
                .CrearTareaAsync(renglon, Salida(seed), seed.TenantUserId, seed.PlatformUserId, "Usuario B");
            Assert.False(ok);
            Assert.Contains(primera, res);
        }

        await using (var fresco = _fixture.CreateContext(seed.TenantId))
        {
            var tareas = await fresco.TaskItems.AsNoTracking().CountAsync(t => t.SubcategoriaId == seed.SubcategoriaId);
            Assert.Equal(1, tareas);
            Assert.Equal(primera, await BuildCfg(fresco, seed).GetSolicitadaAsync(renglon.Id));
        }
    }

    // ---- Helpers ----

    private ConciliacionTareaService BuildConciliacion(EcorexDbContext ctx, SeedData seed)
        // Sin formulario (salida sin FormDefinitionId) ni CUFE: los servicios de formulario, campos y archivos no
        // se usan en este camino.
        => new(BuildTasks(ctx, seed), null!, BuildCfg(ctx, seed), null!, null!, ctx);

    private AutorizacionComprasConfigService BuildCfg(EcorexDbContext ctx, SeedData seed)
        => new(ctx, new TestTenantContext(seed.TenantId, seed.PlatformUserId), null!, null!, null!, null!,
            _fixture.CreateFactory(seed.TenantId));

    private static TaskItemService BuildTasks(EcorexDbContext ctx, SeedData seed)
    {
        var tenantCtx = new TestTenantContext(seed.TenantId, seed.PlatformUserId);
        var engine = new WorkflowEngine(ctx, tenantCtx, new NoOpWorkflowRuleHook(), new NoOpTaskBroadcaster());
        return new TaskItemService(ctx, tenantCtx, new SequenceService(ctx, tenantCtx), engine, new NoOpEmailSender(), new NodeAssigneeResolver(ctx));
    }

    private static SalidaFlujoDto Salida(SeedData seed)
        => new(Guid.CreateVersion7(), "Aprobar compra", seed.SubcategoriaId, "Aprobar compra", "Compras",
            FormDefinitionId: null, FormTitle: null, DireccionarEnabled: false, DireccionarMaps: Array.Empty<DireccionarMapDto>());

    private static ConciliacionDianRenglonDto Renglon(Guid id, string factura) => new(
        id, EstadoConciliacionDian.Conciliar, "01", new DateTimeOffset(2026, 12, 2, 0, 0, 0, TimeSpan.Zero),
        "PROVEEDOR SAS", "900111222", factura, "", "",
        0m, 0m, 0m, 0m, 0m, 0m, 0m, 100000m, "Credito",
        false, false, null, false, false, false, false, false, false,
        Cufe: "", MarkerColor: null, MarkerNote: null, AssignedTenantUserId: null, Rechazado: false,
        Origen: OrigenRenglonConciliacionDian.Dian, Presencia: PresenciaConciliacionDian.SoloDian);

    private async Task<SeedData> SeedAsync(string name)
    {
        var tenantId = Guid.CreateVersion7();
        await using (var ctx = _fixture.CreateContext(tenantId: null))
        {
            ctx.Tenants.Add(new Tenant { Id = tenantId, Name = name, Status = TenantStatus.Active });
            await ctx.SaveChangesAsync();
        }

        await using (var ctx = _fixture.CreateContext(tenantId))
        {
            var platformUser = new PlatformUser
            {
                Email = $"user-{tenantId:N}@conciliacion.test",
                EmailVerified = true,
                Status = PlatformUserStatus.Active
            };
            ctx.PlatformUsers.Add(platformUser);
            var tenantUser = new TenantUser { TenantId = tenantId, PlatformUserId = platformUser.Id, Email = platformUser.Email };
            ctx.TenantUsers.Add(tenantUser);
            var board = new TaskBoard { TenantId = tenantId, Name = "Compras", Kind = TaskBoardKind.Activities };
            ctx.TaskBoards.Add(board);
            ctx.TaskBoardColumns.Add(new TaskBoardColumn { TenantId = tenantId, BoardId = board.Id, Name = "Por hacer", SortOrder = 0 });
            var categoria = new ActividadCategoria { TenantId = tenantId, Codigo = "CAT-6", Nombre = "Compras" };
            ctx.ActividadCategorias.Add(categoria);
            var sub = new ActividadSubcategoria
            {
                TenantId = tenantId,
                CategoriaId = categoria.Id,
                Codigo = "CAT-6-1",
                Nombre = "Aprobar compra",
                TaskBoardId = board.Id
            };
            ctx.ActividadSubcategorias.Add(sub);
            await ctx.SaveChangesAsync();
            return new SeedData(tenantId, tenantUser.Id, platformUser.Id, sub.Id);
        }
    }

    private sealed record SeedData(Guid TenantId, Guid TenantUserId, Guid PlatformUserId, Guid SubcategoriaId);

    private sealed class TestTenantContext(Guid? tenantId, Guid? userId = null) : ITenantContext
    {
        public Guid? TenantId => tenantId;
        public Guid? UserId => userId;
    }
}

/// <summary>Matriz dual, motor PostgreSQL.</summary>
public sealed class ConciliacionCrearTareaTests_Postgres : ConciliacionCrearTareaTestsBase, IClassFixture<PostgresTenantIsolationFixture>
{
    public ConciliacionCrearTareaTests_Postgres(PostgresTenantIsolationFixture fixture) : base(fixture) { }
}

/// <summary>Matriz dual, motor SQL Server.</summary>
public sealed class ConciliacionCrearTareaTests_SqlServer : ConciliacionCrearTareaTestsBase, IClassFixture<SqlServerTenantIsolationFixture>
{
    public ConciliacionCrearTareaTests_SqlServer(SqlServerTenantIsolationFixture fixture) : base(fixture) { }
}
