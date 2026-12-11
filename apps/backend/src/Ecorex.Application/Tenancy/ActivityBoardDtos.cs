using Ecorex.Domain.Enums;

namespace Ecorex.Application.Tenancy;

// ---- Tableros de actividades unificados (ADR-0020): las tarjetas SON TaskItem ----

/// <summary>Miembro del tablero/tarjeta con iniciales para el avatar.</summary>
public sealed record ActivityBoardMemberDto(Guid TenantUserId, string Initials, string DisplayName);

/// <summary>
/// KPIs globales del indice de tableros (prototipo 000636). AtRiskBoards: tableros con
/// Status = AtRisk O con al menos una tarea vencida (DueDate pasada y fuera de columna
/// IsDone) - decision documentada en ADR-0020.
/// </summary>
public sealed record ActivityBoardKpisDto(int TotalBoards, int TotalTasks, int CompletedTasks, int AtRiskBoards);

/// <summary>Fila del indice de tableros: datos del chip + progreso + avatares.</summary>
public sealed record ActivityBoardSummaryDto(
    Guid Id, string? Code, string Name, string? Description, string? Color,
    TaskBoardStatus Status, DateTimeOffset? DueDate, bool IsArchived, int SortOrder,
    IReadOnlyList<string> ColumnNames, int ProgressPct, int TaskCount,
    IReadOnlyList<ActivityBoardMemberDto> Members,
    // Habilitado para el modulo movil con lector de codigo de barras (/movil/tablero).
    bool MobileScanEnabled = false,
    // Titulo de tarjeta = contacto/cliente (config por tablero).
    bool CardPrimaryContact = false,
    // Restriccion de visibilidad por usuario (TenantUserId autorizados). Null/vacio = todos. Se usa para
    // precargar el editor del tablero en el administrador; en la bandeja/menu rapido no se expone.
    IReadOnlyList<Guid>? AllowedUserIds = null,
    // Auto-archivado (ADR-0123): dias que una tarea cerrada aguanta antes de archivarse sola. 0 = nunca.
    int AutoArchiveDoneDays = 15,
    // Motivos/conceptos de cierre del tablero (para el selector "Concepto de cierre" del nodo de flujo).
    IReadOnlyList<string>? CloseReasons = null,
    // Alcance por usuario: TenantUserId que pueden ver TODAS las tareas. Null/vacio = sin restriccion (todos
    // ven todo). Con valores, solo esos (+ Owner/Admin) ven el equipo; los demas ven solo su carga. Precarga
    // el editor del administrador.
    IReadOnlyList<Guid>? SeeAllUserIds = null);

public sealed record ActivityBoardIndexDto(
    IReadOnlyList<ActivityBoardSummaryDto> Boards, ActivityBoardKpisDto Kpis);

/// <summary>
/// Filtros del INDICE (server-side, combinables AND): usuario miembro (encargado O asignado
/// de alguna tarea del tablero), etiqueta y tipo de actividad de sus tareas, y rango sobre
/// la fecha limite DEL TABLERO.
/// </summary>
public sealed record ActivityBoardIndexFilter(
    Guid? MemberTenantUserId = null,
    Guid? TagId = null,
    Guid? ActivityTypeId = null,
    DateTimeOffset? DueFrom = null,
    DateTimeOffset? DueTo = null,
    bool IncludeArchived = false,
    // Ola 2 UI: dropdown "Fecha" del indice (Con fecha limite / Sin fecha). Null = todas.
    bool? HasDueDate = null,
    // Dropdown "Categoria" del indice: agrupador de tipos de actividad (ActivityType.Category).
    // Filtra los tableros con alguna tarea cuyo tipo esta en esa categoria. Null = todas.
    string? CategoryName = null,
    // Solo tableros habilitados (true) / deshabilitados (false) para el modulo movil. Null = todos.
    bool? MobileScanEnabled = null,
    // Usuario que consulta (TenantUserId): para aplicar la restriccion de visibilidad por tablero. Null en
    // superficies de administracion/config, que ademas pasan CanSeeRestricted=true.
    Guid? CurrentTenantUserId = null,
    // true = el que consulta ve TODOS los tableros aunque esten restringidos (Owner/Admin o admin de tableros).
    // false (por defecto) = se ocultan los tableros restringidos a otros usuarios.
    bool CanSeeRestricted = false);

public sealed record CreateActivityBoardRequest(
    string Name, string? Description = null, string? Color = null,
    string? Code = null,
    TaskBoardStatus Status = TaskBoardStatus.InProgress,
    DateTimeOffset? DueDate = null,
    // Restriccion de visibilidad por usuario al crear (TenantUserId). Null/vacio = todos.
    IReadOnlyList<Guid>? AllowedUserIds = null,
    // Alcance por usuario al crear: TenantUserId que pueden ver todas las tareas. Null/vacio = sin restriccion.
    IReadOnlyList<Guid>? SeeAllUserIds = null);

public sealed record UpdateActivityBoardRequest(
    string Name, string? Description, string? Color,
    TaskBoardStatus Status, DateTimeOffset? DueDate, bool IsArchived,
    // Motivos de cierre del tablero (null = no tocar; lista vacia = borrar).
    IReadOnlyList<string>? CloseReasons = null,
    // Habilitar el tablero para el modulo movil con lector de codigo de barras.
    bool MobileScanEnabled = false,
    // Mostrar el nombre del contacto/cliente como titulo de las tarjetas (null = no tocar).
    bool? CardPrimaryContact = null,
    // Restriccion de visibilidad por usuario: null = NO tocar; lista vacia = quitar la restriccion (todos);
    // lista con ids = solo esos TenantUser (mas Owner/Admin) ven el tablero.
    IReadOnlyList<Guid>? AllowedUserIds = null,
    // Auto-archivado (ADR-0123): dias para archivar lo cerrado. Null = NO tocar; 0 = nunca; >0 = plazo.
    int? AutoArchiveDoneDays = null,
    // Alcance por usuario: TenantUserId que pueden ver todas las tareas. Null = NO tocar; lista vacia = quitar la
    // restriccion (todos ven todo); lista con ids = solo esos (+ Owner/Admin) ven el equipo, los demas su carga.
    IReadOnlyList<Guid>? SeeAllUserIds = null);

/// <summary>Alcance del detalle del tablero (chips del prototipo).</summary>
public enum ActivityBoardScope
{
    /// <summary>Equipo: todas las tarjetas.</summary>
    Team = 0,
    /// <summary>Pendientes mias: el usuario actual es encargado O asignado.</summary>
    Mine,
    /// <summary>No asignadas: sin encargado y sin asignados.</summary>
    Unassigned,
    /// <summary>Terminadas: tareas con estado Done (Terminada).</summary>
    Done
}

/// <summary>Filtro de fecha limite de las tarjetas (chips hoy / manana / con fecha).</summary>
public enum ActivityDueFilter
{
    Any = 0,
    Today,
    Tomorrow,
    /// <summary>Fecha puntual: usar DueOn del filtro.</summary>
    OnDate
}

/// <summary>
/// Filtros del DETALLE del tablero, combinables AND y aplicados en SQL (LINQ server-side).
/// AssigneeTenantUserIds matchea encargado O asignado M:N. CurrentTenantUserId es requerido
/// para Scope = Mine (los contadores de alcance lo usan tambien).
/// </summary>
public sealed record ActivityBoardDetailFilter(
    IReadOnlyList<Guid>? ColumnIds = null,
    IReadOnlyList<Guid>? AssigneeTenantUserIds = null,
    ActivityDueFilter Due = ActivityDueFilter.Any,
    DateTimeOffset? DueOn = null,
    IReadOnlyList<Guid>? TagIds = null,
    ActivityBoardScope Scope = ActivityBoardScope.Team,
    Guid? CurrentTenantUserId = null,
    // true = mostrar SOLO las tareas archivadas (papelera del tablero) para revisarlas/restaurarlas.
    // false (por defecto) = solo las activas, como siempre.
    bool OnlyArchived = false,
    // Busqueda de texto libre: filtra las tarjetas por ID (numero), titulo, descripcion o datos del
    // solicitante (contains, case-insensitive). Null/vacio = sin filtro de texto.
    string? Text = null,
    // true = el que abre el tablero puede verlo aunque este restringido (Owner/Admin o superficie de
    // administracion). false (por defecto) = si el tablero esta restringido y CurrentTenantUserId no esta en
    // la lista, se niega el acceso.
    bool CanSeeRestricted = false);

/// <summary>
/// Contadores por alcance del detalle (chips "Equipo / Pendientes mias / No asignadas").
/// Se calculan con los DEMAS filtros aplicados (columnas/asignados/fecha/tags), ignorando
/// el alcance seleccionado.
/// </summary>
public sealed record ActivityScopeCountersDto(int Team, int Mine, int Unassigned, int Done);

/// <summary>Tarjeta del tablero de actividades: un TaskItem con todo lo que pinta la UI.</summary>
public sealed record ActivityCardDto(
    Guid Id, string Number, string Title, string? Description,
    TaskPriority Priority, TaskItemStatus Status,
    DateTimeOffset? StartDate, DateTimeOffset? DueDate,
    int ChecklistDone, int ChecklistTotal, int ChecklistPct,
    string? ProgressColor,
    ActivityBoardMemberDto? Assignee,
    IReadOnlyList<ActivityBoardMemberDto> TeamAssignees,
    int AttachmentsCount, int CommentsCount,
    IReadOnlyList<TaskItemTagDto> Tags,
    Guid ColumnId, int BoardSortOrder, long Version,
    // Ola 3 (aditivo): fecha de creacion para la vista Gantt (si la tarea no tiene
    // StartDate, la barra arranca en CreatedAt segun el prototipo).
    DateTimeOffset CreatedAt = default,
    // Momento en que la tarjeta entro a su columna actual. Null en tareas anteriores a la
    // funcion; la UI cae a CreatedAt para mostrar "cuanto lleva aqui".
    DateTimeOffset? ColumnEnteredAt = null,
    // Ola 2 ADR-0065: valores de los campos personalizados (jsonb FieldKey->valor), para
    // pintarlos como columnas en la vista Lista configurable. Null si no tiene.
    string? CustomFieldsJson = null,
    // Subtareas (tareas hijas): IsSubtask marca la tarjeta con el indicador; ParentNumber es el
    // numero del padre (para el tooltip). El progreso del padre agrega las subtareas terminadas.
    bool IsSubtask = false, string? ParentNumber = null,
    // Subtareas terminadas / totales del padre. La fila "Progreso" de la tarjeta suma checklist +
    // subtareas (mismo criterio que ChecklistPct) para que texto y barra coincidan.
    int SubtaskDone = 0, int SubtaskTotal = 0,
    // Solicitante de la tarea: para agrupar la vista Lista por este campo (ADR-0065).
    string? RequesterName = null,
    // La tarea esta gobernada por un FLUJO (WorkflowInstanceId != null). El lector movil, al escanear una
    // tarea con flujo, abre su paso ACTUAL en vez de ofrecer avance por columna.
    bool HasFlow = false,
    // Concepto de cierre (p.ej. "NEGOCIO GANADO") cuando la tarjeta esta en una columna de cierre; null si no.
    string? CloseReason = null);

/// <summary>Tarea de la que nacio otra (por flujo, regla o subtarea).</summary>
public sealed record ActivityOriginDto(Guid Id, string Number, string Title, string? BoardName,
    // Quien la cargo (usuario creador; null si la creo el sistema) y cuando, en la zona horaria del tenant.
    string? CreatedByName = null, DateTimeOffset? CreatedAt = null);

/// <summary>Contexto de una tarjeta para el lector movil: cliente (o el de su origen), concepto y tareas de origen.</summary>
public sealed record ActivityCardContextDto(
    string? Client, string? ClientDocument, string? ClientPhone, string? Concept,
    IReadOnlyList<ActivityOriginDto> Origins);

public sealed record ActivityBoardColumnDto(
    Guid Id, string Name, string? Color, int SortOrder, bool IsDone,
    IReadOnlyList<ActivityCardDto> Cards);

public sealed record ActivityBoardDetailDto(
    Guid Id, string? Code, string Name, string? Description,
    TaskBoardStatus Status, DateTimeOffset? DueDate, bool IsArchived,
    IReadOnlyList<ActivityBoardColumnDto> Columns,
    ActivityScopeCountersDto ScopeCounters,
    // Ola 2 ADR-0065: config de columnas de la vista Lista (JSON). Null = columnas por defecto.
    string? ListViewConfigJson = null,
    // Motivos de cierre configurados del tablero (para pedirlos al mover a una columna final). Vacio = no se pregunta.
    IReadOnlyList<string>? CloseReasons = null,
    // Si las tarjetas muestran el nombre del contacto/cliente como titulo (en vez del titulo de la actividad).
    bool CardPrimaryContact = false,
    // Auto-archivado (ADR-0123): dias para archivar lo cerrado. 0 = nunca.
    int AutoArchiveDoneDays = 15,
    // Alcance por usuario (SeeAllUserIds): true = el tablero tiene la restriccion ACTIVA (algun usuario en la
    // lista), asi que el default es "mis tareas". false = sin restriccion (default clasico "equipo").
    bool SeeAllRestrictionOn = false,
    // true = quien abre puede ver TODAS las tareas (sin restriccion, o esta en la lista, o es Owner/Admin).
    // false = bloqueo duro: solo ve sus tareas + las no asignadas; los alcances "equipo"/"terminados" se niegan.
    bool CanSeeAllTasks = true);

/// <summary>
/// Creacion rapida desde la columna del tablero. ActivityTypeId null usa el primer tipo
/// de actividad activo del tenant (decision ADR-0020: el quick-add del prototipo no pide
/// tipo; el detalle permite corregirlo).
/// </summary>
public sealed record QuickCreateTaskRequest(
    Guid BoardId, Guid ColumnId, string Title, string? Description = null,
    TaskPriority Priority = TaskPriority.Medium,
    Guid? AssigneeTenantUserId = null, DateTimeOffset? DueDate = null,
    IReadOnlyList<Guid>? TagIds = null,
    Guid? ActivityTypeId = null, DateTimeOffset? StartDate = null,
    // Ola 6: crear-desde-tablero clasifica por CONCEPTO (subcategoria sin proceso).
    Guid? SubcategoriaId = null);

/// <summary>Columna elegible como destino al mover una tarea de tablero (nunca una de cierre).</summary>
public sealed record MoveBoardColumnDto(Guid Id, string Name);

/// <summary>
/// Tablero al que se puede mover una tarea. FieldsLost = etiquetas de los campos del tablero actual que la
/// tarea tiene diligenciados y que el tablero destino NO tiene (dejan de verse; quedan en la bitacora).
/// </summary>
public sealed record MoveBoardTargetDto(
    Guid BoardId, string? Code, string Name,
    IReadOnlyList<MoveBoardColumnDto> Columns, IReadOnlyList<string> FieldsLost);

/// <summary>
/// Opciones para mover una tarea a otro tablero: destinos visibles para el usuario, cuantas subtareas se
/// van con ella y si tiene un flujo en marcha (el flujo puede volver a ubicarla al avanzar).
/// </summary>
public sealed record MoveBoardOptionsDto(
    IReadOnlyList<MoveBoardTargetDto> Targets, int SubtaskCount, bool FlowRunning);

/// <summary>
/// Resultado del movimiento de tarjeta. StatusChangedToDone indica si la transicion
/// oportunista a Done se aplico; si la maquina de estados no la permite, la tarjeta se
/// mueve igual y StatusNote lo explica.
/// </summary>
public sealed record MoveTaskResultDto(
    Guid TaskItemId, Guid ColumnId, int BoardSortOrder, bool ColumnIsDone,
    bool StatusChangedToDone, TaskItemStatus Status, string? StatusNote);
