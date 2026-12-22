using System.Text.Json;
using Ecorex.Application.Common;
using Ecorex.Application.Organization;
using Ecorex.Application.Forms;
using Ecorex.Application.Rules;
using Ecorex.Application.Rules.Verbs;
using Ecorex.Application.Tenancy;
using Ecorex.Application.Workflows;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Ecorex.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Ecorex.Integration.Tests;

/// <summary>
/// Tests de integracion del RulesEngine (FASE 4 ola 3, ADR-0016) en matriz dual
/// PostgreSQL / SQL Server, reutilizando los fixtures de TenantIsolation. Cubre:
/// (1) ExecuteRule escribe SIEMPRE historial (exito, fallo y verbo no registrado -> error
/// tipado) con TTL de 90 dias, (2) regla de campo PASAR_CAMPOS end-to-end: el dispatcher
/// aplica las acciones y el guardado de la respuesta persiste el FormData cambiado,
/// (3) regla autonoma con AutoCompleteStep hace avanzar el flujo al activar el nodo,
/// (4) aislamiento cross-tenant de documentos/reglas/historial, y (5) el worker TTL borra
/// SOLO los logs expirados (en todos los tenants).
/// </summary>
public abstract class RulesEngineTestsBase
{
    private readonly TenantIsolationDbFixture _fixture;

    protected RulesEngineTestsBase(TenantIsolationDbFixture fixture) => _fixture = fixture;

    // ---- (1) Historial SIEMPRE (exito y fallo) con TTL ----

    [Fact]
    public async Task ExecuteRule_AlwaysWritesHistory_OnSuccessFailureAndUnknownVerb()
    {
        var seed = await SeedTenantAsync("Rules Historial");
        await using var ctx = _fixture.CreateContext(seed.TenantId);
        var engine = BuildEngine(ctx, seed);
        var documents = new RuleDocumentService(ctx, new TestTenantContext(seed.TenantId, seed.PlatformUserId), engine);

        var document = (await documents.CreateDocumentAsync(new SaveRuleDocumentRequest(
            "RUL-T01", "Documento de prueba", "FORMULARIOS", Status: RuleStatus.Active))).Value!;

        // Regla valida (NOTIFICAR) -> Success en historial.
        var okRule = (await documents.CreateRuleAsync(document.Id, new SaveRuleRequest(
            "Notifica", "NOTIFICAR", ParamsJson: """{"message":"hola"}""", Status: RuleStatus.Active))).Value!;
        var okResult = await engine.ExecuteRuleAsync(okRule.Id, RuleInvocation.Manual(seed.TenantUserId));
        Assert.True(okResult.IsOk, okResult.Error);
        Assert.Equal(RuleExecutionStatus.Success, okResult.Value!.Status);

        // Regla con params invalidos (PASAR_CAMPOS sin mappings pasa la validacion del
        // descriptor? no: mappings es obligatorio, asi que se crea directo en la base
        // para simular una configuracion rota) -> Failed en historial.
        var badRule = new Rule
        {
            TenantId = seed.TenantId,
            DocumentId = document.Id,
            Name = "Copia rota",
            VerbName = "PASAR_CAMPOS",
            ParamsJson = """{"mappings":"no-es-arreglo"}""",
            Status = RuleStatus.Active,
            SortOrder = 1
        };
        ctx.Rules.Add(badRule);
        await ctx.SaveChangesAsync();
        var badResult = await engine.ExecuteRuleAsync(badRule.Id, RuleInvocation.Manual());
        Assert.True(badResult.IsOk, badResult.Error);
        Assert.Equal(RuleExecutionStatus.Failed, badResult.Value!.Status);
        Assert.NotNull(badResult.Value.ErrorMessage);

        // Verbo NO registrado (el ejecutor legacy hacia Activator.CreateInstance; aqui es
        // un error TIPADO) -> Invalid + Failed en historial.
        var unknownRule = new Rule
        {
            TenantId = seed.TenantId,
            DocumentId = document.Id,
            Name = "Verbo fantasma",
            VerbName = "EXECUTE_SQL",
            Status = RuleStatus.Active,
            SortOrder = 2
        };
        ctx.Rules.Add(unknownRule);
        await ctx.SaveChangesAsync();
        var unknownResult = await engine.ExecuteRuleAsync(unknownRule.Id, RuleInvocation.Manual());
        Assert.Equal(RuleServiceStatus.Invalid, unknownResult.Status);
        Assert.Contains("Verbo no registrado", unknownResult.Error);
        Assert.Equal(RuleExecutionStatus.Failed, unknownResult.Value!.Status);

        // Historial: 3 filas (exito + fallo + verbo desconocido), todas con TTL ~90 dias.
        var logs = await ctx.RuleExecutionLogs.AsNoTracking()
            .OrderBy(l => l.CreatedAt).ToListAsync();
        Assert.Equal(3, logs.Count);
        Assert.Equal(RuleExecutionStatus.Success, logs[0].Status);
        Assert.Equal(seed.TenantUserId, logs[0].ExecutedByTenantUserId);
        Assert.Equal(RuleExecutionStatus.Failed, logs[1].Status);
        Assert.Equal(RuleExecutionStatus.Failed, logs[2].Status);
        Assert.Equal("Verbo fantasma", logs[2].RuleNameSnapshot);
        Assert.All(logs, l =>
        {
            Assert.Equal(RuleTriggerKind.Manual, l.TriggerKind);
            var ttl = l.ExpiresAt - l.CreatedAt;
            Assert.InRange(ttl.TotalDays, 89, 91);
        });

        // La regla con historial NO se puede borrar (append-only): error tipado.
        var deleteBlocked = await documents.DeleteRuleAsync(okRule.Id);
        Assert.Equal(RuleServiceStatus.Invalid, deleteBlocked.Status);
    }

    // ---- (2) Regla de campo aplicada al guardar cambia el FormData (end-to-end) ----

    [Fact]
    public async Task FieldRule_PasarCampos_ChangesFormDataOnSave()
    {
        var seed = await SeedTenantAsync("Rules Campo");
        await using var ctx = _fixture.CreateContext(seed.TenantId);
        var tenantContext = new TestTenantContext(seed.TenantId, seed.PlatformUserId);
        var engine = BuildEngine(ctx, seed);
        var documents = new RuleDocumentService(ctx, tenantContext, engine);
        var definitions = new FormDefinitionService(ctx, tenantContext, new Ecorex.Application.MenuConfig.MenuConfigService(ctx, tenantContext), new Ecorex.Application.Tenancy.SequenceService(ctx, tenantContext));
        var responses = new FormResponseService(ctx, BuildWorkflowEngine(ctx, seed, engine), new SequenceService(ctx, tenantContext), tenantContext, new NoOpFormRecordBroadcaster(), new Ecorex.Application.Forms.Lookups.FormLookupService(System.Array.Empty<Ecorex.Application.Forms.Lookups.IFormLookupSource>()), engine);
        var dispatcher = new FormRuleDispatcher(ctx, engine);

        // Formulario con 2 campos texto y regla PASAR_CAMPOS origen -> destino, vinculada
        // a la pregunta 'origen' (FormFieldRule).
        var form = (await definitions.CreateAsync(new CreateFormDefinitionRequest("FRM-RUL", "Con reglas"))).Value!;
        var origen = (await definitions.AddQuestionAsync(form.Id, new SaveFormQuestionRequest(
            null, "origen", "Origen", FormControlType.Text, Required: true))).Value!;
        Assert.True((await definitions.AddQuestionAsync(form.Id, new SaveFormQuestionRequest(
            null, "destino", "Destino", FormControlType.Text))).IsOk);
        Assert.True((await definitions.ActivateAsync(form.Id)).IsOk);

        var document = (await documents.CreateDocumentAsync(new SaveRuleDocumentRequest(
            "RUL-T02", "Reglas de campo", "FORMULARIOS", Status: RuleStatus.Active))).Value!;
        var rule = (await documents.CreateRuleAsync(document.Id, new SaveRuleRequest(
            "Copiar origen a destino", "PASAR_CAMPOS",
            ParamsJson: """{"mappings":[{"source":"origen","target":"destino"}]}""",
            Status: RuleStatus.Active))).Value!;
        Assert.True((await documents.LinkToQuestionAsync(rule.Id, origen.Id)).IsOk);

        // El dispatcher reporta el campo disparador al renderer.
        var triggers = await dispatcher.GetTriggerFieldCodesAsync(form.Id);
        Assert.Contains("origen", triggers);

        // Cambio del campo -> ejecutar reglas -> aplicar acciones (mismo camino del
        // renderer via FormRuleUiState) -> guardar la respuesta.
        var draft = (await responses.GetOrCreateDraftAsync(form.Id, "REF-RUL")).Value!;
        var values = new Dictionary<string, string?>(StringComparer.Ordinal) { ["origen"] = "Cliente Alfa" };
        var outcome = await dispatcher.OnFieldChangedAsync(form.Id, "origen", values, draft.Id, seed.TenantUserId);
        Assert.Single(outcome.Executions);
        Assert.Equal(RuleExecutionStatus.Success, outcome.Executions[0].Status);
        var uiState = new FormRuleUiState();
        uiState.Apply(outcome.Actions, values);
        Assert.Equal("Cliente Alfa", values["destino"]);

        var document2 = values.ToDictionary(kv => kv.Key, kv => new FormFieldValue(kv.Value, "Text"), StringComparer.Ordinal);
        var saved = await responses.SaveAsync(draft.Id, document2, submit: true, seed.TenantUserId);
        Assert.True(saved.IsOk, saved.Error);

        // El FormData persistido quedo con el valor copiado por la regla.
        var read = await responses.GetAsync(draft.Id);
        Assert.Equal("Cliente Alfa", read!.Data["destino"].Value);

        // Y la ejecucion quedo en el historial con disparador FormField.
        var log = await ctx.RuleExecutionLogs.AsNoTracking().SingleAsync(l => l.RuleId == rule.Id);
        Assert.Equal(RuleTriggerKind.FormField, log.TriggerKind);
        Assert.Equal(RuleExecutionStatus.Success, log.Status);
    }

    // ---- (3) Regla autonoma con AutoCompleteStep avanza el flujo ----

    [Fact]
    public async Task AutonomousNodeRule_WithAutoCompleteStep_AdvancesWorkflow()
    {
        var seed = await SeedTenantAsync("Rules Flujo");
        await using var ctx = _fixture.CreateContext(seed.TenantId);
        var tenantContext = new TestTenantContext(seed.TenantId, seed.PlatformUserId);
        var engine = BuildEngine(ctx, seed);
        var documents = new RuleDocumentService(ctx, tenantContext, engine);
        // WorkflowEngine con el hook REAL (WorkflowRuleHook), como en produccion.
        var workflowEngine = BuildWorkflowEngine(ctx, seed, engine);

        var workflow = (await workflowEngine.ImportBpmnAsync(new ImportBpmnRequest(
            "RUL-FLOW", "Flujo con regla autonoma", LinearXml))).Value!;
        Assert.True((await workflowEngine.PublishAsync(workflow.Id)).IsOk);
        var nodeA = workflow.Nodes.Single(n => n.BpmnElementId == "Task_A");

        var document = (await documents.CreateDocumentAsync(new SaveRuleDocumentRequest(
            "RUL-T03", "Reglas de flujo", "PROCESOS", Status: RuleStatus.Active))).Value!;
        var rule = (await documents.CreateRuleAsync(document.Id, new SaveRuleRequest(
            "Consecutivo y avanza", "ASIGNAR_CONSECUTIVO",
            ParamsJson: """{"sequenceCode":"RULT","prefix":"R-","padding":4,"autoComplete":true}""",
            Status: RuleStatus.Active))).Value!;
        Assert.True((await documents.LinkToNodeAsync(rule.Id, nodeA.Id, isAutonomous: true)).IsOk,
            "el vinculo nodo->regla debe crearse");

        // Arrancar la instancia: al activar Task_A la regla autonoma corre, pide
        // AutoCompleteStep y el motor avanza en cascada hasta Task_B.
        var started = await workflowEngine.StartInstanceAsync(workflow.Id);
        Assert.True(started.IsOk, started.Error);
        var current = Assert.Single(started.Value!.CurrentSteps);
        Assert.Equal("Task_B", current.BpmnElementId);

        // El paso de Task_A quedo Completed por la regla (comentario del hook).
        var stepA = await ctx.WorkflowStepHistories.AsNoTracking()
            .SingleAsync(s => s.InstanceId == started.Value.Id && s.NodeId == nodeA.Id);
        Assert.Equal(WorkflowStepStatus.Completed, stepA.Status);
        Assert.Contains("reglas autonomas", stepA.ApprovalComment ?? "");

        // Historial con disparador WorkflowNode + el consecutivo emitido existe.
        var log = await ctx.RuleExecutionLogs.AsNoTracking().SingleAsync(l => l.RuleId == rule.Id);
        Assert.Equal(RuleTriggerKind.WorkflowNode, log.TriggerKind);
        Assert.Equal(RuleExecutionStatus.Success, log.Status);
        var sequence = await ctx.TenantSequences.AsNoTracking().SingleAsync(s => s.Code == "RULT");
        Assert.True(sequence.NextValue > 1);
    }

    // ---- (4) Aislamiento cross-tenant ----

    [Fact]
    public async Task DocumentsRulesAndHistory_AreIsolatedBetweenTenants()
    {
        var seedA = await SeedTenantAsync("Rules Tenant A");
        var seedB = await SeedTenantAsync("Rules Tenant B");

        Guid ruleId;
        await using (var ctxA = _fixture.CreateContext(seedA.TenantId))
        {
            var engineA = BuildEngine(ctxA, seedA);
            var documentsA = new RuleDocumentService(ctxA, new TestTenantContext(seedA.TenantId, seedA.PlatformUserId), engineA);
            var document = (await documentsA.CreateDocumentAsync(new SaveRuleDocumentRequest(
                "RUL-A", "Documento A", "FORMULARIOS", Status: RuleStatus.Active))).Value!;
            var rule = (await documentsA.CreateRuleAsync(document.Id, new SaveRuleRequest(
                "Regla A", "NOTIFICAR", ParamsJson: """{"message":"aislada"}""", Status: RuleStatus.Active))).Value!;
            ruleId = rule.Id;
            Assert.True((await engineA.ExecuteRuleAsync(ruleId, RuleInvocation.Manual())).IsOk);
        }

        await using (var ctxB = _fixture.CreateContext(seedB.TenantId))
        {
            // El filtro global oculta documentos, reglas, vinculos e historial de A.
            Assert.Empty(await ctxB.RuleDocuments.ToListAsync());
            Assert.Empty(await ctxB.Rules.ToListAsync());
            Assert.Empty(await ctxB.RuleExecutionLogs.ToListAsync());

            var engineB = BuildEngine(ctxB, seedB);
            var documentsB = new RuleDocumentService(ctxB, new TestTenantContext(seedB.TenantId, seedB.PlatformUserId), engineB);
            Assert.Empty(await documentsB.ListDocumentsAsync(includeArchived: true));
            Assert.Empty(await documentsB.ListExecutionLogsAsync());

            // Ejecutar la regla de A desde B: NotFound tipado, sin historial fantasma.
            var crossExecution = await engineB.ExecuteRuleAsync(ruleId, RuleInvocation.Manual());
            Assert.Equal(RuleServiceStatus.NotFound, crossExecution.Status);
            Assert.Empty(await ctxB.RuleExecutionLogs.ToListAsync());
        }
    }

    // ---- (5) Worker TTL: borra SOLO expirados ----

    [Fact]
    public async Task TtlCleaner_DeletesOnlyExpiredLogs_AcrossTenants()
    {
        var seedA = await SeedTenantAsync("Rules TTL A");
        var seedB = await SeedTenantAsync("Rules TTL B");

        // Historial real en A (2 ejecuciones) y B (1): una de A y la de B se expiran a mano.
        Guid expiredA;
        Guid aliveA;
        await using (var ctxA = _fixture.CreateContext(seedA.TenantId))
        {
            var engineA = BuildEngine(ctxA, seedA);
            var documentsA = new RuleDocumentService(ctxA, new TestTenantContext(seedA.TenantId, seedA.PlatformUserId), engineA);
            var document = (await documentsA.CreateDocumentAsync(new SaveRuleDocumentRequest(
                "RUL-TTL", "TTL", "FORMULARIOS", Status: RuleStatus.Active))).Value!;
            var rule = (await documentsA.CreateRuleAsync(document.Id, new SaveRuleRequest(
                "TTL", "NOTIFICAR", ParamsJson: """{"message":"ttl"}""", Status: RuleStatus.Active))).Value!;
            await engineA.ExecuteRuleAsync(rule.Id, RuleInvocation.Manual());
            await engineA.ExecuteRuleAsync(rule.Id, RuleInvocation.Manual());

            var logs = await ctxA.RuleExecutionLogs.OrderBy(l => l.CreatedAt).ToListAsync();
            Assert.Equal(2, logs.Count);
            logs[0].ExpiresAt = DateTimeOffset.UtcNow.AddDays(-1);
            expiredA = logs[0].Id;
            aliveA = logs[1].Id;
            await ctxA.SaveChangesAsync();
        }
        Guid expiredB;
        await using (var ctxB = _fixture.CreateContext(seedB.TenantId))
        {
            var engineB = BuildEngine(ctxB, seedB);
            var documentsB = new RuleDocumentService(ctxB, new TestTenantContext(seedB.TenantId, seedB.PlatformUserId), engineB);
            var document = (await documentsB.CreateDocumentAsync(new SaveRuleDocumentRequest(
                "RUL-TTL", "TTL B", "FORMULARIOS", Status: RuleStatus.Active))).Value!;
            var rule = (await documentsB.CreateRuleAsync(document.Id, new SaveRuleRequest(
                "TTL B", "NOTIFICAR", ParamsJson: """{"message":"ttl"}""", Status: RuleStatus.Active))).Value!;
            await engineB.ExecuteRuleAsync(rule.Id, RuleInvocation.Manual());
            var log = await ctxB.RuleExecutionLogs.SingleAsync();
            log.ExpiresAt = DateTimeOffset.UtcNow.AddMinutes(-5);
            expiredB = log.Id;
            await ctxB.SaveChangesAsync();
        }

        // El worker corre SIN tenant (SystemTenantContext): borra expirados de TODOS los
        // tenants y respeta los vigentes.
        await using (var ctxSystem = _fixture.CreateContext(tenantId: null))
        {
            var cleaner = new RuleExecutionLogCleaner(ctxSystem);
            var deleted = await cleaner.CleanupExpiredAsync(DateTimeOffset.UtcNow);
            Assert.Equal(2, deleted);

            // Solo los tenants de ESTE test (el contenedor se comparte con los otros
            // tests de la clase y sus logs vigentes no son de este escenario).
            var remaining = await ctxSystem.RuleExecutionLogs.IgnoreQueryFilters()
                .Where(l => l.TenantId == seedA.TenantId || l.TenantId == seedB.TenantId)
                .ToListAsync();
            var survivor = Assert.Single(remaining);
            Assert.Equal(aliveA, survivor.Id);
            Assert.NotEqual(expiredA, survivor.Id);
            Assert.NotEqual(expiredB, survivor.Id);

            // Segunda pasada: idempotente, nada que borrar.
            Assert.Equal(0, await cleaner.CleanupExpiredAsync(DateTimeOffset.UtcNow));
        }
    }

    // ---- (6) Metricas 30d + lista plana (modulo /reglas, ADR-0023) ----

    [Fact]
    public async Task TenantStatsAndRuleMetrics_UseThirtyDayWindow_AndFlatListBringsDocument()
    {
        var seed = await SeedTenantAsync("Rules Metricas");
        await using var ctx = _fixture.CreateContext(seed.TenantId);
        var engine = BuildEngine(ctx, seed);
        var documents = new RuleDocumentService(ctx, new TestTenantContext(seed.TenantId, seed.PlatformUserId), engine);

        var document = (await documents.CreateDocumentAsync(new SaveRuleDocumentRequest(
            "RUL-MET", "Metricas", "FORMULARIOS", Status: RuleStatus.Active))).Value!;
        var okRule = (await documents.CreateRuleAsync(document.Id, new SaveRuleRequest(
            "Notifica bien", "NOTIFICAR", ParamsJson: """{"message":"ok"}""", Status: RuleStatus.Active))).Value!;
        var badRule = new Rule
        {
            TenantId = seed.TenantId,
            DocumentId = document.Id,
            Name = "Copia rota",
            VerbName = "PASAR_CAMPOS",
            ParamsJson = """{"mappings":"no-es-arreglo"}""",
            Status = RuleStatus.Active,
            SortOrder = 1
        };
        ctx.Rules.Add(badRule);
        await ctx.SaveChangesAsync();

        // 2 exitos + 1 fallo dentro de la ventana.
        Assert.True((await engine.ExecuteRuleAsync(okRule.Id, RuleInvocation.Manual())).IsOk);
        Assert.True((await engine.ExecuteRuleAsync(okRule.Id, RuleInvocation.Manual())).IsOk);
        Assert.True((await engine.ExecuteRuleAsync(badRule.Id, RuleInvocation.Manual())).IsOk);

        // Y una ejecucion VIEJA (41 dias) de la regla buena: queda fuera de la ventana de 30.
        var old = await ctx.RuleExecutionLogs
            .Where(l => l.RuleId == okRule.Id)
            .OrderBy(l => l.CreatedAt).FirstAsync();
        old.CreatedAt = DateTimeOffset.UtcNow.AddDays(-41);
        await ctx.SaveChangesAsync();

        var stats = await documents.GetTenantStatsAsync();
        Assert.Equal(1, stats.Documents);
        Assert.Equal(2, stats.Rules);
        Assert.Equal(2, stats.Executions30d);
        Assert.NotNull(stats.SuccessRate30d);
        Assert.Equal(0.5, stats.SuccessRate30d!.Value, precision: 3); // 1 exito / (1 exito + 1 fallo)
        Assert.NotNull(stats.AvgDurationMs30d);

        var okMetrics = await documents.GetRuleMetricsAsync(okRule.Id);
        Assert.Equal(1, okMetrics.Executions30d); // la otra quedo fuera de la ventana
        Assert.Equal(1, okMetrics.Success30d);
        Assert.Equal(0, okMetrics.Failed30d);
        Assert.Equal(1.0, okMetrics.SuccessRate30d!.Value, precision: 3);

        var badMetrics = await documents.GetRuleMetricsAsync(badRule.Id);
        Assert.Equal(1, badMetrics.Executions30d);
        Assert.Equal(0.0, badMetrics.SuccessRate30d!.Value, precision: 3);

        // Lista plana con el documento como categoria (panel izquierdo de /reglas).
        var flat = await documents.ListAllRulesAsync();
        Assert.Equal(2, flat.Count);
        Assert.All(flat, r =>
        {
            Assert.Equal("RUL-MET", r.DocumentCode);
            Assert.Equal("FORMULARIOS", r.DocumentCategory);
        });

        // Documento archivado: sale de la lista plana salvo que se pida.
        Assert.True((await documents.SetDocumentArchivedAsync(document.Id, true)).IsOk);
        Assert.Empty(await documents.ListAllRulesAsync());
        Assert.Equal(2, (await documents.ListAllRulesAsync(includeArchivedDocuments: true)).Count);

        // El historial ahora resuelve el nombre del ejecutor (null => "Sistema" en la UI).
        var logs = await documents.ListExecutionLogsAsync(ruleId: okRule.Id);
        Assert.All(logs, l => Assert.Null(l.ExecutedByName));
    }

    // ---- (7) Duplicar regla: mismo documento, sin vinculos, en Development ----

    [Fact]
    public async Task DuplicateRule_ClonesInSameDocument_WithoutLinksAndInDevelopment()
    {
        var seed = await SeedTenantAsync("Rules Duplicar");
        await using var ctx = _fixture.CreateContext(seed.TenantId);
        var tenantContext = new TestTenantContext(seed.TenantId, seed.PlatformUserId);
        var engine = BuildEngine(ctx, seed);
        var documents = new RuleDocumentService(ctx, tenantContext, engine);
        var definitions = new FormDefinitionService(ctx, tenantContext, new Ecorex.Application.MenuConfig.MenuConfigService(ctx, tenantContext), new Ecorex.Application.Tenancy.SequenceService(ctx, tenantContext));

        var document = (await documents.CreateDocumentAsync(new SaveRuleDocumentRequest(
            "RUL-DUP", "Duplicados", "FORMULARIOS", Status: RuleStatus.Active))).Value!;
        var rule = (await documents.CreateRuleAsync(document.Id, new SaveRuleRequest(
            "Original", "PASAR_CAMPOS",
            ParamsJson: """{"mappings":[{"source":"a","target":"b"}]}""",
            SortOrder: 3, Status: RuleStatus.Active))).Value!;

        // La original tiene un vinculo a pregunta: el clon NO debe heredarlo.
        var form = (await definitions.CreateAsync(new CreateFormDefinitionRequest("FRM-DUP", "Para duplicar"))).Value!;
        var question = (await definitions.AddQuestionAsync(form.Id, new SaveFormQuestionRequest(
            null, "a", "Campo A", FormControlType.Text))).Value!;
        Assert.True((await documents.LinkToQuestionAsync(rule.Id, question.Id)).IsOk);

        var copy = (await documents.DuplicateRuleAsync(rule.Id)).Value!;
        Assert.Equal(document.Id, copy.DocumentId);
        Assert.Equal("Original (copia)", copy.Name);
        // Comparacion SEMANTICA: el jsonb de Postgres normaliza los espacios del texto.
        Assert.True(System.Text.Json.Nodes.JsonNode.DeepEquals(
            System.Text.Json.Nodes.JsonNode.Parse(rule.ParamsJson!),
            System.Text.Json.Nodes.JsonNode.Parse(copy.ParamsJson!)));
        Assert.Equal(rule.SortOrder + 1, copy.SortOrder);
        Assert.Equal(RuleStatus.Development, copy.Status);
        Assert.Empty(await documents.ListFormLinksAsync(copy.Id));
        Assert.Single(await documents.ListFormLinksAsync(rule.Id));

        // Duplicar una regla inexistente: NotFound tipado.
        Assert.Equal(RuleServiceStatus.NotFound,
            (await documents.DuplicateRuleAsync(Guid.CreateVersion7())).Status);

        // Mover de documento via UpdateRule (select Documento del editor).
        var target = (await documents.CreateDocumentAsync(new SaveRuleDocumentRequest(
            "RUL-DUP2", "Destino", "PROCESOS", Status: RuleStatus.Active))).Value!;
        var moved = await documents.UpdateRuleAsync(copy.Id, new SaveRuleRequest(
            copy.Name, copy.VerbName, copy.Description, copy.SortOrder, copy.ParamsJson,
            copy.Status, DocumentId: target.Id));
        Assert.True(moved.IsOk, moved.Error);
        Assert.Equal(target.Id, moved.Value!.DocumentId);

        var badMove = await documents.UpdateRuleAsync(copy.Id, new SaveRuleRequest(
            copy.Name, copy.VerbName, copy.Description, copy.SortOrder, copy.ParamsJson,
            copy.Status, DocumentId: Guid.CreateVersion7()));
        Assert.Equal(RuleServiceStatus.NotFound, badMove.Status);
    }

    // ---- Helpers ----

    /// <summary>start -> Task_A -> Task_B -> end (mismo fixture sintetico del motor).</summary>
    private const string LinearXml = """
        <bpmn:definitions xmlns:bpmn="http://www.omg.org/spec/BPMN/20100524/MODEL" id="rul" targetNamespace="http://ecorex.local/bpmn">
          <bpmn:process id="P_Rules">
            <bpmn:startEvent id="Start_1" name="Inicio" />
            <bpmn:task id="Task_A" name="Paso con regla" />
            <bpmn:task id="Task_B" name="Paso humano" />
            <bpmn:endEvent id="End_1" name="Fin" />
            <bpmn:sequenceFlow id="F1" sourceRef="Start_1" targetRef="Task_A" />
            <bpmn:sequenceFlow id="F2" sourceRef="Task_A" targetRef="Task_B" />
            <bpmn:sequenceFlow id="F3" sourceRef="Task_B" targetRef="End_1" />
          </bpmn:process>
        </bpmn:definitions>
        """;

    [Fact]
    public async Task CrearTarea_ConSubcategoria_CaeEnElTableroDelConcepto()
    {
        // Verbo CREAR_TAREA (form publico de leads): clasificada por concepto, sin BoardId -> el servicio
        // real deriva el tablero del concepto y la ubica en su PRIMERA columna; el solicitante sale del form.
        var seed = await SeedTenantAsync("Reglas CrearTarea");
        Guid subcategoriaId, boardId, firstColumnId;
        await using (var ctx = _fixture.CreateContext(seed.TenantId))
        {
            var board = new TaskBoard { TenantId = seed.TenantId, Name = "Registros de lead", Kind = TaskBoardKind.Activities };
            ctx.TaskBoards.Add(board);
            var prospecto = new TaskBoardColumn { TenantId = seed.TenantId, BoardId = board.Id, Name = "Prospecto", SortOrder = 0 };
            var cerrado = new TaskBoardColumn { TenantId = seed.TenantId, BoardId = board.Id, Name = "Cerrado", SortOrder = 1, IsDone = true };
            ctx.TaskBoardColumns.AddRange(prospecto, cerrado);
            var categoria = new ActividadCategoria { TenantId = seed.TenantId, Codigo = "CAT-01", Nombre = "Comercial" };
            ctx.ActividadCategorias.Add(categoria);
            var sub = new ActividadSubcategoria
            {
                TenantId = seed.TenantId,
                CategoriaId = categoria.Id,
                Codigo = "CAT-01-05",
                Nombre = "Leads",
                TaskBoardId = board.Id,
                TaskBoardColumnId = cerrado.Id
            };
            ctx.ActividadSubcategorias.Add(sub);
            await ctx.SaveChangesAsync();
            subcategoriaId = sub.Id;
            boardId = board.Id;
            firstColumnId = prospecto.Id;
        }

        await using (var ctx = _fixture.CreateContext(seed.TenantId))
        {
            var tenantContext = new TestTenantContext(seed.TenantId, seed.PlatformUserId);
            var engine = BuildEngine(ctx, seed);
            var verb = new CrearTareaVerb(new TaskItemService(ctx, tenantContext, new SequenceService(ctx, tenantContext),
                new WorkflowEngine(ctx, tenantContext, new WorkflowRuleHook(engine), new NoOpTaskBroadcaster()),
                new NoOpEmailSender(), new NodeAssigneeResolver(ctx)));
            var paramsJson = $$"""{"subcategoriaId":"{{subcategoriaId}}","titleTemplate":"Lead - {nombre} - {empresa}","assigneeUserId":"{{seed.TenantUserId}}","requesterNameField":"nombre","requesterPhoneField":"telefono","marcaCreadaField":"tarea"}""";
            var context = new RuleContext
            {
                TenantId = seed.TenantId,
                RuleId = Guid.CreateVersion7(),
                TriggerKind = RuleTriggerKind.FormField,
                Params = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(paramsJson)!,
                FormData = new Dictionary<string, string?>
                {
                    ["nombre"] = "Juan Perez",
                    ["empresa"] = "ACME",
                    ["telefono"] = "573001112233"
                }
            };

            var result = await verb.ExecuteAsync(context, CancellationToken.None);

            Assert.True(result.Success, result.Message);
            Assert.False(string.IsNullOrWhiteSpace(context.FormData["tarea"]));
        }

        await using (var ctx = _fixture.CreateContext(seed.TenantId))
        {
            var task = await ctx.TaskItems.AsNoTracking().SingleAsync(t => t.Title == "Lead - Juan Perez - ACME");
            Assert.Equal(subcategoriaId, task.SubcategoriaId);
            Assert.Equal(boardId, task.BoardId);
            Assert.Equal(firstColumnId, task.ColumnId);
            Assert.Equal(seed.TenantUserId, task.AssigneeTenantUserId);
            Assert.Equal("Juan Perez", task.RequesterName);
            Assert.Equal("573001112233", task.RequesterPhone);
        }
    }

    [Fact]
    public async Task CrearTarea_ConPrefill_DejaElBorradorDelFormularioLlenoYEditable()
    {
        // Caso SOLDARCO: el lead del formulario publico crea la tarea y su FRM-LEAD nace LLENO (borrador editable),
        // anclado al numero de la tarea, copiando por codigo de campo (+ mapeo) y con la ubicacion JSON tal cual.
        var seed = await SeedTenantAsync("Reglas CrearTarea Prefill");
        Guid subcategoriaId;
        await using (var ctx = _fixture.CreateContext(seed.TenantId))
        {
            var board = new TaskBoard { TenantId = seed.TenantId, Name = "f1.REGISTROS DE LEAD", Kind = TaskBoardKind.Activities };
            ctx.TaskBoards.Add(board);
            ctx.TaskBoardColumns.Add(new TaskBoardColumn { TenantId = seed.TenantId, BoardId = board.Id, Name = "Nuevo", SortOrder = 0 });
            var categoria = new ActividadCategoria { TenantId = seed.TenantId, Codigo = "CAT-02", Nombre = "Comercial" };
            ctx.ActividadCategorias.Add(categoria);
            var sub = new ActividadSubcategoria
            {
                TenantId = seed.TenantId,
                CategoriaId = categoria.Id,
                Codigo = "CAT-02-01",
                Nombre = "Leads web",
                TaskBoardId = board.Id
            };
            ctx.ActividadSubcategorias.Add(sub);
            await ctx.SaveChangesAsync();
            subcategoriaId = sub.Id;
        }

        const string ubicacion = """{"pais":"Colombia","departamento":"Valle","ciudad":"Cali"}""";
        await using (var ctx = _fixture.CreateContext(seed.TenantId))
        {
            var tenantContext = new TestTenantContext(seed.TenantId, seed.PlatformUserId);
            var engine = BuildEngine(ctx, seed);
            var definitions = new FormDefinitionService(ctx, tenantContext, new Ecorex.Application.MenuConfig.MenuConfigService(ctx, tenantContext), new SequenceService(ctx, tenantContext));
            var responses = new FormResponseService(ctx, BuildWorkflowEngine(ctx, seed, engine), new SequenceService(ctx, tenantContext), tenantContext, new NoOpFormRecordBroadcaster(), new Ecorex.Application.Forms.Lookups.FormLookupService(System.Array.Empty<Ecorex.Application.Forms.Lookups.IFormLookupSource>()), engine);
            var lead = (await definitions.CreateAsync(new CreateFormDefinitionRequest("FRM-LEAD", "Registro de lead"))).Value!;
            foreach (var (code, type) in new[] { ("nombre", FormControlType.Text), ("empresa", FormControlType.Text), ("ubicacion", FormControlType.Geografia), ("necesidad", FormControlType.TextArea) })
            {
                Assert.True((await definitions.AddQuestionAsync(lead.Id, new SaveFormQuestionRequest(null, code, code, type))).IsOk);
            }
            Assert.True((await definitions.ActivateAsync(lead.Id)).IsOk);

            var verb = new CrearTareaVerb(new TaskItemService(ctx, tenantContext, new SequenceService(ctx, tenantContext),
                new WorkflowEngine(ctx, tenantContext, new WorkflowRuleHook(engine), new NoOpTaskBroadcaster()),
                new NoOpEmailSender(), new NodeAssigneeResolver(ctx)), responses);
            RuleContext Context(string prefillCode) => new()
            {
                TenantId = seed.TenantId,
                RuleId = Guid.CreateVersion7(),
                TriggerKind = RuleTriggerKind.FormSubmit,
                Params = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(
                    $$"""{"subcategoriaId":"{{subcategoriaId}}","titleTemplate":"Lead - {nombre}","assigneeUserId":"{{seed.TenantUserId}}","marcaCreadaField":"tarea","prefillFormCode":"{{prefillCode}}","prefillMapping":"{\"interes\":\"necesidad\"}"}""")!,
                FormData = new Dictionary<string, string?>
                {
                    ["nombre"] = "Ana Gomez",
                    ["empresa"] = "Metalicas SAS",
                    ["ubicacion"] = ubicacion,
                    ["interes"] = "Soldadura MIG",
                    ["solo_origen"] = "no existe en FRM-LEAD"
                }
            };

            var result = await verb.ExecuteAsync(Context("FRM-LEAD"), CancellationToken.None);
            Assert.True(result.Success, result.Message);
            Assert.Contains("FRM-LEAD prellenado (4 campos)", result.Message);

            var task = await ctx.TaskItems.AsNoTracking().SingleAsync(t => t.Title == "Lead - Ana Gomez");
            // La UI abre el formulario del paso por GetOrCreateDraftAsync(def, numero): debe traer ESTE borrador lleno.
            var draft = (await responses.GetOrCreateDraftAsync(lead.Id, task.Number)).Value!;
            Assert.Equal(FormResponseStatus.Draft, draft.Status);
            Assert.Equal("Ana Gomez", draft.Data["nombre"].Value);
            Assert.Equal("Metalicas SAS", draft.Data["empresa"].Value);
            Assert.Equal(ubicacion, draft.Data["ubicacion"].Value);
            Assert.Equal("Geografia", draft.Data["ubicacion"].Type);
            Assert.Equal("Soldadura MIG", draft.Data["necesidad"].Value);
            Assert.False(draft.Data.ContainsKey("solo_origen"));
            Assert.False(draft.Data.ContainsKey("tarea")); // la marca no se copia

            // Idempotente: repetir no crea otra respuesta ni pisa la existente.
            var again = await responses.PrefillDraftAsync("FRM-LEAD", task.Number,
                new Dictionary<string, string?> { ["nombre"] = "Otro" });
            Assert.True(again.IsOk);
            Assert.False(again.Value!.Created);
            Assert.Equal(0, again.Value.Filled);
            Assert.Equal(1, await ctx.FormResponses.CountAsync(r => r.DefinitionId == lead.Id && r.Reference == task.Number));

            // Codigo inexistente: la tarea se crea igual y el problema queda como nota.
            var sinForm = await verb.ExecuteAsync(Context("NO-EXISTE"), CancellationToken.None);
            Assert.True(sinForm.Success, sinForm.Message);
            Assert.Contains("No se prellena NO-EXISTE", sinForm.Message);
        }
    }

    /// <summary>
    /// ADR-0258: crear una actividad de linea crea UNA tarea para su responsable, con su vencimiento, y el numero queda
    /// en la actividad. Editarla no crea otra. Si la regla falla, la actividad queda y quien guarda recibe el aviso.
    /// </summary>
    [Fact]
    public async Task CrearTarea_DesdeUnaActividadDeLinea_QuedaEnlazada_YAvisaSiFalla()
    {
        var seed = await SeedTenantAsync("Reglas Actividad Tarea");
        await using var ctx = _fixture.CreateContext(seed.TenantId);
        var board = new TaskBoard { TenantId = seed.TenantId, Name = "Leads", Kind = TaskBoardKind.Activities };
        ctx.TaskBoards.Add(board);
        ctx.TaskBoardColumns.Add(new TaskBoardColumn { TenantId = seed.TenantId, BoardId = board.Id, Name = "Nuevo", SortOrder = 0 });
        var categoria = new ActividadCategoria { TenantId = seed.TenantId, Codigo = "CAT-04", Nombre = "Comercial" };
        ctx.ActividadCategorias.Add(categoria);
        var sub = new ActividadSubcategoria { TenantId = seed.TenantId, CategoriaId = categoria.Id, Codigo = "CAT-04-01", Nombre = "Actividad comercial", TaskBoardId = board.Id };
        ctx.ActividadSubcategorias.Add(sub);
        await ctx.SaveChangesAsync();

        var tenantContext = new TestTenantContext(seed.TenantId, seed.PlatformUserId);
        var engine = BuildEngine(ctx, seed);
        var definitions = new FormDefinitionService(ctx, tenantContext, new Ecorex.Application.MenuConfig.MenuConfigService(ctx, tenantContext), new SequenceService(ctx, tenantContext));
        var responses = new FormResponseService(ctx, BuildWorkflowEngine(ctx, seed, engine), new SequenceService(ctx, tenantContext), tenantContext, new NoOpFormRecordBroadcaster(), new Ecorex.Application.Forms.Lookups.FormLookupService(System.Array.Empty<Ecorex.Application.Forms.Lookups.IFormLookupSource>()), engine);

        async Task<Guid> DefinitionAsync(string code, params (string Code, FormControlType Type)[] fields)
        {
            var id = (await definitions.CreateAsync(new CreateFormDefinitionRequest(code, code))).Value!.Id;
            foreach (var (field, type) in fields)
            {
                Assert.True((await definitions.AddQuestionAsync(id, new SaveFormQuestionRequest(null, field, field, type))).IsOk);
            }
            Assert.True((await definitions.ActivateAsync(id)).IsOk);
            return id;
        }
        var parentDef = await DefinitionAsync("FRM-LEAD-ACT", ("detalle", FormControlType.TextArea));
        var childDef = await DefinitionAsync("FRM-ACT-TAREA", ("objetivo", FormControlType.Text), ("asignacion", FormControlType.Text),
            ("fecha", FormControlType.Date), ("tarea_creada", FormControlType.Text));
        var documents = new RuleDocumentService(ctx, tenantContext, engine);
        Assert.True((await documents.EnsureFormSubmitVerbRuleAsync(childDef, CrearTareaVerb.VerbName, "Crear tarea de la actividad",
            $$"""{"subcategoriaId":"{{sub.Id}}","titleTemplate":"{objetivo}","assigneeField":"asignacion","dueDateField":"fecha","marcaCreadaField":"tarea_creada"}""")).IsOk);

        var parent = (await responses.GetOrCreateDraftAsync(parentDef, "REF-ACT-TAREA")).Value!.Id;
        var row = Guid.NewGuid().ToString("N");
        Dictionary<string, FormFieldValue> Data(string objetivo, string responsable) => new()
        {
            ["objetivo"] = new(objetivo, "Text"),
            ["asignacion"] = new(responsable, "Text"),
            ["fecha"] = new("2026-12-24", "Date"),
        };

        var created = await responses.CreateRowRecordAsync(parent, "detalle", row, Guid.CreateVersion7(), childDef,
            Data("Visitar planta", seed.TenantUserId.ToString()), seed.TenantUserId);
        Assert.True(created.IsOk, created.Error);
        Assert.Null(created.Value!.Notice);
        ctx.ChangeTracker.Clear();
        var task = await ctx.TaskItems.AsNoTracking().SingleAsync(t => t.SubcategoriaId == sub.Id);
        Assert.Equal(("Visitar planta", (Guid?)seed.TenantUserId, (Guid?)board.Id), (task.Title, task.AssigneeTenantUserId, task.BoardId));
        Assert.Equal(new DateTimeOffset(2026, 12, 25, 4, 59, 0, TimeSpan.Zero), task.DueDate!.Value.ToUniversalTime());
        Assert.Equal(task.Number, created.Value.Data["tarea_creada"].Value);
        var stored = (await responses.GetAsync(created.Value.Id))!;
        Assert.Equal(task.Number, stored.Data["tarea_creada"].Value);

        // Editar conserva el numero y no crea otra tarea.
        var edited = new Dictionary<string, FormFieldValue>(stored.Data) { ["objetivo"] = new("Visitar planta 2", "Text") };
        Assert.True((await responses.SaveRowRecordAsync(created.Value.Id, edited, seed.TenantUserId)).IsOk);
        Assert.Equal(task.Number, (await responses.GetAsync(created.Value.Id))!.Data["tarea_creada"].Value);
        Assert.Equal(1, await ctx.TaskItems.CountAsync(t => t.SubcategoriaId == sub.Id));

        // Responsable que no es de la empresa: no hay tarea, pero la actividad queda y se avisa.
        var failed = await responses.CreateRowRecordAsync(parent, "detalle", row, Guid.CreateVersion7(), childDef,
            Data("Llamar", Guid.CreateVersion7().ToString()), seed.TenantUserId);
        Assert.True(failed.IsOk, failed.Error);
        Assert.Contains("Llamar", failed.Value!.Notice);
        Assert.NotNull(await responses.GetAsync(failed.Value.Id));
        Assert.Equal(1, await ctx.TaskItems.CountAsync(t => t.SubcategoriaId == sub.Id));
    }

    [Fact]
    public async Task CrearTarea_DescripcionLegible_LeeTiposYOpcionesDelFormularioOrigen()
    {
        // ADR-0252 (SOLDARCO): con la definicion del formulario origen, la opcion sale con su etiqueta y la
        // ubicacion como "Ciudad, Departamento, Pais"; el campo vacio no aparece.
        var seed = await SeedTenantAsync("Reglas CrearTarea Legible");
        Guid subcategoriaId;
        await using (var ctx = _fixture.CreateContext(seed.TenantId))
        {
            var board = new TaskBoard { TenantId = seed.TenantId, Name = "Leads", Kind = TaskBoardKind.Activities };
            ctx.TaskBoards.Add(board);
            ctx.TaskBoardColumns.Add(new TaskBoardColumn { TenantId = seed.TenantId, BoardId = board.Id, Name = "Nuevo", SortOrder = 0 });
            var categoria = new ActividadCategoria { TenantId = seed.TenantId, Codigo = "CAT-03", Nombre = "Comercial" };
            ctx.ActividadCategorias.Add(categoria);
            var sub = new ActividadSubcategoria { TenantId = seed.TenantId, CategoriaId = categoria.Id, Codigo = "CAT-03-01", Nombre = "Leads", TaskBoardId = board.Id };
            ctx.ActividadSubcategorias.Add(sub);
            await ctx.SaveChangesAsync();
            subcategoriaId = sub.Id;
        }

        await using (var ctx = _fixture.CreateContext(seed.TenantId))
        {
            var tenantContext = new TestTenantContext(seed.TenantId, seed.PlatformUserId);
            var engine = BuildEngine(ctx, seed);
            var definitions = new FormDefinitionService(ctx, tenantContext, new Ecorex.Application.MenuConfig.MenuConfigService(ctx, tenantContext), new SequenceService(ctx, tenantContext));
            var web = (await definitions.CreateAsync(new CreateFormDefinitionRequest("FRM-LEAD-WEB", "Lead web"))).Value!;
            Assert.True((await definitions.AddQuestionAsync(web.Id, new SaveFormQuestionRequest(null, "necesidad", "Necesidad", FormControlType.TextArea))).IsOk);
            Assert.True((await definitions.AddQuestionAsync(web.Id, new SaveFormQuestionRequest(null, "area", "Area de interes", FormControlType.Radio,
                OptionsJson: """[{"id":"soldadura","label":"Soldadura"},{"id":"partes_repuestos","label":"Partes y repuestos"}]"""))).IsOk);
            Assert.True((await definitions.AddQuestionAsync(web.Id, new SaveFormQuestionRequest(null, "ubicacion", "Ubicacion", FormControlType.Geografia))).IsOk);
            Assert.True((await definitions.AddQuestionAsync(web.Id, new SaveFormQuestionRequest(null, "telefono", "Telefono", FormControlType.Text))).IsOk);

            var verb = new CrearTareaVerb(new TaskItemService(ctx, tenantContext, new SequenceService(ctx, tenantContext),
                new WorkflowEngine(ctx, tenantContext, new WorkflowRuleHook(engine), new NoOpTaskBroadcaster()),
                new NoOpEmailSender(), new NodeAssigneeResolver(ctx)), db: ctx);
            var context = new RuleContext
            {
                TenantId = seed.TenantId,
                RuleId = Guid.CreateVersion7(),
                TriggerKind = RuleTriggerKind.FormSubmit,
                FormDefinitionId = web.Id,
                Params = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(
                    $$"""{"subcategoriaId":"{{subcategoriaId}}","titleTemplate":"Lead legible","assigneeUserId":"{{seed.TenantUserId}}","descriptionFields":[{"field":"necesidad"},{"field":"area","label":"Area"},{"field":"ubicacion"},{"field":"telefono"}]}""")!,
                FormData = new Dictionary<string, string?>
                {
                    ["necesidad"] = "",
                    ["area"] = "partes_repuestos",
                    ["ubicacion"] = """{"Pais":"Colombia","Departamento":"Cordoba","Ciudad":"Lorica"}""",
                    ["telefono"] = "3001112233"
                }
            };

            var result = await verb.ExecuteAsync(context, CancellationToken.None);
            Assert.True(result.Success, result.Message);

            var task = await ctx.TaskItems.AsNoTracking().SingleAsync(t => t.Title == "Lead legible");
            Assert.Equal("Area: Partes y repuestos\nUbicacion: Lorica, Cordoba, Colombia\nTelefono: 3001112233", task.Description);
        }
    }

    /// <summary>
    /// Motor de reglas con el REGISTRO TIPADO real de los 5 verbos, cableado a mano contra
    /// el contexto EF del fixture (espeja DependencyInjection). Los verbos que dependen de
    /// ITaskItemService/IWorkflowEngine se registran con factory diferida, igual que en el
    /// scope real (el motor resuelve al ejecutar, no al construirse).
    /// </summary>
    private static RulesEngine BuildEngine(EcorexDbContext ctx, SeedData seed)
    {
        var tenantContext = new TestTenantContext(seed.TenantId, seed.PlatformUserId);
        RulesEngine engine = null!;
        var services = new ServiceCollection();
        services.AddSingleton<IRuleVerb>(new PasarCamposVerb());
        services.AddSingleton<IRuleVerb>(new BloquearCampoPorCondicionVerb());
        services.AddSingleton<IRuleVerb>(_ => new AsignarConsecutivoVerb(new SequenceService(ctx, tenantContext), ctx));
        services.AddSingleton<IRuleVerb>(_ => new GenerarTareasDesdeTablaVerb(
            new TaskItemService(ctx, tenantContext, new SequenceService(ctx, tenantContext),
                new WorkflowEngine(ctx, tenantContext, new WorkflowRuleHook(engine), new NoOpTaskBroadcaster()), new NoOpEmailSender(), new NodeAssigneeResolver(ctx))));
        services.AddSingleton<IRuleVerb>(_ => new NotificarVerb(ctx));
        services.AddSingleton<IRuleVerb>(_ => new CrearTareaVerb(
            new TaskItemService(ctx, tenantContext, new SequenceService(ctx, tenantContext),
                new WorkflowEngine(ctx, tenantContext, new WorkflowRuleHook(engine), new NoOpTaskBroadcaster()), new NoOpEmailSender(), new NodeAssigneeResolver(ctx)), db: ctx));
        var provider = services.BuildServiceProvider();
        engine = new RulesEngine(ctx, tenantContext, provider);
        return engine;
    }

    /// <summary>WorkflowEngine con el hook REAL del RulesEngine (como en produccion).</summary>
    private static WorkflowEngine BuildWorkflowEngine(EcorexDbContext ctx, SeedData seed, IRulesEngine engine)
        => new(ctx, new TestTenantContext(seed.TenantId, seed.PlatformUserId),
            new WorkflowRuleHook(engine), new NoOpTaskBroadcaster());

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
                Email = $"user-{tenantId:N}@rules.test",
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
                Name = "Con reglas"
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
public sealed class RulesEngineTests_Postgres
    : RulesEngineTestsBase, IClassFixture<PostgresTenantIsolationFixture>
{
    public RulesEngineTests_Postgres(PostgresTenantIsolationFixture fixture)
        : base(fixture)
    {
    }
}

/// <summary>Matriz dual, motor SQL Server (contenedor efimero mssql/server:2022-latest).</summary>
public sealed class RulesEngineTests_SqlServer
    : RulesEngineTestsBase, IClassFixture<SqlServerTenantIsolationFixture>
{
    public RulesEngineTests_SqlServer(SqlServerTenantIsolationFixture fixture)
        : base(fixture)
    {
    }
}
