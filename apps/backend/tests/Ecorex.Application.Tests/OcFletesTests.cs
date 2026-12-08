using Ecorex.Application.Requerimientos;

namespace Ecorex.Application.Tests;

/// <summary>Flete por linea de la Orden de compra (punto #4): se resuelve desde la oferta del proveedor; por unidad
/// se multiplica por la cantidad; global se reparte entre las divisiones de la misma oferta sin duplicarse.</summary>
public class OcFletesTests
{
    private static readonly Guid Prov = Guid.NewGuid();
    private static readonly Guid OtroProv = Guid.NewGuid();
    private const string Clave = "d:lamina strenx";

    [Fact]
    public void Flete_global_se_reparte_por_cantidad_sin_duplicarse()
    {
        var oferta = new OcFleteOferta(Guid.NewGuid(), Clave, Prov, 1000m, DateTimeOffset.UtcNow);
        var lineas = new List<OcFleteLinea> { new(Clave, Prov, 1000m, 1m), new(Clave, Prov, 1000m, 3m) };
        var r = OcFletes.Asignar(lineas, [oferta], new Dictionary<Guid, FleteSpec> { [oferta.Id] = new(100m, false) });
        Assert.Equal(25m, r[0]);
        Assert.Equal(75m, r[1]);
        Assert.Equal(100m, r.Sum());
    }

    [Fact]
    public void Flete_por_unidad_se_multiplica_por_la_cantidad()
    {
        var oferta = new OcFleteOferta(Guid.NewGuid(), Clave, Prov, 1000m, DateTimeOffset.UtcNow);
        var r = OcFletes.Asignar([new(Clave, Prov, 1000m, 4m)], [oferta],
            new Dictionary<Guid, FleteSpec> { [oferta.Id] = new(10m, true) });
        Assert.Equal(40m, r[0]);
    }

    [Fact]
    public void Prefiere_la_oferta_con_el_mismo_precio_de_la_linea()
    {
        var conFlete = new OcFleteOferta(Guid.NewGuid(), Clave, Prov, 1000m, DateTimeOffset.UtcNow.AddDays(-5));
        var masReciente = new OcFleteOferta(Guid.NewGuid(), Clave, Prov, 1200m, DateTimeOffset.UtcNow);
        var r = OcFletes.Asignar([new(Clave, Prov, 1000m, 2m)], [conFlete, masReciente],
            new Dictionary<Guid, FleteSpec> { [conFlete.Id] = new(50m, false) });
        Assert.Equal(50m, r[0]);
    }

    [Fact]
    public void Sin_precio_igual_usa_la_oferta_mas_reciente_del_proveedor()
    {
        var vieja = new OcFleteOferta(Guid.NewGuid(), Clave, Prov, 900m, DateTimeOffset.UtcNow.AddDays(-5));
        var reciente = new OcFleteOferta(Guid.NewGuid(), Clave, Prov, 950m, DateTimeOffset.UtcNow);
        var fletes = new Dictionary<Guid, FleteSpec> { [vieja.Id] = new(10m, false), [reciente.Id] = new(30m, false) };
        var r = OcFletes.Asignar([new(Clave, Prov, 1000m, 1m)], [vieja, reciente], fletes);
        Assert.Equal(30m, r[0]);
    }

    [Fact]
    public void Otro_proveedor_u_otro_producto_no_toman_el_flete()
    {
        var oferta = new OcFleteOferta(Guid.NewGuid(), Clave, Prov, 1000m, DateTimeOffset.UtcNow);
        var fletes = new Dictionary<Guid, FleteSpec> { [oferta.Id] = new(100m, false) };
        var r = OcFletes.Asignar([new(Clave, OtroProv, 1000m, 1m), new("d:otro", Prov, 1000m, 1m)], [oferta], fletes);
        Assert.All(r, v => Assert.Equal(0m, v));
    }

    [Fact]
    public void Reparto_con_decimales_cuadra_el_total()
    {
        var oferta = new OcFleteOferta(Guid.NewGuid(), Clave, Prov, 1000m, DateTimeOffset.UtcNow);
        var lineas = new List<OcFleteLinea> { new(Clave, Prov, 1000m, 1m), new(Clave, Prov, 1000m, 1m), new(Clave, Prov, 1000m, 1m) };
        var r = OcFletes.Asignar(lineas, [oferta], new Dictionary<Guid, FleteSpec> { [oferta.Id] = new(100m, false) });
        Assert.Equal(100m, r.Sum());
        Assert.Equal(33.33m, r[0]);
    }
}
