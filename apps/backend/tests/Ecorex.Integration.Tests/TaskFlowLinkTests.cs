using Ecorex.Application.Common;
using Ecorex.Application.Tenancy;
using Ecorex.Application.Workflows;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Ecorex.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Integration.Tests;

/// <summary>
/// Enlace entre la tarea que termina un flujo y la que ese fin crea en otro (salto, ADR-0076): se ve en ambos sentidos,
/// colgado del fin alcanzado, sin confundirlo con subtareas ni copias, y respetando los tableros restringidos.
/// </summary>
public abstract class TaskFlowLinkTestsBase
{
    private const string FlowXml = """
        <bpmn:definitions xmlns:bpmn="http://www.omg.org/spec/BPMN/20100524/MODEL"
                          id="enlace" targetNamespace="http://ecorex.local/bpmn">
          <bpmn:process id="P_Enlace">
            <bpmn:startEvent id="Start_1" name="Inicio" />
            <bpmn:task id="Task_1" name="Trabajo" />
            <bpmn:endEvent id="End_Si" name="Cliente decide comprar" />
            <bpmn:sequenceFlow id="F1" sourceRef="Start_1" targetRef="Task_1" />
            <bpmn:sequenceFlow id="F2" sourceRef="Task_1" targetRef="End_Si" />
          </bpmn:process>
        </bpmn:definitions>
        """;

    private readonly TenantIsolationDbFixture _fixture;

    protected TaskFlowLinkTestsBase(TenantIsolationDbFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task Jump_IsLinkedBothWays_FromTheReachedEnd()
    {
        var seed = await SeedTenantAsync("Enlace A");
        await using var ctx = _fixture.CreateContext(seed.TenantId);
        var (parentId, childId, endId) = await SeedJumpAsync(ctx, seed, republishTarget: true);
        // Una subtarea manual y una copia de la misma tarea NO son la continuidad del flujo.
        await SeedTaskAsync(ctx, seed, "T00901", parentId, sourceId: null);
        await SeedTaskAsync(ctx, seed, "T00902", null, sourceId: parentId);
        var links = new TaskFlowLinkService(_fixture.CreateFactory(seed.TenantId));

        var parent = await links.GetAsync(parentId, seed.TenantUserId);
        var next = Assert.Single(parent.Next);
        Assert.Equal(childId, next.TaskId);
        Assert.Equal(endId, next.EndNodeId);
        Assert.True(next.CanOpen);
        Assert.Null(parent.Origin);

        var child = await links.GetAsync(childId, seed.TenantUserId);
        Assert.Empty(child.Next);
        Assert.Equal(parentId, child.Origin!.TaskId);
        Assert.Equal("T00900", child.Origin.Number);
    }

    [Fact]
    public async Task RestrictedBoard_ShowsNumberAndStage_ButCannotBeOpened()
    {
        var seed = await SeedTenantAsync("Enlace B");
        await using var ctx = _fixture.CreateContext(seed.TenantId);
        var (parentId, childId, _) = await SeedJumpAsync(ctx, seed, republishTarget: false);
        var board = new TaskBoard { TenantId = seed.TenantId, Name = "ORDENES DE TRABAJO" };
        var column = new TaskBoardColumn { TenantId = seed.TenantId, BoardId = board.Id, Name = "OT PENDIENTE" };
        ctx.TaskBoards.Add(board);
        ctx.TaskBoardColumns.Add(column);
        await ctx.SaveChangesAsync();
        await ctx.TaskItems.Where(t => t.Id == childId).ExecuteUpdateAsync(u => u
            .SetProperty(t => t.BoardId, board.Id).SetProperty(t => t.ColumnId, column.Id));
        await ctx.TenantUsers.Where(u => u.Id == seed.TenantUserId)
            .ExecuteUpdateAsync(u => u.SetProperty(x => x.TenantRole, TenantRole.Advisor));
        var links = new TaskFlowLinkService(_fixture.CreateFactory(seed.TenantId));

        async Task<TaskFlowLinkDto> VeAsync(Guid allowed)
        {
            var json = $"[\"{allowed}\"]";
            await ctx.TaskBoards.Where(b => b.Id == board.Id).ExecuteUpdateAsync(u => u.SetProperty(b => b.AllowedUserIdsJson, json));
            return Assert.Single((await links.GetAsync(parentId, seed.TenantUserId)).Next);
        }

        var denied = await VeAsync(Guid.CreateVersion7());
        Assert.False(denied.CanOpen);
        Assert.Equal("OT PENDIENTE", denied.StageName);
        Assert.Equal("ORDENES DE TRABAJO", denied.BoardName);
        Assert.False(string.IsNullOrEmpty(denied.Number));

        Assert.True((await VeAsync(seed.TenantUserId)).CanOpen);
    }

    [Fact]
    public async Task OtherTenant_SeesNothing()
    {
        var seed = await SeedTenantAsync("Enlace C");
        var other = await SeedTenantAsync("Enlace D");
        await using var ctx = _fixture.CreateContext(seed.TenantId);
        var (parentId, _, _) = await SeedJumpAsync(ctx, seed, republishTarget: false);

        var links = await new TaskFlowLinkService(_fixture.CreateFactory(other.TenantId)).GetAsync(parentId, other.TenantUserId);
        Assert.Empty(links.Next);
        Assert.Null(links.Origin);
    }

    [Fact]
    public async Task ModuleLink_IsShownOnlyInItsTaskAndTenant()
    {
        var seed = await SeedTenantAsync("Enlace E");
        var other = await SeedTenantAsync("Enlace F");
        await using var ctx = _fixture.CreateContext(seed.TenantId);
        var (taskId, otherTaskId, _) = await SeedJumpAsync(ctx, seed, republishTarget: false);
        ctx.ExternalTaskLinks.Add(new ExternalTaskLink
        {
            TenantId = seed.TenantId,
            Source = "modulo:pt",
            ExternalKey = "encargo:1",
            TaskItemId = taskId,
            MetadataJson = """{"enlace":"/pt-encargos?id=1","titulo":"Encargo PT-001"}"""
        });
        // Un registro de otro origen (la maqueta) no es un enlace de modulo.
        ctx.ExternalTaskLinks.Add(new ExternalTaskLink
        {
            TenantId = seed.TenantId,
            Source = "maqueta-x",
            ExternalKey = "1",
            TaskItemId = taskId,
            MetadataJson = """{"enlace":"/otra"}"""
        });
        await ctx.SaveChangesAsync();
        var links = new TaskFlowLinkService(_fixture.CreateFactory(seed.TenantId));

        Assert.Equal([new TaskModuleLinkDto("/pt-encargos?id=1", "Encargo PT-001")], (await links.GetAsync(taskId, seed.TenantUserId)).Modules);
        Assert.Empty((await links.GetAsync(otherTaskId, seed.TenantUserId)).Modules);
        Assert.Empty((await new TaskFlowLinkService(_fixture.CreateFactory(other.TenantId)).GetAsync(taskId, other.TenantUserId)).Modules);
    }

    // ---- Helpers ----

    /// <summary>Padre con su flujo terminado en un fin que salta, y la hija creada por el mismo servicio del motor.</summary>
    private static async Task<(Guid ParentId, Guid ChildId, Guid EndNodeId)> SeedJumpAsync(
        EcorexDbContext ctx, SeedData seed, bool republishTarget)
    {
        var tenant = new TestTenantContext(seed.TenantId, seed.PlatformUserId);
        var engine = new WorkflowEngine(ctx, tenant, new NoOpWorkflowRuleHook(), new NoOpTaskBroadcaster());

        var target = (await engine.ImportBpmnAsync(new ImportBpmnRequest("ENL-OT", "Ordenes de trabajo", FlowXml))).Value!;
        Assert.True((await engine.PublishAsync(target.Id)).IsOk);
        var source = (await engine.ImportBpmnAsync(new ImportBpmnRequest("ENL-COM", "Comercial", FlowXml))).Value!;
        var endId = source.Nodes.Single(n => n.BpmnElementId == "End_Si").Id;
        await ctx.WorkflowNodes.Where(n => n.Id == endId)
            .ExecuteUpdateAsync(u => u.SetProperty(n => n.JumpToDefinitionId, target.Id));
        Assert.True((await engine.PublishAsync(source.Id)).IsOk);
        if (republishTarget)
        {
            // El salto guardado sigue apuntando a la version vieja del destino.
            var v2 = (await engine.ImportBpmnAsync(new ImportBpmnRequest("ENL-OT", "Ordenes de trabajo", FlowXml))).Value!;
            Assert.NotEqual(target.Id, v2.Id);
            Assert.True((await engine.PublishAsync(v2.Id)).IsOk);
        }
        ctx.ChangeTracker.Clear();

        var parentId = await SeedTaskAsync(ctx, seed, "T00900", null, null);
        var started = await engine.StartInstanceAsync(source.Id, parentId, seed.TenantUserId, "Prueba");
        Assert.True(started.IsOk, started.Error);
        ctx.WorkflowStepHistories.Add(new WorkflowStepHistory
        {
            TenantId = seed.TenantId,
            InstanceId = started.Value!.Id,
            NodeId = endId,
            CycleIndex = 1,
            Status = WorkflowStepStatus.Completed,
            CompletedAt = DateTimeOffset.UtcNow
        });
        await ctx.SaveChangesAsync();

        var childId = await new ChildTaskStarter(ctx, new SequenceService(ctx, tenant), engine)
            .StartChildFromJumpAsync(parentId, target.Id);
        Assert.NotNull(childId);
        return (parentId, childId.Value, endId);
    }

    private static async Task<Guid> SeedTaskAsync(EcorexDbContext ctx, SeedData seed, string number, Guid? parentId, Guid? sourceId)
    {
        var task = new TaskItem
        {
            TenantId = seed.TenantId,
            Number = number,
            Title = "Tarea " + number,
            Status = TaskItemStatus.Active,
            ParentId = parentId,
            SourceTaskId = sourceId
        };
        ctx.TaskItems.Add(task);
        await ctx.SaveChangesAsync();
        return task.Id;
    }

    private async Task<SeedData> SeedTenantAsync(string name)
    {
        var tenantId = Guid.CreateVersion7();
        await using (var ctx = _fixture.CreateContext(tenantId: null))
        {
            ctx.Tenants.Add(new Tenant { Id = tenantId, Name = name });
            await ctx.SaveChangesAsync();
        }

        Guid tenantUserId, platformUserId;
        await using (var ctx = _fixture.CreateContext(tenantId))
        {
            var platformUser = new PlatformUser
            {
                Email = $"owner-{tenantId:N}@enlace.test",
                EmailVerified = true,
                Status = PlatformUserStatus.Active
            };
            ctx.PlatformUsers.Add(platformUser);
            var tenantUser = new TenantUser
            {
                TenantId = tenantId,
                PlatformUserId = platformUser.Id,
                Email = platformUser.Email
            };
            ctx.TenantUsers.Add(tenantUser);
            await ctx.SaveChangesAsync();
            tenantUserId = tenantUser.Id;
            platformUserId = platformUser.Id;
        }
        return new SeedData(tenantId, tenantUserId, platformUserId);
    }

    private sealed record SeedData(Guid TenantId, Guid TenantUserId, Guid PlatformUserId);

    private sealed class TestTenantContext(Guid? tenantId, Guid? userId = null) : ITenantContext
    {
        public Guid? TenantId { get; } = tenantId;
        public Guid? UserId { get; } = userId;
    }
}

/// <summary>Matriz dual, motor PostgreSQL.</summary>
public sealed class TaskFlowLinkTests_Postgres
    : TaskFlowLinkTestsBase, IClassFixture<PostgresTenantIsolationFixture>
{
    public TaskFlowLinkTests_Postgres(PostgresTenantIsolationFixture fixture) : base(fixture) { }
}

/// <summary>Matriz dual, motor SQL Server.</summary>
public sealed class TaskFlowLinkTests_SqlServer
    : TaskFlowLinkTestsBase, IClassFixture<SqlServerTenantIsolationFixture>
{
    public TaskFlowLinkTests_SqlServer(SqlServerTenantIsolationFixture fixture) : base(fixture) { }
}
