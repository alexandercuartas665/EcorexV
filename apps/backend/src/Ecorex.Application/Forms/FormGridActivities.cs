using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using Ecorex.Application.Forms.Calc;
using Ecorex.Domain.Enums;

namespace Ecorex.Application.Forms;

/// <summary>
/// Una actividad asignada a una LINEA de un GridDetail (columna <c>"type":"activities"</c>, ADR-0216).
/// <see cref="Id"/> es el id de la opcion del catalogo (estable); <see cref="N"/> es su numero en el
/// catalogo (1..n, solo presentacion); <see cref="Label"/> es una foto del nombre al asignarla, para que
/// la impresion y los reportes sigan legibles aunque el catalogo cambie.
/// ADR-0257: <see cref="Asignacion"/> es la foto del NOMBRE del responsable y <see cref="AsignacionId"/> el usuario
/// enlazado (TenantUser.Id; null en celdas viejas de texto libre). <see cref="Campos"/> guarda los campos propios
/// que la columna agregue al mini formulario, por id de campo.
/// ADR-0258: <see cref="Reg"/> es el registro hijo (FormResponse.Id) cuando la actividad se llena con un formulario
/// completo; objetivo, fecha y asignacion quedan entonces como FOTO de ese registro.
/// </summary>
public sealed record FormGridActivity(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("n")] int N,
    [property: JsonPropertyName("label")] string Label,
    [property: JsonPropertyName("objetivo")] string? Objetivo,
    [property: JsonPropertyName("fecha")] string? Fecha,
    [property: JsonPropertyName("asignacion")] string? Asignacion,
    [property: JsonPropertyName("ts")] string? Ts,
    [property: JsonPropertyName("asignacionId")] string? AsignacionId = null,
    [property: JsonPropertyName("campos")] Dictionary<string, FormGridActivityValue>? Campos = null,
    [property: JsonPropertyName("reg")] string? Reg = null);

/// <summary>Valor de un campo del mini formulario de actividad: <see cref="V"/> es lo que se guarda (texto, fecha ISO,
/// id de opcion o id de usuario), <see cref="T"/> su texto legible cuando difiere (nombre de la opcion o del usuario)
/// y <see cref="L"/> la foto de la etiqueta del campo, para imprimir aunque la config cambie.</summary>
public sealed record FormGridActivityValue(
    [property: JsonPropertyName("v")] string? V,
    [property: JsonPropertyName("t")] string? T = null,
    [property: JsonPropertyName("l")] string? L = null)
{
    /// <summary>Lo que ve una persona: el texto legible o, si no hay, el valor.</summary>
    [JsonIgnore]
    public string? Display => string.IsNullOrWhiteSpace(T) ? V : T;
}

/// <summary>Un campo configurable del mini formulario de actividad (ADR-0257, clave "fields" de la columna).</summary>
public sealed record FormGridActivityField(
    string Id, string Label, string Kind, bool Required = false, IReadOnlyList<FormOption>? Options = null)
{
    public const string Text = "text";
    public const string TextArea = "textarea";
    public const string Date = "date";
    public const string Number = "number";
    public const string Select = "select";
    /// <summary>Lista de usuarios de la empresa: guarda el id del usuario y la foto de su nombre.</summary>
    public const string User = "user";

    public static readonly IReadOnlyList<string> Kinds = [Text, TextArea, Date, Number, Select, User];

    public bool IsUser => Kind == User;
}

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

    public const string ObjetivoId = "objetivo";
    public const string FechaId = "fecha";
    public const string AsignacionFieldId = "asignacion";

    /// <summary>Campos de fabrica del mini formulario: los de ADR-0216, con la asignacion como lista de usuarios.</summary>
    public static IReadOnlyList<FormGridActivityField> DefaultFields { get; } =
    [
        new(ObjetivoId, "Objetivo de la actividad", FormGridActivityField.TextArea, Required: true),
        new(FechaId, "Fecha de realizacion", FormGridActivityField.Date, Required: true),
        new(AsignacionFieldId, "Asignacion", FormGridActivityField.User),
    ];

    /// <summary>Campos efectivos de la columna: los suyos o los de fabrica.</summary>
    public static IReadOnlyList<FormGridActivityField> FieldsOf(FormGridColumn col)
        => col.ActivityFields is { Count: > 0 } own ? own : DefaultFields;

    /// <summary>Los tres campos base conservan su clave y su clase en la celda: de ellos leen impresion y reportes.</summary>
    public static bool IsBaseField(string id) => id is ObjetivoId or FechaId or AsignacionFieldId;

    /// <summary>Lee "fields" de la columna. Null si no viene (o no trae ninguno valido): aplican los de fabrica.</summary>
    public static IReadOnlyList<FormGridActivityField>? ParseFields(JsonElement column)
    {
        if (!column.TryGetProperty("fields", out var arr) || arr.ValueKind != JsonValueKind.Array) { return null; }
        var list = new List<FormGridActivityField>();
        foreach (var el in arr.EnumerateArray())
        {
            if (el.ValueKind != JsonValueKind.Object) { continue; }
            var id = StringOf(el, "id")?.Trim();
            if (string.IsNullOrEmpty(id) || list.Any(f => string.Equals(f.Id, id, StringComparison.Ordinal))) { continue; }
            var label = StringOf(el, "label");
            List<FormOption>? options = null;
            if (el.TryGetProperty("options", out var po) && po.ValueKind == JsonValueKind.Array)
            {
                options = [];
                foreach (var o in po.EnumerateArray())
                {
                    if (o.ValueKind != JsonValueKind.Object || StringOf(o, "id") is not { Length: > 0 } oid) { continue; }
                    options.Add(new FormOption(oid, StringOf(o, "label") ?? oid));
                }
            }
            list.Add(new FormGridActivityField(id, string.IsNullOrWhiteSpace(label) ? id : label.Trim(),
                KindFor(id, StringOf(el, "type")),
                el.TryGetProperty("required", out var pr) && pr.ValueKind == JsonValueKind.True,
                options));
        }
        return list.Count == 0 ? null : list;
    }

    /// <summary>Escribe los campos en el formato que lee <see cref="ParseFields"/> (lo usa el disenador).</summary>
    public static JsonArray FieldsToJson(IEnumerable<FormGridActivityField> fields)
    {
        var arr = new JsonArray();
        foreach (var f in fields)
        {
            var o = new JsonObject { ["id"] = f.Id, ["label"] = f.Label, ["type"] = f.Kind };
            if (f.Required) { o["required"] = true; }
            if (f.Kind == FormGridActivityField.Select)
            {
                var opts = new JsonArray();
                foreach (var x in f.Options ?? []) { opts.Add(new JsonObject { ["id"] = x.Id, ["label"] = x.Label }); }
                o["options"] = opts;
            }
            arr.Add(o);
        }
        return arr;
    }

    /// <summary>Clase valida para el campo. Los base no pueden cambiar de naturaleza (la fecha es fecha, etc.).</summary>
    public static string KindFor(string id, string? kind)
    {
        var k = kind?.Trim().ToLowerInvariant() ?? string.Empty;
        return id switch
        {
            ObjetivoId => k == FormGridActivityField.Text ? k : FormGridActivityField.TextArea,
            FechaId => FormGridActivityField.Date,
            AsignacionFieldId => k == FormGridActivityField.Text ? k : FormGridActivityField.User,
            _ => FormGridActivityField.Kinds.Contains(k) ? k : FormGridActivityField.Text,
        };
    }

    private static string? StringOf(JsonElement el, string name)
        => el.TryGetProperty(name, out var p) && p.ValueKind == JsonValueKind.String ? p.GetString() : null;

    /// <summary>Valor guardado de un campo. En la asignacion, V es el id del usuario (null si es texto viejo) y T el nombre.</summary>
    public static FormGridActivityValue ValueOf(FormGridActivity? activity, string fieldId)
        => activity is null
            ? new FormGridActivityValue(null)
            : fieldId switch
            {
                ObjetivoId => new FormGridActivityValue(activity.Objetivo),
                FechaId => new FormGridActivityValue(activity.Fecha),
                AsignacionFieldId => new FormGridActivityValue(activity.AsignacionId, activity.Asignacion),
                _ => activity.Campos?.GetValueOrDefault(fieldId) ?? new FormGridActivityValue(null),
            };

    /// <summary>Valor con que abre el campo al editar. En un campo que no es lista de usuarios, un texto viejo sin id
    /// (V vacio, T con el nombre) se edita como texto.</summary>
    public static FormGridActivityValue CaptureOf(FormGridActivity? activity, FormGridActivityField field)
    {
        var x = ValueOf(activity, field.Id);
        return !field.IsUser && string.IsNullOrWhiteSpace(x.V) && !string.IsNullOrWhiteSpace(x.T)
            ? new FormGridActivityValue(x.T)
            : x;
    }

    /// <summary>
    /// Arma la actividad con lo capturado. Lo que tenia <paramref name="existing"/> en campos que la columna ya no
    /// configura se CONSERVA (quitar un campo en el disenador no borra lo registrado).
    /// </summary>
    public static FormGridActivity Build(
        FormOption option, int n, string ts, IReadOnlyList<FormGridActivityField> fields,
        IReadOnlyDictionary<string, FormGridActivityValue> values, FormGridActivity? existing)
    {
        var result = new FormGridActivity(option.Id, n, option.Label, existing?.Objetivo, existing?.Fecha,
            existing?.Asignacion, ts, existing?.AsignacionId);
        var campos = existing?.Campos is { } old
            ? new Dictionary<string, FormGridActivityValue>(old, StringComparer.Ordinal)
            : new Dictionary<string, FormGridActivityValue>(StringComparer.Ordinal);
        foreach (var f in fields)
        {
            var raw = values.GetValueOrDefault(f.Id);
            var v = Clean(raw?.V);
            var t = Clean(raw?.T);
            switch (f.Id)
            {
                case ObjetivoId: result = result with { Objetivo = v }; break;
                case FechaId: result = result with { Fecha = v }; break;
                case AsignacionFieldId:
                    result = f.IsUser
                        ? result with { AsignacionId = v, Asignacion = t }
                        // Sin lista de usuarios: si no se toco, conserva el enlace (V = id, T = nombre).
                        : result with { AsignacionId = t is null ? null : v, Asignacion = t ?? v };
                    break;
                default:
                    if (v is null && t is null) { campos.Remove(f.Id); }
                    else { campos[f.Id] = new FormGridActivityValue(v, t == v ? null : t, f.Label); }
                    break;
            }
        }
        return result with { Campos = campos.Count == 0 ? null : campos };
    }

    /// <summary>field_code opcional del formulario hijo que recibe el nombre de la actividad (ADR-0258).</summary>
    public const string ActividadFieldId = "actividad";

    /// <summary>Ancho de un campo del formulario hijo en la ventana compacta de la actividad: dos por fila, como el mini
    /// formulario, y a lo ancho los que no caben. Un ancho parcial puesto en el disenador se respeta.</summary>
    public static string RecordColumn(FormControlType type, string? gridCol)
        => !string.IsNullOrWhiteSpace(gridCol) && gridCol.Trim() != "col-12" ? gridCol
            : type is FormControlType.Text or FormControlType.Number or FormControlType.Date or FormControlType.Time or FormControlType.DateTime or FormControlType.Select
                or FormControlType.Toggle ? "col-12 col-sm-6" : "col-12";

    /// <summary>
    /// Valores con que nace el registro hijo de una actividad (ADR-0258), convertidos a lo que guarda cada campo del
    /// formulario: id en listas y usuarios, texto legible en los demas. Lo que no encaja se omite, nunca se fuerza.
    /// </summary>
    public static Dictionary<string, FormFieldValue> RecordPrefill(
        IEnumerable<(string FieldCode, FormControlType Type, FormSourceKind Source, string? OptionsJson)> fields,
        IReadOnlyDictionary<string, FormGridActivityValue> values)
    {
        var doc = new Dictionary<string, FormFieldValue>(StringComparer.Ordinal);
        foreach (var (code, type, source, optionsJson) in fields)
        {
            if (!values.TryGetValue(code, out var x)) { continue; }
            var v = Clean(x.V);
            var text = Clean(x.T) ?? v;
            string? value;
            if (source == FormSourceKind.SystemUser)
            {
                value = Guid.TryParse(v, out _) ? v : null;
            }
            else if (source != FormSourceKind.Options)
            {
                value = null;
            }
            else
            {
                value = type switch
                {
                    FormControlType.Text or FormControlType.TextArea => text,
                    FormControlType.Number or FormControlType.Date => v,
                    FormControlType.DateTime => v is { Length: 10 } ? v + "T00:00" : v,
                    FormControlType.Select or FormControlType.Radio => FormFieldValidator.ParseOptions(optionsJson)
                        .FirstOrDefault(o => o.Id == v || string.Equals(o.Label, text, StringComparison.OrdinalIgnoreCase))?.Id,
                    _ => null,
                };
            }
            if (value is not null) { doc[code] = new FormFieldValue(value, type.ToString()); }
        }
        return doc;
    }

    /// <summary>
    /// Actividad de la celda a partir de su registro hijo guardado (ADR-0258). Un campo base que el formulario hijo no
    /// tiene conserva lo que ya habia en la celda (<paramref name="childFields"/> = codigos que SI tiene).
    /// </summary>
    public static FormGridActivity FromRecord(
        FormOption option, int n, string ts, Guid recordId, IReadOnlyCollection<string> childFields,
        IReadOnlyDictionary<string, FormFieldValue> data, IReadOnlyList<FormGridActivityUser> users, FormGridActivity? existing)
    {
        string? Read(string code) => Clean(data.GetValueOrDefault(code)?.Value);

        var objetivo = childFields.Contains(ObjetivoId) ? Read(ObjetivoId) : existing?.Objetivo;
        var fecha = existing?.Fecha;
        if (childFields.Contains(FechaId))
        {
            fecha = Read(FechaId);
            if (fecha is { Length: > 10 } && fecha[10] == 'T') { fecha = fecha[..10]; }
        }
        var asignacion = existing?.Asignacion;
        var asignacionId = existing?.AsignacionId;
        if (childFields.Contains(AsignacionFieldId))
        {
            var raw = Read(AsignacionFieldId);
            if (MatchUser(raw, users) is { } user) { (asignacionId, asignacion) = (user.Id, user.Name); }
            // Id que ya no esta en la lista (usuario retirado): conserva el enlace y, si no cambio, su nombre.
            else if (Guid.TryParse(raw, out _)) { (asignacionId, asignacion) = (raw, raw == asignacionId ? asignacion : null); }
            else { (asignacionId, asignacion) = (null, raw); }
        }
        var campos = existing?.Campos?.Where(c => !childFields.Contains(c.Key))
            .ToDictionary(c => c.Key, c => c.Value, StringComparer.Ordinal);
        return new FormGridActivity(option.Id, n, option.Label, objetivo, fecha, asignacion, ts, asignacionId,
            campos is { Count: > 0 } ? campos : null, recordId.ToString());
    }

    private static string? Clean(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

    /// <summary>
    /// Usuario al que se refiere un texto: por id, por correo o por nombre (sin tildes ni mayusculas), solo si es
    /// UNICO. Null = no se puede enlazar con seguridad (dos usuarios con el mismo nombre no se adivinan).
    /// </summary>
    public static FormGridActivityUser? MatchUser(string? raw, IReadOnlyList<FormGridActivityUser> users)
    {
        if (string.IsNullOrWhiteSpace(raw)) { return null; }
        var text = raw.Trim();
        if (users.FirstOrDefault(u => string.Equals(u.Id, text, StringComparison.OrdinalIgnoreCase)) is { } byId) { return byId; }
        var norm = Fold(text);
        var hits = users.Where(u => (u.Email is not null && Fold(u.Email) == norm) || Fold(u.Name) == norm).Take(2).ToList();
        return hits.Count == 1 ? hits[0] : null;
    }

    private static string Fold(string s)
    {
        var sb = new StringBuilder(s.Length);
        foreach (var c in s.Trim().Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) { sb.Append(char.ToLowerInvariant(c)); }
        }
        return string.Join(' ', sb.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries));
    }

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
            var propios = (a.Campos ?? []).Where(c => !string.IsNullOrWhiteSpace(c.Value?.Display))
                .Select(c => $"{c.Value.L ?? c.Key}: {c.Value.Display}");
            var extra = string.Join(", ", new[] { a.Fecha, a.Asignacion }.Concat(propios).Where(s => !string.IsNullOrWhiteSpace(s)));
            return extra.Length == 0 ? $"{a.N}. {a.Label}" : $"{a.N}. {a.Label} ({extra})";
        }));
    }

    /// <summary>Valida lo capturado contra los campos de la columna. Null = valido. Un campo de usuario obligatorio
    /// exige el usuario ENLAZADO: un nombre viejo sin id no alcanza.</summary>
    public static string? Validate(
        IReadOnlyList<FormGridActivityField> fields, IReadOnlyDictionary<string, FormGridActivityValue> values)
    {
        foreach (var f in fields)
        {
            var v = values.GetValueOrDefault(f.Id)?.V;
            if (string.IsNullOrWhiteSpace(v))
            {
                if (f.Required) { return $"Completa el campo \"{f.Label}\"."; }
                continue;
            }
            if (f.Kind == FormGridActivityField.Number
                && !decimal.TryParse(v, NumberStyles.Number, CultureInfo.InvariantCulture, out _))
            {
                return $"El campo \"{f.Label}\" debe ser un numero.";
            }
        }
        return null;
    }
}

/// <summary>Usuario de la empresa que se puede asignar a una actividad (id de TenantUser, nombre visible y correo).</summary>
public sealed record FormGridActivityUser(string Id, string Name, string? Email);
