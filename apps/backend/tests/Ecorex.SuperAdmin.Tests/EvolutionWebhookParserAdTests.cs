using System.Text.Json;
using Ecorex.SuperAdmin.RealTime;
using Xunit;

namespace Ecorex.SuperAdmin.Tests;

/// <summary>
/// ADR-0276: cuando el cliente escribe desde un anuncio "Clic a WhatsApp", WhatsApp adjunta
/// contextInfo.externalAdReply con el id del anuncio. El parser lo pasa al ingest (AdSourceId/AdTitle);
/// sin anuncio no cambia nada.
/// </summary>
public class EvolutionWebhookParserAdTests
{
    private const string Instance = "ecorex_11111111111111111111111111111111_22222222222222222222222222222222";

    private static ParsedInbound ParseOk(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var parsed = EvolutionWebhookParser.Parse(doc.RootElement);
        Assert.NotNull(parsed);
        return parsed!;
    }

    [Fact]
    public void Texto_desde_anuncio_trae_id_y_titulo()
    {
        var json = $$"""
        {
          "event": "messages.upsert",
          "instance": "{{Instance}}",
          "data": {
            "key": { "remoteJid": "573009998877@s.whatsapp.net", "fromMe": false, "id": "EVT-AD-1" },
            "pushName": "Cliente",
            "messageTimestamp": 1790000000,
            "message": {
              "extendedTextMessage": {
                "text": "Hola, vi el anuncio",
                "contextInfo": {
                  "conversionSource": "FB_Ads",
                  "externalAdReply": { "title": "AXON video explicativo", "sourceType": "ad", "sourceId": "120210000000001" }
                }
              }
            }
          }
        }
        """;
        var p = ParseOk(json);
        Assert.Equal("Hola, vi el anuncio", p.Payload.Body);
        Assert.Equal("120210000000001", p.Payload.AdSourceId);
        Assert.Equal("AXON video explicativo", p.Payload.AdTitle);
    }

    [Fact]
    public void ContextInfo_al_nivel_de_data_tambien_cuenta()
    {
        var json = $$"""
        {
          "event": "messages.upsert",
          "instance": "{{Instance}}",
          "data": {
            "key": { "remoteJid": "573009998877@s.whatsapp.net", "fromMe": false, "id": "EVT-AD-2" },
            "messageTimestamp": 1790000000,
            "message": { "conversation": "Info por favor" },
            "contextInfo": { "externalAdReply": { "body": "Promo", "sourceId": "999" } }
          }
        }
        """;
        var p = ParseOk(json);
        Assert.Equal("999", p.Payload.AdSourceId);
        Assert.Equal("Promo", p.Payload.AdTitle);
    }

    [Fact]
    public void Sin_anuncio_no_marca_origen()
    {
        var json = $$"""
        {
          "event": "messages.upsert",
          "instance": "{{Instance}}",
          "data": {
            "key": { "remoteJid": "573009998877@s.whatsapp.net", "fromMe": false, "id": "EVT-AD-3" },
            "messageTimestamp": 1790000000,
            "message": {
              "extendedTextMessage": {
                "text": "respuesta",
                "contextInfo": { "stanzaId": "ABC", "externalAdReply": { "title": "Vista previa de un enlace", "sourceType": "url" } }
              }
            }
          }
        }
        """;
        var p = ParseOk(json);
        Assert.Null(p.Payload.AdSourceId);
        Assert.Null(p.Payload.AdTitle);
    }

    [Fact]
    public void Titulo_de_anuncio_danado_no_pierde_el_mensaje()
    {
        // Medio emoji suelto: leerlo como texto lanza InvalidOperationException.
        var json = $$"""
        {
          "event": "messages.upsert",
          "instance": "{{Instance}}",
          "data": {
            "key": { "remoteJid": "573009998877@s.whatsapp.net", "fromMe": false, "id": "EVT-AD-4" },
            "messageTimestamp": 1790000000,
            "message": { "conversation": "Quiero informacion" },
            "contextInfo": { "externalAdReply": { "title": "Promo \ud83d", "sourceId": "999" } }
          }
        }
        """;
        var p = ParseOk(json);
        Assert.Equal("Quiero informacion", p.Payload.Body);
        Assert.Null(p.Payload.AdSourceId);
    }
}
