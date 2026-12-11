using Ecorex.Application.Pronosticos;
using Xunit;

namespace Ecorex.Application.Tests;

/// <summary>Los 16 metodos, la comparacion a ciegas y el semaforo (ADR-0234, Pronosticos ola 3).</summary>
public sealed class PronosticoMetodosTests
{
    /// <summary>Historias inventadas: con temporada y crecimiento, casi siempre en cero, y corta.</summary>
    private static readonly Dictionary<string, double[]> Historias = new()
    {
        ["temporada"] = [100, 125, 144, 154, 153, 143, 110, 95, 84, 84, 93, 112, 120, 145, 164, 174, 173, 146, 130, 115, 104, 104, 113, 115, 140, 165, 184, 194, 193, 166, 150, 135, 124, 124, 116, 136, 160, 184, 204, 214, 196, 186, 170, 155, 144, 144, 136, 156, 180, 204, 224, 217, 216, 206, 190, 174, 164, 147, 156, 175],
        ["espaciada"] = [2, 0, 0, 0, 10, 12, 0, 0, 0, 0, 11, 0, 0, 6, 0, 10, 0, 0, 0, 0, 9, 0, 2, 0, 0, 8, 0, 0, 0, 0, 7, 9, 0, 0, 0, 6, 0, 0, 0, 0],
        ["corta"] = [20, 32, 31, 30, 29, 28, 27, 39, 38, 37, 36, 35, 34, 33]
    };

    /// <summary>Los valores salen de correr el motor de la maqueta aprobada: el del producto tiene que dar lo mismo. -1: no aplica.</summary>
    [Theory]
    [InlineData("temporada", "mm", 165.500000, 165.500000, 165.500000)]
    [InlineData("temporada", "ses", 173.028177, 173.028177, 173.028177)]
    [InlineData("temporada", "holt", 169.643897, 173.107157, 175.993206)]
    [InlineData("temporada", "hd", 167.715332, 168.396980, 168.559798)]
    [InlineData("temporada", "theta", 194.592427, 198.352228, 182.652063)]
    [InlineData("temporada", "ari", 194.699446, 209.920154, 219.659859)]
    [InlineData("temporada", "hw", 193.958411, 203.626383, 191.256549)]
    [InlineData("temporada", "hwm", 193.860073, 207.369339, 187.503724)]
    [InlineData("temporada", "reg", 193.949445, 203.949445, 192.749445)]
    [InlineData("temporada", "des", 192.854124, 198.193383, 183.024910)]
    [InlineData("temporada", "sari", 197.822172, 207.822172, 192.768408)]
    [InlineData("temporada", "sn", 180.000000, 190.000000, 175.000000)]
    [InlineData("temporada", "cro", -1, -1, -1)]
    [InlineData("temporada", "sba", -1, -1, -1)]
    [InlineData("temporada", "tsb", -1, -1, -1)]
    [InlineData("temporada", "comb", 179.346655, 184.868527, 178.921230)]
    [InlineData("espaciada", "mm", 1.000000, 1.000000, 1.000000)]
    [InlineData("espaciada", "ses", 1.651818, 1.651818, 1.651818)]
    [InlineData("espaciada", "holt", 0.155283, 0.000000, 0.000000)]
    [InlineData("espaciada", "hd", 0.804688, 0.367727, 0.263354)]
    [InlineData("espaciada", "theta", 0.000000, 5.406544, 3.809711)]
    [InlineData("espaciada", "ari", 1.960784, 1.960784, 1.960784)]
    [InlineData("espaciada", "hw", 3.264384, 4.343502, 2.395761)]
    [InlineData("espaciada", "hwm", -1, -1, -1)]
    [InlineData("espaciada", "reg", 2.333332, 3.333332, 1.249999)]
    [InlineData("espaciada", "des", 0.000000, 3.506659, 1.855690)]
    [InlineData("espaciada", "sari", 0.000000, 0.000000, 0.000000)]
    [InlineData("espaciada", "sn", 0.000000, 0.000000, 0.000000)]
    [InlineData("espaciada", "cro", 2.360389, 2.360389, 2.360389)]
    [InlineData("espaciada", "sba", 2.183360, 2.183360, 2.183360)]
    [InlineData("espaciada", "tsb", 1.539098, 1.539098, 1.539098)]
    [InlineData("espaciada", "comb", 1.537887, 1.812720, 1.236852)]
    [InlineData("corta", "mm", 33.500000, 33.500000, 33.500000)]
    [InlineData("corta", "ses", 33.111110, 33.111110, 33.111110)]
    [InlineData("corta", "holt", 33.676706, 33.886088, 34.060573)]
    [InlineData("corta", "hd", 33.476673, 33.500833, 33.506603)]
    [InlineData("corta", "theta", 33.539681, 35.853967, 37.782538)]
    [InlineData("corta", "ari", -1, -1, -1)]
    [InlineData("corta", "hw", -1, -1, -1)]
    [InlineData("corta", "hwm", -1, -1, -1)]
    [InlineData("corta", "reg", -1, -1, -1)]
    [InlineData("corta", "des", -1, -1, -1)]
    [InlineData("corta", "sari", -1, -1, -1)]
    [InlineData("corta", "sn", 31.000000, 38.000000, 33.000000)]
    [InlineData("corta", "cro", -1, -1, -1)]
    [InlineData("corta", "comb", 32.821954, 34.624299, 33.417921)]
    public void Cada_metodo_da_lo_mismo_que_la_maqueta(string historia, string id, double p1, double p7, double p12)
    {
        var r = PronosticoMetodos.De(id)!.Calcular(Historias[historia], 12);
        Assert.NotEmpty(r.Nota);
        if (p1 < 0) { Assert.Null(r.P); return; }
        Assert.Equal(12, r.P!.Length);
        Assert.Equal(p1, r.P[0], 4);
        Assert.Equal(p7, r.P[6], 4);
        Assert.Equal(p12, r.P[11], 4);
    }

    [Theory]
    [InlineData("temporada", 12, "sari", 2.0486)]
    [InlineData("espaciada", 12, "holt", 111.0361)]
    [InlineData("corta", 3, "ses", 6.2053)]
    public void Gana_el_que_menos_se_equivoca_en_los_meses_escondidos(string historia, int oculto, string mejor, double error)
    {
        var r = PronosticoCalculo.Calcular(Historias[historia], PronosticoMetodos.Todos, 5, oculto);
        Assert.Equal(mejor, r.Metodo);
        Assert.Equal(error, r.Error!.Value, 3);
        Assert.Equal(16, r.Metodos.Count);
        // El pronostico final se hace con toda la historia, no con la recortada.
        Assert.Equal(PronosticoMetodos.De(mejor)!.Calcular(Historias[historia], 12).P, r.P);
    }

    [Fact]
    public void Hay_16_metodos_bien_descritos()
    {
        Assert.Equal(16, PronosticoMetodos.Todos.Count);
        Assert.Equal(16, PronosticoMetodos.Todos.Select(m => m.Id).Distinct().Count());
        Assert.All(PronosticoMetodos.Todos, m => Assert.Contains(m.Familia, PronosticoMetodos.Familias.Select(f => f.Nombre)));
        Assert.Equal(["mm", "sn"], PronosticoMetodos.Validos(["sn", "no-existe", "mm", "mm"]));
    }

    [Fact]
    public void Un_metodo_que_falla_no_tumba_a_los_demas()
    {
        PronosticoMetodo Falso(string id, Func<double[], int, MetodoResultado> f) => new(id, id, id, "", "", "", "", "", "mm", f);
        PronosticoMetodo[] metodos =
        [
            Falso("roto", (_, _) => throw new InvalidOperationException("prueba")),
            Falso("raro", (_, h) => new(Enumerable.Repeat(double.NaN, h).ToArray(), "")),
            PronosticoMetodos.De("mm")!
        ];
        var r = PronosticoCalculo.Calcular(Historias["temporada"], metodos, 5, 12);
        Assert.Equal("mm", r.Metodo);
        Assert.Equal((true, true, false), (r.Metodos[0].Fallo, r.Metodos[1].Fallo, r.Metodos[2].Fallo));
        Assert.Contains("roto, raro", r.Aviso);

        // Si todos fallan no hay pronostico. Nunca un cero de relleno.
        var nada = PronosticoCalculo.Calcular(Historias["temporada"], metodos[..2], 5, 12);
        Assert.Equal((null, null), (nada.Metodo, nada.P));
        Assert.NotNull(nada.Aviso);
    }

    [Fact]
    public void Con_poca_historia_se_dice_y_no_se_inventa()
    {
        var sinPrueba = PronosticoCalculo.Calcular([5, 8, 6, 7, 9, 8, 7, 8], PronosticoMetodos.Todos, 5, 12);
        Assert.NotNull(sinPrueba.P);
        Assert.Null(sinPrueba.Error);
        Assert.Contains("poca historia", sinPrueba.Aviso);

        var nada = PronosticoCalculo.Calcular([5, 8], PronosticoMetodos.Todos, 5, 12);
        Assert.Null(nada.P);
        Assert.Contains("2 meses", nada.Aviso);
    }

    /// <summary>Cualquier historia, por rara que sea: ningun metodo se rompe, da negativos ni numeros imposibles.</summary>
    [Fact]
    public void Ninguna_historia_rara_rompe_un_metodo()
    {
        var azar = new Random(7);
        List<double[]> raras = [[], [0], [5], new double[60], Enumerable.Repeat(7d, 60).ToArray(), [.. new double[59], 100], [100, .. new double[59]], Enumerable.Range(0, 60).Select(i => 1e9 * (i % 2)).ToArray()];
        for (var n = 1; n <= 80; n++) { raras.Add(Enumerable.Range(0, n).Select(_ => azar.NextDouble() < 0.3 ? 0 : azar.Next(1, 500) / 4d).ToArray()); }
        foreach (var y in raras)
        {
            var r = PronosticoCalculo.Calcular(y, PronosticoMetodos.Todos, 5, 12);
            Assert.DoesNotContain(r.Metodos, m => m.Fallo);
            Assert.All(r.Metodos.Where(m => m.P is not null).SelectMany(m => m.P!), v => Assert.True(v >= 0 && double.IsFinite(v)));
        }
    }

    [Fact]
    public void Predecir_puros_ceros_no_puede_ganar()
    {
        Assert.Null(PronosticoCalculo.Error([0, 0], [1, 1]));                  // no hubo ventas que comparar
        Assert.Null(PronosticoCalculo.Error([5, 5], [0, 0], [3, 4]));          // vendia y predijo cero
        Assert.Equal(20, PronosticoCalculo.Error([10, 10], [8, 12])!.Value, 6);
    }

    // ---- Semaforo ----

    private static readonly DateOnly Hoy = new(2026, 12, 11);

    [Theory]
    [InlineData(0, 0)]
    [InlineData(31, 31)]     // 1 por dia en diciembre: los 21 que faltan y 10 de enero
    [InlineData(5000, PronosticoSemaforo.MasDeUnAnio)]
    public void Alcanza_para_los_dias_que_dice_el_pronostico(int hay, double dias)
        => Assert.Equal(dias, PronosticoSemaforo.Alcanza(hay, Enumerable.Repeat(31d, 12).ToArray(), new DateOnly(2026, 12, 1), Hoy)!.Value, 3);

    [Fact]
    public void Un_mes_que_ya_paso_no_gasta()
    {
        // El pronostico empieza en octubre, pero hoy es 11 de diciembre: octubre y noviembre no cuentan.
        var p = new double[12];
        (p[0], p[1], p[2]) = (1000, 1000, 62);
        Assert.Equal(10, PronosticoSemaforo.Alcanza(20, p, new DateOnly(2026, 10, 1), Hoy)!.Value, 3);
        Assert.Null(PronosticoSemaforo.Alcanza(null, p, new DateOnly(2026, 10, 1), Hoy));
        Assert.Null(PronosticoSemaforo.Alcanza(5, [], new DateOnly(2026, 10, 1), Hoy));
    }

    [Theory]
    [InlineData(true, true, 10d, "Comprar ya")]
    [InlineData(true, true, 20d, "Pedir pronto")]
    [InlineData(true, true, 100d, "Bien")]
    [InlineData(true, true, 200d, "Sobra")]
    [InlineData(true, true, null, "Sin existencias")]
    [InlineData(true, false, null, "Listo")]
    [InlineData(false, true, 10d, "Sin pron\u00f3stico")]
    public void El_estado_sale_de_las_reglas(bool hay, bool con, double? dias, string estado)
        => Assert.Equal(estado, PronosticoSemaforo.De(hay, con, dias, 15, 30, 180).Texto);

    [Fact]
    public void Una_regla_apagada_no_marca()
        => Assert.Equal("Bien", PronosticoSemaforo.De(true, true, 3, null, null, null).Texto);

    // ---- Horario ----

    [Theory]
    [InlineData(PronosticoCada.Dia, 0, "12 5 * * *", "Todos los d\u00edas, 5:12 a. m.", "2026-12-12T10:12:00Z")]
    [InlineData(PronosticoCada.Semana, 1, "12 5 * * 1", "Cada lunes, 5:12 a. m.", "2026-12-14T10:12:00Z")]
    [InlineData(PronosticoCada.Mes, 5, "12 5 5 * *", "El d\u00eda 5 de cada mes, 5:12 a. m.", "2027-01-05T10:12:00Z")]
    public void El_horario_va_en_la_hora_de_la_empresa(PronosticoCada cada, int dia, string cron, string texto, string proxima)
    {
        var h = new PronosticoHorario(cada, dia, new TimeOnly(5, 12));
        Assert.Equal((cron, texto, h), (h.Cron(), h.Texto(), PronosticoHorario.De(cron)));
        var bogota = TimeZoneInfo.CreateCustomTimeZone("b", TimeSpan.FromHours(-5), "b", "b");
        var p = PronosticoHorario.Proxima(cron, DateTimeOffset.Parse("2026-12-11T12:00:00Z"), bogota)!.Value;
        Assert.Equal((DateTimeOffset.Parse(proxima), TimeSpan.Zero), (p, p.Offset));
    }
}
