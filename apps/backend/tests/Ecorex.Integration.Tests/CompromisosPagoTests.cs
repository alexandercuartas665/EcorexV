using Ecorex.Application.Common;
using Ecorex.Application.Requerimientos;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Ecorex.Infrastructure.Persistence;

namespace Ecorex.Integration.Tests;

/// <summary>
/// Dinero por pagar a proveedores (pestana Planificacion): fecha de pago = fecha de compra + dias de credito, total
/// con IVA y flete. Lo recibido a credito cuenta hasta su fecha de pago; lo planificado vencido viene para
/// reprogramarlo; nunca llegan compras de otra empresa.
/// </summary>
public abstract class CompromisosPagoTestsBase
{
    private readonly TenantIsolationDbFixture _fixture;

    protected CompromisosPagoTestsBase(TenantIsolationDbFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task Compromisos_IncluyeRecibidasACredito_YNoLasPagadas_NiOtraEmpresa()
    {
        var a = await SeedAsync("Compromisos A");
        var b = await SeedAsync("Compromisos B");

        await using var ctx = _fixture.CreateContext(a.TenantId);
        var (svc, _) = Servicio(ctx, a.TenantId);
        var res = await svc.ListCompromisosPagoAsync();

        // Ni la pagada (recibida de contado hace dias), ni la sin orden de una necesidad cerrada, ni la sin proveedor, ni B.
        Assert.Equal(
            new[] { a.ConCredito, a.DeContado, a.RecibidaACredito, a.Vencida }.Order(),
            res.Lineas.Select(l => l.HijoId).Order());
        Assert.DoesNotContain(res.Lineas, l => l.HijoId == b.ConCredito);

        var credito = Assert.Single(res.Lineas, l => l.HijoId == a.ConCredito);
        Assert.Equal(credito.FechaCompra.AddDays(30), credito.FechaPago);
        Assert.Equal(1190m, credito.Total);   // 2 x 500 + IVA 19%
        Assert.Equal("Proveedor Compromisos A", credito.ProveedorNombre);

        CompromisoSituacion Sit(Guid id)
        {
            var l = res.Lineas.Single(x => x.HijoId == id);
            return ComprasPago.Situacion(l.Estado, l.FechaCompra.Date, l.FechaPago.Date, res.Hoy);
        }
        Assert.Equal(CompromisoSituacion.PorPagar, Sit(a.RecibidaACredito));
        Assert.Equal(CompromisoSituacion.SinComprar, Sit(a.Vencida));
    }

    [Fact]
    public async Task Compromisos_SumanElFleteDeLaOferta()
    {
        var a = await SeedAsync("Compromisos Flete");
        await using (var ctx = _fixture.CreateContext(a.TenantId))
        {
            var (_, config) = Servicio(ctx, a.TenantId);
            var oferta = new RequerimientoCotizacion
            {
                TenantId = a.TenantId,
                ClaveProducto = RequerimientoClave.Of(null, "Lamina"),
                ProveedorId = a.ProveedorId,
                PrecioUnitario = 500m,
            };
            ctx.RequerimientoCotizaciones.Add(oferta);
            await ctx.SaveChangesAsync();
            await config.SetCotizacionFleteAsync(oferta.Id, 100m, porUnidad: true);
        }

        await using var ctx2 = _fixture.CreateContext(a.TenantId);
        var (svc, _) = Servicio(ctx2, a.TenantId);
        var res = await svc.ListCompromisosPagoAsync();
        Assert.Equal(1390m, res.Lineas.Single(l => l.HijoId == a.ConCredito).Total);   // 1190 + 2 x 100 (el flete no lleva IVA)
    }

    [Fact]
    public async Task Reprogramar_MueveLoPlanificado_YRechazaFechaPasada_OrdenesYOtraEmpresa()
    {
        var a = await SeedAsync("Reprogramar A");
        var b = await SeedAsync("Reprogramar B");
        await using var ctx = _fixture.CreateContext(a.TenantId);
        var (svc, _) = Servicio(ctx, a.TenantId);
        var hoy = (await svc.ListCompromisosPagoAsync()).Hoy;

        Assert.False((await svc.ReprogramarComprasAsync([a.Vencida], hoy.AddDays(-1))).Ok);
        Assert.False((await svc.ReprogramarComprasAsync([b.Vencida], hoy.AddDays(5))).Ok);
        // Todo o nada: con una linea ya recibida no se mueve ninguna.
        Assert.False((await svc.ReprogramarComprasAsync([a.Vencida, a.RecibidaACredito], hoy.AddDays(5))).Ok);
        var antes = (await svc.ListCompromisosPagoAsync()).Lineas.Single(l => l.HijoId == a.Vencida);
        Assert.True(antes.FechaCompra.Date < hoy);

        var ok = await svc.ReprogramarComprasAsync([a.Vencida], hoy.AddDays(5));
        Assert.True(ok.Ok, ok.Error);
        Assert.Equal(1, ok.Movidas);
        var despues = (await svc.ListCompromisosPagoAsync()).Lineas.Single(l => l.HijoId == a.Vencida);
        Assert.Equal(hoy.AddDays(5), despues.FechaCompra.Date);
    }

    private static (RequerimientoService Svc, RequerimientoConfigService Config) Servicio(EcorexDbContext ctx, Guid tenantId)
    {
        var tenant = new TestTenantContext(tenantId);
        var config = new RequerimientoConfigService(ctx, tenant, null!, null!);
        return (new RequerimientoService(ctx, tenant, null!, config, null!, null!), config);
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
            var prov = new Tercero { TenantId = tenantId, Nombre = "Proveedor " + name, Tipo = TerceroTipo.Empresa, Perfiles = TerceroPerfil.Proveedor };
            ctx.Terceros.Add(prov);
            var viva = new RequerimientoCompra { TenantId = tenantId, Descripcion = "Lamina", Cantidad = 20, UnidadMedida = "Und", Estado = RequerimientoEstado.Planificado };
            var cerrada = new RequerimientoCompra { TenantId = tenantId, Descripcion = "Tubo", Cantidad = 10, UnidadMedida = "Und", Estado = RequerimientoEstado.Cerrado };
            ctx.RequerimientosCompra.AddRange(viva, cerrada);

            // Margen de dias amplio respecto a hoy: la prueba no depende de la hora ni de la zona.
            var hoy = new DateTimeOffset(DateTime.UtcNow.Date, TimeSpan.Zero);
            RequerimientoCompraHijo Hijo(RequerimientoCompra r, Guid? proveedor, int diasCompra, int? credito, RequerimientoEstado estado)
            {
                var h = new RequerimientoCompraHijo
                {
                    TenantId = tenantId,
                    RequerimientoId = r.Id,
                    Cantidad = 2,
                    PrecioUnitario = 500m,
                    IvaPct = 19m,
                    FechaProgramadaCompra = hoy.AddDays(diasCompra),
                    ProveedorId = proveedor,
                    CreditoDias = credito,
                    Estado = estado,
                };
                ctx.RequerimientoCompraHijos.Add(h);
                return h;
            }
            var conCredito = Hijo(viva, prov.Id, 10, 30, RequerimientoEstado.ConProveedor);
            var deContado = Hijo(viva, prov.Id, 10, null, RequerimientoEstado.ConProveedor);
            var vencida = Hijo(viva, prov.Id, -10, 30, RequerimientoEstado.ConProveedor);
            Hijo(viva, null, 10, 10, RequerimientoEstado.Planificado);
            var recibida = Hijo(cerrada, prov.Id, -10, 30, RequerimientoEstado.Cerrado);
            Hijo(cerrada, prov.Id, -10, null, RequerimientoEstado.Cerrado);      // recibida de contado: pagada
            Hijo(cerrada, prov.Id, 10, 15, RequerimientoEstado.ConProveedor);    // necesidad cerrada, nunca ordenada
            await ctx.SaveChangesAsync();
            return new SeedData(tenantId, prov.Id, conCredito.Id, deContado.Id, vencida.Id, recibida.Id);
        }
    }

    private sealed record SeedData(Guid TenantId, Guid ProveedorId, Guid ConCredito, Guid DeContado, Guid Vencida, Guid RecibidaACredito);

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
