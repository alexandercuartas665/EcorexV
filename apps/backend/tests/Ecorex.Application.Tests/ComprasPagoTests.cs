using Ecorex.Application.Requerimientos;
using Xunit;

namespace Ecorex.Application.Tests;

/// <summary>Condiciones de pago -> dias de credito (comparador y fecha de pago de la planificacion).</summary>
public class ComprasPagoTests
{
    [Theory]
    [InlineData("Contado", 0)]
    [InlineData("de contado contra entrega", 0)]
    [InlineData("Anticipado 50%", 0)]
    [InlineData("Pago inmediato", 0)]
    [InlineData("Credito 30 dias", 30)]
    [InlineData("45 dias", 45)]
    [InlineData("a 60", 60)]
    [InlineData("2 meses", 60)]
    [InlineData("3 semanas", 21)]
    public void DiasCredito_interpreta_el_texto(string texto, int esperado)
        => Assert.Equal(esperado, ComprasPago.DiasCredito(texto));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("a convenir")]
    public void DiasCredito_sin_dato_es_null(string? texto)
        => Assert.Null(ComprasPago.DiasCredito(texto));
}
