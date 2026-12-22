using System.Globalization;
using System.Text.Json;
using Ecorex.Application.Common;
using Ecorex.Application.Forms;
using Ecorex.Application.Scheduling;
using Ecorex.Application.Tenancy;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Application.Rules.Verbs;

/// <summary>
/// Verbo CREAR_TAREA: crea UNA tarea del nucleo clasificada por CONCEPTO (subcategoria) a partir de los datos del
/// formulario. Con SubcategoriaId y sin BoardId, CreateTaskItemRequest deriva el tablero (y su primera columna) del
/// concepto, asi la tarea cae en el mismo tablero/categoria que las demas de ese concepto. Pensado para formularios
/// publicos (/f/{token}, p. ej. registro de leads): el titulo y la descripcion se arman con tokens {campo} del
/// FormData, el asignado sale de params (en un form anonimo no hay actor) y 'marcaCreadaField' evita duplicados.
/// Con 'prefillFormCode' deja ademas el BORRADOR de ese formulario anclado a la tarea nueva con los datos del
/// formulario origen (p. ej. FRM-LEAD-WEB -> FRM-LEAD), asi el asesor lo abre lleno y lo puede editar y enviar.
/// ADR-0252: los tokens salen LEGIBLES (etiqueta de la opcion, ubicacion "Ciudad, Departamento, Pais", nunca JSON ni
/// ids) y la descripcion puede armarse por lineas 'descriptionFields' saltando los campos vacios.
/// ADR-0258: el responsable y el vencimiento pueden salir de campos del formulario ('assigneeField', 'dueDateField').
/// </summary>
public sealed class CrearTareaVerb : IRuleVerb
{
    public const string VerbName = "CREAR_TAREA";

    private readonly ITaskItemService _tasks;
    private readonly IFormResponseService? _forms;
    private readonly IApplicationDbContext? _db;

    public CrearTareaVerb(ITaskItemService tasks, IFormResponseService? forms = null, IApplicationDbContext? db = null)
    {
        _tasks = tasks;
        _forms = forms;
        _db = db;
    }

    public string Name => VerbName;

    public RuleVerbDescriptor Descriptor { get; } = new(
        VerbName,
        "Crear tarea",
        "Crea una tarea del nucleo clasificada por concepto (subcategoria) con los datos del formulario.",
        [
            // Listas (sin GUIDs a mano): el valor guardado sigue siendo el Guid, asi las reglas existentes no cambian.
            new RuleVerbParamDescriptor("subcategoriaId", "Concepto / subcategoria", RuleParamType.Select, Required: true,
                "Concepto de la tarea. La tarea toma el tablero del concepto (primera columna).",
                OptionsSource: RuleParamOptionsProvider.ActividadSubcategorias),
            new RuleVerbParamDescriptor("activityTypeId", "Tipo de actividad", RuleParamType.Select, Required: false,
                "Respaldo cuando no hay concepto.",
                OptionsSource: RuleParamOptionsProvider.ActividadTipos),
            new RuleVerbParamDescriptor("titleTemplate", "Plantilla del titulo", RuleParamType.Text, Required: false,
                "Texto con tokens {campo} del formulario. Ej: Lead - {nombre} - {empresa}"),
            new RuleVerbParamDescriptor("titleField", "Campo del titulo", RuleParamType.FieldCode, Required: false,
                "Campo cuyo valor es el titulo (si no hay plantilla)."),
            new RuleVerbParamDescriptor("descriptionTemplate", "Plantilla de la descripcion", RuleParamType.Text, Required: false,
                "Texto con tokens {campo} del formulario. Los valores salen legibles y una frase cuyo token quedo vacio "
                + "se omite (no deja 'Area: .')."),
            new RuleVerbParamDescriptor("descriptionFields", "Campos de la descripcion", RuleParamType.Json, Required: false,
                "Opcional, reemplaza la plantilla: lista ordenada [{\"field\":\"necesidad\",\"label\":\"Necesidad\"}, ...]. "
                + "Una linea 'Etiqueta: valor' por campo con valor, legible (opciones con su etiqueta, ubicacion "
                + "'Ciudad, Departamento, Pais'); los vacios se omiten. Sin label usa la del campo."),
            new RuleVerbParamDescriptor("assigneeUserId", "Asignar a", RuleParamType.Select, Required: false,
                "Usuario asignado. Necesario en formularios anonimos, donde no hay usuario actor.",
                OptionsSource: RuleParamOptionsProvider.TenantUsuarios),
            new RuleVerbParamDescriptor("assigneeField", "Asignar al usuario del campo", RuleParamType.FieldCode, Required: false,
                "Campo de origen 'Usuarios del sistema' que trae al responsable. Si esta vacio se usa 'Asignar a'."),
            new RuleVerbParamDescriptor("dueDateField", "Campo de la fecha de vencimiento", RuleParamType.FieldCode, Required: false,
                "Campo de fecha. Sin hora, la tarea vence al final de ese dia en la zona horaria de la empresa."),
            new RuleVerbParamDescriptor("requesterNameField", "Campo nombre del solicitante", RuleParamType.FieldCode, Required: false,
                "Campo que aporta el nombre del solicitante de la tarea."),
            new RuleVerbParamDescriptor("requesterEmailField", "Campo correo del solicitante", RuleParamType.FieldCode, Required: false,
                "Campo que aporta el correo del solicitante."),
            new RuleVerbParamDescriptor("requesterPhoneField", "Campo telefono del solicitante", RuleParamType.FieldCode, Required: false,
                "Campo que aporta el telefono del solicitante."),
            new RuleVerbParamDescriptor("marcaCreadaField", "Campo marca de tarea creada", RuleParamType.FieldCode, Required: false,
                "Anti-duplicado: si el campo ya tiene valor no se crea otra tarea; tras crear se escribe ahi el numero."),
            new RuleVerbParamDescriptor("autoComplete", "Completar paso", RuleParamType.Boolean, Required: false,
                "Si es true y la regla es autonoma de un nodo, el paso del flujo se completa solo."),
            new RuleVerbParamDescriptor("prefillFormCode", "Prellenar formulario (codigo)", RuleParamType.Text, Required: false,
                "Opcional. CODIGO del formulario de la tarea nueva (p.ej. FRM-LEAD) que se deja en borrador con los datos "
                + "de este formulario: se copian los campos con el MISMO codigo. Si el codigo no existe la tarea se crea igual."),
            new RuleVerbParamDescriptor("prefillMapping", "Mapeo del prellenado", RuleParamType.Json, Required: false,
                "Opcional. JSON { campoOrigen: campoDestino } solo para los campos que cambian de nombre.")
        ]);

    public async Task<RuleVerbResult> ExecuteAsync(RuleContext context, CancellationToken cancellationToken)
    {
        var autoComplete = context.GetBoolParam("autoComplete");
        var marcaField = Blank(context.GetStringParam("marcaCreadaField"));
        if (marcaField is not null && !string.IsNullOrWhiteSpace(context.FormData.GetValueOrDefault(marcaField)))
        {
            return RuleVerbResult.Ok(
                $"La tarea ya fue creada ({context.FormData[marcaField]}): no se crea otra.", 0, autoCompleteStep: autoComplete);
        }

        Guid? subId = Guid.TryParse(context.GetStringParam("subcategoriaId"), out var s) ? s : null;
        Guid? actType = Guid.TryParse(context.GetStringParam("activityTypeId"), out var a) ? a : null;
        if (subId is null && actType is null)
        {
            return RuleVerbResult.Fail("Configura 'subcategoriaId' (o 'activityTypeId') con un Guid valido.");
        }

        var meta = await LoadFieldMetaAsync(context, cancellationToken);
        var title = Blank(FormValueText.Render(context.GetStringParam("titleTemplate"), context.FormData, meta, dropEmptyClauses: false));
        if (title is null && Blank(context.GetStringParam("titleField")) is string titleField)
        {
            title = Blank(FormValueText.Display(titleField, context.FormData, meta));
        }
        if (title is null)
        {
            return RuleVerbResult.Fail("El titulo de la tarea quedo vacio: configura 'titleTemplate' o 'titleField'.");
        }
        title = SurrogateText.SafeTruncate(title, 200)!;

        var descriptionFields = FormValueText.ParseFields(JsonParam(context, "descriptionFields"));
        var description = descriptionFields.Count > 0
            ? FormValueText.Lines(descriptionFields, context.FormData, meta)
            : Blank(FormValueText.Render(context.GetStringParam("descriptionTemplate"), context.FormData, meta, dropEmptyClauses: true));
        Guid? assignee = Guid.TryParse(context.GetStringParam("assigneeUserId"), out var asg) ? asg : null;
        if (FieldValue(context, "assigneeField") is string responsable)
        {
            if (Guid.TryParse(responsable, out var elegido)) { assignee = elegido; }
            else if (assignee is null)
            {
                return RuleVerbResult.Fail($"No se pudo crear la tarea '{title}': el responsable '{responsable}' no es un usuario del sistema.");
            }
        }

        var result = await _tasks.CreateAsync(
            new CreateTaskItemRequest(title, actType, description,
                AssigneeTenantUserId: assignee,
                DueDate: await DueDateAsync(context, cancellationToken),
                RequesterName: FieldValue(context, "requesterNameField"),
                RequesterEmail: FieldValue(context, "requesterEmailField"),
                RequesterPhone: FieldValue(context, "requesterPhoneField"),
                SubcategoriaId: subId,
                SourceTaskId: context.TaskItemId),
            context.ActorUserId ?? Guid.Empty, context.ActorName, cancellationToken);
        if (!result.IsOk || result.Value is null)
        {
            return RuleVerbResult.Fail($"No se pudo crear la tarea '{title}': {result.Error}");
        }

        var number = result.Value.Item.Number;
        // Antes de escribir la marca: el prellenado copia solo los datos que diligencio el usuario.
        var prefillNote = await PrefillAsync(context, number, cancellationToken);
        IReadOnlyList<RuleAction>? actions = null;
        if (marcaField is not null)
        {
            // Mismo efecto que PASAR_CAMPOS: el motor propaga el valor al FormData y el renderer lo pinta/guarda.
            context.FormData[marcaField] = number;
            actions = [RuleAction.SetValue(marcaField, number)];
        }
        return RuleVerbResult.Ok($"Tarea {number} creada.{prefillNote}", 1, actions, autoComplete);
    }

    /// <summary>
    /// Prellenado opcional del formulario de la tarea nueva. NUNCA tumba la creacion de la tarea (ya existe): cualquier
    /// problema (codigo inexistente, servicio no disponible, error de BD) queda como nota en el mensaje del verbo.
    /// </summary>
    private async Task<string> PrefillAsync(RuleContext context, string taskNumber, CancellationToken cancellationToken)
    {
        if (Blank(context.GetStringParam("prefillFormCode")) is not string code)
        {
            return string.Empty;
        }

        if (_forms is null)
        {
            return $" No se prellena {code}: servicio de formularios no disponible.";
        }

        try
        {
            var mapping = ConvertirAFormularioVerb.ParseMapping(context, "prefillMapping");
            var r = await _forms.PrefillDraftAsync(code, taskNumber, context.FormData, mapping,
                context.ExecutedByTenantUserId, cancellationToken);
            if (!r.IsOk || r.Value is null)
            {
                return $" No se prellena {code}: {r.Error}";
            }

            return r.Value switch
            {
                { Created: true } => $" Formulario {code} prellenado ({r.Value.Filled} campos).",
                { Filled: > 0 } => $" Borrador de {code} prellenado ({r.Value.Filled} campos).",
                _ => $" {code} ya tenia respuesta en la tarea: no se toca."
            };
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return $" No se prellena {code}: {ex.Message}";
        }
    }

    /// <summary>Vencimiento desde 'dueDateField', en UTC. Solo fecha = 23:59 de ese dia en la zona de la empresa, para
    /// que no figure vencida durante el propio dia. Vacio o ilegible = sin vencimiento.</summary>
    private async Task<DateTimeOffset?> DueDateAsync(RuleContext context, CancellationToken ct)
    {
        if (FieldValue(context, "dueDateField") is not string raw
            || !DateTime.TryParse(raw, CultureInfo.InvariantCulture, DateTimeStyles.None, out var local))
        {
            return null;
        }

        if (raw.Length <= 10) { local = local.Date.AddHours(23).AddMinutes(59); }
        var zoneId = _db is null ? null : await _db.Tenants.AsNoTracking()
            .Where(t => t.Id == context.TenantId).Select(t => t.TimeZoneId).FirstOrDefaultAsync(ct);
        var zone = ScheduledJobRecurrence.ResolveTimeZone(zoneId);
        local = DateTime.SpecifyKind(local, DateTimeKind.Unspecified);
        return new DateTimeOffset(local, zone.GetUtcOffset(local)).ToUniversalTime();
    }

    /// <summary>Sustituye cada {campo} por su valor del FormData (vacio si no existe). Null si no hay plantilla.</summary>
    internal static string? Render(string? template, IReadOnlyDictionary<string, string?> data)
        => FormValueText.Render(template, data, meta: null, dropEmptyClauses: false);

    /// <summary>Tipo, etiqueta y opciones de los campos del formulario origen. Sin definicion o sin BD = null (los
    /// valores siguen saliendo legibles en lo que no depende del tipo, p.ej. la ubicacion). Nunca tumba el verbo.</summary>
    private async Task<IReadOnlyDictionary<string, FormFieldMeta>?> LoadFieldMetaAsync(RuleContext context, CancellationToken ct)
    {
        if (_db is null)
        {
            return null;
        }

        try
        {
            var definitionId = context.FormDefinitionId;
            if (definitionId is null && context.FormResponseId is Guid responseId)
            {
                definitionId = await _db.FormResponses.AsNoTracking()
                    .Where(r => r.Id == responseId).Select(r => (Guid?)r.DefinitionId).FirstOrDefaultAsync(ct);
            }

            if (definitionId is not Guid defId)
            {
                return null;
            }

            var rows = await _db.FormQuestions.AsNoTracking()
                .Where(q => q.DefinitionId == defId)
                .Select(q => new FormFieldMeta(q.FieldCode, q.Label, q.ControlType, q.OptionsJson))
                .ToListAsync(ct);
            var map = new Dictionary<string, FormFieldMeta>(StringComparer.Ordinal);
            foreach (var r in rows)
            {
                map.TryAdd(r.FieldCode, r);
            }

            return map;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return null;
        }
    }

    /// <summary>Parametro JSON: acepta el arreglo directo o un texto que lo contiene.</summary>
    private static JsonElement? JsonParam(RuleContext context, string name)
    {
        if (!context.Params.TryGetValue(name, out var el))
        {
            return null;
        }

        if (el.ValueKind != JsonValueKind.String)
        {
            return el;
        }

        try
        {
            return string.IsNullOrWhiteSpace(el.GetString()) ? null : JsonDocument.Parse(el.GetString()!).RootElement.Clone();
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static string? FieldValue(RuleContext context, string param)
        => Blank(context.GetStringParam(param)) is string field ? Blank(context.FormData.GetValueOrDefault(field)) : null;

    private static string? Blank(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
