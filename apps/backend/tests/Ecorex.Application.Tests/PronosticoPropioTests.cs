using System.Diagnostics;
using Ecorex.Application.Pronosticos;

namespace Ecorex.Application.Tests;

public class PronosticoPropioTests
{
    /// <summary>Articulos inventados con temporada: diciembre vende el doble y cada uno tiene su nivel y su ruido.</summary>
    private static List<double[]> Inventados(int articulos, int meses, int semilla = 7)
    {
        var r = new Random(semilla);
        var l = new List<double[]>();
        for (var a = 0; a < articulos; a++)
        {
            var nivel = 20 + r.Next(200);
            var crece = (r.NextDouble() - 0.4) * 0.01;
            l.Add([.. Enumerable.Range(0, meses).Select(i => Math.Round(Math.Max(0, nivel * (1 + crece * i) * (i % 12 == 11 ? 2 : i % 12 == 0 ? 0.7 : 1) * (0.85 + r.NextDouble() * 0.3))))]);
        }
        return l;
    }

    [Fact]
    public void Aprende_con_todos_los_articulos_y_predice_cada_uno()
    {
        var series = Inventados(120, 60);
        var reloj = Stopwatch.StartNew();
        // Las 60 series empiezan en enero y terminan en diciembre: lo que sigue es enero (0).
        var e = PronosticoPropio.Entrenar(series, 0, 5);
        Assert.True(reloj.Elapsed < TimeSpan.FromSeconds(60), $"Tardo {reloj.Elapsed}");
        Assert.Null(e.NoAlcanza);
        Assert.Equal(120, e.Articulos);
        Assert.True(e.Ejemplos >= PronosticoPropio.MinimoEjemplos);
        Assert.Equal(81, e.Curva.Length); // al empezar y despues de cada una de las 80 rondas
        Assert.InRange(e.Rondas, 0, 80);
        Assert.True(e.Curva[e.Rondas] <= e.Curva[0]); // nunca queda peor que el promedio del que parte
        Assert.Equal(PronosticoPropio.Senales.Count, e.Importancia.Count);
        if (e.Rondas > 0) { Assert.Equal(100, e.Importancia.Sum(x => x.Peso), 0); }

        var p = e.Predecir(series[0], 12, 0)!;
        Assert.Equal(12, p.Length);
        Assert.All(p, v => Assert.True(v >= 0 && double.IsFinite(v)));
        Assert.True(p[11] > p[0] * 1.5); // diciembre vende mucho mas que enero
    }

    [Fact]
    public void Con_poca_historia_no_entrena_ni_inventa()
    {
        var e = PronosticoPropio.Entrenar(Inventados(2, 20), 0, 5);
        Assert.NotNull(e.NoAlcanza);
        Assert.Null(e.Predecir(Inventados(1, 30)[0], 12, 0));
    }

    [Fact]
    public void Entrenar_dos_veces_da_lo_mismo()
    {
        var series = Inventados(60, 48, 3);
        var a = PronosticoPropio.Entrenar(series, 5, 4);
        var b = PronosticoPropio.Entrenar(series, 5, 4);
        Assert.Equal(a.Curva, b.Curva);
        Assert.Equal(a.Predecir(series[3], 6, 5), b.Predecir(series[3], 6, 5));
    }

    [Fact]
    public void Un_articulo_sin_un_anio_de_ventas_no_tiene_pronostico_propio()
    {
        var e = PronosticoPropio.Entrenar(Inventados(80, 48), 0, 5);
        Assert.Null(e.Predecir([1, 2, 3, 4, 5], 12, 0));
        Assert.Null(e.Predecir(new double[24], 12, 0));
    }
}
