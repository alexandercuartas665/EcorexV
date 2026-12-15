using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;

namespace Ecorex.Application.Workflows;

/// <summary>
/// Ruta que seguira un flujo, SIN ejecutarlo: a donde llega al completar un paso y en que columna deja la
/// tarjeta. Comparte con <see cref="WorkflowEngine"/> la eleccion de aristas (<see cref="Outgoing"/>) y la
/// regla de que compuertas se resuelven solas, para que lo anunciado sea lo que el motor hace.
/// Puro: trabaja sobre el grafo ya cargado.
/// </summary>
public static class FlowRoutePreview
{
    /// <summary>Tope de nodos visitados (un flujo mal modelado puede ciclar entre compuertas).</summary>
    private const int MaxVisits = 200;

    /// <summary>Donde queda el flujo: un paso que espera atencion o un evento de fin.</summary>
    public sealed record Landing(WorkflowNode Node, bool IsEnd);

    /// <summary><paramref name="StageNode"/> = el ultimo nodo que mueve la tarjeta (null = no se mueve).</summary>
    public sealed record Route(IReadOnlyList<Landing> Landings, WorkflowNode? StageNode);

    /// <summary>
    /// Aristas a seguir desde un nodo completado. Compuerta exclusiva: la primera cuya condicion aplica al
    /// resultado; si ninguna, la rama sin condicion que se llama como el resultado; si ninguna, la primera sin
    /// condicion. Otros nodos: TODAS las salientes (ramas paralelas).
    /// </summary>
    public static IReadOnlyList<WorkflowEdge> Outgoing(
        WorkflowNode node, string? approvalResult,
        IReadOnlyDictionary<Guid, WorkflowNode> nodesById,
        IReadOnlyDictionary<Guid, List<WorkflowEdge>> edgesBySource)
    {
        IReadOnlyList<WorkflowEdge> outgoing = edgesBySource.TryGetValue(node.Id, out var list) ? list : [];
        if (node.NodeType != WorkflowNodeType.ExclusiveGateway)
        {
            return outgoing;
        }
        var chosen = WorkflowConditionEvaluator.SelectGatewayEdge(
            outgoing, e => e.ConditionExpression,
            e => !string.IsNullOrWhiteSpace(e.Name) ? e.Name
                : nodesById.TryGetValue(e.TargetNodeId, out var target) ? target.Name : null,
            approvalResult);
        return chosen is null ? [] : [chosen];
    }

    /// <summary>True si la compuerta tiene ENLACES DE DECISION (una regla de notificacion que emite un link
    /// publico /d/{token} por salida): decide el CLIENTE por el link y la compuerta ESPERA aunque no tenga
    /// asignacion humana. Tolera notify_json vacio o invalido.</summary>
    public static bool HasDecisionLinks(WorkflowNode node)
        => NodeNotifyConfig.Parse(node.NotifyJson).Reglas?.Any(r => r.EnlacesDecision is { Count: > 0 }) == true;

    /// <summary>Compuerta que se resuelve sola con el resultado que trae el paso anterior.</summary>
    public static bool IsAutomaticGateway(WorkflowNode node)
        => node.NodeType == WorkflowNodeType.ExclusiveGateway && !node.WaitsForHuman && !HasDecisionLinks(node);

    /// <summary>
    /// Simula completar <paramref name="from"/> con <paramref name="approvalResult"/>. Con
    /// <paramref name="chosenTargetNodeId"/> sigue solo esa salida (compuerta atendida: la persona elige destino).
    /// </summary>
    public static Route Simulate(
        WorkflowNode from, string? approvalResult,
        IReadOnlyDictionary<Guid, WorkflowNode> nodesById,
        IReadOnlyDictionary<Guid, List<WorkflowEdge>> edgesBySource,
        Guid? chosenTargetNodeId = null)
    {
        var landings = new List<Landing>();
        WorkflowNode? stageNode = null;
        var queue = new Queue<(WorkflowNode Node, string? Approval)>();
        queue.Enqueue((from, approvalResult));
        for (var visits = 0; queue.Count > 0 && visits < MaxVisits; visits++)
        {
            var (node, approval) = queue.Dequeue();
            var outgoing = visits == 0 && chosenTargetNodeId is Guid wanted
                ? (edgesBySource.TryGetValue(node.Id, out var all) ? all.Where(e => e.TargetNodeId == wanted).Take(1).ToList() : [])
                : Outgoing(node, approval, nodesById, edgesBySource);
            foreach (var edge in outgoing)
            {
                if (!nodesById.TryGetValue(edge.TargetNodeId, out var target)) { continue; }
                if (target.RestartNodeId is Guid restartId && nodesById.TryGetValue(restartId, out var restart))
                {
                    target = restart;   // reinicio: en vez de continuar se abre un ciclo nuevo en ese nodo
                }
                else if (target.NodeType == WorkflowNodeType.EndEvent)
                {
                    landings.Add(new Landing(target, IsEnd: true));
                    if (target.TargetBoardId is not null) { stageNode = target; }
                    continue;
                }

                if (target.NodeType == WorkflowNodeType.StartEvent)
                {
                    queue.Enqueue((target, null));
                }
                else if (IsAutomaticGateway(target))
                {
                    queue.Enqueue((target, approval));
                }
                else
                {
                    landings.Add(new Landing(target, IsEnd: false));
                    if (target.TargetBoardId is not null) { stageNode = target; }
                }
            }
        }
        return new Route(landings, stageNode);
    }
}
