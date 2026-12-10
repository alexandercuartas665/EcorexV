using System.Text.Json;
using System.Text.Json.Nodes;

namespace Ecorex.Application.Rules;

/// <summary>
/// Override POR VINCULO de los parametros de una regla (form_field_rules / form_submit_rules .params_override_json).
/// Regla unica para mezclarlo y para guardarlo: una clave del override PISA a la del catalogo, y una clave en null
/// la QUITA (el usuario la dejo "(sin valor)" a proposito). Sin ese null, borrar en el asistente un parametro que
/// el catalogo trae no tenia efecto: al mezclar volvia a aparecer el del catalogo.
/// </summary>
public static class RuleParamsOverride
{
    /// <summary>Mezcla el override sobre los parametros de la regla. Override vacio o corrupto: la regla tal cual.</summary>
    public static string? Merge(string? ruleJson, string? overrideJson)
    {
        if (string.IsNullOrWhiteSpace(overrideJson)) { return ruleJson; }
        try
        {
            var merged = (JsonNode.Parse(string.IsNullOrWhiteSpace(ruleJson) ? "{}" : ruleJson!) as JsonObject)
                ?? new JsonObject();
            if (JsonNode.Parse(overrideJson!) is JsonObject ov)
            {
                foreach (var kv in ov)
                {
                    if (kv.Value is null) { merged.Remove(kv.Key); }
                    else { merged[kv.Key] = kv.Value.DeepClone(); }
                }
            }
            return merged.ToJsonString();
        }
        catch (Exception ex) when (ex is JsonException or ArgumentException)
        {
            return ruleJson;
        }
    }

    /// <summary>
    /// Deja constancia en el override de los parametros del catalogo que el usuario BORRO (no vienen en
    /// <paramref name="values"/>): null, o false si en el catalogo era un booleano (casilla desmarcada).
    /// </summary>
    public static void MarkCleared(JsonObject values, string? ruleJson)
    {
        if (string.IsNullOrWhiteSpace(ruleJson)) { return; }
        try
        {
            if (JsonNode.Parse(ruleJson!) is not JsonObject catalog) { return; }
            foreach (var kv in catalog)
            {
                if (values.ContainsKey(kv.Key)) { continue; }
                values[kv.Key] = kv.Value?.GetValueKind() is JsonValueKind.True or JsonValueKind.False
                    ? JsonValue.Create(false)
                    : null;
            }
        }
        catch (Exception ex) when (ex is JsonException or ArgumentException)
        {
            // Catalogo corrupto: no hay nada que pisar.
        }
    }
}
