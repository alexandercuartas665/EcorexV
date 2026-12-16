namespace Ecorex.Application.Tenancy;

/// <summary>Estado (columna) de un tablero. BoardName solo si es OTRO tablero que el de la tarjeta.</summary>
public sealed record TaskStageDto(string Name, string? Color, string? BoardName = null);

/// <summary>
/// A donde pasa la actividad si se avanza. Route = la decision que lleva alli (null si no hay que decidir).
/// Stage null = la tarjeta se queda en el estado donde esta.
/// </summary>
public sealed record TaskStageTargetDto(
    string? Route, TaskStageDto? Stage, string? StepName, bool EndsFlow, bool GoesBack, bool MayAutoAdvance);

/// <summary>
/// Recorrido de una actividad para el lector movil: de que estado venia, en cual esta y a cual pasa. Con flujo el
/// destino lo da el paso vigente del flujo (no la columna); si la tarjeta se movio a mano puede DEVOLVERSE
/// (<see cref="TaskStageTargetDto.GoesBack"/>) y la UI lo advierte antes de confirmar.
/// </summary>
public sealed record TaskStageJourneyDto(
    TaskStageDto? Previous, DateTimeOffset? PreviousLeftAt, string? PreviousMovedBy,
    TaskStageDto Current, DateTimeOffset CurrentSince,
    IReadOnlyList<TaskStageTargetDto> Targets,
    bool HasFlow, Guid? StepId = null, string? StepName = null,
    // Es quien responde por el paso (asignado, o candidato si nadie lo ha tomado).
    bool IsResponsible = false,
    // Por que no se puede avanzar desde aqui; null = se puede.
    string? BlockReason = null);

/// <summary>Cambio realizado al avanzar (estado real de la tarjeta antes y despues).</summary>
public sealed record TaskStageAdvanceDto(string FromStage, string ToStage, bool FlowEnded);

public interface ITaskStageService
{
    /// <summary>
    /// Recorrido de la tarea para el usuario. <paramref name="nodeId"/> fuerza el paso vigente de ese nodo (el del
    /// formulario que se va a abrir). NotFound si la tarea no existe, no esta en un tablero o el usuario no la ve.
    /// </summary>
    Task<TaskCoreResult<TaskStageJourneyDto>> GetJourneyAsync(
        Guid taskId, Guid? actorTenantUserId, Guid? nodeId = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Avanza el paso vigente del flujo desde el lector movil. Un paso sin formulario ni decision lo avanza
    /// cualquiera que vea el tablero; si pide decision, solo su responsable. Queda en la bitacora de la tarea.
    /// </summary>
    Task<TaskCoreResult<TaskStageAdvanceDto>> AdvanceFlowAsync(
        Guid taskId, Guid stepId, Guid? actorTenantUserId, string? route, CancellationToken cancellationToken = default);
}
