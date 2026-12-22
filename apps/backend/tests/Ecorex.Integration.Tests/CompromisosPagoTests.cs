using Ecorex.Application.Common;
using Ecorex.Application.Requerimientos;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;

namespace Ecorex.Integration.Tests;

/// <summary>
/// Dinero comprometido con proveedores (pestana Planificacion): fecha de pago = fecha de compra + dias de credito,
/// total con IVA, solo compras vivas y nunca las de otra empresa.
/// </summary>
public abstract class CompromisosPagoTestsBase
{
    private readonly TenantIsolationDbFixture _fixture;

    protected CompromisosPagoTestsBase(TenantIsolationDbFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task Compromisos_PagoConCredito_SoloVivas_YSinOtraEmpresa()
    {
        var a = await SeedAsync("Compromisos A");
        var b = await SeedAsync("Compromisos B");

        await using var ctx = _fixture.CreateContext(a.TenantId);
        var svc = new RequerimientoService(ctx, new TestTenantContext(a.TenantId), null!, null!, null!, null!);
        var res = await svc.ListCompromisosPagoAsync();

        // De A solo cuentan: la de credito 30 y la de contado (sin dato). Ni la cerrada, ni la sin proveedor, ni B.
        Assert.Equal(2, res.Count);
        Assert.All(res, r => Assert.Contains(r.HijoId, a.Vivas));
        Assert.DoesNotContain(res, r => b.Vivas.Contains(r.HijoId));

        var credito = Assert.Single(res, r => r.CreditoDias == 30);
        Assert.Equal(Compra.AddDays(30), credito.FechaPago);
        Assert.Equal(1190m, credito.Total);   // 2 x 500 + IVA 19%
        Assert.Equal("Proveedor Compromisos A", credito.ProveedorNombre);

        var contado = Assert.Single(res, r => r.CreditoDias is null);
        Assert.Equal(Compra, contado.FechaPago);
    }

    private static readonly DateTimeOffset Compra = new(2026, 12, 21, 0, 0, 0, TimeSpan.Zero);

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
            var prov = new Tercero { TenantId = tenantId, Nombre = "Proveedor " + name, Tipo = TerceroTipo.Empresa, Perfiles = TerceroPerfil.Proveedor };
            ctx.Terceros.Add(prov);
            var viva = new RequerimientoCompra { TenantId = tenantId, Descripcion = "Lamina", Cantidad = 4, UnidadMedida = "Und", Estado = RequerimientoEstado.Planificado };
            var cerrada = new RequerimientoCompra { TenantId = tenantId, Descripcion = "Tubo", Cantidad = 1, UnidadMedida = "Und", Estado = RequerimientoEstado.Cerrado };
            ctx.RequerimientosCompra.AddRange(viva, cerrada);

            RequerimientoCompraHijo Hijo(RequerimientoCompra r, Guid? proveedor, int? credito) => new()
            {
                TenantId = tenantId,
                RequerimientoId = r.Id,
                Cantidad = 2,
                PrecioUnitario = 500m,
                IvaPct = 19m,
                FechaProgramadaCompra = Compra,
                ProveedorId = proveedor,
                CreditoDias = credito,
                Estado = proveedor is null ? RequerimientoEstado.Planificado : RequerimientoEstado.ConProveedor,
            };
            var conCredito = Hijo(viva, prov.Id, 30);
            var deContado = Hijo(viva, prov.Id, null);
            ctx.RequerimientoCompraHijos.AddRange(conCredito, deContado, Hijo(viva, null, 10), Hijo(cerrada, prov.Id, 15));
            await ctx.SaveChangesAsync();
            return new SeedData(tenantId, [conCredito.Id, deContado.Id]);
        }
    }

    private sealed record SeedData(Guid TenantId, Guid[] Vivas);

    private sealed class TestTenantContext(Guid? tenantId) : ITenantContext
    {
        public Guid? TenantId { get; } = tenantId;
        public Guid? UserId => null;
    }
}

/// <summary>Matriz dual, motor PostgreSQL.</summary>
public sealed class CompromisosPagoTests_Postgres(PostgresTenantIsolationFixture fixture)
    : CompromisosPagoTestsBase(fixture), IClassFixture<PostgresTenantIsolationFixture>;

/// <summary>Matriz dual, motor SQL Server.</summary>
public sealed class CompromisosPagoTests_SqlServer(SqlServerTenantIsolationFixture fixture)
    : CompromisosPagoTestsBase(fixture), IClassFixture<SqlServerTenantIsolationFixture>;
