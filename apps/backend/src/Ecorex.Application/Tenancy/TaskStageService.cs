using System.Linq.Expressions;
using Ecorex.Application.Common;
using Ecorex.Application.Organization;
using Ecorex.Application.Scheduling;
using Ecorex.Application.Workflows;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Application.Tenancy;

/// <summary>
/// Recorrido de una tarjeta (viene de / esta en / pasa a) y avance del flujo desde el lector movil. El destino se
/// calcula con <see cref="FlowRoutePreview"/>, la misma regla de rutas que usa el motor.
/// </summary>
public sealed class TaskStageService : ITaskStageService
{
    private readonly IApplicationDbContext _db;
    private readonly IApplicationDbContextFactory _dbFactory;
    private readonly IWorkflowEngine _engine;
    private readonly INodeAssigneeResolver _assignees;

    public TaskStageService(
        IApplicationDbContext db, IApplicationDbContextFactory dbFactory,
        IWorkflowEngine engine, INodeAssigneeResolver assignees)
    {
        _db = db;
        _dbFactory = dbFactory;
        _engine = engine;
        _assignees = assignees;
    }

    private sealed record ColumnRow(Guid Id, Guid BoardId, string Name, string? Color, int SortOrder, string BoardName);

    public async Task<TaskCoreResult<TaskStageJourneyDto>> GetJourneyAsync(
        Guid taskId, Guid? actorTenantUserId, Guid? nodeId = null, CancellationToken cancellationToken = default)
    {
        await using var db = _dbFactory.Create();
        var task = await db.TaskItems.AsNoTracking().FirstOrDefaultAsync(t => t.Id == taskId, cancellationToken);
        if (task?.BoardId is not Guid boardId || task.ColumnId is not Guid columnId
            || !await CanSeeAsync(db, task, boardId, actorTenantUserId, cancellationToken))
        {
            return TaskCoreResult<TaskStageJourneyDto>.NotFound("Tarea no encontrada en el tablero.");
        }

        var columns = await LoadColumnsAsync(db, c => c.BoardId == boardId, cancellationToken);
        var current = columns.FirstOrDefault(c => c.Id == columnId);
        if (current is null)
        {
            return TaskCoreResult<TaskStageJourneyDto>.NotFound("Tarea no encontrada en el tablero.");
        }

        var tzId = await db.Tenants.AsNoTracking().Where(t => t.Id == task.TenantId)
            .Select(t => t.TimeZoneId).FirstOrDefaultAsync(cancellationToken);
        var tz = ScheduledJobRecurrence.ResolveTimeZone(tzId);

        var (previous, leftAt, movedBy) = await ResolvePreviousAsync(db, task, current, cancellationToken);
        var journey = new TaskStageJourneyDto(
            previous, leftAt is DateTimeOffset at ? TimeZoneInfo.ConvertTime(at, tz) : null, movedBy,
            new TaskStageDto(current.Name, current.Color), task.ColumnEnteredAt ?? task.CreatedAt,
            [], HasFlow: task.WorkflowInstanceId is not null);

        if (task.WorkflowInstanceId is Guid instanceId)
        {
            journey = await WithFlowTargetsAsync(db, journey, instanceId, current, actorTenantUserId, nodeId, cancellationToken);
        }
        else
        {
            var next = columns.SkipWhile(c => c.Id != current.Id).Skip(1).FirstOrDefault();
            journey = next is null
                ? journey with { BlockReason = "Ya esta en el ultimo estado del tablero." }
                : journey with { Targets = [new TaskStageTargetDto(null, new TaskStageDto(next.Name, next.Color), null, false, false, false)] };
        }
        return TaskCoreResult<TaskStageJourneyDto>.Ok(journey);
    }

    public async Task<TaskCoreResult<TaskStageAdvanceDto>> AdvanceFlowAsync(
        Guid taskId, Guid stepId, Guid? actorTenantUserId, string? route, CancellationToken cancellationToken = default)
    {
        // El tablero debe estar habilitado para el lector: la puerta no es solo de la pantalla.
        var enabled = await _db.TaskItems.AsNoTracking()
            .AnyAsync(t => t.Id == taskId && t.Board != null && t.Board.MobileScanEnabled && !t.Board.IsArchived, cancellationToken);
        if (!enabled)
        {
            return TaskCoreResult<TaskStageAdvanceDto>.Invalid("El tablero de la tarea no esta habilitado para el lector movil.");
        }
        var stepNodeId = await _db.WorkflowStepHistories.AsNoTracking()
            .Where(s => s.Id == stepId).Select(s => s.NodeId).FirstOrDefaultAsync(cancellationToken);

        var found = await GetJourneyAsync(taskId, actorTenantUserId, stepNodeId, cancellationToken);
        if (!found.IsOk || found.Value is not { } journey)
        {
            return TaskCoreResult<TaskStageAdvanceDto>.NotFound(found.Error ?? "Tarea no encontrada en el tablero.");
        }
        if (journey.StepId != stepId)
        {
            return TaskCoreResult<TaskStageAdvanceDto>.Invalid("El paso ya no esta vigente: alguien lo avanzo. Vuelve a leer el codigo.");
        }
        if (journey.BlockReason is string reason)
        {
            return TaskCoreResult<TaskStageAdvanceDto>.Invalid(reason);
        }
        var wanted = Blank(route);
        if (journey.Targets.Any(t => t.Route is not null) && !journey.Targets.Any(t => t.Route == wanted))
        {
            return TaskCoreResult<TaskStageAdvanceDto>.Invalid("Elige la ruta del proceso para avanzar.");
        }

        var task = await _db.TaskItems.AsNoTracking().Where(t => t.Id == taskId)
            .Select(t => new { t.TenantId, t.BoardId, t.WorkflowInstanceId }).FirstAsync(cancellationToken);
        var instanceId = task.WorkflowInstanceId!.Value;
        if (await _db.FormFlowLinks.AsNoTracking().AnyAsync(l => l.WorkflowInstanceId == instanceId
                && l.WorkflowNodeId == stepNodeId && l.Status == FormFlowLinkStatus.Pending, cancellationToken))
        {
            return TaskCoreResult<TaskStageAdvanceDto>.Invalid("Este paso tiene un formulario por diligenciar.");
        }

        // Compuerta atendida: se elige por DESTINO (sus ramas pueden no tener condicion ni nombre).
        var gatewayTarget = wanted is null ? null : await FindOwnRouteTargetAsync(_db, stepNodeId, wanted, cancellationToken);
        var res = gatewayTarget is Guid targetNodeId
            ? await _engine.ChooseGatewayRouteAsync(instanceId, stepId, targetNodeId, actorTenantUserId, cancellationToken: cancellationToken)
            : await _engine.CompleteStepAsync(instanceId, stepId, actorTenantUserId, wanted, cancellationToken: cancellationToken);
        if (res.Status == WorkflowEngineStatus.ReasonRequired)
        {
            // El lector no tiene donde escribir el motivo (ADR-0267).
            return TaskCoreResult<TaskStageAdvanceDto>.Invalid($"{res.Error} Hazlo desde el detalle de la tarea.");
        }
        // StuckDetected: el paso SI se cerro (lo que topo el limite fue la cascada de adelante).
        if (res.Status is not (WorkflowEngineStatus.Ok or WorkflowEngineStatus.StuckDetected))
        {
            return TaskCoreResult<TaskStageAdvanceDto>.Invalid(res.Error ?? "No se pudo avanzar el paso.");
        }

        // Lo que de verdad paso, leido de la BD (no lo previsto).
        var after = await _db.TaskItems.AsNoTracking().Where(t => t.Id == taskId)
            .Select(t => new { Stage = t.Column == null ? null : t.Column.Name, t.BoardId, Board = t.Board == null ? null : t.Board.Name })
            .FirstAsync(cancellationToken);
        var to = after.Stage ?? journey.Current.Name;
        if (after.BoardId != task.BoardId && after.Board is not null) { to = $"{to} ({after.Board})"; }

        var platformUserId = await _db.TenantUsers.AsNoTracking().Where(u => u.Id == actorTenantUserId)
            .Select(u => (Guid?)u.PlatformUserId).FirstOrDefaultAsync(cancellationToken);
        var names = await LoadUserNamesAsync(_db, [actorTenantUserId!.Value], cancellationToken);
        _db.TaskItemActivities.Add(new TaskItemActivity
        {
            TenantId = task.TenantId,
            TaskItemId = taskId,
            Type = TaskActivityType.Action,
            ActorUserId = platformUserId,
            ActorName = names.GetValueOrDefault(actorTenantUserId.Value) ?? "Lector movil",
            Text = $"avanzo el paso '{journey.StepName}' con el lector movil: {journey.Current.Name} -> {to}"
        });
        await _db.SaveChangesAsync(cancellationToken);

        return TaskCoreResult<TaskStageAdvanceDto>.Ok(new TaskStageAdvanceDto(
            journey.Current.Name, to, res.Value?.Status == WorkflowInstanceStatus.Completed));
    }

    // ---- Destino segun el flujo ----

    private async Task<TaskStageJourneyDto> WithFlowTargetsAsync(
        IApplicationDbContext db, TaskStageJourneyDto journey, Guid instanceId, ColumnRow current,
        Guid? actorTenantUserId, Guid? nodeId, CancellationToken cancellationToken)
    {
        var instance = await db.WorkflowInstances.AsNoTracking().Where(i => i.Id == instanceId)
            .Select(i => new { i.DefinitionId, i.Status }).FirstOrDefaultAsync(cancellationToken);
        var steps = await db.WorkflowStepHistories.AsNoTracking()
            .Where(s => s.InstanceId == instanceId && s.IsCurrent && s.Status == WorkflowStepStatus.Pending)
            .OrderBy(s => s.CycleIndex).ThenBy(s => s.CreatedAt)
            .Select(s => new { s.Id, s.NodeId, s.AssignedToTenantUserId })
            .ToListAsync(cancellationToken);
        if (instance is null || instance.Status != WorkflowInstanceStatus.Running || steps.Count == 0)
        {
            return journey with
            {
                BlockReason = instance?.Status == WorkflowInstanceStatus.Completed
                    ? "El proceso ya termino."
                    : "El proceso no tiene un paso pendiente para avanzar."
            };
        }

        // Grafo en el MISMO orden que lo carga el motor: de ese orden depende que rama gana en una compuerta.
        var nodesById = (await db.WorkflowNodes.AsNoTracking().Where(n => n.DefinitionId == instance.DefinitionId)
            .OrderBy(n => n.StepNumber).ToListAsync(cancellationToken)).ToDictionary(n => n.Id);
        var edges = await db.WorkflowEdges.AsNoTracking().Where(e => e.DefinitionId == instance.DefinitionId)
            .OrderBy(e => e.CreatedAt).ToListAsync(cancellationToken);
        var edgesBySource = edges.GroupBy(e => e.SourceNodeId).ToDictionary(g => g.Key, g => g.ToList());

        var stepNodeIds = steps.Select(s => s.NodeId).ToList();
        var agentNodeIds = await db.WorkflowNodeAgents.AsNoTracking().Where(a => stepNodeIds.Contains(a.NodeId))
            .Select(a => a.NodeId).ToListAsync(cancellationToken);

        // Con ramas en paralelo: el paso pedido; si no, el mio; si no, uno que atienda una persona.
        var step = steps.FirstOrDefault(s => s.NodeId == nodeId)
            ?? steps.FirstOrDefault(s => actorTenantUserId is not null && s.AssignedToTenantUserId == actorTenantUserId)
            ?? steps.FirstOrDefault(s => !agentNodeIds.Contains(s.NodeId) && !FlowRoutePreview.HasDecisionLinks(nodesById[s.NodeId]))
            ?? steps[0];
        var node = nodesById[step.NodeId];
        var responsible = false;
        if (actorTenantUserId is Guid me)
        {
            if (step.AssignedToTenantUserId is Guid assignee) { responsible = assignee == me; }
            else if (!agentNodeIds.Contains(node.Id) && !FlowRoutePreview.HasDecisionLinks(node))
            {
                // Sin tomar: cualquiera de sus candidatos. Si el paso no tiene NINGUN responsable configurado lo atiende
                // quien vea el tablero; exigir uno que no existe dejaria la actividad sin salida.
                var candidates = await _assignees.ResolveCandidatesAsync(node.Id, cancellationToken);
                responsible = candidates.Count == 0 || candidates.Contains(me);
            }
        }

        var routes = BuildRoutes(node, nodesById, edges, edgesBySource);
        var stageBoardIds = routes.Select(r => r.Route.StageNode?.TargetBoardId).OfType<Guid>().Distinct().ToList();
        var stageColumns = await LoadColumnsAsync(db, c => stageBoardIds.Contains(c.BoardId), cancellationToken);
        var landingIds = routes.SelectMany(r => r.Route.Landings).Where(l => !l.IsEnd).Select(l => l.Node.Id).Distinct().ToList();
        var autonomousNodeIds = await db.WorkflowNodeRules.AsNoTracking()
            .Where(r => r.IsAutonomous && landingIds.Contains(r.WorkflowNodeId))
            .Select(r => r.WorkflowNodeId).ToListAsync(cancellationToken);

        var targets = routes.Select(r =>
        {
            var stage = StageOf(r.Route.StageNode, stageColumns);
            var sameBoard = stage?.BoardId == current.BoardId;
            var waiting = r.Route.Landings.Where(l => !l.IsEnd).Select(l => l.Node).ToList();
            return new TaskStageTargetDto(
                r.Name,
                stage is null || stage.Id == current.Id ? null : new TaskStageDto(stage.Name, stage.Color, sameBoard ? null : stage.BoardName),
                waiting.Count == 0 ? null : string.Join(", ", waiting.Select(n => n.Name ?? n.BpmnElementId).Distinct()),
                // El flujo termina cuando no queda ningun paso vigente, ni de esta rama ni de otra en paralelo.
                EndsFlow: waiting.Count == 0 && steps.Count == 1,
                GoesBack: sameBoard && stage!.SortOrder < current.SortOrder,
                MayAutoAdvance: waiting.Any(n => autonomousNodeIds.Contains(n.Id)));
        }).ToList();

        string? block = null;
        if (actorTenantUserId is null)
        {
            block = "Tu usuario no pertenece a esta empresa: no puedes avanzar el proceso.";
        }
        else if (!responsible)
        {
            if (agentNodeIds.Contains(node.Id)) { block = "Este paso lo esta atendiendo un agente de IA."; }
            else if (FlowRoutePreview.HasDecisionLinks(node)) { block = "Este paso espera la decision del cliente por su enlace."; }
            else if (targets.Any(t => t.Route is not null))
            {
                var name = step.AssignedToTenantUserId is Guid id
                    ? (await LoadUserNamesAsync(db, [id], cancellationToken)).GetValueOrDefault(id) : null;
                block = $"Este paso pide una decision y solo la toma su responsable{(name is null ? "" : $" ({name})")}.";
            }
        }

        return journey with
        {
            Targets = targets,
            StepId = step.Id,
            StepName = node.Name ?? node.BpmnElementId,
            IsResponsible = responsible,
            BlockReason = block
        };
    }

    /// <summary>Rutas posibles del paso: las propias si ES una compuerta atendida; si no, las de la compuerta
    /// automatica de adelante; y si no hay nada que decidir, una sola sin nombre.</summary>
    private static List<(string? Name, FlowRoutePreview.Route Route)> BuildRoutes(
        WorkflowNode node, Dictionary<Guid, WorkflowNode> nodesById, List<WorkflowEdge> edges,
        Dictionary<Guid, List<WorkflowEdge>> edgesBySource)
    {
        var routes = new List<(string? Name, FlowRoutePreview.Route Route)>();
        if (node.NodeType == WorkflowNodeType.ExclusiveGateway)
        {
            foreach (var edge in edgesBySource.GetValueOrDefault(node.Id) ?? [])
            {
                var name = RouteName(edge, nodesById);
                if (routes.Any(r => r.Name == name)) { continue; }
                routes.Add((name, FlowRoutePreview.Simulate(node, Blank(edge.Name), nodesById, edgesBySource, edge.TargetNodeId)));
            }
            return routes;
        }

        var gateways = nodesById.Values.Where(FlowRoutePreview.IsAutomaticGateway).Select(n => n.Id).ToHashSet();
        var (_, options) = WorkflowInboxProjection.ResolveGatewayAhead(node.Id,
            edges.Select(e => new WorkflowInboxProjection.EdgeRow(e.SourceNodeId, e.TargetNodeId, e.Name)).ToList(), gateways);
        foreach (var option in options)
        {
            routes.Add((option, FlowRoutePreview.Simulate(node, option, nodesById, edgesBySource)));
        }
        if (routes.Count == 0) { routes.Add((null, FlowRoutePreview.Simulate(node, null, nodesById, edgesBySource))); }
        return routes;
    }

    /// <summary>Columna donde el motor deja la tarjeta: la fija del nodo o la primera de su tablero.</summary>
    private static ColumnRow? StageOf(WorkflowNode? node, List<ColumnRow> columns)
        => node?.TargetBoardId is not Guid boardId ? null
            : node.TargetColumnId is Guid fixedColumn
                ? columns.FirstOrDefault(c => c.Id == fixedColumn)
                : columns.FirstOrDefault(c => c.BoardId == boardId);

    private static string RouteName(WorkflowEdge edge, Dictionary<Guid, WorkflowNode> nodesById)
        => Blank(edge.Name)
            ?? (nodesById.TryGetValue(edge.TargetNodeId, out var target) ? Blank(target.Name) ?? target.BpmnElementId : "Continuar");

    private static async Task<Guid?> FindOwnRouteTargetAsync(IApplicationDbContext db, Guid nodeId, string route, CancellationToken cancellationToken)
    {
        if (!await db.WorkflowNodes.AsNoTracking().AnyAsync(n => n.Id == nodeId && n.NodeType == WorkflowNodeType.ExclusiveGateway, cancellationToken))
        {
            return null;
        }
        var edges = await db.WorkflowEdges.AsNoTracking().Where(e => e.SourceNodeId == nodeId)
            .OrderBy(e => e.CreatedAt).ToListAsync(cancellationToken);
        var targetIds = edges.Select(e => e.TargetNodeId).ToList();
        var targets = await db.WorkflowNodes.AsNoTracking().Where(n => targetIds.Contains(n.Id)).ToDictionaryAsync(n => n.Id, cancellationToken);
        return edges.FirstOrDefault(e => RouteName(e, targets) == route)?.TargetNodeId;
    }

    // ---- De donde venia ----

    private static async Task<(TaskStageDto? Previous, DateTimeOffset? LeftAt, string? MovedBy)> ResolvePreviousAsync(
        IApplicationDbContext db, TaskItem task, ColumnRow current, CancellationToken cancellationToken)
    {
        var resolved = TaskStageTimeline.Resolve(await LoadMovesAsync(db, task, cancellationToken), current.Name);
        if (task.PreviousColumnId is Guid previousId && previousId != current.Id)
        {
            var stored = (await LoadColumnsAsync(db, c => c.Id == previousId, cancellationToken)).FirstOrDefault();
            if (stored is not null)
            {
                // La persona solo si la bitacora cuenta el MISMO movimiento; si no, se omite.
                var sameMove = string.Equals(resolved?.Previous, stored.Name, StringComparison.OrdinalIgnoreCase);
                return (new TaskStageDto(stored.Name, stored.Color, stored.BoardId == current.BoardId ? null : stored.BoardName),
                    task.ColumnEnteredAt ?? resolved?.Last.At, sameMove ? resolved?.Last.Actor : null);
            }
        }
        if (resolved?.Previous is not string name) { return (null, null, null); }
        var color = await db.TaskBoardColumns.AsNoTracking()
            .Where(c => c.BoardId == current.BoardId && c.Name == name).Select(c => c.Color).FirstOrDefaultAsync(cancellationToken);
        return (new TaskStageDto(name, color), resolved.Value.Last.At, resolved.Value.Last.Actor);
    }

    /// <summary>Movimientos a mano (bitacora) + los que hizo el flujo al activar cada paso con destino en un tablero.</summary>
    private static async Task<List<TaskStageTimeline.Move>> LoadMovesAsync(IApplicationDbContext db, TaskItem task, CancellationToken cancellationToken)
    {
        var moves = new List<TaskStageTimeline.Move>();
        var activities = await db.TaskItemActivities.AsNoTracking()
            .Where(a => a.TaskItemId == task.Id && (a.Text.StartsWith("movio la tarea") || a.Text.StartsWith("agrego la tarea al tablero")))
            .Select(a => new { a.CreatedAt, a.Text, a.ActorName })
            .ToListAsync(cancellationToken);
        foreach (var a in activities)
        {
            if (TaskStageTimeline.StageFromActivity(a.Text) is string stage)
            {
                moves.Add(new TaskStageTimeline.Move(a.CreatedAt, stage, a.ActorName));
            }
        }
        if (task.WorkflowInstanceId is not Guid instanceId) { return moves; }

        var steps = await db.WorkflowStepHistories.AsNoTracking().Where(s => s.InstanceId == instanceId)
            .Join(db.WorkflowNodes.AsNoTracking(), s => s.NodeId, n => n.Id, (s, n) => new { Step = s, Node = n })
            .ToListAsync(cancellationToken);
        var boardIds = steps.Select(s => s.Node.TargetBoardId).OfType<Guid>().Distinct().ToList();
        if (boardIds.Count == 0) { return moves; }
        var columns = await LoadColumnsAsync(db, c => boardIds.Contains(c.BoardId), cancellationToken);
        var names = await LoadUserNamesAsync(db,
            steps.Select(s => s.Step.ExecutedByTenantUserId).OfType<Guid>().Distinct().ToList(), cancellationToken);
        foreach (var s in steps)
        {
            // Los que el motor completa de paso (inicio, compuerta automatica) no mueven la tarjeta.
            if (s.Node.NodeType == WorkflowNodeType.StartEvent || FlowRoutePreview.IsAutomaticGateway(s.Node)
                || StageOf(s.Node, columns) is not { } column)
            {
                continue;
            }
            // Lo activo quien cerro el paso anterior, en el mismo guardado.
            var by = steps
                .Where(p => p.Step.Id != s.Step.Id && p.Step.ExecutedByTenantUserId is not null
                    && p.Step.CompletedAt is DateTimeOffset done && (s.Step.CreatedAt - done).Duration() < TimeSpan.FromSeconds(30))
                .OrderByDescending(p => p.Step.CompletedAt)
                .Select(p => p.Step.ExecutedByTenantUserId).FirstOrDefault();
            moves.Add(new TaskStageTimeline.Move(s.Step.CreatedAt, column.Name, by is Guid userId ? names.GetValueOrDefault(userId) : null));
        }
        return moves;
    }

    // ---- Comunes ----

    /// <summary>Mismas reglas del tablero: restringido a usuarios, y "solo mis tareas" si hay alcance por usuario.</summary>
    internal static async Task<bool> CanSeeAsync(IApplicationDbContext db, TaskItem task, Guid boardId, Guid? actorTenantUserId, CancellationToken cancellationToken)
    {
        var board = await db.TaskBoards.AsNoTracking().Where(b => b.Id == boardId)
            .Select(b => new { b.AllowedUserIdsJson, b.SeeAllUserIdsJson }).FirstOrDefaultAsync(cancellationToken);
        if (board is null) { return false; }
        var role = await db.TenantUsers.AsNoTracking().Where(u => u.Id == actorTenantUserId)
            .Select(u => (TenantRole?)u.TenantRole).FirstOrDefaultAsync(cancellationToken);
        if (role is TenantRole.Owner or TenantRole.Admin) { return true; }
        if (!ActivityBoardService.IsBoardVisibleTo(board.AllowedUserIdsJson, actorTenantUserId)) { return false; }
        var seeAll = ActivityBoardService.ParseUserIds(board.SeeAllUserIdsJson);
        if (seeAll.Count == 0) { return true; }
        if (actorTenantUserId is not Guid me) { return false; }
        if (seeAll.Contains(me) || task.AssigneeTenantUserId is null || task.AssigneeTenantUserId == me) { return true; }
        return await db.TaskItemAssignments.AsNoTracking().AnyAsync(a => a.TaskItemId == task.Id && a.TenantUserId == me, cancellationToken)
            || (task.WorkflowInstanceId is Guid instanceId && await db.WorkflowStepHistories.AsNoTracking()
                .AnyAsync(s => s.InstanceId == instanceId && s.IsCurrent && s.AssignedToTenantUserId == me, cancellationToken));
    }

    private static async Task<List<ColumnRow>> LoadColumnsAsync(
        IApplicationDbContext db, Expression<Func<TaskBoardColumn, bool>> filter, CancellationToken cancellationToken)
        => await db.TaskBoardColumns.AsNoTracking().Where(filter)
            .OrderBy(c => c.SortOrder).ThenBy(c => c.Name)
            .Select(c => new ColumnRow(c.Id, c.BoardId, c.Name, c.Color, c.SortOrder, c.Board!.Name))
            .ToListAsync(cancellationToken);

    private static async Task<Dictionary<Guid, string>> LoadUserNamesAsync(IApplicationDbContext db, List<Guid> tenantUserIds, CancellationToken cancellationToken)
        => tenantUserIds.Count == 0 ? [] : await db.TenantUsers.AsNoTracking().Where(u => tenantUserIds.Contains(u.Id))
            .Select(u => new { u.Id, Name = db.PlatformUsers.Where(p => p.Id == u.PlatformUserId).Select(p => p.DisplayName ?? p.Email).FirstOrDefault() ?? u.Email })
            .ToDictionaryAsync(u => u.Id, u => u.Name, cancellationToken);

    private static string? Blank(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
}
