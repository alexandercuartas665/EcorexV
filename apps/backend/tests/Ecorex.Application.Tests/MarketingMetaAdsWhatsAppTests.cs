using System.Text.Json;
using Ecorex.Application.Marketing;
using Ecorex.Domain.Entities;

namespace Ecorex.Application.Tests;

/// <summary>
/// ADR-0276: objetivo OPCIONAL "Mensajes por WhatsApp" (Clic a WhatsApp). Los objetivos de antes no cambian;
/// este arma ENGAGEMENT + CONVERSATIONS + destino WHATSAPP, el numero en promoted_object y el boton del creativo.
/// </summary>
public sealed class MarketingMetaAdsWhatsAppTests
{
    private static readonly DateTimeOffset Ahora = new(2026, 12, 30, 15, 0, 0, TimeSpan.Zero);

    private static MetaAdsPieza Ig()
        => new(MarketingChannel.Instagram, MarketingPublicationFormat.Reel, MarketingPublicationStatus.Publicada, "17890001", "111", "1784", "Hola", false);

    private static MetaAdsPieza Fb()
        => new(MarketingChannel.Facebook, MarketingPublicationFormat.Feed, MarketingPublicationStatus.Publicada, "111_222", "111", null, "Hola", false);

    private static MetaAdsCuenta Cuenta() => new("act_99", "USD", 1, true, null, 10m, 100m, false);

    private static MetaAdsPedido Pedido(MarketingAdObjective o = MarketingAdObjective.MensajesWhatsApp, MetaAdsWhatsApp? wa = null)
        => new(o, MarketingAdBudgetType.Diario, 1m, Ahora.AddHours(1), Ahora.AddDays(3), MetaAdsPublico.Colombia, wa);

    [Fact]
    public void Conjunto_va_a_WhatsApp_con_el_numero_en_solo_digitos()
    {
        var p = Pedido(wa: new MetaAdsWhatsApp("+57 315 550-0493"));
        var set = MetaAdsRules.PasoConjunto("v27.0", "act_99", "N", "C1", p, "USD", MarketingChannel.Instagram, "111");
        Assert.Equal("CONVERSATIONS", set.Campos["optimization_goal"]);
        Assert.Equal("IMPRESSIONS", set.Campos["billing_event"]);
        Assert.Equal("WHATSAPP", set.Campos["destination_type"]);
        using var po = JsonDocument.Parse(set.Campos["promoted_object"]);
        Assert.Equal("111", po.RootElement.GetProperty("page_id").GetString());
        Assert.Equal("573155500493", po.RootElement.GetProperty("whatsapp_phone_number").GetString());
        var camp = MetaAdsRules.PasoCampana("v27.0", "act_99", "N", MarketingAdObjective.MensajesWhatsApp);
        Assert.Equal("OUTCOME_ENGAGEMENT", camp.Campos["objective"]);
    }

    [Fact]
    public void Creativo_lleva_boton_de_WhatsApp_y_bienvenida_en_Instagram_y_Facebook()
    {
        var p = Pedido(wa: new MetaAdsWhatsApp("573155500493", "Hola, vi el anuncio"));
        foreach (var pieza in new[] { Ig(), Fb() })
        {
            var c = MetaAdsRules.PasoCreativo("v27.0", "act_99", "N", pieza, p);
            using var cta = JsonDocument.Parse(c.Campos["call_to_action"]);
            Assert.Equal("WHATSAPP_MESSAGE", cta.RootElement.GetProperty("type").GetString());
            Assert.Equal("WHATSAPP", cta.RootElement.GetProperty("value").GetProperty("app_destination").GetString());
            using var bienv = JsonDocument.Parse(c.Campos["page_welcome_message"]);
            Assert.Equal("Hola, vi el anuncio", bienv.RootElement.GetProperty("text_format").GetProperty("message")
                .GetProperty("autofill_message").GetProperty("content").GetString());
        }
        // Sin bienvenida no se manda el campo (Meta pone su texto por defecto).
        var sin = MetaAdsRules.PasoCreativo("v27.0", "act_99", "N", Ig(), Pedido(wa: new MetaAdsWhatsApp("573155500493")));
        Assert.False(sin.Campos.ContainsKey("page_welcome_message"));
        Assert.True(sin.Campos.ContainsKey("call_to_action"));
    }

    [Theory]
    [InlineData(MarketingAdObjective.Alcance)]
    [InlineData(MarketingAdObjective.Interaccion)]
    public void Los_objetivos_de_antes_no_cambian(MarketingAdObjective o)
    {
        // Aun si llegara un numero, los objetivos existentes no lo usan: sin boton y promoted_object solo con pagina.
        var p = Pedido(o, new MetaAdsWhatsApp("573155500493", "x"));
        var c = MetaAdsRules.PasoCreativo("v27.0", "act_99", "N", Ig(), p);
        Assert.False(c.Campos.ContainsKey("call_to_action"));
        Assert.False(c.Campos.ContainsKey("page_welcome_message"));
        var set = MetaAdsRules.PasoConjunto("v27.0", "act_99", "N", "C1", p, "USD", MarketingChannel.Instagram, "111");
        using var po = JsonDocument.Parse(set.Campos["promoted_object"]);
        Assert.False(po.RootElement.TryGetProperty("whatsapp_phone_number", out _));
        Assert.Null(MetaAdsRules.Validar(Ig(), Cuenta(), Pedido(o), Ahora));
    }

    [Fact]
    public void Validar_exige_linea_con_numero_y_bienvenida_corta()
    {
        Assert.Contains("linea de WhatsApp", MetaAdsRules.Validar(Ig(), Cuenta(), Pedido(), Ahora)!);
        Assert.Contains("indicativo", MetaAdsRules.Validar(Ig(), Cuenta(), Pedido(wa: new MetaAdsWhatsApp("12345")), Ahora)!);
        var larga = new MetaAdsWhatsApp("573155500493", new string('a', MetaAdsRules.MaxBienvenida + 1));
        Assert.Contains("bienvenida", MetaAdsRules.Validar(Ig(), Cuenta(), Pedido(wa: larga), Ahora)!);
        Assert.Null(MetaAdsRules.Validar(Ig(), Cuenta(), Pedido(wa: new MetaAdsWhatsApp("573155500493", "Hola")), Ahora));
    }

    [Fact]
    public void Resultados_son_las_conversaciones_iniciadas()
    {
        const string json = """{"data":[{"spend":"3.10","impressions":"900","reach":"700","clicks":"20","actions":[{"action_type":"post_engagement","value":"40"},{"action_type":"onsite_conversion.messaging_conversation_started_7d","value":"6"}]}]}""";
        var c = MetaAdsRules.LeerCifras(json, MarketingAdObjective.MensajesWhatsApp)!;
        Assert.Equal(6, c.Resultados);
        Assert.Equal(40, MetaAdsRules.LeerCifras(json, MarketingAdObjective.Interaccion)!.Resultados);
    }

    [Fact]
    public void Error_de_numero_no_vinculado_se_explica()
    {
        var r = new MetaResult(false, 400, null, 100, null, "The WhatsApp phone number is not linked to this Page.");
        Assert.Contains("Configuracion de la pagina", MetaAdsRules.ExplicarError(r));
        Assert.DoesNotContain("Configuracion de la pagina", MetaAdsRules.ExplicarError(new MetaResult(false, 400, null, 100, null, "Invalid budget")));
    }
}
