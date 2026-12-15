using Ecorex.Application.Tenancy;
using Ecorex.Application.Workflows;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;

namespace Ecorex.Application.Tests;

/// <summary>Reglas puras del recorrido del lector movil: a donde llega el flujo y de donde venia la tarjeta.</summary>
public class TaskStageRulesTests
{
    private static readonly Guid Board = Guid.NewGuid();

    private static WorkflowNode Node(string name, WorkflowNodeType type = WorkflowNodeType.Task, bool moves = true, bool human = true) => new()
    {
        Id = Guid.NewGuid(),
        BpmnElementId = name,
        Name = name,
        NodeType = type,
        AllowsAssignment = human,
        TargetBoardId = moves ? Board : null,
        TargetColumnId = moves ? Guid.NewGuid() : null
    };

    private static WorkflowEdge Edge(WorkflowNode from, WorkflowNode to, string? name = null, string? condition = null) => new()
    {
        Id = Guid.NewGuid(),
        SourceNodeId = from.Id,
        TargetNodeId = to.Id,
        BpmnElementId = "f",
        Name = name,
        ConditionExpression = condition
    };

    private static FlowRoutePreview.Route Run(WorkflowNode from, string? approval, WorkflowNode[] nodes, WorkflowEdge[] edges, Guid? target = null)
        => FlowRoutePreview.Simulate(from, approval, nodes.ToDictionary(n => n.Id),
            edges.GroupBy(e => e.SourceNodeId).ToDictionary(g => g.Key, g => g.ToList()), target);

    [Fact]
    public void Linear_LandsOnNextStep()
    {
        var a = Node("A"); var b = Node("B"); var c = Node("C");
        var route = Run(a, null, [a, b, c], [Edge(a, b), Edge(b, c)]);
        Assert.Equal(b.Id, Assert.Single(route.Landings).Node.Id);
        Assert.Equal(b.Id, route.StageNode!.Id);
    }

    [Fact]
    public void AutomaticGateway_IsCrossed_WithTheChosenRoute()
    {
        var a = Node("A"); var gw = Node("GW", WorkflowNodeType.ExclusiveGateway, human: false);
        var yes = Node("Si"); var no = Node("No");
        var edges = new[] { Edge(a, gw), Edge(gw, yes, "Aprobado"), Edge(gw, no, "Rechazado") };
        Assert.Equal(yes.Id, Run(a, "Aprobado", [a, gw, yes, no], edges).StageNode!.Id);
        Assert.Equal(no.Id, Run(a, "Rechazado", [a, gw, yes, no], edges).StageNode!.Id);
    }

    [Fact]
    public void HumanGateway_Stops_AndItsOwnRouteIsFollowedByTarget()
    {
        var a = Node("A"); var gw = Node("GW", WorkflowNodeType.ExclusiveGateway); var b = Node("B"); var c = Node("C");
        var edges = new[] { Edge(a, gw), Edge(gw, b), Edge(gw, c) };
        Assert.Equal(gw.Id, Assert.Single(Run(a, null, [a, gw, b, c], edges).Landings).Node.Id);
        Assert.Equal(c.Id, Run(gw, null, [a, gw, b, c], edges, c.Id).StageNode!.Id);
    }

    [Fact]
    public void EndEvent_EndsFlow_AndMovesCardOnlyIfItHasStage()
    {
        var a = Node("A"); var end = Node("Fin", WorkflowNodeType.EndEvent, human: false);
        var withStage = Run(a, null, [a, end], [Edge(a, end)]);
        Assert.True(Assert.Single(withStage.Landings).IsEnd);
        Assert.Equal(end.Id, withStage.StageNode!.Id);

        end.TargetBoardId = null;
        Assert.Null(Run(a, null, [a, end], [Edge(a, end)]).StageNode);
    }

    [Fact]
    public void RestartNode_GoesBackToTheRestartTarget()
    {
        var a = Node("A"); var b = Node("B"); var restart = Node("Reinicio"); restart.RestartNodeId = a.Id;
        Assert.Equal(a.Id, Run(b, null, [a, b, restart], [Edge(a, b), Edge(b, restart)]).StageNode!.Id);
    }

    [Fact]
    public void GatewayCycle_DoesNotHang()
    {
        var a = Node("A"); var g1 = Node("G1", WorkflowNodeType.ExclusiveGateway, human: false); var g2 = Node("G2", WorkflowNodeType.ExclusiveGateway, human: false);
        Assert.Empty(Run(a, null, [a, g1, g2], [Edge(a, g1), Edge(g1, g2), Edge(g2, g1)]).Landings);
    }

    [Theory]
    [InlineData("movio la tarea a la columna 'En Proceso'", "En Proceso")]
    [InlineData("movio la tarea a la columna 'Perdida'. Motivo: precio", "Perdida")]
    [InlineData("comento algo", null)]
    [InlineData(null, null)]
    public void StageFromActivity_ReadsOnlyMoves(string? text, string? expected)
        => Assert.Equal(expected, TaskStageTimeline.StageFromActivity(text));

    private static TaskStageTimeline.Move M(int minute, string stage, string? actor = null)
        => new(new DateTimeOffset(2026, 1, 1, 8, minute, 0, TimeSpan.Zero), stage, actor);

    [Fact]
    public void Timeline_GivesPreviousStage_CollapsingRepeats()
    {
        // El flujo activo dos pasos en "Recibido" y luego la movieron a mano (llegan desordenados).
        var found = TaskStageTimeline.Resolve([M(9, "En Proceso", "Ana"), M(1, "Recibido"), M(5, "Recibido")], "En Proceso");
        Assert.Equal("Recibido", found!.Value.Previous);
        Assert.Equal("Ana", found.Value.Last.Actor);
    }

    [Fact]
    public void Timeline_SaysNothing_WhenItDoesNotMatchTheCard()
    {
        Assert.Null(TaskStageTimeline.Resolve([M(1, "Recibido"), M(2, "En Proceso")], "Entregado"));
        Assert.Null(TaskStageTimeline.Resolve([], "Entregado"));
        Assert.Null(TaskStageTimeline.Resolve([M(1, "Recibido")], "Recibido")!.Value.Previous);
    }
}
