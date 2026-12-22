using Ecorex.Domain.Enums;

namespace Ecorex.Application.Tenancy;

/// <summary>
/// Disenador de acciones de un filtro guardado (ADR-0056, Fase 1). Snapshot completo:
/// cabecera + pasos ordenados + ventanas de horario por paso. La EJECUCION es Fase 2.
/// </summary>
public sealed record ContactWorkflowDto(
    Guid Id,
    Guid TerceroFiltroId,
    string Nombre,
    bool Activo,
    IReadOnlyList<ContactWorkflowStepDto> Steps);

/// <summary>Paso (accion) del disenador. Params solo para el tipo Llamada.</summary>
public sealed record ContactWorkflowStepDto(
    Guid Id,
    ContactWorkflowStepType StepType,
    string Label,
    int Orden,
    ContactWorkflowCallParams? Call,
    IReadOnlyList<ContactWorkflowScheduleDto> Schedules,
    // Paso WhatsApp: linea + contenido (texto libre o plantilla aprobada). Null en otros tipos.
    ContactWorkflowWhatsAppParams? WhatsApp = null,
    // Paso E-mail: remitente de la campana (ADR-0185). Null = remitente del servidor configurado.
    ContactWorkflowEmailParams? Email = null,
    // Paso Completar datos (ADR-0230): Colmena + agente IA + que buscar. Null en otros tipos.
    ContactWorkflowEnrichParams? Enrich = null,
    // Ritmo de la accion (ADR-0256): tope por dia y repeticion al mismo contacto. Null solo en dobles viejos.
    ContactWorkflowPacing? Pacing = null);

/// <summary>
/// Ritmo de una accion del motor (ADR-0256). <see cref="TopePorDia"/>: maximo de contactos que la accion alcanza por
/// dia sumando sus ventanas (null = sin tope). <see cref="Repeticion"/>: cuando puede volver al mismo contacto (cada
/// dia, una sola vez o despues de <see cref="RepetirCadaDias"/> dias).
/// </summary>
public sealed record ContactWorkflowPacing(
    int? TopePorDia = null,
    ContactRepeatMode Repeticion = ContactRepeatMode.Daily,
    int? RepetirCadaDias = null)
{
    /// <summary>Tope maximo admitido por dia (defensa del proveedor).</summary>
    public const int MaxTopePorDia = 10000;

    /// <summary>Espera maxima admitida para volver al mismo contacto.</summary>
    public const int MaxRepetirCadaDias = 365;

    /// <summary>Valida y normaliza. Devuelve el error en lenguaje del usuario, o null si esta bien.</summary>
    public static (ContactWorkflowPacing? Value, string? Error) Normalize(ContactWorkflowPacing? p)
    {
        if (p is null) { return (null, null); }
        if (!Enum.IsDefined(p.Repeticion)) { return (null, "Opcion de repeticion no valida."); }
        if (p.TopePorDia is int t && (t < 1 || t > MaxTopePorDia))
        {
            return (null, $"El tope por dia debe estar entre 1 y {MaxTopePorDia}.");
        }
        if (p.Repeticion == ContactRepeatMode.AfterDays)
        {
            if (p.RepetirCadaDias is not int d || d < 1 || d > MaxRepetirCadaDias)
            {
                return (null, $"Indica cada cuantos dias se puede volver al mismo contacto (1 a {MaxRepetirCadaDias}).");
            }
            return (p, null);
        }
        return (p with { RepetirCadaDias = null }, null);
    }
}

/// <summary>Avance de una accion para el disenador (ADR-0256): cuantos contactos alcanzo hoy y en total.</summary>
public sealed record ContactWorkflowStepProgressDto(
    Guid StepId,
    int Hoy,
    int? TopePorDia,
    // Contactos distintos alcanzados (enviado o fallido): en "una sola vez", desde siempre; en "cada N dias", en la
    // vuelta actual (ultimos N dias); en "cada dia", hoy.
    int Alcanzados);

/// <summary>
/// Parametros del paso Completar datos (ParamsJson, ADR-0230). <see cref="ClientId"/> = agente Colmena que navega
/// (su allow-list de dominios aplica); <see cref="AgenteId"/> = agente IA que guia la navegacion (su proveedor
/// debe estar habilitado). <see cref="Telefono"/>/<see cref="Correo"/> = que datos buscar (solo se escriben si el
/// campo del tercero esta vacio). <see cref="Pais"/> afina la busqueda en Maps junto con la ciudad del tercero.
/// </summary>
public sealed record ContactWorkflowEnrichParams(
    string? ClientId = null,
    Guid? AgenteId = null,
    bool Telefono = true,
    bool Correo = true,
    string? Pais = "Colombia");

/// <summary>
/// Parametros del paso E-mail (ParamsJson, ADR-0185): remitente COMERCIAL de la campana. <see cref="RemitenteNombre"/>
/// es el nombre visible; <see cref="RemitenteCorreo"/> se usa como From solo si es del dominio del servidor
/// configurado (si no, va como Reply-To); <see cref="ResponderA"/> = a donde llegan las respuestas.
/// </summary>
public sealed record ContactWorkflowEmailParams(
    string? RemitenteNombre = null,
    string? RemitenteCorreo = null,
    string? ResponderA = null);

/// <summary>
/// Parametros del paso WhatsApp (contenido de ParamsJson, 2026-11-15). El contenido depende del proveedor
/// de la linea: Evolution/Emulator envian <see cref="Texto"/> libre con variables {nombre} {empresa} {cargo}
/// {ciudad} {correo}; YCloud/Cloud exigen una plantilla APROBADA (<see cref="PlantillaId"/>), porque fuera de
/// la ventana de 24 h Meta rechaza el texto libre. <see cref="Variables"/> mapea cada token de la plantilla a
/// un campo del contacto (<see cref="ContactWorkflowWhatsAppFields"/>) o a un texto fijo ("txt:...").
/// </summary>
public sealed record ContactWorkflowWhatsAppParams(
    Guid? LineaId = null,
    string? Texto = null,
    Guid? PlantillaId = null,
    IReadOnlyDictionary<string, string>? Variables = null);

/// <summary>Campos del contacto que alimentan las variables de una plantilla de WhatsApp.</summary>
public static class ContactWorkflowWhatsAppFields
{
    /// <summary>Prefijo de un valor FIJO en el mapeo (ej. "txt:Promocion de noviembre").</summary>
    public const string FixedPrefix = "txt:";

    public static readonly IReadOnlyList<(string Key, string Label)> All = new[]
    {
        ("nombre", "Nombre del contacto"),
        ("empresa", "Empresa"),
        ("cargo", "Cargo"),
        ("ciudad", "Ciudad"),
        ("correo", "Correo"),
        ("telefono", "Telefono"),
    };

    /// <summary>Campo sugerido para un token de plantilla (por nombre; "cliente" = nombre). "" si no hay.</summary>
    public static string DefaultFor(string? token)
    {
        var t = (token ?? "").Trim().ToLowerInvariant();
        return t switch
        {
            "nombre" or "cliente" or "contacto" or "name" or "1" => "nombre",
            "empresa" or "compania" or "company" => "empresa",
            "cargo" => "cargo",
            "ciudad" or "city" => "ciudad",
            "correo" or "email" => "correo",
            "telefono" or "celular" or "phone" => "telefono",
            _ => ""
        };
    }

    /// <summary>Valor de un origen del mapeo para el contacto (campo o texto fijo). Null si queda vacio.</summary>
    public static string? Resolve(string? source, string? nombre, string? empresa, string? cargo,
        string? ciudad, string? correo, string? telefono)
    {
        if (string.IsNullOrWhiteSpace(source)) { return null; }
        if (source.StartsWith(FixedPrefix, StringComparison.Ordinal))
        {
            var fixedValue = source[FixedPrefix.Length..].Trim();
            return fixedValue.Length == 0 ? null : fixedValue;
        }
        var value = source.Trim().ToLowerInvariant() switch
        {
            "nombre" => nombre,
            "empresa" => empresa,
            "cargo" => cargo,
            "ciudad" => ciudad,
            "correo" => correo,
            "telefono" => telefono,
            _ => null
        };
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}

/// <summary>Una ejecucion del motor para el panel "Ultimas ejecuciones" del disenador (hora local del tenant).</summary>
public sealed record ContactWorkflowRunDto(
    DateTime FechaLocal,
    string Contacto,
    string Paso,
    string Canal,
    ContactWorkflowRunStatus Estado,
    int Intentos,
    string? Error,
    // Estado real de entrega del correo segun el webhook del proveedor (ADR-0188); None = sin eventos.
    EmailDeliveryStatus Entrega = EmailDeliveryStatus.None,
    string? EntregaDetalle = null,
    DateTime? AbiertoLocal = null,
    DateTime? ClicLocal = null,
    // Resultado de la llamada IA (ADR-0190); null si el run no es una llamada.
    ContactWorkflowCallResultDto? Llamada = null);

/// <summary>Resultado de la ULTIMA llamada de un run del motor (ADR-0190): lo que paso, cuanto duro y que se hablo.</summary>
public sealed record ContactWorkflowCallResultDto(
    Voice.VoiceCallOutcome Resultado,
    string? Motivo,
    int? DuracionSeg,
    string? Resumen,
    bool? Exitosa,
    string? GrabacionUrl,
    string? Transcripcion,
    decimal? CostoUsd,
    DateTime? InicioLocal);

/// <summary>
/// Parametros del paso Llamada (contenido de ParamsJson). Dos modos:
/// - CRM (Modo null/"crm"): los 4 campos historicos crean una gestion via concepto (comportamiento actual).
/// - IA (Modo "ia"): configura una llamada con un AiAgent REUTILIZADO (por Id), un texto que se anexa a su
///   prompt, un objetivo y los formularios que puede llenar. Solo config; el motor de voz es fase siguiente.
/// </summary>
public sealed record ContactWorkflowCallParams(
    string? Comercial = null,
    string? Prioridad = null,
    string? Categoria = null,
    string? Subcategoria = null,
    // Modo de la llamada: null/"crm" = gestion CRM actual; "ia" = llamada con agente IA.
    string? Modo = null,
    // Agente IA reutilizado (AiAgent.Id); su SystemPrompt es el prompt base de la llamada.
    Guid? AgenteId = null,
    // Texto que se anexa al prompt del agente para esta llamada (producto, tono, oferta...).
    string? PromptExtra = null,
    // Nombre de ContactCallObjetivo (que se quiere que haga el agente).
    string? Objetivo = null,
    // Formularios (FormDefinition.Id) que el agente puede llenar durante la llamada.
    IReadOnlyList<Guid>? FormulariosPermitidos = null,
    // Linea de voz (RetellVoiceLine.Id) con la que llama este paso. Null = la linea por defecto (ADR-0190).
    Guid? LineaVozId = null,
    // Reintentos EXTRA si no contesta / ocupado / buzon / rechaza (0..5) y minutos entre intentos (ADR-0190).
    int? Reintentos = null,
    int? ReintentarCadaMin = null);

/// <summary>Ventana de horario de un paso.</summary>
public sealed record ContactWorkflowScheduleDto(
    Guid Id,
    DateOnly? StartDate,
    DateOnly? EndDate,
    TimeOnly StartTime,
    TimeOnly EndTime,
    string ActiveDays,
    string? TemplateId,
    Guid? AccountId,
    int? RepeatEvery,
    int? PackageSize);

// ---- Requests (alta/edicion desde el disenador) ----

/// <summary>Guardado completo del disenador (upsert). Reemplaza pasos+ventanas del filtro.</summary>
public sealed record SaveContactWorkflowRequest(
    string? Nombre,
    bool Activo,
    IReadOnlyList<SaveContactWorkflowStepRequest> Steps);

public sealed record SaveContactWorkflowStepRequest(
    ContactWorkflowStepType StepType,
    string? Label,
    ContactWorkflowCallParams? Call,
    IReadOnlyList<SaveContactWorkflowScheduleRequest> Schedules,
    ContactWorkflowWhatsAppParams? WhatsApp = null,
    // Id del paso existente: se ACTUALIZA en sitio (conserva su historial de ejecuciones y el dedupe del dia).
    // Null = paso nuevo.
    Guid? Id = null,
    // Paso E-mail: remitente de la campana (ADR-0185).
    ContactWorkflowEmailParams? Email = null,
    // Paso Completar datos (ADR-0230).
    ContactWorkflowEnrichParams? Enrich = null,
    // Ritmo (ADR-0256). Null = conservar el que ya tiene el paso (un paso nuevo queda en "cada dia", sin tope).
    ContactWorkflowPacing? Pacing = null);

public sealed record SaveContactWorkflowScheduleRequest(
    DateOnly? StartDate,
    DateOnly? EndDate,
    TimeOnly StartTime,
    TimeOnly EndTime,
    string? ActiveDays,
    string? TemplateId,
    Guid? AccountId,
    int? RepeatEvery,
    int? PackageSize,
    // Id de la ventana existente (forma parte de la llave de dedupe). Null = ventana nueva.
    Guid? Id = null);
