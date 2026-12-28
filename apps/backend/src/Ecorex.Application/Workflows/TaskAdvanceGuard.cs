using Microsoft.Extensions.Logging;

namespace Ecorex.Application.Workflows;

/// <summary>
/// Punto de extension (ADR-0267): un modulo puede impedir que UNA tarea suya avance, o exigir un motivo. Se
/// registra en DI (<c>services.AddScoped&lt;ITaskAdvanceGuard, MiGuarda&gt;()</c>); puede haber varios. Reglas:
/// <list type="bullet">
/// <item>Responde <see cref="TaskAdvanceVerdict.Allow"/> si la tarea no es suya o no conoce el
/// <see cref="TaskAdvanceKind"/>. Corre en TODAS las tareas de TODAS las empresas: una sola consulta, por indice.</item>
/// <item>Solo LEE: nada de SaveChanges (comparte el DbContext de la operacion en curso).</item>
/// <item>No inyecta IWorkflowEngine, ITaskItemService ni IActivityBoardService: seria un ciclo de DI.</item>
/// <item>La bandeja lo consulta ANTES de dar por enviados los borradores del paso y el motor otra vez al cerrarlo:
/// puede llamarse dos veces por avance, y en la primera el formulario del paso aun puede estar en borrador.</item>
/// </list>
/// </summary>
public interface ITaskAdvanceGuard
{
    Task<TaskAdvanceVerdict> CheckAsync(TaskAdvanceRequest request, CancellationToken cancellationToken);
}

/// <summary>Accion que se quiere hacer sobre la tarea. Pueden agregarse mas: un guarda permite las que no conoce.</summary>
public enum TaskAdvanceKind
{
    /// <summary>Cerrar el paso vigente del flujo. Admite pedir motivo.</summary>
    CompleteStep = 0,
    /// <summary>Elegir la salida de una compuerta atendida (Target* = la salida). Admite pedir motivo.</summary>
    ChooseRoute,
    /// <summary>Rechazar el paso vigente (vuelve al anterior). Siempre trae motivo.</summary>
    RejectStep,
    /// <summary>Mover la tarjeta a mano a otra columna del mismo tablero. Admite pedir motivo.</summary>
    MoveColumn,
    /// <summary>Pasar la tarea a Hecha o Cerrada por estado (Decision = estado nuevo).</summary>
    ChangeStatus,
    Archive,
    RemoveFromBoard,
    TransferBoard,
    ReopenStep,
    RestartFlow,
    /// <summary>Cancelar el flujo en marcha sin cerrar la tarea (pantalla Flujos). No hay donde escribir el motivo.</summary>
    CancelFlow
}

/// <param name="ActorTenantUserId">Persona que actua; null = nadie identificado (enlace de cliente, agente autonomo).</param>
/// <param name="Decision">Resultado del paso, nombre de la salida, concepto de cierre o estado nuevo, segun Kind.</param>
public sealed record TaskAdvanceRequest(
    Guid TenantId, Guid TaskItemId, TaskAdvanceKind Kind,
    Guid? InstanceId = null, Guid? StepId = null, Guid? NodeId = null, string? BpmnElementId = null, string? NodeName = null,
    Guid? TargetNodeId = null, string? TargetBpmnElementId = null, string? Decision = null,
    Guid? FromColumnId = null, int? FromColumnOrder = null, Guid? ToColumnId = null, int? ToColumnOrder = null, bool ToColumnIsDone = false,
    Guid? ActorTenantUserId = null, Guid? ActorAiAgentId = null, string? Reason = null);

public enum TaskAdvanceOutcome
{
    Allow = 0,
    Deny,
    RequireReason
}

public sealed record TaskAdvanceVerdict(TaskAdvanceOutcome Outcome, string? Message = null)
{
    public static readonly TaskAdvanceVerdict Allow = new(TaskAdvanceOutcome.Allow);
    public static TaskAdvanceVerdict Deny(string message) => new(TaskAdvanceOutcome.Deny, message);
    /// <summary>Se permite solo con motivo. Si la solicitud ya lo trae, se da por cumplido.</summary>
    public static TaskAdvanceVerdict RequireReason(string message) => new(TaskAdvanceOutcome.RequireReason, message);
}

/// <summary>Consulta a todos los guardas registrados. Sin guardas no hace nada ni toca la BD.</summary>
public interface ITaskAdvanceGate
{
    /// <summary>false = ningun modulo registro guardas: el llamador se ahorra armar la solicitud.</summary>
    bool HasGuards { get; }

    /// <summary>Nunca lanza por culpa de un guarda: si uno falla, NIEGA y queda en el log.</summary>
    Task<TaskAdvanceVerdict> CheckAsync(TaskAdvanceRequest request, CancellationToken cancellationToken = default);
}

public sealed class TaskAdvanceGate : ITaskAdvanceGate
{
    public const string GuardFailedMessage = "No se pudo comprobar si esta tarea puede avanzar. Intenta de nuevo; si sigue, avisa a soporte.";
    private const string DeniedMessage = "Esta tarea no puede avanzar todavia.";
    private const string ReasonMessage = "Escribe el motivo para continuar.";

    private readonly IReadOnlyList<ITaskAdvanceGuard> _guards;
    private readonly ILogger<TaskAdvanceGate> _logger;

    public TaskAdvanceGate(IEnumerable<ITaskAdvanceGuard> guards, ILogger<TaskAdvanceGate> logger)
    {
        _guards = guards.ToList();
        _logger = logger;
    }

    public bool HasGuards => _guards.Count > 0;

    public async Task<TaskAdvanceVerdict> CheckAsync(TaskAdvanceRequest request, CancellationToken cancellationToken = default)
    {
        TaskAdvanceVerdict? pendingReason = null;
        foreach (var guard in _guards)
        {
            TaskAdvanceVerdict verdict;
            try
            {
                verdict = await guard.CheckAsync(request, cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "El guarda {Guard} fallo al revisar {Kind} de la tarea {TaskItemId}; se bloquea el avance.",
                    guard.GetType().Name, request.Kind, request.TaskItemId);
                return TaskAdvanceVerdict.Deny(GuardFailedMessage);
            }

            // Un "no" gana siempre; el motivo solo se pide si ningun otro guarda niega.
            if (verdict.Outcome == TaskAdvanceOutcome.Deny)
            {
                return string.IsNullOrWhiteSpace(verdict.Message) ? TaskAdvanceVerdict.Deny(DeniedMessage) : verdict;
            }
            if (verdict.Outcome == TaskAdvanceOutcome.RequireReason && string.IsNullOrWhiteSpace(request.Reason))
            {
                pendingReason ??= string.IsNullOrWhiteSpace(verdict.Message) ? TaskAdvanceVerdict.RequireReason(ReasonMessage) : verdict;
            }
        }
        return pendingReason ?? TaskAdvanceVerdict.Allow;
    }
}
