using Ecorex.Application.PreciosTransferencia;

namespace Ecorex.Application.Tests;

/// <summary>ADR-0264: calculo puro de vencimientos, dias habiles, festivos y NIT de Precios de Transferencia.</summary>
public sealed class PtCalendarioTests
{
    // Listas de la maqueta aprobada: el calculo de la Ley 51 debe dar exactamente lo mismo.
    [Theory]
    [InlineData(2025, "01-01 01-06 03-24 04-17 04-18 05-01 06-02 06-23 06-30 07-20 08-07 08-18 10-13 11-03 11-17 12-08 12-25")]
    [InlineData(2026, "01-01 01-12 03-23 04-02 04-03 05-01 05-18 06-08 06-15 06-29 07-20 08-07 08-17 10-12 11-02 11-16 12-08 12-25")]
    [InlineData(2027, "01-01 01-11 03-22 03-25 03-26 05-01 05-10 05-31 06-07 07-05 07-20 08-07 08-16 10-18 11-01 11-15 12-08 12-25")]
    public void FestivosColombia_CoincidenConLaLista(int anio, string esperado)
        => Assert.Equal(esperado, string.Join(' ', PtCalendario.FestivosColombia(anio).Select(f => f.ToString("MM-dd"))));

    // AG 2025: del 9 al 22 de septiembre de 2026 segun el ultimo digito del NIT (D. 2229 de 2023).
    [Theory]
    [InlineData(1, 9)]
    [InlineData(2, 10)]
    [InlineData(3, 11)]
    [InlineData(4, 14)]
    [InlineData(5, 15)]
    [InlineData(6, 16)]
    [InlineData(7, 17)]
    [InlineData(8, 18)]
    [InlineData(9, 21)]
    [InlineData(0, 22)]
    public void Vencimiento_Ag2025_PorDigito(int digito, int dia)
        => Assert.Equal(new DateOnly(2026, 9, dia), PtCalendario.Vencimiento(digito, 2025, 9, 7, Festivos(2026)));

    [Fact]
    public void VencimientoCbc_Ag2025() => Assert.Equal(new DateOnly(2026, 12, 15), PtCalendario.VencimientoCbc(2025, 10, Festivos(2026)));

    [Fact]
    public void FestivoNuevo_CorreElVencimiento()
    {
        var f = Festivos(2027);
        Assert.Equal(new DateOnly(2027, 9, 9), PtCalendario.Vencimiento(1, 2026, 9, 7, f));
        f.Add(new DateOnly(2027, 9, 1));
        Assert.Equal(new DateOnly(2027, 9, 10), PtCalendario.Vencimiento(1, 2026, 9, 7, f));
    }

    [Fact]
    public void HitoRutIfe_TresDiasHabilesAntes()
        => Assert.Equal(new DateOnly(2026, 9, 4), PtCalendario.SumarHabiles(new DateOnly(2026, 9, 9), -3, Festivos(2026)));

    [Fact]
    public void HabilesEntre_NoCuentaFinesDeSemanaNiFestivos()
        => Assert.Equal(1, PtCalendario.HabilesEntre(new DateOnly(2026, 8, 6), new DateOnly(2026, 8, 10), Festivos(2026)));

    [Fact]
    public void NHabil_SinTantosDias_DevuelveNull() => Assert.Null(PtCalendario.NHabil(2026, 9, 30, Festivos(2026)));

    [Theory]
    [InlineData("800197268", 4)] // DIAN
    [InlineData("899.999.068", 1)] // Ecopetrol
    [InlineData("", null)]
    public void DigitoVerificacion_Modulo11(string nit, int? dv) => Assert.Equal(dv, PtCalendario.DigitoVerificacion(nit));

    [Theory]
    [InlineData("55.000", 55000)]
    [InlineData("55000", 55000)]
    [InlineData("52.374,5", 52374.5)]
    public void TryCifra_FormatoColombiano(string texto, double esperado)
    {
        Assert.True(PtCatalogo.TryCifra(texto, out var v));
        Assert.Equal((decimal)esperado, v);
    }

    [Theory]
    [InlineData("52374.00")] // ambiguo: no convertirlo en 5.237.400
    [InlineData("-5")]
    [InlineData("abc")]
    [InlineData("")]
    public void TryCifra_RechazaLoAmbiguo(string texto) => Assert.False(PtCatalogo.TryCifra(texto, out _));

    [Fact]
    public void TryPorcentaje_AceptaComaYPunto()
    {
        Assert.True(PtCatalogo.TryPorcentaje("0,12", out var a) && PtCatalogo.TryPorcentaje("0.12", out var b) && a == b && a == 0.12m);
    }

    private static HashSet<DateOnly> Festivos(int anio) => PtCalendario.FestivosColombia(anio).ToHashSet();
}
