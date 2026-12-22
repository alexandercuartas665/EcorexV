using Ecorex.Application.Automatizaciones.ConciliacionDian;

namespace Ecorex.Application.Tests;

/// <summary>
/// Filtro de fechas del Buzon de facturas (y de las listas del conciliador): la fecha de emision se guarda como
/// medianoche UTC del dia y el filtro llega como fecha local de Bogota (-05:00). El rango debe ser por dia
/// calendario: "desde 15/12 hasta 15/12" trae solo las del 15, ni una del 14 ni del 16.
/// </summary>
public class ConciliacionDianFiltroFechaTests
{
    private static readonly TimeSpan Bogota = TimeSpan.FromHours(-5);

    private static DateTimeOffset Emision(int dia) => new(2026, 12, dia, 0, 0, 0, TimeSpan.Zero);

    // Lo que arma la pagina: DateTimeOffset.TryParse("2026-12-15") en el servidor (zona Bogota).
    private static DateTimeOffset Desde(int dia) => new(2026, 12, dia, 0, 0, 0, Bogota);

    // "Hasta" incluye todo el dia: +1 dia - 1 tick.
    private static DateTimeOffset Hasta(int dia) => Desde(dia).AddDays(1).AddTicks(-1);

    [Fact]
    public void MismoDia_TraeLasDeEseDia()
    {
        Assert.True(ConciliacionDianService.EnRangoDeFechas(Emision(15), Desde(15), Hasta(15)));
    }

    [Fact]
    public void MismoDia_NoTraeElDiaAnteriorNiElSiguiente()
    {
        Assert.False(ConciliacionDianService.EnRangoDeFechas(Emision(14), Desde(15), Hasta(15)));
        Assert.False(ConciliacionDianService.EnRangoDeFechas(Emision(16), Desde(15), Hasta(15)));
    }

    [Fact]
    public void SoloDesde_IncluyeElPrimerDia()
    {
        Assert.True(ConciliacionDianService.EnRangoDeFechas(Emision(1), Desde(1), null));
        Assert.False(ConciliacionDianService.EnRangoDeFechas(Emision(30).AddMonths(-1), Desde(1), null));
    }

    [Fact]
    public void SoloHasta_IncluyeElUltimoDia()
    {
        Assert.True(ConciliacionDianService.EnRangoDeFechas(Emision(15), null, Hasta(15)));
        Assert.False(ConciliacionDianService.EnRangoDeFechas(Emision(16), null, Hasta(15)));
    }

    [Fact]
    public void SinFechas_PasaTodo()
    {
        Assert.True(ConciliacionDianService.EnRangoDeFechas(Emision(15), null, null));
    }
}
