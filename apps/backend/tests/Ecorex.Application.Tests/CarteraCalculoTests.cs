using Ecorex.Application.Pronosticos;
using Xunit;

namespace Ecorex.Application.Tests;

/// <summary>Cuando pagaria cada cliente (ADR-0242): por como ha pagado antes, sin tocar nada.</summary>
public sealed class CarteraCalculoTests
{
    private static readonly DateOnly Hoy = new(2026, 12, 11);

    /// <summary>Facturas pagadas de un cliente, cada una con su atraso en dias.</summary>
    private static IEnumerable<CarteraFactura> Pagadas(string cliente, params int[] atrasos)
        => atrasos.Select((d, i) => new CarteraFactura(cliente, $"{cliente}-{i}", 100, null, Hoy.AddDays(-200 + i * 10), Hoy.AddDays(-200 + i * 10 + d)));

    [Fact]
    public void Un_cliente_que_siempre_se_atrasa_pagaria_tarde_y_con_riesgo_alto()
    {
        var abierta = new CarteraFactura("Roble", "FV-1", 5000, null, Hoy.AddDays(10), null);
        var p = Assert.Single(CarteraCalculo.Predecir([.. Pagadas("Roble", 20, 25, 30, 22, 28), abierta], Hoy));
        Assert.Equal(abierta.Vence.AddDays(25), p.Pagaria);
        Assert.True(p.Desde <= p.Pagaria && p.Pagaria <= p.Hasta);
        Assert.Equal(CarteraCalculo.MuyProbable, p.Estado);
        Assert.False(p.Poca);
        Assert.Equal([28, 22, 30, 25, 20], p.Atrasos);
    }

    [Fact]
    public void Un_cliente_puntual_pagaria_a_tiempo_y_uno_nuevo_se_parece_a_todos()
    {
        var p = CarteraCalculo.Predecir([.. Pagadas("Andes", -2, 0, -1, 0), .. Pagadas("Ceiba", 10, 12, 8),
            new("Andes", "FV-2", 900, null, Hoy.AddDays(5), null), new("Nuevo", "FV-3", 700, null, Hoy.AddDays(5), null)], Hoy);
        var andes = p.Single(x => x.F.Cliente == "Andes");
        Assert.Equal(CarteraCalculo.ATiempo, andes.Estado);
        Assert.True(andes.Pagaria <= andes.F.Vence);
        var nuevo = p.Single(x => x.F.Cliente == "Nuevo");
        Assert.True(nuevo.Poca);
        Assert.Empty(nuevo.Atrasos);
    }

    [Fact]
    public void Una_factura_ya_vencida_no_se_paga_en_el_pasado()
    {
        var f = new CarteraFactura("Roble", "FV-9", 100, null, Hoy.AddDays(-40), null);
        var p = Assert.Single(CarteraCalculo.Predecir([.. Pagadas("Roble", 5, 6, 7), f], Hoy));
        Assert.Equal(CarteraCalculo.Vencida, p.Estado);
        Assert.Equal(1, p.Riesgo);
        Assert.True(p.Pagaria >= Hoy);
        Assert.Equal(f.Vence.AddDays(40 + CarteraCalculo.DiasSiYaVencio), p.Pagaria);
    }

    [Fact]
    public void Las_semanas_juntan_lo_que_vence_y_lo_que_se_pagaria()
    {
        var p = CarteraCalculo.Predecir([.. Pagadas("A", 14, 14, 14), new("A", "X", 300, null, Hoy.AddDays(1), null), new("A", "Y", 200, null, Hoy.AddDays(100), null)], Hoy);
        var s = CarteraCalculo.Semanas(p, Hoy);
        Assert.Equal(8, s.Count);
        Assert.Equal((300m, 0m), (s[0].Vence, s[0].Pagaria));
        Assert.Equal(300m, s[2].Pagaria);
        Assert.Equal((200m, 200m), (s[7].Vence, s[7].Pagaria));
        Assert.Equal(500m, s.Sum(x => x.Vence));
    }
}
