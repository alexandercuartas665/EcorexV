using Ecorex.Application.Pronosticos;
using Xunit;

namespace Ecorex.Application.Tests;

/// <summary>La simulacion a ciegas y la mezcla de los mejores (ADR-0235, Pronosticos ola 4).</summary>
public sealed class PronosticoMezclaTests
{
    // ---- Los errores coinciden con un calculo hecho aparte ----

    private static readonly int[] Temporada = [0, 10, 25, 40, 30, 15, 0, -10, -20, -25, -15, -5];
    private static readonly Dictionary<string, double[]> Articulos = new()
    {
        ["A"] = [.. Enumerable.Range(0, 60).Select(i => 100d + 2 * i + Temporada[i % 12] + i * 7 % 5)],
        ["B"] = [.. Enumerable.Range(0, 45).Select(i => 5d * (40 + i * 13 % 11 + i % 3 * 4))],
        ["C"] = [.. Enumerable.Range(0, 30).Select(i => 9d + i % 4)]
    };

    /// <summary>Cuatro metodos que se pueden revisar a mano. Toman el lugar de otros del catalogo.</summary>
    private static readonly PronosticoMetodo[] Sencillos =
    [
        Falso("ses", (y, h) => Enumerable.Repeat(y[^1], h)),
        Falso("mm", (y, h) => Enumerable.Repeat(y.Average(), h)),
        Falso("sn", (y, h) => Enumerable.Range(0, h).Select(k => y[y.Length - 12 + k % 12])),
        Falso("holt", (y, h) => Enumerable.Range(1, h).Select(k => y[^1] + (y[^1] - y[0]) / (y.Length - 1) * k))
    ];

    /// <summary>Los numeros salen de docs/pronosticos/verificacion/mezcla.py, escrito aparte en otro lenguaje.</summary>
    [Theory]
    [InlineData(12, 5, "A", "holt,ses,sn", 7.907815, 9.283196, 28.202115, 11.202507, 7.854756, 187.326241, 200.914894)]
    [InlineData(12, 5, "B", "holt,ses,sn", 14.526158, 17.667238, 8.747856, 7.718696, 24.431818, 272.552083, 295.625000)]
    [InlineData(12, 5, "C", "holt,ses,sn", 6.535948, 9.523810, 9.523810, 0.000000, 10.084034, 10.352941, 10.235294)]
    [InlineData(6, 3, "A", "holt,sn,ses", 3.837719, 9.539474, 12.801535, 11.759868, 13.733553, 211.476190, 217.190476)]
    [InlineData(6, 3, "B", "sn,ses", 11.937716, 20.415225, 7.439446, 8.996540, 22.906574, 270.000000, 287.500000)]
    [InlineData(6, 3, "C", "sn,ses,holt", 13.518651, 18.032787, 9.836066, 0.000000, 22.523165, 11.043478, 11.594203)]
    [InlineData(18, 2, "A", "holt,ses,sn", 4.908991, 8.604523, 18.257033, 16.050745, 13.105830, 186.898551, 203.840580)]
    [InlineData(18, 2, "B", "holt,ses,sn", 12.762496, 14.965986, 8.163265, 8.049887, 22.715173, 267.391304, 291.376812)]
    [InlineData(18, 2, "C", "holt,ses,sn", 18.651758, 15.508021, 9.625668, 0.000000, 40.447253, 11.090909, 12.969697)]
    public void Los_errores_y_la_mezcla_coinciden_con_un_calculo_hecho_aparte(int oculto, int anios, string articulo, string tres, double mezcla, double ultimo, double promedio, double anio, double recta, double primero, double final)
    {
        var y = Articulos[articulo];
        var vecinos = PronosticoCiegas.Vecinos(Articulos.Select(a => (a.Key, a.Value)), Sencillos, anios, oculto);
        var s = PronosticoCiegas.Simular(y, Sencillos, anios, oculto, vecinos);

        Assert.Equal((y.Length - oculto, oculto), (s.Visto.Length, s.Real.Length));
        double E(string id) => PronosticoCalculo.Error(s.Real, s.Metodos.Single(m => m.Id == id).P!, s.Visto)!.Value;
        Assert.Equal(ultimo, E("ses"), 4);
        Assert.Equal(promedio, E("mm"), 4);
        Assert.Equal(anio, E("sn"), 4);
        Assert.Equal(recta, E("holt"), 4);

        var m = PronosticoMezcla.Mezclar(s.Visto, Sencillos, anios, oculto, PronosticoMezcla.Examinar(s.Visto, Sencillos, anios), vecinos)!;
        Assert.Equal(tres, string.Join(',', m.De));
        Assert.Equal(mezcla, E(PronosticoMezcla.Id), 4);
        Assert.Equal(primero, m.P[0], 4);
        Assert.Equal(final, m.P[^1], 4);

        // Y el calculo de verdad mide igual que la simulacion.
        var c = PronosticoCalculo.Calcular(y, Sencillos, anios, oculto);
        Assert.All(c.Metodos, x => Assert.Equal(E(x.Id), x.Error!.Value, 9));
    }

    // ---- Ningun metodo ve los meses escondidos ----

    [Fact]
    public void Ningun_metodo_recibe_un_mes_escondido()
    {
        // Los meses escondidos llevan numeros enormes: si alguno llega a un metodo, se nota.
        const double Secreto = 1_000_000;
        var visto = new List<double>();
        var espias = PronosticoMetodos.Todos.Select(m => m with { Calcular = (y, h) => { lock (visto) { visto.AddRange(y); } return m.Calcular(y, h); } }).ToList();
        for (var oculto = PronosticoCiegas.MinimoOculto; oculto <= PronosticoCiegas.MaximoOculto; oculto++)
        {
            double[] Con(double[] y) => [.. y.Select((v, i) => i >= y.Length - oculto ? Secreto + i : v)];
            var todos = Articulos.Select(a => (a.Key, Y: Con(a.Value))).ToList();
            visto.Clear();
            var vecinos = PronosticoCiegas.Vecinos(todos, espias, 5, oculto);
            foreach (var (_, y) in todos.Where(a => a.Y.Length > oculto)) { PronosticoCiegas.Simular(y, espias, 5, oculto, vecinos); }
            Assert.NotEmpty(visto);
            Assert.DoesNotContain(visto, v => v >= Secreto);
        }
    }

    [Fact]
    public void Cambiar_lo_escondido_no_cambia_ningun_pronostico()
    {
        var azar = new Random(7);
        for (var oculto = PronosticoCiegas.MinimoOculto; oculto <= PronosticoCiegas.MaximoOculto; oculto += 3)
        {
            var antes = Todo(Articulos.ToDictionary(a => a.Key, a => a.Value));
            var despues = Todo(Articulos.ToDictionary(a => a.Key, a => (double[])[.. a.Value.Select((v, i) => i >= a.Value.Length - oculto ? azar.Next(0, 900) : v)]));
            Assert.Equal(antes, despues);

            string Todo(Dictionary<string, double[]> l)
            {
                var vecinos = PronosticoCiegas.Vecinos(l.Select(a => (a.Key, a.Value)), PronosticoMetodos.Todos, 5, oculto);
                return string.Join('|', l.SelectMany(a => PronosticoCiegas.Simular(a.Value, PronosticoMetodos.Todos, 5, oculto, vecinos).Metodos).Select(m => $"{m.Id}:{m.Nota}:{(m.P is null ? "-" : string.Join(',', m.P))}"));
            }
        }
    }

    [Fact]
    public void Lo_que_mide_el_calculo_tampoco_mira_lo_escondido()
    {
        var y = Articulos["A"];
        double[] otra = [.. y[..^12], .. Enumerable.Repeat(5d, 12)];
        var (a, b) = (PronosticoCalculo.Calcular(y, PronosticoMetodos.Todos, 5, 12), PronosticoCalculo.Calcular(otra, PronosticoMetodos.Todos, 5, 12));
        Assert.Equal(a.Metodos.Select(m => m.Ciegas is null ? "-" : string.Join(',', m.Ciegas)), b.Metodos.Select(m => m.Ciegas is null ? "-" : string.Join(',', m.Ciegas)));
        Assert.NotEqual(a.Error, b.Error); // lo que cambia es la nota, no la respuesta
    }

    // ---- La mezcla ----

    [Fact]
    public void La_mezcla_es_el_promedio_de_los_mejores_y_respeta_lo_que_no_aplica()
    {
        var y = Articulos["A"];
        var notas = PronosticoMezcla.Examinar(y, PronosticoMetodos.Todos, 5);
        var nadie = new double?[PronosticoMetodos.Todos.Count];
        var m = PronosticoMezcla.Mezclar(y, PronosticoMetodos.Todos, 5, 12, notas, nadie)!;
        Assert.InRange(m.De.Distinct().Count(), 1, PronosticoMezcla.Cuantos);
        var uno = m.De.Select(id => PronosticoMetodos.De(id)!.Calcular(y, 12).P!).ToList();
        for (var i = 0; i < 12; i++) { Assert.Equal(uno.Average(p => p[i]), m.P[i], 9); }
        Assert.DoesNotContain(m.De, id => id is "cro" or "sba" or "tsb"); // se vende todos los meses

        // Con dos alcanza; con uno, no hay que mezclar. Sin examenes ni vecinos, tampoco.
        Assert.Equal(2, PronosticoMezcla.Mezclar(y, Sencillos[..2], 5, 12, [new(10, 100, 1), new(12, 100, 1)], new double?[2])!.De.Count);
        Assert.Null(PronosticoMezcla.Mezclar(y, Sencillos[..1], 5, 12, PronosticoMezcla.Examinar(y, Sencillos[..1], 5), new double?[1]));
        Assert.Null(PronosticoMezcla.Mezclar(Articulos["C"], Sencillos, 5, 12, PronosticoMezcla.Examinar(Articulos["C"], Sencillos, 5), new double?[4]));

        // Si el mejor le saca mucha ventaja a los demas, queda solo. Hasta 1,5 veces su error, entran.
        double[] fija = [.. Enumerable.Range(0, 60).Select(i => 100d + Temporada[i % 12])];
        Assert.Equal(["sn"], PronosticoMezcla.Mezclar(fija, Sencillos, 5, 12, PronosticoMezcla.Examinar(fija, Sencillos, 5), new double?[4])!.De);
        Examen[] casi = [new(150, 1000, 3), new(100, 1000, 3), new(151, 1000, 3), new(150, 1000, 3)];
        Assert.Equal(["mm", "ses", "holt"], PronosticoMezcla.Mezclar(y, Sencillos, 5, 12, casi, new double?[4])!.De);
        casi[0] = new(151, 1000, 3);
        Assert.Equal(["mm", "holt"], PronosticoMezcla.Mezclar(y, Sencillos, 5, 12, casi, new double?[4])!.De);

        // Uno que se rompe o que dice puros ceros no entra, aunque a los demas articulos les haya ido bien con el.
        PronosticoMetodo[] malos = [Falso("hw", (_, _) => throw new InvalidOperationException()), Falso("ari", (_, h) => new double[h]), .. Sencillos];
        var z = PronosticoMezcla.Mezclar(y, malos, 5, 12, PronosticoMezcla.Examinar(y, malos, 5), [0.001, 0.001, null, null, null, null])!;
        Assert.DoesNotContain(z.De, id => id is "hw" or "ari");
    }

    [Fact]
    public void Solo_pesan_los_vecinos_que_mas_venden()
    {
        var muchos = Enumerable.Range(0, PronosticoMezcla.MaximoVecinos + 5).Select(i => ($"ART-{i:000}", (double)i, new[] { new Examen(i < 5 ? 900 : 10, 100, 3) }));
        Assert.Equal(0.1, PronosticoMezcla.Vecinos(muchos, 1)[0]!.Value, 9);
        Assert.Null(PronosticoMezcla.Vecinos([("X", 9, [default])], 1)[0]);

        Assert.Equal(0.2, PronosticoMezcla.Nota(new(20, 100, 3), null));
        Assert.Equal(0.5, PronosticoMezcla.Nota(default, 0.5));
        Assert.Equal((0.2 * 3 + 0.5 * 2) / 5, PronosticoMezcla.Nota(new(20, 100, 3), 0.5)!.Value, 9);
        Assert.Null(PronosticoMezcla.Nota(default, null));
    }

    [Theory]
    [InlineData(16, 0)]
    [InlineData(17, 3)]
    [InlineData(30, 16)]
    [InlineData(60, 24)]
    public void Cuanto_se_puede_esconder(int meses, int tope) => Assert.Equal(tope, PronosticoCiegas.Tope(meses));

    [Fact]
    public void Los_textos()
    {
        Assert.Equal("Holt, Theta y ARIMA", PronosticoMezcla.Nombres(["holt", "theta", "ari"]));
        Assert.Equal("Mezcla", PronosticoMetodos.De("mez")!.Corto);
        Assert.Empty(PronosticoMetodos.Validos(["mez"])); // no se elige en el asistente: sale de los demas
        Assert.Equal(10, PronosticoCiegas.Sesgo([10, 10], [12, 10])!.Value, 9);
        Assert.Equal(-50, PronosticoCiegas.Sesgo([10, 10], [5, 5])!.Value, 9);
        Assert.Null(PronosticoCiegas.Sesgo([0], [5]));
    }

    private static PronosticoMetodo Falso(string id, Func<double[], int, IEnumerable<double>> f) => PronosticoMetodos.De(id)! with { Calcular = (y, h) => new([.. f(y, h)], "prueba") };
}
