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
