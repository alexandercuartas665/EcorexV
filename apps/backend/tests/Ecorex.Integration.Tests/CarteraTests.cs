using Ecorex.Application.Common;
using Ecorex.Application.Historicos;
using Ecorex.Application.Pronosticos;
using Ecorex.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Ecorex.Integration.Tests;

/// <summary>Cartera (ADR-0242, Pronosticos ola 7): crear, cargar facturas por archivo sin borrar nada y predecir cuando pagaria cada cliente.</summary>
public sealed class CarteraTests_Postgres(PostgresTenantIsolationFixture fixture) : IClassFixture<PostgresTenantIsolationFixture>
{
    private static readonly DateTimeOffset Ahora = new(2026, 12, 11, 15, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task Las_facturas_se_cargan_por_numero_y_cada_cliente_paga_como_ha_pagado()
    {
        var tenant = Guid.CreateVersion7();
        await using (var ctx = fixture.CreateContext(null))
        {
            ctx.Tenants.Add(new Tenant { Id = tenant, Name = "Cartera " + tenant });
            await ctx.SaveChangesAsync();
        }
        Guid id;
        await using (var ctx = fixture.CreateContext(tenant))
        {
            var r = await Servicio(ctx, tenant).CrearAsync("Cartera clientes");
            Assert.True(r.Ok);
            id = r.Id!.Value;
            Assert.False((await Servicio(ctx, tenant).CrearAsync("Cartera clientes")).Ok);
        }

        // Roble siempre se pasa unos 20 dias; Andes paga a tiempo. Una linea sin valor se rechaza.
        string[] encabezados = ["Cliente", "Numero factura", "Valor", "Fecha vencimiento", "Fecha de pago"];
        var ruta = HistoricoArchivos.NuevaRuta();
        await File.WriteAllLinesAsync(ruta, [string.Join(';', encabezados),
            "Roble;R-1;1.000;01/06/2026;21/06/2026", "Roble;R-2;1.000;01/07/2026;22/07/2026", "Roble;R-3;1.000;01/08/2026;19/08/2026",
            "Andes;A-1;500;01/06/2026;30/05/2026", "Andes;A-2;500;01/07/2026;01/07/2026", "Andes;A-3;500;01/08/2026;31/07/2026",
            "Roble;R-9;2.500,50;20/12/2026;", "Andes;A-9;800;20/12/2026;", "Andes;A-X;;20/12/2026;"]);
        var mapeo = new CarteraMapeo { Columnas = CarteraPapeles.Sugerir(encabezados) };
        Assert.Empty(mapeo.Faltantes());
        await using (var ctx = fixture.CreateContext(tenant))
        {
            var c = await Servicio(ctx, tenant).CargarAsync(id, ruta, mapeo);
            Assert.True(c.Ok, c.Mensaje);
            Assert.Equal((8, 0, 1), (c.Nuevas, c.Actualizadas, c.Rechazadas));
        }

        var v = await VistaAsync(tenant, id);
        Assert.Equal((2, 6, 2), (v.Abiertas.Count, v.Pagadas, v.Clientes));
        Assert.Equal(3300.5m, v.PorCobrar);
        var roble = v.Abiertas.Single(p => p.F.Cliente == "Roble");
        Assert.Equal(new DateOnly(2026, 12, 20).AddDays(20), roble.Pagaria);
        Assert.Equal(CarteraCalculo.MuyProbable, roble.Estado);
        Assert.Equal(CarteraCalculo.ATiempo, v.Abiertas.Single(p => p.F.Cliente == "Andes").Estado);

        // Llega el pago de R-9: se actualiza la misma factura, no se duplica.
        ruta = HistoricoArchivos.NuevaRuta();
        await File.WriteAllLinesAsync(ruta, [string.Join(';', encabezados), "Roble;R-9;2.500,50;20/12/2026;11/12/2026"]);
        await using (var ctx = fixture.CreateContext(tenant))
        {
            var c = await Servicio(ctx, tenant).CargarAsync(id, ruta, mapeo);
            Assert.Equal((0, 1), (c.Nuevas, c.Actualizadas));
        }
        v = await VistaAsync(tenant, id);
        Assert.Equal((1, 7), (v.Abiertas.Count, v.Pagadas));

        // Otra empresa no la ve.
        await using (var ctx = fixture.CreateContext(Guid.CreateVersion7()))
        {
            Assert.Null(await Servicio(ctx, tenant).VistaAsync(id));
        }
    }

    private async Task<CarteraVista> VistaAsync(Guid tenant, Guid id)
    {
        await using var ctx = fixture.CreateContext(tenant);
        return (await Servicio(ctx, tenant).VistaAsync(id))!;
    }

    private static CarteraService Servicio(IApplicationDbContext ctx, Guid tenant) => new(ctx, new Tenant1(tenant), new Reloj(Ahora));

    private sealed class Reloj(DateTimeOffset ahora) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => ahora;
    }

    private sealed class Tenant1(Guid id) : ITenantContext
    {
        public Guid? TenantId { get; } = id;
        public Guid? UserId => null;
    }
}
