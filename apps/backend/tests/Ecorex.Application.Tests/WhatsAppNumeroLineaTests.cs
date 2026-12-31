using Ecorex.Application.Marketing;
using Ecorex.Application.Scheduling;
using Ecorex.Domain.Enums;

namespace Ecorex.Application.Tests;

/// <summary>
/// ADR-0276: numero de la linea de Evolution desde el ownerJid, que proveedores informan el anuncio y la proteccion
/// para que un recordatorio no se envie desde una linea a su propio numero.
/// </summary>
public sealed class WhatsAppNumeroLineaTests
{
    [Theory]
    [InlineData("573209998877@s.whatsapp.net", "+573209998877")]
    [InlineData("573209998877:12@s.whatsapp.net", "+573209998877")]
    [InlineData("123456789012345@lid", null)]
    [InlineData("1234@s.whatsapp.net", null)]
    [InlineData("", null)]
    [InlineData(null, null)]
    public void Numero_desde_ownerJid(string? jid, string? esperado)
        => Assert.Equal(esperado, WhatsAppStatusAudience.NumeroDesdeOwnerJid(jid));

    [Theory]
    [InlineData(WhatsAppProvider.Evolution, true)]
    [InlineData(WhatsAppProvider.YCloud, true)]
    [InlineData(WhatsAppProvider.Cloud, true)]
    [InlineData(WhatsAppProvider.Gupshup, false)]
    [InlineData(WhatsAppProvider.Emulator, false)]
    public void Proveedores_que_informan_el_anuncio(WhatsAppProvider p, bool esperado)
        => Assert.Equal(esperado, MetaAdsRules.LeeOrigenDeAnuncio(p));

    [Theory]
    [InlineData("+573209998877", "3209998877", true)]
    [InlineData("+57 320 999 8877", "573209998877", true)]
    [InlineData("+573209998877", "573001112233", false)]
    [InlineData(null, "573209998877", false)]
    public void Misma_linea_por_ultimos_10_digitos(string? linea, string? destino, bool esperado)
        => Assert.Equal(esperado, WhatsAppChannelSender.MismoNumero(linea, destino));
}
