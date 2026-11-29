using System.Text.Json;
using System.Text.RegularExpressions;

namespace Ecorex.Application.Tenancy;

/// <summary>
/// Parseo PURO (sin red) de una plantilla tal como la lista Gupshup (ADR-0215): <c>id</c> (UUID de Gupshup),
/// <c>elementName</c> (nombre en Meta), <c>languageCode</c>, <c>status</c>, <c>category</c>, <c>templateType</c>
/// y el contenido en <c>containerMeta</c> (JSON EN STRING: data/header/footer/buttons/sampleText) o en <c>data</c>.
/// Si el item trae <c>components</c> (formato Meta) se reutiliza el parser de YCloud. Las variables del cuerpo son
/// POSICIONALES; sus ejemplos se recuperan alineando el cuerpo con <c>sampleText</c>.
/// </summary>
public static class GupshupTemplateParser
{
    /// <summary>Parsea un item. Null si no trae nombre (item invalido).</summary>
    public static WhatsAppRemoteTemplate? ParseItem(JsonElement it)
    {
        if (it.ValueKind != JsonValueKind.Object) { return null; }
        var name = Str(it, "elementName") ?? Str(it, "name");
        if (string.IsNullOrWhiteSpace(name)) { return null; }
        var status = (Str(it, "status") ?? "UNKNOWN").Trim().ToUpperInvariant();
        var language = Str(it, "languageCode") ?? Str(it, "language");
        var id = Str(it, "id");
        var reason = Str(it, "reason") ?? Str(it, "rejectedReason");
        var category = Str(it, "category")?.Trim().ToUpperInvariant();
        var templateType = Str(it, "templateType")?.Trim().ToUpperInvariant();

        // Formato Meta (components): mismo parseo que YCloud.
        if (it.TryGetProperty("components", out var comps) && comps.ValueKind == JsonValueKind.Array)
        {
            var (hf, ht, bt, ft, ex, btns) = YCloudTemplateParser.ParseComponents(it);
            return new WhatsAppRemoteTemplate(name!, language, status, id, reason, category, hf, ht, bt, ft, ex, btns);
        }

        // Formato Gupshup: containerMeta (string con JSON) manda; data es el respaldo.
        string? body = null, header = null, footer = null, sample = null;
        List<WhatsAppTemplateButtonInfo>? buttons = null;
        if (ContainerMeta(it) is { } meta)
        {
            using (meta)
            {
                var root = meta.RootElement;
                body = Str(root, "data");
                header = Str(root, "header");
                footer = Str(root, "footer");
                sample = Str(root, "sampleText");
                if (root.TryGetProperty("buttons", out var arr) && arr.ValueKind == JsonValueKind.Array)
                {
                    buttons = ParseButtons(arr);
                }
            }
        }
        body ??= Str(it, "data");

        var headerFormat = templateType is "IMAGE" or "VIDEO" or "DOCUMENT"
            ? templateType
            : string.IsNullOrWhiteSpace(header) ? null : "TEXT";
        return new WhatsAppRemoteTemplate(
            name!, language, status, id, reason, category,
            headerFormat, headerFormat == "TEXT" ? header : null, body, footer,
            ExtractExamples(body, sample), buttons);
    }

    /// <summary>Valores de ejemplo de {{1}}..{{n}} alineando el cuerpo con su texto de muestra
    /// ("Hola {{1}}, pedido {{2}}" + "Hola Ana, pedido 42" -> ["Ana","42"]). Null si no se puede alinear.</summary>
    public static IReadOnlyList<string>? ExtractExamples(string? body, string? sample)
    {
        if (string.IsNullOrWhiteSpace(body) || string.IsNullOrWhiteSpace(sample)) { return null; }
        var placeholders = Regex.Matches(body, @"\{\{\s*(\d+)\s*\}\}");
        if (placeholders.Count == 0) { return null; }
        // Trozos literales escapados unidos por un grupo de captura por placeholder.
        var literals = Regex.Split(body, @"\{\{\s*\d+\s*\}\}");
        var pattern = "^" + string.Join("(.+?)", literals.Select(Regex.Escape)) + "$";
        Match m;
        try { m = Regex.Match(sample, pattern, RegexOptions.Singleline, TimeSpan.FromMilliseconds(200)); }
        catch (RegexMatchTimeoutException) { return null; }
        if (!m.Success || m.Groups.Count - 1 != placeholders.Count) { return null; }
        // Ordena por el numero del placeholder (el cuerpo podria usarlos fuera de orden).
        var byNumber = new SortedDictionary<int, string>();
        for (var i = 0; i < placeholders.Count; i++)
        {
            var n = int.Parse(placeholders[i].Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);
            byNumber.TryAdd(n, m.Groups[i + 1].Value);
        }
        return byNumber.Values.ToList();
    }

    private static JsonDocument? ContainerMeta(JsonElement it)
    {
        if (!it.TryGetProperty("containerMeta", out var cm)) { return null; }
        try
        {
            return cm.ValueKind switch
            {
                JsonValueKind.String when !string.IsNullOrWhiteSpace(cm.GetString()) => JsonDocument.Parse(cm.GetString()!),
                JsonValueKind.Object => JsonDocument.Parse(cm.GetRawText()),
                _ => null
            };
        }
        catch (JsonException) { return null; }
    }

    private static List<WhatsAppTemplateButtonInfo>? ParseButtons(JsonElement arr)
    {
        var list = new List<WhatsAppTemplateButtonInfo>();
        foreach (var b in arr.EnumerateArray())
        {
            if (b.ValueKind != JsonValueKind.Object) { continue; }
            var type = Str(b, "type")?.ToUpperInvariant();
            if (string.IsNullOrWhiteSpace(type)) { continue; }
            var url = Str(b, "url");
            var hasVar = !string.IsNullOrWhiteSpace(url) && url!.Contains("{{", StringComparison.Ordinal);
            list.Add(new WhatsAppTemplateButtonInfo(type!, Str(b, "text"), url, Str(b, "phone_number"), hasVar));
        }
        return list.Count > 0 ? list : null;
    }

    private static string? Str(JsonElement el, string prop)
        => el.ValueKind == JsonValueKind.Object && el.TryGetProperty(prop, out var v) && v.ValueKind == JsonValueKind.String
            ? v.GetString()
            : null;
}
