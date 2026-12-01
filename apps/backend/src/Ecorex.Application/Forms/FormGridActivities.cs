using System.Text.Json;
using System.Text.Json.Serialization;
using Ecorex.Application.Forms.Calc;

namespace Ecorex.Application.Forms;

/// <summary>
/// Una actividad asignada a una LINEA de un GridDetail (columna <c>"type":"activities"</c>, ADR-0216).
/// <see cref="Id"/> es el id de la opcion del catalogo (estable); <see cref="N"/> es su numero en el
/// catalogo (1..n, solo presentacion); <see cref="Label"/> es una foto del nombre al asignarla, para que
/// la impresion y los reportes sigan legibles aunque el catalogo cambie.
/// </summary>
public sealed record FormGridActivity(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("n")] int N,
    [property: JsonPropertyName("label")] string Label,
    [property: JsonPropertyName("objetivo")] string? Objetivo,
    [property: JsonPropertyName("fecha")] string? Fecha,
    [property: JsonPropertyName("asignacion")] string? Asignacion,
    [property: JsonPropertyName("ts")] string? Ts);

/// <summary>
/// Subsistema de ACTIVIDADES por linea de un GridDetail (ADR-0216, maqueta CONTACTO CLIENTE de SOLDARCO).
/// La celda de la columna guarda un arreglo JSON de <see cref="FormGridActivity"/> (mismo patron que una
/// columna multicheck, que guarda un arreglo JSON de ids): el resto de columnas de la fila no cambia y una
/// grilla sin esta columna no se entera. Cada actividad del catalogo se asigna A LO SUMO UNA VEZ por linea.
/// Puro: sin BD ni UI, lo comparten el renderer, la impresion y el export.
/// </summary>
public static class FormGridActivities
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    /// <summary>Catalogo por defecto (plan de seguimiento comercial de la maqueta): 11 actividades fijas.
    /// Una columna puede traer su propio catalogo en "options" ({id,label,desc}); si no, se usa este.</summary>
    public static IReadOnlyList<FormOption> DefaultCatalog { get; } =
    [
        new("capacitacion", "Capacitacion", null, "Formar al personal del cliente en producto, proceso o seguridad."),
        new("contacto_cliente", "Contacto con el cliente", null, "Llamada o mensaje de seguimiento para mantener la relacion viva."),
        new("demostracion", "Demostracion de producto", null, "Mostrar el equipo o consumible funcionando en condiciones reales."),
        new("cotizacion", "Elaboracion de cotizacion", null, "Preparar y enviar la oferta economica solicitada."),
        new("envio_informacion", "Envio de informacion", null, "Remitir fichas tecnicas, catalogos o documentacion de soporte."),
        new("levantamiento", "Levantamiento de informacion", null, "Tomar datos en sitio del proceso, equipos y necesidades."),
        new("negociacion", "Negociacion o cierre de venta", null, "Acordar precio y condiciones para concretar la venta."),
        new("presentacion", "Presentacion oferta", null, "Sustentar la propuesta ante el cliente o el comite de compras."),
        new("reunion", "Reunion presencial", null, "Encuentro agendado para revisar avances o definir acuerdos."),
        new("visita_comercial", "Visita comercial", null, "Visita de relacionamiento y deteccion de oportunidades."),
        new("visita_tecnica", "Visita tecnica", null, "Inspeccion tecnica del equipo, proceso o instalacion."),
    ];

    /// <summary>Catalogo efectivo de la columna: sus opciones propias o el catalogo por defecto.</summary>
    public static IReadOnlyList<FormOption> CatalogOf(FormGridColumn col)
        => col.Options is { Count: > 0 } opts ? opts : DefaultCatalog;

    /// <summary>Lee la celda. Vacio, JSON invalido o elementos sin id -> se ignoran (nunca lanza).
    /// Deduplica por id (gana la ultima) y ordena por numero de catalogo.</summary>
    public static List<FormGridActivity> Parse(string? cell)
    {
        if (string.IsNullOrWhiteSpace(cell)) { return []; }
        try
        {
            var list = JsonSerializer.Deserialize<List<FormGridActivity?>>(cell, Json) ?? [];
            return list
                .Where(a => a is not null && !string.IsNullOrWhiteSpace(a.Id))
                .Select(a => a!)
                .GroupBy(a => a.Id, StringComparer.Ordinal)
                .Select(g => g.Last())
                .OrderBy(a => a.N)
                .ThenBy(a => a.Label, StringComparer.Ordinal)
                .ToList();
        }
        catch (JsonException) { return []; }
    }

    /// <summary>Serializa la lista para la celda. Lista vacia -> null (la celda queda vacia, asi una
    /// columna requerida exige al menos una actividad con el chequeo de siempre).</summary>
    public static string? Serialize(IEnumerable<FormGridActivity> activities)
    {
        var list = activities
            .GroupBy(a => a.Id, StringComparer.Ordinal)
            .Select(g => g.Last())
            .OrderBy(a => a.N)
            .ToList();
        return list.Count == 0 ? null : JsonSerializer.Serialize(list, Json);
    }

    /// <summary>Agrega o reemplaza (por id) una actividad de la celda y devuelve la celda nueva.</summary>
    public static string? Upsert(string? cell, FormGridActivity activity)
    {
        var list = Parse(cell);
        list.RemoveAll(a => string.Equals(a.Id, activity.Id, StringComparison.Ordinal));
        list.Add(activity);
        return Serialize(list);
    }

    /// <summary>Retira (por id) una actividad de la celda y devuelve la celda nueva (null si queda vacia).</summary>
    public static string? Remove(string? cell, string activityId)
    {
        var list = Parse(cell);
        list.RemoveAll(a => string.Equals(a.Id, activityId, StringComparison.Ordinal));
        return Serialize(list);
    }

    /// <summary>Opciones del catalogo que AUN no estan asignadas en la linea (lo que muestra el desplegable).</summary>
    public static IReadOnlyList<(int N, FormOption Option)> Available(FormGridColumn col, string? cell)
    {
        var taken = Parse(cell).Select(a => a.Id).ToHashSet(StringComparer.Ordinal);
        return CatalogOf(col)
            .Select((o, i) => (N: i + 1, Option: o))
            .Where(x => !taken.Contains(x.Option.Id))
            .ToList();
    }

    /// <summary>Texto legible de la celda para impresion / Excel / bandeja: "1. Capacitacion (2026-12-05, Ana); 4. ...".
    /// Si la celda no es un arreglo de actividades se devuelve tal cual (nunca se pierde el dato).</summary>
    public static string Summary(string? cell)
    {
        if (string.IsNullOrWhiteSpace(cell)) { return string.Empty; }
        var list = Parse(cell);
        if (list.Count == 0) { return cell.TrimStart().StartsWith('[') ? string.Empty : cell; }
        return string.Join("; ", list.Select(a =>
        {
            var extra = string.Join(", ", new[] { a.Fecha, a.Asignacion }.Where(s => !string.IsNullOrWhiteSpace(s)));
            return extra.Length == 0 ? $"{a.N}. {a.Label}" : $"{a.N}. {a.Label} ({extra})";
        }));
    }

    /// <summary>Valida los datos del mini formulario: objetivo y fecha obligatorios. Null = valido.</summary>
    public static string? Validate(string? objetivo, string? fecha)
    {
        if (string.IsNullOrWhiteSpace(objetivo)) { return "Escribe el objetivo de la actividad."; }
        if (string.IsNullOrWhiteSpace(fecha)) { return "Indica la fecha de realizacion."; }
        return null;
    }
}
