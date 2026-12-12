using Ecorex.Application.Pronosticos;
using Xunit;

namespace Ecorex.Application.Tests;

/// <summary>De un pronostico a una compra (ADR-0236). Los numeros esperados salen de docs/pronosticos/verificacion/inventario.py.</summary>
public sealed class PronosticoInventarioTests
{
    private static readonly DateOnly Hoy = new(2026, 12, 11), Primer = new(2026, 12, 1);
    private static readonly double[] P = [310, 279, 140, 155, 150, 124, 120, 93, 62, 60, 310, 300];

    // ---- Cuanto pedir ----

    [Theory]
    [InlineData(15, 95, 40d, 200, 150.0, 57.9828, 208, 235)]
    [InlineData(45, 98, null, 500, 426.0, 142.0653, 569, 295)]     // sin error medido, se supone el 20%
    [InlineData(15, 90, 10d, 400, 150.0, 11.3137, 162, 0)]         // hay de sobra
    [InlineData(400, 80, 25d, null, 2262.2740, 95.8514, 2359, null)] // mas alla del pronostico, y sin saber cuanto hay
    [InlineData(3, 99, 60d, -20, 30.0, 95.7145, 126, 373)]         // se deben 20
    public void La_compra_sugerida_paso_a_paso(int dias, int nivel, double? error, int? hay, double mientras, double reserva, int punto, int? sugerida)
    {
        var r = PronosticoInventario.Reponer(P, Primer, Hoy, dias, nivel, error, hay);
        Assert.Equal(226.3333, r.AlMes, 4);
        Assert.Equal(mientras, r.MientrasLlega, 4);
        Assert.Equal(reserva, r.Reserva, 4);
        Assert.Equal((punto, (decimal?)hay, (decimal?)sugerida), (r.PuntoPedido, r.Disponible, r.Sugerida));
    }

    [Fact]
    public void Justo_en_el_punto_de_pedido_no_se_compra_y_una_unidad_menos_si()
    {
        Assert.Equal(0, PronosticoInventario.Reponer(P, Primer, Hoy, 15, 95, 40, 208).Sugerida);
        Assert.Equal(228, PronosticoInventario.Reponer(P, Primer, Hoy, 15, 95, 40, 207).Sugerida);
    }

    [Fact]
    public void Entre_mas_importante_mas_reserva()
    {
        var reservas = PronosticoInventario.Niveles.Keys.Select(n => PronosticoInventario.Reponer(P, Primer, Hoy, 15, n, 40, 0).Reserva).ToList();
        Assert.Equal(reservas.Order().Distinct(), reservas);
    }

    [Fact]
    public void La_cobertura_y_lo_que_se_vende_mientras_llega_usan_el_mismo_calendario()
    {
        // Si lo que hay es justo lo que se venderia en 20 dias, alcanza para 20 dias.
        var d = PronosticoInventario.Demanda(P, Primer, Hoy, 20);
        Assert.Equal(20, PronosticoSemaforo.Alcanza((decimal)d, P, Primer, Hoy)!.Value, 6);
    }

    [Fact]
    public void Un_mes_que_ya_paso_no_se_vuelve_a_vender()
        => Assert.Equal(10d, PronosticoInventario.Demanda([1000, 1000, 31, 31], new(2026, 10, 1), Hoy, 10), 6);

    [Fact]
    public void El_error_mensual_sale_de_los_meses_escondidos()
    {
        Assert.Equal(25, PronosticoInventario.ErrorMensual(20, [999, 999, 100, 150], 2)!.Value, 6);
        Assert.Null(PronosticoInventario.ErrorMensual(null, [1, 2], 2));
        Assert.Null(PronosticoInventario.ErrorMensual(20, [1], 2));
    }

    // ---- Semaforo ----

    [Theory]
    [InlineData(99, 30d, "Comprar ya")]    // no alcanza hasta que llegue el pedido
    [InlineData(100, 30d, "Pedir pronto")]
    [InlineData(149, 30d, "Pedir pronto")]
    [InlineData(150, 30d, "Bien")]
    [InlineData(5000, 200d, "Sobra")]
    [InlineData(null, null, "Sin existencias")]
    public void El_color_sale_del_punto_de_pedido(int? hay, double? alcanza, string estado)
        => Assert.Equal(estado, PronosticoSemaforo.De(true, Compra(hay), alcanza, true, true, 180).Texto);

    [Fact]
    public void Una_regla_apagada_no_marca()
    {
        Assert.Equal("Pedir pronto", PronosticoSemaforo.De(true, Compra(3), 3, false, true, 180).Texto);
        Assert.Equal("Bien", PronosticoSemaforo.De(true, Compra(3), 999, false, false, null).Texto);
    }

    [Fact]
    public void Sin_pronostico_o_sin_existencias_se_dice()
    {
        Assert.Equal("Sin pron\u00f3stico", PronosticoSemaforo.De(true, null, null, true, true, 180).Texto);
        Assert.Equal("Listo", PronosticoSemaforo.De(false, Compra(null), null, true, true, 180).Texto);
    }

    private static Reposicion Compra(int? hay) => new(100, 100, 50, 150, hay, null);

    // ---- Importancia ----

    [Fact]
    public void Los_que_mueven_el_dinero_son_A()
    {
        var c = PronosticoInventario.Clasificar([("mucho", 600), ("bastante", 150), ("medio", 100), ("poco", 90), ("casi nada", 60), ("nada", 0)]);
        // Lo que se lleva antes de cada uno: 0%, 60%, 75%, 85%, 94%.
        Assert.Equal(["A", "A", "B", "B", "C", "C"], new[] { "mucho", "bastante", "medio", "poco", "casi nada", "nada" }.Select(x => c[x]));
    }

    [Fact]
    public void Uno_solo_que_mueve_todo_es_A() => Assert.Equal(["A", "C"], PronosticoInventario.Clasificar([("uno", 99), ("otro", 1)]).OrderBy(x => x.Value).Select(x => x.Value));

    [Fact]
    public void El_dinero_se_mide_con_lo_que_se_conozca()
    {
        (decimal, decimal?, decimal) Con(decimal? costo, decimal vendido) => (10, costo, vendido);
        Assert.Equal(InventarioBase.Costo, PronosticoInventario.Base([Con(5, 80), Con(6, 90)]));
        Assert.Equal(InventarioBase.Ventas, PronosticoInventario.Base([Con(5, 80), Con(null, 90)])); // mezclar costos con precios seria injusto
        Assert.Equal(InventarioBase.Unidades, PronosticoInventario.Base([Con(null, 80), Con(null, 0)]));
        Assert.Equal(InventarioBase.Unidades, PronosticoInventario.Base([]));
        Assert.Equal((50m, 80m, 10m), (PronosticoInventario.Dinero(InventarioBase.Costo, 10, 5, 80), PronosticoInventario.Dinero(InventarioBase.Ventas, 10, 5, 80), PronosticoInventario.Dinero(InventarioBase.Unidades, 10, 5, 80)));
    }

    // ---- Proxima venta ----

    [Fact]
    public void Cada_cuanto_se_vende()
    {
        Assert.Equal(10, PronosticoInventario.Cada(4, new(2026, 1, 1), new(2026, 1, 31)));
        Assert.Null(PronosticoInventario.Cada(3, new(2026, 1, 1), new(2026, 1, 31)));
    }

    [Fact]
    public void La_proxima_venta_es_un_rango_con_probabilidad()
    {
        // Con 1 de cada 10 dias: en 1 dia o menos hay 10%, y en 22 dias o menos, 90%.
        var x = PronosticoInventario.Proxima(10, Hoy.AddDays(-4), Hoy);
        Assert.Equal((false, 1, 22, 4, false), (x.CasiDiario, x.Desde, x.Hasta, x.Lleva, x.Tarda));
        Assert.Equal([(4, 34), (7, 52), (10, 65), (15, 79), (23, 91), (32, 97)], x.Barras);
        Assert.True(PronosticoInventario.Proxima(10, Hoy.AddDays(-31), Hoy).Tarda);
        var diario = PronosticoInventario.Proxima(1, Hoy, Hoy);
        Assert.True(diario.CasiDiario);
        Assert.All(diario.Barras, b => Assert.Equal(99, b.Pct));
    }

    // ---- Probar con el anio pasado ----

    [Fact]
    public void Repetir_el_anio_pasado_compara_los_dos_modos()
    {
        var antes = Enumerable.Range(0, 36).Select(i => 100d + 10 * (i * 7 % 5) + (i % 12 is 10 or 11 ? 30 : 0)).ToArray();
        double[] real = [140, 90, 160, 80, 200, 120, 60, 150, 170, 110, 260, 280], p = [135, 100, 150, 100, 170, 120, 90, 140, 150, 120, 220, 240];
        var r = PronosticoInventario.Probar(antes, real, p, new(2025, 12, 1), 20, 95);
        Assert.Equal(real, r.Select(m => m.Vendido));
        Assert.Equal([0, 6, 2, 0, 9, 9, 0, 4, 15, 0, 10, 10], r.Select(m => m.SinAntes));
        Assert.Equal([0, 0, 0, 0, 3, 0, 0, 0, 1, 0, 3, 2], r.Select(m => m.SinPron));
        Assert.Equal(384.0, r.Sum(m => m.PerdidoAntes), 3);
        Assert.Equal(46.3333, r.Sum(m => m.PerdidoPron), 3);
        Assert.Equal(75.7002, r.Average(m => m.BodegaAntes), 3);
        Assert.Equal(90.4636, r.Average(m => m.BodegaPron), 3);
    }

    [Fact]
    public void La_prueba_no_ve_lo_que_viene()
    {
        // Cambiar las ventas del ultimo mes no cambia nada de lo que paso antes.
        double[] antes = [.. Enumerable.Repeat(100d, 24)], p = [.. Enumerable.Repeat(100d, 12)], real = [.. Enumerable.Repeat(100d, 12)];
        var uno = PronosticoInventario.Probar(antes, real, p, Primer, 20, 95);
        real[11] = 5000;
        Assert.Equal(uno[..11], PronosticoInventario.Probar(antes, real, p, Primer, 20, 95)[..11]);
    }

    [Fact]
    public void Un_articulo_sin_ventas_no_pide_nada()
        => Assert.All(PronosticoInventario.Probar(new double[12], new double[12], new double[12], Primer, 15, 95), m => Assert.Equal(PruebaMes.Cero, m));
}
