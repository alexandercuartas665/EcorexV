using Ecorex.Domain.Enums;

namespace Ecorex.Application.Workflows;

// ---- Bandeja de pasos pendientes (runtime operativo de flujos, ola F2, ADR-0036) ----

/// <summary>
/// Un paso Pending y current de una instancia Running que el usuario puede atender (es el
/// asignado o un candidato de la policy del nodo). Reune datos de la tarea, el proceso, el
/// nodo y (si adelante hay una compuerta exclusiva) las opciones de decision de aprobacion.
/// </summary>
public sealed record PendingStepDto(
    Guid StepId,
    Guid InstanceId,
    Guid? TaskItemId,
    string? TaskNumber,
    string? TaskTitle,
    string ProcessName,
    string ProcessCode,
    string? NodeName,
    WorkflowNodeType NodeType,
    Guid? AssignedToTenantUserId,
    string AssignedToLabel,
    bool IsMine,
    bool IsClaimable,
    bool AllowsReassignment,
    bool HasForm,
    bool IsGatewayAhead,
    IReadOnlyList<string> ApprovalOptions,
    int CycleIndex,
    DateTimeOffset CreatedAt);

// ---- Diagrama del flujo en el detalle de una tarea (ADR-0051): grafo (geometria de la
//      definicion) + estado por nodo (runtime) para pintar el proceso dentro de la tarjeta. ----

/// <summary>Estado de un nodo en el diagrama de una tarea de proceso.</summary>
public enum TaskFlowNodeState { Pending, Current, Completed, Rejected, Skipped }

/// <summary>Un nodo del diagrama con su geometria (X/Y/W/H de la definicion) y su estado runtime.</summary>
public sealed record TaskFlowNodeDto(
    Guid NodeId,
    string? Name,
    WorkflowNodeType NodeType,
    int X, int Y, int W, int H,
    TaskFlowNodeState State,
    bool IsCurrent,
    // Atendibilidad por el VIEWER (para el menu de cerrar/anotar): solo pasos current+mios/reclamables.
    bool IsMine,
    bool IsClaimable,
    Guid? StepId,
    bool HasForm,
    IReadOnlyList<string> ApprovalOptions,
    // Nodo atendido por un AGENTE (automatico): se pinta AUTOMATICO; su cierre es de otra ola.
    bool IsAuto,
    string? AgentName,
    string? ByLabel,
    string? Note,
    bool HasNote,
    // Etiquetas para pintar dentro de la tarjeta del nodo (ADR-0051): encargado, ultima actividad
    // reportada (cierre o inicio del paso) y desde cuando lleva en espera (si es el paso vigente).
    string? AssigneeLabel = null,
    DateTimeOffset? LastActivityAt = null,
    DateTimeOffset? WaitingSince = null,
    // Rutas de la compuerta que sigue a este paso (aprobado/rechazado con su destino), para el menu.
    IReadOnlyList<TaskFlowRouteDto>? Routes = null,
    // Cargo(s) del organigrama que atienden el nodo (WorkflowNodePolicy -> OrgUnit), para el footer.
    string? CargoLabel = null,
    // Apariencia CONFIGURADA del nodo en el editor de flujos (metadatos): color de paleta
    // (violet/blue/green/amber/rose/slate) y nota post-it. Para pintar el nodo con su color y mostrar
    // la nota dejada en la configuracion dentro de la tarjeta del proceso (ADR-0022).
    string? Color = null,
    string? ConfigNote = null,
    // Reapertura de un paso ya cerrado (ADR-0070): true si el viewer (encargado que lo cerro u
    // Owner/Admin) puede REABRIR este paso Task cerrado, siempre que ningun paso posterior este
    // cerrado/rechazado y la instancia siga Running. ReopenStepId es el paso cerrado a reactivar.
    bool CanReopen = false,
    Guid? ReopenStepId = null,
    // Rama DESCARTADA (ADR-0073): un nodo que ya no puede alcanzarse porque una compuerta tomo otra ruta.
    // Se pinta en gris en el diagrama. Distinto de Skipped (un paso que existio y se anulo).
    bool IsAbandoned = false,
    // Notas colaborativas del equipo sobre este nodo (ADR-0071): recados entre companeros, visibles en
    // el menu del nodo. Cualquiera con acceso a la tarea puede agregarlas, incluso en pasos futuros.
    IReadOnlyList<TaskFlowNoteDto>? TeamNotes = null,
    // Tokens de IA consumidos por el agente de este nodo (solo pasos IsAuto). Se calcula sumando
    // ai_usage_logs del agente con source='workflow-agent'. Para pintar el contador en la tarjeta.
    long? AgentTokens = null,
    // Capacidades/herramientas configuradas del agente del nodo (WorkflowNodeAgent), para pintar
    // los chips (Colmena/web, Voz, WhatsApp, Correo) dentro de la tarjeta oscura del agente.
    bool AgentWeb = false,
    bool AgentVoice = false,
    bool AgentWhatsApp = false,
    bool AgentEmail = false,
    // Si el AGENTE de este paso ya intento y no pudo completar (devolvio el paso a una persona), el
    // motivo que dejo. Para mostrarlo en el menu y ofrecer al humano retomar y cerrar el paso.
    string? AgentFailureReason = null,
    // Bitacora LEGIBLE de lo que hizo el agente en este paso (JSON WorkflowAgentRunLog): una entrada por
    // corrida con hora, tokens, resultado y fases de razonamiento. Para el detalle "Ver actividad del agente".
    string? AgentRunLog = null,
    // Desplazamiento manual PERSISTIDO del nodo en el diagrama de la tarea (ADR-0051 v2): lo que el usuario
    // arrastro, guardado en BD y COMPARTIDO (por nodo del flujo). Se suma al auto-layout. Null = sin mover.
    int? RuntimeDx = null,
    int? RuntimeDy = null,
    // INICIO programado del paso (Plazos v2, ADR-0119): activacion + "tiempo para arrancar". Si esta en el
    // FUTURO, el paso (p.ej. un agente) aun NO arranca: la UI muestra "programado hasta HH:MM", no "trabajando".
    DateTimeOffset? ScheduledStartAt = null,
    // El agente ya corrio y quedo EN ESPERA de una respuesta del cliente (pregunto por WhatsApp o pidio una
    // llamada): PendingWhatsAppConversationId / PendingVoiceCallId seteados. La UI muestra "En espera de
    // respuesta..." en vez de "trabajando" (el agente NO esta pensando: espera al cliente). ADR-0092/0120.
    bool AwaitingReply = false,
    // Proximo recordatorio programado por el gestor de plazos (cadencia de seguimiento) o el reintento del
    // agente (ADR-0121): la UI lo muestra en la tarjeta ("proximo recordatorio HH:MM") para que se vea CUANDO
    // volvera a actuar. Null = sin proximo intento programado.
    DateTimeOffset? AgentNextRetryAt = null);

/// <summary>Una nota colaborativa del equipo sobre un nodo (autor + texto + fecha), para el menu del nodo.</summary>
public sealed record TaskFlowNoteDto(string AuthorName, string Text, DateTimeOffset CreatedAt);

/// <summary>Clasificacion de una rama de compuerta para colorear/rotular: aprobado (verde),
/// rechazado (rojo) o neutral (una salida sin semantica de aprobacion).</summary>
public enum TaskFlowRouteKind { Neutral, Approve, Reject }

/// <summary>Arista del diagrama (SourceNodeId -> TargetNodeId), con etiqueta si es condicional y su
/// clasificacion (para pintar en verde/rojo las ramas de la compuerta).</summary>
public sealed record TaskFlowEdgeDto(
    Guid SourceNodeId, Guid TargetNodeId, string? Label, bool IsCondition,
    TaskFlowRouteKind Kind = TaskFlowRouteKind.Neutral);

/// <summary>Una ruta que el usuario puede tomar desde un paso con compuerta adelante: la opcion
/// (approvalResult que se manda al motor), el nombre del PASO DESTINO y su clasificacion.
/// TargetNodeId se usa cuando la ruta se elige EN una compuerta ATENDIDA (ADR-0068): el motor sigue
/// esa rama por su destino aunque el edge no tenga nombre ni condicion (ADR-0072).</summary>
public sealed record TaskFlowRouteDto(string Option, string? TargetName, TaskFlowRouteKind Kind, Guid? TargetNodeId = null);

/// <summary>
/// Diagrama del flujo de una tarea de proceso: nombre, bounds para el viewBox y los nodos/aristas
/// con su estado. Une la geometria de la definicion (GetCanvasAsync) con el estado del runtime
/// (WorkflowStepHistory) y la marca de agente por nodo. Null si la tarea no viene de un flujo.
/// </summary>
public sealed record TaskFlowDiagramDto(
    string FlowName,
    int MinX, int MinY, int Width, int Height,
    IReadOnlyList<TaskFlowNodeDto> Nodes,
    IReadOnlyList<TaskFlowEdgeDto> Edges,
    Guid InstanceId = default,
    bool IsCancelled = false);
