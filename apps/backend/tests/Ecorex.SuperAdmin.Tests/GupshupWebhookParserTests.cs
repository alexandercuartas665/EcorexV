using System.Text.Json;
using Ecorex.SuperAdmin.RealTime;

namespace Ecorex.SuperAdmin.Tests;

/// <summary>Webhook de Gupshup formato v2 (ADR-0215): mensajes entrantes, estados de entrega y de plantilla.</summary>
public sealed class GupshupWebhookParserTests
{
    private static GupshupWebhookBatch Parse(string json)
    {
        using var doc = JsonDocument.Parse(json);
        return GupshupWebhookParser.Parse(doc.RootElement);
    }

    [Fact]
    public void Mensaje_Texto_TraeTelefonoNombreIdYFecha()
    {
        var b = Parse("""
            {"app":"MiApp","timestamp":1732900000000,"version":2,"type":"message",
             "payload":{"id":"ABEG1","source":"573009998877","type":"text","payload":{"text":"Hola"},
                        "sender":{"phone":"573009998877","name":"Ana","country_code":"57","dial_code":"3009998877"}}}
            """);
        var m = Assert.Single(b.Messages);
        Assert.Equal("573009998877", m.Phone);
        Assert.Equal("Ana", m.Name);
        Assert.Equal("ABEG1", m.ExternalId);
        Assert.Equal("Hola", m.Body);
        Assert.Equal(DateTimeOffset.FromUnixTimeMilliseconds(1732900000000), m.SentAt);
        Assert.Null(m.MediaLink);
        Assert.Empty(b.Statuses);
    }

    [Theory]
    [InlineData("image", "image", null)]
    [InlineData("file", "document", "cot.pdf")]
    [InlineData("audio", "audio", null)]
    [InlineData("video", "video", null)]
    [InlineData("sticker", "image", null)]
    public void Mensaje_Media_MapeaTipoUrlYNombre(string type, string kind, string? fileName)
    {
        var b = Parse("""
            {"type":"message","payload":{"id":"m1","type":"TIPO",
              "payload":{"url":"https://gs/x","contentType":"application/pdf","caption":"mira","name":"cot.pdf"},
              "sender":{"phone":"573001"}}}
            """.Replace("TIPO", type, StringComparison.Ordinal));
        var m = Assert.Single(b.Messages);
        Assert.Equal("https://gs/x", m.MediaLink);
        Assert.Equal(kind, m.MediaKind);
        Assert.Equal("application/pdf", m.MediaMime);
        Assert.Equal(fileName, m.MediaFileName);
        Assert.Equal("mira", m.Body);
    }

    [Theory]
    [InlineData("quick_reply", """{"text":"Si","type":"button","postbackText":"SI_1"}""", "Si")]
    [InlineData("button_reply", """{"title":"Ver mas","id":"b1"}""", "Ver mas")]
    [InlineData("list_reply", """{"title":"Opcion 2","id":"l2","reply":"Opcion 2 2"}""", "Opcion 2")]
    [InlineData("location", """{"latitude":4.6,"longitude":-74.08}""", "Ubicacion: 4.6, -74.08")]
    public void Mensaje_BotonesYUbicacion_TraenTextoLegible(string type, string inner, string body)
    {
        var b = Parse("""{"type":"message","payload":{"id":"x","type":"TIPO","payload":INNER,"sender":{"phone":"57300"}}}"""
            .Replace("TIPO", type, StringComparison.Ordinal).Replace("INNER", inner, StringComparison.Ordinal));
        Assert.Equal(body, Assert.Single(b.Messages).Body);
    }

    [Fact]
    public void Mensaje_SinTelefono_SeIgnora()
        => Assert.Empty(Parse("""{"type":"message","payload":{"id":"x","type":"text","payload":{"text":"hola"}}}""").Messages);

    [Fact]
    public void Estado_Entregado_CorrelacionaPorGsIdYWamid()
    {
        var b = Parse("""{"type":"message-event","payload":{"id":"wamid.HBg","gsId":"gs-uuid","type":"delivered","destination":"573009998877","payload":{"ts":1}}}""");
        var s = Assert.Single(b.Statuses);
        Assert.Equal("delivered", s.Status);
        Assert.False(s.IsFailure);
        Assert.Equal(["gs-uuid", "wamid.HBg"], s.MatchIds);
        Assert.Equal("573009998877", s.RecipientPhone);
    }

    [Fact]
    public void Estado_Enqueued_TraeElWamidEnElPayload()
    {
        var b = Parse("""{"type":"message-event","payload":{"id":"gs-uuid","type":"enqueued","destination":"57300","payload":{"whatsappMessageId":"wamid.Z","type":"session"}}}""");
        var s = Assert.Single(b.Statuses);
        Assert.Equal(["gs-uuid", "wamid.Z"], s.MatchIds);
    }

    [Fact]
    public void Estado_Fallido_TraeCodigoYMotivo()
    {
        var b = Parse("""{"type":"message-event","payload":{"id":"gs-uuid","type":"failed","destination":"57300","payload":{"code":470,"reason":"Message failed to send because more than 24 hours have passed"}}}""");
        var s = Assert.Single(b.Statuses);
        Assert.True(s.IsFailure);
        Assert.Equal("470", s.ErrorCode);
        Assert.StartsWith("Message failed", s.ErrorMessage);
        Assert.Contains("470", s.ErrorRaw);
    }

    [Fact]
    public void Plantilla_StatusUpdate_NormalizaMayusculas()
    {
        var b = Parse("""{"type":"template-event","payload":{"type":"status-update","id":"t-uuid","status":"rejected","elementName":"promo","languageCode":"es","rejectedReason":"INVALID_FORMAT"}}""");
        var t = Assert.Single(b.Templates);
        Assert.Equal("REJECTED", t.Status);
        Assert.Equal("t-uuid", t.TemplateId);
        Assert.Equal("promo", t.ElementName);
        Assert.Equal("INVALID_FORMAT", t.Reason);
    }

    [Fact]
    public void Plantilla_QualityUpdate_SeIgnora()
        => Assert.Empty(Parse("""{"type":"template-event","payload":{"type":"quality-update","id":"t","status":"GREEN"}}""").Templates);

    [Fact]
    public void OtrosEventos_YArreglos_SeToleran()
    {
        var b = Parse("""
            [{"type":"user-event","payload":{"type":"opted-in","phone":"57300"}},
             {"type":"billing-event","payload":{}},
             {"type":"message","payload":{"id":"a","type":"text","payload":{"text":"uno"},"sender":{"phone":"57300"}}}]
            """);
        Assert.Single(b.Messages);
        Assert.False(b.IsEmpty);
        Assert.True(Parse("""{"type":"user-event","payload":{}}""").IsEmpty);
    }
}
