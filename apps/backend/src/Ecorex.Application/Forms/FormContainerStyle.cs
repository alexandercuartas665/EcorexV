using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Ecorex.Application.Forms;

/// <summary>
/// Diseno POR CONTENEDOR (FormContainer.StyleJson: fila, columna, seccion o pestanas). Espaciado (margenes,
/// relleno, separacion entre elementos), caja (fondo, borde, redondeo, sombra) y titulo de la seccion.
/// Mismo saneo que <see cref="FormFieldStyle"/>: el JSON nunca puede inyectar CSS. Convive con
/// FormContainer.Style (CSS libre heredado), que se emite antes.
/// </summary>
public sealed record FormContainerStyle
{
    [JsonPropertyName("marginTop")] public int? MarginTop { get; init; }
    [JsonPropertyName("marginBottom")] public int? MarginBottom { get; init; }
    [JsonPropertyName("marginLeft")] public int? MarginLeft { get; init; }
    [JsonPropertyName("marginRight")] public int? MarginRight { get; init; }
    [JsonPropertyName("padding")] public int? Padding { get; init; }
    /// <summary>Separacion entre los elementos de adentro (campos y bloques).</summary>
    [JsonPropertyName("gap")] public int? Gap { get; init; }

    [JsonPropertyName("bg")] public string? Bg { get; init; }
    [JsonPropertyName("borderColor")] public string? BorderColor { get; init; }
    [JsonPropertyName("borderWidth")] public int? BorderWidth { get; init; }
    [JsonPropertyName("radius")] public int? Radius { get; init; }
    [JsonPropertyName("noShadow")] public bool NoShadow { get; init; }

    [JsonPropertyName("titleSize")] public int? TitleSize { get; init; }
    [JsonPropertyName("titleColor")] public string? TitleColor { get; init; }
    /// <summary>left | center | right.</summary>
    [JsonPropertyName("titleAlign")] public string? TitleAlign { get; init; }
    /// <summary>Titulo tal cual se escribio (sin pasarlo a mayusculas).</summary>
    [JsonPropertyName("titlePlain")] public bool TitlePlain { get; init; }
    [JsonPropertyName("hideTitle")] public bool HideTitle { get; init; }

    public static FormContainerStyle Empty { get; } = new();

    public bool IsEmpty => this == Empty;

    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingDefault,
    };

    /// <summary>Lee y SANEA el JSON. Invalido / vacio => Empty.</summary>
    public static FormContainerStyle Parse(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) { return Empty; }
        try
        {
            var raw = JsonSerializer.Deserialize<FormContainerStyle>(json, JsonOpts);
            return raw is null ? Empty : Sanitize(raw);
        }
        catch (JsonException) { return Empty; }
    }

    /// <summary>JSON canonico saneado; null cuando no hay ningun ajuste.</summary>
    public static string? ToJson(FormContainerStyle style)
    {
        var s = Sanitize(style);
        return s.IsEmpty ? null : JsonSerializer.Serialize(s, JsonOpts);
    }

    /// <summary>Normaliza un JSON entrante (lo que guarda el servicio).</summary>
    public static string? Normalize(string? json) => ToJson(Parse(json));

    public static FormContainerStyle Sanitize(FormContainerStyle s) => new()
    {
        MarginTop = FormFieldStyle.Clamp(s.MarginTop, 0, 120),
        MarginBottom = FormFieldStyle.Clamp(s.MarginBottom, 0, 120),
        MarginLeft = FormFieldStyle.Clamp(s.MarginLeft, 0, 120),
        MarginRight = FormFieldStyle.Clamp(s.MarginRight, 0, 120),
        Padding = FormFieldStyle.Clamp(s.Padding, 0, 80),
        Gap = FormFieldStyle.Clamp(s.Gap, 0, 60),
        Bg = FormFieldStyle.Color(s.Bg),
        BorderColor = FormFieldStyle.Color(s.BorderColor),
        BorderWidth = FormFieldStyle.Clamp(s.BorderWidth, 0, 8),
        Radius = FormFieldStyle.Clamp(s.Radius, 0, 40),
        NoShadow = s.NoShadow,
        TitleSize = FormFieldStyle.Clamp(s.TitleSize, 8, 48),
        TitleColor = FormFieldStyle.Color(s.TitleColor),
        TitleAlign = FormFieldStyle.AlignOf(s.TitleAlign),
        TitlePlain = s.TitlePlain,
        HideTitle = s.HideTitle,
    };

    /// <summary>Clases bandera del contenedor. Vacio si no hay estilo.</summary>
    public string CssClasses()
    {
        if (IsEmpty) { return string.Empty; }
        var c = new List<string> { "dfr-fc" };
        if (Bg is not null || BorderColor is not null || BorderWidth is > 0) { c.Add("fc-box"); }
        if (Gap is not null) { c.Add("fc-gap"); }
        if (TitleSize is not null) { c.Add("fc-tsize"); }
        if (TitleColor is not null) { c.Add("fc-tcolor"); }
        if (TitleAlign is not null) { c.Add("fc-talign"); }
        if (TitlePlain) { c.Add("fc-tplain"); }
        if (HideTitle) { c.Add("fc-notitle"); }
        return string.Join(' ', c);
    }

    /// <summary>
    /// Estilo inline del contenedor. Solo valores ya saneados. <paramref name="widthPct"/> es el ancho de la
    /// grilla de 12 (p.ej. "50%") cuando el contenedor no ocupa la fila completa: los margenes laterales se
    /// descuentan de el para que no se desborde.
    /// </summary>
    public string InlineStyle(string? widthPct = null)
    {
        if (IsEmpty) { return string.Empty; }
        var sb = new StringBuilder();
        void Add(string name, string? value)
        {
            if (value is not null) { sb.Append(name).Append(':').Append(value).Append(';'); }
        }
        Add("margin-top", FormFieldStyle.Px(MarginTop));
        Add("margin-bottom", FormFieldStyle.Px(MarginBottom));
        Add("margin-left", FormFieldStyle.Px(MarginLeft));
        Add("margin-right", FormFieldStyle.Px(MarginRight));
        var lateral = (MarginLeft ?? 0) + (MarginRight ?? 0);
        if (lateral > 0)
        {
            Add("--fc-mx", FormFieldStyle.Px(lateral));
            if (widthPct is not null) { Add("width", $"calc({widthPct} - var(--fc-mx))"); }
        }
        Add("padding", FormFieldStyle.Px(Padding));
        Add("gap", FormFieldStyle.Px(Gap));
        Add("--fc-gap", FormFieldStyle.Px(Gap));
        Add("background", Bg);
        if (BorderColor is not null || BorderWidth is not null)
        {
            Add("border", $"{FormFieldStyle.Px(BorderWidth ?? 1)} solid {BorderColor ?? "var(--line-2, #D9D9DE)"}");
        }
        Add("border-radius", FormFieldStyle.Px(Radius));
        if (NoShadow) { Add("box-shadow", "none"); }
        Add("--fc-t-size", FormFieldStyle.Px(TitleSize));
        Add("--fc-t-color", TitleColor);
        Add("--fc-t-align", TitleAlign);
        return sb.ToString();
    }
}
