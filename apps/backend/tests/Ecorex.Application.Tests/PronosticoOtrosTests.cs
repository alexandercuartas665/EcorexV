using Ecorex.Application.Pronosticos;
using Ecorex.Domain.Entities;
using Xunit;
using E = Ecorex.Application.Pronosticos.PronosticoEstados;
using S = Ecorex.Application.Pronosticos.PronosticoSemaforo;

namespace Ecorex.Application.Tests;

/// <summary>Presupuesto, redes, produccion, ropa, ferreteria y medicamentos (ADR-0237). Las cuentas se pueden hacer a mano.</summary>
public sealed class PronosticoOtrosTests
{
    private static readonly DateOnly Hoy = new(2026, 12, 11);

    // ---- Presupuesto: lo previsto contra lo aprobado ----

    [Theory]
    [InlineData(108.1, 100, 8.1, "Se pasa")]
    [InlineData(108, 100, 8.0, "Vigilar")]   // justo en el 8% todavia es vigilar
    [InlineData(103.5, 100, 3.5, "Vigilar")]
    [InlineData(103, 100, 3.0, "En l\u00ednea")]
    [InlineData(80, 100, -20.0, "En l\u00ednea")] // gastar menos no avisa
    public void Presupuesto(double previsto, double aprobado, double diferencia, string estado)
    {
        var d = PronosticoOtros.Diferencia((decimal)previsto, (decimal)aprobado);
        Assert.Equal(diferencia, d);
        Assert.Equal(estado, PronosticoOtros.EstadoPresupuesto(d, PronosticoOpciones.Ejemplo(PronosticoTipo.Presupuesto)).Texto);
    }

    [Fact]
    public void Sin_presupuesto_aprobado_no_hay_diferencia()
    {
        Assert.Null(PronosticoOtros.Diferencia(500, null));
        Assert.Null(PronosticoOtros.Diferencia(500, 0));
        Assert.Same(E.SinPresupuesto, PronosticoOtros.EstadoPresupuesto(null, PronosticoOpciones.Ejemplo(PronosticoTipo.Presupuesto)));
    }

    // ---- Redes: el proximo anio contra el ultimo ----

    [Theory]
    [InlineData(94, 100, -6.0, "Cayendo")]
    [InlineData(95, 100, -5.0, "Estable")]
    [InlineData(108, 100, 8.0, "Estable")]
    [InlineData(109, 100, 9.0, "Creciendo")]
    public void Redes(double proximos, double ultimos, double cambio, string estado)
    {
        var c = PronosticoOtros.Cambio((decimal)proximos, (decimal)ultimos);
        Assert.Equal(cambio, c);
        Assert.Equal(estado, PronosticoOtros.EstadoRedes(c, PronosticoOpciones.Ejemplo(PronosticoTipo.Redes)).Texto);
    }

    [Fact]
    public void Redes_sin_historia_no_se_compara() => Assert.Null(PronosticoOtros.Cambio(50, 0));

    // ---- Produccion: el proximo mes contra la capacidad ----

    [Theory]
    [InlineData(101, 100, "No alcanza")]
    [InlineData(100, 100, "Al l\u00edmite")]
    [InlineData(86, 100, "Al l\u00edmite")]
    [InlineData(85, 100, "Alcanza")]
    [InlineData(45, 100, "Alcanza")]
    [InlineData(44, 100, "Capacidad libre")]
    public void Produccion(double mes, double capacidad, string estado)
        => Assert.Equal(estado, PronosticoOtros.EstadoProduccion(PronosticoOtros.Uso((decimal)mes, (decimal)capacidad), new PronosticoOpciones()).Texto);

    [Fact]
    public void Produccion_sin_capacidad() => Assert.Same(E.SinCapacidad, PronosticoOtros.EstadoProduccion(PronosticoOtros.Uso(80, null), new PronosticoOpciones()));

    // ---- Ferreteria: empaques y dinero quieto ----

    [Theory]
    [InlineData(23, 10, 30)]
    [InlineData(30, 10, 30)]
    [InlineData(0.5, 12, 12)]
    [InlineData(0, 10, 0)]
    public void La_compra_sube_al_empaque_completo(double sugerida, double empaque, double queda)
        => Assert.Equal((decimal)queda, PronosticoOtros.Redondear((decimal)sugerida, (decimal)empaque));

    [Fact]
    public void Sin_empaque_la_compra_queda_igual() => Assert.Equal(23m, PronosticoOtros.Redondear(23, null));

    [Fact]
    public void El_pedido_minimo_sube_la_compra_pero_no_la_inventa()
        => Assert.Equal((50m, 60m, 70m, 0m), (PronosticoOtros.Redondear(23, null, 50), PronosticoOtros.Redondear(23, 12, 50), PronosticoOtros.Redondear(70, null, 50), PronosticoOtros.Redondear(0, 12, 50)));

    [Theory]
    [InlineData(10, 181, true)]
    [InlineData(10, 180, false)]
    [InlineData(0, 400, false)]   // sin existencias no hay dinero quieto
    public void Dinero_quieto(double hay, int sinVender, bool quieto)
        => Assert.Equal(quieto, PronosticoOtros.Quieto((decimal)hay, Hoy.AddDays(-sinVender), Hoy, new PronosticoOpciones()));

    [Fact]
    public void Sin_fecha_de_la_ultima_venta_no_se_sabe() => Assert.False(PronosticoOtros.Quieto(5, null, Hoy, new PronosticoOpciones()));

    // ---- Ropa: tallas y rebajas ----

    [Theory]
    [InlineData("CAMISA-01/M", "/", "CAMISA-01")]
    [InlineData("CAMISA-01 / XL", "/", "CAMISA-01")]
    [InlineData("JEAN-22-32", "-", "JEAN-22")]
    [InlineData("GORRA", "/", "GORRA")]
    public void La_referencia_es_el_codigo_sin_la_talla(string articulo, string separador, string referencia)
        => Assert.Equal(referencia, PronosticoOtros.Referencia(articulo, separador));

    [Fact]
    public void Una_talla_que_no_alcanza()
    {
        var o = new PronosticoOpciones();
        Assert.Same(E.FaltanTallas, PronosticoOtros.Ropa(S.ComprarYa, true, 5, o));
        Assert.Same(E.ReponerYa, PronosticoOtros.Ropa(S.ComprarYa, false, 5, o));
        Assert.Same(E.Rebajar, PronosticoOtros.Ropa(S.Bien, true, 151, o));
        Assert.Same(E.Rebajar, PronosticoOtros.Ropa(S.Sobra, true, 400, o));
        Assert.Same(S.Bien, PronosticoOtros.Ropa(S.Bien, true, 150, o));
        Assert.Same(S.PedirPronto, PronosticoOtros.Ropa(S.PedirPronto, true, 20, o));
    }

    // ---- Medicamentos: lo que se venceria antes de venderse ----

    [Fact]
    public void Sale_primero_lo_que_vence_primero()
    {
        double[] p = [30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30];
        // Del 11 al 31 de diciembre se venden 30 * 21 / 31 = 20.32: del lote de 50 se vencen 29.68.
        // Hasta junio se venden 20.32 + 5 * 30 = 170.32: el lote de 100 se vende entero.
        var (vencera, proximo) = PronosticoOtros.Vencera([new(100, new DateOnly(2027, 6, 1)), new(50, new DateOnly(2027, 1, 1))], p, new DateOnly(2026, 12, 1), Hoy);
        Assert.Equal(29.68m, vencera);
        Assert.Equal(new DateOnly(2027, 1, 1), proximo);
    }

    [Fact]
    public void Un_lote_ya_vencido_se_pierde_entero()
    {
        var (vencera, proximo) = PronosticoOtros.Vencera([new(12, new DateOnly(2026, 12, 1)), new(40, new DateOnly(2028, 1, 1))], [10, 10], new DateOnly(2026, 12, 1), Hoy);
        Assert.Equal(12m, vencera);
        Assert.Equal(new DateOnly(2028, 1, 1), proximo);
    }

    [Fact]
    public void Por_vencer_solo_si_lo_que_sirve_alcanza()
    {
        Assert.Same(E.PorVencer, PronosticoOtros.Medicamento(S.Bien, 3));
        Assert.Same(S.ComprarYa, PronosticoOtros.Medicamento(S.ComprarYa, 3));
        Assert.Same(S.Bien, PronosticoOtros.Medicamento(S.Bien, 0));
    }

    // ---- Las reglas del modelo ----

    [Fact]
    public void Un_modelo_de_antes_trae_las_reglas_de_ejemplo()
    {
        Assert.Equal((3d, 8d), (PronosticoOpciones.De(PronosticoTipo.Presupuesto, "{}").Aviso1, PronosticoOpciones.De(PronosticoTipo.Presupuesto, "{}").Aviso2));
        var o = new PronosticoOpciones { Capacidad = 90, Separador = "-" };
        Assert.Equal(o, PronosticoOpciones.De(PronosticoTipo.Produccion, o.Json()));
    }

    [Fact]
    public void Reglas_que_no_tienen_sentido()
    {
        Assert.NotNull(new PronosticoOpciones { Aviso1 = 8, Aviso2 = 3 }.Validar(PronosticoTipo.Presupuesto));
        Assert.Null(new PronosticoOpciones { Aviso1 = 8, Aviso2 = 3 }.Validar(PronosticoTipo.Redes)); // en redes son dos avisos distintos
        Assert.NotNull(new PronosticoOpciones { Capacidad = 0 }.Validar(PronosticoTipo.Produccion));
        Assert.NotNull(new PronosticoOpciones { Separador = " " }.Validar(PronosticoTipo.Ropa));
        Assert.NotNull(new PronosticoOpciones { QuietoDias = 3 }.Validar(PronosticoTipo.Ferreteria));
        Assert.Null(new PronosticoOpciones().Validar(PronosticoTipo.Medicamentos));
    }

    [Fact]
    public void Un_escenario_mueve_las_ventas_y_la_demanda_con_el_error_del_articulo_hasta_un_tope()
    {
        var q = new PronosticoQueSi("x", 20, 15, PronosticoDemanda.Esperada);
        Assert.Equal(1.2, q.Factor(30), 6);
        Assert.Equal(1.2 * 0.9, (q with { Demanda = PronosticoDemanda.Baja }).Factor(10), 6);
        Assert.Equal(1.2 * 1.4, (q with { Demanda = PronosticoDemanda.Alta }).Factor(90), 6);
        Assert.Equal("Ventas +20%, Entrega 15 d\u00edas m\u00e1s", q.Texto());
        Assert.Equal("Sin cambios", PronosticoQueSi.Hoy.Texto());
        Assert.Null(PronosticoQueSi.Hoy.Validar());
        Assert.NotNull((q with { Ventas = -60 }).Validar());
        Assert.NotNull((q with { Nombre = " " }).Validar());
    }
}