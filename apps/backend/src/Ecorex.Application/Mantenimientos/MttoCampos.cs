using System.Globalization;
using System.Text;
using System.Text.Json;
using Ecorex.Application.Formulas;
using Ecorex.Domain.Entities;

namespace Ecorex.Application.Mantenimientos;

/// <summary>
/// Reglas puras de los campos del modulo de Mantenimientos (ADR-0225): tipos validos, slug de la clave, opciones y
/// formula en JSON, normalizacion de valores al guardar y evaluacion de los calculados. Sin EF: se cubre con unitarias.
/// </summary>
public static class MttoCampos
{
    /// <summary>
    /// Codigos de campo que el barrido de cierres lee de los formularios ENVIADOS de la tarea para completar la
    /// hoja de vida (convencion de los formularios del flujo de mantenimientos: informe tecnico y acta de entrega).
    /// Un formulario que no tenga alguno simplemente no aporta ese dato.
    /// </summary>
    public static class Cierre
    {
        public const string Trabajo = "mt_trabajo";
        public const string Horas = "mt_horas";
        public const string Costo = "mt_costo";
        public const string EstadoFinal = "mt_estado_final";
        public const string ResultadoEntrega = "mt_ent_resultado";
        public const string Tecnico = "mt_tecnico";
    }

    /// <summary>
    /// Actas de custodia (G3): formularios por CODIGO (convencion, como los campos de cierre). El acta de recepcion
    /// se llena al recibir o al recoger; la de entrega al devolver el equipo. Comprobante = su impresion.
    /// </summary>
    public static class Actas
    {
        public const string FormRecepcion = "MTTO-REC";
        public const string FormEntrega = "MTTO-ENT";
        public const string QuienEntrega = "mt_rec_entrega";
        public const string EstadoFisico = "mt_rec_estado";
        public const string Accesorios = "mt_rec_accesorios";
        public const string QuienRecibe = "mt_ent_recibe";
        public const string ObservacionEntrega = "mt_ent_obs";
    }

    public static readonly IReadOnlyList<string> Tipos =
        ["Text", "Number", "Date", "Bool", "Select", "MultiSelect", "Url", "Calculated", "ReadOnly", "User"];

    public static readonly IReadOnlyList<string> Ilustraciones =
        ["motor", "motorreductor", "combustion", "compresor", "planta", "aire", "bomba", "montacargas", "servidor",
         "supercomputadora", "vehiculo", "solar", "molino", "soldadora", "laser",
         "torno", "taladro", "impresora3d", "banda", "robot", "grua", "caldera", "transformador", "ascensor", "tractor"];

    public static readonly IReadOnlyList<string> Tonos = ["blue", "green", "amber", "rose", "violet", "slate"];

    public static readonly IReadOnlyList<string> Colores = ["red", "amber", "green", "blue", "violet"];

    /// <summary>Tipos que el usuario no captura (los llena una formula, una regla o una importacion).</summary>
    public static bool EsNoEditable(string type) => type is "Calculated" or "ReadOnly";

    public static string NormalizeType(string? type)
        => Tipos.FirstOrDefault(t => string.Equals(t, type?.Trim(), StringComparison.OrdinalIgnoreCase)) ?? "Text";

    /// <summary>Slug ASCII en minusculas con guion bajo (p. ej. "Potencia (kW)" -> "potencia_kw").</summary>
    public static string Slug(string? label)
    {
        var norm = (label ?? string.Empty).Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder();
        var prevUnderscore = false;
        foreach (var ch in norm)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) == UnicodeCategory.NonSpacingMark) { continue; }
            var c = char.ToLowerInvariant(ch);
            if (c is >= 'a' and <= 'z' or >= '0' and <= '9')
            {
                sb.Append(c);
                prevUnderscore = false;
            }
            else if (!prevUnderscore && sb.Length > 0)
            {
                sb.Append('_');
                prevUnderscore = true;
            }
        }
        var s = sb.ToString().Trim('_');
        if (s.Length == 0) { s = "campo"; }
        if (char.IsDigit(s[0])) { s = "c_" + s; }
        return s.Length > 50 ? s[..50].TrimEnd('_') : s;
    }

    /// <summary>Opciones (Select/MultiSelect) a JSON; formula (Calculated) como string JSON; null para el resto.</summary>
    public static string? OptionsToJson(string type, IReadOnlyList<string>? options, string? formula)
    {
        if (type == "Calculated")
        {
            var f = formula?.Trim();
            return string.IsNullOrEmpty(f) ? null : JsonSerializer.Serialize(f);
        }
        if (type is "Select" or "MultiSelect")
        {
            var list = (options ?? Array.Empty<string>())
                .Select(o => o?.Trim() ?? string.Empty)
                .Where(o => o.Length > 0)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Take(200)
                .ToList();
            return list.Count == 0 ? null : JsonSerializer.Serialize(list);
        }
        return null;
    }

    public static IReadOnlyList<string> OptionsFromJson(string type, string? json)
    {
        if (type is not ("Select" or "MultiSelect") || string.IsNullOrWhiteSpace(json)) { return Array.Empty<string>(); }
        try
        {
            return JsonSerializer.Deserialize<List<string>>(json) ?? new List<string>();
        }
        catch (JsonException)
        {
            return Array.Empty<string>();
        }
    }

    public static string? FormulaFromJson(string type, string? json)
    {
        if (type != "Calculated" || string.IsNullOrWhiteSpace(json)) { return null; }
        try
        {
            return JsonSerializer.Deserialize<string>(json);
        }
        catch (JsonException)
        {
            return json;
        }
    }

    public static MttoCampoDto ToDto(MttoCampo c)
        => new(c.Id, c.BloqueId, c.FieldKey, c.Label, c.Type, OptionsFromJson(c.Type, c.OptionsJson),
            FormulaFromJson(c.Type, c.OptionsJson), c.Unidad, c.Required, c.ShowInFilter, c.ShowInGrid, c.Description, c.Orden);

    /// <summary>
    /// Normaliza un valor capturado segun el tipo para guardarlo: numero en cultura invariante, fecha yyyy-MM-dd,
    /// booleano true/false, lista multiple con las opciones en su orden. Devuelve (ok, valor, error).
    /// </summary>
    public static (bool Ok, string? Value, string? Error) Normalize(MttoCampoDto campo, string? raw)
    {
        var v = raw?.Trim();
        if (string.IsNullOrEmpty(v)) { return (true, null, null); }
        switch (campo.Type)
        {
            case "Number":
                if (TryNumber(v, out var n)) { return (true, n.ToString(CultureInfo.InvariantCulture), null); }
                return (false, null, $"\"{campo.Label}\" debe ser un n\u00famero.");
            case "Date":
                if (DateOnly.TryParseExact(v, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d)
                    || DateOnly.TryParse(v, new CultureInfo("es-CO"), DateTimeStyles.None, out d))
                {
                    return (true, d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), null);
                }
                return (false, null, $"\"{campo.Label}\" debe ser una fecha.");
            case "Bool":
                var b = v.Equals("true", StringComparison.OrdinalIgnoreCase) || v == "1"
                    || v.Equals("si", StringComparison.OrdinalIgnoreCase) || v.Equals("s\u00ed", StringComparison.OrdinalIgnoreCase);
                return (true, b ? "true" : "false", null);
            case "Select":
                if (campo.Options.Count > 0 && !campo.Options.Contains(v, StringComparer.OrdinalIgnoreCase))
                {
                    return (false, null, $"\"{v}\" no es una opci\u00f3n de \"{campo.Label}\".");
                }
                return (true, campo.Options.FirstOrDefault(o => o.Equals(v, StringComparison.OrdinalIgnoreCase)) ?? v, null);
            case "MultiSelect":
                var partes = v.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                var ordenadas = campo.Options.Count == 0
                    ? partes.Distinct(StringComparer.OrdinalIgnoreCase).ToList()
                    : campo.Options.Where(o => partes.Contains(o, StringComparer.OrdinalIgnoreCase)).ToList();
                return (true, ordenadas.Count == 0 ? null : string.Join(", ", ordenadas), null);
            case "Url":
                if (!Uri.TryCreate(v, UriKind.Absolute, out var uri) || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
                {
                    return (false, null, $"\"{campo.Label}\" debe ser un enlace http(s).");
                }
                return (true, v.Length > 2000 ? v[..2000] : v, null);
            case "User":
                return Guid.TryParse(v, out var g) ? (true, g.ToString(), null) : (false, null, $"\"{campo.Label}\" debe ser un usuario.");
            default:
                return (true, v.Length > 4000 ? v[..4000] : v, null);
        }
    }

    public static bool TryNumber(string raw, out decimal value)
    {
        var s = raw.Trim().Replace(" ", string.Empty, StringComparison.Ordinal);
        // Acepta 1234.5, 1234,5 y 1.234,5 (es-CO).
        if (s.Contains(',') && s.Contains('.'))
        {
            s = s.LastIndexOf(',') > s.LastIndexOf('.') ? s.Replace(".", string.Empty, StringComparison.Ordinal).Replace(',', '.') : s.Replace(",", string.Empty, StringComparison.Ordinal);
        }
        else if (s.Contains(','))
        {
            s = s.Replace(',', '.');
        }
        return decimal.TryParse(s, NumberStyles.Number, CultureInfo.InvariantCulture, out value);
    }

    /// <summary>
    /// Completa los calculados de un conjunto de campos sobre sus valores (por CampoId). Las formulas referencian
    /// claves {field_key}; los valores se indexan por clave (la primera aparicion gana si dos bloques la repiten).
    /// </summary>
    public static Dictionary<Guid, string?> ConCalculados(IReadOnlyList<MttoCampoDto> campos, IReadOnlyDictionary<Guid, string?> valores)
    {
        var result = new Dictionary<Guid, string?>(valores);
        var calc = campos.Where(c => c.Type == "Calculated" && !string.IsNullOrWhiteSpace(c.Formula)).ToList();
        if (calc.Count == 0) { return result; }
        var porClave = new Dictionary<string, string?>(StringComparer.Ordinal);
        foreach (var c in campos)
        {
            if (c.Type == "Calculated" || porClave.ContainsKey(c.FieldKey)) { continue; }
            porClave[c.FieldKey] = valores.GetValueOrDefault(c.Id);
        }
        var evaluados = FormulaCalculator.EvaluateAll(calc.Select(c => new CalculatedField(c.FieldKey, c.Formula!)), porClave);
        foreach (var c in calc)
        {
            result[c.Id] = evaluados.GetValueOrDefault(c.FieldKey);
        }
        return result;
    }
}
