using Ecorex.Application.Common;
using Ecorex.Application.Requerimientos;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;

namespace Ecorex.Integration.Tests;

/// <summary>Canasta por proveedor: el servicio la entrega ordenada por cobertura y, en empate, por sobreprecio.</summary>
public abstract class CanastaProveedoresTestsBase
{
    private readonly TenantIsolationDbFixture _fixture;

    protected CanastaProveedoresTestsBase(TenantIsolationDbFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task Canasta_PrimeroElQueMasCubre_YElDeMenorTotalNoGanaPorCubrirPoco()
    {
        var tenantId = Guid.CreateVersion7();
        await using (var ctx = _fixture.CreateContext(tenantId: null))
        {
            ctx.Tenants.Add(new Tenant { Id = tenantId, Name = "Canasta" });
            await ctx.SaveChangesAsync();
        }
        await using (var ctx = _fixture.CreateContext(tenantId))
        {
            foreach (var p in new[] { "Lamina", "Tubo", "Disco" })
            {
                ctx.RequerimientosCompra.Add(new RequerimientoCompra { TenantId = tenantId, Descripcion = p, Cantidad = 10, UnidadMedida = "Und" });
            }
            void Cotiza(string proveedor, params (string Producto, decimal Precio)[] ofertas)
            {
                var t = new Tercero { TenantId = tenantId, Nombre = proveedor, Tipo = TerceroTipo.Empresa, Perfiles = TerceroPerfil.Proveedor };
                ctx.Terceros.Add(t);
                foreach (var (producto, precio) in ofertas)
                {
                    ctx.RequerimientoCotizaciones.Add(new RequerimientoCotizacion
                    {
                        TenantId = tenantId,
                        ClaveProducto = RequerimientoClave.Of(null, producto),
                        ProveedorId = t.Id,
                        PrecioUnitario = precio,
                    });
                }
            }
            Cotiza("Barato pero cubre uno", ("Disco", 1m));
            Cotiza("Cubre dos, mas caro", ("Lamina", 120m), ("Tubo", 60m));
            Cotiza("Cubre todo", ("Lamina", 110m), ("Tubo", 55m), ("Disco", 5m));
            Cotiza("Cubre dos, mejor precio", ("Lamina", 100m), ("Tubo", 50m));
            await ctx.SaveChangesAsync();
        }

        await using var check = _fixture.CreateContext(tenantId);
        var tenant = new TestTenantContext(tenantId);
        var config = new RequerimientoConfigService(check, tenant, null!, null!);
        var res = await new RequerimientoService(check, tenant, null!, config, null!, null!).ResumenProveedorCanastaAsync(Array.Empty<Guid>());

        Assert.Equal(3, res.ArticulosEnCanasta);
        Assert.Equal(
            new[] { "Cubre todo", "Cubre dos, mejor precio", "Cubre dos, mas caro", "Barato pero cubre uno" },
            res.Proveedores.Select(p => p.ProveedorNombre));
        Assert.True(res.Proveedores[0].CubreTodo);
        // Lamina y Tubo tienen tres ofertas y Disco dos: los tres articulos se comparan.
        Assert.Equal((3, 0), (res.Proveedores[0].ComparadosCount, res.Proveedores[0].GanaCount));
        Assert.Equal((2, 2), (res.Proveedores[1].ComparadosCount, res.Proveedores[1].GanaCount));
    }

    [Fact]
    public async Task Canasta_DondeSoloCotizoUnoNoCuentaComoGanadoNiComoMasBarato()
    {
        var tenantId = Guid.CreateVersion7();
        await using (var ctx = _fixture.CreateContext(tenantId: null))
        {
            ctx.Tenants.Add(new Tenant { Id = tenantId, Name = "Canasta sin competencia" });
            await ctx.SaveChangesAsync();
        }
        await using (var ctx = _fixture.CreateContext(tenantId))
        {
            var a = new Tercero { TenantId = tenantId, Nombre = "A", Tipo = TerceroTipo.Empresa, Perfiles = TerceroPerfil.Proveedor };
            var b = new Tercero { TenantId = tenantId, Nombre = "B", Tipo = TerceroTipo.Empresa, Perfiles = TerceroPerfil.Proveedor };
            ctx.Terceros.AddRange(a, b);
            foreach (var (producto, tercero, precio) in new[] { ("Solo A", a, 10m), ("Los dos", a, 150m), ("Los dos", b, 100m) })
            {
                ctx.RequerimientoCotizaciones.Add(new RequerimientoCotizacion
                {
                    TenantId = tenantId,
                    ClaveProducto = RequerimientoClave.Of(null, producto),
                    ProveedorId = tercero.Id,
                    PrecioUnitario = precio,
                });
            }
            foreach (var producto in new[] { "Solo A", "Los dos" })
            {
                ctx.RequerimientosCompra.Add(new RequerimientoCompra { TenantId = tenantId, Descripcion = producto, Cantidad = 1, UnidadMedida = "Und" });
            }
            await ctx.SaveChangesAsync();
        }

        await using var check = _fixture.CreateContext(tenantId);
        var tenant = new TestTenantContext(tenantId);
        var config = new RequerimientoConfigService(check, tenant, null!, null!);
        var res = await new RequerimientoService(check, tenant, null!, config, null!, null!).ResumenProveedorCanastaAsync(Array.Empty<Guid>());

        var filaA = res.Proveedores.Single(p => p.ProveedorNombre == "A");
        Assert.Equal((2, 1, 0, 50m), (filaA.CubreCount, filaA.ComparadosCount, filaA.GanaCount, filaA.SobreprecioPct));
        var filaB = res.Proveedores.Single(p => p.ProveedorNombre == "B");
        Assert.Equal((1, 1, 1, 0m), (filaB.CubreCount, filaB.ComparadosCount, filaB.GanaCount, filaB.SobreprecioPct));
    }

    private sealed class TestTenantContext(Guid? tenantId) : ITenantContext
    {
        public Guid? TenantId { get; } = tenantId;
        public Guid? UserId => null;
    }
}

/// <summary>Matriz dual, motor PostgreSQL.</summary>
public sealed class CanastaProveedoresTests_Postgres(PostgresTenantIsolationFixture fixture)
    : CanastaProveedoresTestsBase(fixture), IClassFixture<PostgresTenantIsolationFixture>;

/// <summary>Matriz dual, motor SQL Server.</summary>
public sealed class CanastaProveedoresTests_SqlServer(SqlServerTenantIsolationFixture fixture)
    : CanastaProveedoresTestsBase(fixture), IClassFixture<SqlServerTenantIsolationFixture>;
