using Ecorex.Application.Automatizaciones.ConciliacionDian;
using Ecorex.Domain.Enums;
using Ecorex.SuperAdmin.Components.Pages;

namespace Ecorex.SuperAdmin.Tests;

/// <summary>Orden en cascada de las fichas del modulo de autorizacion de facturas: el primer campo manda,
/// los siguientes desempatan; sin niveles se respeta el orden de llegada.</summary>
public class AutorizacionFichasOrdenTests
{
    private static ConciliacionDianRenglonDto R(string factura, string proveedor, string nit, int dia, decimal total) =>
        new(Guid.NewGuid(), EstadoConciliacionDian.Conciliar, "FV", new DateTimeOffset(2026, 11, dia, 12, 0, 0, TimeSpan.Zero),
            proveedor, nit, factura, string.Empty, string.Empty, 0, 0, 0, 0, 0, 0, 0, total, string.Empty,
            false, false, null, false, false, false, false, false, false, "CUFE-" + factura, null, null, null, false,
            OrigenRenglonConciliacionDian.Dian, PresenciaConciliacionDian.Ambos);

    private static readonly ConciliacionDianRenglonDto[] Items =
    {
        R("F1", "Transportadora", "890301067", 30, 13500),
        R("F2", "Rocio del Pilar", "51836484", 28, 70900),
        R("F3", "rocio del pilar", "51836484", 30, 70900),
        R("F4", "Alfa", "900100200", 29, 500),
    };

    private static string[] Facturas(IEnumerable<ConciliacionDianRenglonDto> l) => l.Select(r => r.NumFacturaProveedor).ToArray();

    [Fact]
    public void Sin_niveles_respeta_el_orden_de_llegada()
        => Assert.Equal(new[] { "F1", "F2", "F3", "F4" }, Facturas(AutorizacionComprasDian.OrdenarFichas(Items, null)));

    [Fact]
    public void Proveedor_y_luego_fecha_reciente_en_cascada()
    {
        var orden = new List<AutorizacionComprasDian.OrdenNivel> { new("proveedor", false), new("fecha", true) };
        // "Rocio del Pilar" y "rocio del pilar" son el mismo proveedor (sin distinguir mayusculas): desempata la fecha.
        Assert.Equal(new[] { "F4", "F3", "F2", "F1" }, Facturas(AutorizacionComprasDian.OrdenarFichas(Items, orden)));
    }

    [Fact]
    public void Nit_ordena_como_numero_y_campo_desconocido_se_ignora()
    {
        var orden = new List<AutorizacionComprasDian.OrdenNivel> { new("desconocido", false), new("nit", false), new("factura", true) };
        Assert.Equal(new[] { "F3", "F2", "F1", "F4" }, Facturas(AutorizacionComprasDian.OrdenarFichas(Items, orden)));
    }

    [Fact]
    public void Total_descendente()
    {
        var orden = new List<AutorizacionComprasDian.OrdenNivel> { new("total", true), new("factura", false) };
        Assert.Equal(new[] { "F2", "F3", "F1", "F4" }, Facturas(AutorizacionComprasDian.OrdenarFichas(Items, orden)));
    }
}
