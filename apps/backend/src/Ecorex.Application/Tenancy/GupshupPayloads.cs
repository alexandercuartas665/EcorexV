using System.Text.Json;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;

namespace Ecorex.Application.Tenancy;

/// <summary>
/// Armado PURO (sin red) de los cuerpos que se mandan a Gupshup (ADR-0215), aislado del cliente HTTP para poder
/// testearlo. Self-serve usa form-urlencoded con un campo <c>message</c>/<c>template</c> en JSON; partner usa
/// el formato de la Cloud API de Meta (v3 passthrough).
/// </summary>
public static class GupshupPayloads
{
    private static readonly JsonSerializerOptions Json = new() { DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull };

    // ===== Self-serve (api.gupshup.io/wa/api/v1) =============================================

    /// <summary>Campo <c>message</c> (JSON) de un mensaje de sesion self-serve: texto o media por URL.</summary>
    public static string SessionMessageJson(MessageMediaType kind, string? text, string? url, string? caption, string? fileName)
    {
        var cap = string.IsNullOrWhiteSpace(caption) ? null : caption;
        object msg = kind switch
        {
            MessageMediaType.Image => new { type = "image", originalUrl = url, previewUrl = url, caption = cap },
            MessageMediaType.Video => new { type = "video", url, caption = cap },
            MessageMediaType.Audio => new { type = "audio", url },
            MessageMediaType.Document => new { type = "file", url, filename = string.IsNullOrWhiteSpace(fileName) ? "documento" : fileName },
            _ => new { type = "text", text = text ?? string.Empty }
        };
        return JsonSerializer.Serialize(msg, Json);
    }

    /// <summary>Formulario de /wa/api/v1/msg.</summary>
    public static IReadOnlyList<KeyValuePair<string, string>> SelfServeMessageForm(GupshupCreds c, string toPhone, string messageJson) =>
    [
        new("channel", "whatsapp"),
        new("source", c.SourcePhone),
        new("destination", toPhone),
        new("src.name", c.AppName ?? string.Empty),
        new("message", messageJson)
    ];

    /// <summary>Formulario de /wa/api/v1/template/msg: <c>template={"id","params"}</c> y, si la plantilla tiene
    /// header de media, <c>message</c> con el archivo ({"type":"image","image":{"link"}}).</summary>
    public static IReadOnlyList<KeyValuePair<string, string>> SelfServeTemplateForm(GupshupCreds c, string toPhone, string templateId,
        IReadOnlyList<string> bodyParams, string? headerMediaType, string? headerMediaUrl, string? headerMediaFileName)
    {
        var form = new List<KeyValuePair<string, string>>
        {
            new("channel", "whatsapp"),
            new("source", c.SourcePhone),
            new("destination", toPhone),
            new("src.name", c.AppName ?? string.Empty),
            new("template", JsonSerializer.Serialize(new { id = templateId, @params = bodyParams.ToArray() }))
        };
        if (HeaderMedia(headerMediaType, headerMediaUrl, headerMediaFileName) is { } media)
        {
            form.Add(new("message", JsonSerializer.Serialize(media, Json)));
        }
        return form;
    }

    // ===== Partner v3 (formato Cloud API de Meta) =============================================

    public static Dictionary<string, object?> V3Text(string toPhone, string text) =>
        V3(toPhone, "text", new { body = text, preview_url = false });

    public static Dictionary<string, object?> V3Media(string toPhone, MessageMediaType kind, string url, string? caption, string? fileName)
    {
        var type = kind switch
        {
            MessageMediaType.Image => "image",
            MessageMediaType.Video => "video",
            MessageMediaType.Audio => "audio",
            _ => "document"
        };
        var body = new Dictionary<string, object?> { ["link"] = url };
        if (!string.IsNullOrWhiteSpace(caption) && type != "audio") { body["caption"] = caption; }
        if (type == "document") { body["filename"] = string.IsNullOrWhiteSpace(fileName) ? "documento" : fileName; }
        return V3(toPhone, type, body);
    }

    public static Dictionary<string, object?> V3Reaction(string toPhone, string messageId, string emoji) =>
        V3(toPhone, "reaction", new { message_id = messageId, emoji });

    /// <summary>Plantilla en formato Meta: header de media, parametros del cuerpo y botones URL dinamicos.</summary>
    public static Dictionary<string, object?> V3Template(string toPhone, string templateName, string language,
        IReadOnlyList<string> bodyParams, string? headerMediaType, string? headerMediaUrl, string? headerMediaFileName,
        IReadOnlyList<WhatsAppUrlButtonParam>? urlButtons)
    {
        var components = new List<object>();
        if (HeaderMedia(headerMediaType, headerMediaUrl, headerMediaFileName) is { } media)
        {
            components.Add(new { type = "header", parameters = new[] { media } });
        }
        if (bodyParams.Count > 0)
        {
            components.Add(new { type = "body", parameters = bodyParams.Select(p => new { type = "text", text = p }).ToArray() });
        }
        foreach (var b in urlButtons ?? [])
        {
            components.Add(new Dictionary<string, object?>
            {
                ["type"] = "button",
                ["sub_type"] = "url",
                ["index"] = b.Index.ToString(System.Globalization.CultureInfo.InvariantCulture),
                ["parameters"] = new[] { new { type = "text", text = b.Text } }
            });
        }
        var template = new Dictionary<string, object?>
        {
            ["name"] = templateName,
            ["language"] = new { policy = "deterministic", code = language }
        };
        if (components.Count > 0) { template["components"] = components; }
        return V3(toPhone, "template", template);
    }

    private static Dictionary<string, object?> V3(string toPhone, string type, object body) => new()
    {
        ["messaging_product"] = "whatsapp",
        ["recipient_type"] = "individual",
        ["to"] = toPhone,
        ["type"] = type,
        [type] = body
    };

    // Header de media de plantilla: { type:"image"|"document"|"video", <tipo>:{ link, filename? } }.
    private static Dictionary<string, object?>? HeaderMedia(string? headerMediaType, string? headerMediaUrl, string? headerMediaFileName)
    {
        if (string.IsNullOrWhiteSpace(headerMediaType) || string.IsNullOrWhiteSpace(headerMediaUrl)) { return null; }
        var kind = headerMediaType!.Trim().ToLowerInvariant();
        var obj = new Dictionary<string, object?> { ["link"] = headerMediaUrl!.Trim() };
        if (kind == "document")
        {
            obj["filename"] = !string.IsNullOrWhiteSpace(headerMediaFileName) ? headerMediaFileName!.Trim() : FileNameFromUrl(headerMediaUrl!);
        }
        return new Dictionary<string, object?> { ["type"] = kind, [kind] = obj };
    }

    private static string FileNameFromUrl(string url)
    {
        var last = url.Split('?', '#')[0].TrimEnd('/').Split('/').LastOrDefault();
        if (string.IsNullOrWhiteSpace(last)) { return "documento"; }
        try { return Uri.UnescapeDataString(last); } catch (UriFormatException) { return last; }
    }

    // ===== Crear plantilla (partner) ==========================================================

    /// <summary>Compila una plantilla guardada (tokens {{cliente}}) al borrador de Gupshup: cuerpo con {{1}}..{{n}},
    /// ejemplo con los valores sustituidos, tipo segun el header y botones en el formato de Gupshup.</summary>
    public static GupshupTemplateDraft BuildDraft(WhatsAppTemplate t)
    {
        var body = WhatsAppTemplateComponents.CompileBody(t.BodyText, WhatsAppTemplateComponents.ParseVariables(t.VariablesJson));
        var example = body.Text;
        for (var i = 0; i < body.Examples.Count; i++)
        {
            example = example.Replace("{{" + (i + 1) + "}}", body.Examples[i], StringComparison.Ordinal);
        }
        var mediaFormat = WhatsAppTemplateComponents.MediaHeaderFormat(t.HeaderType);
        var templateType = mediaFormat ?? "TEXT";
        var header = t.HeaderType == WhatsAppTemplateHeaderType.Text && !string.IsNullOrWhiteSpace(t.HeaderText) ? t.HeaderText!.Trim() : null;
        var footer = string.IsNullOrWhiteSpace(t.FooterText) ? null : t.FooterText!.Trim();
        return new GupshupTemplateDraft(
            t.Name, t.Language, WhatsAppTemplateComponents.MetaCategory(t.Category), templateType,
            body.Text, example, header, footer, ButtonsJson(t.ButtonsJson),
            mediaFormat is null || string.IsNullOrWhiteSpace(t.HeaderMediaUrl) ? null : t.HeaderMediaUrl!.Trim());
    }

    /// <summary>Botones guardados -> formato de Gupshup: [{type:"QUICK_REPLY",text},{type:"URL",text,url},
    /// {type:"PHONE_NUMBER",text,phone_number}]. Null si no hay.</summary>
    public static string? ButtonsJson(string? buttonsJson)
    {
        var list = WhatsAppTemplateButtons.Normalize(WhatsAppTemplateButtons.FromJson(buttonsJson));
        if (list.Count == 0) { return null; }
        var items = list.Select(b => b.Type switch
        {
            WhatsAppTemplateButtons.Url => (object)new { type = "URL", text = b.Text, url = b.Url },
            WhatsAppTemplateButtons.Phone => new { type = "PHONE_NUMBER", text = b.Text, phone_number = b.PhoneNumber },
            _ => new { type = "QUICK_REPLY", text = b.Text }
        });
        return JsonSerializer.Serialize(items);
    }

    /// <summary>Formulario de POST /partner/app/{appId}/templates. <paramref name="exampleMediaHandle"/> es el
    /// handle de la subida del archivo de ejemplo (header de media), si aplica.</summary>
    public static IReadOnlyList<KeyValuePair<string, string>> CreateTemplateForm(GupshupTemplateDraft d, string? exampleMediaHandle)
    {
        var form = new List<KeyValuePair<string, string>>
        {
            new("elementName", d.ElementName),
            new("languageCode", d.LanguageCode),
            new("category", d.Category),
            new("templateType", d.TemplateType),
            new("vertical", "ECOREX"),
            new("content", d.Content),
            new("example", d.Example),
            new("enableSample", "true"),
            new("allowTemplateCategoryChange", "false")
        };
        if (!string.IsNullOrWhiteSpace(d.Header)) { form.Add(new("header", d.Header!)); form.Add(new("exampleHeader", d.Header!)); }
        if (!string.IsNullOrWhiteSpace(d.Footer)) { form.Add(new("footer", d.Footer!)); }
        if (!string.IsNullOrWhiteSpace(d.ButtonsJson)) { form.Add(new("buttons", d.ButtonsJson!)); }
        if (!string.IsNullOrWhiteSpace(exampleMediaHandle)) { form.Add(new("exampleMedia", exampleMediaHandle!)); }
        return form;
    }
}
