namespace Ecorex.Application.Tenancy;

/// <summary>
/// Gestor de tableros de ACTIVIDADES unificados (ADR-0020, modulo 000636 del prototipo):
/// tableros TaskBoard con Kind = Activities cuyas tarjetas son TaskItem de primera clase.
/// Patron de resultados tipados (TaskCoreResult), todo filtrado por el query filter global
/// de tenant. Los tableros CRM heredados (Kind = CrmLegacy) NO pasan por este servicio.
/// </summary>
public interface IActivityBoardService
{
    /// <summary>
    /// Indice de tableros con filtros server-side + KPIs globales calculados sobre el
    /// conjunto filtrado. Por tablero: code, nombre, estado, vencimiento, nombres de
    /// columnas, progreso % (ADR-0020: checklist completado/total; sin checklist cae a
    /// tareas en columna IsDone/total), miembros distintos y conteo de tareas.
    /// </summary>
    Task<ActivityBoardIndexDto> ListBoardsAsync(ActivityBoardIndexFilter filter, CancellationToken cancellationToken = default);

    /// <summary>
    /// Crea el tablero Kind = Activities con Code autogenerado via TenantSequence "PRY"
    /// (prefijo "PRY-", padding 4) si no se envia, y las columnas default del prototipo
    /// (Por hacer / En progreso / En revision / Completado).
    /// </summary>
    Task<TaskCoreResult<ActivityBoardSummaryDto>> CreateBoardAsync(CreateActivityBoardRequest request, Guid actorUserId, string actorName, CancellationToken cancellationToken = default);

    Task<TaskCoreResult<ActivityBoardSummaryDto>> UpdateBoardAsync(Guid boardId, UpdateActivityBoardRequest request, Guid actorUserId, string actorName, CancellationToken cancellationToken = default);

    /// <summary>
    /// Elimina el tablero: primero DESACOPLA sus tareas (BoardId/ColumnId = null; las FKs
    /// son NO ACTION a proposito), luego borra tablero + columnas. Las tareas sobreviven.
    /// </summary>
    Task<TaskCoreResult<bool>> DeleteBoardAsync(Guid boardId, Guid actorUserId, string actorName, CancellationToken cancellationToken = default);

    /// <summary>
    /// Detalle del tablero: columnas + tarjetas con filtros combinables server-side
    /// (columnas, asignados encargado-O-M:N, fecha limite hoy/manana/con-fecha, tags,
    /// alcance team/mine/unassigned) y contadores por alcance.
    /// </summary>
    Task<TaskCoreResult<ActivityBoardDetailDto>> GetBoardDetailAsync(Guid boardId, ActivityBoardDetailFilter filter, CancellationToken cancellationToken = default);

    /// <summary>
    /// Resuelve un numero de tarea ESCANEADO a las tarjetas que viven en el tablero indicado: la propia tarea si
    /// esta en el tablero, o sus DESCENDIENTES mas cercanos (hijos, y si no hay, nietos...) que esten en ese
    /// tablero. Vacio si nada aplica; varias si de la misma origen salieron varias (elige el operario). Sirve al lector movil cuando la tarea salto a
    /// otro tablero generando un nuevo codigo: escaneando el codigo ORIGEN se localiza la tarjeta descendiente.
    /// </summary>
    Task<IReadOnlyList<Guid>> ResolveScannedTasksOnBoardAsync(Guid boardId, string scannedNumber, CancellationToken cancellationToken = default);

    /// <summary>
    /// Lo que la tarjeta no trae y el lector movil muestra al leer una actividad: cliente, concepto y la cadena de
    /// tareas de ORIGEN (la mas cercana primero). Null si la tarea no existe.
    /// </summary>
    Task<ActivityCardContextDto?> GetCardContextAsync(Guid taskId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Guarda (o limpia con null) la config de columnas de la vista Lista del tablero (Ola 2
    /// ADR-0065). Config COMPARTIDA por tablero: la ven todos. Ver <c>TaskListViewConfig</c>.
    /// </summary>
    Task<TaskCoreResult<bool>> SetListViewConfigAsync(Guid boardId, string? json, CancellationToken cancellationToken = default);

    /// <summary>
    /// Mueve la tarjeta a otra columna del MISMO tablero. Si la columna destino es IsDone
    /// y la maquina de estados permite Status -> Done, aplica la transicion oportunista y
    /// registra actividad; si no la permite, mueve la tarjeta SIN tocar el estado y lo
    /// reporta en StatusNote (nunca falla por eso).
    /// </summary>
    Task<TaskCoreResult<MoveTaskResultDto>> MoveTaskAsync(Guid taskItemId, Guid targetColumnId, int sortOrder, Guid actorUserId, string actorName, string? closeReason = null, string? moveNote = null, CancellationToken cancellationToken = default);

    /// <summary>Cuelga una tarea existente del tablero (columna dada o la primera).</summary>
    Task<TaskCoreResult<bool>> AddTaskToBoardAsync(Guid taskItemId, Guid boardId, Guid? columnId, Guid actorUserId, string actorName, CancellationToken cancellationToken = default);

    /// <summary>Destinos posibles para mover la tarea a OTRO tablero (solo los que el usuario puede ver).</summary>
    Task<TaskCoreResult<MoveBoardOptionsDto>> GetMoveBoardOptionsAsync(Guid taskItemId, Guid actorUserId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Mueve la tarea (y sus subtareas del mismo tablero) a OTRO tablero de actividades. Conserva numero,
    /// estado, encargado, historial, adjuntos y formularios. La columna destino no puede ser de cierre
    /// (cerrar exige el concepto, ADR-0123). Todo en un solo guardado.
    /// </summary>
    Task<TaskCoreResult<bool>> MoveTaskToBoardAsync(Guid taskItemId, Guid targetBoardId, Guid? targetColumnId, Guid actorUserId, string actorName, CancellationToken cancellationToken = default);

    /// <summary>Saca la tarea del tablero (la tarea sigue existiendo fuera de tableros).</summary>
    Task<TaskCoreResult<bool>> RemoveFromBoardAsync(Guid taskItemId, Guid actorUserId, string actorName, CancellationToken cancellationToken = default);

    /// <summary>
    /// Creacion rapida desde la columna: delega en TaskItemService.CreateAsync (consecutivo
    /// "T" + etiquetas + actividad + flujo del tipo, TODO en una transaccion) colgando la
    /// tarea del board/columna en esa misma transaccion.
    /// </summary>
    Task<TaskCoreResult<TaskItemDetailDto>> QuickCreateTaskAsync(QuickCreateTaskRequest request, Guid actorUserId, string actorName, CancellationToken cancellationToken = default);
}
