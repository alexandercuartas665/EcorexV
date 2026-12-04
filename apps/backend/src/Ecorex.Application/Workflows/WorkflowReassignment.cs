using Ecorex.Application.Common;
using Ecorex.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Application.Workflows;

/// <summary>
/// Opcion de flujo "Permitir reasignar el flujo" (WorkflowDefinition.AllowTaskReassignment, ADR-0220).
/// Con la opcion activa, cambiar el encargado de la tarea traslada TAMBIEN el flujo:
/// (1) todos los pasos HUMANOS vigentes (IsCurrent + Pending; los de agente no) pasan al nuevo encargado,
/// sin la validacion de cargo del nodo; y (2) el nuevo encargado queda como responsable de la instancia
/// (StartedByTenantUserId), asi los pasos siguientes que heredan del iniciador (InheritStart) le llegan a el
/// y no al usuario anterior. Los nodos que resuelven por cargo o por campo de formulario siguen su
/// configuracion. Sin la opcion se conserva el comportamiento historico (solo el paso actual, con
/// validacion de cargo). NO llama SaveChanges: corre sobre el contexto rastreado del llamador.
/// </summary>
public static class WorkflowReassignment
{
    /// <summary>True si la definicion de la instancia tiene activa la opcion de reasignar.</summary>
    public static async Task<bool> AllowsAsync(
        IApplicationDbContext db, Guid? instanceId, CancellationToken cancellationToken = default)
    {
        if (instanceId is not Guid id) { return false; }
        return await db.WorkflowInstances.AsNoTracking()
            .Where(i => i.Id == id)
            .Join(db.WorkflowDefinitions.AsNoTracking(), i => i.DefinitionId, d => d.Id, (i, d) => d.AllowTaskReassignment)
            .FirstOrDefaultAsync(cancellationToken);
    }

    /// <summary>
    /// Traslada la instancia EN MARCHA al nuevo encargado. Devuelve cuantos pasos vigentes cambiaron de
    /// encargado, o null si la instancia no existe o no esta en marcha (no toca nada).
    /// </summary>
    public static async Task<int?> ApplyAsync(
        IApplicationDbContext db, Guid instanceId, Guid newTenantUserId, CancellationToken cancellationToken = default)
    {
        var instance = await db.WorkflowInstances.FirstOrDefaultAsync(i => i.Id == instanceId, cancellationToken);
        if (instance is null || instance.Status != WorkflowInstanceStatus.Running) { return null; }
        instance.StartedByTenantUserId = newTenantUserId;

        var steps = await db.WorkflowStepHistories
            .Where(s => s.InstanceId == instanceId && s.IsCurrent && s.Status == WorkflowStepStatus.Pending)
            .ToListAsync(cancellationToken);
        if (steps.Count == 0) { return 0; }
        var nodeIds = steps.Select(s => s.NodeId).Distinct().ToList();
        var agentNodeIds = (await db.WorkflowNodeAgents
            .Where(a => nodeIds.Contains(a.NodeId))
            .Select(a => a.NodeId)
            .ToListAsync(cancellationToken)).ToHashSet();

        var moved = 0;
        foreach (var step in steps)
        {
            if (agentNodeIds.Contains(step.NodeId) || step.AssignedToTenantUserId == newTenantUserId) { continue; }
            step.AssignedToTenantUserId = newTenantUserId;
            moved++;
        }
        return moved;
    }
}
