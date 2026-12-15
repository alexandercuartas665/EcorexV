using Ecorex.Application.Common;
using Ecorex.Application.Organization;
using Ecorex.Application.Tenancy;
using Ecorex.Application.Workflows;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Ecorex.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Integration.Tests;

/// <summary>
/// Recorrido del lector movil (viene de / esta en / pasa a) sobre un flujo lineal de cuatro estados. Lo que se
/// anuncia debe ser lo que el motor hace, y solo avanza quien ve un tablero habilitado.
/// </summary>
public abstract class TaskStageJourneyTestsBase
{
    private readonly TenantIsolationDbFixture _fixture;

    protected TaskStageJourneyTestsBase(TenantIsolationDbFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task Flow_AnnouncedStage_IsWhereTheCardEndsUp_UntilTheEnd()
    {
        var s = await SeedAsync();
        var expected = new[] { "En Proceso", "Producto Terminado", "Entregado" };
        var previous = (string?)null;
        foreach (var next in expected)
        {
            var journey = await JourneyAsync(s, s.Operator);
            var target = Assert.Single(journey.Targets);
            Assert.Equal(next, target.Stage!.Name);
            Assert.False(target.GoesBack);
            Assert.Equal(next == "Entregado", target.EndsFlow);
            Assert.Equal(previous, journey.Previous?.Name);

            // El operario NO es responsable del paso: aun asi avanza (ve el tablero) y queda registrado.
            var done = await AdvanceAsync(s, journey.StepId!.Value, s.Operator);
            Assert.True(done.IsOk, done.Error);
            Assert.Equal(journey.Current.Name, done.Value!.FromStage);
            Assert.Equal(next, done.Value.ToStage);
            Assert.Equal(next == "Entregado", done.Value.FlowEnded);
            previous = journey.Current.Name;
        }

        var last = await JourneyAsync(s, s.Operator);
        Assert.Equal("Producto Terminado", last.Previous!.Name);
        Assert.Equal("operario@stage.test", last.PreviousMovedBy);
        Assert.Empty(last.Targets);
        Assert.Contains("termino", last.BlockReason);

        await using var ctx = _fixture.CreateContext(s.TenantId);
        var log = await ctx.TaskItemActivities.AsNoTracking().Where(a => a.TaskItemId == s.TaskId && a.Text.StartsWith("avanzo el paso")).ToListAsync();
        Assert.Equal(3, log.Count);
        Assert.All(log, a => Assert.Equal("operario@stage.test", a.ActorName));
    }

    [Fact]
    public async Task CardMovedByHandAhead_WarnsItGoesBack()
    {
        var s = await SeedAsync();
        await MoveByHandAsync(s, "Producto Terminado");

        var journey = await JourneyAsync(s, s.Operator);
        Assert.Equal("Recibido", journey.Previous!.Name);
        Assert.Equal("Producto Terminado", journey.Current.Name);
        var target = Assert.Single(journey.Targets);
        Assert.Equal("En Proceso", target.Stage!.Name);
        Assert.True(target.GoesBack);

        var done = await AdvanceAsync(s, journey.StepId!.Value, s.Operator);
        Assert.Equal("En Proceso", done.Value!.ToStage);
    }

    [Fact]
    public async Task OldTask_WithoutStoredPrevious_IsRebuiltFromTheLog()
    {
        var s = await SeedAsync();
        await using (var ctx = _fixture.CreateContext(s.TenantId))
        {
            ctx.TaskItemActivities.Add(new TaskItemActivity
            {
                TenantId = s.TenantId,
                TaskItemId = s.TaskId,
                Type = TaskActivityType.Action,
                ActorName = "Persona Uno",
                Text = "movio la tarea a la columna 'Entregado'"
            });
            await ctx.SaveChangesAsync();
            await ctx.TaskItems.Where(t => t.Id == s.TaskId)
                .ExecuteUpdateAsync(u => u.SetProperty(t => t.ColumnId, s.Columns["Entregado"]));
        }
        var journey = await JourneyAsync(s, s.Operator);
        Assert.Equal("Recibido", journey.Previous!.Name);
        Assert.Equal("Persona Uno", journey.PreviousMovedBy);
    }

    [Fact]
    public async Task Advance_IsRejected_WhenBoardIsNotForTheActor_OrNotEnabled_OrStepIsStale()
    {
        var s = await SeedAsync();
        var step = (await JourneyAsync(s, s.Operator)).StepId!.Value;

        await SetBoardAsync(s, b => b.MobileScanEnabled = false);
        Assert.False((await AdvanceAsync(s, step, s.Operator)).IsOk);

        await SetBoardAsync(s, b => { b.MobileScanEnabled = true; b.AllowedUserIdsJson = $"[\"{s.Responsible}\"]"; });
        Assert.False((await AdvanceAsync(s, step, s.Operator)).IsOk);
        Assert.False((await AdvanceAsync(s, step, null)).IsOk);

        Assert.True((await AdvanceAsync(s, step, s.Responsible)).IsOk);
        Assert.False((await AdvanceAsync(s, step, s.Responsible)).IsOk);   // el mismo paso otra vez

        // Desde OTRA empresa la tarea no existe.
        var other = await SeedAsync();
        await using var ctx = _fixture.CreateContext(other.TenantId);
        Assert.False((await Service(ctx, other).GetJourneyAsync(s.TaskId, other.Operator)).IsOk);
    }

    [Fact]
    public async Task Decision_IsOnlyForTheResponsible_AndEachRouteSaysItsStage()
    {
        var s = await SeedAsync(withDecision: true);
        var seen = await JourneyAsync(s, s.Operator);
        Assert.Equal([("Aprobado", "En Proceso"), ("Rechazado", "Entregado")],
            seen.Targets.OrderBy(t => t.Route).Select(t => (t.Route!, t.Stage!.Name)).ToArray());
        Assert.Contains("responsable@stage.test", seen.BlockReason);
        Assert.False((await AdvanceAsync(s, seen.StepId!.Value, s.Operator, "Aprobado")).IsOk);

        Assert.Null((await JourneyAsync(s, s.Responsible)).BlockReason);
        Assert.False((await AdvanceAsync(s, seen.StepId.Value, s.Responsible)).IsOk);   // sin elegir ruta
        var done = await AdvanceAsync(s, seen.StepId.Value, s.Responsible, "Rechazado");
        Assert.True(done.IsOk, done.Error);
        Assert.Equal("Entregado", done.Value!.ToStage);
        Assert.True(done.Value.FlowEnded);
    }

    [Fact]
    public async Task WithoutFlow_NextColumn_AndLastOneIsBlocked()
    {
        var s = await SeedAsync(withFlow: false);
        Assert.Equal("En Proceso", Assert.Single((await JourneyAsync(s, s.Operator)).Targets).Stage!.Name);
        await MoveByHandAsync(s, "Entregado");
        var last = await JourneyAsync(s, s.Operator);
        Assert.Empty(last.Targets);
        Assert.Contains("ultimo estado", last.BlockReason);
        Assert.Equal("Recibido", last.Previous!.Name);
    }

    // ---- Apoyo ----

    private TaskStageService Service(EcorexDbContext ctx, Seed s)
        => new(ctx, _fixture.CreateFactory(s.TenantId), Engine(ctx, s), new NodeAssigneeResolver(ctx));

    private static WorkflowEngine Engine(EcorexDbContext ctx, Seed s)
        => new(ctx, new TestTenant(s.TenantId), new NoOpWorkflowRuleHook(), new NoOpTaskBroadcaster());

    private async Task<TaskStageJourneyDto> JourneyAsync(Seed s, Guid? actor)
    {
        await using var ctx = _fixture.CreateContext(s.TenantId);
        var res = await Service(ctx, s).GetJourneyAsync(s.TaskId, actor);
        Assert.True(res.IsOk, res.Error);
        return res.Value!;
    }

    private async Task<TaskCoreResult<TaskStageAdvanceDto>> AdvanceAsync(Seed s, Guid stepId, Guid? actor, string? route = null)
    {
        await using var ctx = _fixture.CreateContext(s.TenantId);
        return await Service(ctx, s).AdvanceFlowAsync(s.TaskId, stepId, actor, route);
    }

    private async Task MoveByHandAsync(Seed s, string column)
    {
        await using var ctx = _fixture.CreateContext(s.TenantId);
        var task = await ctx.TaskItems.SingleAsync(t => t.Id == s.TaskId);
        task.ColumnId = s.Columns[column];
        await ctx.SaveChangesAsync();
    }

    private async Task SetBoardAsync(Seed s, Action<TaskBoard> change)
    {
        await using var ctx = _fixture.CreateContext(s.TenantId);
        change(await ctx.TaskBoards.SingleAsync(b => b.Id == s.BoardId));
        await ctx.SaveChangesAsync();
    }

    private async Task<Seed> SeedAsync(bool withFlow = true, bool withDecision = false)
    {
        var tenantId = Guid.CreateVersion7();
        await using (var root = _fixture.CreateContext(tenantId: null))
        {
            root.Tenants.Add(new Tenant { Id = tenantId, Name = "Recorrido movil" });
            await root.SaveChangesAsync();
        }
        await using var ctx = _fixture.CreateContext(tenantId);

        TenantUser User(string name)
        {
            var platform = new PlatformUser { Email = $"{name}-{tenantId:N}@stage.test", DisplayName = $"{name}@stage.test", EmailVerified = true, Status = PlatformUserStatus.Active };
            ctx.PlatformUsers.Add(platform);
            var user = new TenantUser { TenantId = tenantId, PlatformUserId = platform.Id, Email = platform.Email };
            ctx.TenantUsers.Add(user);
            return user;
        }
        var responsible = User("responsable");
        var op = User("operario");

        var board = new TaskBoard { TenantId = tenantId, Name = "Ordenes", Kind = TaskBoardKind.Activities, MobileScanEnabled = true };
        ctx.TaskBoards.Add(board);
        var columns = new[] { "Recibido", "En Proceso", "Producto Terminado", "Entregado" }
            .Select((name, i) => new TaskBoardColumn { TenantId = tenantId, BoardId = board.Id, Name = name, SortOrder = i }).ToList();
        ctx.TaskBoardColumns.AddRange(columns);
        var task = new TaskItem
        {
            TenantId = tenantId,
            Number = "T00001",
            Title = "Orden de prueba",
            Priority = TaskPriority.Medium,
            Status = TaskItemStatus.Active,
            BoardId = board.Id,
            ColumnId = columns[0].Id
        };
        ctx.TaskItems.Add(task);
        await ctx.SaveChangesAsync();

        var seed = new Seed(tenantId, responsible.Id, op.Id, board.Id, task.Id, columns.ToDictionary(c => c.Name, c => c.Id));
        if (!withFlow) { return seed; }

        var def = new WorkflowDefinition { TenantId = tenantId, ProcessCode = "FLW-STG", Name = "Orden", BpmnXml = "<xml/>", Version = 1, IsPublished = true };
        ctx.WorkflowDefinitions.Add(def);
        var number = 0;
        WorkflowNode N(string id, WorkflowNodeType type, int? column) => new()
        {
            TenantId = tenantId,
            DefinitionId = def.Id,
            BpmnElementId = id,
            Name = id,
            NodeType = type,
            StepNumber = ++number,
            AllowsAssignment = type == WorkflowNodeType.Task,
            TargetBoardId = column is null ? null : board.Id,
            TargetColumnId = column is int i ? columns[i].Id : null
        };
        WorkflowEdge E(WorkflowNode from, WorkflowNode to, string? name = null) => new()
        {
            TenantId = tenantId,
            DefinitionId = def.Id,
            SourceNodeId = from.Id,
            TargetNodeId = to.Id,
            Name = name,
            BpmnElementId = $"F_{Guid.NewGuid():N}"[..12]
        };
        var start = N("Inicio", WorkflowNodeType.StartEvent, null);
        var receive = N("Recibir", WorkflowNodeType.Task, 0);
        var make = N("Producir", WorkflowNodeType.Task, 1);
        var deliver = N("Entregar", WorkflowNodeType.Task, 2);
        var end = N("Fin", WorkflowNodeType.EndEvent, 3);
        ctx.WorkflowNodes.AddRange(start, receive, make, deliver, end);
        ctx.WorkflowEdges.AddRange(E(start, receive), E(make, deliver), E(deliver, end));
        if (withDecision)
        {
            var gateway = N("Decide", WorkflowNodeType.ExclusiveGateway, null);
            ctx.WorkflowNodes.Add(gateway);
            ctx.WorkflowEdges.AddRange(E(receive, gateway), E(gateway, make, "Aprobado"), E(gateway, end, "Rechazado"));
        }
        else
        {
            ctx.WorkflowEdges.Add(E(receive, make));
        }
        await ctx.SaveChangesAsync();

        var started = await Engine(ctx, seed).StartInstanceAsync(def.Id, task.Id);
        Assert.True(started.IsOk, started.Error);
        var step = await ctx.WorkflowStepHistories.SingleAsync(x => x.InstanceId == started.Value!.Id && x.NodeId == receive.Id);
        step.AssignedToTenantUserId = responsible.Id;
        await ctx.SaveChangesAsync();
        return seed;
    }

    private sealed record Seed(Guid TenantId, Guid Responsible, Guid Operator, Guid BoardId, Guid TaskId, Dictionary<string, Guid> Columns);

    private sealed class TestTenant(Guid? tenantId) : ITenantContext
    {
        public Guid? TenantId { get; } = tenantId;
        public Guid? UserId => null;
    }
}

/// <summary>Matriz dual, motor PostgreSQL.</summary>
public sealed class TaskStageJourneyTests_Postgres(PostgresTenantIsolationFixture fixture)
    : TaskStageJourneyTestsBase(fixture), IClassFixture<PostgresTenantIsolationFixture>;

/// <summary>Matriz dual, motor SQL Server (corre en CI).</summary>
public sealed class TaskStageJourneyTests_SqlServer(SqlServerTenantIsolationFixture fixture)
    : TaskStageJourneyTestsBase(fixture), IClassFixture<SqlServerTenantIsolationFixture>;
