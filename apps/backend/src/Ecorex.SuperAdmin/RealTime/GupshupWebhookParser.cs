using System.Globalization;
using System.Text.Json;

namespace Ecorex.SuperAdmin.RealTime;

/// <summary>Mensaje entrante de un webhook de Gupshup (formato v2), ya normalizado. La linea NO sale del payload:
/// el webhook es por linea (/webhooks/gupshup/{lineId}), asi que aqui solo viaja el contacto y el contenido.</summary>
/// <param name="MediaKind">"image" | "document" | "audio" | "video"; null si es texto u otro tipo.</param>
public sealed record GupshupParsedMessage(string Phone, string? Name, string ExternalId, string Body, DateTimeOffset? SentAt,
    string? MediaLink = null, string? MediaMime = null, string? MediaKind = null, string? MediaFileName = null);

/// <summary>Estado de entrega de un mensaje SALIENTE (evento <c>message-event</c>). Gupshup manda dos ids: su
/// UUID (<see cref="GsId"/>, el <c>messageId</c> que devuelve el envio y que guardamos en Message.ExternalId) y
/// el wamid de Meta (<see cref="Id"/> en sent/delivered/read; en enqueued/failed <c>id</c> es el UUID). Se
/// correlaciona por cualquiera de los dos.</summary>
public sealed record GupshupStatusUpdate(
    string Status, string? RecipientPhone, string? GsId, string? Id, string? WhatsAppMessageId,
    string? ErrorCode, string? ErrorMessage, string? ErrorRaw = null)
{
    public bool IsFailure => Status.Equals("failed", StringComparison.OrdinalIgnoreCase);

    /// <summary>Ids con los que buscar el saliente (sin vacios ni repetidos).</summary>
    public IReadOnlyList<string> MatchIds =>
        new[] { GsId, Id, WhatsAppMessageId }
            .Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x!).Distinct(StringComparer.Ordinal).ToList();
}

/// <summary>Cambio de estado de una plantilla HSM (evento <c>template-event</c>, subtipo status-update).
/// <see cref="Status"/> viene normalizado a MAYUSCULAS (Gupshup lo manda a veces en minuscula).</summary>
public sealed record GupshupTemplateEvent(string? TemplateId, string? ElementName, string? Language, string Status, string? Reason);

/// <summary>Resultado de parsear un POST del webhook de Gupshup: puede traer mensajes, estados o plantillas.</summary>
public sealed record GupshupWebhookBatch(
    IReadOnlyList<GupshupParsedMessage> Messages,
    IReadOnlyList<GupshupStatusUpdate> Statuses,
    IReadOnlyList<GupshupTemplateEvent> Templates)
{
    public bool IsEmpty => Messages.Count == 0 && Statuses.Count == 0 && Templates.Count == 0;
}

/// <summary>
/// Traduce el payload del webhook de Gupshup (formato v2: <c>{ app, timestamp, version, type, payload }</c>) a
/// mensajes entrantes, estados de entrega y estados de plantilla (ADR-0215). Tolerante a un objeto o a un
/// arreglo de eventos y a variaciones de campos documentadas de forma inconsistente por Gupshup
/// (quick_reply / button_reply / list_reply; status en mayuscula o minuscula). Ignora user-event, billing-event
/// y demas tipos.
/// </summary>
public static class GupshupWebhookParser
{
    public static GupshupWebhookBatch Parse(JsonElement root)
    {
        var messages = new List<GupshupParsedMessage>();
        var statuses = new List<GupshupStatusUpdate>();
        var templates = new List<GupshupTemplateEvent>();
        if (root.ValueKind == JsonValueKind.Array)
        {
            foreach (var e in root.EnumerateArray()) { ParseEvent(e, messages, statuses, templates); }
        }
        else if (root.ValueKind == JsonValueKind.Object)
        {
            ParseEvent(root, messages, statuses, templates);
        }
        return new GupshupWebhookBatch(messages, statuses, templates);
    }

    private static void ParseEvent(JsonElement evt, List<GupshupParsedMessage> messages,
        List<GupshupStatusUpdate> statuses, List<GupshupTemplateEvent> templates)
    {
        if (evt.ValueKind != JsonValueKind.Object) { return; }
        if (!evt.TryGetProperty("payload", out var p) || p.ValueKind != JsonValueKind.Object) { return; }
        var type = Str(evt, "type")?.Trim().ToLowerInvariant();
        switch (type)
        {
            case "message":
                if (ParseMessage(evt, p) is { } m) { messages.Add(m); }
                break;
            case "message-event":
                if (ParseStatus(p) is { } s) { statuses.Add(s); }
                break;
            case "template-event":
                if (ParseTemplate(p) is { } t) { templates.Add(t); }
                break;
        }
    }

    private static GupshupParsedMessage? ParseMessage(JsonElement evt, JsonElement p)
    {
        var id = Str(p, "id");
        string? phone = null, name = null;
        if (p.TryGetProperty("sender", out var sender) && sender.ValueKind == JsonValueKind.Object)
        {
            phone = Str(sender, "phone");
            name = Str(sender, "name");
        }
        phone ??= Str(p, "source");
        var digits = new string((phone ?? string.Empty).Where(char.IsDigit).ToArray());
        if (digits.Length == 0) { return null; }

        var kind = Str(p, "type")?.Trim().ToLowerInvariant() ?? "text";
        var inner = p.TryGetProperty("payload", out var ip) && ip.ValueKind == JsonValueKind.Object ? ip : default;
        var sentAt = Timestamp(evt);
        var externalId = string.IsNullOrWhiteSpace(id) ? $"gs-{Guid.NewGuid():N}" : id!;

        string body;
        string? link = null, mime = null, mediaKind = null, fileName = null;
        switch (kind)
        {
            case "text":
                body = Str(inner, "text") ?? string.Empty;
                break;
            case "image":
            case "video":
            case "audio":
            case "file":
            case "sticker":
                link = Str(inner, "url");
                mime = Str(inner, "contentType");
                mediaKind = kind switch { "file" => "document", "sticker" => "image", _ => kind };
                fileName = kind == "file" ? Str(inner, "name") : null;
                body = Str(inner, "caption") ?? $"({mediaKind})";
                break;
            case "quick_reply":
            case "button_reply":
            case "button":
                body = Str(inner, "text") ?? Str(inner, "title") ?? Str(inner, "postbackText") ?? string.Empty;
                break;
            case "list_reply":
                body = Str(inner, "title") ?? Str(inner, "reply") ?? Str(inner, "postbackText") ?? string.Empty;
                break;
            case "location":
                body = $"Ubicacion: {Num(inner, "latitude")}, {Num(inner, "longitude")}";
                break;
            default:
                body = $"({kind})";
                break;
        }
        if (string.IsNullOrWhiteSpace(body) && link is null) { return null; }
        return new GupshupParsedMessage(digits, name, externalId, body, sentAt, link, mime, mediaKind, fileName);
    }

    private static GupshupStatusUpdate? ParseStatus(JsonElement p)
    {
        var status = Str(p, "type")?.Trim().ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(status)) { return null; }
        var inner = p.TryGetProperty("payload", out var ip) && ip.ValueKind == JsonValueKind.Object ? ip : default;
        string? code = null, reason = null, raw = null;
        if (status == "failed" && inner.ValueKind == JsonValueKind.Object)
        {
            code = inner.TryGetProperty("code", out var c)
                ? (c.ValueKind == JsonValueKind.Number ? c.GetRawText() : c.ValueKind == JsonValueKind.String ? c.GetString() : null)
                : null;
            reason = Str(inner, "reason") ?? Str(inner, "message");
            raw = inner.GetRawText();
        }
        return new GupshupStatusUpdate(
            status!, Str(p, "destination"), Str(p, "gsId"), Str(p, "id"), Str(inner, "whatsappMessageId"),
            string.IsNullOrWhiteSpace(code) ? null : code, string.IsNullOrWhiteSpace(reason) ? null : reason, raw);
    }

    private static GupshupTemplateEvent? ParseTemplate(JsonElement p)
    {
        var sub = Str(p, "type")?.Trim().ToLowerInvariant();
        if (sub is not null && sub != "status-update") { return null; }   // category-update / quality-update: no aplican
        var status = Str(p, "status");
        if (string.IsNullOrWhiteSpace(status)) { return null; }
        return new GupshupTemplateEvent(Str(p, "id"), Str(p, "elementName"), Str(p, "languageCode"),
            status!.Trim().ToUpperInvariant(), Str(p, "rejectedReason") ?? Str(p, "reason"));
    }

    // timestamp del sobre en MILISEGUNDOS epoch (o segundos, por robustez).
    private static DateTimeOffset? Timestamp(JsonElement evt)
    {
        if (!evt.TryGetProperty("timestamp", out var ts)) { return null; }
        long n;
        if (ts.ValueKind == JsonValueKind.Number && ts.TryGetInt64(out var v)) { n = v; }
        else if (ts.ValueKind == JsonValueKind.String && long.TryParse(ts.GetString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var sv)) { n = sv; }
        else { return null; }
        try
        {
            return n > 100_000_000_000 ? DateTimeOffset.FromUnixTimeMilliseconds(n) : DateTimeOffset.FromUnixTimeSeconds(n);
        }
        catch (ArgumentOutOfRangeException) { return null; }
    }

    private static string? Str(JsonElement el, string prop)
        => el.ValueKind == JsonValueKind.Object && el.TryGetProperty(prop, out var v) && v.ValueKind == JsonValueKind.String
            ? v.GetString()
            : null;

    private static string Num(JsonElement el, string prop)
        => el.ValueKind == JsonValueKind.Object && el.TryGetProperty(prop, out var v)
            ? (v.ValueKind == JsonValueKind.Number ? v.GetRawText() : v.ValueKind == JsonValueKind.String ? v.GetString() ?? "" : "")
            : "";
}
