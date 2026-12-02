using Ecorex.Application.Requerimientos;
using Xunit;

namespace Ecorex.Application.Tests;

/// <summary>Calculos del portal de cotizacion del proveedor (/cotizar/{token}).</summary>
public class RfqPortalCalcTests
{
    [Theory]
    [InlineData("si", 10, null, 10)]
    [InlineData("parcial", 10, 4, 4)]
    [InlineData("parcial", 10, 25, 10)]   // no puede ofrecer mas de lo pedido
    [InlineData("no", 10, 5, 0)]
    [InlineData(null, 10, null, 0)]       // sin responder
    public void CantidadOfrecida_segun_disponibilidad(string? disp, int pedida, int? parcial, int esperada)
        => Assert.Equal(esperada, RfqPortalCalc.CantidadOfrecida(disp, pedida, parcial));

    [Fact]
    public void SinIva_descuenta_el_iva_solo_si_el_precio_lo_incluye()
    {
        Assert.Equal(100000m, RfqPortalCalc.SinIva(119000m, 19m, incluyeIva: true));
        Assert.Equal(119000m, RfqPortalCalc.SinIva(119000m, 19m, incluyeIva: false));
        Assert.Equal(50000m, RfqPortalCalc.SinIva(50000m, 0m, incluyeIva: true));
    }

    [Fact]
    public void Flete_global_se_prorratea_por_subtotal_y_cuadra_exacto()
    {
        var reparto = RfqPortalCalc.ProrratearFlete(100000m, new[] { 300000m, 0m, 700000m });
        Assert.Equal(30000m, reparto[0]);
        Assert.Equal(0m, reparto[1]);          // la linea que no se cotizo no carga flete
        Assert.Equal(70000m, reparto[2]);
        Assert.Equal(100000m, reparto.Sum());

        var tercios = RfqPortalCalc.ProrratearFlete(100m, new[] { 1m, 1m, 1m });
        Assert.Equal(100m, tercios.Sum());     // el redondeo se ajusta en la ultima linea
    }

    [Fact]
    public void Flete_global_sin_valor_o_sin_subtotales_no_reparte()
    {
        Assert.All(RfqPortalCalc.ProrratearFlete(0m, new[] { 10m, 20m }), v => Assert.Equal(0m, v));
        Assert.All(RfqPortalCalc.ProrratearFlete(500m, new[] { 0m, 0m }), v => Assert.Equal(0m, v));
    }

    [Fact]
    public void Posicion_anonima_frente_a_otras_ofertas()
    {
        var otras = new[] { 1720000m, 1790000m, 1965000m };
        var tercero = RfqPortalCalc.Posicion(1850000m, otras);
        Assert.NotNull(tercero);
        Assert.Equal(3, tercero!.Value.Puesto);
        Assert.Equal(4, tercero.Value.De);
        Assert.Equal(7.6m, tercero.Value.DiferenciaPct);

        var mejor = RfqPortalCalc.Posicion(1700000m, otras);
        Assert.Equal(1, mejor!.Value.Puesto);
        Assert.True(mejor.Value.DiferenciaPct < 0m);

        Assert.Null(RfqPortalCalc.Posicion(1000m, Array.Empty<decimal>()));
        Assert.Null(RfqPortalCalc.Posicion(0m, otras));
    }

    [Fact]
    public void Condiciones_de_pago_legibles_para_el_comparador()
    {
        Assert.Equal("Credito 30 dias - Pronto pago 3% a 10 dias",
            RfqPortalCalc.CondicionesPagoTexto(new RfqCondiciones(Pago: "c30", ProntoPagoPct: 3m, ProntoPagoDias: 10)));
        Assert.Equal("Contado", RfqPortalCalc.CondicionesPagoTexto(new RfqCondiciones(Pago: "contado")));
    }

    [Fact]
    public void Texto_de_entrega_por_modalidad_y_flete()
    {
        Assert.Equal("Recoge el cliente en bodega del proveedor", RfqPortalCalc.EntregaTexto(RfqPortal.EntregaRecoge, 0m, false));
        Assert.Equal("Entrega en planta - flete incluido", RfqPortalCalc.EntregaTexto(RfqPortal.EntregaPlanta, 0m, false));
        Assert.Equal("Entrega en planta - flete aparte", RfqPortalCalc.EntregaTexto(RfqPortal.EntregaPlanta, 120000m, false));
        Assert.Equal("Entrega en planta - flete global prorrateado", RfqPortalCalc.EntregaTexto(RfqPortal.EntregaPlanta, 50000m, true));
    }
}
