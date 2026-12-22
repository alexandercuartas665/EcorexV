using System.Text.Json;
using Ecorex.Application.Marketing;
using Ecorex.SuperAdmin.RealTime;
using Xunit;

namespace Ecorex.SuperAdmin.Tests;

/// <summary>
/// ADR-0219: vistas de estados de WhatsApp. El parche de evo2 emite messages.update con remoteJid=status@broadcast,
/// keyId=id del estado, participant=jid de quien lo vio y readTimestamp en segundos. El resto de acuses
/// (chats normales, entregas sin lectura) se ignora.
/// </summary>
public class EvolutionWebhookParserStatusViewTests
{
    private const string TenantN = "11111111111111111111111111111111";
    private const string LineN = "22222222222222222222222222222222";
    private const string Instance = "ecorex_" + TenantN + "_" + LineN;

    private static ParsedStatusView? Parse(string json)
    {
        using var doc = JsonDocument.Parse(json);
        return EvolutionWebhookParser.ParseStatusView(doc.RootElement);
    }

    [Fact]
    public void Vista_del_parche_se_reconoce_con_tenant_linea_id_y_hora()
    {
        var v = Parse($$"""
        {"event":"messages.update","instance":"{{Instance}}","data":{"keyId":"3EB0AAA111","remoteJid":"status@broadcast",
         "fromMe":true,"participant":"573001112233@s.whatsapp.net","status":"READ","readTimestamp":1764763200,"statusView":true} }
        """);
        Assert.NotNull(v);
        Assert.Equal(Guid.ParseExact(TenantN, "N"), v!.TenantId);
        Assert.Equal(Guid.ParseExact(LineN, "N"), v.LineId);
        Assert.Equal("3EB0AAA111", v.MessageId);
        Assert.Equal("573001112233@s.whatsapp.net", v.ViewerJid);
        Assert.Equal(DateTimeOffset.FromUnixTimeSeconds(1764763200), v.VistoAtUtc);
    }

    [Fact]
    public void Evento_con_guion_bajo_y_key_anidada_tambien_sirve()
    {
        var v = Parse($$"""
        {"event":"MESSAGES_UPDATE","instance":"{{Instance}}","data":[{"key":{"id":"ABC","remoteJid":"status@broadcast",
         "participant":"98765@lid"},"status":"PLAYED"}]}
        """);
        Assert.NotNull(v);
        Assert.Equal("ABC", v!.MessageId);
        Assert.Equal("98765@lid", v.ViewerJid);
        Assert.Null(v.VistoAtUtc);
        Assert.Null(v.ViewerPn);
    }

    [Fact]
    public void Lector_con_id_privado_trae_su_telefono_si_evolution_lo_conoce()
    {
        var v = Parse($$"""
        {"event":"messages.update","instance":"{{Instance}}","data":{"keyId":"3EB0AAA111","remoteJid":"status@broadcast",
         "fromMe":true,"participant":"124798898335975@lid","participantPn":"573104445566@s.whatsapp.net","status":"READ",
         "readTimestamp":1764763200,"statusView":true} }
        """);
        Assert.NotNull(v);
        Assert.Equal("124798898335975@lid", v!.ViewerJid);
        Assert.Equal("573104445566@s.whatsapp.net", v.ViewerPn);
    }

    [Theory]
    // Acuse de un chat normal.
    [InlineData("""{"event":"messages.update","instance":"INST","data":{"keyId":"X","remoteJid":"573001112233@s.whatsapp.net","participant":"573001112233@s.whatsapp.net","status":"READ"}}""")]
    // Solo entrega (sin lectura).
    [InlineData("""{"event":"messages.update","instance":"INST","data":{"keyId":"X","remoteJid":"status@broadcast","participant":"573001112233@s.whatsapp.net","status":"DELIVERY_ACK"}}""")]
    // Sin participante.
    [InlineData("""{"event":"messages.update","instance":"INST","data":{"keyId":"X","remoteJid":"status@broadcast","status":"READ"}}""")]
    // Otro evento.
    [InlineData("""{"event":"messages.upsert","instance":"INST","data":{"keyId":"X","remoteJid":"status@broadcast","participant":"5730@s.whatsapp.net","status":"READ"}}""")]
    // Instancia que no es de ECOREX.
    [InlineData("""{"event":"messages.update","instance":"otra","data":{"keyId":"X","remoteJid":"status@broadcast","participant":"5730@s.whatsapp.net","status":"READ"}}""")]
    public void Lo_que_no_es_una_vista_de_estado_se_ignora(string json)
        => Assert.Null(Parse(json.Replace("INST", Instance)));

    [Fact]
    public void IsMessagesUpdate_distingue_el_evento()
    {
        using var upd = JsonDocument.Parse("""{"event":"messages.update"}""");
        using var ups = JsonDocument.Parse("""{"event":"messages.upsert"}""");
        Assert.True(EvolutionWebhookParser.IsMessagesUpdate(upd.RootElement));
        Assert.False(EvolutionWebhookParser.IsMessagesUpdate(ups.RootElement));
    }

    [Theory]
    [InlineData("573001112233:12@s.whatsapp.net", "573001112233@s.whatsapp.net", "573001112233")]
    [InlineData("573001112233@C.US", "573001112233@c.us", "573001112233")]
    [InlineData("98765432101234@lid", "98765432101234@lid", null)]
    public void Normaliza_jid_y_extrae_telefono(string raw, string jid, string? phone)
    {
        var n = MarketingStatusViewRecorder.NormalizarJid(raw);
        Assert.Equal(jid, n);
        Assert.Equal(phone, MarketingStatusViewRecorder.TelefonoDe(n));
    }
}
