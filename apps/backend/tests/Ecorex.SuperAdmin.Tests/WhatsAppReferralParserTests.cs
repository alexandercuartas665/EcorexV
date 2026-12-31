using System.Text.Json;
using Ecorex.SuperAdmin.RealTime;
using Xunit;

namespace Ecorex.SuperAdmin.Tests;

/// <summary>
/// ADR-0276: Meta Cloud (messages[].referral) y YCloud (whatsappInboundMessage.referral) dicen de que anuncio
/// "Clic a WhatsApp" viene el cliente. Formas tomadas de la documentacion oficial (snake_case). Un "post" organico no
/// marca origen y un dato raro nunca hace perder el mensaje.
/// </summary>
public class WhatsAppReferralParserTests
{
    private static string MetaPayload(string referral) => $$"""
    {
      "object": "whatsapp_business_account",
      "entry": [{ "id": "WABA", "changes": [{ "field": "messages", "value": {
        "messaging_product": "whatsapp",
        "metadata": { "display_phone_number": "573244526336", "phone_number_id": "PNID-1" },
        "contacts": [{ "profile": { "name": "Cliente" }, "wa_id": "573001112233" }],
        "messages": [{
          "from": "573001112233", "id": "wamid.ABC", "timestamp": "1790000000", "type": "text",
          "text": { "body": "Hola, vi el anuncio" }
          {{referral}}
        }]
      } }] }]
    }
    """;

    private static string YCloudPayload(string referral) => $$"""
    {
      "id": "evt_1", "type": "whatsapp.inbound_message.received", "apiVersion": "v2",
      "whatsappInboundMessage": {
        "id": "ycl_1", "wamid": "wamid.XYZ", "wabaId": "WABA", "from": "+573001112233", "to": "+573244526336",
        "sendTime": "2026-12-30T20:00:00.000Z", "type": "text", "text": { "body": "OK" },
        "customerProfile": { "name": "Cliente" }
        {{referral}}
      }
    }
    """;

    private static IReadOnlyList<MetaParsedMessage> Meta(string json)
    {
        using var doc = JsonDocument.Parse(json);
        return MetaWebhookParser.Parse(doc.RootElement);
    }

    private static IReadOnlyList<YCloudParsedMessage> YCloud(string json)
    {
        using var doc = JsonDocument.Parse(json);
        return YCloudWebhookParser.Parse(doc.RootElement);
    }

    [Fact]
    public void Meta_Cloud_lee_el_anuncio()
    {
        var m = Assert.Single(Meta(MetaPayload("""
            , "referral": { "source_url": "https://fb.me/x", "source_id": "120210000000001", "source_type": "ad",
                "headline": "AXON video explicativo", "body": "Descripcion", "media_type": "video", "ctwa_clid": "CLID" }
            """)));
        Assert.Equal("Hola, vi el anuncio", m.Body);
        Assert.Equal(("120210000000001", "AXON video explicativo"), (m.AdSourceId, m.AdTitle));
    }

    [Fact]
    public void YCloud_lee_el_anuncio()
    {
        var m = Assert.Single(YCloud(YCloudPayload("""
            , "referral": { "source_url": "https://fb.me/xxx", "source_type": "ad", "source_id": "120210000000002",
                "headline": "Chat with us", "media_type": "image", "image_url": "https://x/y.jpg", "ctwa_clid": "CLID" }
            """)));
        Assert.Equal("OK", m.Body);
        Assert.Equal(("120210000000002", "Chat with us"), (m.AdSourceId, m.AdTitle));
    }

    [Fact]
    public void Sin_referral_o_desde_un_post_no_marca_origen()
    {
        Assert.Null(Assert.Single(Meta(MetaPayload(string.Empty))).AdSourceId);
        Assert.Null(Assert.Single(YCloud(YCloudPayload(string.Empty))).AdSourceId);
        var post = Assert.Single(YCloud(YCloudPayload("""
            , "referral": { "source_type": "post", "source_id": "999", "headline": "Publicacion" }
            """)));
        Assert.Null(post.AdSourceId);
    }

    [Fact]
    public void Referral_danado_no_pierde_el_mensaje()
    {
        // Medio emoji suelto: leerlo como texto lanza InvalidOperationException.
        var meta = Assert.Single(Meta(MetaPayload("""
            , "referral": { "source_type": "ad", "source_id": "1", "headline": "Promo \ud83d" }
            """)));
        Assert.Equal("Hola, vi el anuncio", meta.Body);
        Assert.Null(meta.AdSourceId);
        var yc = Assert.Single(YCloud(YCloudPayload("""
            , "referral": "no es un objeto"
            """)));
        Assert.Equal("OK", yc.Body);
        Assert.Null(yc.AdSourceId);
    }
}
