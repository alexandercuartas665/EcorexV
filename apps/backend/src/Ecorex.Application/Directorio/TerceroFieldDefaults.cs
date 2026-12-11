using System.Text.Json;
using System.Text.Json.Nodes;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;

namespace Ecorex.Application.Directorio;

/// <summary>Valor con el que nace un campo de la ficha en un registro NUEVO del Directorio.</summary>
public sealed record TerceroDefaultValue(string FichaKey, string FieldKey, string Value);

/// <summary>
/// Reglas puras del "valor por defecto al crear" de un campo del Directorio (ADR-0231). Se configura por
/// campo en <see cref="TerceroFieldDefinition.DefaultOnCreate"/>: null = nace vacio; <see cref="First"/> =
/// primer elemento de la lista; cualquier otro texto = valor fijo (la opcion de una Lista o el Id de fila
/// de una Lista del Contenedor). Lo resuelve contra la BD <see cref="ITerceroDefaultsService"/>.
/// </summary>
public static class TerceroFieldDefaults
{
    /// <summary>Marca "primer elemento de la lista": se resuelve al crear, no al configurar.</summary>
    public const string First = "@first";

    public const int MaxLength = 200;

    /// <summary>Tipos de campo que admiten valor por defecto (los que son una lista de un solo valor).</summary>
    public static bool Supports(TerceroFieldType type) => type is TerceroFieldType.Select or TerceroFieldType.Lookup;

    /// <summary>Lo que se guarda en la definicion: null si el tipo no lo admite, si esta vacio o no cabe.</summary>
    public static string? Normalize(TerceroFieldType type, string? value)
    {
        var v = value?.Trim();
        return string.IsNullOrEmpty(v) || v.Length > MaxLength || !Supports(type) ? null : v;
    }

    /// <summary>Opciones de una Lista simple. Vacio si es una lista DEPENDIENTE: ahi el primer elemento
    /// depende de lo que se elija en otro campo, y al crear aun no se ha elegido nada.</summary>
    public static IReadOnlyList<string> SelectOptions(string? options)
        => string.IsNullOrWhiteSpace(options) || DependentSelectOptions.TryParse(options) is not null
            ? Array.Empty<string>()
            : options.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    /// <summary>Valor por defecto de un campo Lista. Null si no tiene, o si el valor fijo ya no esta
    /// entre las opciones (la opcion se renombro o se quito: mejor vacio que un valor que no existe).</summary>
    public static string? ResolveSelect(string? options, string? defaultOnCreate)
    {
        if (string.IsNullOrWhiteSpace(defaultOnCreate)) { return null; }
        var opciones = SelectOptions(options);
        return defaultOnCreate == First
            ? opciones.FirstOrDefault()
            : opciones.FirstOrDefault(o => string.Equals(o, defaultOnCreate.Trim(), StringComparison.Ordinal));
    }

    /// <summary>Escribe en los valores de la ficha los defaults que falten. Nunca pisa un valor lleno.</summary>
    public static void Stamp(
        Dictionary<string, Dictionary<string, string>> valores, IReadOnlyList<TerceroDefaultValue> defaults)
    {
        foreach (var d in defaults)
        {
            if (!valores.TryGetValue(d.FichaKey, out var ficha))
            {
                ficha = valores[d.FichaKey] = new Dictionary<string, string>(StringComparer.Ordinal);
            }
            if (!ficha.TryGetValue(d.FieldKey, out var actual) || string.IsNullOrWhiteSpace(actual))
            {
                ficha[d.FieldKey] = d.Value;
            }
        }
    }

    /// <summary>Igual que <see cref="Stamp(Dictionary{string, Dictionary{string, string}}, IReadOnlyList{TerceroDefaultValue})"/>
    /// sobre el FichasJson ya serializado. Ante un JSON inesperado lo devuelve intacto.</summary>
    public static string? Stamp(string? fichasJson, IReadOnlyList<TerceroDefaultValue> defaults)
    {
        if (defaults.Count == 0) { return fichasJson; }
        JsonObject raiz;
        try
        {
            var nodo = string.IsNullOrWhiteSpace(fichasJson) ? new JsonObject() : JsonNode.Parse(fichasJson);
            if (nodo is not JsonObject obj) { return fichasJson; }
            raiz = obj;
        }
        catch (JsonException)
        {
            return fichasJson;
        }

        var cambio = false;
        foreach (var d in defaults)
        {
            if (raiz[d.FichaKey] is not { } fichaNodo)
            {
                raiz[d.FichaKey] = fichaNodo = new JsonObject();
            }
            if (fichaNodo is not JsonObject ficha || !Vacio(ficha[d.FieldKey])) { continue; }
            ficha[d.FieldKey] = d.Value;
            cambio = true;
        }
        return cambio ? raiz.ToJsonString() : fichasJson;
    }

    private static bool Vacio(JsonNode? nodo)
        => nodo is null || (nodo is JsonValue v && v.TryGetValue<string>(out var s) && string.IsNullOrWhiteSpace(s));
}
