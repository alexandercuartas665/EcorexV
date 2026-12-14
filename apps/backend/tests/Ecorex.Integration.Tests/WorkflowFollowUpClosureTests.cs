using Ecorex.Application.Common;
using Ecorex.Application.Organization;
using Ecorex.Application.Tenancy;
using Ecorex.Application.Workflows;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Ecorex.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace Ecorex.Integration.Tests;

/// <summary>
/// El agente de SEGUIMIENTO no le sigue escribiendo al cliente de un caso ya decidido (2026-12-14).
/// Escenario del flujo de venta: "Se prepara la cotizacion" abre TRES ramas en paralelo
/// (Notificacion Cliente = enlace de decision, Agente seguimiento = compuerta con agente y cadencia, y la
/// compuerta humana "Cliente Decide si compra" que termina en un evento de fin). Cubre:
/// (A) la compuerta humana llega a un fin (compra o no compra) -> el motor cierra la rama del agente y suelta la linea;
/// (C) el cliente decide por el ENLACE -> la rama del agente se cierra y suelta la linea;
/// (B) red de seguridad del runner: un paso viejo que quedo vivo tras el fin se cierra sin invocar al modelo;
/// sin decision, el seguimiento sigue igual (no regresion).
/// </summary>
public abstract class WorkflowFollowUpClosureTestsBase
{
    private readonly TenantIsolationDbFixture _fixture;

    protected WorkflowFollowUpClosureTestsBase(TenantIsolationDbFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task HumanDecidesBuy_EndEvent_ClosesAgentFollowUp_AndReleasesLine()
    {
        var seed = await SeedTenantAsync("FollowUp Compra");
        var sc = await SeedForkAsync(seed);

        await using (var ctx = _fixture.CreateContext(seed.TenantId))
        {
            var res = await BuildEngine(ctx, seed).ChooseGatewayRouteAsync(sc.InstanceId, sc.DecideStepId, sc.EndYesNodeId, seed.TenantUserId);
            Assert.True(res.IsOk, res.Error);
        }

        await AssertFollowUpClosedAsync(seed, sc, "llego al fin");

        // El barrido ya no lo toma: el runner no reclama un paso que no esta vigente (ni llama al modelo).
        await using var ctx2 = _fixture.CreateContext(seed.TenantId);
        var invoker = new CountingInvoker();
        Assert.Equal(WorkflowAgentStepOutcome.AlreadyAttempted, await BuildRunner(ctx2, seed, invoker).RunAsync(sc.AgentStepId));
        Assert.Equal(0, invoker.Calls);
    }

    [Fact]
    public async Task HumanDecidesNoBuy_EndEvent_ClosesAgentFollowUp_WithoutMessage()
    {
        var seed = await SeedTenantAsync("FollowUp NoCompra");
        var sc = await SeedForkAsync(seed);

        await using (var ctx = _fixture.CreateContext(seed.TenantId))
        {
            var res = await BuildEngine(ctx, seed).ChooseGatewayRouteAsync(sc.InstanceId, sc.DecideStepId, sc.EndNoNodeId, seed.TenantUserId);
            Assert.True(res.IsOk, res.Error);
        }

        await AssertFollowUpClosedAsync(seed, sc, "llego al fin");
        await using var ctx2 = _fixture.CreateContext(seed.TenantId);
        Assert.False(await ctx2.Messages.AsNoTracking().AnyAsync(m => m.ConversationId == sc.ConversationId));
    }

    [Fact]
    public async Task ClientDecidesByLink_ClosesAgentFollowUp_AndReleasesLine()
    {
        var seed = await SeedTenantAsync("FollowUp Enlace");
        var sc = await SeedForkAsync(seed);
        const string token = "tok-follow-up-enlace";
        await using (var ctx = _fixture.CreateContext(seed.TenantId))
        {
            ctx.WorkflowDecisionTokens.Add(new WorkflowDecisionToken
            {
                TenantId = seed.TenantId,
                Token = token,
                InstanceId = sc.InstanceId,
                StepId = sc.NotifStepId,
                GatewayNodeId = sc.NotifNodeId,
                TargetNodeId = sc.BuyNodeId,
                TaskItemId = sc.TaskItemId,
                ButtonLabel = "Acepto la cotizacion",
                ExpiresAt = DateTimeOffset.UtcNow.AddDays(3)
            });
            await ctx.SaveChangesAsync();
        }

        await using (var ctx = _fixture.CreateContext(seed.TenantId))
        {
            var svc = new WorkflowDecisionLinkService(ctx, BuildEngine(ctx, seed), new NoLinks());
            var applied = await svc.ApplyAsync(token, new DecisionSubmit());
            Assert.True(applied.Ok, applied.Error);
        }

        await AssertFollowUpClosedAsync(seed, sc, "decidio por el enlace");
        // La rama del enlace si avanzo: "Cliente decide comprar" quedo vigente para la persona.
        await using var ctx2 = _fixture.CreateContext(seed.TenantId);
        Assert.True(await ctx2.WorkflowStepHistories.AsNoTracking()
            .AnyAsync(s => s.InstanceId == sc.InstanceId && s.NodeId == sc.BuyNodeId && s.IsCurrent));
    }

    [Fact]
    public async Task Runner_ClosesLiveFollowUpOfDecidedCase_WithoutCallingModel()
    {
        var seed = await SeedTenantAsync("FollowUp RedSeguridad");
        var sc = await SeedForkAsync(seed);

        // El caso llega al fin y luego se "revive" el paso del agente: simula un paso viejo que quedo vivo
        // (anterior al arreglo, o una carrera). El runner no debe escribir ni gastar tokens.
        await using (var ctx = _fixture.CreateContext(seed.TenantId))
        {
            var res = await BuildEngine(ctx, seed).ChooseGatewayRouteAsync(sc.InstanceId, sc.DecideStepId, sc.EndYesNodeId, seed.TenantUserId);
            Assert.True(res.IsOk, res.Error);
        }
        await using (var ctx = _fixture.CreateContext(seed.TenantId))
        {
            var step = await ctx.WorkflowStepHistories.SingleAsync(s => s.Id == sc.AgentStepId);
            step.IsCurrent = true;
            step.Status = WorkflowStepStatus.Pending;
            step.CompletedAt = null;
            step.AgentAttemptedAt = null;
            step.PendingWhatsAppConversationId = sc.ConversationId;
            var conv = await ctx.Conversations.SingleAsync(c => c.Id == sc.ConversationId);
            conv.FlowHoldStepId = sc.AgentStepId;
            conv.FlowHoldNodeId = sc.AgentNodeId;
            conv.FlowHandledCloseAt = null;
            await ctx.SaveChangesAsync();
        }

        await using (var ctx = _fixture.CreateContext(seed.TenantId))
        {
            var invoker = new CountingInvoker();
            var outcome = await BuildRunner(ctx, seed, invoker).RunAsync(sc.AgentStepId);
            Assert.Equal(WorkflowAgentStepOutcome.NotApplicable, outcome);
            Assert.Equal(0, invoker.Calls);
        }

        await AssertFollowUpClosedAsync(seed, sc, "seguimiento cerrado sin escribir");
        await using var ctx2 = _fixture.CreateContext(seed.TenantId);
        Assert.False(await ctx2.AiUsageLogs.AsNoTracking().AnyAsync());
    }

    [Fact]
    public async Task Runner_WithoutDecision_FollowUpKeepsWorking()
    {
        var seed = await SeedTenantAsync("FollowUp SinDecision");
        var sc = await SeedForkAsync(seed);

        await using (var ctx = _fixture.CreateContext(seed.TenantId))
        {
            var invoker = new CountingInvoker();
            var outcome = await BuildRunner(ctx, seed, invoker).RunAsync(sc.AgentStepId);
            // Sin respuesta del cliente la compuerta de seguimiento sigue EN ESPERA (comportamiento previo).
            Assert.Equal(WorkflowAgentStepOutcome.WaitingForReply, outcome);
            Assert.Equal(1, invoker.Calls);
        }

        await using var ctx2 = _fixture.CreateContext(seed.TenantId);
        var step = await ctx2.WorkflowStepHistories.AsNoTracking().FirstAsync(s => s.Id == sc.AgentStepId);
        Assert.True(step.IsCurrent);
        Assert.Equal(WorkflowStepStatus.Pending, step.Status);
        var conv = await ctx2.Conversations.AsNoTracking().FirstAsync(c => c.Id == sc.ConversationId);
        Assert.Equal(sc.AgentStepId, conv.FlowHoldStepId);   // sigue reteniendo la linea para la respuesta
    }

    // ---- Verificacion comun ----

    private async Task AssertFollowUpClosedAsync(SeedData seed, ForkSeed sc, string noteFragment)
    {
        await using var ctx = _fixture.CreateContext(seed.TenantId);
        var step = await ctx.WorkflowStepHistories.AsNoTracking().FirstAsync(s => s.Id == sc.AgentStepId);
        Assert.False(step.IsCurrent);
        Assert.Equal(WorkflowStepStatus.Skipped, step.Status);
        Assert.Null(step.PendingWhatsAppConversationId);
        Assert.Null(step.AgentNextRetryAt);

        var conv = await ctx.Conversations.AsNoTracking().FirstAsync(c => c.Id == sc.ConversationId);
        Assert.Null(conv.FlowHoldStepId);            // linea liberada: lo que escriba el cliente lo atiende SARA
        Assert.Null(conv.FlowHoldNodeId);
        Assert.NotNull(conv.FlowHandledCloseAt);     // caso cerrado por flujo: SARA no crea duplicados
        Assert.Equal(sc.TaskItemId, conv.FlowHandledTaskId);

        var notes = await ctx.TaskItemActivities.AsNoTracking()
            .Where(a => a.TaskItemId == sc.TaskItemId).Select(a => a.Text).ToListAsync();
        Assert.Contains(notes, n => n.Contains(noteFragment, StringComparison.OrdinalIgnoreCase));
    }

    // ---- Escenario: flujo con fork (Notificacion + Agente seguimiento + compuerta humana) ----

    private async Task<ForkSeed> SeedForkAsync(SeedData seed)
    {
        var tenantId = seed.TenantId;
        await using var ctx = _fixture.CreateContext(tenantId);

        var def = new WorkflowDefinition
        {
            TenantId = tenantId,
            ProcessCode = $"FUP-{Guid.NewGuid():N}"[..12],
            Name = "Venta mostrador",
            BpmnXml = "<xml/>",
            Version = 1,
            IsPublished = true
        };
        ctx.WorkflowDefinitions.Add(def);

        WorkflowNode N(string id, string name, WorkflowNodeType type) => new()
        {
            TenantId = tenantId,
            DefinitionId = def.Id,
            BpmnElementId = id,
            Name = name,
            NodeType = type,
            // Tareas y compuertas son puntos de atencion (ADR-0068); los fines son automaticos.
            AllowsAssignment = type is WorkflowNodeType.Task or WorkflowNodeType.ExclusiveGateway
        };
        var start = N("Start_1", "INICIO", WorkflowNodeType.StartEvent);
        var prep = N("Task_Prep", "Se prepara la cotizacion", WorkflowNodeType.Task);
        var notif = N("Gw_Notif", "Notificacion Cliente", WorkflowNodeType.ExclusiveGateway);
        var agente = N("Gw_Agente", "Agente seguimiento inteligente", WorkflowNodeType.ExclusiveGateway);
        agente.AgentFollowUpJson = "[{\"days\":1,\"hours\":0,\"minutes\":0},{\"days\":2,\"hours\":0,\"minutes\":0}]";
        var decide = N("Gw_Decide", "Cliente Decide si compra", WorkflowNodeType.ExclusiveGateway);
        var buy = N("Task_Buy", "Cliente decide comprar", WorkflowNodeType.Task);
        var noBuy = N("Task_NoBuy", "Cliente no desea comprar", WorkflowNodeType.Task);
        var buy2 = N("Task_Buy2", "Cliente decide comprar (agente)", WorkflowNodeType.Task);
        var noBuy2 = N("Task_NoBuy2", "Cliente no desea comprar (agente)", WorkflowNodeType.Task);
        var endYes = N("End_Yes", "Cliente Decide Comprar", WorkflowNodeType.EndEvent);
        var endNo = N("End_No", "Cliente No compra", WorkflowNodeType.EndEvent);
        ctx.WorkflowNodes.AddRange(start, prep, notif, agente, decide, buy, noBuy, buy2, noBuy2, endYes, endNo);

        var n = 0;
        WorkflowEdge E(WorkflowNode s, WorkflowNode t) => new()
        {
            TenantId = tenantId,
            DefinitionId = def.Id,
            SourceNodeId = s.Id,
            TargetNodeId = t.Id,
            BpmnElementId = $"Flow_{++n}"
        };
        ctx.WorkflowEdges.AddRange(
            E(start, prep), E(prep, notif), E(prep, agente), E(prep, decide),
            E(notif, buy), E(notif, noBuy), E(agente, buy2), E(agente, noBuy2),
            E(decide, endYes), E(decide, endNo));

        var agent = new AiAgent
        {
            TenantId = tenantId,
            Name = "Seguimiento IA",
            Role = "Seguimiento de cotizaciones",
            SystemPrompt = "Haz seguimiento de la cotizacion.",
            Provider = AiProvider.Claude,
            IsActive = true
        };
        ctx.AiAgents.Add(agent);
        var task = new TaskItem
        {
            TenantId = tenantId,
            Number = "T09999",
            Title = "Cotizacion de prueba",
            Priority = TaskPriority.Medium,
            Status = TaskItemStatus.Active
        };
        ctx.TaskItems.Add(task);
        await ctx.SaveChangesAsync();

        ctx.WorkflowNodeAgents.Add(new WorkflowNodeAgent
        {
            TenantId = tenantId,
            NodeId = agente.Id,
            AiAgentId = agent.Id,
            Autonomy = WorkflowAgentAutonomy.Autonomous
        });
        await ctx.SaveChangesAsync();

        var engine = BuildEngine(ctx, seed);
        var started = await engine.StartInstanceAsync(def.Id, task.Id);
        Assert.True(started.IsOk, started.Error);
        var prepStep = Assert.Single(started.Value!.CurrentSteps, s => s.NodeId == prep.Id);
        var done = await engine.CompleteStepAsync(started.Value.Id, prepStep.Id, seed.TenantUserId);
        Assert.True(done.IsOk, done.Error);

        var current = done.Value!.CurrentSteps;
        var agentStep = Assert.Single(current, s => s.NodeId == agente.Id);
        var notifStep = Assert.Single(current, s => s.NodeId == notif.Id);
        var decideStep = Assert.Single(current, s => s.NodeId == decide.Id);

        // El agente ya le pregunto al cliente y retiene la linea esperando la respuesta (ADR-0122).
        var conv = new Conversation
        {
            TenantId = tenantId,
            ContactPhone = "573000000001",
            FlowHoldStepId = agentStep.Id,
            FlowHoldNodeId = agente.Id
        };
        ctx.Conversations.Add(conv);
        await ctx.SaveChangesAsync();
        var tracked = await ctx.WorkflowStepHistories.SingleAsync(s => s.Id == agentStep.Id);
        tracked.PendingWhatsAppConversationId = conv.Id;
        await ctx.SaveChangesAsync();

        return new ForkSeed(started.Value.Id, task.Id, agentStep.Id, agente.Id, notifStep.Id, notif.Id,
            decideStep.Id, buy.Id, endYes.Id, endNo.Id, conv.Id);
    }

    // ---- Dobles y helpers ----

    /// <summary>Proveedor de IA de prueba: cuenta llamadas y "no decide" (sin ruta ni envio), como un agente
    /// que espera la respuesta del cliente.</summary>
    private sealed class CountingInvoker : IWorkflowAgentInvoker
    {
        public int Calls { get; private set; }

        public Task<WorkflowAgentInvocationResult> InvokeAsync(
            WorkflowAgentContextDto context, CancellationToken cancellationToken = default,
            Action<string, long>? onProgress = null)
        {
            Calls++;
            return Task.FromResult(new WorkflowAgentInvocationResult(
                true, null, "sin respuesta del cliente", null, AiProvider.Claude, "modelo-de-prueba", 10, 5));
        }
    }

    private sealed class NoLinks : INotifyLinkBuilder
    {
        public string? BuildTaskLink(Guid taskId) => null;
        public string? BuildDecisionLink(string token) => null;
        public string? BuildSignatureLink(string token) => null;
    }

    private sealed class NoVoice : Ecorex.Application.Voice.IRetellVoiceService
    {
        public Task<Ecorex.Application.Voice.VoicePlaceCallResult> PlaceCallAsync(
            Ecorex.Application.Voice.VoicePlaceCallRequest request, CancellationToken cancellationToken = default)
            => Task.FromResult(new Ecorex.Application.Voice.VoicePlaceCallResult(false, null, "no disponible en pruebas", false));

        public Task<Ecorex.Application.Voice.VoiceCallResultDto?> GetCallResultAsync(
            string callId, CancellationToken cancellationToken = default)
            => Task.FromResult<Ecorex.Application.Voice.VoiceCallResultDto?>(null);

        public Task<Ecorex.Application.Voice.VoiceTestAgentInfoDto?> GetTestAgentInfoAsync(
            Guid lineId, Guid? aiAgentId, string? promptExtra, string? objetivo, CancellationToken cancellationToken = default)
            => Task.FromResult<Ecorex.Application.Voice.VoiceTestAgentInfoDto?>(null);
    }

    private sealed class NoWhatsApp : IWorkflowAgentWhatsApp
    {
        public Task<WhatsAppAskResult> AskAsync(WhatsAppAskCommand command, CancellationToken cancellationToken = default)
            => Task.FromResult(WhatsAppAskResult.Fail("no disponible en pruebas"));
    }

    private static WorkflowEngine BuildEngine(EcorexDbContext ctx, SeedData seed)
        => new(ctx, new TestTenantContext(seed.TenantId, seed.PlatformUserId),
            new NoOpWorkflowRuleHook(), new NoOpTaskBroadcaster());

    private static WorkflowAgentStepRunner BuildRunner(EcorexDbContext ctx, SeedData seed, IWorkflowAgentInvoker invoker)
    {
        var tenantContext = new TestTenantContext(seed.TenantId, seed.PlatformUserId);
        var forms = new Ecorex.Application.Forms.FormResponseService(
            ctx,
            BuildEngine(ctx, seed),
            new SequenceService(ctx, tenantContext),
            tenantContext,
            new NoOpFormRecordBroadcaster(),
            new Ecorex.Application.Forms.Lookups.FormLookupService(Array.Empty<Ecorex.Application.Forms.Lookups.IFormLookupSource>()),
            new Ecorex.Application.Rules.RulesEngine(ctx, tenantContext, new ServiceCollection().BuildServiceProvider()));
        return new WorkflowAgentStepRunner(
            ctx,
            new WorkflowAgentContextBuilder(ctx),
            invoker,
            new AiUsageService(ctx, tenantContext),
            new NodeAssigneeResolver(ctx),
            BuildEngine(ctx, seed),
            forms,
            new NoVoice(),
            new NoWhatsApp(),
            new NoOpAgentProgressBroadcaster(),
            new NoOpTaskBroadcaster(),
            new NotifyTokenResolver(ctx, TimeProvider.System),
            TimeProvider.System,
            NullLogger<WorkflowAgentStepRunner>.Instance);
    }

    private async Task<SeedData> SeedTenantAsync(string name)
    {
        var tenantId = Guid.CreateVersion7();
        await using (var ctx = _fixture.CreateContext(tenantId: null))
        {
            ctx.Tenants.Add(new Tenant { Id = tenantId, Name = name });
            await ctx.SaveChangesAsync();
        }
        await using (var ctx = _fixture.CreateContext(tenantId))
        {
            var email = $"user-{tenantId:N}@followup.test";
            var platformUser = new PlatformUser { Email = email, EmailVerified = true, Status = PlatformUserStatus.Active };
            ctx.PlatformUsers.Add(platformUser);
            var tenantUser = new TenantUser { TenantId = tenantId, PlatformUserId = platformUser.Id, Email = email };
            ctx.TenantUsers.Add(tenantUser);
            await ctx.SaveChangesAsync();
            return new SeedData(tenantId, tenantUser.Id, platformUser.Id);
        }
    }

    private sealed record SeedData(Guid TenantId, Guid TenantUserId, Guid PlatformUserId);

    private sealed record ForkSeed(
        Guid InstanceId, Guid TaskItemId, Guid AgentStepId, Guid AgentNodeId, Guid NotifStepId, Guid NotifNodeId,
        Guid DecideStepId, Guid BuyNodeId, Guid EndYesNodeId, Guid EndNoNodeId, Guid ConversationId);

    private sealed class TestTenantContext(Guid? tenantId, Guid? userId = null) : ITenantContext
    {
        public Guid? TenantId { get; } = tenantId;
        public Guid? UserId { get; } = userId;
    }
}

/// <summary>Matriz dual, motor PostgreSQL.</summary>
public sealed class WorkflowFollowUpClosureTests_Postgres
    : WorkflowFollowUpClosureTestsBase, IClassFixture<PostgresTenantIsolationFixture>
{
    public WorkflowFollowUpClosureTests_Postgres(PostgresTenantIsolationFixture fixture) : base(fixture)
    {
    }
}

/// <summary>Matriz dual, motor SQL Server (no se corre localmente; ver la regla de pruebas del proyecto).</summary>
public sealed class WorkflowFollowUpClosureTests_SqlServer
    : WorkflowFollowUpClosureTestsBase, IClassFixture<SqlServerTenantIsolationFixture>
{
    public WorkflowFollowUpClosureTests_SqlServer(SqlServerTenantIsolationFixture fixture) : base(fixture)
    {
    }
}
