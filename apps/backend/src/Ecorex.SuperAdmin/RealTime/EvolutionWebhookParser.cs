using System.Text.Json;
using Ecorex.Application.Tenancy;

namespace Ecorex.SuperAdmin.RealTime;

/// <summary>Mensaje entrante normalizado a partir del webhook crudo de Evolution.</summary>
public sealed record ParsedInbound(Guid TenantId, IngestMessageRequest Payload);

/// <summary>Vista de un estado de WhatsApp publicado por la linea (ADR-0219): quien lo vio y cuando. ViewerPn = telefono
/// real del lector cuando WhatsApp lo manda con id privado (@lid) y Evolution conoce la pareja (parche: participantPn).</summary>
public sealed record ParsedStatusView(Guid TenantId, Guid LineId, string MessageId, string ViewerJid, DateTimeOffset? VistoAtUtc,
    string? ViewerPn = null);

/// <summary>
/// Traduce el payload crudo del webhook de Evolution (evento messages.upsert) a nuestro
/// formato de ingesta. El tenant se deduce del nombre de instancia ecorex_{tenant}_{linea}.
/// Devuelve null si el evento no es un mensaje entrante de texto procesable.
/// </summary>
public static class EvolutionWebhookParser
{
    public static ParsedInbound? Parse(JsonElement root)
    {
        if (root.ValueKind != JsonValueKind.Object) { return null; }

        // Evento: solo messages.upsert (entrante).
        if (root.TryGetProperty("event", out var ev) && ev.ValueKind == JsonValueKind.String)
        {
            var name = ev.GetString()!.Replace("_", ".").ToLowerInvariant();
            if (name != "messages.upsert") { return null; }
        }

        if (!root.TryGetProperty("instance", out var instEl) || instEl.ValueKind != JsonValueKind.String) { return null; }
        var instance = instEl.GetString()!;
        var tenantId = TenantFromInstance(instance);
        if (tenantId is null) { return null; }
        var lineId = LineFromInstance(instance);

        if (!root.TryGetProperty("data", out var data)) { return null; }
        if (data.ValueKind == JsonValueKind.Array)
        {
            data = data.EnumerateArray().FirstOrDefault();
        }
        if (data.ValueKind != JsonValueKind.Object) { return null; }

        // Reacciones (emoji sobre un mensaje): WhatsApp las envia como messages.upsert con
        // reactionMessage. NO son un mensaje de texto del cliente: no deben persistirse como mensaje
        // (saldria "(mensaje no soportado)") ni disparar al agente. Las ignoramos por completo.
        if (data.TryGetProperty("message", out var reactProbe) && reactProbe.ValueKind == JsonValueKind.Object
            && reactProbe.TryGetProperty("reactionMessage", out _))
        {
            return null;
        }

        if (!data.TryGetProperty("key", out var key) || key.ValueKind != JsonValueKind.Object) { return null; }

        // Ignorar los mensajes salientes (eco de lo que enviamos nosotros).
        if (key.TryGetProperty("fromMe", out var fromMe) && fromMe.ValueKind == JsonValueKind.True) { return null; }

        if (!key.TryGetProperty("remoteJid", out var jidEl) || jidEl.ValueKind != JsonValueKind.String) { return null; }
        var jid = jidEl.GetString()!;
        if (jid.Contains("@g.us")) { return null; } // grupos no soportados
        var phone = new string(jid.TakeWhile(c => c != '@').Where(char.IsDigit).ToArray());
        if (string.IsNullOrEmpty(phone)) { return null; }

        var externalId = key.TryGetProperty("id", out var idEl) && idEl.ValueKind == JsonValueKind.String
            ? idEl.GetString()!
            : Guid.NewGuid().ToString("N");

        var name2 = data.TryGetProperty("pushName", out var pn) && pn.ValueKind == JsonValueKind.String ? pn.GetString() : null;
        var isImage = IsImageMessage(data);
        var isAudio = IsAudioMessage(data);
        var isDocument = TryGetDocumentMessage(data, out var documentMessage);
        // Nombre ORIGINAL del archivo (documentMessage.fileName o .title): se usa como MediaFileName para que el
        // adjunto de la tarea sea legible y el TurnText muestre "[archivo adjunto: Factura...pdf]".
        var docFileName = isDocument ? ExtractDocFileName(documentMessage) : null;
        var body = ExtractText(data);
        if (string.IsNullOrWhiteSpace(body))
        {
            body = isImage ? "(imagen)"
                : isAudio ? "(nota de voz)"
                : isDocument ? (docFileName ?? "(documento)")
                : "(mensaje no soportado)";
        }

        DateTimeOffset? sentAt = null;
        if (data.TryGetProperty("messageTimestamp", out var ts) && ts.ValueKind == JsonValueKind.Number && ts.TryGetInt64(out var secs))
        {
            sentAt = DateTimeOffset.FromUnixTimeSeconds(secs);
        }

        // Para imagen/audio/documento marcamos el MessageType: el webhook descargara la media por el id del
        // mensaje (externalId = key.id) y la ingerira como adjunto, para que el agente pueda analizarla
        // (el documento lo LEE Gemini nativo; el audio se transcribe).
        var messageType = isImage ? "image" : isAudio ? "audio" : isDocument ? "document" : "text";
        var (adId, adTitle) = LeerAnuncioSinFallar(data);
        return new ParsedInbound(tenantId.Value,
            new IngestMessageRequest(phone, name2, externalId, body!, messageType, sentAt, lineId,
                RemoteJid: jid, MediaFileName: isDocument ? docFileName : null, AdSourceId: adId, AdTitle: adTitle));
    }

    /// <summary>El origen es un dato extra: si viene raro se ignora, nunca se pierde el mensaje del cliente.</summary>
    private static (string? Id, string? Titulo) LeerAnuncioSinFallar(JsonElement data)
    {
        try { return LeerAnuncio(data); }
        catch (InvalidOperationException) { return (null, null); }
    }

    /// <summary>
    /// ADR-0276: si el cliente escribio desde un anuncio "Clic a WhatsApp", WhatsApp adjunta al mensaje un
    /// <c>contextInfo.externalAdReply</c> con el id del anuncio (<c>sourceId</c>) y su titulo. Se busca en
    /// <c>data.contextInfo</c>, <c>data.message.contextInfo</c> y en el contextInfo de cada tipo de mensaje
    /// (<c>extendedTextMessage</c>, <c>imageMessage</c>...). Sin anuncio devuelve (null, null).
    /// </summary>
    public static (string? Id, string? Titulo) LeerAnuncio(JsonElement data)
    {
        if (data.ValueKind != JsonValueKind.Object) { return (null, null); }
        foreach (var ctx in Contextos(data))
        {
            if (!ctx.TryGetProperty("externalAdReply", out var ad) || ad.ValueKind != JsonValueKind.Object) { continue; }
            var id = Texto(ad, "sourceId");
            var tipo = Texto(ad, "sourceType");
            var conversion = Texto(ctx, "conversionSource");
            var esAnuncio = id is not null
                || string.Equals(tipo, "ad", StringComparison.OrdinalIgnoreCase)
                || (conversion?.Contains("ads", StringComparison.OrdinalIgnoreCase) ?? false);
            if (!esAnuncio) { continue; }
            // Sin id no se puede cruzar con la promocion, pero el origen igual queda marcado.
            return (id ?? "anuncio", Texto(ad, "title") ?? Texto(ad, "body"));
        }
        return (null, null);
    }

    private static IEnumerable<JsonElement> Contextos(JsonElement data)
    {
        if (data.TryGetProperty("contextInfo", out var c0) && c0.ValueKind == JsonValueKind.Object) { yield return c0; }
        if (!data.TryGetProperty("message", out var msg) || msg.ValueKind != JsonValueKind.Object) { yield break; }
        if (msg.TryGetProperty("contextInfo", out var c1) && c1.ValueKind == JsonValueKind.Object) { yield return c1; }
        foreach (var prop in msg.EnumerateObject())
        {
            if (prop.Value.ValueKind == JsonValueKind.Object
                && prop.Value.TryGetProperty("contextInfo", out var c2) && c2.ValueKind == JsonValueKind.Object)
            {
                yield return c2;
            }
        }
    }

    private static string? Texto(JsonElement e, string campo)
        => e.TryGetProperty(campo, out var v) && v.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(v.GetString())
            ? v.GetString()!.Trim() : null;

    private static bool IsImageMessage(JsonElement data) =>
        data.TryGetProperty("message", out var msg) && msg.ValueKind == JsonValueKind.Object
        && msg.TryGetProperty("imageMessage", out var im) && im.ValueKind == JsonValueKind.Object;

    // WhatsApp manda TANTO las notas de voz (ptt=true) COMO los audios normales dentro de audioMessage;
    // con detectar audioMessage basta para ambos.
    private static bool IsAudioMessage(JsonElement data) =>
        data.TryGetProperty("message", out var msg) && msg.ValueKind == JsonValueKind.Object
        && msg.TryGetProperty("audioMessage", out var am) && am.ValueKind == JsonValueKind.Object;

    // Documento (PDF/Excel/CSV...). WhatsApp lo envia como documentMessage directo, o envuelto en
    // documentWithCaptionMessage (cuando trae texto): se resuelve el documentMessage en ambos casos.
    private static bool TryGetDocumentMessage(JsonElement data, out JsonElement documentMessage)
    {
        documentMessage = default;
        if (!data.TryGetProperty("message", out var msg) || msg.ValueKind != JsonValueKind.Object) { return false; }
        if (msg.TryGetProperty("documentMessage", out var dm) && dm.ValueKind == JsonValueKind.Object)
        {
            documentMessage = dm;
            return true;
        }
        // Envoltura con caption: message.documentWithCaptionMessage.message.documentMessage
        if (msg.TryGetProperty("documentWithCaptionMessage", out var wrap) && wrap.ValueKind == JsonValueKind.Object
            && wrap.TryGetProperty("message", out var inner) && inner.ValueKind == JsonValueKind.Object
            && inner.TryGetProperty("documentMessage", out var dm2) && dm2.ValueKind == JsonValueKind.Object)
        {
            documentMessage = dm2;
            return true;
        }
        return false;
    }

    // Nombre original del archivo: fileName y, si falta, title.
    private static string? ExtractDocFileName(JsonElement documentMessage)
    {
        if (documentMessage.TryGetProperty("fileName", out var fn) && fn.ValueKind == JsonValueKind.String
            && !string.IsNullOrWhiteSpace(fn.GetString())) { return fn.GetString(); }
        if (documentMessage.TryGetProperty("title", out var ti) && ti.ValueKind == JsonValueKind.String
            && !string.IsNullOrWhiteSpace(ti.GetString())) { return ti.GetString(); }
        return null;
    }

    private static string? ExtractText(JsonElement data)
    {
        if (!data.TryGetProperty("message", out var msg) || msg.ValueKind != JsonValueKind.Object) { return null; }
        if (msg.TryGetProperty("conversation", out var c) && c.ValueKind == JsonValueKind.String) { return c.GetString(); }
        if (msg.TryGetProperty("extendedTextMessage", out var ext) && ext.ValueKind == JsonValueKind.Object
            && ext.TryGetProperty("text", out var t) && t.ValueKind == JsonValueKind.String) { return t.GetString(); }
        if (msg.TryGetProperty("imageMessage", out var im) && im.ValueKind == JsonValueKind.Object)
        {
            return im.TryGetProperty("caption", out var cap) && cap.ValueKind == JsonValueKind.String ? cap.GetString() : "(imagen)";
        }
        // Documento con texto del usuario: se devuelve el caption; sin caption -> null (el fallback usa el fileName).
        if (TryGetDocumentMessage(data, out var docMsg)
            && docMsg.TryGetProperty("caption", out var dcap) && dcap.ValueKind == JsonValueKind.String
            && !string.IsNullOrWhiteSpace(dcap.GetString()))
        {
            return dcap.GetString();
        }
        return null;
    }

    /// <summary>True si el evento es messages.update (acuses de entrega/lectura). Solo nos interesan los de estados.</summary>
    public static bool IsMessagesUpdate(JsonElement root)
        => root.ValueKind == JsonValueKind.Object
            && root.TryGetProperty("event", out var ev) && ev.ValueKind == JsonValueKind.String
            && ev.GetString()!.Replace("_", ".").Equals("messages.update", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Vista de un estado PROPIO (ADR-0219). Evolution de serie descarta los acuses de status@broadcast; el parche
    /// de evo2 los emite como messages.update con remoteJid=status@broadcast, keyId=id del estado, participant=
    /// jid de quien lo vio y readTimestamp (segundos). Solo cuenta lectura/reproduccion, no la simple entrega.
    /// Null si no es una vista de estado valida.
    /// </summary>
    public static ParsedStatusView? ParseStatusView(JsonElement root)
    {
        if (!IsMessagesUpdate(root)) { return null; }
        if (!root.TryGetProperty("instance", out var instEl) || instEl.ValueKind != JsonValueKind.String) { return null; }
        var tenantId = TenantFromInstance(instEl.GetString()!);
        var lineId = LineFromInstance(instEl.GetString()!);
        if (tenantId is null || lineId is null) { return null; }

        if (!root.TryGetProperty("data", out var data)) { return null; }
        if (data.ValueKind == JsonValueKind.Array) { data = data.EnumerateArray().FirstOrDefault(); }
        if (data.ValueKind != JsonValueKind.Object) { return null; }

        var key = data.TryGetProperty("key", out var k) && k.ValueKind == JsonValueKind.Object ? k : default;
        var remoteJid = Str(data, "remoteJid") ?? (key.ValueKind == JsonValueKind.Object ? Str(key, "remoteJid") : null);
        if (!string.Equals(remoteJid, "status@broadcast", StringComparison.OrdinalIgnoreCase)) { return null; }

        var messageId = Str(data, "keyId") ?? (key.ValueKind == JsonValueKind.Object ? Str(key, "id") : null);
        var viewer = Str(data, "participant") ?? (key.ValueKind == JsonValueKind.Object ? Str(key, "participant") : null);
        if (string.IsNullOrWhiteSpace(messageId) || string.IsNullOrWhiteSpace(viewer) || !viewer.Contains('@')) { return null; }

        DateTimeOffset? at = null;
        if (data.TryGetProperty("readTimestamp", out var ts))
        {
            long secs = ts.ValueKind == JsonValueKind.Number && ts.TryGetInt64(out var n) ? n
                : ts.ValueKind == JsonValueKind.String && long.TryParse(ts.GetString(), out var s) ? s : 0;
            if (secs > 1_000_000_000_000) { secs /= 1000; } // vino en milisegundos
            if (secs > 0) { at = DateTimeOffset.FromUnixTimeSeconds(secs); }
        }
        var status = (Str(data, "status") ?? string.Empty).ToUpperInvariant();
        var leido = at != null || status.Contains("READ") || status.Contains("PLAYED");
        if (!leido) { return null; }

        var pn = Str(data, "participantPn") ?? Str(data, "participantAlt")
            ?? (key.ValueKind == JsonValueKind.Object ? Str(key, "participantPn") ?? Str(key, "participantAlt") : null);
        if (string.IsNullOrWhiteSpace(pn) || !pn.Contains('@')) { pn = null; }

        return new ParsedStatusView(tenantId.Value, lineId.Value, messageId.Trim(), viewer.Trim(), at, pn?.Trim());
    }

    private static string? Str(JsonElement obj, string name)
        => obj.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

    // Instancia ecorex_{tenant:N}_{linea:N} -> tenant Guid.
    private static Guid? TenantFromInstance(string instance)
    {
        const string prefix = "ecorex_";
        if (!instance.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) { return null; }
        var rest = instance[prefix.Length..];
        var sep = rest.IndexOf('_');
        var tenantPart = sep > 0 ? rest[..sep] : rest;
        return Guid.TryParseExact(tenantPart, "N", out var id) ? id : null;
    }

    // Instancia ecorex_{tenant:N}_{linea:N} -> linea Guid (WhatsAppLine.Id). Null si no viene.
    private static Guid? LineFromInstance(string instance)
    {
        const string prefix = "ecorex_";
        if (!instance.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) { return null; }
        var rest = instance[prefix.Length..];
        var sep = rest.IndexOf('_');
        if (sep <= 0 || sep + 1 >= rest.Length) { return null; }
        var linePart = rest[(sep + 1)..];
        return Guid.TryParseExact(linePart, "N", out var id) ? id : null;
    }
}
