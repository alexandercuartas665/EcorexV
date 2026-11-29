using System.Text.Json;
using Ecorex.Application.Tenancy;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;

namespace Ecorex.Application.Tests;

/// <summary>Armado puro de los cuerpos que se mandan a Gupshup (ADR-0215): self-serve (form + JSON en campo)
/// y partner v3 (formato Meta), mas el borrador de plantilla para crearla por API.</summary>
public sealed class GupshupPayloadsTests
{
    private static readonly GupshupCreds SelfServe = new(GupshupModes.SelfServe, "app-1", "MiApp", "573001112233", "key");

    private static Dictionary<string, string> Form(IEnumerable<KeyValuePair<string, string>> form) => form.ToDictionary(k => k.Key, k => k.Value);

    [Fact]
    public void SelfServe_Texto_ArmaElFormularioConMessageJson()
    {
        var form = Form(GupshupPayloads.SelfServeMessageForm(SelfServe, "573009998877",
            GupshupPayloads.SessionMessageJson(MessageMediaType.None, "Hola", null, null, null)));

        Assert.Equal("whatsapp", form["channel"]);
        Assert.Equal("573001112233", form["source"]);
        Assert.Equal("573009998877", form["destination"]);
        Assert.Equal("MiApp", form["src.name"]);
        using var msg = JsonDocument.Parse(form["message"]);
        Assert.Equal("text", msg.RootElement.GetProperty("type").GetString());
        Assert.Equal("Hola", msg.RootElement.GetProperty("text").GetString());
    }

    [Theory]
    [InlineData(MessageMediaType.Image, "image", "originalUrl")]
    [InlineData(MessageMediaType.Document, "file", "url")]
    [InlineData(MessageMediaType.Audio, "audio", "url")]
    [InlineData(MessageMediaType.Video, "video", "url")]
    public void SelfServe_Media_UsaElTipoYCampoDeGupshup(MessageMediaType kind, string type, string urlField)
    {
        using var msg = JsonDocument.Parse(GupshupPayloads.SessionMessageJson(kind, null, "https://x/a.pdf", "cap", "a.pdf"));
        Assert.Equal(type, msg.RootElement.GetProperty("type").GetString());
        Assert.Equal("https://x/a.pdf", msg.RootElement.GetProperty(urlField).GetString());
        if (kind == MessageMediaType.Document) { Assert.Equal("a.pdf", msg.RootElement.GetProperty("filename").GetString()); }
        if (kind == MessageMediaType.Audio) { Assert.False(msg.RootElement.TryGetProperty("caption", out _)); }
    }

    [Fact]
    public void SelfServe_Plantilla_VaPorIdConParamsYHeaderDeDocumento()
    {
        var form = Form(GupshupPayloads.SelfServeTemplateForm(SelfServe, "573009998877", "uuid-1",
            ["Ana", "42"], "document", "https://x/files/cotizacion.pdf", null));

        using var tpl = JsonDocument.Parse(form["template"]);
        Assert.Equal("uuid-1", tpl.RootElement.GetProperty("id").GetString());
        Assert.Equal(["Ana", "42"], tpl.RootElement.GetProperty("params").EnumerateArray().Select(p => p.GetString()).ToArray());
        using var msg = JsonDocument.Parse(form["message"]);
        Assert.Equal("document", msg.RootElement.GetProperty("type").GetString());
        var doc = msg.RootElement.GetProperty("document");
        Assert.Equal("https://x/files/cotizacion.pdf", doc.GetProperty("link").GetString());
        Assert.Equal("cotizacion.pdf", doc.GetProperty("filename").GetString());
    }

    [Fact]
    public void SelfServe_PlantillaSinHeader_NoMandaMessage()
    {
        var form = Form(GupshupPayloads.SelfServeTemplateForm(SelfServe, "57300", "uuid-1", [], null, null, null));
        Assert.False(form.ContainsKey("message"));
    }

    [Fact]
    public void Partner_V3Plantilla_FormatoMetaConBodyYBotonUrl()
    {
        var payload = GupshupPayloads.V3Template("573009998877", "aviso", "es", ["Ana"], "image", "https://x/i.png", null,
            [new WhatsAppUrlButtonParam(0, "d/abc")]);
        using var doc = JsonDocument.Parse(JsonSerializer.Serialize(payload));
        var root = doc.RootElement;
        Assert.Equal("whatsapp", root.GetProperty("messaging_product").GetString());
        Assert.Equal("template", root.GetProperty("type").GetString());
        var tpl = root.GetProperty("template");
        Assert.Equal("aviso", tpl.GetProperty("name").GetString());
        Assert.Equal("es", tpl.GetProperty("language").GetProperty("code").GetString());
        var comps = tpl.GetProperty("components").EnumerateArray().ToList();
        Assert.Equal(["header", "body", "button"], comps.Select(c => c.GetProperty("type").GetString()).ToArray());
        Assert.Equal("https://x/i.png", comps[0].GetProperty("parameters")[0].GetProperty("image").GetProperty("link").GetString());
        Assert.Equal("Ana", comps[1].GetProperty("parameters")[0].GetProperty("text").GetString());
        Assert.Equal("url", comps[2].GetProperty("sub_type").GetString());
        Assert.Equal("d/abc", comps[2].GetProperty("parameters")[0].GetProperty("text").GetString());
    }

    [Fact]
    public void Partner_V3Reaccion_LlevaElIdDelMensaje()
    {
        using var doc = JsonDocument.Parse(JsonSerializer.Serialize(GupshupPayloads.V3Reaction("57300", "wamid.X", "\U0001F44D")));
        Assert.Equal("reaction", doc.RootElement.GetProperty("type").GetString());
        Assert.Equal("wamid.X", doc.RootElement.GetProperty("reaction").GetProperty("message_id").GetString());
    }

    [Fact]
    public void BuildDraft_CompilaTokensAPosicionalesConEjemploYBotones()
    {
        var t = new WhatsAppTemplate
        {
            Name = "aviso_pedido",
            Language = "es",
            Category = WhatsAppTemplateCategory.Utility,
            HeaderType = WhatsAppTemplateHeaderType.Text,
            HeaderText = "Pedido listo",
            BodyText = "Hola {{cliente}}, tu pedido {{pedido}} esta listo.",
            FooterText = "ECOREX",
            VariablesJson = """[{"Token":"cliente","Example":"Ana"},{"Token":"pedido","Example":"42"}]""",
            ButtonsJson = """[{"type":"URL","text":"Ver","url":"https://x.co"},{"type":"QUICK_REPLY","text":"Si"}]"""
        };

        var d = GupshupPayloads.BuildDraft(t);

        Assert.Equal("Hola {{1}}, tu pedido {{2}} esta listo.", d.Content);
        Assert.Equal("Hola Ana, tu pedido 42 esta listo.", d.Example);
        Assert.Equal("UTILITY", d.Category);
        Assert.Equal("TEXT", d.TemplateType);
        Assert.Equal("Pedido listo", d.Header);
        Assert.Equal("ECOREX", d.Footer);
        Assert.Null(d.HeaderMediaUrl);
        using var buttons = JsonDocument.Parse(d.ButtonsJson!);
        // Se agrupan: respuestas rapidas primero (regla de Meta), luego URL.
        Assert.Equal(["QUICK_REPLY", "URL"], buttons.RootElement.EnumerateArray().Select(b => b.GetProperty("type").GetString()).ToArray());

        var form = Form(GupshupPayloads.CreateTemplateForm(d, null));
        Assert.Equal("aviso_pedido", form["elementName"]);
        Assert.Equal("es", form["languageCode"]);
        Assert.Equal("Hola {{1}}, tu pedido {{2}} esta listo.", form["content"]);
        Assert.False(form.ContainsKey("exampleMedia"));
    }

    [Fact]
    public void BuildDraft_HeaderDeImagen_TipoImageYUrlDeEjemplo()
    {
        var t = new WhatsAppTemplate
        {
            Name = "promo",
            Language = "es",
            Category = WhatsAppTemplateCategory.Marketing,
            HeaderType = WhatsAppTemplateHeaderType.Image,
            HeaderMediaUrl = "https://x/p.jpg",
            BodyText = "Oferta"
        };
        var d = GupshupPayloads.BuildDraft(t);
        Assert.Equal("IMAGE", d.TemplateType);
        Assert.Equal("https://x/p.jpg", d.HeaderMediaUrl);
        Assert.Null(d.Header);
        Assert.Equal("h1", Form(GupshupPayloads.CreateTemplateForm(d, "h1"))["exampleMedia"]);
    }

    [Theory]
    [InlineData(WhatsAppProvider.Gupshup, true, true)]
    [InlineData(WhatsAppProvider.YCloud, true, true)]
    [InlineData(WhatsAppProvider.Cloud, true, false)]
    [InlineData(WhatsAppProvider.Evolution, false, false)]
    [InlineData(WhatsAppProvider.Emulator, false, false)]
    public void ProviderRules_MetaYBsp(WhatsAppProvider p, bool meta, bool bsp)
    {
        Assert.Equal(meta, WhatsAppProviderRules.IsMetaLine(p));
        Assert.Equal(bsp, WhatsAppProviderRules.IsBsp(p));
    }

    [Theory]
    [InlineData("partner", "partner")]
    [InlineData("PARTNER", "partner")]
    [InlineData("selfserve", "selfserve")]
    [InlineData(null, "selfserve")]
    [InlineData("otro", "selfserve")]
    public void GupshupModes_Normaliza(string? input, string expected) => Assert.Equal(expected, GupshupModes.Normalize(input));

    [Fact]
    public void Webhook_UrlPorLineaYComparacionDeToken()
    {
        var id = Guid.Parse("0193b7c4-0000-7000-8000-000000000001");
        Assert.Equal("https://app.x/webhooks/gupshup/0193b7c400007000800000000000000" + "1?token=abc",
            GupshupWebhook.BuildUrl("https://app.x/", id, "abc"));
        Assert.True(GupshupWebhook.TokenMatches("abc", "abc"));
        Assert.False(GupshupWebhook.TokenMatches("abd", "abc"));
        Assert.False(GupshupWebhook.TokenMatches(null, "abc"));
        Assert.False(GupshupWebhook.TokenMatches("abc", null));
        Assert.Equal(32, GupshupWebhook.NewToken().Length);
    }
}
