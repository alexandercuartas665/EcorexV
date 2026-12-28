using Ecorex.Application.Common;
using Ecorex.Application.Forms;
using Ecorex.Application.Organization;
using Ecorex.Application.Tenancy;
using Ecorex.Application.Workflows;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Ecorex.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Ecorex.Integration.Tests;

/// <summary>
/// Tests de integracion de la bandeja operativa de flujos (ola F2, ADR-0036) en matriz dual
/// PostgreSQL / SQL Server, reutilizando los fixtures de TenantIsolation. Verifica el flujo
/// end-to-end: crear una tarea de un ActivityType con flujo publicado arranca la instancia con
/// un paso Pending; GetMyPendingSteps lo trae para el candidato del cargo y NO para un extrano;
/// Claim lo asigna; CompletePendingStep avanza al siguiente nodo cuyo candidato es otro cargo;
/// al llegar a la compuerta, CompleteStep con 'Aprobada' enruta a Facturacion y con 'Rechazada'
/// vuelve por el loop de reinicio. Ademas: aislamiento cross-tenant de la bandeja.
/// </summary>
public abstract class WorkflowInboxTestsBase
{
    private readonly TenantIsolationDbFixture _fixture;

    protected WorkflowInboxTestsBase(TenantIsolationDbFixture fixture) => _fixture = fixture;

    // start -> Requerimiento -> Cotizacion -> Gateway; Aprobada -> Facturacion -> end;
    // Rechazada -> End_Reinicio (RestartNodeId -> Cotizacion).
    private const string InboxXml = """
        <bpmn:definitions xmlns:bpmn="http://www.omg.org/spec/BPMN/20100524/MODEL"
                          xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance"
                          id="inbox" targetNamespace="http://ecorex.local/bpmn">
          <bpmn:process id="P_Inbox">
            <bpmn:startEvent id="Start_1" name="Inicio" />
            <bpmn:task id="Task_Req" name="Requerimiento" />
            <bpmn:task id="Task_Cot" name="Cotizacion" />
            <bpmn:exclusiveGateway id="Gw_Ap" name="Aprobacion" />
            <bpmn:task id="Task_Fac" name="Facturacion" />
            <bpmn:endEvent id="End_1" name="Fin" />
            <bpmn:endEvent id="End_Re" name="Rechazada" />
            <bpmn:sequenceFlow id="F1" sourceRef="Start_1" targetRef="Task_Req" />
            <bpmn:sequenceFlow id="F2" sourceRef="Task_Req" targetRef="Task_Cot" />
            <bpmn:sequenceFlow id="F3" sourceRef="Task_Cot" targetRef="Gw_Ap" />
            <bpmn:sequenceFlow id="F4" name="Aprobada" sourceRef="Gw_Ap" targetRef="Task_Fac">
              <bpmn:conditionExpression xsi:type="bpmn:tFormalExpression">approval == 'Aprobada'</bpmn:conditionExpression>
            </bpmn:sequenceFlow>
            <bpmn:sequenceFlow id="F5" name="Rechazada" sourceRef="Gw_Ap" targetRef="End_Re">
              <bpmn:conditionExpression xsi:type="bpmn:tFormalExpression">approval == 'Rechazada'</bpmn:conditionExpression>
            </bpmn:sequenceFlow>
            <bpmn:sequenceFlow id="F6" sourceRef="Task_Fac" targetRef="End_1" />
          </bpmn:process>
        </bpmn:definitions>
        """;

    [Fact]
    public async Task EndToEnd_CandidateSeesStep_Claims_Completes_AdvancesToNextCargo()
    {
        var seed = await SeedTenantAsync("Inbox E2E");
        await using var ctx = _fixture.CreateContext(seed.TenantId);
        var tenantCtx = new TestTenantContext(seed.TenantId, seed.PlatformUserId);
        var engine = BuildEngine(ctx, seed);
        var (asesorId, aprobadorId, extranoId) = await SeedCargosAsync(ctx, tenantCtx, seed);

        var definition = await PublishFlowAsync(engine, ctx, seed);
        await AttachPoliciesAsync(ctx, tenantCtx, definition, asesorCargoId: asesorId.CargoId, aprobadorCargoId: aprobadorId.CargoId);

        // Crear la tarea via TaskItemService: arranca el flujo, paso Requerimiento Pending.
        var taskService = BuildTaskService(ctx, seed, engine);
        var created = await taskService.CreateAsync(
            new CreateTaskItemRequest("Tarea inbox", seed.ActivityTypeId), seed.PlatformUserId, "Tester");
        Assert.True(created.IsOk, created.Error);

        var inbox = new WorkflowInboxService(ctx, tenantCtx, new NodeAssigneeResolver(ctx), engine, new WorkflowDesignService(ctx, engine), new NoOpAgentStepRunner());

        // El Asesor (candidato de Requerimiento) ve el paso; un extrano NO.
        var asesorSteps = await inbox.GetMyPendingStepsAsync(asesorId.UserId);
        var step = Assert.Single(asesorSteps);
        Assert.Equal("Requerimiento", step.NodeName);
        Assert.True(step.IsClaimable);
        Assert.False(step.IsMine);
        Assert.False(step.HasForm);
        Assert.False(step.IsGatewayAhead);
        Assert.Empty(await inbox.GetMyPendingStepsAsync(extranoId));

        // Reclamar: pasa a "mio".
        Assert.True((await inbox.ClaimStepAsync(step.StepId, asesorId.UserId)).IsOk);
        var mine = Assert.Single(await inbox.GetMyPendingStepsAsync(asesorId.UserId));
        Assert.True(mine.IsMine);
        Assert.Equal(asesorId.UserId, mine.AssignedToTenantUserId);

        // Completar Requerimiento -> avanza a Cotizacion (candidato: Aprobador).
        var completed = await inbox.CompletePendingStepAsync(mine.StepId, asesorId.UserId, null, null);
        Assert.True(completed.IsOk, completed.Error);

        Assert.Empty(await inbox.GetMyPendingStepsAsync(asesorId.UserId)); // ya no tiene nada
        var aprobadorSteps = await inbox.GetMyPendingStepsAsync(aprobadorId.UserId);
        var cotStep = Assert.Single(aprobadorSteps);
        Assert.Equal("Cotizacion", cotStep.NodeName);
        // Cotizacion apunta a la compuerta: gateway adelante con opciones Aprobada/Rechazada.
        Assert.True(cotStep.IsGatewayAhead);
        Assert.Equal(new[] { "Aprobada", "Rechazada" }, cotStep.ApprovalOptions.OrderBy(o => o, StringComparer.Ordinal));
    }

    /// <summary>
    /// Layout persistido del diagrama de la tarea (ADR-0051 v2): SetNodeRuntimeOffset guarda el
    /// desplazamiento por nodo del flujo (compartido) y GetTaskFlowDiagram lo devuelve; (0,0) lo limpia.
    /// </summary>
    [Fact]
    public async Task RuntimeLayoutOffset_PersistsSharedAndClears()
    {
        var seed = await SeedTenantAsync("Inbox Layout");
        await using var ctx = _fixture.CreateContext(seed.TenantId);
        var tenantCtx = new TestTenantContext(seed.TenantId, seed.PlatformUserId);
        var engine = BuildEngine(ctx, seed);
        var (asesorId, aprobadorId, _) = await SeedCargosAsync(ctx, tenantCtx, seed);
        var definition = await PublishFlowAsync(engine, ctx, seed);
        await AttachPoliciesAsync(ctx, tenantCtx, definition, asesorCargoId: asesorId.CargoId, aprobadorCargoId: aprobadorId.CargoId);

        var taskService = BuildTaskService(ctx, seed, engine);
        var created = await taskService.CreateAsync(
            new CreateTaskItemRequest("Tarea layout", seed.ActivityTypeId), seed.PlatformUserId, "Tester");
        Assert.True(created.IsOk, created.Error);
        var taskId = created.Value!.Item.Id;

        var inbox = new WorkflowInboxService(ctx, tenantCtx, new NodeAssigneeResolver(ctx), engine, new WorkflowDesignService(ctx, engine), new NoOpAgentStepRunner());
        var node = await ctx.WorkflowNodes.AsNoTracking()
            .FirstAsync(n => n.DefinitionId == definition.Id && n.BpmnElementId == "Task_Cot");

        // Guardar el desplazamiento -> aparece en el diagrama de la tarea (compartido por nodo del flujo).
        Assert.True((await inbox.SetNodeRuntimeOffsetAsync(node.Id, 40, 80)).IsOk);
        var dto = (await inbox.GetTaskFlowDiagramAsync(taskId, asesorId.UserId))!.Nodes.First(n => n.NodeId == node.Id);
        Assert.Equal(40, dto.RuntimeDx);
        Assert.Equal(80, dto.RuntimeDy);

        // (0,0) limpia el override -> vuelve al auto-layout (null).
        Assert.True((await inbox.SetNodeRuntimeOffsetAsync(node.Id, 0, 0)).IsOk);
        var cleared = (await inbox.GetTaskFlowDiagramAsync(taskId, asesorId.UserId))!.Nodes.First(n => n.NodeId == node.Id);
        Assert.Null(cleared.RuntimeDx);
        Assert.Null(cleared.RuntimeDy);
    }

    [Fact]
    public async Task Gateway_ApprovedRoutesToFacturacion_RejectedRestartsCotizacion()
    {
        var seed = await SeedTenantAsync("Inbox Gateway");

        // --- Camino Aprobada: Cotizacion (Aprobada) -> Facturacion ---
        await using (var ctx = _fixture.CreateContext(seed.TenantId))
        {
            var tenantCtx = new TestTenantContext(seed.TenantId, seed.PlatformUserId);
            var engine = BuildEngine(ctx, seed);
            var (asesor, aprobador, _) = await SeedCargosAsync(ctx, tenantCtx, seed);
            var definition = await PublishFlowAsync(engine, ctx, seed);
            await AttachPoliciesAsync(ctx, tenantCtx, definition, asesor.CargoId, aprobador.CargoId);
            var inbox = new WorkflowInboxService(ctx, tenantCtx, new NodeAssigneeResolver(ctx), engine, new WorkflowDesignService(ctx, engine), new NoOpAgentStepRunner());

            var run = (await engine.StartInstanceAsync(definition.Id)).Value!;
            var req = Assert.Single(await inbox.GetMyPendingStepsAsync(asesor.UserId));
            Assert.True((await inbox.CompletePendingStepAsync(req.StepId, asesor.UserId, null, null)).IsOk);
            var cot = Assert.Single(await inbox.GetMyPendingStepsAsync(aprobador.UserId));
            Assert.Equal("Cotizacion", cot.NodeName);
            // Completar Cotizacion con "Aprobada": el servicio resuelve tambien la compuerta que
            // queda detras (mismo approvalResult) y el flujo enruta a Facturacion.
            var cotResult = await inbox.CompletePendingStepAsync(cot.StepId, aprobador.UserId, "Aprobada", "ok");
            Assert.True(cotResult.IsOk, cotResult.Error);

            var current = await engine.GetCurrentStepsAsync(run.Id);
            Assert.Equal("Task_Fac", Assert.Single(current).BpmnElementId);
        }

        // --- Camino Rechazada: Cotizacion (Rechazada) -> reinicio en Cotizacion (ciclo 1) ---
        await using (var ctx = _fixture.CreateContext(seed.TenantId))
        {
            var tenantCtx = new TestTenantContext(seed.TenantId, seed.PlatformUserId);
            var engine = BuildEngine(ctx, seed);
            var (asesor, aprobador, _) = await LoadCargosAsync(ctx, seed);
            var definition = await ctx.WorkflowDefinitions.AsNoTracking()
                .FirstAsync(d => d.ProcessCode == "INB-01" && d.IsPublished);
            var inbox = new WorkflowInboxService(ctx, tenantCtx, new NodeAssigneeResolver(ctx), engine, new WorkflowDesignService(ctx, engine), new NoOpAgentStepRunner());

            var run = (await engine.StartInstanceAsync(definition.Id)).Value!;
            var req = Assert.Single(await inbox.GetMyPendingStepsAsync(asesor.UserId));
            Assert.True((await inbox.CompletePendingStepAsync(req.StepId, asesor.UserId, null, null)).IsOk);
            var cot = Assert.Single(await inbox.GetMyPendingStepsAsync(aprobador.UserId));
            var rejected = await inbox.CompletePendingStepAsync(cot.StepId, aprobador.UserId, "Rechazada", "faltan datos");
            Assert.True(rejected.IsOk, rejected.Error);

            var current = Assert.Single(await engine.GetCurrentStepsAsync(run.Id));
            Assert.Equal("Task_Cot", current.BpmnElementId);
            Assert.Equal(1, current.CycleIndex);
            Assert.True(current.IsCycleStart);
        }
    }

    // Forma de la requisicion de materiales: Solicitud (con formulario) -> compuerta ATENDIDA por quien diga el
    // campo "autorizan"; Aprobada -> Envio; la otra salida -> nodo de reinicio a Solicitud.
    private const string RequisicionXml = """
        <bpmn:definitions xmlns:bpmn="http://www.omg.org/spec/BPMN/20100524/MODEL"
                          id="req" targetNamespace="http://ecorex.local/bpmn">
          <bpmn:process id="P_Req">
            <bpmn:startEvent id="Start_1" name="Inicio" />
            <bpmn:task id="Task_Sol" name="Solicitud" />
            <bpmn:exclusiveGateway id="Gw_Ap" name="Aprobacion" />
            <bpmn:task id="Task_Env" name="Envio" />
            <bpmn:task id="Task_Re" name="Reinicia a Solicitud" />
            <bpmn:endEvent id="End_1" name="Fin" />
            <bpmn:sequenceFlow id="F1" sourceRef="Start_1" targetRef="Task_Sol" />
            <bpmn:sequenceFlow id="F2" sourceRef="Task_Sol" targetRef="Gw_Ap" />
            <bpmn:sequenceFlow id="F3" name="Aprobada" sourceRef="Gw_Ap" targetRef="Task_Env" />
            <bpmn:sequenceFlow id="F4" sourceRef="Gw_Ap" targetRef="Task_Re" />
            <bpmn:sequenceFlow id="F5" sourceRef="Task_Env" targetRef="End_1" />
          </bpmn:process>
        </bpmn:definitions>
        """;

    /// <summary>
    /// El paso ANTERIOR a una compuerta atendida no ofrece las salidas de esa compuerta (ni en el menu del
    /// diagrama ni junto al formulario); las ofrece la propia compuerta. Al rechazar, el flujo reinicia en la
    /// Solicitud: el formulario sigue enviado (solo lectura) hasta que se reabre, y lo corregido -incluido
    /// quien aprueba- es lo que usa la segunda vuelta.
    /// </summary>
    [Theory]
    [InlineData(false, true)]  // sin la opcion: se reabre a mano y el paso se cierra aparte
    [InlineData(true, true)]   // "Reabrir el formulario al reiniciar" (ADR-0246): enviar el corregido avanza solo
    [InlineData(true, false)]  // formulario sin boton Enviar: se guarda y "Cerrar actividad" lo envia y avanza
    public async Task AttendedGateway_PreviousStepHidesItsRoutes_AndRejectionLetsTheFormBeCorrected(bool reopenOnRestart, bool submitFixed)
    {
        var seed = await SeedTenantAsync("Inbox Requisicion");
        await using var ctx = _fixture.CreateContext(seed.TenantId);
        var tenantCtx = new TestTenantContext(seed.TenantId, seed.PlatformUserId);
        var engine = BuildEngine(ctx, seed);
        var design = new WorkflowDesignService(ctx, engine);
        var aprobador1 = await AddTenantUserAsync(ctx, seed.TenantId, "aprobador1");
        var aprobador2 = await AddTenantUserAsync(ctx, seed.TenantId, "aprobador2");

        var definitions = new FormDefinitionService(ctx, tenantCtx,
            new Ecorex.Application.MenuConfig.MenuConfigService(ctx, tenantCtx), new SequenceService(ctx, tenantCtx));
        var form = (await definitions.CreateAsync(new CreateFormDefinitionRequest("REQ-T", "Requisicion"))).Value!;
        Assert.True((await definitions.AddQuestionAsync(form.Id, new SaveFormQuestionRequest(null, "material", "Material", FormControlType.Text))).IsOk);
        Assert.True((await definitions.AddQuestionAsync(form.Id, new SaveFormQuestionRequest(null, "autorizan", "Autoriza", FormControlType.Text))).IsOk);
        Assert.True((await definitions.ActivateAsync(form.Id)).IsOk);

        var flow = (await engine.ImportBpmnAsync(new ImportBpmnRequest("REQ-01", "Requisicion", RequisicionXml))).Value!;
        Guid NodeId(string bpmnId) => flow.Nodes.Single(n => n.BpmnElementId == bpmnId).Id;
        var (sol, gw, env, re) = (NodeId("Task_Sol"), NodeId("Gw_Ap"), NodeId("Task_Env"), NodeId("Task_Re"));
        Assert.True((await engine.SetRestartTargetAsync(re, sol)).IsOk);
        Assert.True((await design.SetNodeAssigneeAsync(sol, WorkflowAssigneeSource.InheritStart, null)).IsOk);
        Assert.True((await design.SetNodeAssigneeAsync(gw, WorkflowAssigneeSource.FormField, "autorizan")).IsOk);
        (await ctx.WorkflowNodes.SingleAsync(n => n.Id == gw)).AllowsAssignment = true;
        ctx.WorkflowNodeForms.Add(new WorkflowNodeForm { TenantId = seed.TenantId, NodeId = sol, DefinitionId = form.Id });
        (await ctx.ActivityTypes.SingleAsync(t => t.Id == seed.ActivityTypeId)).WorkflowDefinitionId = flow.Id;
        await ctx.SaveChangesAsync();
        Assert.True((await engine.PublishAsync(flow.Id)).IsOk);
        Assert.True((await design.SetReopenFormsOnRestartAsync(flow.Id, reopenOnRestart)).IsOk);
        Assert.Equal(reopenOnRestart, (await design.GetCanvasAsync(flow.Id))!.ReopenFormsOnRestart);

        var inbox = new WorkflowInboxService(ctx, tenantCtx, new NodeAssigneeResolver(ctx), engine, design, new NoOpAgentStepRunner());
        var forms = new FormResponseService(ctx, engine, new SequenceService(ctx, tenantCtx), tenantCtx,
            new NoOpFormRecordBroadcaster(),
            new Ecorex.Application.Forms.Lookups.FormLookupService(Array.Empty<Ecorex.Application.Forms.Lookups.IFormLookupSource>()),
            new Ecorex.Application.Rules.RulesEngine(ctx, tenantCtx, new ServiceCollection().BuildServiceProvider()));
        var created = await BuildTaskService(ctx, seed, engine).CreateAsync(
            new CreateTaskItemRequest("Requisicion", seed.ActivityTypeId), seed.PlatformUserId, "Tester");
        Assert.True(created.IsOk, created.Error);
        var taskId = created.Value!.Item.Id;
        var instanceId = (await ctx.TaskItems.AsNoTracking().SingleAsync(t => t.Id == taskId)).WorkflowInstanceId!.Value;

        async Task<TaskFlowNodeDto> NodoAsync(Guid nodeId, Guid user)
            => (await inbox.GetTaskFlowDiagramAsync(taskId, user))!.Nodes.Single(n => n.NodeId == nodeId);
        static Dictionary<string, FormFieldValue> Datos(string material, Guid autoriza) => new()
        {
            ["material"] = new FormFieldValue(material, "Text"),
            ["autorizan"] = new FormFieldValue(autoriza.ToString(), "Text"),
        };

        // --- Solicitud: sin rutas ajenas en ninguna de las tres superficies ---
        var solNode = await NodoAsync(sol, seed.TenantUserId);
        Assert.True(solNode.Routes is null or { Count: 0 });
        Assert.Empty(solNode.ApprovalOptions);
        var stepForm = Assert.Single(await forms.GetTaskStepFormsAsync(taskId));
        Assert.False(stepForm.IsGatewayAhead);
        // Lector movil: un solo destino y sin ruta que elegir (necesita la tarjeta en un tablero).
        var board = new TaskBoard { TenantId = seed.TenantId, Name = "Requisiciones", Kind = TaskBoardKind.Activities, MobileScanEnabled = true };
        var column = new TaskBoardColumn { TenantId = seed.TenantId, BoardId = board.Id, Name = "Solicitud", SortOrder = 0 };
        ctx.AddRange(board, column);
        var card = await ctx.TaskItems.SingleAsync(t => t.Id == taskId);
        (card.BoardId, card.ColumnId) = (board.Id, column.Id);
        await ctx.SaveChangesAsync();
        var stages = new TaskStageService(ctx, _fixture.CreateFactory(seed.TenantId), engine, new NodeAssigneeResolver(ctx));
        var journey = await stages.GetJourneyAsync(taskId, seed.TenantUserId);
        Assert.True(journey.IsOk, journey.Error);
        Assert.Null(Assert.Single(journey.Value!.Targets).Route);

        var sent = await forms.SaveAsync(stepForm.ResponseId, Datos("Tubo 1/2", aprobador1), submit: true, seed.TenantUserId);
        Assert.True(sent.IsOk, sent.Error);
        ctx.ChangeTracker.Clear();
        var gwStep = await CurrentPendingStepAsync(ctx, instanceId);
        Assert.Equal(gw, gwStep.NodeId);
        Assert.Equal(aprobador1, gwStep.AssignedToTenantUserId);

        // --- La compuerta si ofrece SUS salidas, con el destino de cada una ---
        var gwNode = await NodoAsync(gw, aprobador1);
        Assert.Equal(new Guid?[] { env, re }.Order(), gwNode.Routes!.Select(r => r.TargetNodeId).Order());

        // --- Rechazo: reinicia en Solicitud, en un ciclo nuevo y a cargo de quien la pidio ---
        var rejected = await inbox.CompleteGatewayChoiceAsync(gwStep.Id, re, aprobador1, "corregir la medida");
        Assert.True(rejected.IsOk, rejected.Error);
        ctx.ChangeTracker.Clear();
        var again = await CurrentPendingStepAsync(ctx, instanceId);
        Assert.Equal((sol, 1, true), (again.NodeId, again.CycleIndex, again.IsCycleStart));
        Assert.Equal(seed.TenantUserId, again.AssignedToTenantUserId);

        // El formulario es el MISMO, con sus datos. Con la opcion ya llega editable; sin ella hay que reabrirlo.
        var afterReject = Assert.Single(await forms.GetTaskStepFormsAsync(taskId));
        Assert.Equal(stepForm.ResponseId, afterReject.ResponseId);
        Assert.Equal(reopenOnRestart ? FormResponseStatus.Draft : FormResponseStatus.Submitted, afterReject.ResponseStatus);
        Assert.Equal(reopenOnRestart ? FormFlowLinkStatus.Pending : FormFlowLinkStatus.Completed, afterReject.LinkStatus);
        Assert.Contains("Tubo 1/2", (await ctx.FormResponses.AsNoTracking().SingleAsync(r => r.Id == stepForm.ResponseId)).Data, StringComparison.Ordinal);
        if (!reopenOnRestart)
        {
            Assert.True((await forms.ReopenResponseAsync(stepForm.ResponseId, seed.TenantUserId)).IsOk);
        }
        Assert.Equal(1, await ctx.FormResponseAudits.CountAsync(a => a.FormResponseId == stepForm.ResponseId && a.Action == FormResponseAuditAction.Reopen));
        var fixedForm = await forms.SaveAsync(stepForm.ResponseId, Datos("Tubo 1/4", aprobador2), submit: submitFixed, seed.TenantUserId);
        Assert.True(fixedForm.IsOk, fixedForm.Error);
        ctx.ChangeTracker.Clear();

        if (!reopenOnRestart || !submitFixed)
        {
            // Reabierto a mano (o solo guardado), el formulario corregido NO avanza el flujo: el paso se cierra aparte.
            Assert.Equal(again.Id, (await CurrentPendingStepAsync(ctx, instanceId)).Id);
            var closed = await inbox.CompletePendingStepAsync(again.Id, seed.TenantUserId, null, null);
            Assert.True(closed.IsOk, closed.Error);
            ctx.ChangeTracker.Clear();
        }
        var second = await CurrentPendingStepAsync(ctx, instanceId);
        Assert.Equal(gw, second.NodeId);
        Assert.Equal(aprobador2, second.AssignedToTenantUserId);
        Assert.Contains("Tubo 1/4", (await ctx.FormResponses.AsNoTracking().SingleAsync(r => r.Id == stepForm.ResponseId)).Data, StringComparison.Ordinal);
    }

    /// <summary>Control: con la compuerta AUTOMATICA (sin asignacion) el paso anterior SI elige la ruta.</summary>
    [Fact]
    public async Task AutomaticGateway_PreviousStepStillOffersTheRoutes()
    {
        var seed = await SeedTenantAsync("Inbox Automatica");
        await using var ctx = _fixture.CreateContext(seed.TenantId);
        var tenantCtx = new TestTenantContext(seed.TenantId, seed.PlatformUserId);
        var engine = BuildEngine(ctx, seed);
        var flow = await PublishFlowAsync(engine, ctx, seed);
        var gwNode = await ctx.WorkflowNodes.SingleAsync(n => n.DefinitionId == flow.Id && n.BpmnElementId == "Gw_Ap");
        Assert.False(gwNode.AllowsAssignment);
        var created = await BuildTaskService(ctx, seed, engine).CreateAsync(
            new CreateTaskItemRequest("Automatica", seed.ActivityTypeId), seed.PlatformUserId, "Tester");
        Assert.True(created.IsOk, created.Error);

        var inbox = new WorkflowInboxService(ctx, tenantCtx, new NodeAssigneeResolver(ctx), engine, new WorkflowDesignService(ctx, engine), new NoOpAgentStepRunner());
        var cotId = flow.Nodes.Single(n => n.BpmnElementId == "Task_Cot").Id;
        var cot = (await inbox.GetTaskFlowDiagramAsync(created.Value!.Item.Id, seed.TenantUserId))!.Nodes.Single(n => n.NodeId == cotId);
        Assert.Equal(new[] { "Aprobada", "Rechazada" }, cot.Routes!.Select(r => r.Option).Order());
    }

    [Fact]
    public async Task Inbox_IsTenantIsolated()
    {
        var seedA = await SeedTenantAsync("Inbox A");
        var seedB = await SeedTenantAsync("Inbox B");

        Guid asesorAUserId;
        await using (var ctxA = _fixture.CreateContext(seedA.TenantId))
        {
            var tenantCtxA = new TestTenantContext(seedA.TenantId, seedA.PlatformUserId);
            var engineA = BuildEngine(ctxA, seedA);
            var (asesor, aprobador, _) = await SeedCargosAsync(ctxA, tenantCtxA, seedA);
            asesorAUserId = asesor.UserId;
            var definition = await PublishFlowAsync(engineA, ctxA, seedA);
            await AttachPoliciesAsync(ctxA, tenantCtxA, definition, asesor.CargoId, aprobador.CargoId);
            var taskService = BuildTaskService(ctxA, seedA, engineA);
            Assert.True((await taskService.CreateAsync(
                new CreateTaskItemRequest("Privado de A", seedA.ActivityTypeId), seedA.PlatformUserId, "A")).IsOk);
        }

        await using (var ctxB = _fixture.CreateContext(seedB.TenantId))
        {
            // El filtro global oculta pasos/instancias de A: aunque preguntemos por el usuario de A,
            // el contexto B no ve nada (y el usuario de A no existe en B).
            var tenantCtxB = new TestTenantContext(seedB.TenantId, seedB.PlatformUserId);
            var inboxB = new WorkflowInboxService(ctxB, tenantCtxB, new NodeAssigneeResolver(ctxB), BuildEngine(ctxB, seedB), new WorkflowDesignService(ctxB, BuildEngine(ctxB, seedB)), new NoOpAgentStepRunner());
            Assert.Empty(await inboxB.GetMyPendingStepsAsync(asesorAUserId));
            Assert.Empty(await ctxB.WorkflowStepHistories.ToListAsync());
        }
    }

    /// <summary>
    /// ADR-0220: con "Permitir reasignar el flujo", cambiar el encargado de la tarea mueve el paso vigente y deja
    /// al nuevo encargado como responsable, asi el SIGUIENTE paso (hereda del iniciador) le llega a el y no al creador.
    /// </summary>
    [Fact]
    public async Task AllowTaskReassignment_ReassignMovesCurrentAndFollowingInheritStartSteps()
    {
        var seed = await SeedTenantAsync("Inbox Reasignar");
        await using var ctx = _fixture.CreateContext(seed.TenantId);
        var tenantCtx = new TestTenantContext(seed.TenantId, seed.PlatformUserId);
        var engine = BuildEngine(ctx, seed);
        var design = new WorkflowDesignService(ctx, engine);

        var imported = (await engine.ImportBpmnAsync(new ImportBpmnRequest("INB-RE", "Flujo reasignable", InboxXml))).Value!;
        foreach (var n in imported.Nodes.Where(n => n.BpmnElementId is "Task_Req" or "Task_Cot"))
        {
            Assert.True((await design.SetNodeAssigneeAsync(n.Id, WorkflowAssigneeSource.InheritStart, null)).IsOk);
        }
        Assert.True((await engine.PublishAsync(imported.Id)).IsOk);
        Assert.True((await design.SetAllowTaskReassignmentAsync(imported.Id, true)).IsOk);
        Assert.True((await design.GetCanvasAsync(imported.Id))!.AllowTaskReassignment);
        var activityType = await ctx.ActivityTypes.SingleAsync(t => t.Id == seed.ActivityTypeId);
        activityType.WorkflowDefinitionId = imported.Id;
        await ctx.SaveChangesAsync();

        var taskService = BuildTaskService(ctx, seed, engine);
        var created = await taskService.CreateAsync(
            new CreateTaskItemRequest("Tarea reasignable", seed.ActivityTypeId), seed.PlatformUserId, "Tester");
        Assert.True(created.IsOk, created.Error);
        var taskId = created.Value!.Item.Id;
        var instanceId = (await ctx.TaskItems.AsNoTracking().SingleAsync(t => t.Id == taskId)).WorkflowInstanceId!.Value;
        var req = await CurrentPendingStepAsync(ctx, instanceId);
        Assert.Equal(seed.TenantUserId, req.AssignedToTenantUserId); // InheritStart -> el creador

        var nuevo = await AddTenantUserAsync(ctx, seed.TenantId, "nuevo");
        var assigned = await taskService.AssignAsync(taskId, nuevo, seed.PlatformUserId, "Tester");
        Assert.True(assigned.IsOk, assigned.Error);
        ctx.ChangeTracker.Clear();

        var reqAfter = await CurrentPendingStepAsync(ctx, instanceId);
        Assert.Equal(nuevo, reqAfter.AssignedToTenantUserId);
        Assert.Equal(nuevo, (await ctx.WorkflowInstances.AsNoTracking().SingleAsync(i => i.Id == instanceId)).StartedByTenantUserId);
        Assert.Contains(await ctx.TaskItemActivities.AsNoTracking().Where(a => a.TaskItemId == taskId).Select(a => a.Text).ToListAsync(),
            t => t.StartsWith("reasigno el flujo a", StringComparison.Ordinal));

        var inbox = new WorkflowInboxService(ctx, tenantCtx, new NodeAssigneeResolver(ctx), engine, design, new NoOpAgentStepRunner());
        var done = await inbox.CompletePendingStepAsync(reqAfter.Id, nuevo, null, null);
        Assert.True(done.IsOk, done.Error);
        ctx.ChangeTracker.Clear();
        var cot = await CurrentPendingStepAsync(ctx, instanceId);
        Assert.NotEqual(reqAfter.Id, cot.Id);
        Assert.Equal(nuevo, cot.AssignedToTenantUserId);
    }

    /// <summary>
    /// ADR-0220: archivar la tarea cancela su flujo (ADR-0150). Restaurada, "Reanudar flujo" revive el paso en
    /// que quedo; con la tarea archivada o con el flujo ya en marcha se rechaza.
    /// </summary>
    [Fact]
    public async Task ResumeCancelledFlow_AfterArchiveAndRestore_RevivesThePendingStep()
    {
        var seed = await SeedTenantAsync("Inbox Reanudar");
        await using var ctx = _fixture.CreateContext(seed.TenantId);
        var engine = BuildEngine(ctx, seed);
        await PublishFlowAsync(engine, ctx, seed);
        var design = new WorkflowDesignService(ctx, engine);

        var taskService = BuildTaskService(ctx, seed, engine);
        var created = await taskService.CreateAsync(
            new CreateTaskItemRequest("Tarea a reanudar", seed.ActivityTypeId), seed.PlatformUserId, "Tester");
        Assert.True(created.IsOk, created.Error);
        var taskId = created.Value!.Item.Id;
        var instanceId = (await ctx.TaskItems.AsNoTracking().SingleAsync(t => t.Id == taskId)).WorkflowInstanceId!.Value;
        var before = await CurrentPendingStepAsync(ctx, instanceId);

        Assert.True((await taskService.ArchiveAsync(taskId, seed.PlatformUserId, "Tester")).IsOk);
        ctx.ChangeTracker.Clear();
        Assert.Equal(WorkflowInstanceStatus.Cancelled,
            (await ctx.WorkflowInstances.AsNoTracking().SingleAsync(i => i.Id == instanceId)).Status);
        Assert.False((await design.ResumeInstanceAsync(instanceId, seed.PlatformUserId, "Tester")).IsOk); // archivada

        Assert.True((await taskService.RestoreAsync(taskId, seed.PlatformUserId, "Tester")).IsOk);
        ctx.ChangeTracker.Clear();
        var resumed = await design.ResumeInstanceAsync(instanceId, seed.PlatformUserId, "Tester");
        Assert.True(resumed.IsOk, resumed.Error);
        Assert.Equal(1, resumed.Value);
        ctx.ChangeTracker.Clear();

        var instance = await ctx.WorkflowInstances.AsNoTracking().SingleAsync(i => i.Id == instanceId);
        Assert.Equal(WorkflowInstanceStatus.Running, instance.Status);
        Assert.Null(instance.CompletedAt);
        var after = await CurrentPendingStepAsync(ctx, instanceId);
        Assert.Equal(before.Id, after.Id);
        Assert.Contains(await ctx.TaskItemActivities.AsNoTracking().Where(a => a.TaskItemId == taskId).Select(a => a.Text).ToListAsync(),
            t => t.StartsWith("reanudo el flujo", StringComparison.Ordinal));

        Assert.False((await design.ResumeInstanceAsync(instanceId, seed.PlatformUserId, "Tester")).IsOk); // ya en marcha
    }

    // Guarda de prueba: responde lo que diga Check y anota lo que le preguntaron.
    private sealed class FakeGuard : ITaskAdvanceGuard
    {
        public Func<TaskAdvanceRequest, TaskAdvanceVerdict> Check { get; set; } = _ => TaskAdvanceVerdict.Allow;
        public List<TaskAdvanceRequest> Seen { get; } = [];

        public Task<TaskAdvanceVerdict> CheckAsync(TaskAdvanceRequest request, CancellationToken cancellationToken)
        {
            Seen.Add(request);
            return Task.FromResult(Check(request));
        }
    }

    /// <summary>
    /// ADR-0267: un modulo puede impedir el avance o exigir motivo. Con el "no", nada cambia: ni el paso, ni los
    /// borradores del formulario, ni la tarjeta, ni el estado de la tarea. "Devuelto" exige motivo y reinicia.
    /// </summary>
    [Fact]
    public async Task AdvanceGuard_BlocksEveryDoor_AndReturnRequiresReason()
    {
        var seed = await SeedTenantAsync("Inbox Guarda");
        await using var ctx = _fixture.CreateContext(seed.TenantId);
        var tenantCtx = new TestTenantContext(seed.TenantId, seed.PlatformUserId);
        var guard = new FakeGuard();
        var gate = new TaskAdvanceGate([guard], Microsoft.Extensions.Logging.Abstractions.NullLogger<TaskAdvanceGate>.Instance);
        var engine = new WorkflowEngine(ctx, tenantCtx, new NoOpWorkflowRuleHook(), new NoOpTaskBroadcaster(), advanceGate: gate);
        var design = new WorkflowDesignService(ctx, engine, gate);
        var definitions = new FormDefinitionService(ctx, tenantCtx,
            new Ecorex.Application.MenuConfig.MenuConfigService(ctx, tenantCtx), new SequenceService(ctx, tenantCtx));
        var form = (await definitions.CreateAsync(new CreateFormDefinitionRequest("GUA-T", "Informe"))).Value!;
        Assert.True((await definitions.AddQuestionAsync(form.Id, new SaveFormQuestionRequest(null, "material", "Material", FormControlType.Text))).IsOk);
        Assert.True((await definitions.ActivateAsync(form.Id)).IsOk);

        var flow = (await engine.ImportBpmnAsync(new ImportBpmnRequest("GUA-01", "Con guarda", RequisicionXml))).Value!;
        Guid NodeId(string bpmnId) => flow.Nodes.Single(n => n.BpmnElementId == bpmnId).Id;
        var (sol, gw, re) = (NodeId("Task_Sol"), NodeId("Gw_Ap"), NodeId("Task_Re"));
        Assert.True((await engine.SetRestartTargetAsync(re, sol)).IsOk);
        Assert.True((await design.SetNodeAssigneeAsync(sol, WorkflowAssigneeSource.InheritStart, null)).IsOk);
        Assert.True((await design.SetNodeAssigneeAsync(gw, WorkflowAssigneeSource.InheritStart, null)).IsOk);
        (await ctx.WorkflowNodes.SingleAsync(n => n.Id == gw)).AllowsAssignment = true;
        ctx.WorkflowNodeForms.Add(new WorkflowNodeForm { TenantId = seed.TenantId, NodeId = sol, DefinitionId = form.Id });
        (await ctx.ActivityTypes.SingleAsync(t => t.Id == seed.ActivityTypeId)).WorkflowDefinitionId = flow.Id;
        var board = new TaskBoard { TenantId = seed.TenantId, Name = "Encargos", Kind = TaskBoardKind.Activities };
        var otro = new TaskBoard { TenantId = seed.TenantId, Name = "Otro", Kind = TaskBoardKind.Activities };
        var columnas = new[] { "Insumos", "Revision" }.Select((n, i) => new TaskBoardColumn { TenantId = seed.TenantId, BoardId = board.Id, Name = n, SortOrder = i }).ToList();
        ctx.AddRange(board, otro, new TaskBoardColumn { TenantId = seed.TenantId, BoardId = otro.Id, Name = "Entrada", SortOrder = 0 });
        ctx.AddRange(columnas);
        await ctx.SaveChangesAsync();
        Assert.True((await engine.PublishAsync(flow.Id)).IsOk);

        var tasks = new TaskItemService(ctx, tenantCtx, new SequenceService(ctx, tenantCtx), engine, new NoOpEmailSender(),
            new NodeAssigneeResolver(ctx), advanceGate: gate);
        var boards = new ActivityBoardService(ctx, tenantCtx, new SequenceService(ctx, tenantCtx), tasks, new AuditWriter(ctx),
            new NodeAssigneeResolver(ctx), _fixture.CreateFactory(seed.TenantId), gate);
        var inbox = new WorkflowInboxService(ctx, tenantCtx, new NodeAssigneeResolver(ctx), engine, design, new NoOpAgentStepRunner(), gate);
        var forms = new FormResponseService(ctx, engine, new SequenceService(ctx, tenantCtx), tenantCtx, new NoOpFormRecordBroadcaster(),
            new Ecorex.Application.Forms.Lookups.FormLookupService(Array.Empty<Ecorex.Application.Forms.Lookups.IFormLookupSource>()),
            new Ecorex.Application.Rules.RulesEngine(ctx, tenantCtx, new ServiceCollection().BuildServiceProvider()));

        var created = await tasks.CreateAsync(new CreateTaskItemRequest("Encargo", seed.ActivityTypeId), seed.PlatformUserId, "Tester");
        Assert.True(created.IsOk, created.Error);
        var taskId = created.Value!.Item.Id;
        var card = await ctx.TaskItems.SingleAsync(t => t.Id == taskId);
        (card.BoardId, card.ColumnId) = (board.Id, columnas[1].Id);
        await ctx.SaveChangesAsync();
        var instanceId = card.WorkflowInstanceId!.Value;
        var stepForm = Assert.Single(await forms.GetTaskStepFormsAsync(taskId));
        Assert.True((await forms.SaveAsync(stepForm.ResponseId,
            new Dictionary<string, FormFieldValue> { ["material"] = new("Tubo", "Text") }, submit: false, seed.TenantUserId)).IsOk);
        ctx.ChangeTracker.Clear();
        Assert.Empty(guard.Seen); // crear la tarea y arrancar el flujo no es avanzar

        // --- Con el modulo negando, ninguna puerta cambia nada ---
        guard.Check = _ => TaskAdvanceVerdict.Deny("Falta la firma del socio.");
        var step = await CurrentPendingStepAsync(ctx, instanceId);
        var errores = new List<string?>
        {
            (await inbox.CompletePendingStepAsync(step.Id, seed.TenantUserId, null, null)).Error,
            (await engine.CompleteStepAsync(instanceId, step.Id, seed.TenantUserId)).Error,
            (await engine.RestartInstanceAsync(instanceId, null, null, seed.TenantUserId, "otra vez")).Error,
            (await boards.MoveTaskAsync(taskId, columnas[0].Id, 0, seed.PlatformUserId, "Tester")).Error,
            (await boards.RemoveFromBoardAsync(taskId, seed.PlatformUserId, "Tester")).Error,
            (await tasks.ArchiveAsync(taskId, seed.PlatformUserId, "Tester")).Error,
            (await tasks.ChangeStatusAsync(taskId, TaskItemStatus.Done, null, seed.PlatformUserId, "Tester")).Error,
            (await design.CancelInstanceAsync(instanceId, seed.PlatformUserId)).Error,
        };
        // Quien mueve de tablero debe poder ver el destino; el sembrado de la prueba no es Owner: el tablero es abierto.
        errores.Add((await boards.MoveTaskToBoardAsync(taskId, otro.Id, null, seed.PlatformUserId, "Tester")).Error);
        Assert.All(errores, e => Assert.Equal("Falta la firma del socio.", e));
        Assert.Equal(new[] { TaskAdvanceKind.CompleteStep, TaskAdvanceKind.CompleteStep, TaskAdvanceKind.RestartFlow, TaskAdvanceKind.MoveColumn,
            TaskAdvanceKind.RemoveFromBoard, TaskAdvanceKind.Archive, TaskAdvanceKind.ChangeStatus, TaskAdvanceKind.CancelFlow, TaskAdvanceKind.TransferBoard }, guard.Seen.Select(r => r.Kind));
        Assert.All(guard.Seen, r => Assert.Equal((seed.TenantId, taskId, instanceId, seed.TenantUserId),
            (r.TenantId, r.TaskItemId, r.InstanceId!.Value, r.ActorTenantUserId!.Value))); // siempre el usuario de la empresa, tambien desde el tablero
        var move = guard.Seen.Single(r => r.Kind == TaskAdvanceKind.MoveColumn);
        Assert.Equal((1, 0, false), (move.FromColumnOrder, move.ToColumnOrder, move.ToColumnIsDone));
        await ctx.SaveChangesAsync(); // si algo hubiera quedado modificado en memoria, aqui se guardaria
        ctx.ChangeTracker.Clear();
        Assert.Equal(step.Id, (await CurrentPendingStepAsync(ctx, instanceId)).Id);
        Assert.Equal(FormResponseStatus.Draft, (await ctx.FormResponses.AsNoTracking().SingleAsync(r => r.Id == stepForm.ResponseId)).Status);
        var igual = await ctx.TaskItems.AsNoTracking().SingleAsync(t => t.Id == taskId);
        Assert.Equal((board.Id, columnas[1].Id, false), (igual.BoardId!.Value, igual.ColumnId!.Value, igual.IsArchived));
        Assert.NotEqual(TaskItemStatus.Done, igual.Status);

        // --- Permitido: el paso cierra y envia su borrador ---
        guard.Check = r => r.Kind == TaskAdvanceKind.ChooseRoute && r.TargetBpmnElementId == "Task_Re"
            ? TaskAdvanceVerdict.RequireReason("Por que devuelves?") : TaskAdvanceVerdict.Allow;
        var cerrado = await inbox.CompletePendingStepAsync(step.Id, seed.TenantUserId, null, null);
        Assert.True(cerrado.IsOk, cerrado.Error);
        ctx.ChangeTracker.Clear();
        Assert.Equal(FormResponseStatus.Submitted, (await ctx.FormResponses.AsNoTracking().SingleAsync(r => r.Id == stepForm.ResponseId)).Status);
        var gwStep = await CurrentPendingStepAsync(ctx, instanceId);
        Assert.Equal(gw, gwStep.NodeId);

        // --- Devolver pide motivo; con el, reinicia y el motivo queda en el paso ---
        guard.Seen.Clear();
        var sinMotivo = await inbox.CompleteGatewayChoiceAsync(gwStep.Id, re, seed.TenantUserId, " ");
        Assert.Equal((WorkflowEngineStatus.ReasonRequired, "Por que devuelves?"), (sinMotivo.Status, sinMotivo.Error));
        ctx.ChangeTracker.Clear();
        Assert.Equal(gwStep.Id, (await CurrentPendingStepAsync(ctx, instanceId)).Id);
        var devuelto = await inbox.CompleteGatewayChoiceAsync(gwStep.Id, re, seed.TenantUserId, "corregir el margen");
        Assert.True(devuelto.IsOk, devuelto.Error);
        Assert.Equal("corregir el margen", guard.Seen[^1].Reason);
        ctx.ChangeTracker.Clear();
        Assert.Equal("corregir el margen", (await ctx.WorkflowStepHistories.AsNoTracking().SingleAsync(s => s.Id == gwStep.Id)).ApprovalComment);
        var otraVuelta = await CurrentPendingStepAsync(ctx, instanceId);
        Assert.Equal((sol, 1), (otraVuelta.NodeId, otraVuelta.CycleIndex));

        // --- Agente y enlace de cliente llegan sin persona identificada: el modulo puede negarlos ---
        guard.Check = r => r.ActorTenantUserId is null ? TaskAdvanceVerdict.Deny("Lo decide una persona.") : TaskAdvanceVerdict.Allow;
        Assert.Equal("Lo decide una persona.", (await engine.CompleteStepAsync(instanceId, otraVuelta.Id, null, executedByAiAgentId: Guid.NewGuid())).Error);
        Assert.NotNull(guard.Seen[^1].ActorAiAgentId);

        // --- Reabrir un paso y mover con motivo ---
        ctx.ChangeTracker.Clear();
        Assert.True((await inbox.CompletePendingStepAsync(otraVuelta.Id, seed.TenantUserId, null, null)).IsOk);
        guard.Check = r => r.Kind == TaskAdvanceKind.ReopenStep ? TaskAdvanceVerdict.Deny("No se reabre.") : TaskAdvanceVerdict.RequireReason("Motivo?");
        ctx.ChangeTracker.Clear();
        Assert.Equal("No se reabre.", (await inbox.ReopenStepAsync(otraVuelta.Id, seed.TenantUserId)).Error);
        Assert.Equal(TaskCoreStatus.ReasonRequired, (await boards.MoveTaskAsync(taskId, columnas[0].Id, 0, seed.PlatformUserId, "Tester")).Status);
        Assert.True((await boards.MoveTaskAsync(taskId, columnas[0].Id, 0, seed.PlatformUserId, "Tester", moveNote: "faltan soportes")).IsOk);
        var vistos = guard.Seen.Count;
        Assert.True((await boards.MoveTaskAsync(taskId, columnas[0].Id, 0, seed.PlatformUserId, "Tester")).IsOk); // reordenar no consulta
        Assert.Equal(vistos, guard.Seen.Count);
        Assert.Contains(await ctx.TaskItemActivities.AsNoTracking().Where(a => a.TaskItemId == taskId).Select(a => a.Text).ToListAsync(),
            t => t.Contains("Motivo: faltan soportes", StringComparison.Ordinal));

        // --- Con permiso del modulo, cancelar el flujo si lo detiene ---
        guard.Check = _ => TaskAdvanceVerdict.Allow;
        Assert.True((await design.CancelInstanceAsync(instanceId, seed.PlatformUserId)).IsOk);
        ctx.ChangeTracker.Clear();
        Assert.Equal(WorkflowInstanceStatus.Cancelled, (await ctx.WorkflowInstances.AsNoTracking().SingleAsync(i => i.Id == instanceId)).Status);
    }

    private static Task<WorkflowStepHistory> CurrentPendingStepAsync(EcorexDbContext ctx, Guid instanceId)
        => ctx.WorkflowStepHistories.AsNoTracking()
            .SingleAsync(s => s.InstanceId == instanceId && s.IsCurrent && s.Status == WorkflowStepStatus.Pending);

    // ---- Helpers ----

    private async Task<WorkflowDefinitionDto> PublishFlowAsync(
        IWorkflowEngine engine, EcorexDbContext ctx, SeedData seed)
    {
        var imported = (await engine.ImportBpmnAsync(new ImportBpmnRequest("INB-01", "Flujo inbox", InboxXml))).Value!;
        var restartEnd = imported.Nodes.Single(n => n.BpmnElementId == "End_Re");
        var restartTarget = imported.Nodes.Single(n => n.BpmnElementId == "Task_Cot");
        Assert.True((await engine.SetRestartTargetAsync(restartEnd.Id, restartTarget.Id)).IsOk);
        Assert.True((await engine.PublishAsync(imported.Id)).IsOk);

        var activityType = await ctx.ActivityTypes.SingleAsync(t => t.Id == seed.ActivityTypeId);
        activityType.WorkflowDefinitionId = imported.Id;
        await ctx.SaveChangesAsync();
        return imported;
    }

    private static async Task AttachPoliciesAsync(
        EcorexDbContext ctx, ITenantContext tenantCtx, WorkflowDefinitionDto definition,
        Guid asesorCargoId, Guid aprobadorCargoId)
    {
        var policySvc = new WorkflowNodePolicyService(ctx, tenantCtx);
        var reqNode = definition.Nodes.Single(n => n.BpmnElementId == "Task_Req");
        var cotNode = definition.Nodes.Single(n => n.BpmnElementId == "Task_Cot");
        Assert.True((await policySvc.AddNodePolicyAsync(reqNode.Id, asesorCargoId)).IsOk);
        Assert.True((await policySvc.AddNodePolicyAsync(cotNode.Id, aprobadorCargoId)).IsOk);
    }

    /// <summary>Crea 2 cargos (Asesor, Aprobador) con funcionarios ligados a 2 usuarios + un extrano.</summary>
    private async Task<(CargoSeed Asesor, CargoSeed Aprobador, Guid ExtranoUserId)> SeedCargosAsync(
        EcorexDbContext ctx, ITenantContext tenantCtx, SeedData seed)
    {
        var asesorUser = await AddTenantUserAsync(ctx, seed.TenantId, "asesor");
        var aprobadorUser = await AddTenantUserAsync(ctx, seed.TenantId, "aprobador");
        var extranoUser = await AddTenantUserAsync(ctx, seed.TenantId, "extrano");

        var org = new OrgUnitService(ctx, tenantCtx);
        var asesorDep = (await org.CreateAsync(new SaveOrgUnitRequest("Comercial", Classifier: OrgUnitClassifier.Dependencia))).Value!;
        var asesorCargo = (await org.CreateAsync(new SaveOrgUnitRequest("Asesor Comercial", ParentId: asesorDep.Id, Classifier: OrgUnitClassifier.Cargo))).Value!;
        Assert.True((await org.CreateAsync(new SaveOrgUnitRequest("Asesor Persona", ParentId: asesorCargo.Id, Classifier: OrgUnitClassifier.Funcionario, TenantUserId: asesorUser))).IsOk);

        var aprobadorDep = (await org.CreateAsync(new SaveOrgUnitRequest("Finanzas", Classifier: OrgUnitClassifier.Dependencia))).Value!;
        var aprobadorCargo = (await org.CreateAsync(new SaveOrgUnitRequest("Aprobador", ParentId: aprobadorDep.Id, Classifier: OrgUnitClassifier.Cargo))).Value!;
        Assert.True((await org.CreateAsync(new SaveOrgUnitRequest("Aprobador Persona", ParentId: aprobadorCargo.Id, Classifier: OrgUnitClassifier.Funcionario, TenantUserId: aprobadorUser))).IsOk);

        return (new CargoSeed(asesorCargo.Id, asesorUser), new CargoSeed(aprobadorCargo.Id, aprobadorUser), extranoUser);
    }

    /// <summary>Re-lee los cargos ya sembrados (por nombre) en un contexto nuevo.</summary>
    private static async Task<(CargoSeed Asesor, CargoSeed Aprobador, Guid ExtranoUserId)> LoadCargosAsync(
        EcorexDbContext ctx, SeedData seed)
    {
        var asesorCargo = await ctx.OrgUnits.AsNoTracking().SingleAsync(u => u.Name == "Asesor Comercial");
        var aprobadorCargo = await ctx.OrgUnits.AsNoTracking().SingleAsync(u => u.Name == "Aprobador");
        var asesorUser = await ctx.OrgUnits.AsNoTracking().Where(u => u.Name == "Asesor Persona").Select(u => u.TenantUserId!.Value).SingleAsync();
        var aprobadorUser = await ctx.OrgUnits.AsNoTracking().Where(u => u.Name == "Aprobador Persona").Select(u => u.TenantUserId!.Value).SingleAsync();
        return (new CargoSeed(asesorCargo.Id, asesorUser), new CargoSeed(aprobadorCargo.Id, aprobadorUser), Guid.Empty);
    }

    private static async Task<Guid> AddTenantUserAsync(EcorexDbContext ctx, Guid tenantId, string tag)
    {
        var platformUser = new PlatformUser
        {
            Email = $"{tag}-{Guid.NewGuid():N}@inbox.test",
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
        return tenantUser.Id;
    }

    private sealed record CargoSeed(Guid CargoId, Guid UserId);

    private static WorkflowEngine BuildEngine(EcorexDbContext ctx, SeedData seed)
        => new(ctx, new TestTenantContext(seed.TenantId, seed.PlatformUserId),
            new NoOpWorkflowRuleHook(), new NoOpTaskBroadcaster());

    private static TaskItemService BuildTaskService(EcorexDbContext ctx, SeedData seed, IWorkflowEngine engine)
    {
        var tenantContext = new TestTenantContext(seed.TenantId, seed.PlatformUserId);
        return new TaskItemService(ctx, tenantContext, new SequenceService(ctx, tenantContext), engine, new NoOpEmailSender(), new NodeAssigneeResolver(ctx));
    }

    private async Task<SeedData> SeedTenantAsync(string name)
    {
        var tenantId = Guid.CreateVersion7();
        await using (var ctx = _fixture.CreateContext(tenantId: null))
        {
            ctx.Tenants.Add(new Tenant { Id = tenantId, Name = name });
            await ctx.SaveChangesAsync();
        }

        Guid tenantUserId;
        Guid platformUserId;
        Guid activityTypeId;
        await using (var ctx = _fixture.CreateContext(tenantId))
        {
            var platformUser = new PlatformUser
            {
                Email = $"owner-{tenantId:N}@inbox.test",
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
            var activityType = new ActivityType
            {
                TenantId = tenantId,
                Category = "General",
                Name = "Con flujo inbox"
            };
            ctx.ActivityTypes.Add(activityType);
            await ctx.SaveChangesAsync();
            tenantUserId = tenantUser.Id;
            platformUserId = platformUser.Id;
            activityTypeId = activityType.Id;
        }
        return new SeedData(tenantId, tenantUserId, platformUserId, activityTypeId);
    }

    private sealed record SeedData(Guid TenantId, Guid TenantUserId, Guid PlatformUserId, Guid ActivityTypeId);

    private sealed class TestTenantContext(Guid? tenantId, Guid? userId = null) : ITenantContext
    {
        public Guid? TenantId { get; } = tenantId;
        public Guid? UserId { get; } = userId;
    }
}

/// <summary>Matriz dual, motor PostgreSQL (contenedor efimero postgres:16-alpine).</summary>
public sealed class WorkflowInboxTests_Postgres
    : WorkflowInboxTestsBase, IClassFixture<PostgresTenantIsolationFixture>
{
    public WorkflowInboxTests_Postgres(PostgresTenantIsolationFixture fixture) : base(fixture)
    {
    }
}

/// <summary>Matriz dual, motor SQL Server (contenedor efimero mssql/server:2022-latest).</summary>
public sealed class WorkflowInboxTests_SqlServer
    : WorkflowInboxTestsBase, IClassFixture<SqlServerTenantIsolationFixture>
{
    public WorkflowInboxTests_SqlServer(SqlServerTenantIsolationFixture fixture) : base(fixture)
    {
    }
}

/// <summary>Runner no-op para los tests de la bandeja: estos no ejercen la cancelacion/timeout de pasos de
/// agente, solo necesitan satisfacer la dependencia del ctor de WorkflowInboxService.</summary>
internal sealed class NoOpAgentStepRunner : IWorkflowAgentStepRunner
{
    public Task<WorkflowAgentStepOutcome> RunAsync(Guid stepId, CancellationToken cancellationToken = default)
        => Task.FromResult(WorkflowAgentStepOutcome.NoAgent);

    public Task<bool> CancelAsync(Guid stepId, Guid actorTenantUserId, CancellationToken cancellationToken = default)
        => Task.FromResult(false);

    public Task<bool> TimeoutAsync(Guid stepId, CancellationToken cancellationToken = default)
        => Task.FromResult(false);
}
