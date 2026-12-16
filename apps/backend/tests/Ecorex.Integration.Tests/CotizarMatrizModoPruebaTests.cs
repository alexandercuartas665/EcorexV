using System.Text.Json;
using Ecorex.Application.Actividades;
using Ecorex.Application.Common;
using Ecorex.Application.Organization;
using Ecorex.Application.Requerimientos;
using Ecorex.Application.Rules;
using Ecorex.Application.Rules.Verbs;
using Ecorex.Application.Tenancy;
using Ecorex.Application.Workflows;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Integration.Tests;

/// <summary>
/// Modo prueba de COTIZAR_SEGUN_MATRIZ (ADR-0221): con "proveedorPrueba" la solicitud de cotizacion se crea SOLO
/// para ese proveedor. Lo que se protege es que un modo prueba mal configurado nunca termine cotizando a los
/// proveedores reales de la matriz.
/// </summary>
public abstract class CotizarMatrizModoPruebaTestsBase
{
    private readonly TenantIsolationDbFixture _fixture;

    protected CotizarMatrizModoPruebaTestsBase(TenantIsolationDbFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task ConProveedorPrueba_CotizaSoloAEse_YSinElALosDeLaMatriz()
    {
        var seed = await SeedAsync("Cotizar prueba");
        var prueba = await RunAsync(seed, $"\"{seed.Prueba}\"");
        Assert.True(prueba.Success, prueba.Message);
        Assert.Contains("MODO PRUEBA", prueba.Message, StringComparison.Ordinal);
        Assert.Equal(new[] { seed.Prueba }, await ProveedoresConRfqAsync(seed));

        // Repetir no duplica: el proveedor de prueba ya tiene la RFQ abierta.
        Assert.True((await RunAsync(seed, $"\"{seed.Prueba}\"")).Success);
        Assert.Single(await ProveedoresConRfqAsync(seed));

        // Sin el parametro (o vacio) el comportamiento es el de siempre: los de la matriz.
        Assert.True((await RunAsync(seed, "\"\"")).Success);
        Assert.Equal(new[] { seed.Prueba, seed.Real1, seed.Real2 }.Order(), (await ProveedoresConRfqAsync(seed)).Order());
    }

    [Fact]
    public async Task ProveedorPruebaInvalido_NoCotizaANadie()
    {
        var seed = await SeedAsync("Cotizar invalido");
        var malos = new[] { "\"no-es-guid\"", $"\"{Guid.NewGuid()}\"", $"\"{seed.NoProveedor}\"", "true", "{}" };
        foreach (var malo in malos)
        {
            var r = await RunAsync(seed, malo);
            Assert.False(r.Success, $"{malo}: {r.Message}");
        }
        Assert.Empty(await ProveedoresConRfqAsync(seed));
    }

    // ---- Helpers ----

    private async Task<RuleVerbResult> RunAsync(SeedData seed, string proveedorPruebaJson)
    {
        await using var ctx = _fixture.CreateContext(seed.TenantId);
        var tenant = new TestTenantContext(seed.TenantId, seed.PlatformUserId);
        var seq = new SequenceService(ctx, tenant);
        var engine = new WorkflowEngine(ctx, tenant, new NoOpWorkflowRuleHook(), new NoOpTaskBroadcaster());
        var tasks = new TaskItemService(ctx, tenant, seq, engine, new NoOpEmailSender(), new NodeAssigneeResolver(ctx));
        // La matriz y la cotizacion no usan IA ni la lista de formularios: no hacen falta dobles.
        var config = new RequerimientoConfigService(ctx, tenant, new ActividadCatalogoService(ctx, tenant), new Ecorex.Application.Forms.FormDefinitionService(
            ctx, tenant, new Ecorex.Application.MenuConfig.MenuConfigService(ctx, tenant), seq));
        var req = new RequerimientoService(ctx, tenant, tasks, config, null!, seq);
        var verb = new CotizarSegunMatrizVerb(req, ctx, new WorkflowPostCommitQueue());
        using var doc = JsonDocument.Parse($$"""{"proveedorPrueba":{{proveedorPruebaJson}}}""");
        return await verb.ExecuteAsync(new RuleContext
        {
            TenantId = seed.TenantId,
            RuleId = Guid.NewGuid(),
            TriggerKind = default,
            TaskItemId = seed.SourceTaskId,
            ActorUserId = seed.PlatformUserId,
            Params = doc.RootElement.EnumerateObject().ToDictionary(p => p.Name, p => p.Value.Clone(), StringComparer.Ordinal),
        }, CancellationToken.None);
    }

    private async Task<List<Guid>> ProveedoresConRfqAsync(SeedData seed)
    {
        await using var ctx = _fixture.CreateContext(seed.TenantId);
        return await ctx.RequerimientoRfqs.AsNoTracking().Select(r => r.ProveedorId).ToListAsync();
    }

    private async Task<SeedData> SeedAsync(string name)
    {
        var tenantId = Guid.CreateVersion7();
        await using (var ctx = _fixture.CreateContext(tenantId: null))
        {
            ctx.Tenants.Add(new Tenant { Id = tenantId, Name = name });
            await ctx.SaveChangesAsync();
        }
        await using (var ctx = _fixture.CreateContext(tenantId))
        {
            var user = new PlatformUser { Email = $"compras-{tenantId:N}@rfq.test", EmailVerified = true, Status = PlatformUserStatus.Active };
            ctx.PlatformUsers.Add(user);
            ctx.TenantUsers.Add(new TenantUser { TenantId = tenantId, PlatformUserId = user.Id, Email = user.Email });

            Tercero Nuevo(string nombre, TerceroPerfil perfiles)
            {
                var t = new Tercero { TenantId = tenantId, Nombre = nombre, Tipo = TerceroTipo.Empresa, Perfiles = perfiles };
                ctx.Terceros.Add(t);
                return t;
            }
            var real1 = Nuevo("Aceros Real Uno", TerceroPerfil.Proveedor);
            var real2 = Nuevo("Aceros Real Dos", TerceroPerfil.Proveedor);
            var prueba = Nuevo("Proveedor de prueba", TerceroPerfil.Proveedor);
            var noProveedor = Nuevo("Solo cliente", TerceroPerfil.Cliente);

            var item = new Item { TenantId = tenantId, Sku = "TUB-14", Name = "Tubo 1/4" };
            ctx.Items.Add(item);
            foreach (var p in new[] { real1, real2 })
            {
                ctx.RequerimientoProveedorReglas.Add(new RequerimientoProveedorRegla
                {
                    TenantId = tenantId,
                    Dimension = RequerimientoDimension.Referencia,
                    ValorDimension = item.Id.ToString(),
                    ProveedorId = p.Id,
                });
            }
            var categoria = new ActividadCategoria { TenantId = tenantId, Codigo = "CAT-R", Nombre = "Compras" };
            ctx.ActividadCategorias.Add(categoria);
            var proceso = new ActividadSubcategoria { TenantId = tenantId, CategoriaId = categoria.Id, Codigo = "CAT-R-01", Nombre = "Cotizacion" };
            ctx.ActividadSubcategorias.Add(proceso);
            ctx.TenantConfigurations.Add(new TenantConfiguration
            {
                TenantId = tenantId,
                ConfigKey = "requerimientos.cotizacion_default",
                ConfigValue = proceso.Id.ToString(),
            });
            await ctx.SaveChangesAsync();

            var tenant = new TestTenantContext(tenantId, user.Id);
            var engine = new WorkflowEngine(ctx, tenant, new NoOpWorkflowRuleHook(), new NoOpTaskBroadcaster());
            var origen = await new TaskItemService(ctx, tenant, new SequenceService(ctx, tenant), engine, new NoOpEmailSender(), new NodeAssigneeResolver(ctx))
                .CreateAsync(new CreateTaskItemRequest("Requisicion", null, SubcategoriaId: proceso.Id), user.Id, "Compras");
            Assert.True(origen.IsOk, origen.Error);
            ctx.RequerimientosCompra.Add(new RequerimientoCompra
            {
                TenantId = tenantId,
                ItemId = item.Id,
                Descripcion = "Tubo 1/4",
                Cantidad = 3,
                UnidadMedida = "Und",
                SourceTaskItemId = origen.Value!.Item.Id,
            });
            await ctx.SaveChangesAsync();
            return new SeedData(tenantId, user.Id, origen.Value!.Item.Id, real1.Id, real2.Id, prueba.Id, noProveedor.Id);
        }
    }

    private sealed record SeedData(Guid TenantId, Guid PlatformUserId, Guid SourceTaskId, Guid Real1, Guid Real2, Guid Prueba, Guid NoProveedor);

    private sealed class TestTenantContext(Guid? tenantId, Guid? userId = null) : ITenantContext
    {
        public Guid? TenantId { get; } = tenantId;
        public Guid? UserId { get; } = userId;
    }
}

/// <summary>Matriz dual, motor PostgreSQL.</summary>
public sealed class CotizarMatrizModoPruebaTests_Postgres(PostgresTenantIsolationFixture fixture)
    : CotizarMatrizModoPruebaTestsBase(fixture), IClassFixture<PostgresTenantIsolationFixture>;

/// <summary>Matriz dual, motor SQL Server.</summary>
public sealed class CotizarMatrizModoPruebaTests_SqlServer(SqlServerTenantIsolationFixture fixture)
    : CotizarMatrizModoPruebaTestsBase(fixture), IClassFixture<SqlServerTenantIsolationFixture>;
