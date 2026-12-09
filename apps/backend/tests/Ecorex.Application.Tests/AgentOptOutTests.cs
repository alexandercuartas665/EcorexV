using Ecorex.Application.Tenancy;
using Xunit;

namespace Ecorex.Application.Tests;

/// <summary>Retiro por WhatsApp (BAJA): solo cuenta cuando el mensaje entero lo pide y se le ofrecio al cliente.</summary>
public class AgentOptOutTests
{
    [Theory]
    [InlineData("BAJA")]
    [InlineData("baja")]
    [InlineData("  Baja.  ")]
    [InlineData("\"BAJA\"")]
    [InlineData("*BAJA* \U0001F64F")]
    [InlineData("Baja por favor")]
    [InlineData("baja, gracias")]
    [InlineData("Quiero darme de baja")]
    public void Reconoce_la_peticion_de_baja(string body) => Assert.True(AgentOptOut.IsOptOut(body));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("La presion del equipo esta baja")]
    [InlineData("Trabajo en baja tension")]
    [InlineData("no quiero la baja")]
    [InlineData("baja el precio")]
    [InlineData("bajar")]
    [InlineData("gracias")]
    public void No_confunde_una_frase_con_la_baja(string? body) => Assert.False(AgentOptOut.IsOptOut(body));

    [Theory]
    [InlineData("Si prefieres no continuar, responde BAJA.", true)]
    [InlineData("Elige la prioridad: alta, media o baja", false)]
    [InlineData("TRABAJAMOS en TRABAJA", false)]
    [InlineData(null, false)]
    public void La_oferta_exige_la_palabra_en_mayusculas(string? body, bool expected)
        => Assert.Equal(expected, AgentOptOut.OffersOptOut(body));
}
