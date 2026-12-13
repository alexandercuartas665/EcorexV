using Ecorex.Application.Historicos;
using Xunit;

namespace Ecorex.Application.Tests;

/// <summary>Meses en cero, semanas y columnas de existencias (ADR-0233).</summary>
public sealed class HistoricoResumenTests
{
    private static readonly DateOnly Enero = new(2025, 1, 1);

    /// <summary>Doce meses o mas con ventas de 10, 20, 30...; se quitan los indicados.</summary>
    private static List<HistoricoPunto> Meses(int cuantos, params int[] sin)
        => Enumerable.Range(0, cuantos).Where(i => !sin.Contains(i)).Select(i => new HistoricoPunto(Enero.AddMonths(i), (i + 1) * 10)).ToList();

    [Fact]
    public void Un_cero_entre_dos_meses_con_ventas_se_pregunta_y_se_sugiere_el_promedio()
    {
        var c = Assert.Single(HistoricoCeros.Buscar(Meses(24, 5)));
        Assert.Equal((new DateOnly(2025, 6, 1), 60m), (c.Mes, c.Sugerido)); // entre 50 y 70
    }

    [Theory]
    [InlineData(11, new[] { 5 })]              // muy poca historia
    [InlineData(24, new int[0])]               // ningun cero
    [InlineData(24, new[] { 5, 6 })]           // dos seguidos: no es la regla de ejemplo
    [InlineData(24, new[] { 2, 5, 9, 14 })]    // mas del 15% en cero: en este articulo es lo normal
    [InlineData(24, new[] { 0, 23 })]          // los extremos no estan entre dos meses
    [InlineData(0, new int[0])]
    public void Lo_que_no_se_pregunta(int meses, int[] sin) => Assert.Empty(HistoricoCeros.Buscar(Meses(meses, sin)));

    [Theory]
    [InlineData("2026-12-07", "2026-12-07")] // lunes
    [InlineData("2026-12-13", "2026-12-07")] // domingo
    [InlineData("2027-01-01", "2026-12-28")] // la semana cruza el anio
    public void La_semana_empieza_el_lunes(string fecha, string lunes)
        => Assert.Equal(DateOnly.Parse(lunes), HistoricoResumen.Inicio(HistoricoPor.Semana, DateOnly.Parse(fecha)));

    [Fact]
    public void Las_columnas_de_un_archivo_de_existencias_se_reconocen()
    {
        var c = ExistenciaPapeles.Sugerir(["C\u00f3digo", "Almac\u00e9n", "Stock", "En tr\u00e1nsito", "Fecha llegada", "Fecha corte", "Nota"]);
        Assert.Equal(("C\u00f3digo", "Almac\u00e9n", "Stock", "En tr\u00e1nsito", "Fecha llegada", "Fecha corte"),
            (c["articulo"], c["bodega"], c["existencias"], c["camino"], c["llega"], c["fecha"]));
        Assert.Equal(["Art\u00edculo", "Existencias"], new ExistenciaMapeo().Faltantes());
    }
}
