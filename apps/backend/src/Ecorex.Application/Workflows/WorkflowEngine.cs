using Ecorex.Application.Common;
using Ecorex.Application.Forms;
using Ecorex.Application.Organization;
using Ecorex.Application.Scheduling;
using Ecorex.Application.Tenancy;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Ecorex.Domain.Rules;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Ecorex.Application.Workflows;

/// <summary>
/// Implementacion del motor de flujos (port del AdmWorkflow legacy, ver ADR-0014).
/// El avance en cascada (port de SiguienteEstado) es un while con tope de 50 iteraciones
/// que procesa pasos Completed+IsCurrent, evalua compuertas contra el resultado de
/// aprobacion, abre ciclos por RestartNodeId (CycleIndex+1, en LINQ/memoria: el grafo de
/// una definicion es pequeno y se carga completo, sin SQL crudo ni CTE) y completa la
/// instancia al alcanzar un endEvent. El historial es append-only. Emite TaskChanged via
/// ITaskBroadcaster y registra TaskItemActivity cuando hay TaskItem asociado.
/// </summary>
public sealed class WorkflowEngine : IWorkflowEngine
{
    /// <summary>Tope anti-loop-infinito heredado del motor legacy (SiguienteEstado).</summary>
    public const int MaxAdvanceIterations = 50;

    private const string ConflictMessage = "La instancia de flujo fue modificada por otro usuario. Recarga e intenta de nuevo.";

    private readonly IApplicationDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly IWorkflowRuleHook _ruleHook;
    private readonly ITaskBroadcaster _broadcaster;
    // Resuelve el iniciador de tarea hija (salto de flujo, ADR-0076) PEREZOSAMENTE, en el mismo scope, para
    // no acoplar el motor a TaskItemService y evitar el ciclo de DI (TaskItemService -> IWorkflowEngine).
    // Opcional/nullable: DI inyecta el proveedor real; los tests que construyen el motor a mano pasan null
    // (no ejercen saltos de flujo) y el salto simplemente se omite.
    private readonly IServiceProvider? _serviceProvider;
    // Guardas de avance de los modulos (ADR-0267). Null solo en pruebas que arman el motor a mano.
    private readonly ITaskAdvanceGate? _advanceGate;

    public WorkflowEngine(
        IApplicationDbContext db,
        ITenantContext tenantContext,
        IWorkflowRuleHook ruleHook,
        ITaskBroadcaster broadcaster,
        IServiceProvider? serviceProvider = null,
        ITaskAdvanceGate? advanceGate = null)
    {
        _db = db;
        _tenantContext = tenantContext;
        _ruleHook = ruleHook;
        _broadcaster = broadcaster;
        _serviceProvider = serviceProvider;
        _advanceGate = advanceGate;
    }

    // ---- Importacion y publicacion ----

    public async Task<WorkflowResult<WorkflowDefinitionDto>> ImportBpmnAsync(ImportBpmnRequest request, CancellationToken cancellationToken = default)
    {
        if (_tenantContext.TenantId is not Guid tenantId)
        {
            return WorkflowResult<WorkflowDefinitionDto>.Invalid("No hay tenant activo.");
        }
        var processCode = (request.ProcessCode ?? "").Trim();
        if (processCode.Length is 0 or > 25)
        {
            return WorkflowResult<WorkflowDefinitionDto>.Invalid("ProcessCode es obligatorio (maximo 25 caracteres).");
        }
        var name = (request.Name ?? "").Trim();
        if (name.Length is 0 or > 150)
        {
            return WorkflowResult<WorkflowDefinitionDto>.Invalid("El nombre es obligatorio (maximo 150 caracteres).");
        }

        var parsed = BpmnProcessParser.Parse(request.BpmnXml);
        if (!parsed.IsValid)
        {
            return WorkflowResult<WorkflowDefinitionDto>.Invalid(
                "XML BPMN invalido: " + string.Join(" | ", parsed.Errors));
        }

        await using var transaction = await BeginTransactionIfNoneAsync(cancellationToken);

        // Versionado: reimportar el mismo ProcessCode crea la version max+1, NO publicada.
        var maxVersion = await _db.WorkflowDefinitions
            .Where(d => d.ProcessCode == processCode)
            .MaxAsync(d => (int?)d.Version, cancellationToken) ?? 0;

        var definition = new WorkflowDefinition
        {
            TenantId = tenantId,
            ProcessCode = processCode,
            Name = name,
            Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim(),
            // El XML se guarda TAL CUAL llego (portabilidad bpmn.io: el motor no lo modifica).
            BpmnXml = request.BpmnXml,
            Version = maxVersion + 1,
            IsPublished = false
        };
        _db.WorkflowDefinitions.Add(definition);

        // Layout del canvas (ADR-0022): coordenadas del bpmndi del XML; si el XML no trae
        // DI para ningun nodo, auto-layout determinista de respaldo.
        var hasDi = parsed.Nodes.Any(n => n.X is not null && n.Y is not null);
        var autoLayout = hasDi
            ? null
            : WorkflowAutoLayout.Compute(
                parsed.Nodes.Select(n => (n.BpmnElementId, n.NodeType, n.StepNumber)).ToList(),
                parsed.Edges.Select(e => (e.SourceRef, e.TargetRef)).ToList());

        var nodesByElementId = new Dictionary<string, WorkflowNode>(StringComparer.Ordinal);
        foreach (var parsedNode in parsed.Nodes)
        {
            var fallback = autoLayout is not null && autoLayout.TryGetValue(parsedNode.BpmnElementId, out var slot)
                ? slot
                : default((int X, int Y, int W, int H)?);
            var (defaultW, defaultH) = BpmnXmlWriter.DefaultSize(parsedNode.NodeType);
            var node = new WorkflowNode
            {
                TenantId = tenantId,
                DefinitionId = definition.Id,
                BpmnElementId = parsedNode.BpmnElementId,
                Name = parsedNode.Name,
                NodeType = parsedNode.NodeType,
                StepNumber = parsedNode.StepNumber,
                AllowsAssignment = parsedNode.NodeType == WorkflowNodeType.Task,
                X = parsedNode.X ?? fallback?.X ?? 0,
                Y = parsedNode.Y ?? fallback?.Y ?? 0,
                W = parsedNode.W ?? fallback?.W ?? defaultW,
                H = parsedNode.H ?? fallback?.H ?? defaultH
            };
            nodesByElementId[parsedNode.BpmnElementId] = node;
            _db.WorkflowNodes.Add(node);
        }

        foreach (var parsedEdge in parsed.Edges)
        {
            _db.WorkflowEdges.Add(new WorkflowEdge
            {
                TenantId = tenantId,
                DefinitionId = definition.Id,
                SourceNodeId = nodesByElementId[parsedEdge.SourceRef].Id,
                TargetNodeId = nodesByElementId[parsedEdge.TargetRef].Id,
                BpmnElementId = parsedEdge.BpmnElementId,
                Name = parsedEdge.Name,
                ConditionExpression = parsedEdge.ConditionExpression
            });
        }

        await _db.SaveChangesAsync(cancellationToken);
        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        return WorkflowResult<WorkflowDefinitionDto>.Ok(await BuildDefinitionDtoAsync(definition, cancellationToken));
    }

    public async Task<WorkflowResult<WorkflowDefinitionDto>> PublishAsync(Guid definitionId, CancellationToken cancellationToken = default)
    {
        var definition = await _db.WorkflowDefinitions.FirstOrDefaultAsync(d => d.Id == definitionId, cancellationToken);
        if (definition is null)
        {
            return WorkflowResult<WorkflowDefinitionDto>.NotFound("Definicion de flujo no encontrada.");
        }
        if (definition.IsArchived)
        {
            return WorkflowResult<WorkflowDefinitionDto>.Invalid("La definicion esta archivada.");
        }

        // Ola C1: no publicar un flujo IRRECUPERABLE. Un concepto ligado a este flujo arranca su
        // instancia al crear la actividad; si el flujo no tiene ningun paso humano (nodo Task) no
        // hay NADA que atender: la actividad naceria enrolada y sin sentido. Se bloquea aqui, una
        // sola vez, en vez de dejar que falle en cada alta.
        //   (El caso "paso sin cargo" NO se bloquea al publicar -- seria demasiado rigido para el
        //    admin a mitad de autoria y rompe flujos mecanicos --; se AVISA al crear la actividad,
        //    donde IWorkflowStartService devuelve SinCargo/SinCandidatos y la UI muestra el banner.)
        var hasTaskNode = await _db.WorkflowNodes.AsNoTracking()
            .AnyAsync(n => n.DefinitionId == definitionId && n.NodeType == WorkflowNodeType.Task, cancellationToken);
        if (!hasTaskNode)
        {
            return WorkflowResult<WorkflowDefinitionDto>.Invalid(
                "El flujo no tiene ningun paso (nodo de tarea): no hay nada que atender. Agrega al menos un paso antes de publicar.");
        }

        await using var transaction = await BeginTransactionIfNoneAsync(cancellationToken);

        // Solo una version publicada por ProcessCode: despublicar las demas.
        var published = await _db.WorkflowDefinitions
            .Where(d => d.ProcessCode == definition.ProcessCode && d.Id != definition.Id && d.IsPublished)
            .ToListAsync(cancellationToken);
        foreach (var other in published)
        {
            other.IsPublished = false;
        }
        definition.IsPublished = true;

        // Los CONCEPTOS (subcategorias) enlazados a CUALQUIER version de este flujo (mismo ProcessCode)
        // deben SEGUIR a la version recien publicada. Al editar un flujo publicado se crea una version
        // NUEVA; si no se re-apunta el concepto, este queda en la version vieja (ya despublicada) y las
        // actividades nuevas nacen "sin proceso". Se re-apuntan aqui, en la misma transaccion.
        var familyIds = await _db.WorkflowDefinitions.AsNoTracking()
            .Where(d => d.ProcessCode == definition.ProcessCode)
            .Select(d => d.Id)
            .ToListAsync(cancellationToken);
        var linkedSubs = await _db.ActividadSubcategorias
            .Where(s => s.WorkflowDefinitionId != null
                && familyIds.Contains(s.WorkflowDefinitionId.Value)
                && s.WorkflowDefinitionId != definition.Id)
            .ToListAsync(cancellationToken);
        foreach (var sub in linkedSubs)
        {
            sub.WorkflowDefinitionId = definition.Id;
        }

        await _db.SaveChangesAsync(cancellationToken);
        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        return WorkflowResult<WorkflowDefinitionDto>.Ok(await BuildDefinitionDtoAsync(definition, cancellationToken));
    }

    public async Task<WorkflowResult<bool>> SetRestartTargetAsync(Guid nodeId, Guid? restartNodeId, CancellationToken cancellationToken = default)
    {
        var node = await _db.WorkflowNodes.FirstOrDefaultAsync(n => n.Id == nodeId, cancellationToken);
        if (node is null)
        {
            return WorkflowResult<bool>.NotFound("Nodo de flujo no encontrado.");
        }
        if (restartNodeId is Guid targetId
            && !await _db.WorkflowNodes.AnyAsync(n => n.Id == targetId && n.DefinitionId == node.DefinitionId, cancellationToken))
        {
            return WorkflowResult<bool>.Invalid("El nodo destino del reinicio no pertenece a la misma definicion.");
        }

        node.RestartNodeId = restartNodeId;
        await _db.SaveChangesAsync(cancellationToken);
        return WorkflowResult<bool>.Ok(true);
    }

    // ---- Ejecucion ----

    public async Task<WorkflowResult<WorkflowInstanceDto>> StartInstanceAsync(
        Guid definitionId, Guid? taskItemId = null, Guid? actorUserId = null, string actorName = "Sistema",
        CancellationToken cancellationToken = default)
    {
        _arrivalNotifyBuffer.Clear();
        if (_tenantContext.TenantId is not Guid tenantId)
        {
            return WorkflowResult<WorkflowInstanceDto>.Invalid("No hay tenant activo.");
        }
        var definition = await _db.WorkflowDefinitions.AsNoTracking()
            .FirstOrDefaultAsync(d => d.Id == definitionId, cancellationToken);
        if (definition is null)
        {
            return WorkflowResult<WorkflowInstanceDto>.NotFound("Definicion de flujo no encontrada.");
        }
        if (definition.IsArchived)
        {
            return WorkflowResult<WorkflowInstanceDto>.Invalid("La definicion esta archivada.");
        }
        if (definition.IsPaused)
        {
            // Estado "Pausado" del indice de flujos (ADR-0022): publicada pero sin aceptar
            // instancias nuevas; las que ya corren siguen su curso normal.
            return WorkflowResult<WorkflowInstanceDto>.Invalid(
                "El flujo esta pausado: no se pueden iniciar instancias nuevas.");
        }

        var graph = await LoadGraphAsync(definition.Id, cancellationToken);
        var startNode = graph.Nodes.FirstOrDefault(n => n.NodeType == WorkflowNodeType.StartEvent);
        if (startNode is null)
        {
            return WorkflowResult<WorkflowInstanceDto>.Invalid("La definicion no tiene startEvent.");
        }

        await using var transaction = await BeginTransactionIfNoneAsync(cancellationToken);

        var instance = new WorkflowInstance
        {
            TenantId = tenantId,
            DefinitionId = definition.Id,
            TaskItemId = taskItemId,
            Status = WorkflowInstanceStatus.Running,
            StartedAt = DateTimeOffset.UtcNow,
            // Iniciador del flujo: lo usa el modo de asignacion InheritStart (ADR-0056). Los llamadores (UI,
            // tablero, MCP) pasan el id de PLATAFORMA del usuario; se normaliza a su TenantUser para que
            // InheritStart asigne de verdad al iniciador (antes el primer paso quedaba sin encargado).
            StartedByTenantUserId = await ResolveInitiatorTenantUserAsync(actorUserId, cancellationToken),
            CurrentCycle = 0
        };
        _db.WorkflowInstances.Add(instance);

        TaskItem? task = null;
        if (taskItemId is Guid tid)
        {
            task = await _db.TaskItems.FirstOrDefaultAsync(t => t.Id == tid, cancellationToken);
            if (task is null)
            {
                return WorkflowResult<WorkflowInstanceDto>.Invalid("La tarea no existe en el tenant.");
            }
            if (task.WorkflowInstanceId is not null)
            {
                return WorkflowResult<WorkflowInstanceDto>.Invalid("La tarea ya tiene una instancia de flujo asociada.");
            }
            task.WorkflowInstanceId = instance.Id;
            // Respeta la maquina de estados: solo pasa a Active si la transicion es valida
            // (Pending -> Active); si nacio Active (asignada) no hay nada que cambiar.
            if (task.Status != TaskItemStatus.Active
                && TaskItemStateMachine.CanTransition(task.Status, TaskItemStatus.Active))
            {
                task.Status = TaskItemStatus.Active;
            }
            AddTaskActivity(task, actorUserId, actorName,
                $"inicio el flujo {definition.Name} v{definition.Version} ({definition.ProcessCode})");
        }

        // Paso del startEvent (ciclo 0): los startEvent se completan solos y el avance
        // automatico deja como current el/los siguientes.
        var steps = new List<WorkflowStepHistory>();
        await ActivateNodeAsync(instance, steps, startNode, cycleIndex: 0, isCycleStart: false, inheritedApprovalResult: null, task, predecessorUserId: null, cancellationToken);
        var stuck = await AdvanceAsync(instance, steps, graph, task, cancellationToken);

        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return WorkflowResult<WorkflowInstanceDto>.Conflict(ConflictMessage);
        }
        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }
        await BroadcastTaskAsync(task, cancellationToken);

        var dto = BuildInstanceDto(instance, steps, graph);
        return stuck
            ? WorkflowResult<WorkflowInstanceDto>.Stuck(dto, StuckMessage())
            : WorkflowResult<WorkflowInstanceDto>.Ok(dto);
    }

    public async Task<IReadOnlyList<WorkflowStepDto>> GetCurrentStepsAsync(Guid instanceId, CancellationToken cancellationToken = default)
    {
        var rows = await _db.WorkflowStepHistories.AsNoTracking()
            .Where(s => s.InstanceId == instanceId && s.IsCurrent)
            .Join(_db.WorkflowNodes.AsNoTracking(), s => s.NodeId, n => n.Id, (s, n) => new { Step = s, Node = n })
            .ToListAsync(cancellationToken);
        return rows
            .OrderBy(r => r.Step.CycleIndex).ThenBy(r => r.Step.CreatedAt)
            .Select(r => new WorkflowStepDto(
                r.Step.Id, r.Step.InstanceId, r.Step.NodeId, r.Node.BpmnElementId, r.Node.Name, r.Node.NodeType,
                r.Step.CycleIndex, r.Step.IsCurrent, r.Step.IsCycleStart, r.Step.Status,
                r.Step.AssignedToTenantUserId, r.Step.ExecutedByTenantUserId,
                r.Step.ApprovalResult, r.Step.ApprovalComment, r.Step.CompletedAt,
                r.Step.ExecutedByAiAgentId, r.Step.AgentProposalResult, r.Step.AgentProposalComment,
                r.Step.AgentFailureReason, r.Step.AgentAttemptedAt))
            .ToList();
    }

    public async Task<WorkflowResult<WorkflowInstanceDto>> CompleteStepAsync(
        Guid instanceId, Guid stepId, Guid? executedByTenantUserId,
        string? approvalResult = null, string? approvalComment = null,
        Guid? executedByAiAgentId = null,
        CancellationToken cancellationToken = default)
    {
        var loaded = await LoadRunningInstanceAsync(instanceId, cancellationToken);
        if (loaded.Error is not null)
        {
            return loaded.Error;
        }
        var (instance, steps, graph, task) = loaded.Value;

        var step = steps.FirstOrDefault(s => s.Id == stepId);
        if (step is null)
        {
            return WorkflowResult<WorkflowInstanceDto>.NotFound("El paso no existe en la instancia.");
        }
        if (!step.IsCurrent || step.Status != WorkflowStepStatus.Pending)
        {
            return WorkflowResult<WorkflowInstanceDto>.Invalid("El paso no esta vigente (solo se completan pasos current y Pending).");
        }

        if (await CheckAdvanceAsync(TaskAdvanceKind.CompleteStep, instance, task, step, graph.NodesById[step.NodeId], null,
            Normalize(approvalResult), executedByTenantUserId, executedByAiAgentId, approvalComment, cancellationToken) is { } blocked)
        {
            return blocked;
        }

        await using var transaction = await BeginTransactionIfNoneAsync(cancellationToken);

        step.Status = WorkflowStepStatus.Completed;
        step.ExecutedByTenantUserId = executedByTenantUserId;
        // Autor maquina: se registra SIN pisar al humano. Un paso cerrado por un agente autonomo
        // deja usuario null y agente con valor; uno confirmado por una persona sobre la propuesta
        // de un agente deja los dos, que es exactamente lo que una auditoria necesita saber.
        if (executedByAiAgentId is Guid agentId)
        {
            step.ExecutedByAiAgentId = agentId;
        }
        step.CompletedAt = DateTimeOffset.UtcNow;
        step.ApprovalResult = Normalize(approvalResult);
        step.ApprovalComment = Normalize(approvalComment);

        var stuck = await AdvanceAsync(instance, steps, graph, task, cancellationToken);

        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return WorkflowResult<WorkflowInstanceDto>.Conflict(ConflictMessage);
        }
        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }
        await BroadcastTaskAsync(task, cancellationToken);

        var dto = BuildInstanceDto(instance, steps, graph);
        return stuck
            ? WorkflowResult<WorkflowInstanceDto>.Stuck(dto, StuckMessage())
            : WorkflowResult<WorkflowInstanceDto>.Ok(dto);
    }

    public async Task<WorkflowResult<WorkflowInstanceDto>> RejectStepAsync(
        Guid instanceId, Guid stepId, Guid? tenantUserId, string reason,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            return WorkflowResult<WorkflowInstanceDto>.Invalid("El motivo del rechazo es obligatorio.");
        }
        var loaded = await LoadRunningInstanceAsync(instanceId, cancellationToken);
        if (loaded.Error is not null)
        {
            return loaded.Error;
        }
        var (instance, steps, graph, task) = loaded.Value;

        var step = steps.FirstOrDefault(s => s.Id == stepId);
        if (step is null)
        {
            return WorkflowResult<WorkflowInstanceDto>.NotFound("El paso no existe en la instancia.");
        }
        if (!step.IsCurrent || step.Status != WorkflowStepStatus.Pending)
        {
            return WorkflowResult<WorkflowInstanceDto>.Invalid("El paso no esta vigente (solo se rechazan pasos current y Pending).");
        }

        // Paso anterior reactivable: el paso Completed mas reciente de un nodo con arista
        // hacia el nodo rechazado (nunca el startEvent: no es reactivable por un humano). Los
        // exclusiveGateway tampoco son reactivables (se auto-resuelven, ADR-0037): se ATRAVIESAN
        // hacia sus propias fuentes hasta llegar a un nodo humano (Task).
        var sourceNodeIds = ResolveReactivableSources(step.NodeId, graph);
        var previous = steps
            .Where(s => sourceNodeIds.Contains(s.NodeId) && s.Status == WorkflowStepStatus.Completed)
            .OrderByDescending(s => s.CompletedAt ?? DateTimeOffset.MinValue)
            .ThenByDescending(s => s.CreatedAt)
            .FirstOrDefault();
        if (previous is null)
        {
            return WorkflowResult<WorkflowInstanceDto>.Invalid("No hay paso anterior reactivable.");
        }

        if (await CheckAdvanceAsync(TaskAdvanceKind.RejectStep, instance, task, step, graph.NodesById[step.NodeId], graph.NodesById[previous.NodeId],
            null, tenantUserId, null, reason, cancellationToken) is { } blocked)
        {
            return blocked;
        }

        await using var transaction = await BeginTransactionIfNoneAsync(cancellationToken);

        // Append-only: el rechazo se conserva y la reactivacion es una fila NUEVA.
        step.Status = WorkflowStepStatus.Rejected;
        step.IsCurrent = false;
        step.ExecutedByTenantUserId = tenantUserId;
        step.CompletedAt = DateTimeOffset.UtcNow;
        step.ApprovalResult = "Rejected";
        step.ApprovalComment = reason.Trim();

        var previousNode = graph.NodesById[previous.NodeId];
        await ActivateNodeAsync(instance, steps, previousNode, previous.CycleIndex, isCycleStart: false, inheritedApprovalResult: null, task, previous.ExecutedByTenantUserId ?? previous.AssignedToTenantUserId, cancellationToken);
        if (task is not null)
        {
            AddTaskActivity(task, null, "Sistema",
                $"rechazo el paso {graph.NodesById[step.NodeId].Name ?? graph.NodesById[step.NodeId].BpmnElementId} del flujo: {reason.Trim()}");
        }
        var stuck = await AdvanceAsync(instance, steps, graph, task, cancellationToken);

        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return WorkflowResult<WorkflowInstanceDto>.Conflict(ConflictMessage);
        }
        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }
        await BroadcastTaskAsync(task, cancellationToken);

        var dto = BuildInstanceDto(instance, steps, graph);
        return stuck
            ? WorkflowResult<WorkflowInstanceDto>.Stuck(dto, StuckMessage())
            : WorkflowResult<WorkflowInstanceDto>.Ok(dto);
    }

    public async Task<WorkflowResult<WorkflowInstanceDto>> ChooseGatewayRouteAsync(
        Guid instanceId, Guid stepId, Guid targetNodeId, Guid? tenantUserId, string? note = null,
        Guid? executedByAiAgentId = null,
        CancellationToken cancellationToken = default)
    {
        var loaded = await LoadRunningInstanceAsync(instanceId, cancellationToken);
        if (loaded.Error is not null)
        {
            return loaded.Error;
        }
        var (instance, steps, graph, task) = loaded.Value;

        var step = steps.FirstOrDefault(s => s.Id == stepId);
        if (step is null)
        {
            return WorkflowResult<WorkflowInstanceDto>.NotFound("El paso no existe en la instancia.");
        }
        if (!step.IsCurrent || step.Status != WorkflowStepStatus.Pending)
        {
            return WorkflowResult<WorkflowInstanceDto>.Invalid("El paso no esta vigente.");
        }
        var node = graph.NodesById[step.NodeId];
        if (node.NodeType != WorkflowNodeType.ExclusiveGateway)
        {
            return WorkflowResult<WorkflowInstanceDto>.Invalid("Solo una compuerta permite elegir la ruta por destino.");
        }
        // El destino elegido debe ser una salida DIRECTA de la compuerta.
        var outgoing = graph.EdgesBySource.TryGetValue(node.Id, out var outs) ? outs : [];
        var chosen = outgoing.FirstOrDefault(e => e.TargetNodeId == targetNodeId);
        if (chosen is null)
        {
            return WorkflowResult<WorkflowInstanceDto>.Invalid("La ruta elegida no es una salida de esta compuerta.");
        }

        if (await CheckAdvanceAsync(TaskAdvanceKind.ChooseRoute, instance, task, step, node, graph.NodesById[targetNodeId],
            Normalize(chosen.Name), tenantUserId, executedByAiAgentId, note, cancellationToken) is { } blocked)
        {
            return blocked;
        }

        await using var transaction = await BeginTransactionIfNoneAsync(cancellationToken);

        step.Status = WorkflowStepStatus.Completed;
        step.IsCurrent = false;
        step.ExecutedByTenantUserId = tenantUserId;
        // Autor maquina JUNTO al humano (ADR-0090): una ruta elegida por un agente autonomo deja usuario null
        // y agente con valor; una atendida por una persona deja el agente en null. Nunca se pisan.
        if (executedByAiAgentId is Guid agentId)
        {
            step.ExecutedByAiAgentId = agentId;
        }
        step.CompletedAt = DateTimeOffset.UtcNow;
        // El nombre del edge (si lo tiene) queda como resultado, para auditoria; puede ser null.
        step.ApprovalResult = Normalize(chosen.Name);
        step.ApprovalComment = Normalize(note);

        // Sigue SOLO la rama elegida (mismo manejo por-arista que AdvanceAsync: reinicio / fin / activacion).
        var predecessor = step.ExecutedByTenantUserId ?? step.AssignedToTenantUserId;
        var target = graph.NodesById[chosen.TargetNodeId];
        if (target.RestartNodeId is Guid restartId && graph.NodesById.TryGetValue(restartId, out var restartNode))
        {
            var cycle = step.CycleIndex + 1;
            var inherited = restartNode.NodeType == WorkflowNodeType.ExclusiveGateway ? step.ApprovalResult : null;
            await ActivateNodeAsync(instance, steps, restartNode, cycle, isCycleStart: true, inherited, task, predecessor, cancellationToken);
            instance.CurrentCycle = Math.Max(instance.CurrentCycle, cycle);
        }
        else if (target.NodeType == WorkflowNodeType.EndEvent)
        {
            await FinalizeEndEventAsync(instance, steps, target, step.CycleIndex, task, cancellationToken);
        }
        else
        {
            var inherited = target.NodeType == WorkflowNodeType.ExclusiveGateway ? step.ApprovalResult : null;
            await ActivateNodeAsync(instance, steps, target, step.CycleIndex, isCycleStart: false, inherited, task, predecessor, cancellationToken);
        }

        if (task is not null)
        {
            var actor = executedByAiAgentId is not null ? "Agente de IA" : await NombreActorAsync(tenantUserId, cancellationToken);
            AddTaskActivity(task, tenantUserId, actor,
                $"eligio la ruta hacia {target.Name ?? target.BpmnElementId} en {node.Name ?? node.BpmnElementId}");
        }

        var stuck = await AdvanceAsync(instance, steps, graph, task, cancellationToken);

        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return WorkflowResult<WorkflowInstanceDto>.Conflict(ConflictMessage);
        }
        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }
        await BroadcastTaskAsync(task, cancellationToken);

        var dto = BuildInstanceDto(instance, steps, graph);
        return stuck
            ? WorkflowResult<WorkflowInstanceDto>.Stuck(dto, StuckMessage())
            : WorkflowResult<WorkflowInstanceDto>.Ok(dto);
    }

    public async Task<WorkflowResult<WorkflowInstanceDto>> ReassignCurrentStepFromFormAsync(
        Guid instanceId, Guid stepId, Guid? actorUserId, CancellationToken cancellationToken = default)
    {
        var loaded = await LoadRunningInstanceAsync(instanceId, cancellationToken);
        if (loaded.Error is not null)
        {
            return loaded.Error;
        }
        var (instance, steps, graph, task) = loaded.Value;

        var step = steps.FirstOrDefault(s => s.Id == stepId);
        if (step is null)
        {
            return WorkflowResult<WorkflowInstanceDto>.NotFound("El paso no existe en la instancia.");
        }
        if (!step.IsCurrent || step.Status != WorkflowStepStatus.Pending)
        {
            return WorkflowResult<WorkflowInstanceDto>.Invalid("El paso no esta vigente.");
        }
        var node = graph.NodesById[step.NodeId];
        if (node.AssigneeSource != WorkflowAssigneeSource.FormField
            || string.IsNullOrWhiteSpace(node.AssigneeFormFieldCode))
        {
            return WorkflowResult<WorkflowInstanceDto>.Invalid(
                "Este paso no toma su encargado de un campo del formulario; no se puede redireccionar asi.");
        }

        // Mismo resolver que usa ActivateNodeAsync al asignar el paso: la delegacion cae EXACTAMENTE en quien
        // caeria una activacion fresca a partir del valor (ya guardado) del campo del formulario.
        var newAssignee = await ResolveAssigneeFromFormAsync(
            instance.Id, node.Id, node.AssigneeFormFieldCode!.Trim(), cancellationToken);
        if (newAssignee is not Guid nid)
        {
            return WorkflowResult<WorkflowInstanceDto>.Invalid(
                "No se pudo resolver el nuevo encargado desde el formulario (revisa el campo del aprobador).");
        }

        // Sin cambio real: el campo ya apunta al mismo encargado. No es error; no se registra nada.
        if (nid == step.AssignedToTenantUserId)
        {
            return WorkflowResult<WorkflowInstanceDto>.Ok(BuildInstanceDto(instance, steps, graph));
        }

        step.AssignedToTenantUserId = nid;

        if (task is not null)
        {
            var toEmail = await _db.TenantUsers.AsNoTracking()
                .Where(u => u.Id == nid).Select(u => u.Email)
                .FirstOrDefaultAsync(cancellationToken);
            AddTaskActivity(task, actorUserId, "Usuario",
                $"redirecciono el paso {node.Name ?? node.BpmnElementId} del flujo a {toEmail ?? "otro usuario"}");
        }

        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return WorkflowResult<WorkflowInstanceDto>.Conflict(ConflictMessage);
        }
        await BroadcastTaskAsync(task, cancellationToken);

        return WorkflowResult<WorkflowInstanceDto>.Ok(BuildInstanceDto(instance, steps, graph));
    }

    public async Task<WorkflowResult<WorkflowInstanceDto>> ReopenStepAsync(
        Guid instanceId, Guid stepId, Guid? tenantUserId, CancellationToken cancellationToken = default)
    {
        var loaded = await LoadRunningInstanceAsync(instanceId, cancellationToken);
        if (loaded.Error is not null)
        {
            return loaded.Error;
        }
        var (instance, steps, graph, task) = loaded.Value;

        var step = steps.FirstOrDefault(s => s.Id == stepId);
        if (step is null)
        {
            return WorkflowResult<WorkflowInstanceDto>.NotFound("El paso no existe en la instancia.");
        }
        if (step.Status != WorkflowStepStatus.Completed)
        {
            return WorkflowResult<WorkflowInstanceDto>.Invalid("Solo se puede reabrir un paso ya cerrado.");
        }
        var node = graph.NodesById[step.NodeId];
        if (node.NodeType != WorkflowNodeType.Task)
        {
            return WorkflowResult<WorkflowInstanceDto>.Invalid("Solo se pueden reabrir pasos de tarea.");
        }

        // Guarda dura: no reabrir si el proceso ya AVANZO con trabajo humano posterior. Un cierre humano
        // posterior es un Task/EndEvent Completed, o cualquier paso Rejected, en un nodo alcanzable HACIA
        // ADELANTE desde este. Las compuertas AUTOMATICAS Completed (parte del avance normal) NO cuentan.
        var latestByNode = steps
            .GroupBy(s => s.NodeId)
            .ToDictionary(g => g.Key, g => g
                .OrderByDescending(x => x.CycleIndex).ThenByDescending(x => x.IsCurrent).ThenByDescending(x => x.CreatedAt)
                .First());
        var downstream = ForwardReachable(node.Id, graph);
        foreach (var dn in downstream)
        {
            if (!latestByNode.TryGetValue(dn, out var dh)) { continue; }
            if (dh.Status == WorkflowStepStatus.Rejected)
            {
                return WorkflowResult<WorkflowInstanceDto>.Invalid("No se puede reabrir: un paso posterior fue rechazado.");
            }
            var dnode = graph.NodesById[dn];
            if (dh.Status == WorkflowStepStatus.Completed
                && (dnode.NodeType == WorkflowNodeType.Task || dnode.NodeType == WorkflowNodeType.EndEvent))
            {
                return WorkflowResult<WorkflowInstanceDto>.Invalid("No se puede reabrir: un paso posterior ya fue cerrado.");
            }
        }

        if (await CheckAdvanceAsync(TaskAdvanceKind.ReopenStep, instance, task, step, node, null,
            null, tenantUserId, null, null, cancellationToken) is { } blocked)
        {
            return blocked;
        }

        await using var transaction = await BeginTransactionIfNoneAsync(cancellationToken);

        // Deshacer lo que el cierre activo aguas abajo: los pasos VIGENTES de nodos posteriores se
        // apagan (Pending -> Skipped, historial). Cuando el paso reabierto se vuelva a cerrar, el avance
        // creara filas nuevas para esos nodos (append-only).
        var reopenedSkipped = steps.Where(s => s.IsCurrent && downstream.Contains(s.NodeId)).ToList();
        foreach (var s in reopenedSkipped)
        {
            s.IsCurrent = false;
            if (s.Status == WorkflowStepStatus.Pending)
            {
                s.Status = WorkflowStepStatus.Skipped;
            }
        }
        // ADR-0126: un paso-agente posterior que se apaga al reabrir no debe quedarse con la linea apartada.
        await FlowLineRelease.ReleaseHoldsForStepsAsync(_db, reopenedSkipped.Select(s => s.Id).ToList(), cancellationToken);

        // Reactivar EN SITIO el paso cerrado: vuelve a Pending+IsCurrent, se limpia el cierre. Se conserva
        // el asignado para que regrese al mismo encargado.
        step.Status = WorkflowStepStatus.Pending;
        step.IsCurrent = true;
        step.CompletedAt = null;
        step.ExecutedByTenantUserId = null;
        step.ExecutedByAiAgentId = null;
        step.ApprovalResult = null;
        step.ApprovalComment = null;

        // Tablero: si el nodo reabierto tiene tablero/columna destino, la tarjeta regresa alli (igual que
        // al activarse el paso en el avance normal). Sin destino configurado, la tarjeta se queda donde este.
        if (task is not null && node.TargetBoardId is Guid targetBoard)
        {
            var targetColumn = node.TargetColumnId ?? await _db.TaskBoardColumns.AsNoTracking()
                .Where(c => c.BoardId == targetBoard)
                .OrderBy(c => c.SortOrder).ThenBy(c => c.Name)
                .Select(c => (Guid?)c.Id).FirstOrDefaultAsync(cancellationToken);
            if (targetColumn is Guid col && (task.BoardId != targetBoard || task.ColumnId != col))
            {
                task.BoardId = targetBoard;
                task.ColumnId = col;
                task.ColumnEnteredAt = DateTimeOffset.UtcNow;
            }
        }

        if (task is not null)
        {
            AddTaskActivity(task, tenantUserId, await NombreActorAsync(tenantUserId, cancellationToken),
                $"reabrio el paso {node.Name ?? node.BpmnElementId} del flujo");
        }

        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return WorkflowResult<WorkflowInstanceDto>.Conflict(ConflictMessage);
        }
        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }
        await BroadcastTaskAsync(task, cancellationToken);

        return WorkflowResult<WorkflowInstanceDto>.Ok(BuildInstanceDto(instance, steps, graph));
    }

    public async Task<WorkflowResult<WorkflowInstanceDto>> RestartInstanceAsync(
        Guid instanceId, string? restartNodeBpmnId, string? assigneeValue,
        Guid? executedByTenantUserId, string? note, CancellationToken cancellationToken = default)
    {
        var loaded = await LoadRunningInstanceAsync(instanceId, cancellationToken);
        if (loaded.Error is not null)
        {
            return loaded.Error;
        }
        var (instance, steps, graph, task) = loaded.Value;

        // Nodo de reinicio: el indicado por BpmnElementId, o el StartEvent del flujo (reinicio "desde el inicio").
        var target = !string.IsNullOrWhiteSpace(restartNodeBpmnId)
            ? graph.Nodes.FirstOrDefault(n => string.Equals(n.BpmnElementId, restartNodeBpmnId.Trim(), StringComparison.OrdinalIgnoreCase))
            : graph.Nodes.FirstOrDefault(n => n.NodeType == WorkflowNodeType.StartEvent);
        if (target is null)
        {
            return WorkflowResult<WorkflowInstanceDto>.Invalid(string.IsNullOrWhiteSpace(restartNodeBpmnId)
                ? "El flujo no tiene un nodo de inicio para reiniciar."
                : $"No existe el nodo de reinicio '{restartNodeBpmnId}' en el flujo.");
        }

        // Nuevo asignado (id o correo de usuario del tenant), si se indico.
        var assignTo = string.IsNullOrWhiteSpace(assigneeValue)
            ? null
            : await MapValueToUserAsync(assigneeValue.Trim(), cancellationToken);
        if (!string.IsNullOrWhiteSpace(assigneeValue) && assignTo is null)
        {
            return WorkflowResult<WorkflowInstanceDto>.Invalid("El usuario de redireccion no corresponde a un usuario del tenant.");
        }

        // Tope de ciclos, igual que el reinicio nativo por RestartNodeId.
        var cycle = steps.Count == 0 ? 1 : steps.Max(s => s.CycleIndex) + 1;
        if (cycle > 50)
        {
            return WorkflowResult<WorkflowInstanceDto>.Invalid("Se alcanzo el tope de reinicios del flujo (50).");
        }

        if (await CheckAdvanceAsync(TaskAdvanceKind.RestartFlow, instance, task, null, null, target,
            null, executedByTenantUserId, null, note, cancellationToken) is { } blocked)
        {
            return blocked;
        }

        await using var transaction = await BeginTransactionIfNoneAsync(cancellationToken);

        // Cierra todos los pasos vigentes (Skipped). El historial es append-only: no se borran.
        foreach (var s in steps.Where(s => s.IsCurrent && s.Status == WorkflowStepStatus.Pending).ToList())
        {
            s.Status = WorkflowStepStatus.Skipped;
            s.IsCurrent = false;
            s.CompletedAt = DateTimeOffset.UtcNow;
            s.ExecutedByTenantUserId = executedByTenantUserId;
            s.ApprovalComment = Normalize(note);
        }

        // Abre el ciclo nuevo en el nodo de reinicio y avanza en cascada (el StartEvent se autocompleta y el
        // flujo llega al primer paso humano). El predecesor sugiere el asignado para nodos InheritPrevious; el
        // override de abajo lo garantiza para cualquier AssigneeSource.
        await ActivateNodeAsync(instance, steps, target, cycle, isCycleStart: true,
            inheritedApprovalResult: null, task, predecessorUserId: assignTo, cancellationToken);
        instance.CurrentCycle = Math.Max(instance.CurrentCycle, cycle);

        var stuck = await AdvanceAsync(instance, steps, graph, task, cancellationToken);

        // Fuerza el asignado del/los paso(s) humano(s) vigente(s) al nuevo usuario (cubre Policy/InheritStart/
        // FormField, no solo InheritPrevious).
        if (assignTo is Guid forced)
        {
            foreach (var s in steps.Where(s => s.IsCurrent && s.Status == WorkflowStepStatus.Pending))
            {
                if (graph.NodesById.TryGetValue(s.NodeId, out var n) && n.WaitsForHuman)
                {
                    s.AssignedToTenantUserId = forced;
                }
            }
        }

        // Reasigna la TAREA al nuevo usuario y deja constancia en la bitacora.
        if (task is not null)
        {
            if (assignTo is Guid u) { task.AssigneeTenantUserId = u; }
            var who = target.Name ?? target.BpmnElementId;
            AddTaskActivity(task, executedByTenantUserId, await NombreActorAsync(executedByTenantUserId, cancellationToken),
                string.IsNullOrWhiteSpace(note)
                    ? $"reinicio el flujo en {who} y reasigno la actividad"
                    : $"reinicio el flujo en {who} y reasigno la actividad: {note.Trim()}");
        }

        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return WorkflowResult<WorkflowInstanceDto>.Conflict(ConflictMessage);
        }
        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }
        await BroadcastTaskAsync(task, cancellationToken);

        var dto = BuildInstanceDto(instance, steps, graph);
        return stuck
            ? WorkflowResult<WorkflowInstanceDto>.Stuck(dto, StuckMessage())
            : WorkflowResult<WorkflowInstanceDto>.Ok(dto);
    }

    /// <summary>Pregunta a los guardas de los modulos (ADR-0267) DESPUES de las validaciones propias y ANTES de
    /// modificar nada. Null = puede seguir. Un flujo sin tarea no tiene modulo dueno: no se consulta.</summary>
    private async Task<WorkflowResult<WorkflowInstanceDto>?> CheckAdvanceAsync(
        TaskAdvanceKind kind, WorkflowInstance instance, TaskItem? task, WorkflowStepHistory? step, WorkflowNode? node,
        WorkflowNode? target, string? decision, Guid? actorTenantUserId, Guid? actorAiAgentId, string? reason,
        CancellationToken cancellationToken)
    {
        if (task is null || _advanceGate is not { HasGuards: true })
        {
            return null;
        }
        var verdict = await _advanceGate.CheckAsync(new TaskAdvanceRequest(
            task.TenantId, task.Id, kind, instance.Id, step?.Id, node?.Id, node?.BpmnElementId, node?.Name,
            target?.Id, target?.BpmnElementId, decision,
            ActorTenantUserId: actorTenantUserId, ActorAiAgentId: actorAiAgentId, Reason: Normalize(reason)), cancellationToken);
        return verdict.Outcome switch
        {
            TaskAdvanceOutcome.Allow => null,
            TaskAdvanceOutcome.RequireReason => WorkflowResult<WorkflowInstanceDto>.ReasonRequired(verdict.Message!),
            _ => WorkflowResult<WorkflowInstanceDto>.Invalid(verdict.Message!)
        };
    }

    // ---- Avance interno (port de SiguienteEstado) ----

    /// <summary>
    /// Avanza la instancia en cascada. Procesa pasos Completed+IsCurrent, apaga su
    /// IsCurrent y activa los targets segun las aristas (compuertas evaluan condiciones
    /// contra el ApprovalResult). Reinicios: el nodo alcanzado con RestartNodeId abre un
    /// ciclo nuevo (CycleIndex+1, IsCycleStart) en el nodo destino, en memoria (sin CTE).
    /// endEvent completa la instancia (TaskItem asociado pasa a Done). Devuelve true si se
    /// alcanzo el tope de 50 iteraciones (instancia marcada Stuck).
    /// </summary>
    private async Task<bool> AdvanceAsync(
        WorkflowInstance instance, List<WorkflowStepHistory> steps, WorkflowGraph graph,
        TaskItem? task, CancellationToken cancellationToken)
    {
        var iteration = 0;
        var hasWork = steps.Any(IsReady);
        while (hasWork && iteration < MaxAdvanceIterations)
        {
            iteration++;
            var ready = steps.Where(IsReady).ToList();
            foreach (var step in ready)
            {
                step.IsCurrent = false;
                var node = graph.NodesById[step.NodeId];
                foreach (var edge in ResolveOutgoing(node, step, graph))
                {
                    var target = graph.NodesById[edge.TargetNodeId];
                    if (target.RestartNodeId is Guid restartId
                        && graph.NodesById.TryGetValue(restartId, out var restartNode))
                    {
                        // REINICIO (port de ProcesarReinicio, en LINQ/memoria): en lugar de
                        // continuar, se abre el ciclo siguiente en el nodo destino del loop.
                        var cycle = step.CycleIndex + 1;
                        var restartInherited = restartNode.NodeType == WorkflowNodeType.ExclusiveGateway
                            ? step.ApprovalResult
                            : null;
                        await ActivateNodeAsync(instance, steps, restartNode, cycle, isCycleStart: true, restartInherited, task, step.ExecutedByTenantUserId ?? step.AssignedToTenantUserId, cancellationToken);
                        instance.CurrentCycle = Math.Max(instance.CurrentCycle, cycle);
                    }
                    else if (target.NodeType == WorkflowNodeType.EndEvent)
                    {
                        // Un EVENTO DE FIN no lo cierra el usuario (decision del usuario 2026-08-24, ADR-0075):
                        // al alcanzarlo se AUTO-completa y ejecuta las reglas del nodo (hook del RulesEngine);
                        // no queda Pending esperando un cierre manual. Se revierte la parte de ADR-0068 que
                        // dejaba un fin ATENDIDO en espera de confirmacion.
                        //
                        // D11 (multi-token): alcanzar un endEvent cierra ESTA RAMA, no la instancia. La
                        // instancia se completa abajo, cuando no queda NINGUN paso vigente (asi prosperan las
                        // ramas paralelas, no solo la primera en llegar al fin).
                        await FinalizeEndEventAsync(instance, steps, target, step.CycleIndex, task, cancellationToken);
                    }
                    else
                    {
                        // Gateways: NUNCA esperan a un humano. Al activar un exclusiveGateway se
                        // hereda el ApprovalResult del paso que ENTRO (la decision se capturo en el
                        // paso previo: bandeja, formulario o CompleteStep directo) para que en la
                        // MISMA pasada el bucle lo procese (IsReady) y enrute por ConditionExpression
                        // (o por la arista default). Sin herencia el gateway quedaba Pending-current
                        // y estancaba el caso (GAP corregido, ADR-0037).
                        var inherited = target.NodeType == WorkflowNodeType.ExclusiveGateway
                            ? step.ApprovalResult
                            : null;
                        await ActivateNodeAsync(instance, steps, target, step.CycleIndex, isCycleStart: false, inherited, task, step.ExecutedByTenantUserId ?? step.AssignedToTenantUserId, cancellationToken);
                    }
                }
            }

            if (instance.Status == WorkflowInstanceStatus.Completed)
            {
                // Red de seguridad. Tras D11 este barrido NO deberia dispararse por un endEvent:
                // la instancia solo se completa cuando ya no queda ningun paso vigente. Se conserva
                // para cualquier otra via que cierre la instancia con ramas abiertas (un cierre
                // manual, por ejemplo), porque dejar pasos Pending de una instancia cerrada los
                // mantendria vivos en la bandeja de alguien.
                // Ramas paralelas que quedaron vivas: sin efecto (Skipped), nunca se borran.
                var staleHeld = steps.Where(s => s.IsCurrent).ToList();
                foreach (var stale in staleHeld)
                {
                    stale.IsCurrent = false;
                    if (stale.Status == WorkflowStepStatus.Pending)
                    {
                        stale.Status = WorkflowStepStatus.Skipped;
                    }
                }
                // ADR-0126: si alguno de esos pasos tenia la linea apartada, sueltala (no dejarla colgada).
                await FlowLineRelease.ReleaseHoldsForStepsAsync(_db, staleHeld.Select(s => s.Id).ToList(), cancellationToken);
                return false;
            }
            hasWork = steps.Any(IsReady);
        }

        if (hasWork)
        {
            // Tope de 50 alcanzado con trabajo pendiente: flujo mal modelado -> Stuck.
            MarkStuck(instance, task, $"el avance supero el tope de {MaxAdvanceIterations} iteraciones");
            return true;
        }

        if (instance.Status == WorkflowInstanceStatus.Running && !steps.Any(s => s.IsCurrent))
        {
            // CIERRE IMPLICITO (D11): la instancia termina cuando no queda ningun paso vigente,
            // vengan de una rama o de varias en paralelo. Antes esto marcaba Stuck si el flujo no
            // habia alcanzado un endEvent explicito, lo que obligaba a modelar un fin por rama;
            // se prefirio que un diagrama que refleja el proceso real (varias tareas finales sin
            // endEvent) corra tal cual, sin tener que retocarlo.
            //
            // Contrapartida asumida: un flujo mal modelado que se queda sin salidas ahora se cierra
            // en silencio en vez de avisar. El aviso natural es al PUBLICAR (advertir ramas sin
            // endEvent), no en ejecucion, porque en ejecucion ya es tarde para corregir el diseno.
            CompleteInstance(instance, task);
            // ADR-0126: el flujo cerro la tarea -> libera la linea de WhatsApp que un nodo-agente hubiera apartado
            // (y deja la marca de cierre para el candado de SARA). Tras el cierre ya no hay pasos vigentes.
            if (task is not null && task.Status is TaskItemStatus.Done or TaskItemStatus.Closed)
            {
                await FlowLineRelease.OnTaskClosedAsync(_db, instance.TenantId, task.Id, DateTimeOffset.UtcNow, cancellationToken);
            }
        }
        return false;

        static bool IsReady(WorkflowStepHistory s) => s.IsCurrent && s.Status == WorkflowStepStatus.Completed;
    }

    /// <summary>
    /// Aristas salientes a seguir desde un nodo completado. Compuerta exclusiva: la primera
    /// arista cuya condicion aplica al ApprovalResult del paso; si ninguna, la arista sin
    /// condicion que se llama como el resultado; si ninguna, la primera sin condicion (default).
    /// Otros nodos: TODAS las salientes (ramas paralelas).
    /// </summary>
    private static IReadOnlyList<WorkflowEdge> ResolveOutgoing(WorkflowNode node, WorkflowStepHistory step, WorkflowGraph graph)
        => FlowRoutePreview.Outgoing(node, step.ApprovalResult, graph.NodesById, graph.EdgesBySource);

    /// <summary>
    /// Nodos fuente reactivables por un rechazo del paso <paramref name="targetNodeId"/>: los
    /// origenes directos, saltando startEvents (no reactivables) y ATRAVESANDO exclusiveGateway
    /// (auto-resueltos, ADR-0037) hacia sus propias fuentes, hasta nodos humanos. Evita ciclos.
    /// </summary>
    private static HashSet<Guid> ResolveReactivableSources(Guid targetNodeId, WorkflowGraph graph)
    {
        var result = new HashSet<Guid>();
        var visited = new HashSet<Guid>();
        var stack = new Stack<Guid>();
        stack.Push(targetNodeId);
        while (stack.Count > 0)
        {
            var nodeId = stack.Pop();
            foreach (var edge in graph.Edges.Where(e => e.TargetNodeId == nodeId))
            {
                var source = graph.NodesById[edge.SourceNodeId];
                if (source.NodeType == WorkflowNodeType.StartEvent)
                {
                    continue;
                }
                if (source.NodeType == WorkflowNodeType.ExclusiveGateway)
                {
                    if (visited.Add(source.Id))
                    {
                        stack.Push(source.Id);
                    }
                    continue;
                }
                result.Add(source.Id);
            }
        }
        return result;
    }

    /// <summary>
    /// Nodos alcanzables HACIA ADELANTE desde <paramref name="startNodeId"/> siguiendo las aristas
    /// (excluye el propio nodo). Sirve para la guarda de reapertura: si algun nodo posterior tiene un
    /// cierre humano, no se puede reabrir. Evita ciclos (RestartNodeId) con un set de visitados.
    /// </summary>
    private static HashSet<Guid> ForwardReachable(Guid startNodeId, WorkflowGraph graph)
    {
        var seen = new HashSet<Guid> { startNodeId };
        var stack = new Stack<Guid>();
        stack.Push(startNodeId);
        while (stack.Count > 0)
        {
            var id = stack.Pop();
            if (!graph.EdgesBySource.TryGetValue(id, out var outs)) { continue; }
            foreach (var edge in outs)
            {
                if (seen.Add(edge.TargetNodeId))
                {
                    stack.Push(edge.TargetNodeId);
                }
            }
        }
        seen.Remove(startNodeId);
        return seen;
    }

    /// <summary>
    /// Crea el paso Pending del nodo y lo activa: los startEvent se completan solos; los
    /// exclusiveGateway se completan AUTOMATICAMENTE heredando el ApprovalResult del paso que
    /// los activo (nunca esperan a un humano, ADR-0037), de modo que el bucle de AdvanceAsync
    /// los procese en la misma pasada y enrute; los Task consultan el hook de reglas
    /// (AutoComplete = regla autonoma del legacy) y quedan Pending esperando atencion.
    /// <paramref name="inheritedApprovalResult"/> solo aplica al exclusiveGateway.
    /// </summary>
    private async Task<WorkflowStepHistory> ActivateNodeAsync(
        WorkflowInstance instance, List<WorkflowStepHistory> steps, WorkflowNode node,
        int cycleIndex, bool isCycleStart, string? inheritedApprovalResult, TaskItem? task,
        Guid? predecessorUserId, CancellationToken cancellationToken)
    {
        var step = AddStep(instance, node, cycleIndex, isCycleStart, WorkflowStepStatus.Pending, isCurrent: true);
        steps.Add(step);

        if (node.NodeType == WorkflowNodeType.StartEvent)
        {
            step.Status = WorkflowStepStatus.Completed;
            step.CompletedAt = DateTimeOffset.UtcNow;
        }
        else if (FlowRoutePreview.IsAutomaticGateway(node))
        {
            // Compuerta AUTOMATICA (sin asignacion NI enlaces de decision, ADR-0037): hereda la decision del paso
            // de origen y se completa en el acto. El bucle lo tomara como IsReady y ResolveOutgoing evaluara sus
            // aristas contra este ApprovalResult (o tomara la default). Sigue siendo fila de historial (auditoria).
            step.Status = WorkflowStepStatus.Completed;
            step.CompletedAt = DateTimeOffset.UtcNow;
            step.ApprovalResult = Normalize(inheritedApprovalResult);
        }
        // Compuerta con ENLACES DE DECISION del CLIENTE (regla que emite un link /d/{token} por salida): aunque no
        // tenga asignacion humana, DEBE esperar -> queda Pending para (1) disparar la notificacion (envia los links)
        // y (2) que la compuerta se resuelva cuando el CLIENTE elige por su link (no decide un humano ni el agente).
        // Compuerta / evento de fin ATENDIDOS (ADR-0068, node.WaitsForHuman): NO caen en ninguna rama y
        // quedan Pending+IsCurrent -> el asignado ELIGE la ruta (compuerta, con su ApprovalResult) o
        // CONFIRMA el cierre (fin) desde la bandeja. El inheritedApprovalResult se ignora (lo pone el humano).
        else if (node.NodeType == WorkflowNodeType.Task)
        {
            var result = await _ruleHook.OnNodeActivatedAsync(new WorkflowRuleContext(
                instance.TenantId, instance.Id, instance.DefinitionId, node.Id,
                node.BpmnElementId, node.Name, cycleIndex, instance.TaskItemId), cancellationToken);
            if (result.Outcome == RuleHookOutcome.AutoComplete)
            {
                step.Status = WorkflowStepStatus.Completed;
                step.CompletedAt = DateTimeOffset.UtcNow;
                step.ApprovalResult = Normalize(result.ApprovalResult);
                step.ApprovalComment = Normalize(result.Comment);
            }
        }

        if (isCycleStart && step.Status == WorkflowStepStatus.Pending)
        {
            await ReopenNodeFormsOnRestartAsync(instance, node, cancellationToken);
        }

        // Origen del asignado (ADR-0056): si el paso Task queda PENDIENTE (espera a un humano) y el nodo
        // define un modo distinto de Policy, el motor resuelve aqui el encargado concreto. Policy = historico
        // (queda null y la bandeja expande los candidatos del cargo/dependencia).
        if (step.Status == WorkflowStepStatus.Pending
            && node.WaitsForHuman
            && node.AssigneeSource != WorkflowAssigneeSource.Policy)
        {
            step.AssignedToTenantUserId = await ResolveDynamicAssigneeAsync(instance, node, predecessorUserId, cancellationToken);
        }

        // Modo Policy (por cargo/dependencia): historicamente el paso nace SIN dueno y la bandeja expande los
        // candidatos del cargo. Mejora: si el cargo/dependencia resuelve a UN SOLO candidato, se asigna directo
        // a esa persona (mismo criterio "sin ambiguedad" que ya usa la ruta de fallo del agente,
        // AssignToPersonIfUnambiguousAsync); con varios candidatos sigue siendo bandeja compartida. Asi un cargo
        // unipersonal cae directo en su titular en vez de pedir "Tomar este paso". Resolver perezoso via
        // IServiceProvider (mismo patron que IChildTaskStarter): en tests sin proveedor, se omite.
        if (step.Status == WorkflowStepStatus.Pending
            && node.WaitsForHuman
            && node.AssigneeSource == WorkflowAssigneeSource.Policy
            && step.AssignedToTenantUserId is null
            && _serviceProvider?.GetService(typeof(INodeAssigneeResolver)) is INodeAssigneeResolver assigneeResolver)
        {
            var candidates = await assigneeResolver.ResolveCandidatesAsync(node.Id, cancellationToken);
            if (candidates.Count == 1)
            {
                step.AssignedToTenantUserId = candidates[0];
            }
        }

        // Enlace flujo <-> tableros: cuando el paso QUEDA pendiente (espera a un humano) y el nodo tiene
        // un tablero destino configurado, la actividad SALTA a ese tablero/columna. Asi, al cerrar un
        // paso y activarse el siguiente, la tarjeta se mueve sola de tablero/estado. Se persiste en el
        // mismo SaveChanges del avance. Columna null -> primera columna del tablero destino.
        if (task is not null && step.Status == WorkflowStepStatus.Pending)
        {
            await MoveTaskToNodeTargetAsync(task, node, cancellationToken);
        }

        // Reglas de notificacion por nodo (ADR-0100): el paso quedo vigente (Pending) -> es una LLEGADA real.
        // Se guarda para disparar los avisos DESPUES del commit (ver FlushArrivalNotificationsAsync). Una sola
        // vez por activacion (este metodo se llama una vez por transicion).
        if (step.Status == WorkflowStepStatus.Pending)
        {
            // Plazos de flujo (Fase 1): al quedar vigente el paso, se estampa su vencimiento estimado (DueAt)
            // y se refresca la fecha inicial/final (que rueda) de la actividad. Best-effort: nunca rompe el avance.
            try { await StampStepDeadlinesAsync(instance, node, step, task, cancellationToken); }
            catch (Exception) { /* el plazo es informativo; su fallo no debe tumbar el flujo */ }

            _arrivalNotifyBuffer.Add((node.Id, step, task?.Id));
        }
        return step;
    }

    /// <summary>
    /// Plazos v2 (ADR-0119): al activarse un paso estampa su INICIO planeado (activacion + "tiempo para
    /// arrancar") en StartAt, su VENCIMIENTO (inicio + "duracion") en DueAt, y refresca la fecha inicial y la
    /// fecha FINAL ESTIMADA de la actividad (que RUEDA: inicio + suma de las duraciones del paso actual y los
    /// siguientes, por StepNumber). Respeta calendario/habil + el calendario operativo del tenant, en su zona
    /// horaria. Si el flujo no usa plazos ni arranques, no toca ninguna fecha (respeta las manuales). El retardo
    /// REAL del agente (ejecutar en StartAt) es Fase C; aqui solo se estampan las fechas.
    /// </summary>
    private async Task StampStepDeadlinesAsync(
        WorkflowInstance instance, WorkflowNode node, WorkflowStepHistory step, TaskItem? task,
        CancellationToken cancellationToken)
    {
        var nodes = await _db.WorkflowNodes.AsNoTracking()
            .Where(n => n.DefinitionId == instance.DefinitionId)
            .Select(n => new { n.Id, n.StepNumber, n.SlaJson, n.StartDelayJson })
            .ToListAsync(cancellationToken);
        // El flujo no usa plazos v2 si ningun nodo define duracion NI arranque (Plazos v2, ADR-0119).
        if (nodes.All(n => StepSla.Read(n.SlaJson).IsEmpty && StepSla.Read(n.StartDelayJson).IsEmpty)) { return; }

        var tzId = await _db.Tenants.AsNoTracking()
            .Where(t => t.Id == instance.TenantId).Select(t => t.TimeZoneId)
            .FirstOrDefaultAsync(cancellationToken);
        var tz = ScheduledJobRecurrence.ResolveTimeZone(tzId);
        var nonWorking = (await _db.TenantOperatingDays.AsNoTracking()
            .Select(d => d.Date).ToListAsync(cancellationToken)).ToHashSet();

        var nowUtc = DateTimeOffset.UtcNow;
        var nowLocal = TimeZoneInfo.ConvertTime(nowUtc, tz).DateTime;

        // Plazos v2 (ADR-0119): INICIO = activacion + "tiempo para arrancar"; VENCE = inicio + "duracion".
        var nodeDuration = StepSla.Read(node.SlaJson);       // tiempo estimado para entregar (= el plazo de hoy)
        var nodeStartDelay = StepSla.Read(node.StartDelayJson); // tiempo para arrancar (Inmediato = vacio)

        // Inicio planeado del paso = activacion real + arranque (con Inmediato coincide con la activacion).
        var startLocal = StepDeadlineCalculator.AddPlazo(nowLocal, nodeStartDelay, nonWorking);
        step.StartAt = ToTenantUtc(startLocal, tz);
        // Vencimiento del paso = inicio + duracion (solo si el nodo tiene duracion).
        if (!nodeDuration.IsEmpty)
        {
            step.DueAt = ToTenantUtc(StepDeadlineCalculator.AddPlazo(startLocal, nodeDuration, nonWorking), tz);
        }

        if (task is null) { return; }

        // Inicio real de la actividad = inicio del primer paso que la pone en marcha (no pisa una fecha manual).
        task.StartDate ??= step.StartAt ?? nowUtc;

        // Fecha final que RUEDA: inicio del paso actual + suma de las DURACIONES del paso actual y los
        // siguientes (por StepNumber, igual que Fase 1). El arranque de los pasos FUTUROS no se proyecta: el
        // retardo real solo se aplica al activarse cada paso (se respeta el estimado por StepNumber de hoy).
        var current = nodes.FirstOrDefault(n => n.Id == node.Id);
        IEnumerable<StepSla> remainingDurations = current?.StepNumber is int sn
            ? nodes.Where(n => n.StepNumber.HasValue && n.StepNumber.Value >= sn)
                   .OrderBy(n => n.StepNumber!.Value)
                   .Select(n => StepSla.Read(n.SlaJson))
            : new[] { nodeDuration };
        task.DueDate = ToTenantUtc(StepDeadlineCalculator.AddPlazos(startLocal, remainingDurations, nonWorking), tz);
    }

    /// <summary>Convierte una hora LOCAL del tenant a un DateTimeOffset UTC (Colombia sin DST; portable).</summary>
    private static DateTimeOffset ToTenantUtc(DateTime local, TimeZoneInfo tz)
        => new(TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(local, DateTimeKind.Unspecified), tz), TimeSpan.Zero);

    private WorkflowStepHistory AddStep(
        WorkflowInstance instance, WorkflowNode node, int cycleIndex, bool isCycleStart,
        WorkflowStepStatus status, bool isCurrent)
    {
        var step = new WorkflowStepHistory
        {
            TenantId = instance.TenantId,
            InstanceId = instance.Id,
            NodeId = node.Id,
            CycleIndex = cycleIndex,
            IsCurrent = isCurrent,
            IsCycleStart = isCycleStart,
            Status = status,
            CompletedAt = status == WorkflowStepStatus.Completed ? DateTimeOffset.UtcNow : null
        };
        _db.WorkflowStepHistories.Add(step);
        return step;
    }

    /// <summary>
    /// Alcanza un EVENTO DE FIN (ADR-0075): NO lo cierra el usuario. Ejecuta las reglas del nodo (hook del
    /// RulesEngine; hoy NoOp hasta esa ola) y lo registra Completed. La tarea se marca terminada mas arriba,
    /// cuando ya no queda ningun paso vigente (CompleteInstance). El salto a otro flujo (JumpToDefinitionId)
    /// queda pendiente de runtime (deuda ADR-0056): aqui es el punto natural para dispararlo en su ola.
    /// </summary>
    private async Task FinalizeEndEventAsync(
        WorkflowInstance instance, List<WorkflowStepHistory> steps, WorkflowNode endNode, int cycleIndex,
        TaskItem? task, CancellationToken cancellationToken)
    {
        await _ruleHook.OnNodeActivatedAsync(new WorkflowRuleContext(
            instance.TenantId, instance.Id, instance.DefinitionId, endNode.Id,
            endNode.BpmnElementId, endNode.Name, cycleIndex, instance.TaskItemId), cancellationToken);
        // Tablero: al ALCANZAR el fin, la tarjeta cae en el tablero/columna configurado del nodo fin
        // (p.ej. "Completado"), antes de que la instancia marque la tarea como terminada.
        if (task is not null)
        {
            await MoveTaskToNodeTargetAsync(task, endNode, cancellationToken);
        }
        // Salto a otro flujo (ADR-0076): si el nodo fin tiene JumpToDefinitionId, se crea una TAREA HIJA
        // (ParentId = esta tarea) corriendo ese otro flujo, heredando Entidad y adjuntos del padre. Se resuelve
        // el starter perezosamente (evita el ciclo de DI con TaskItemService) y corre en esta misma transaccion.
        if (task is not null && endNode.JumpToDefinitionId is Guid jumpDefId
            && _serviceProvider?.GetService(typeof(IChildTaskStarter)) is IChildTaskStarter starter)
        {
            var childId = await starter.StartChildFromJumpAsync(task.Id, jumpDefId, cancellationToken);
            if (childId is not null)
            {
                var childNumber = await _db.TaskItems.AsNoTracking().Where(t => t.Id == childId)
                    .Select(t => t.Number).FirstOrDefaultAsync(cancellationToken);
                AddTaskActivity(task, null, "Sistema",
                    $"salto de flujo: se creo la tarea {childNumber} que corre el flujo destino");
            }
        }
        steps.Add(AddStep(instance, endNode, cycleIndex, isCycleStart: false, WorkflowStepStatus.Completed, isCurrent: false));
        await CloseFollowUpBranchesAsync(steps, endNode, task, cancellationToken);
    }

    /// <summary>
    /// Al llegar a un EVENTO DE FIN, el caso ya se decidio: las ramas paralelas de SEGUIMIENTO de un agente (nodo
    /// con agente y cadencia, AgentFollowUpJson) que sigan vigentes se cierran en silencio. Un fin normal solo
    /// apaga SU rama (D11), y la rama del agente quedaba Pending + vigente: el barrido la seguia tomando y le
    /// seguia escribiendo al cliente de un caso ya cerrado, reteniendo ademas la linea. Las demas ramas (pasos
    /// humanos) no se tocan.
    /// </summary>
    private async Task CloseFollowUpBranchesAsync(
        List<WorkflowStepHistory> steps, WorkflowNode endNode, TaskItem? task, CancellationToken cancellationToken)
    {
        var live = steps.Where(s => s.IsCurrent && s.Status == WorkflowStepStatus.Pending).ToList();
        if (live.Count == 0) { return; }
        var liveNodeIds = live.Select(s => s.NodeId).Distinct().ToList();
        var followUpNodeIds = await _db.WorkflowNodes.AsNoTracking()
            // AgentFollowUpJson es jsonb: solo se compara con null (comparar con "" no es json valido en Postgres).
            .Where(n => liveNodeIds.Contains(n.Id) && n.AgentFollowUpJson != null
                && _db.WorkflowNodeAgents.Any(a => a.NodeId == n.Id))
            .Select(n => n.Id)
            .ToListAsync(cancellationToken);
        if (followUpNodeIds.Count == 0) { return; }
        var toClose = live.Where(s => followUpNodeIds.Contains(s.NodeId)).ToList();
        var closed = await WorkflowInstanceLifecycle.CloseDecidedFollowUpStepsAsync(
            _db, toClose, task?.Id, DateTimeOffset.UtcNow, cancellationToken);
        if (closed > 0 && task is not null)
        {
            AddTaskActivity(task, null, "Sistema",
                $"cerro el seguimiento del agente: el caso llego al fin '{endNode.Name ?? endNode.BpmnElementId}' (no se le vuelve a escribir al cliente)");
        }
    }

    /// <summary>Mueve la tarjeta de la tarea al tablero/columna destino del nodo (si lo tiene). Columna
    /// null -> primera columna del tablero destino. Reusado al activar un paso pendiente y al alcanzar el fin.</summary>
    private async Task MoveTaskToNodeTargetAsync(TaskItem task, WorkflowNode node, CancellationToken cancellationToken)
    {
        if (node.TargetBoardId is not Guid targetBoard) { return; }
        Guid? targetColumn;
        bool columnIsDone;
        if (node.TargetColumnId is Guid fixedCol)
        {
            targetColumn = fixedCol;
            // Solo se consulta el flag de cierre; si la columna no existe, se preserva el id configurado.
            columnIsDone = await _db.TaskBoardColumns.AsNoTracking()
                .Where(c => c.Id == fixedCol).Select(c => c.IsDone).FirstOrDefaultAsync(cancellationToken);
        }
        else
        {
            var first = await _db.TaskBoardColumns.AsNoTracking()
                .Where(c => c.BoardId == targetBoard)
                .OrderBy(c => c.SortOrder).ThenBy(c => c.Name)
                .Select(c => new { c.Id, c.IsDone }).FirstOrDefaultAsync(cancellationToken);
            targetColumn = first?.Id;
            columnIsDone = first?.IsDone ?? false;
        }
        if (targetColumn is Guid col && (task.BoardId != targetBoard || task.ColumnId != col))
        {
            task.BoardId = targetBoard;
            task.ColumnId = col;
            task.ColumnEnteredAt = DateTimeOffset.UtcNow;
        }
        // Concepto de cierre (ADR-0123): si el nodo cae en una columna de cierre y trae concepto, el flujo lo
        // estampa en la tarea (equivalente automatico del prompt manual). Se recorta a 200 como el cierre manual.
        if (targetColumn is not null && columnIsDone && !string.IsNullOrWhiteSpace(node.CloseReason))
        {
            var cr = node.CloseReason!.Trim();
            task.CloseReason = SurrogateText.SafeTruncate(cr, 200)!;
        }
    }

    /// <summary>
    /// Normaliza el actor que inicia el flujo a un TenantUser del tenant (filtro global): acepta el id de
    /// TenantUser o el de PlatformUser. Si no corresponde a ninguno (Sistema, Guid.Empty, agente) se conserva
    /// el valor original; FirstValidTenantUserAsync lo descarta luego al resolver InheritStart (ADR-0075).
    /// </summary>
    private async Task<Guid?> ResolveInitiatorTenantUserAsync(Guid? actorUserId, CancellationToken cancellationToken)
    {
        if (actorUserId is not Guid id || id == Guid.Empty) { return actorUserId; }
        if (await _db.TenantUsers.AsNoTracking().AnyAsync(u => u.Id == id, cancellationToken)) { return id; }
        var byPlatform = await _db.TenantUsers.AsNoTracking()
            .Where(u => u.PlatformUserId == id)
            .Select(u => (Guid?)u.Id)
            .FirstOrDefaultAsync(cancellationToken);
        return byPlatform ?? actorUserId;
    }

    // ---- Origen del asignado (ADR-0056): resuelve el encargado concreto al activar un paso Task ----

    private async Task<Guid?> ResolveDynamicAssigneeAsync(
        WorkflowInstance instance, WorkflowNode node, Guid? predecessorUserId, CancellationToken cancellationToken)
        => node.AssigneeSource switch
        {
            // InheritStart hereda al INICIADOR del flujo; InheritPrevious, al encargado del PASO ANTERIOR.
            // En ambos se VALIDA que el id sea un tenant_user real del tenant y, si no (iniciador nulo o
            // guardado con un id que NO es de tenant -- p.ej. el id de PLATAFORMA del usuario), se cae al
            // paso anterior para que el caso lo siga llevando quien lo tomo (el primer paso se resolvio por
            // cargo). Sin esto, el paso quedaba "asignado" a un usuario fantasma y nadie podia atender (ADR-0075).
            WorkflowAssigneeSource.InheritStart
                => await FirstValidTenantUserAsync(cancellationToken, instance.StartedByTenantUserId, predecessorUserId),
            WorkflowAssigneeSource.InheritPrevious
                => await FirstValidTenantUserAsync(cancellationToken, predecessorUserId),
            WorkflowAssigneeSource.FormField => string.IsNullOrWhiteSpace(node.AssigneeFormFieldCode)
                ? null
                : await ResolveAssigneeFromFormAsync(instance.Id, node.Id, node.AssigneeFormFieldCode!.Trim(), cancellationToken),
            _ => null
        };

    /// <summary>Primer id de la lista que corresponde a un tenant_user REAL del tenant (filtro global); null
    /// si ninguno. Evita "asignar" un paso a un id que no es de tenant (iniciador guardado con id de
    /// plataforma, usuario borrado, etc.), que dejaba el paso sin encargado atendible (ADR-0075).</summary>
    private async Task<Guid?> FirstValidTenantUserAsync(CancellationToken cancellationToken, params Guid?[] candidates)
    {
        foreach (var candidate in candidates)
        {
            if (candidate is Guid id
                && await _db.TenantUsers.AsNoTracking().AnyAsync(u => u.Id == id, cancellationToken))
            {
                return id;
            }
        }
        return null;
    }

    /// <summary>Busca el valor del campo indicado y lo mapea a un TenantUser (por id o correo). Prioridad:
    /// (1) formularios COMPLETADOS y ENLAZADOS al flujo (FormFlowLink) de OTROS nodos de la instancia -- la via
    /// estandar; (2) FALLBACK: el formulario de la TAREA anclado por su numero (modulos que usan el formulario de
    /// la subcategoria, UNO por tarea, no uno por nodo -- p. ej. "Autorizacion de compra" del conciliador, donde
    /// el aprobador se elige en ese form y no hay FormFlowLink). El fallback solo actua si la via (1) no resolvio,
    /// asi que no cambia el comportamiento de los flujos que si usan formularios por nodo.</summary>
    private async Task<Guid?> ResolveAssigneeFromFormAsync(
        Guid instanceId, Guid nodeId, string fieldCode, CancellationToken cancellationToken)
    {
        // (1) Via estandar: respuestas enlazadas al flujo y completadas en OTROS nodos (la mas reciente primero).
        var linked = await _db.FormFlowLinks.AsNoTracking()
            .Where(l => l.WorkflowInstanceId == instanceId && l.WorkflowNodeId != nodeId
                && l.Status == FormFlowLinkStatus.Completed)
            .Join(_db.FormResponses.AsNoTracking(), l => l.FormResponseId, r => r.Id, (l, r) => r)
            .OrderByDescending(r => r.SubmittedAt)
            .Select(r => r.Data)
            .ToListAsync(cancellationToken);
        var fromLinked = await FindUserInFormDatasAsync(linked, fieldCode, cancellationToken);
        if (fromLinked is Guid) { return fromLinked; }

        // (2) Fallback: el formulario de la tarea por su numero (no requiere FormFlowLink). Cubre los modulos que
        //     diligencian UN formulario en la tarea (no por nodo). Se leen todas sus respuestas (incluido borrador),
        //     la mas reciente primero; se filtra por el campo buscado, asi un form sin ese campo no interfiere.
        var taskNumber = await _db.WorkflowInstances.AsNoTracking()
            .Where(i => i.Id == instanceId && i.TaskItemId != null)
            .Join(_db.TaskItems.AsNoTracking(), i => i.TaskItemId, t => t.Id, (i, t) => t.Number)
            .FirstOrDefaultAsync(cancellationToken);
        if (!string.IsNullOrWhiteSpace(taskNumber))
        {
            var byRef = await _db.FormResponses.AsNoTracking()
                .Where(r => r.Reference == taskNumber)
                .OrderByDescending(r => r.UpdatedAt)
                .Select(r => r.Data)
                .ToListAsync(cancellationToken);
            var fromRef = await FindUserInFormDatasAsync(byRef, fieldCode, cancellationToken);
            if (fromRef is Guid) { return fromRef; }
        }
        return null;
    }

    /// <summary>Primer valor no vacio del campo en la lista de datos (jsonb de respuestas) mapeado a un TenantUser
    /// (id o correo); null si ninguno resuelve. La lista llega ya ordenada por prioridad/recencia.</summary>
    private async Task<Guid?> FindUserInFormDatasAsync(
        IReadOnlyList<string> datas, string fieldCode, CancellationToken cancellationToken)
    {
        foreach (var data in datas)
        {
            var doc = FormResponseService.ParseDocument(data);
            if (doc.TryGetValue(fieldCode, out var fv) && !string.IsNullOrWhiteSpace(fv.Value))
            {
                var user = await MapValueToUserAsync(fv.Value!.Trim(), cancellationToken);
                if (user is Guid) { return user; }
            }
        }
        return null;
    }

    private async Task<Guid?> MapValueToUserAsync(string value, CancellationToken cancellationToken)
    {
        if (Guid.TryParse(value, out var id)
            && await _db.TenantUsers.AsNoTracking().AnyAsync(u => u.Id == id, cancellationToken))
        {
            return id;
        }
        var lower = value.ToLowerInvariant();
        return await _db.TenantUsers.AsNoTracking()
            .Where(u => u.Email != null && u.Email.ToLower() == lower)
            .Select(u => (Guid?)u.Id)
            .FirstOrDefaultAsync(cancellationToken);
    }

    /// <summary>Opcion de flujo "Reabrir el formulario al reiniciar" (ADR-0246): los formularios que el paso ya habia
    /// enviado en esta instancia vuelven a Borrador (con sus datos) y su vinculo a Pending, asi el paso se atiende
    /// como la primera vez: se corrige, se envia y avanza. Solo los que el nodo sigue teniendo configurados. Guarda
    /// el llamador, en la misma transaccion del reinicio; queda en la auditoria de la respuesta.</summary>
    private async Task ReopenNodeFormsOnRestartAsync(WorkflowInstance instance, WorkflowNode node, CancellationToken cancellationToken)
    {
        var enabled = await _db.WorkflowDefinitions.AsNoTracking()
            .AnyAsync(d => d.Id == instance.DefinitionId && d.ReopenFormsOnRestart, cancellationToken);
        if (!enabled) { return; }

        var links = await _db.FormFlowLinks
            .Where(l => l.WorkflowInstanceId == instance.Id && l.WorkflowNodeId == node.Id
                && l.Status == FormFlowLinkStatus.Completed)
            .ToListAsync(cancellationToken);
        if (links.Count == 0) { return; }

        var nodeFormIds = await _db.WorkflowNodeForms.AsNoTracking()
            .Where(f => f.NodeId == node.Id).Select(f => f.DefinitionId).ToListAsync(cancellationToken);
        var responseIds = links.Select(l => l.FormResponseId).Distinct().ToList();
        var responses = await _db.FormResponses
            .Where(r => responseIds.Contains(r.Id) && nodeFormIds.Contains(r.DefinitionId))
            .ToDictionaryAsync(r => r.Id, cancellationToken);

        foreach (var link in links)
        {
            if (!responses.TryGetValue(link.FormResponseId, out var response)) { continue; }
            link.Status = FormFlowLinkStatus.Pending;
            if (response.Status != FormResponseStatus.Submitted) { continue; }
            response.Status = FormResponseStatus.Draft;
            response.SubmittedAt = null;
            _db.FormResponseAudits.Add(new FormResponseAudit
            {
                TenantId = response.TenantId,
                FormResponseId = response.Id,
                DefinitionId = response.DefinitionId,
                Reference = response.Reference,
                Action = FormResponseAuditAction.Reopen,
                DataSnapshot = response.Data,
                Note = "reinicio del flujo",
                CreatedAt = DateTimeOffset.UtcNow
            });
        }
    }

    private void CompleteInstance(WorkflowInstance instance, TaskItem? task)
    {
        if (instance.Status != WorkflowInstanceStatus.Running)
        {
            return;
        }
        instance.Status = WorkflowInstanceStatus.Completed;
        instance.CompletedAt = DateTimeOffset.UtcNow;

        if (task is null)
        {
            return;
        }
        // La tarea asociada pasa a Done respetando la maquina de estados (Active/InProgress
        // -> Done; desde otros estados no se fuerza, solo queda la actividad).
        if (task.Status != TaskItemStatus.Done
            && TaskItemStateMachine.CanTransition(task.Status, TaskItemStatus.Done))
        {
            task.Status = TaskItemStatus.Done;
        }
        AddTaskActivity(task, null, "Sistema", "flujo completado");
    }

    private void MarkStuck(WorkflowInstance instance, TaskItem? task, string detail)
    {
        if (instance.Status != WorkflowInstanceStatus.Running)
        {
            return;
        }
        instance.Status = WorkflowInstanceStatus.Stuck;
        if (task is not null)
        {
            AddTaskActivity(task, null, "Sistema", $"flujo atascado (Stuck): {detail}");
        }
    }

    // ---- Helpers ----

    private sealed record WorkflowGraph(
        IReadOnlyList<WorkflowNode> Nodes,
        IReadOnlyList<WorkflowEdge> Edges,
        Dictionary<Guid, WorkflowNode> NodesById,
        Dictionary<Guid, List<WorkflowEdge>> EdgesBySource);

    /// <summary>Carga el grafo COMPLETO de la definicion (pequeno por diseno) a memoria.</summary>
    private async Task<WorkflowGraph> LoadGraphAsync(Guid definitionId, CancellationToken cancellationToken)
    {
        var nodes = await _db.WorkflowNodes.AsNoTracking()
            .Where(n => n.DefinitionId == definitionId)
            .OrderBy(n => n.StepNumber)
            .ToListAsync(cancellationToken);
        var edges = await _db.WorkflowEdges.AsNoTracking()
            .Where(e => e.DefinitionId == definitionId)
            .OrderBy(e => e.CreatedAt)
            .ToListAsync(cancellationToken);
        return new WorkflowGraph(
            nodes, edges,
            nodes.ToDictionary(n => n.Id),
            edges.GroupBy(e => e.SourceNodeId).ToDictionary(g => g.Key, g => g.ToList()));
    }

    private readonly record struct LoadedInstance(
        (WorkflowInstance Instance, List<WorkflowStepHistory> Steps, WorkflowGraph Graph, TaskItem? Task) Value,
        WorkflowResult<WorkflowInstanceDto>? Error);

    private async Task<LoadedInstance> LoadRunningInstanceAsync(Guid instanceId, CancellationToken cancellationToken)
    {
        // Nueva operacion de escritura: descarta avisos de llegada de una operacion previa que no llego a
        // notificar (p.ej. termino en conflicto), para no disparar avisos de pasos que no se persistieron.
        _arrivalNotifyBuffer.Clear();
        var instance = await _db.WorkflowInstances.FirstOrDefaultAsync(i => i.Id == instanceId, cancellationToken);
        if (instance is null)
        {
            return new LoadedInstance(default, WorkflowResult<WorkflowInstanceDto>.NotFound("Instancia de flujo no encontrada."));
        }
        if (instance.Status != WorkflowInstanceStatus.Running)
        {
            return new LoadedInstance(default, WorkflowResult<WorkflowInstanceDto>.Invalid(
                $"La instancia no esta en ejecucion (estado {instance.Status})."));
        }
        var steps = await _db.WorkflowStepHistories
            .Where(s => s.InstanceId == instanceId)
            .OrderBy(s => s.CreatedAt)
            .ToListAsync(cancellationToken);
        var graph = await LoadGraphAsync(instance.DefinitionId, cancellationToken);
        TaskItem? task = null;
        if (instance.TaskItemId is Guid taskId)
        {
            task = await _db.TaskItems.FirstOrDefaultAsync(t => t.Id == taskId, cancellationToken);
        }
        return new LoadedInstance((instance, steps, graph, task), null);
    }

    /// <summary>Nombre visible del usuario de la empresa que actua (bitacora de la tarea); "Usuario" si no se conoce.</summary>
    private async Task<string> NombreActorAsync(Guid? tenantUserId, CancellationToken cancellationToken)
    {
        if (tenantUserId is not Guid id) { return "Usuario"; }
        var u = await _db.TenantUsers.AsNoTracking().Where(x => x.Id == id)
            .Select(x => new { x.Email, Nombre = x.PlatformUser != null ? x.PlatformUser.DisplayName : null })
            .FirstOrDefaultAsync(cancellationToken);
        return u is null ? "Usuario" : !string.IsNullOrWhiteSpace(u.Nombre) ? u.Nombre! : u.Email ?? "Usuario";
    }

    private void AddTaskActivity(TaskItem task, Guid? actorUserId, string actorName, string text)
    {
        _db.TaskItemActivities.Add(new TaskItemActivity
        {
            TenantId = task.TenantId,
            TaskItemId = task.Id,
            Type = TaskActivityType.Action,
            ActorUserId = actorUserId,
            ActorName = string.IsNullOrWhiteSpace(actorName) ? "Sistema" : actorName.Trim(),
            Text = text
        });
    }

    private async Task BroadcastTaskAsync(TaskItem? task, CancellationToken cancellationToken)
    {
        if (task is not null)
        {
            await _broadcaster.TaskChangedAsync(task.TenantId, task.Id, task.Status, cancellationToken);
        }
        // Reglas de notificacion por nodo (ADR-0100): se disparan DESPUES del commit (aqui, ya fuera de la
        // transaccion) para no bloquear el avance con llamadas HTTP externas. Best-effort, una vez por llegada.
        await FlushArrivalNotificationsAsync(cancellationToken);
        if (!_deferNotifications && _holdDepth == 0) { await DrainPostCommitAsync(cancellationToken); }
    }

    // Trabajo post-commit encolado por reglas autonomas (p.ej. COTIZAR_SEGUN_MATRIZ). Solo corre cuando ya NO hay
    // transaccion activa: si el motor se unio a la transaccion de un llamador, espera a su commit (el llamador
    // vuelve a pasar por aqui o por FlushDeferredNotificationsAsync). La cola es del mismo scope (mismo tenant).
    // Lo encolado YA esta confirmado: NO se le pasa el token del llamador (si la pagina/peticion que avanzo el
    // paso termina o se cancela, el envio al proveedor no debe morir a medias) y cada accion abre su propio scope.
    // Si el circuito ya se desecho (el usuario navego), el scope del motor no se puede tocar: se ignora sin romper.
    private async Task DrainPostCommitAsync(CancellationToken cancellationToken)
    {
        _ = cancellationToken;
        if (_serviceProvider is null || _holdDepth > 0) { return; }
        IWorkflowPostCommitQueue? queue;
        try
        {
            queue = _serviceProvider.GetService(typeof(IWorkflowPostCommitQueue)) as IWorkflowPostCommitQueue;
            if (queue is null || !queue.HasPending || _db.HasActiveTransaction) { return; }
        }
        catch (ObjectDisposedException) { return; }
        await queue.DrainAsync(CancellationToken.None);
    }

    // Pasos que ACABAN de activarse (Pending) en la operacion en curso, para notificar tras el commit.
    private readonly List<(Guid NodeId, WorkflowStepHistory Step, Guid? TaskId)> _arrivalNotifyBuffer = new();

    // Modo diferido (crear tarea + arrancar flujo en UNA transaccion): los avisos esperan al commit del llamador.
    private bool _deferNotifications;

    public void BeginDeferNotifications() => _deferNotifications = true;

    // Retencion explicita (anidable) por encima del modo diferido: ver IWorkflowEngine.HoldNotifications.
    private int _holdDepth;

    public void HoldNotifications() => _holdDepth++;

    public async Task ReleaseHeldNotificationsAsync(CancellationToken cancellationToken = default)
    {
        if (_holdDepth > 0) { _holdDepth--; }
        if (_holdDepth > 0) { return; }
        await FlushArrivalNotificationsAsync(cancellationToken);
        await DrainPostCommitAsync(cancellationToken);
    }

    public async Task FlushDeferredNotificationsAsync(CancellationToken cancellationToken = default)
    {
        _deferNotifications = false;
        await FlushArrivalNotificationsAsync(cancellationToken);
        await DrainPostCommitAsync(cancellationToken);
    }

    public void DiscardDeferredNotifications()
    {
        _deferNotifications = false;
        _arrivalNotifyBuffer.Clear();
        // La cola post-commit NO se vacia aqui (podria estar drenandose y perderia trabajo ajeno): cada accion
        // encolada re-lee sus datos tras el commit y, si la operacion se revirtio, no encuentra nada y no hace nada.
    }

    private async Task FlushArrivalNotificationsAsync(CancellationToken cancellationToken)
    {
        if (_deferNotifications || _holdDepth > 0) { return; }   // el llamador los envia tras su commit / al liberar
        if (_arrivalNotifyBuffer.Count == 0) { return; }
        var pending = _arrivalNotifyBuffer.ToList();
        _arrivalNotifyBuffer.Clear();
        if (_serviceProvider is null) { return; }

        // La notificacion de llegada corre en un SCOPE NUEVO (DbContext propio) para NO chocar con el _db
        // compartido del circuito Blazor: al cerrar un paso, el broadcast SignalR hace que otros componentes
        // re-consulten el mismo contexto mientras la notificacion tambien lo usa ("A second operation was
        // started on this context"). Esa colision hacia que, p.ej., el render/lookup de la cotizacion fallara
        // y el mensaje saliera SIN el archivo (intermitente). Corre POST-commit, asi que re-lee datos ya
        // confirmados; el tenant fluye por el contexto async. Sin scope factory (tests) se cae al provider.
        var scopeFactory = _serviceProvider.GetService(typeof(IServiceScopeFactory)) as IServiceScopeFactory;
        IServiceScope? scope = scopeFactory?.CreateScope();
        try
        {
            var provider = scope?.ServiceProvider ?? _serviceProvider;
            if (provider.GetService(typeof(INodeNotifyService)) is not INodeNotifyService notify) { return; }
            foreach (var (nodeId, step, taskId) in pending)
            {
                // step.Id ya esta persistido (el commit ocurrio antes de BroadcastTaskAsync). Best-effort: no lanza.
                // Los enlaces publicos de decision se emiten DENTRO de la notificacion (por regla), no aqui.
                await notify.NotifyStepArrivalAsync(nodeId, step.Id, taskId, Guid.Empty, cancellationToken);
            }
        }
        finally { scope?.Dispose(); }
    }

    /// <summary>Se une a la transaccion del llamador si ya hay una abierta (null = unida).</summary>
    private async Task<IDbContextTransaction?> BeginTransactionIfNoneAsync(CancellationToken cancellationToken)
        => _db.HasActiveTransaction ? null : await _db.BeginTransactionAsync(cancellationToken);

    private async Task<WorkflowDefinitionDto> BuildDefinitionDtoAsync(WorkflowDefinition definition, CancellationToken cancellationToken)
    {
        var graph = await LoadGraphAsync(definition.Id, cancellationToken);
        return new WorkflowDefinitionDto(
            definition.Id, definition.ProcessCode, definition.Name, definition.Description,
            definition.Version, definition.IsPublished, definition.IsArchived,
            graph.Nodes.Select(n => new WorkflowNodeDto(
                n.Id, n.BpmnElementId, n.Name, n.NodeType, n.StepNumber, n.AllowsAssignment, n.RestartNodeId)).ToList(),
            graph.Edges.Select(e => new WorkflowEdgeDto(
                e.Id, e.SourceNodeId, e.TargetNodeId, e.BpmnElementId, e.Name, e.ConditionExpression)).ToList());
    }

    private static WorkflowInstanceDto BuildInstanceDto(WorkflowInstance instance, List<WorkflowStepHistory> steps, WorkflowGraph graph)
    {
        var current = steps.Where(s => s.IsCurrent).Select(s =>
        {
            var node = graph.NodesById[s.NodeId];
            return new WorkflowStepDto(
                s.Id, s.InstanceId, s.NodeId, node.BpmnElementId, node.Name, node.NodeType,
                s.CycleIndex, s.IsCurrent, s.IsCycleStart, s.Status,
                s.AssignedToTenantUserId, s.ExecutedByTenantUserId,
                s.ApprovalResult, s.ApprovalComment, s.CompletedAt,
                s.ExecutedByAiAgentId, s.AgentProposalResult, s.AgentProposalComment,
                s.AgentFailureReason, s.AgentAttemptedAt);
        }).ToList();
        return new WorkflowInstanceDto(
            instance.Id, instance.DefinitionId, instance.TaskItemId, instance.Status,
            instance.StartedAt, instance.CompletedAt, instance.CurrentCycle, current);
    }

    private static string StuckMessage()
        => $"El flujo quedo atascado (Stuck): se alcanzo el tope de {MaxAdvanceIterations} iteraciones.";

    private static string? Normalize(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
