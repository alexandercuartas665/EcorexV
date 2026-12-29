using Ecorex.Application.Common;
using Ecorex.Application.Organization;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Ecorex.Domain.Rules;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Application.Tenancy;

/// <summary>
/// Implementacion del gestor de tableros de actividades (ADR-0020). Las tarjetas son
/// TaskItem; la columna es UBICACION visual y el Status sigue gobernado por
/// TaskItemStateMachine (transicion oportunista a Done al mover a columna IsDone).
/// Todos los filtros se traducen a SQL (LINQ server-side) sobre el filtro global de tenant.
/// </summary>
public sealed class ActivityBoardService : IActivityBoardService
{
    /// <summary>Consecutivo de tableros de actividades: "PRY" -> "PRY-0001".</summary>
    public const string SequenceCode = "PRY";
    public const string SequencePrefix = "PRY-";
    public const int SequencePadding = 4;

    /// <summary>Tope de codigos ocupados que se saltan al emitir el consecutivo PRY.</summary>
    private const int MaxCodeSkips = 500;

    private const string ConflictMessage = "La tarea fue modificada por otro usuario. Recarga e intenta de nuevo.";

    private readonly IApplicationDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ISequenceService _sequences;
    private readonly ITaskItemService _taskItems;
    private readonly IAuditWriter _audit;
    private readonly Workflows.ITaskAdvanceGate? _advanceGate;
    private readonly INodeAssigneeResolver _nodeAssignees;
    // ADR-0157 Ola 1: las LECTURAS del indice/detalle (pantalla con broadcaster SignalR) usan un contexto
    // EFIMERO propio (ADR-0138) para no solapar con otra consulta en vuelo sobre el _db scoped del circuito.
    // Las ESCRITURAS (CRUD, MoveTask, Add/Remove, QuickCreate) siguen en _db (su unidad de trabajo).
    private readonly IApplicationDbContextFactory _dbFactory;

    public ActivityBoardService(
        IApplicationDbContext db,
        ITenantContext tenantContext,
        ISequenceService sequences,
        ITaskItemService taskItems,
        IAuditWriter audit,
        INodeAssigneeResolver nodeAssignees,
        IApplicationDbContextFactory dbFactory,
        Workflows.ITaskAdvanceGate? advanceGate = null)
    {
        _db = db;
        _advanceGate = advanceGate;
        _dbFactory = dbFactory;
        _tenantContext = tenantContext;
        _sequences = sequences;
        _taskItems = taskItems;
        _audit = audit;
        _nodeAssignees = nodeAssignees;
    }

    // ---- Indice ----

    public async Task<ActivityBoardIndexDto> ListBoardsAsync(ActivityBoardIndexFilter filter, CancellationToken cancellationToken = default)
    {
        await using var db = _dbFactory.Create();
        var query = db.TaskBoards.AsNoTracking()
            .Where(b => b.Kind == TaskBoardKind.Activities);
        if (!filter.IncludeArchived)
        {
            query = query.Where(b => !b.IsArchived);
        }
        // Filtros del indice, server-side y combinables AND (ADR-0020): miembro/etiqueta/tipo
        // miran las TAREAS del tablero; el rango de fechas mira el vencimiento DEL TABLERO.
        if (filter.MemberTenantUserId is Guid member)
        {
            query = query.Where(b => db.TaskItems.Any(t => t.BoardId == b.Id && !t.IsArchived
                && (t.AssigneeTenantUserId == member
                    || db.TaskItemAssignments.Any(a => a.TaskItemId == t.Id && a.TenantUserId == member))));
        }
        if (filter.TagId is Guid tagId)
        {
            query = query.Where(b => db.TaskItems.Any(t => t.BoardId == b.Id && !t.IsArchived
                && db.TaskItemTagAssignments.Any(a => a.TaskItemId == t.Id && a.TagId == tagId)));
        }
        if (filter.ActivityTypeId is Guid activityTypeId)
        {
            query = query.Where(b => db.TaskItems.Any(t => t.BoardId == b.Id && !t.IsArchived
                && t.ActivityTypeId == activityTypeId));
        }
        if (!string.IsNullOrWhiteSpace(filter.CategoryName))
        {
            // Categoria = agrupador de tipos de actividad. Un tablero pasa si tiene una tarea cuyo
            // tipo esta en esa categoria (join a ActivityTypes por el ActivityTypeId de la tarea).
            var categoria = filter.CategoryName;
            query = query.Where(b => db.TaskItems.Any(t => t.BoardId == b.Id && !t.IsArchived
                && db.ActivityTypes.Any(at => at.Id == t.ActivityTypeId && at.Category == categoria)));
        }
        if (filter.DueFrom is DateTimeOffset dueFrom)
        {
            query = query.Where(b => b.DueDate != null && b.DueDate >= dueFrom);
        }
        if (filter.DueTo is DateTimeOffset dueTo)
        {
            query = query.Where(b => b.DueDate != null && b.DueDate <= dueTo);
        }
        if (filter.HasDueDate is bool hasDue)
        {
            query = hasDue
                ? query.Where(b => b.DueDate != null)
                : query.Where(b => b.DueDate == null);
        }
        // Modulo movil: solo los tableros habilitados para el lector de codigo de barras.
        if (filter.MobileScanEnabled is bool scanEnabled)
        {
            query = query.Where(b => b.MobileScanEnabled == scanEnabled);
        }

        var boards = await query
            .OrderBy(b => b.SortOrder).ThenBy(b => b.Name)
            .ToListAsync(cancellationToken);
        // Restriccion de visibilidad por usuario: se ocultan los tableros restringidos a OTROS usuarios, a
        // menos que quien consulta pueda ver todo (Owner/Admin o el administrador de tableros). Se evalua en
        // memoria (portable PG/SQL Server). Un tablero sin restriccion (lista vacia) siempre pasa.
        if (!filter.CanSeeRestricted)
        {
            boards = boards.Where(b => IsBoardVisibleTo(b.AllowedUserIdsJson, filter.CurrentTenantUserId)).ToList();
        }
        if (boards.Count == 0)
        {
            return new ActivityBoardIndexDto(Array.Empty<ActivityBoardSummaryDto>(), new ActivityBoardKpisDto(0, 0, 0, 0));
        }

        var boardIds = boards.Select(b => b.Id).ToList();
        var columns = await db.TaskBoardColumns.AsNoTracking()
            .Where(c => boardIds.Contains(c.BoardId))
            .OrderBy(c => c.SortOrder).ThenBy(c => c.Name)
            .Select(c => new { c.Id, c.BoardId, c.Name, c.IsDone })
            .ToListAsync(cancellationToken);
        var doneColumnIds = columns.Where(c => c.IsDone).Select(c => c.Id).ToHashSet();

        var now = DateTimeOffset.UtcNow;
        // Una fila por tarea del indice: suficiente para progreso, KPIs y avatares.
        var tasks = await db.TaskItems.AsNoTracking()
            .Where(t => t.BoardId != null && boardIds.Contains(t.BoardId.Value) && !t.IsArchived)
            .Select(t => new { BoardId = t.BoardId!.Value, t.Id, t.ColumnId, t.AssigneeTenantUserId, t.DueDate })
            .ToListAsync(cancellationToken);
        var taskIds = tasks.Select(t => t.Id).ToList();
        var boardByTask = tasks.ToDictionary(t => t.Id, t => t.BoardId);

        var checklist = taskIds.Count == 0
            ? []
            : await db.TaskItemChecklistItems.AsNoTracking()
                .Where(i => taskIds.Contains(i.TaskItemId))
                .Select(i => new { i.TaskItemId, i.IsCompleted })
                .ToListAsync(cancellationToken);
        var checklistByBoard = checklist
            .GroupBy(i => boardByTask[i.TaskItemId])
            .ToDictionary(g => g.Key, g => (Done: g.Count(i => i.IsCompleted), Total: g.Count()));

        var assignmentRows = taskIds.Count == 0
            ? []
            : await db.TaskItemAssignments.AsNoTracking()
                .Where(a => taskIds.Contains(a.TaskItemId))
                .Select(a => new { a.TaskItemId, a.TenantUserId })
                .ToListAsync(cancellationToken);

        // Miembros distintos por tablero: encargados + asignados M:N.
        var membersByBoard = new Dictionary<Guid, HashSet<Guid>>();
        foreach (var t in tasks.Where(t => t.AssigneeTenantUserId is not null))
        {
            membersByBoard.TryAdd(t.BoardId, new HashSet<Guid>());
            membersByBoard[t.BoardId].Add(t.AssigneeTenantUserId!.Value);
        }
        foreach (var a in assignmentRows)
        {
            var boardId = boardByTask[a.TaskItemId];
            membersByBoard.TryAdd(boardId, new HashSet<Guid>());
            membersByBoard[boardId].Add(a.TenantUserId);
        }
        var memberInfos = await LoadMemberInfosAsync(db,
            membersByBoard.Values.SelectMany(s => s).Distinct().ToList(), cancellationToken);

        var summaries = new List<ActivityBoardSummaryDto>(boards.Count);
        int kpiTasks = 0, kpiCompleted = 0, kpiAtRisk = 0;
        foreach (var board in boards)
        {
            var boardTasks = tasks.Where(t => t.BoardId == board.Id).ToList();
            var inDone = boardTasks.Count(t => t.ColumnId is Guid col && doneColumnIds.Contains(col));
            checklistByBoard.TryGetValue(board.Id, out var check);
            var progress = ActivityBoardCalculations.BoardProgressPct(check.Done, check.Total, inDone, boardTasks.Count);
            var overdue = boardTasks.Any(t => t.DueDate is DateTimeOffset due && due < now
                && !(t.ColumnId is Guid c && doneColumnIds.Contains(c)));

            kpiTasks += boardTasks.Count;
            kpiCompleted += inDone;
            // KPI "en riesgo" (decision ADR-0020): tablero AtRisk o con tareas vencidas.
            if (board.Status == TaskBoardStatus.AtRisk || overdue) { kpiAtRisk++; }

            var members = membersByBoard.TryGetValue(board.Id, out var ids)
                ? ids.Select(id => memberInfos.TryGetValue(id, out var m) ? m : null)
                    .Where(m => m is not null).Select(m => m!)
                    .OrderBy(m => m.DisplayName).ToList()
                : (IReadOnlyList<ActivityBoardMemberDto>)Array.Empty<ActivityBoardMemberDto>();

            summaries.Add(new ActivityBoardSummaryDto(
                board.Id, board.Code, board.Name, board.Description, board.Color,
                board.Status, board.DueDate, board.IsArchived, board.SortOrder,
                columns.Where(c => c.BoardId == board.Id).Select(c => c.Name).ToList(),
                progress, boardTasks.Count, members, board.MobileScanEnabled, board.CardPrimaryContact,
                ParseUserIds(board.AllowedUserIdsJson), board.AutoArchiveDoneDays, ParseCloseReasons(board.CloseReasonsJson),
                ParseUserIds(board.SeeAllUserIdsJson)));
        }

        return new ActivityBoardIndexDto(summaries,
            new ActivityBoardKpisDto(boards.Count, kpiTasks, kpiCompleted, kpiAtRisk));
    }

    // ---- Restriccion de visibilidad por usuario ----

    /// <summary>Parsea el arreglo JSON de TenantUserId autorizados. Null/blanco/invalido =&gt; lista vacia.</summary>
    internal static IReadOnlyList<Guid> ParseUserIds(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) { return Array.Empty<Guid>(); }
        try
        {
            var ids = System.Text.Json.JsonSerializer.Deserialize<List<Guid>>(json!);
            return ids is null ? Array.Empty<Guid>() : ids.Where(id => id != Guid.Empty).Distinct().ToList();
        }
        catch { return Array.Empty<Guid>(); }
    }

    /// <summary>Un tablero es visible si NO tiene restriccion (lista vacia) o si el usuario esta en la lista.</summary>
    internal static bool IsBoardVisibleTo(string? allowedUserIdsJson, Guid? currentTenantUserId)
    {
        var allowed = ParseUserIds(allowedUserIdsJson);
        if (allowed.Count == 0) { return true; }
        return currentTenantUserId is Guid uid && allowed.Contains(uid);
    }

    /// <summary>Serializa la lista de usuarios autorizados (dedup, sin vacios). Lista vacia =&gt; null (sin restriccion).</summary>
    private static string? SerializeUserIds(IReadOnlyList<Guid>? ids)
    {
        var clean = (ids ?? Array.Empty<Guid>()).Where(id => id != Guid.Empty).Distinct().ToList();
        return clean.Count == 0 ? null : System.Text.Json.JsonSerializer.Serialize(clean);
    }

    // ---- CRUD de tableros ----

    public async Task<TaskCoreResult<ActivityBoardSummaryDto>> CreateBoardAsync(CreateActivityBoardRequest request, Guid actorUserId, string actorName, CancellationToken cancellationToken = default)
    {
        if (_tenantContext.TenantId is not Guid tenantId)
        {
            return TaskCoreResult<ActivityBoardSummaryDto>.Invalid("No hay tenant activo.");
        }
        var name = (request.Name ?? "").Trim();
        if (name.Length == 0)
        {
            return TaskCoreResult<ActivityBoardSummaryDto>.Invalid("El nombre del tablero es obligatorio.");
        }
        var code = string.IsNullOrWhiteSpace(request.Code) ? null : request.Code.Trim();
        if (code is not null && code.Length > 20)
        {
            return TaskCoreResult<ActivityBoardSummaryDto>.Invalid("El codigo supera 20 caracteres.");
        }
        if (code is not null && await _db.TaskBoards.AnyAsync(b => b.Code == code, cancellationToken))
        {
            return TaskCoreResult<ActivityBoardSummaryDto>.Invalid($"Ya existe un tablero con el codigo '{code}'.");
        }

        // Consecutivo PRY-#### si no viene codigo: misma coreografia de TaskItemService
        // (fila asegurada fuera de la transaccion; emision adentro, rollback devuelve el numero).
        if (code is null)
        {
            await _sequences.EnsureSequenceAsync(SequenceCode, cancellationToken);
        }
        await using var transaction = await _db.BeginTransactionAsync(cancellationToken);
        if (code is null)
        {
            // Salta codigos ya ocupados: un tenant clonado/importado puede traer tableros PRY-#### sin
            // haber movido el consecutivo, y como la emision se revierte con la transaccion, chocar con
            // el indice unico dejaba el tenant atascado en el mismo numero. Cada salto consume el numero
            // (queda en la misma transaccion), asi el consecutivo se re-sincroniza solo.
            for (var attempt = 0; attempt < MaxCodeSkips && code is null; attempt++)
            {
                var candidate = await _sequences.NextAsync(SequenceCode, SequencePrefix, SequencePadding, cancellationToken);
                if (!await _db.TaskBoards.AnyAsync(b => b.Code == candidate, cancellationToken))
                {
                    code = candidate;
                }
            }
            if (code is null)
            {
                return TaskCoreResult<ActivityBoardSummaryDto>.Invalid(
                    "No se encontro un codigo libre para el tablero; revisa el consecutivo PRY de la empresa.");
            }
        }

        var nextOrder = (await _db.TaskBoards.Select(b => (int?)b.SortOrder).MaxAsync(cancellationToken) ?? -1) + 1;
        var board = new TaskBoard
        {
            TenantId = tenantId,
            Kind = TaskBoardKind.Activities,
            Code = code,
            Name = name,
            Description = Normalize(request.Description),
            Color = Normalize(request.Color),
            Status = request.Status,
            DueDate = request.DueDate,
            SortOrder = nextOrder,
            AllowedUserIdsJson = SerializeUserIds(request.AllowedUserIds),
            SeeAllUserIdsJson = SerializeUserIds(request.SeeAllUserIds)
        };
        _db.TaskBoards.Add(board);

        // Columnas default del prototipo (mismo patron/valores de TaskBoardService).
        for (int i = 0; i < TaskBoardService.DefaultColumns.Length; i++)
        {
            var (cname, ccolor, isDone) = TaskBoardService.DefaultColumns[i];
            _db.TaskBoardColumns.Add(new TaskBoardColumn
            {
                TenantId = tenantId,
                BoardId = board.Id,
                Name = cname,
                Color = ccolor,
                SortOrder = i,
                IsDone = isDone
            });
        }

        _audit.Write(actorUserId, "activity-board.create", nameof(TaskBoard), board.Id,
            previousValue: null, newValue: new { board.Code, board.Name }, tenantId: tenantId);
        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            // Carrera con otro alta del mismo codigo (indice unico tenant+code): mensaje en vez de
            // tumbar el circuito. La transaccion se revierte al salir del using.
            return TaskCoreResult<ActivityBoardSummaryDto>.Invalid(
                $"Ya existe un tablero con el codigo '{code}'. Intenta de nuevo.");
        }
        await transaction.CommitAsync(cancellationToken);

        return TaskCoreResult<ActivityBoardSummaryDto>.Ok(new ActivityBoardSummaryDto(
            board.Id, board.Code, board.Name, board.Description, board.Color,
            board.Status, board.DueDate, board.IsArchived, board.SortOrder,
            TaskBoardService.DefaultColumns.Select(c => c.Name).ToList(),
            0, 0, Array.Empty<ActivityBoardMemberDto>()));
    }

    public async Task<TaskCoreResult<ActivityBoardSummaryDto>> UpdateBoardAsync(Guid boardId, UpdateActivityBoardRequest request, Guid actorUserId, string actorName, CancellationToken cancellationToken = default)
    {
        var board = await _db.TaskBoards
            .FirstOrDefaultAsync(b => b.Id == boardId && b.Kind == TaskBoardKind.Activities, cancellationToken);
        if (board is null)
        {
            return TaskCoreResult<ActivityBoardSummaryDto>.NotFound("Tablero de actividades no encontrado.");
        }
        var name = (request.Name ?? board.Name).Trim();
        if (name.Length == 0)
        {
            return TaskCoreResult<ActivityBoardSummaryDto>.Invalid("El nombre del tablero es obligatorio.");
        }

        board.Name = name;
        board.Description = Normalize(request.Description);
        board.Color = Normalize(request.Color);
        board.Status = request.Status;
        board.DueDate = request.DueDate;
        board.IsArchived = request.IsArchived;
        board.MobileScanEnabled = request.MobileScanEnabled;
        if (request.CardPrimaryContact is bool cardContact) { board.CardPrimaryContact = cardContact; }
        // Motivos de cierre: null = no tocar; lista (vacia o no) = reemplazar. Se limpian y deduplican.
        if (request.CloseReasons is not null)
        {
            var motivos = request.CloseReasons
                .Select(m => (m ?? string.Empty).Trim())
                .Where(m => m.Length > 0)
                .Distinct(StringComparer.CurrentCultureIgnoreCase)
                .Take(30)
                .ToList();
            board.CloseReasonsJson = motivos.Count == 0 ? null : System.Text.Json.JsonSerializer.Serialize(motivos);
        }
        // Restriccion por usuario: null = no tocar; lista (vacia o no) = reemplazar. Vacia quita la restriccion.
        if (request.AllowedUserIds is not null)
        {
            board.AllowedUserIdsJson = SerializeUserIds(request.AllowedUserIds);
        }
        // Alcance por usuario (quien ve todas las tareas): null = no tocar; lista (vacia o no) = reemplazar.
        // Vacia quita la restriccion (todos ven todo).
        if (request.SeeAllUserIds is not null)
        {
            board.SeeAllUserIdsJson = SerializeUserIds(request.SeeAllUserIds);
        }
        // Auto-archivado (ADR-0123): null = no tocar; se clampa a [0, 3650] (0 = nunca).
        if (request.AutoArchiveDoneDays is int days)
        {
            board.AutoArchiveDoneDays = Math.Clamp(days, 0, 3650);
        }
        await _db.SaveChangesAsync(cancellationToken);

        var columnNames = await _db.TaskBoardColumns.AsNoTracking()
            .Where(c => c.BoardId == boardId)
            .OrderBy(c => c.SortOrder).ThenBy(c => c.Name)
            .Select(c => c.Name)
            .ToListAsync(cancellationToken);
        return TaskCoreResult<ActivityBoardSummaryDto>.Ok(new ActivityBoardSummaryDto(
            board.Id, board.Code, board.Name, board.Description, board.Color,
            board.Status, board.DueDate, board.IsArchived, board.SortOrder,
            columnNames, 0, 0, Array.Empty<ActivityBoardMemberDto>(), board.MobileScanEnabled, board.CardPrimaryContact,
            ParseUserIds(board.AllowedUserIdsJson), board.AutoArchiveDoneDays, ParseCloseReasons(board.CloseReasonsJson),
            ParseUserIds(board.SeeAllUserIdsJson)));
    }

    public async Task<TaskCoreResult<bool>> DeleteBoardAsync(Guid boardId, Guid actorUserId, string actorName, CancellationToken cancellationToken = default)
    {
        var board = await _db.TaskBoards
            .FirstOrDefaultAsync(b => b.Id == boardId && b.Kind == TaskBoardKind.Activities, cancellationToken);
        if (board is null)
        {
            return TaskCoreResult<bool>.NotFound("Tablero de actividades no encontrado.");
        }

        // Las FKs TaskItem->board/columna son NO ACTION a proposito: desacoplar primero
        // (las tareas sobreviven fuera del tablero), luego borrar tablero + columnas.
        await using var transaction = await _db.BeginTransactionAsync(cancellationToken);
        await _db.TaskItems
            .Where(t => t.BoardId == boardId)
            .ExecuteUpdateAsync(s => s
                .SetProperty(t => t.BoardId, (Guid?)null)
                .SetProperty(t => t.ColumnId, (Guid?)null)
                .SetProperty(t => t.BoardSortOrder, 0), cancellationToken);

        // Conceptos (ActividadSubcategoria) que apuntan a este tablero o a alguna de sus columnas como
        // "estado terminado": tambien son FK NO ACTION -> hay que DESACOPLARLOS antes de borrar el tablero,
        // o la cascada que elimina las columnas viola fk_actividad_subcategorias_task_board_columns. El
        // concepto sobrevive sin tablero (queda sin tablero por defecto, se reconfigura luego).
        var columnIds = await _db.TaskBoardColumns
            .Where(c => c.BoardId == boardId).Select(c => c.Id).ToListAsync(cancellationToken);
        if (columnIds.Count > 0)
        {
            await _db.ActividadSubcategorias
                .Where(s => s.TaskBoardColumnId != null && columnIds.Contains(s.TaskBoardColumnId.Value))
                .ExecuteUpdateAsync(s => s.SetProperty(x => x.TaskBoardColumnId, (Guid?)null), cancellationToken);
        }
        await _db.ActividadSubcategorias
            .Where(s => s.TaskBoardId == boardId)
            .ExecuteUpdateAsync(s => s
                .SetProperty(x => x.TaskBoardId, (Guid?)null)
                .SetProperty(x => x.TaskBoardColumnId, (Guid?)null), cancellationToken);

        // Campos personalizados del tablero (TaskFieldDefinition.BoardId es requerido): pertenecen al tablero,
        // se ELIMINAN con el (su FK -> task_boards es NO ACTION y bloquearia el borrado). Nada los referencia.
        await _db.TaskFieldDefinitions
            .Where(f => f.BoardId == boardId)
            .ExecuteDeleteAsync(cancellationToken);

        _db.TaskBoards.Remove(board);
        _audit.Write(actorUserId, "activity-board.delete", nameof(TaskBoard), board.Id,
            previousValue: new { board.Code, board.Name }, newValue: null, tenantId: board.TenantId);
        await _db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return TaskCoreResult<bool>.Ok(true);
    }

    // ---- Detalle con filtros ----

    public async Task<TaskCoreResult<ActivityBoardDetailDto>> GetBoardDetailAsync(Guid boardId, ActivityBoardDetailFilter filter, CancellationToken cancellationToken = default)
    {
        await using var db = _dbFactory.Create();
        var board = await db.TaskBoards.AsNoTracking()
            .FirstOrDefaultAsync(b => b.Id == boardId && b.Kind == TaskBoardKind.Activities, cancellationToken);
        if (board is null)
        {
            return TaskCoreResult<ActivityBoardDetailDto>.NotFound("Tablero de actividades no encontrado.");
        }
        // Restriccion por usuario: si el tablero esta restringido a otros y quien abre no puede ver todo, se
        // niega (mismo mensaje que "no encontrado" para no revelar su existencia).
        if (!filter.CanSeeRestricted && !IsBoardVisibleTo(board.AllowedUserIdsJson, filter.CurrentTenantUserId))
        {
            return TaskCoreResult<ActivityBoardDetailDto>.NotFound("Tablero de actividades no encontrado.");
        }

        // Alcance por usuario: si el tablero tiene usuarios en SeeAll, la restriccion queda ACTIVA. Solo esos
        // (mas Owner/Admin via CanSeeRestricted) pueden ver TODAS las tareas; los demas quedan limitados a sus
        // tareas + las no asignadas (bloqueo duro, forzado aqui aunque el cliente pida otro alcance).
        var seeAllUsers = ParseUserIds(board.SeeAllUserIdsJson);
        var seeAllRestrictionOn = seeAllUsers.Count > 0;
        var canSeeAllTasks = !seeAllRestrictionOn || filter.CanSeeRestricted
            || (filter.CurrentTenantUserId is Guid meSee && seeAllUsers.Contains(meSee));
        var effectiveScope = filter.Scope;
        if (!canSeeAllTasks && effectiveScope is ActivityBoardScope.Team or ActivityBoardScope.Done)
        {
            // Bloqueo duro: "equipo"/"terminados" (todas las tareas) no estan permitidos -> caer a "mis tareas".
            effectiveScope = ActivityBoardScope.Mine;
        }
        if (effectiveScope == ActivityBoardScope.Mine && filter.CurrentTenantUserId is null)
        {
            return TaskCoreResult<ActivityBoardDetailDto>.Invalid("El alcance 'mias' requiere el usuario actual.");
        }

        var columns = await db.TaskBoardColumns.AsNoTracking()
            .Where(c => c.BoardId == boardId)
            .OrderBy(c => c.SortOrder).ThenBy(c => c.Name)
            .ToListAsync(cancellationToken);

        // Query base filtrada (sin alcance): sobre ella se calculan los contadores por alcance.
        // OnlyArchived alterna entre la vista normal (activas) y la "papelera" del tablero (archivadas).
        var query = db.TaskItems.AsNoTracking()
            .Where(t => t.BoardId == boardId && (filter.OnlyArchived ? t.IsArchived : !t.IsArchived));
        if (filter.ColumnIds is { Count: > 0 })
        {
            var columnIds = filter.ColumnIds.ToList();
            query = query.Where(t => t.ColumnId != null && columnIds.Contains(t.ColumnId.Value));
        }
        if (filter.AssigneeTenantUserIds is { Count: > 0 })
        {
            // Asignado = encargado O miembro M:N (chips de avatar del prototipo).
            var assigneeIds = filter.AssigneeTenantUserIds.ToList();
            query = query.Where(t =>
                (t.AssigneeTenantUserId != null && assigneeIds.Contains(t.AssigneeTenantUserId.Value))
                || db.TaskItemAssignments.Any(a => a.TaskItemId == t.Id && assigneeIds.Contains(a.TenantUserId)));
        }
        if (ActivityBoardCalculations.DueRangeUtc(filter.Due, filter.DueOn, DateTimeOffset.UtcNow)
            is (DateTimeOffset from, DateTimeOffset to))
        {
            query = query.Where(t => t.DueDate != null && t.DueDate >= from && t.DueDate < to);
        }
        if (filter.TagIds is { Count: > 0 })
        {
            var tagIds = filter.TagIds.ToList();
            query = query.Where(t => db.TaskItemTagAssignments.Any(a => a.TaskItemId == t.Id && tagIds.Contains(a.TagId)));
        }
        if (!string.IsNullOrWhiteSpace(filter.Text))
        {
            // Busqueda de texto libre a traves de los campos de la tarea: ID (Number), Titulo, Descripcion
            // y datos del solicitante, mas la tarea de ORIGEN (ver abajo). ToLower en ambos lados = contains case-insensitive portable
            // (PG es case-sensitive). Traducible en PG y SQL Server. Aplica tambien a los contadores.
            var text = filter.Text.Trim().ToLowerInvariant();
            // Buscar por la tarea de origen: "001258" / "1258" / "T01258-1" apuntan a T01258, y se traen las
            // tarjetas de este tablero que nacieron de ella aunque haya saltos de por medio (cotizacion -> orden
            // -> subtarea). El contains sobre el origen inmediato cubre ademas las busquedas parciales.
            var familyIds = TaskNumberText.Canonical(text) is string originNumber
                ? await FindFamilyOnBoardAsync(db, boardId, originNumber, cancellationToken)
                : [];
            query = query.Where(t => familyIds.Contains(t.Id)
                || (t.SourceTask != null && t.SourceTask.Number.ToLower().Contains(text))
                || (t.Parent != null && t.Parent.Number.ToLower().Contains(text)) ||
                t.Number.ToLower().Contains(text)
                || t.Title.ToLower().Contains(text)
                || (t.Description != null && t.Description.ToLower().Contains(text))
                || (t.RequesterName != null && t.RequesterName.ToLower().Contains(text))
                || (t.RequesterEmail != null && t.RequesterEmail.ToLower().Contains(text))
                || (t.RequesterPhone != null && t.RequesterPhone.ToLower().Contains(text))
                // Cliente: el del directorio y el de la tarea de origen (las generadas por regla nacen sin
                // contacto: lo tiene la cotizacion de la que salieron, o la orden de la que salio la subtarea).
                || (t.Tercero != null && t.Tercero.Nombre.ToLower().Contains(text))
                || (t.SourceTask != null && ((t.SourceTask.RequesterName != null && t.SourceTask.RequesterName.ToLower().Contains(text))
                    || (t.SourceTask.Tercero != null && t.SourceTask.Tercero.Nombre.ToLower().Contains(text))))
                || (t.Parent != null && ((t.Parent.RequesterName != null && t.Parent.RequesterName.ToLower().Contains(text))
                    || (t.Parent.Tercero != null && t.Parent.Tercero.Nombre.ToLower().Contains(text))
                    || (t.Parent.SourceTask != null && t.Parent.SourceTask.RequesterName != null
                        && t.Parent.SourceTask.RequesterName.ToLower().Contains(text)))));
        }

        // Contadores por alcance (con los demas filtros aplicados, ignorando el alcance).
        // ADR-0038: el alcance Mine incluye ademas las tareas con paso de flujo ruteado al usuario;
        // el set se precomputa (la candidatura por cargo no es SQL) y se reusa en conteo y listado.
        var routedTaskIds = filter.CurrentTenantUserId is Guid meRouted
            ? await GetRoutedTaskIdsAsync(db, meRouted, cancellationToken)
            : Array.Empty<Guid>();
        var noRoute = Array.Empty<Guid>();

        // Con bloqueo duro NO se calculan (ni se revelan) los contadores de "equipo"/"terminados": el usuario
        // solo ve sus tareas + las no asignadas.
        var teamCount = canSeeAllTasks
            ? await ApplyScope(db, query, ActivityBoardScope.Team, null, noRoute).CountAsync(cancellationToken)
            : 0;
        var mineCount = filter.CurrentTenantUserId is Guid me
            ? await ApplyScope(db, query, ActivityBoardScope.Mine, me, routedTaskIds).CountAsync(cancellationToken)
            : 0;
        var unassignedCount = await ApplyScope(db, query, ActivityBoardScope.Unassigned, null, noRoute).CountAsync(cancellationToken);
        var doneCount = canSeeAllTasks
            ? await ApplyScope(db, query, ActivityBoardScope.Done, null, noRoute).CountAsync(cancellationToken)
            : 0;

        var tasks = await ApplyScope(db, query, effectiveScope, filter.CurrentTenantUserId, routedTaskIds)
            .OrderBy(t => t.BoardSortOrder).ThenBy(t => t.CreatedAt)
            .ToListAsync(cancellationToken);
        var taskIds = tasks.Select(t => t.Id).ToList();

        // Cargas por lote de todo lo que pinta la tarjeta.
        var checklistStats = taskIds.Count == 0
            ? new Dictionary<Guid, (int Done, int Total)>()
            : (await db.TaskItemChecklistItems.AsNoTracking()
                .Where(i => taskIds.Contains(i.TaskItemId))
                .GroupBy(i => i.TaskItemId)
                .Select(g => new { g.Key, Done = g.Count(i => i.IsCompleted), Total = g.Count() })
                .ToListAsync(cancellationToken))
                .ToDictionary(x => x.Key, x => (x.Done, x.Total));
        // Subtareas por padre (tareas hijas): total + terminadas (Done/Closed). El progreso del
        // padre agrega estas al checklist (el % de la barra las cuenta).
        var subtaskStats = taskIds.Count == 0
            ? new Dictionary<Guid, (int Done, int Total)>()
            : (await db.TaskItems.AsNoTracking()
                .Where(t => t.ParentId != null && taskIds.Contains(t.ParentId!.Value) && !t.IsArchived)
                .GroupBy(t => t.ParentId!.Value)
                .Select(g => new { g.Key, Done = g.Count(t => t.Status == TaskItemStatus.Done || t.Status == TaskItemStatus.Closed), Total = g.Count() })
                .ToListAsync(cancellationToken))
                .ToDictionary(x => x.Key, x => (x.Done, x.Total));
        // Numero de la tarea padre de cada subtarea que cuelga del tablero (para el tooltip).
        var parentIds = tasks.Where(t => t.ParentId.HasValue).Select(t => t.ParentId!.Value).Distinct().ToList();
        var parentNumbers = parentIds.Count == 0
            ? new Dictionary<Guid, string>()
            : await db.TaskItems.AsNoTracking()
                .Where(p => parentIds.Contains(p.Id))
                .ToDictionaryAsync(p => p.Id, p => p.Number, cancellationToken);
        var attachmentCounts = taskIds.Count == 0
            ? new Dictionary<Guid, int>()
            : await db.TaskItemAttachments.AsNoTracking()
                .Where(a => taskIds.Contains(a.TaskItemId))
                .GroupBy(a => a.TaskItemId)
                .Select(g => new { g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.Key, x => x.Count, cancellationToken);
        var commentCounts = taskIds.Count == 0
            ? new Dictionary<Guid, int>()
            : await db.TaskItemActivities.AsNoTracking()
                .Where(a => taskIds.Contains(a.TaskItemId) && a.Type == TaskActivityType.Comment)
                .GroupBy(a => a.TaskItemId)
                .Select(g => new { g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.Key, x => x.Count, cancellationToken);
        var tagsByTask = taskIds.Count == 0
            ? new Dictionary<Guid, List<TaskItemTagDto>>()
            : (await db.TaskItemTagAssignments.AsNoTracking()
                .Where(a => taskIds.Contains(a.TaskItemId))
                .Join(db.TaskItemTags.AsNoTracking(), a => a.TagId, t => t.Id,
                    (a, t) => new { a.TaskItemId, Tag = new TaskItemTagDto(t.Id, t.Name, t.Color) })
                .ToListAsync(cancellationToken))
                .GroupBy(x => x.TaskItemId)
                .ToDictionary(g => g.Key, g => g.Select(x => x.Tag).OrderBy(t => t.Name).ToList());
        var assignmentsByTask = taskIds.Count == 0
            ? new Dictionary<Guid, List<Guid>>()
            : (await db.TaskItemAssignments.AsNoTracking()
                .Where(a => taskIds.Contains(a.TaskItemId))
                .Select(a => new { a.TaskItemId, a.TenantUserId })
                .ToListAsync(cancellationToken))
                .GroupBy(x => x.TaskItemId)
                .ToDictionary(g => g.Key, g => g.Select(x => x.TenantUserId).ToList());

        var memberIds = tasks.Where(t => t.AssigneeTenantUserId is not null)
            .Select(t => t.AssigneeTenantUserId!.Value)
            .Concat(assignmentsByTask.Values.SelectMany(v => v))
            .Distinct().ToList();
        var memberInfos = await LoadMemberInfosAsync(db, memberIds, cancellationToken);

        var columnDtos = columns.Select(column =>
        {
            var cards = tasks.Where(t => t.ColumnId == column.Id).Select(t =>
            {
                checklistStats.TryGetValue(t.Id, out var check);
                subtaskStats.TryGetValue(t.Id, out var sub);
                var teamAssignees = assignmentsByTask.TryGetValue(t.Id, out var ids)
                    ? ids.Select(id => memberInfos.TryGetValue(id, out var m) ? m : null)
                        .Where(m => m is not null).Select(m => m!)
                        .OrderBy(m => m.DisplayName).ToList()
                    : (IReadOnlyList<ActivityBoardMemberDto>)Array.Empty<ActivityBoardMemberDto>();
                return new ActivityCardDto(
                    t.Id, t.Number, t.Title, t.Description, t.Priority, t.Status,
                    t.StartDate, t.DueDate,
                    check.Done, check.Total, ActivityBoardCalculations.Pct(check.Done + sub.Done, check.Total + sub.Total),
                    // Color de progreso derivado de la COLUMNA (regla visual del prototipo).
                    column.Color,
                    t.AssigneeTenantUserId is Guid owner && memberInfos.TryGetValue(owner, out var ownerDto) ? ownerDto : null,
                    teamAssignees,
                    attachmentCounts.TryGetValue(t.Id, out var att) ? att : 0,
                    commentCounts.TryGetValue(t.Id, out var com) ? com : 0,
                    tagsByTask.TryGetValue(t.Id, out var tags) ? tags : Array.Empty<TaskItemTagDto>(),
                    column.Id, t.BoardSortOrder, t.Version, t.CreatedAt, t.ColumnEnteredAt,
                    t.CustomFieldsJson,
                    t.ParentId != null,
                    t.ParentId is Guid pnid && parentNumbers.TryGetValue(pnid, out var pnum) ? pnum : null,
                    sub.Done, sub.Total,
                    t.RequesterName,
                    t.WorkflowInstanceId != null,
                    column.IsDone && !string.IsNullOrWhiteSpace(t.CloseReason) ? t.CloseReason : null);
            }).ToList();
            return new ActivityBoardColumnDto(column.Id, column.Name, column.Color, column.SortOrder, column.IsDone, cards);
        }).ToList();

        return TaskCoreResult<ActivityBoardDetailDto>.Ok(new ActivityBoardDetailDto(
            board.Id, board.Code, board.Name, board.Description, board.Status, board.DueDate,
            board.IsArchived, columnDtos,
            new ActivityScopeCountersDto(teamCount, mineCount, unassignedCount, doneCount),
            board.ListViewConfigJson, ParseCloseReasons(board.CloseReasonsJson), board.CardPrimaryContact,
            board.AutoArchiveDoneDays, seeAllRestrictionOn, canSeeAllTasks));
    }

    public async Task<IReadOnlyList<Guid>> ResolveScannedTasksOnBoardAsync(Guid boardId, string scannedNumber, CancellationToken cancellationToken = default)
    {
        // Los numeros de tarea se generan SIEMPRE en mayuscula (prefijo "T" + relleno). El usuario puede
        // teclear "t00057" a mano: se normaliza a mayuscula para que el match exacto en BD no falle
        // (Postgres es sensible a mayusculas). El match directo en memoria ya era case-insensitive.
        // TaskNumberText ademas acepta "1258", "001258" o el numero de la cotizacion ("T01258-1").
        var num = (scannedNumber ?? string.Empty).Trim().ToUpperInvariant();
        if (num.Length == 0) { return []; }
        var canonical = TaskNumberText.Canonical(num) ?? num;

        await using var db = _dbFactory.Create();
        // La tarea escaneada por su numero (filtro global aplica el tenant activo).
        var scanned = await db.TaskItems.AsNoTracking()
            .Where(t => t.Number == num || t.Number == canonical)
            .OrderByDescending(t => t.Number == num)
            .Select(t => new { t.Id, t.BoardId })
            .FirstOrDefaultAsync(cancellationToken);
        if (scanned is null) { return []; }

        // Si la propia tarea vive en el tablero, esa es la tarjeta.
        if (scanned.BoardId == boardId) { return [scanned.Id]; }

        // Descendientes por SourceTaskId (generada por regla/flujo) O ParentId (subtarea / salto de flujo a
        // tarea hija, ADR-0076: la hija nace con ParentId=padre y suele SALTAR a otro tablero con su propio
        // numero). Se siguen AMBAS relaciones porque "hijo/nieto" incluye las dos: asi el lector localiza al
        // descendiente en ESTE tablero sin importar como se genero, y funciona con los datos ya existentes
        // (no todas las hijas tienen SourceTaskId). Gana el mas cercano (hijo antes que nieto).
        return await FindDescendantsOnBoardAsync(db, boardId, scanned.Id, includeArchived: false, firstLevelOnly: true, cancellationToken);
    }

    /// <summary>
    /// Tarjetas del tablero que SON la tarea de ese numero o descienden de ella. La tarea origen puede vivir en
    /// otro tablero o estar archivada; las archivadas se incluyen (quien llama filtra por la vista).
    /// </summary>
    private static async Task<List<Guid>> FindFamilyOnBoardAsync(IApplicationDbContext db, Guid boardId, string number, CancellationToken cancellationToken)
    {
        var origin = await db.TaskItems.AsNoTracking()
            .Where(t => t.Number == number)
            .Select(t => new { t.Id, t.BoardId })
            .FirstOrDefaultAsync(cancellationToken);
        if (origin is null) { return []; }
        var ids = await FindDescendantsOnBoardAsync(db, boardId, origin.Id, includeArchived: true, firstLevelOnly: false, cancellationToken);
        if (origin.BoardId == boardId) { ids.Add(origin.Id); }
        return ids;
    }

    /// <summary>
    /// Descendientes (SourceTaskId O ParentId) de una tarea que viven en el tablero, del mas cercano al mas lejano.
    /// Recorrido a lo ancho acotado a 6 niveles. <paramref name="firstLevelOnly"/> corta en el primer nivel con hallazgos.
    /// </summary>
    private static async Task<List<Guid>> FindDescendantsOnBoardAsync(
        IApplicationDbContext db, Guid boardId, Guid rootId, bool includeArchived, bool firstLevelOnly, CancellationToken cancellationToken)
    {
        var found = new List<Guid>();
        var frontier = new List<Guid> { rootId };
        var visited = new HashSet<Guid> { rootId };
        for (var depth = 0; depth < 6 && frontier.Count > 0; depth++)
        {
            var children = await db.TaskItems.AsNoTracking()
                .Where(t => (includeArchived || !t.IsArchived)
                    && ((t.SourceTaskId != null && frontier.Contains(t.SourceTaskId.Value))
                        || (t.ParentId != null && frontier.Contains(t.ParentId.Value))))
                .OrderBy(t => t.Number)
                .Select(t => new { t.Id, t.BoardId })
                .ToListAsync(cancellationToken);
            var fresh = children.Where(c => visited.Add(c.Id)).ToList();

            found.AddRange(fresh.Where(c => c.BoardId == boardId).Select(c => c.Id));
            if (firstLevelOnly && found.Count > 0) { break; }

            frontier = fresh.Select(c => c.Id).ToList();
        }
        return found;
    }

    public async Task<ActivityCardContextDto?> GetCardContextAsync(Guid taskId, CancellationToken cancellationToken = default)
    {
        await using var db = _dbFactory.Create();
        var origins = new List<ActivityOriginDto>();
        string? client = null, document = null, phone = null, concept = null;
        var tz = TimeZoneInfo.Utc;
        var visited = new HashSet<Guid>();
        Guid? current = taskId;
        // Sube por la cadena de origen (la propia tarea + 4 saltos). El cliente sale del primer eslabon que lo tenga:
        // las tareas generadas por regla nacen sin contacto y lo tiene la tarea de origen.
        for (var depth = 0; depth < 5 && current is Guid id && visited.Add(id); depth++)
        {
            var row = await db.TaskItems.AsNoTracking()
                .Where(t => t.Id == id)
                .Select(t => new
                {
                    t.Number,
                    t.Title,
                    t.SourceTaskId,
                    t.ParentId,
                    t.RequesterName,
                    t.RequesterDocument,
                    t.RequesterPhone,
                    Tercero = t.Tercero == null ? null : t.Tercero.Nombre,
                    TerceroDoc = t.Tercero == null ? null : t.Tercero.IdValor,
                    TerceroTel = t.Tercero == null ? null : t.Tercero.Telefono,
                    Board = t.Board == null ? null : t.Board.Name,
                    Concept = t.Subcategoria == null ? null : t.Subcategoria.Nombre,
                    t.TenantId,
                    t.CreatedAt,
                    CreatedByName = db.PlatformUsers.Where(p => p.Id == t.CreatedBy)
                        .Select(p => p.DisplayName ?? p.Email).FirstOrDefault()
                })
                .FirstOrDefaultAsync(cancellationToken);
            if (row is null)
            {
                if (depth == 0) { return null; }
                break;
            }
            if (depth == 0)
            {
                concept = row.Concept;
                // Fechas en la zona horaria del tenant (el servidor corre en UTC).
                var tzId = await db.Tenants.AsNoTracking().Where(t => t.Id == row.TenantId)
                    .Select(t => t.TimeZoneId).FirstOrDefaultAsync(cancellationToken);
                tz = Scheduling.ScheduledJobRecurrence.ResolveTimeZone(tzId);
            }
            else
            {
                origins.Add(new ActivityOriginDto(id, row.Number, row.Title, row.Board,
                    Blank(row.CreatedByName), TimeZoneInfo.ConvertTime(row.CreatedAt, tz)));
            }
            if (client is null && (Blank(row.Tercero) ?? Blank(row.RequesterName)) is string name)
            {
                client = name;
                document = Blank(row.TerceroDoc) ?? Blank(row.RequesterDocument);
                phone = Blank(row.RequesterPhone) ?? Blank(row.TerceroTel);
            }
            current = row.SourceTaskId ?? row.ParentId;
        }
        return new ActivityCardContextDto(client, document, phone, concept, origins);

        static string? Blank(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
    }

    /// <summary>Deserializa los motivos de cierre del tablero (arreglo JSON de textos); vacio si null/invalido.</summary>
    internal static IReadOnlyList<string> ParseCloseReasons(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) { return Array.Empty<string>(); }
        try { return System.Text.Json.JsonSerializer.Deserialize<List<string>>(json) ?? new(); }
        catch (System.Text.Json.JsonException) { return Array.Empty<string>(); }
    }

    public async Task<TaskCoreResult<bool>> SetListViewConfigAsync(Guid boardId, string? json, CancellationToken cancellationToken = default)
    {
        var board = await _db.TaskBoards
            .FirstOrDefaultAsync(b => b.Id == boardId && b.Kind == TaskBoardKind.Activities, cancellationToken);
        if (board is null)
        {
            return TaskCoreResult<bool>.NotFound("Tablero de actividades no encontrado.");
        }
        board.ListViewConfigJson = string.IsNullOrWhiteSpace(json) ? null : json;
        await _db.SaveChangesAsync(cancellationToken);
        return TaskCoreResult<bool>.Ok(true);
    }

    // ---- Movimiento de tarjetas ----

    public async Task<TaskCoreResult<MoveTaskResultDto>> MoveTaskAsync(Guid taskItemId, Guid targetColumnId, int sortOrder, Guid actorUserId, string actorName, string? closeReason = null, string? moveNote = null, CancellationToken cancellationToken = default)
    {
        var task = await _db.TaskItems.FirstOrDefaultAsync(t => t.Id == taskItemId, cancellationToken);
        if (task is null)
        {
            return TaskCoreResult<MoveTaskResultDto>.NotFound("Tarea no encontrada.");
        }
        if (task.BoardId is not Guid boardId)
        {
            return TaskCoreResult<MoveTaskResultDto>.Invalid("La tarea no esta en un tablero.");
        }
        var column = await _db.TaskBoardColumns.AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == targetColumnId, cancellationToken);
        if (column is null || column.BoardId != boardId)
        {
            return TaskCoreResult<MoveTaskResultDto>.Invalid("La columna destino no pertenece al tablero de la tarea.");
        }

        // Concepto de cierre OBLIGATORIO (ADR-0123): si la columna es de cierre y el tablero tiene conceptos
        // configurados, el movimiento manual debe traer uno (y debe ser uno de la lista). Asi todo cierre
        // queda rotulado. El flujo estampa su propio concepto por nodo (no pasa por aqui con lista vacia).
        if (column.IsDone)
        {
            var reasonsJson = await _db.TaskBoards.AsNoTracking()
                .Where(b => b.Id == boardId).Select(b => b.CloseReasonsJson).FirstOrDefaultAsync(cancellationToken);
            var reasons = ParseCloseReasons(reasonsJson);
            if (reasons.Count > 0)
            {
                var chosen = (closeReason ?? string.Empty).Trim();
                if (chosen.Length == 0)
                {
                    return TaskCoreResult<MoveTaskResultDto>.Invalid("Debes elegir un concepto de cierre para cerrar la tarea.");
                }
                if (!reasons.Any(r => string.Equals(r, chosen, StringComparison.CurrentCultureIgnoreCase)))
                {
                    return TaskCoreResult<MoveTaskResultDto>.Invalid("El concepto de cierre no es uno de los configurados en el tablero.");
                }
            }
        }

        // Reordenar dentro de la misma columna no es avanzar: no se consulta a los guardas (ADR-0267).
        if (task.ColumnId != targetColumnId
            && await CheckAdvanceAsync<MoveTaskResultDto>(Workflows.TaskAdvanceKind.MoveColumn, task, column, closeReason, moveNote, actorUserId, cancellationToken) is { } blocked)
        {
            return blocked;
        }

        // Reorden estable (ola 3): sortOrder es el INDICE DE DROP dentro de la columna
        // destino. Se re-secuencia toda la columna en memoria (insercion en el indice,
        // clampada) para que BoardSortOrder quede denso y el orden sea deterministico,
        // tambien en el reorden INTRA columna. Un solo SaveChanges: atomico.
        var siblings = await _db.TaskItems
            .Where(t => t.ColumnId == targetColumnId && !t.IsArchived && t.Id != task.Id)
            .OrderBy(t => t.BoardSortOrder).ThenBy(t => t.CreatedAt)
            .ToListAsync(cancellationToken);
        var sameColumn = task.ColumnId == targetColumnId;
        var insertAt = Math.Clamp(sortOrder, 0, siblings.Count);
        siblings.Insert(insertAt, task);
        task.ColumnId = targetColumnId;
        // Solo se re-sella el reloj de "tiempo en columna" cuando la columna CAMBIA: reordenar
        // dentro de la misma columna no reinicia el contador (seria enganoso).
        if (!sameColumn) { task.ColumnEnteredAt = DateTimeOffset.UtcNow; }
        for (var i = 0; i < siblings.Count; i++)
        {
            if (siblings[i].BoardSortOrder != i) { siblings[i].BoardSortOrder = i; }
        }
        if (!sameColumn)
        {
            // Motivo del movimiento (ej. al REABRIR sacando de una columna de cierre): queda en la bitacora.
            var note = (moveNote ?? string.Empty).Trim();
            note = SurrogateText.SafeTruncate(note, 500)!;
            _db.TaskItemActivities.Add(new TaskItemActivity
            {
                TenantId = task.TenantId,
                TaskItemId = task.Id,
                Type = TaskActivityType.Action,
                ActorUserId = actorUserId,
                ActorName = string.IsNullOrWhiteSpace(actorName) ? "Sistema" : actorName.Trim(),
                Text = $"movio la tarea a la columna '{column.Name}'" + (note.Length == 0 ? "" : $". Motivo: {note}")
            });
        }

        // Transicion OPORTUNISTA a Done al llegar a una columna final (ADR-0020): la
        // columna es ubicacion, el estado lo gobierna TaskItemStateMachine. Si la maquina
        // no permite Status -> Done, la tarjeta se mueve igual y se reporta el motivo.
        // Motivo de cierre (opcional): se guarda al aterrizar en una columna final. Se elige de la lista
        // configurada por tablero; si no se pasa, no se toca el motivo previo.
        if (column.IsDone && !string.IsNullOrWhiteSpace(closeReason))
        {
            var cr = closeReason.Trim();
            task.CloseReason = SurrogateText.SafeTruncate(cr, 200)!;
        }

        var statusChanged = false;
        string? statusNote = null;
        if (column.IsDone && task.Status is not (TaskItemStatus.Done or TaskItemStatus.Closed))
        {
            if (TaskItemStateMachine.CanTransition(task.Status, TaskItemStatus.Done))
            {
                var previous = task.Status;
                task.Status = TaskItemStatus.Done;
                statusChanged = true;
                _db.TaskItemActivities.Add(new TaskItemActivity
                {
                    TenantId = task.TenantId,
                    TaskItemId = task.Id,
                    Type = TaskActivityType.Action,
                    ActorUserId = actorUserId,
                    ActorName = string.IsNullOrWhiteSpace(actorName) ? "Sistema" : actorName.Trim(),
                    Text = $"cambio el estado de {previous} a {TaskItemStatus.Done} al mover a '{column.Name}'"
                });
            }
            else
            {
                statusNote = $"La tarjeta se movio, pero la transicion {task.Status} -> Done no esta permitida; el estado no cambio.";
            }
        }

        // ADR-0126: al CERRAR a mano (tarjeta en columna de cierre), libera la linea de WhatsApp que un nodo-agente
        // del flujo hubiera apartado y deja la marca de cierre-por-flujo (candado de SARA). El flujo queda sin la
        // linea; el proximo entrante del cliente lo atiende SARA. Idempotente si no habia nada apartado.
        if (column.IsDone)
        {
            await Ecorex.Application.Workflows.FlowLineRelease.OnTaskClosedAsync(
                _db, task.TenantId, task.Id, DateTimeOffset.UtcNow, cancellationToken);
        }

        // Solo cuando la tarea REALMENTE paso a Done por este movimiento (statusChanged): cancela su flujo
        // en marcha para que no quede zombi (ADR-0150). Si un flujo solo PARQUEO una tarea VIVA en una
        // columna de cierre (status no cambio), el flujo sigue legitimamente y no se toca.
        if (statusChanged)
        {
            await Ecorex.Application.Workflows.WorkflowInstanceLifecycle
                .CancelRunningForTaskAsync(_db, task.Id, DateTimeOffset.UtcNow, cancellationToken);
        }

        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return TaskCoreResult<MoveTaskResultDto>.Conflict(ConflictMessage);
        }
        return TaskCoreResult<MoveTaskResultDto>.Ok(new MoveTaskResultDto(
            task.Id, targetColumnId, task.BoardSortOrder, column.IsDone, statusChanged, task.Status, statusNote));
    }

    public async Task<TaskCoreResult<bool>> AddTaskToBoardAsync(Guid taskItemId, Guid boardId, Guid? columnId, Guid actorUserId, string actorName, CancellationToken cancellationToken = default)
    {
        var task = await _db.TaskItems.FirstOrDefaultAsync(t => t.Id == taskItemId, cancellationToken);
        if (task is null)
        {
            return TaskCoreResult<bool>.NotFound("Tarea no encontrada.");
        }
        if (task.BoardId is not null)
        {
            return TaskCoreResult<bool>.Invalid("La tarea ya esta en un tablero. Sacala primero.");
        }
        var board = await _db.TaskBoards.AsNoTracking()
            .FirstOrDefaultAsync(b => b.Id == boardId && b.Kind == TaskBoardKind.Activities, cancellationToken);
        if (board is null)
        {
            return TaskCoreResult<bool>.NotFound("Tablero de actividades no encontrado.");
        }
        Guid targetColumnId;
        if (columnId is Guid requested)
        {
            if (!await _db.TaskBoardColumns.AnyAsync(c => c.Id == requested && c.BoardId == boardId, cancellationToken))
            {
                return TaskCoreResult<bool>.Invalid("La columna no pertenece al tablero.");
            }
            targetColumnId = requested;
        }
        else
        {
            var first = await _db.TaskBoardColumns.AsNoTracking()
                .Where(c => c.BoardId == boardId)
                .OrderBy(c => c.SortOrder).ThenBy(c => c.Name)
                .Select(c => (Guid?)c.Id)
                .FirstOrDefaultAsync(cancellationToken);
            if (first is not Guid firstColumnId)
            {
                return TaskCoreResult<bool>.Invalid("El tablero no tiene columnas.");
            }
            targetColumnId = firstColumnId;
        }

        task.BoardId = boardId;
        task.ColumnId = targetColumnId;
        task.BoardSortOrder = (await _db.TaskItems
            .Where(t => t.ColumnId == targetColumnId)
            .Select(t => (int?)t.BoardSortOrder)
            .MaxAsync(cancellationToken) ?? -1) + 1;
        _db.TaskItemActivities.Add(new TaskItemActivity
        {
            TenantId = task.TenantId,
            TaskItemId = task.Id,
            Type = TaskActivityType.Action,
            ActorUserId = actorUserId,
            ActorName = string.IsNullOrWhiteSpace(actorName) ? "Sistema" : actorName.Trim(),
            Text = $"agrego la tarea al tablero '{board.Name}'"
        });
        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return TaskCoreResult<bool>.Conflict(ConflictMessage);
        }
        return TaskCoreResult<bool>.Ok(true);
    }

    public async Task<TaskCoreResult<bool>> RemoveFromBoardAsync(Guid taskItemId, Guid actorUserId, string actorName, CancellationToken cancellationToken = default)
    {
        var task = await _db.TaskItems.FirstOrDefaultAsync(t => t.Id == taskItemId, cancellationToken);
        if (task is null)
        {
            return TaskCoreResult<bool>.NotFound("Tarea no encontrada.");
        }
        if (task.BoardId is null)
        {
            return TaskCoreResult<bool>.Invalid("La tarea no esta en un tablero.");
        }
        if (await CheckAdvanceAsync<bool>(Workflows.TaskAdvanceKind.RemoveFromBoard, task, null, null, null, actorUserId, cancellationToken) is { } blocked)
        {
            return blocked;
        }
        var boardName = await _db.TaskBoards.AsNoTracking()
            .Where(b => b.Id == task.BoardId)
            .Select(b => b.Name)
            .FirstOrDefaultAsync(cancellationToken);

        task.BoardId = null;
        task.ColumnId = null;
        task.BoardSortOrder = 0;
        _db.TaskItemActivities.Add(new TaskItemActivity
        {
            TenantId = task.TenantId,
            TaskItemId = task.Id,
            Type = TaskActivityType.Action,
            ActorUserId = actorUserId,
            ActorName = string.IsNullOrWhiteSpace(actorName) ? "Sistema" : actorName.Trim(),
            Text = $"saco la tarea del tablero '{boardName ?? "(desconocido)"}'"
        });
        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return TaskCoreResult<bool>.Conflict(ConflictMessage);
        }
        return TaskCoreResult<bool>.Ok(true);
    }

    // ---- Mover a otro tablero ----

    public async Task<TaskCoreResult<MoveBoardOptionsDto>> GetMoveBoardOptionsAsync(Guid taskItemId, Guid actorUserId, CancellationToken cancellationToken = default)
    {
        await using var db = _dbFactory.Create();
        var task = await db.TaskItems.AsNoTracking()
            .Where(t => t.Id == taskItemId)
            .Select(t => new { t.Id, t.BoardId, t.CustomFieldsJson })
            .FirstOrDefaultAsync(cancellationToken);
        if (task is null)
        {
            return TaskCoreResult<MoveBoardOptionsDto>.NotFound("Tarea no encontrada.");
        }

        var boards = await db.TaskBoards.AsNoTracking()
            .Where(b => b.Kind == TaskBoardKind.Activities && !b.IsArchived && b.Id != task.BoardId)
            .OrderBy(b => b.SortOrder).ThenBy(b => b.Name)
            .ToListAsync(cancellationToken);
        var actor = await LoadBoardActorAsync(db, actorUserId, cancellationToken);
        boards = boards.Where(b => actor.SeesAll || IsBoardVisibleTo(b.AllowedUserIdsJson, actor.TenantUserId)).ToList();

        var ids = boards.Select(b => b.Id).ToList();
        var columns = await db.TaskBoardColumns.AsNoTracking()
            .Where(c => ids.Contains(c.BoardId) && !c.IsDone)
            .OrderBy(c => c.SortOrder).ThenBy(c => c.Name)
            .Select(c => new { c.BoardId, c.Id, c.Name })
            .ToListAsync(cancellationToken);
        var captured = await LoadCapturedFieldsAsync(db, task.BoardId, task.CustomFieldsJson, cancellationToken);
        var targetKeys = captured.Count == 0
            ? new HashSet<(Guid, string)>()
            : (await db.TaskFieldDefinitions.AsNoTracking()
                .Where(f => ids.Contains(f.BoardId))
                .Select(f => new { f.BoardId, f.FieldKey })
                .ToListAsync(cancellationToken)).Select(f => (f.BoardId, f.FieldKey)).ToHashSet();

        var targets = boards
            .Select(b => new MoveBoardTargetDto(b.Id, b.Code, b.Name,
                columns.Where(c => c.BoardId == b.Id).Select(c => new MoveBoardColumnDto(c.Id, c.Name)).ToList(),
                captured.Where(f => !targetKeys.Contains((b.Id, f.Key))).Select(f => f.Label).ToList()))
            .Where(t => t.Columns.Count > 0)
            .ToList();
        var subtasks = await db.TaskItems.AsNoTracking()
            .CountAsync(t => t.ParentId == task.Id && t.BoardId == task.BoardId, cancellationToken);
        var flowRunning = await db.WorkflowInstances.AsNoTracking()
            .AnyAsync(i => i.TaskItemId == task.Id && i.Status == WorkflowInstanceStatus.Running, cancellationToken);
        return TaskCoreResult<MoveBoardOptionsDto>.Ok(new MoveBoardOptionsDto(targets, subtasks, flowRunning));
    }

    public async Task<TaskCoreResult<bool>> MoveTaskToBoardAsync(Guid taskItemId, Guid targetBoardId, Guid? targetColumnId, Guid actorUserId, string actorName, CancellationToken cancellationToken = default)
    {
        var task = await _db.TaskItems.FirstOrDefaultAsync(t => t.Id == taskItemId, cancellationToken);
        if (task is null)
        {
            return TaskCoreResult<bool>.NotFound("Tarea no encontrada.");
        }
        if (task.Status == TaskItemStatus.Closed)
        {
            return TaskCoreResult<bool>.Invalid("La tarea esta cerrada: no se puede mover de tablero.");
        }
        if (task.IsArchived)
        {
            return TaskCoreResult<bool>.Invalid("La tarea esta archivada. Restaurala antes de moverla de tablero.");
        }
        if (task.BoardId == targetBoardId)
        {
            return TaskCoreResult<bool>.Invalid("La tarea ya esta en ese tablero.");
        }
        var board = await _db.TaskBoards.AsNoTracking()
            .FirstOrDefaultAsync(b => b.Id == targetBoardId && b.Kind == TaskBoardKind.Activities && !b.IsArchived, cancellationToken);
        var actor = await LoadBoardActorAsync(_db, actorUserId, cancellationToken);
        // Un tablero restringido se reporta igual que uno inexistente: no se revela que existe.
        if (board is null || !(actor.SeesAll || IsBoardVisibleTo(board.AllowedUserIdsJson, actor.TenantUserId)))
        {
            return TaskCoreResult<bool>.NotFound("Tablero de actividades no encontrado.");
        }
        var columns = await _db.TaskBoardColumns.AsNoTracking()
            .Where(c => c.BoardId == targetBoardId)
            .OrderBy(c => c.SortOrder).ThenBy(c => c.Name)
            .ToListAsync(cancellationToken);
        var column = targetColumnId is Guid requested
            ? columns.FirstOrDefault(c => c.Id == requested)
            : columns.FirstOrDefault(c => !c.IsDone);
        if (column is null)
        {
            return TaskCoreResult<bool>.Invalid(targetColumnId is null
                ? "El tablero destino no tiene columnas abiertas."
                : "La columna no pertenece al tablero destino.");
        }
        if (column.IsDone)
        {
            return TaskCoreResult<bool>.Invalid("Elige una columna que no sea de cierre; la tarea se cierra despues, en su nuevo tablero.");
        }

        var fromBoardId = task.BoardId;
        var fromBoardName = fromBoardId is null
            ? null
            : await _db.TaskBoards.AsNoTracking().Where(b => b.Id == fromBoardId).Select(b => b.Name).FirstOrDefaultAsync(cancellationToken);
        var fromColumnName = task.ColumnId is null
            ? null
            : await _db.TaskBoardColumns.AsNoTracking().Where(c => c.Id == task.ColumnId).Select(c => c.Name).FirstOrDefaultAsync(cancellationToken);

        var text = fromBoardId is null
            ? $"agrego la tarea al tablero '{board.Name}' (columna '{column.Name}')"
            : $"movio la tarea del tablero '{fromBoardName ?? "(desconocido)"}' (columna '{fromColumnName ?? "sin columna"}') al tablero '{board.Name}' (columna '{column.Name}')";
        // Los campos son POR tablero: los que el destino no tiene dejan de verse y se descartan al guardar
        // campos alli. Sus valores quedan escritos en la bitacora para no perderlos.
        var captured = await LoadCapturedFieldsAsync(_db, fromBoardId, task.CustomFieldsJson, cancellationToken);
        if (captured.Count > 0)
        {
            var targetKeys = (await _db.TaskFieldDefinitions.AsNoTracking()
                .Where(f => f.BoardId == targetBoardId).Select(f => f.FieldKey).ToListAsync(cancellationToken)).ToHashSet(StringComparer.Ordinal);
            var lost = captured.Where(f => !targetKeys.Contains(f.Key)).Select(f => $"{f.Label}: {f.Value}").ToList();
            if (lost.Count > 0)
            {
                text += ". Campos que el nuevo tablero no tiene: " + string.Join("; ", lost);
            }
        }

        // La tarea viaja con sus subtareas del MISMO tablero (las hijas que un flujo puso en otro se quedan).
        // Las subtareas ya terminadas caen en la columna de cierre del destino, si tiene.
        var moving = await _db.TaskItems
            .Where(t => t.ParentId == task.Id && t.BoardId == fromBoardId)
            .OrderBy(t => t.BoardSortOrder).ThenBy(t => t.CreatedAt)
            .ToListAsync(cancellationToken);
        moving.Insert(0, task);
        // Las subtareas viajan con la principal: si un modulo no deja salir a una de ellas, no se mueve ninguna.
        foreach (var t in moving)
        {
            if (await CheckAdvanceAsync<bool>(Workflows.TaskAdvanceKind.TransferBoard, t, column, null, null, actorUserId, cancellationToken) is { } blocked)
            {
                return t.Id == task.Id ? blocked : TaskCoreResult<bool>.Invalid($"La subtarea {t.Number} no se puede mover: {blocked.Error}");
            }
        }
        var doneColumn = columns.FirstOrDefault(c => c.IsDone) ?? column;
        var now = DateTimeOffset.UtcNow;
        foreach (var group in moving.GroupBy(t =>
            t.Id != task.Id && t.Status is (TaskItemStatus.Done or TaskItemStatus.Closed) ? doneColumn.Id : column.Id).ToList())
        {
            var next = (await _db.TaskItems
                .Where(t => t.ColumnId == group.Key)
                .Select(t => (int?)t.BoardSortOrder)
                .MaxAsync(cancellationToken) ?? -1) + 1;
            foreach (var t in group)
            {
                t.BoardId = targetBoardId;
                t.ColumnId = group.Key;
                t.ColumnEnteredAt = now;
                t.BoardSortOrder = next++;
            }
        }
        foreach (var t in moving)
        {
            _db.TaskItemActivities.Add(new TaskItemActivity
            {
                TenantId = t.TenantId,
                TaskItemId = t.Id,
                Type = TaskActivityType.Action,
                ActorUserId = actorUserId,
                ActorName = string.IsNullOrWhiteSpace(actorName) ? "Sistema" : actorName.Trim(),
                Text = t.Id == task.Id ? text : $"paso al tablero '{board.Name}' junto con su tarea principal {task.Number}"
            });
        }
        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return TaskCoreResult<bool>.Conflict(ConflictMessage);
        }
        return TaskCoreResult<bool>.Ok(true);
    }

    /// <summary>Pregunta a los guardas de los modulos (ADR-0267) antes de modificar nada. Null = puede seguir.</summary>
    private async Task<TaskCoreResult<T>?> CheckAdvanceAsync<T>(
        Workflows.TaskAdvanceKind kind, TaskItem task, TaskBoardColumn? toColumn, string? decision, string? reason,
        Guid actorUserId, CancellationToken cancellationToken)
    {
        if (_advanceGate is not { HasGuards: true })
        {
            return null;
        }
        var fromOrder = task.ColumnId is null ? null : await _db.TaskBoardColumns.AsNoTracking()
            .Where(c => c.Id == task.ColumnId).Select(c => (int?)c.SortOrder).FirstOrDefaultAsync(cancellationToken);
        // El tablero conoce al PlatformUser; los guardas reciben siempre el usuario de la empresa.
        var actor = await _db.TenantUsers.AsNoTracking()
            .Where(u => u.PlatformUserId == actorUserId).Select(u => (Guid?)u.Id).FirstOrDefaultAsync(cancellationToken);
        var verdict = await _advanceGate.CheckAsync(new Workflows.TaskAdvanceRequest(
            task.TenantId, task.Id, kind, InstanceId: task.WorkflowInstanceId,
            Decision: string.IsNullOrWhiteSpace(decision) ? null : decision.Trim(),
            FromColumnId: task.ColumnId, FromColumnOrder: fromOrder,
            ToColumnId: toColumn?.Id, ToColumnOrder: toColumn?.SortOrder, ToColumnIsDone: toColumn?.IsDone ?? false,
            ActorTenantUserId: actor, Reason: string.IsNullOrWhiteSpace(reason) ? null : reason.Trim()), cancellationToken);
        return verdict.Outcome switch
        {
            Workflows.TaskAdvanceOutcome.Allow => null,
            Workflows.TaskAdvanceOutcome.RequireReason => TaskCoreResult<T>.ReasonRequired(verdict.Message!),
            _ => TaskCoreResult<T>.Invalid(verdict.Message!)
        };
    }

    /// <summary>Usuario que mueve: su TenantUserId y si ve todos los tableros (Owner/Admin).</summary>
    private static async Task<(Guid? TenantUserId, bool SeesAll)> LoadBoardActorAsync(IApplicationDbContext db, Guid actorUserId, CancellationToken cancellationToken)
    {
        var user = await db.TenantUsers.AsNoTracking()
            .Where(u => u.PlatformUserId == actorUserId)
            .Select(u => new { u.Id, u.TenantRole })
            .FirstOrDefaultAsync(cancellationToken);
        return user is null ? (null, false) : (user.Id, user.TenantRole is TenantRole.Owner or TenantRole.Admin);
    }

    /// <summary>Campos del tablero que la tarea tiene diligenciados (clave, etiqueta y valor).</summary>
    private static async Task<List<(string Key, string Label, string Value)>> LoadCapturedFieldsAsync(IApplicationDbContext db, Guid? boardId, string? json, CancellationToken cancellationToken)
    {
        var result = new List<(string, string, string)>();
        if (boardId is not Guid id || string.IsNullOrWhiteSpace(json)) { return result; }
        Dictionary<string, System.Text.Json.JsonElement>? values;
        try { values = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, System.Text.Json.JsonElement>>(json); }
        catch (System.Text.Json.JsonException) { return result; }
        if (values is null || values.Count == 0) { return result; }
        var fields = await db.TaskFieldDefinitions.AsNoTracking()
            .Where(f => f.BoardId == id)
            .OrderBy(f => f.SortOrder)
            .Select(f => new { f.FieldKey, f.Label })
            .ToListAsync(cancellationToken);
        foreach (var f in fields)
        {
            if (values.TryGetValue(f.FieldKey, out var v) && !string.IsNullOrWhiteSpace(v.ToString()))
            {
                result.Add((f.FieldKey, f.Label, v.ToString()));
            }
        }
        return result;
    }

    // ---- Creacion rapida ----

    public async Task<TaskCoreResult<TaskItemDetailDto>> QuickCreateTaskAsync(QuickCreateTaskRequest request, Guid actorUserId, string actorName, CancellationToken cancellationToken = default)
    {
        var board = await _db.TaskBoards.AsNoTracking()
            .FirstOrDefaultAsync(b => b.Id == request.BoardId && b.Kind == TaskBoardKind.Activities, cancellationToken);
        if (board is null)
        {
            return TaskCoreResult<TaskItemDetailDto>.NotFound("Tablero de actividades no encontrado.");
        }
        if (!await _db.TaskBoardColumns.AnyAsync(c => c.Id == request.ColumnId && c.BoardId == request.BoardId, cancellationToken))
        {
            return TaskCoreResult<TaskItemDetailDto>.Invalid("La columna no pertenece al tablero.");
        }

        // Ola 6 (crear-desde-tablero): si viene un CONCEPTO (subcategoria, tipicamente SIN proceso)
        // se clasifica por el; si no, se cae al ActivityType (default = primer tipo activo, ADR-0020).
        Guid? activityTypeId = null;
        if (request.SubcategoriaId is null)
        {
            activityTypeId = request.ActivityTypeId
                ?? await _db.ActivityTypes.AsNoTracking()
                    .Where(t => !t.IsArchived)
                    .OrderBy(t => t.SortOrder).ThenBy(t => t.Category).ThenBy(t => t.Name)
                    .Select(t => (Guid?)t.Id)
                    .FirstOrDefaultAsync(cancellationToken);
            if (activityTypeId is null)
            {
                return TaskCoreResult<TaskItemDetailDto>.Invalid("El tenant no tiene tipos de actividad activos.");
            }
        }

        // Delegar en CreateAsync: consecutivo T + etiquetas + actividad + flujo del concepto/tipo,
        // TODO en una sola transaccion, con la tarea ya colgada del board/columna.
        return await _taskItems.CreateAsync(new CreateTaskItemRequest(
            Title: request.Title,
            ActivityTypeId: activityTypeId,
            Description: request.Description,
            Priority: request.Priority,
            AssigneeTenantUserId: request.AssigneeTenantUserId,
            DueDate: request.DueDate,
            TagIds: request.TagIds,
            StartDate: request.StartDate,
            BoardId: request.BoardId,
            ColumnId: request.ColumnId,
            SubcategoriaId: request.SubcategoriaId), actorUserId, actorName, cancellationToken);
    }

    // ---- Helpers ----

    /// <summary>
    /// Alcances del prototipo, en SQL: Mine = encargado O asignado M:N el usuario actual O tarea con
    /// PASO ACTUAL del flujo ruteado a mi (ADR-0038: el tablero es la bandeja; `routedTaskIds` se
    /// precomputa fuera del query porque la candidatura por cargo no es SQL puro); Unassigned = sin
    /// encargado Y sin asignados; Team = todas.
    /// </summary>
    private IQueryable<TaskItem> ApplyScope(IApplicationDbContext db, IQueryable<TaskItem> query, ActivityBoardScope scope,
        Guid? currentTenantUserId, IReadOnlyList<Guid> routedTaskIds)
    {
        // #C: en las vistas normales (Todas / Mios / No asignados) NO se muestran las tareas cerradas
        // hace mas de 30 dias, para que el tablero no se amontone. Siguen consultables en "Terminados".
        var cutoff = DateTimeOffset.UtcNow.AddDays(-30);
        IQueryable<TaskItem> Fresh(IQueryable<TaskItem> q) => q.Where(t =>
            (t.Status != TaskItemStatus.Done && t.Status != TaskItemStatus.Closed)
            || t.ClosedAt == null || t.ClosedAt >= cutoff);
        return scope switch
        {
            ActivityBoardScope.Mine when currentTenantUserId is Guid me
                => Fresh(query.Where(t => t.AssigneeTenantUserId == me
                    || db.TaskItemAssignments.Any(a => a.TaskItemId == t.Id && a.TenantUserId == me)
                    || routedTaskIds.Contains(t.Id))),
            ActivityBoardScope.Unassigned
                => Fresh(query.Where(t => t.AssigneeTenantUserId == null
                    && !db.TaskItemAssignments.Any(a => a.TaskItemId == t.Id))),
            ActivityBoardScope.Done
                => query.Where(t => t.Status == TaskItemStatus.Done), // Terminados: TODAS, incluidas las viejas
            _ => Fresh(query)
        };
    }

    /// <summary>
    /// ADR-0038: task-ids cuyo PASO ACTUAL del flujo (current+Pending de una instancia Running ligada
    /// a la tarea) esta ruteado al usuario: asignado directo, o (sin reclamar y nodo Task) el usuario
    /// es candidato de la policy del nodo. La candidatura por cargo se resuelve en memoria via
    /// INodeAssigneeResolver (traversal del organigrama, no SQL); se cachea por nodo.
    /// </summary>
    private async Task<IReadOnlyList<Guid>> GetRoutedTaskIdsAsync(IApplicationDbContext db, Guid me, CancellationToken cancellationToken)
    {
        var rows = await (
            from step in db.WorkflowStepHistories.AsNoTracking()
            where step.IsCurrent && step.Status == WorkflowStepStatus.Pending
            join instance in db.WorkflowInstances.AsNoTracking()
                on step.InstanceId equals instance.Id
            where instance.Status == WorkflowInstanceStatus.Running && instance.TaskItemId != null
            join node in db.WorkflowNodes.AsNoTracking()
                on step.NodeId equals node.Id
            select new
            {
                TaskItemId = instance.TaskItemId!.Value,
                step.AssignedToTenantUserId,
                NodeId = node.Id,
                node.NodeType
            }).ToListAsync(cancellationToken);

        if (rows.Count == 0) { return []; }

        var result = new HashSet<Guid>();
        // Candidatos por nodo EN LOTE (mata el N+1): los nodos Task sin reclamar se resuelven de una
        // sola vez (organigrama cargado una vez), no uno por uno recargando el organigrama cada vez.
        var unclaimedTaskNodeIds = rows
            .Where(r => r.AssignedToTenantUserId is null && r.NodeType == WorkflowNodeType.Task)
            .Select(r => r.NodeId)
            .Distinct()
            .ToList();
        var candidatesByNode = await _nodeAssignees.ResolveCandidatesForNodesAsync(unclaimedTaskNodeIds, cancellationToken);
        foreach (var r in rows)
        {
            if (r.AssignedToTenantUserId == me) { result.Add(r.TaskItemId); continue; }
            if (r.AssignedToTenantUserId is null && r.NodeType == WorkflowNodeType.Task)
            {
                if (candidatesByNode.TryGetValue(r.NodeId, out var candidates) && candidates.Contains(me))
                {
                    result.Add(r.TaskItemId);
                }
            }
        }
        return result.ToList();
    }

    /// <summary>Carga TenantUser + DisplayName del PlatformUser para los avatares.</summary>
    private async Task<Dictionary<Guid, ActivityBoardMemberDto>> LoadMemberInfosAsync(
        IApplicationDbContext db, IReadOnlyList<Guid> tenantUserIds, CancellationToken cancellationToken)
    {
        if (tenantUserIds.Count == 0) { return new Dictionary<Guid, ActivityBoardMemberDto>(); }
        var users = await db.TenantUsers.AsNoTracking()
            .Where(u => tenantUserIds.Contains(u.Id))
            .Select(u => new { u.Id, u.Email, u.PlatformUserId })
            .ToListAsync(cancellationToken);
        var platformIds = users.Select(u => u.PlatformUserId).Distinct().ToList();
        var displayNames = await db.PlatformUsers.AsNoTracking().IgnoreQueryFilters()
            .Where(p => platformIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, p => p.DisplayName ?? p.Email, cancellationToken);
        return users.ToDictionary(u => u.Id, u =>
        {
            var name = displayNames.TryGetValue(u.PlatformUserId, out var n) ? n : u.Email;
            return new ActivityBoardMemberDto(u.Id, MemberInitials.From(name), name);
        });
    }

    private static string? Normalize(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
