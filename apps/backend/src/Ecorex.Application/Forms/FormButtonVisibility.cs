using System.Text.Json;
using System.Text.Json.Nodes;

namespace Ecorex.Application.Forms;

/// <summary>
/// Visibilidad de un campo Boton (FormControlType.Button) segun el CONTEXTO en que se llena el formulario,
/// guardada en FormQuestion.OptionsJson como { "visibility": "public" | "internal" | "all" }:
///  - "public"   -> solo en el visor publico anonimo /f/{token} (p.ej. "Crear tarea" del iframe de la web).
///  - "internal" -> solo con sesion (tarea, modulo, disenador) (p.ej. "Crea contacto" del asesor).
///  - "all" o ausente -> siempre (DEFAULT: los botones existentes no cambian).
/// Editable en el FormDesigner (panel del boton). Tolerante al parsear; conserva las demas claves al escribir.
/// </summary>
public static class FormButtonVisibility
{
    public const string All = "all";
    public const string Public = "public";
    public const string Internal = "internal";

    /// <summary>Lee la visibilidad configurada; cualquier valor desconocido o JSON invalido -> "all".</summary>
    public static string Parse(string? optionsJson)
    {
        if (string.IsNullOrWhiteSpace(optionsJson)) { return All; }
        try
        {
            using var doc = JsonDocument.Parse(optionsJson);
            var r = doc.RootElement;
            if (r.ValueKind != JsonValueKind.Object
                || !r.TryGetProperty("visibility", out var v)
                || v.ValueKind != JsonValueKind.String)
            {
                return All;
            }
            return Normalize(v.GetString());
        }
        catch (JsonException) { return All; }
    }

    /// <summary>True si el boton se pinta en este contexto. <paramref name="isPublicViewer"/> = el formulario se
    /// llena en el visor publico anonimo (/f/{token}).</summary>
    public static bool IsVisible(string? optionsJson, bool isPublicViewer) => Parse(optionsJson) switch
    {
        Public => isPublicViewer,
        Internal => !isPublicViewer,
        _ => true
    };

    /// <summary>Escribe la visibilidad en el OptionsJson conservando las demas claves. "all" quita la clave
    /// (queda como el default). Si el OptionsJson no es un objeto JSON, se parte de uno vacio.</summary>
    public static string? Set(string? optionsJson, string? visibility)
    {
        JsonObject obj;
        try
        {
            obj = (string.IsNullOrWhiteSpace(optionsJson) ? null : JsonNode.Parse(optionsJson) as JsonObject) ?? new JsonObject();
        }
        catch (JsonException) { obj = new JsonObject(); }

        var value = Normalize(visibility);
        if (value == All) { obj.Remove("visibility"); }
        else { obj["visibility"] = value; }
        return obj.Count == 0 ? null : obj.ToJsonString();
    }

    private static string Normalize(string? raw)
    {
        var s = raw?.Trim().ToLowerInvariant();
        return s is Public or Internal ? s : All;
    }
}
