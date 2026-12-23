using Ecorex.Application.Actividades;
using Ecorex.Application.Common;
using Ecorex.Application.Organization;
using Ecorex.Application.Requerimientos;
using Ecorex.Application.Tenancy;
using Ecorex.Application.Workflows;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Ecorex.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Integration.Tests;

/// <summary>
/// Frenos antes de ordenar: una compra sin precio o con un proveedor sin telefono ni correo no genera orden por
/// NINGUN camino (enviar a orden, emitir la orden, ejecutar una linea), y el intento no deja nada a medias.
/// </summary>
public abstract class OcFrenosServicioTestsBase
{
    private readonly TenantIsolationDbFixture _fixture;

    protected OcFrenosServicioTestsBase(TenantIsolationDbFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task EnviarAOrden_RechazaSinPrecioOSinContacto_YAceptaLaCompleta()
    {
        var s = await SeedAsync("Frenos enviar");
        var sinPrecio = await HijoAsync(s, s.ConContacto, 0m, RequerimientoEstado.ConProveedor);
        var sinContacto = await HijoAsync(s, s.SinContacto, 100m, RequerimientoEstado.ConProveedor);
        // La fecha pasada solo avisa: no impide ordenar.
        var completa = await HijoAsync(s, s.ConContacto, 100m, RequerimientoEstado.ConProveedor, diasFecha: -20);

        await using var ctx = _fixture.CreateContext(s.TenantId);
        var svc = Servicio(ctx, s);
        var r1 = await svc.EnviarAOrdenCompraAsync(sinPrecio);
        Assert.False(r1.Ok);
        Assert.Contains("Lamina de prueba: falta el precio", r1.Error, StringComparison.Ordinal);
        var r2 = await svc.EnviarAOrdenCompraAsync(sinContacto);
        Assert.False(r2.Ok);
        Assert.Contains("Proveedor Mudo: carga un telefono o un correo", r2.Error, StringComparison.Ordinal);
        Assert.True((await svc.EnviarAOrdenCompraAsync(completa)).Ok);

        Assert.Equal(RequerimientoEstado.ConProveedor, await EstadoAsync(s, sinPrecio));
        Assert.Equal(RequerimientoEstado.ConProveedor, await EstadoAsync(s, sinContacto));
        Assert.Equal(RequerimientoEstado.EnOrdenCompra, await EstadoAsync(s, completa));
    }

    [Fact]
    public async Task GestionarOrden_ConUnaLineaIncompleta_NoEmiteNinguna_NiGastaConsecutivo()
    {
        var s = await SeedAsync("Frenos gestionar");
        // Lineas que ya estaban en orden de compra antes de existir los frenos.
        var buena = await HijoAsync(s, s.ConContacto, 100m, RequerimientoEstado.EnOrdenCompra);
        var sinPrecio = await HijoAsync(s, s.ConContacto, 0m, RequerimientoEstado.EnOrdenCompra);
        var sinContacto = await HijoAsync(s, s.SinContacto, 100m, RequerimientoEstado.EnOrdenCompra);

        await using (var ctx = _fixture.CreateContext(s.TenantId))
        {
            var r = await Servicio(ctx, s).GestionarOrdenCompraAsync(new[] { buena, sinPrecio, sinContacto }, s.UserId, "Compras");
            Assert.False(r.Ok);
            Assert.Contains("falta el precio", r.Error, StringComparison.Ordinal);
            Assert.Contains("Proveedor Mudo", r.Error, StringComparison.Ordinal);
        }
        await using (var ctx = _fixture.CreateContext(s.TenantId))
        {
            Assert.Empty(await ctx.TaskItems.AsNoTracking().ToListAsync());
            Assert.Empty(await ctx.TenantSequences.AsNoTracking().ToListAsync());
            Assert.All(await ctx.RequerimientoCompraHijos.AsNoTracking().ToListAsync(), h => Assert.Null(h.TaskItemId));
        }
        // La completa, sola, si se emite.
        await using (var ctx = _fixture.CreateContext(s.TenantId))
        {
            var r = await Servicio(ctx, s).GestionarOrdenCompraAsync(new[] { buena }, s.UserId, "Compras");
            Assert.True(r.Ok, r.Error);
        }
        await using (var ctx = _fixture.CreateContext(s.TenantId))
        {
            Assert.Single(await ctx.TaskItems.AsNoTracking().ToListAsync());
        }
    }

    [Fact]
    public async Task EjecutarLinea_TambienRespetaLosFrenos()
    {
        var s = await SeedAsync("Frenos ejecutar");
        var sinPrecio = await HijoAsync(s, s.ConContacto, 0m, RequerimientoEstado.EnOrdenCompra);
        var sinContacto = await HijoAsync(s, s.SinContacto, 100m, RequerimientoEstado.EnOrdenCompra);

        await using (var ctx = _fixture.CreateContext(s.TenantId))
        {
            var svc = Servicio(ctx, s);
            Assert.Contains("falta el precio", (await svc.EjecutarHijoAsync(sinPrecio, s.UserId, "Compras")).Error, StringComparison.Ordinal);
            Assert.Contains("Proveedor Mudo", (await svc.EjecutarHijoAsync(sinContacto, s.UserId, "Compras")).Error, StringComparison.Ordinal);
        }
        await using var check = _fixture.CreateContext(s.TenantId);
        Assert.Empty(await check.TaskItems.AsNoTracking().ToListAsync());
    }

    [Fact]
    public async Task CargarUnContactoConTelefono_QuitaElFreno_AunqueElPrimeroEsteVacio()
    {
        var s = await SeedAsync("Frenos contacto");
        var linea = await HijoAsync(s, s.SinContacto, 100m, RequerimientoEstado.ConProveedor);
        await using (var ctx = _fixture.CreateContext(s.TenantId))
        {
            ctx.TerceroContactos.Add(new TerceroContacto { TenantId = s.TenantId, TerceroId = s.SinContacto, Nombre = "Ana sin datos" });
            await ctx.SaveChangesAsync();
            Assert.False((await Servicio(ctx, s).EnviarAOrdenCompraAsync(linea)).Ok);
            ctx.TerceroContactos.Add(new TerceroContacto { TenantId = s.TenantId, TerceroId = s.SinContacto, Nombre = "Zoe Ventas", Telefono = "300 000 0000" });
            await ctx.SaveChangesAsync();
        }
        await using (var ctx = _fixture.CreateContext(s.TenantId))
        {
            var r = await Servicio(ctx, s).EnviarAOrdenCompraAsync(linea);
            Assert.True(r.Ok, r.Error);
        }
    }

    // ---- Helpers ----

    private static RequerimientoService Servicio(EcorexDbContext ctx, SeedData s)
    {
        var tenant = new TestTenantContext(s.TenantId, s.UserId);
        var seq = new SequenceService(ctx, tenant);
        var engine = new WorkflowEngine(ctx, tenant, new NoOpWorkflowRuleHook(), new NoOpTaskBroadcaster());
        var tasks = new TaskItemService(ctx, tenant, seq, engine, new NoOpEmailSender(), new NodeAssigneeResolver(ctx));
        var config = new RequerimientoConfigService(ctx, tenant, new ActividadCatalogoService(ctx, tenant), new Ecorex.Application.Forms.FormDefinitionService(
            ctx, tenant, new Ecorex.Application.MenuConfig.MenuConfigService(ctx, tenant), seq));
        return new RequerimientoService(ctx, tenant, tasks, config, null!, seq);
    }

    private async Task<RequerimientoEstado> EstadoAsync(SeedData s, Guid hijoId)
    {
        await using var ctx = _fixture.CreateContext(s.TenantId);
        return (await ctx.RequerimientoCompraHijos.AsNoTracking().SingleAsync(h => h.Id == hijoId)).Estado;
    }

    private async Task<Guid> HijoAsync(SeedData s, Guid proveedorId, decimal precio, RequerimientoEstado estado, int diasFecha = 10)
    {
        await using var ctx = _fixture.CreateContext(s.TenantId);
        var h = new RequerimientoCompraHijo
        {
            TenantId = s.TenantId,
            RequerimientoId = s.RequerimientoId,
            Cantidad = 2,
            ProveedorId = proveedorId,
            PrecioUnitario = precio,
            FechaProgramadaCompra = DateTimeOffset.UtcNow.AddDays(diasFecha),
            Estado = estado,
        };
        ctx.RequerimientoCompraHijos.Add(h);
        await ctx.SaveChangesAsync();
        return h.Id;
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
            var user = new PlatformUser { Email = $"frenos-{tenantId:N}@oc.test", EmailVerified = true, Status = PlatformUserStatus.Active };
            ctx.PlatformUsers.Add(user);
            ctx.TenantUsers.Add(new TenantUser { TenantId = tenantId, PlatformUserId = user.Id, Email = user.Email });
            var con = new Tercero { TenantId = tenantId, Nombre = "Proveedor Completo", Tipo = TerceroTipo.Empresa, Perfiles = TerceroPerfil.Proveedor, Email = "ventas@completo.test" };
            var sin = new Tercero { TenantId = tenantId, Nombre = "Proveedor Mudo", Tipo = TerceroTipo.Empresa, Perfiles = TerceroPerfil.Proveedor };
            ctx.Terceros.AddRange(con, sin);
            var categoria = new ActividadCategoria { TenantId = tenantId, Codigo = "CAT-C", Nombre = "Compras" };
            ctx.ActividadCategorias.Add(categoria);
            var proceso = new ActividadSubcategoria { TenantId = tenantId, CategoriaId = categoria.Id, Codigo = "CAT-C-01", Nombre = "Orden de compra" };
            ctx.ActividadSubcategorias.Add(proceso);
            ctx.TenantConfigurations.Add(new TenantConfiguration { TenantId = tenantId, ConfigKey = "requerimientos.compra_default", ConfigValue = proceso.Id.ToString() });
            var req = new RequerimientoCompra { TenantId = tenantId, Descripcion = "Lamina de prueba", Cantidad = 20, UnidadMedida = "Und" };
            ctx.RequerimientosCompra.Add(req);
            await ctx.SaveChangesAsync();
            return new SeedData(tenantId, user.Id, req.Id, con.Id, sin.Id);
        }
    }

    private sealed record SeedData(Guid TenantId, Guid UserId, Guid RequerimientoId, Guid ConContacto, Guid SinContacto);

    private sealed class TestTenantContext(Guid? tenantId, Guid? userId) : ITenantContext
    {
        public Guid? TenantId { get; } = tenantId;
        public Guid? UserId { get; } = userId;
    }
}

/// <summary>Matriz dual, motor PostgreSQL.</summary>
public sealed class OcFrenosServicioTests_Postgres(PostgresTenantIsolationFixture fixture)
    : OcFrenosServicioTestsBase(fixture), IClassFixture<PostgresTenantIsolationFixture>;

/// <summary>Matriz dual, motor SQL Server.</summary>
public sealed class OcFrenosServicioTests_SqlServer(SqlServerTenantIsolationFixture fixture)
    : OcFrenosServicioTestsBase(fixture), IClassFixture<SqlServerTenantIsolationFixture>;
