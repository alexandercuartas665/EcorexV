using Ecorex.Application.Common;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Application.Tenancy;

/// <summary>
/// Una tarea enlazada por un SALTO de flujo (ADR-0076). StageName es la columna donde va; CanOpen = el usuario tiene
/// acceso a su tablero (si no, solo ve numero y estado). EndNodeId es el fin que la creo, si se alcanzo en esta instancia.
/// </summary>
public sealed record TaskFlowLinkDto(
    Guid TaskId, string Number, string Title, TaskItemStatus Status, bool IsArchived,
    Guid? BoardId, string? BoardName, string? StageName, bool CanOpen, Guid? EndNodeId = null);

/// <summary>
/// Continuidad de una tarea: las que creo en otro flujo, la tarea de la que viene y los enlaces fijos al modulo que la creo.
/// </summary>
public sealed record TaskFlowLinksDto(
    IReadOnlyList<TaskFlowLinkDto> Next, TaskFlowLinkDto? Origin, IReadOnlyList<TaskModuleLinkDto> Modules)
{
    public static readonly TaskFlowLinksDto Empty = new([], null, []);
}

public interface ITaskFlowLinkService
{
    /// <summary>Tareas enlazadas a esta por el salto de un flujo a otro, vistas por el usuario indicado.</summary>
    Task<TaskFlowLinksDto> GetAsync(Guid taskId, Guid? actorTenantUserId, CancellationToken cancellationToken = default);
}

/// <summary>
/// Lee el enlace que ya deja el salto (ParentId), asi que sirve para las tareas creadas antes de existir esta vista.
/// Distingue la tarea del salto de una subtarea manual o de una copia.
/// </summary>
public sealed class TaskFlowLinkService : ITaskFlowLinkService
{
    private readonly IApplicationDbContextFactory _dbFactory;

    public TaskFlowLinkService(IApplicationDbContextFactory dbFactory) => _dbFactory = dbFactory;

    public async Task<TaskFlowLinksDto> GetAsync(Guid taskId, Guid? actorTenantUserId, CancellationToken cancellationToken = default)
    {
        await using var db = _dbFactory.Create();
        var task = await db.TaskItems.AsNoTracking().FirstOrDefaultAsync(t => t.Id == taskId, cancellationToken);
        if (task is null) { return TaskFlowLinksDto.Empty; }

        var children = await db.TaskItems.AsNoTracking()
            .Where(t => t.ParentId == taskId && t.WorkflowInstanceId != null)
            .OrderBy(t => t.CreatedAt)
            .ToListAsync(cancellationToken);
        var next = new List<TaskFlowLinkDto>();
        foreach (var (child, endNodeId) in await FilterJumpsAsync(db, task, children, cancellationToken))
        {
            next.Add(await ToLinkAsync(db, child, endNodeId, actorTenantUserId, cancellationToken));
        }

        TaskFlowLinkDto? origin = null;
        if (task.ParentId is Guid parentId && task.WorkflowInstanceId is not null)
        {
            var parent = await db.TaskItems.AsNoTracking().FirstOrDefaultAsync(t => t.Id == parentId, cancellationToken);
            if (parent is not null && (await FilterJumpsAsync(db, parent, [task], cancellationToken)).Count > 0)
            {
                origin = await ToLinkAsync(db, parent, null, actorTenantUserId, cancellationToken);
            }
        }
        return new TaskFlowLinksDto(next, origin, await TaskModuleLinks.LoadAsync(db, taskId, cancellationToken));
    }

    /// <summary>
    /// Deja solo las hijas nacidas de un salto: corren el proceso al que apunta un fin del padre (por ProcessCode, igual
    /// que ChildTaskStarter, porque el destino se re-publica) o llevan la doble marca ParentId + SourceTaskId.
    /// </summary>
    private static async Task<List<(TaskItem Child, Guid? EndNodeId)>> FilterJumpsAsync(
        IApplicationDbContext db, TaskItem parent, IReadOnlyList<TaskItem> children, CancellationToken cancellationToken)
    {
        var result = new List<(TaskItem, Guid?)>();
        if (children.Count == 0) { return result; }

        var instanceIds = children.Select(c => c.WorkflowInstanceId!.Value).ToList();
        if (parent.WorkflowInstanceId is Guid parentInstance) { instanceIds.Add(parentInstance); }
        var definitionByInstance = await db.WorkflowInstances.AsNoTracking()
            .Where(i => instanceIds.Contains(i.Id))
            .ToDictionaryAsync(i => i.Id, i => i.DefinitionId, cancellationToken);

        var ends = new List<(Guid NodeId, Guid TargetId)>();
        var reached = new HashSet<Guid>();
        if (parent.WorkflowInstanceId is Guid pid && definitionByInstance.TryGetValue(pid, out var parentDefinition))
        {
            ends = (await db.WorkflowNodes.AsNoTracking()
                    .Where(n => n.DefinitionId == parentDefinition && n.JumpToDefinitionId != null)
                    .OrderBy(n => n.StepNumber)
                    .Select(n => new { n.Id, Target = n.JumpToDefinitionId!.Value })
                    .ToListAsync(cancellationToken))
                .Select(n => (n.Id, n.Target)).ToList();
            var endIds = ends.Select(e => e.NodeId).ToList();
            reached = (await db.WorkflowStepHistories.AsNoTracking()
                .Where(s => s.InstanceId == pid && s.Status == WorkflowStepStatus.Completed && endIds.Contains(s.NodeId))
                .Select(s => s.NodeId)
                .ToListAsync(cancellationToken)).ToHashSet();
        }

        var definitionIds = definitionByInstance.Values.Concat(ends.Select(e => e.TargetId)).Distinct().ToList();
        var processByDefinition = await db.WorkflowDefinitions.AsNoTracking()
            .Where(d => definitionIds.Contains(d.Id))
            .ToDictionaryAsync(d => d.Id, d => d.ProcessCode, cancellationToken);

        foreach (var child in children)
        {
            var process = definitionByInstance.TryGetValue(child.WorkflowInstanceId!.Value, out var definitionId)
                ? processByDefinition.GetValueOrDefault(definitionId) : null;
            var matching = ends
                .Where(e => process is not null && processByDefinition.GetValueOrDefault(e.TargetId) == process)
                .Select(e => e.NodeId).ToList();
            if (matching.Count == 0 && child.SourceTaskId != parent.Id) { continue; }
            var endNode = matching.Where(reached.Contains).Select(id => (Guid?)id).FirstOrDefault();
            result.Add((child, endNode));
        }
        return result;
    }

    private static async Task<TaskFlowLinkDto> ToLinkAsync(
        IApplicationDbContext db, TaskItem task, Guid? endNodeId, Guid? actorTenantUserId, CancellationToken cancellationToken)
    {
        var boardName = task.BoardId is Guid boardId
            ? await db.TaskBoards.AsNoTracking().Where(b => b.Id == boardId).Select(b => b.Name).FirstOrDefaultAsync(cancellationToken)
            : null;
        var stage = task.ColumnId is Guid columnId
            ? await db.TaskBoardColumns.AsNoTracking().Where(c => c.Id == columnId).Select(c => c.Name).FirstOrDefaultAsync(cancellationToken)
            : null;
        // Sin tablero no hay restriccion que aplicar.
        var canOpen = task.BoardId is not Guid restricted
            || await TaskStageService.CanSeeAsync(db, task, restricted, actorTenantUserId, cancellationToken);
        return new TaskFlowLinkDto(task.Id, task.Number, task.Title, task.Status, task.IsArchived,
            task.BoardId, boardName, stage, canOpen, endNodeId);
    }
}
