using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Ecorex.Application.Forms;
using Ecorex.Domain.Enums;

namespace Ecorex.Application.Rules.Verbs;

/// <summary>Lo que el verbo sabe de un campo del formulario origen para mostrarlo legible.</summary>
public sealed record FormFieldMeta(string FieldCode, string Label, FormControlType ControlType, string? OptionsJson);

/// <summary>
/// Texto LEGIBLE de los valores de un formulario para titulos y descripciones de tareas (ADR-0252). Nunca vuelca
/// JSON ni ids crudos: una Geografia sale "Ciudad, Departamento, Pais"; una opcion (Select/Radio/MultiCheck) sale con
/// su etiqueta; "otro" usa el campo {campo}_otro si existe; un Toggle sale Si/No. Puro (sin EF), testeable.
/// </summary>
public static partial class FormValueText
{
    /// <summary>Valor legible de un campo; null si queda vacio.</summary>
    public static string? Display(string field, IReadOnlyDictionary<string, string?> data,
        IReadOnlyDictionary<string, FormFieldMeta>? meta)
    {
        var raw = data.GetValueOrDefault(field)?.Trim();
        if (string.IsNullOrEmpty(raw))
        {
            return null;
        }

        FormFieldMeta? m = null;
        meta?.TryGetValue(field, out m);
        switch (m?.ControlType)
        {
            case FormControlType.Select or FormControlType.Radio:
                return OptionText(field, raw, m.OptionsJson, data);
            case FormControlType.MultiCheck:
                var labels = FormFieldValidator.ParseMultiValues(raw)
                    .Select(v => OptionText(field, v, m.OptionsJson, data))
                    .Where(v => !string.IsNullOrWhiteSpace(v))
                    .ToList();
                return labels.Count == 0 ? null : string.Join(", ", labels);
            case FormControlType.Toggle:
                return bool.TryParse(raw, out var b) ? (b ? "Si" : "No") : raw;
        }

        // Geografia (o cualquier valor que sea un objeto de ubicacion, aunque no haya metadatos). Ubicacion con
        // todas sus partes vacias = vacio (nunca el JSON).
        return GeoText(raw) switch
        {
            null => raw,
            "" => null,
            var geo => geo,
        };
    }

    /// <summary>Etiqueta de la opcion elegida. "otro" con {campo}_otro diligenciado usa ese texto. Id desconocido =
    /// el texto tal cual.</summary>
    internal static string? OptionText(string field, string value, string? optionsJson,
        IReadOnlyDictionary<string, string?> data)
    {
        var v = value.Trim();
        if (v.Equals("otro", StringComparison.OrdinalIgnoreCase)
            && data.GetValueOrDefault(field + "_otro")?.Trim() is { Length: > 0 } otro)
        {
            return otro;
        }

        var opt = FormFieldValidator.ParseOptions(optionsJson).FirstOrDefault(o =>
            string.Equals(o.Id, v, StringComparison.OrdinalIgnoreCase)
            || string.Equals(o.Value, v, StringComparison.OrdinalIgnoreCase));
        return string.IsNullOrWhiteSpace(opt?.Label) ? v : opt.Label.Trim();
    }

    /// <summary>"Ciudad, Departamento, Pais" de un JSON de ubicacion (omite partes vacias); "" si es una ubicacion
    /// sin partes; null si no es un objeto de ubicacion.</summary>
    internal static string? GeoText(string raw)
    {
        if (!raw.StartsWith('{'))
        {
            return null;
        }

        try
        {
            using var doc = JsonDocument.Parse(raw);
            if (doc.RootElement.ValueKind != JsonValueKind.Object)
            {
                return null;
            }

            var isGeo = false;
            string? Part(string name)
            {
                foreach (var p in doc.RootElement.EnumerateObject())
                {
                    if (p.Name.Equals(name, StringComparison.OrdinalIgnoreCase))
                    {
                        isGeo = true;
                        return p.Value.ValueKind == JsonValueKind.String ? p.Value.GetString()?.Trim() : null;
                    }
                }

                return null;
            }

            var parts = new[] { Part("Ciudad"), Part("Departamento"), Part("Pais") }
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .ToList();
            if (!isGeo)
            {
                return null;
            }

            return string.Join(", ", parts.Distinct(StringComparer.OrdinalIgnoreCase));
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>Plantilla con tokens {campo} legibles. Con <paramref name="dropEmptyClauses"/> quita las frases
    /// (separadas por punto o salto de linea) cuyos tokens quedaron TODOS vacios, asi "Area: {area}." no deja
    /// "Area: ." colgando. Null si no hay plantilla.</summary>
    public static string? Render(string? template, IReadOnlyDictionary<string, string?> data,
        IReadOnlyDictionary<string, FormFieldMeta>? meta, bool dropEmptyClauses)
    {
        if (string.IsNullOrWhiteSpace(template))
        {
            return null;
        }

        string Fill(string text) => TokenRegex().Replace(text, t => Display(t.Groups[1].Value.Trim(), data, meta) ?? string.Empty);

        if (!dropEmptyClauses)
        {
            return Tidy(Fill(template));
        }

        var lines = new List<string>();
        foreach (var line in template.Replace("\r\n", "\n").Split('\n'))
        {
            var kept = new List<string>();
            foreach (var clause in ClauseRegex().Split(line))
            {
                var tokens = TokenRegex().Matches(clause);
                if (tokens.Count > 0 && tokens.All(t => Display(t.Groups[1].Value.Trim(), data, meta) is null))
                {
                    continue;
                }

                var filled = Tidy(Fill(clause));
                if (filled.Length > 0)
                {
                    kept.Add(filled);
                }
            }

            if (kept.Count > 0)
            {
                lines.Add(string.Join(" ", kept));
            }
        }

        return lines.Count == 0 ? null : string.Join("\n", lines);
    }

    /// <summary>Lineas "Etiqueta: valor" en el orden dado, saltando los campos vacios. La etiqueta por defecto es la
    /// del campo en el formulario (o su codigo).</summary>
    public static string? Lines(IReadOnlyList<(string Field, string? Label)> fields,
        IReadOnlyDictionary<string, string?> data, IReadOnlyDictionary<string, FormFieldMeta>? meta)
    {
        var sb = new StringBuilder();
        foreach (var (field, label) in fields)
        {
            if (Display(field, data, meta) is not string value)
            {
                continue;
            }

            FormFieldMeta? m = null;
            meta?.TryGetValue(field, out m);
            var name = !string.IsNullOrWhiteSpace(label) ? label.Trim() : m?.Label?.Trim() is { Length: > 0 } l ? l : field;
            if (sb.Length > 0)
            {
                sb.Append('\n');
            }

            sb.Append(name).Append(": ").Append(value);
        }

        return sb.Length == 0 ? null : sb.ToString();
    }

    /// <summary>Lista [{field,label}] del parametro descriptionFields; acepta tambien ["campo", ...].</summary>
    public static IReadOnlyList<(string Field, string? Label)> ParseFields(JsonElement? element)
    {
        var list = new List<(string, string?)>();
        if (element is not { ValueKind: JsonValueKind.Array } arr)
        {
            return list;
        }

        foreach (var item in arr.EnumerateArray())
        {
            if (item.ValueKind == JsonValueKind.String && item.GetString()?.Trim() is { Length: > 0 } code)
            {
                list.Add((code, null));
            }
            else if (item.ValueKind == JsonValueKind.Object
                && item.TryGetProperty("field", out var f) && f.ValueKind == JsonValueKind.String
                && f.GetString()?.Trim() is { Length: > 0 } field)
            {
                var label = item.TryGetProperty("label", out var l) && l.ValueKind == JsonValueKind.String ? l.GetString() : null;
                list.Add((field, label));
            }
        }

        return list;
    }

    // Espacios dobles y separadores colgando de un token vacio ("Lead - {nombre} - {empresa}").
    private static string Tidy(string text)
        => SpacesRegex().Replace(text, " ").Trim().Trim('-', ' ').Trim();

    [GeneratedRegex(@"\{([^}]+)\}")]
    private static partial Regex TokenRegex();

    [GeneratedRegex(@"\s{2,}")]
    private static partial Regex SpacesRegex();

    // Corta DESPUES de un punto seguido de espacio: cada frase conserva su punto final.
    [GeneratedRegex(@"(?<=\.)\s+")]
    private static partial Regex ClauseRegex();
}
