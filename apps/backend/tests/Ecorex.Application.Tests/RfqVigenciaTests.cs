using Ecorex.Application.Requerimientos;

namespace Ecorex.Application.Tests;

/// <summary>Ventana de tiempo de una oferta (no volver a cotizar a un proveedor con oferta vigente).</summary>
public class RfqVigenciaTests
{
    private static readonly DateTimeOffset Creada = new(2026, 12, 1, 15, 0, 0, TimeSpan.Zero);

    [Fact]
    public void VigenciaHastaDeclarada_Gana_SobreLosDiasDeLaMatriz()
    {
        var hasta = new DateTimeOffset(2026, 12, 20, 0, 0, 0, TimeSpan.Zero);
        Assert.Equal(hasta, RfqVigencia.VigenteHasta(hasta, null, Creada, vigenciaDias: 3));
    }

    [Fact]
    public void SinFecha_UsaLosDiasDesdeLaFechaDeCotizacion()
    {
        var cotizada = new DateTimeOffset(2026, 12, 2, 0, 0, 0, TimeSpan.Zero);
        Assert.Equal(cotizada.AddDays(15), RfqVigencia.VigenteHasta(null, cotizada, Creada, 15));
    }

    [Fact]
    public void SinFechaDeCotizacion_UsaLaFechaDeCaptura()
        => Assert.Equal(Creada.AddDays(10), RfqVigencia.VigenteHasta(null, null, Creada, 10));

    [Theory]
    [InlineData(null)]
    [InlineData(0)]
    public void SinFechaNiDias_NoHayVentana(int? dias)
        => Assert.Null(RfqVigencia.VigenteHasta(null, null, Creada, dias));

    [Fact]
    public void ElDiaDeVencimiento_CuentaCompleto()
    {
        var hasta = new DateTimeOffset(2026, 12, 15, 0, 0, 0, TimeSpan.Zero);
        Assert.True(RfqVigencia.EstaVigente(hasta, new DateTimeOffset(2026, 12, 15, 23, 0, 0, TimeSpan.Zero)));
        Assert.False(RfqVigencia.EstaVigente(hasta, new DateTimeOffset(2026, 12, 16, 0, 30, 0, TimeSpan.Zero)));
    }

    [Fact]
    public void SinVentana_NoEstaVigente()
        => Assert.False(RfqVigencia.EstaVigente(null, Creada));
}
