using Ecorex.Application.Common;
using Ecorex.Application.Organization;
using Ecorex.Application.Tenancy;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Application.Workflows;

/// <summary>
/// Implementacion de la bandeja operativa de flujos (ola F2, ADR-0036). Resuelve los pasos
/// atendibles cruzando WorkflowStepHistory (current+Pending de instancias Running) con la
/// asignacion por nodo (INodeAssigneeResolver), y delega el avance en IWorkflowEngine.
///
/// Resolucion de "gateway adelante" y opciones de aprobacion (documentada por el spec de F2):
/// para un paso de un nodo Task, si alguna arista SALIENTE del nodo apunta a un ExclusiveGateway,
/// las OPCIONES de decision son los Name de las aristas SALIENTES DE ese gateway (p.ej.
/// "Aprobada"/"Rechazada"). El valor elegido se pasa como approvalResult a CompleteStep, donde
/// el motor lo evalua contra el ConditionExpression de las aristas del gateway (misma semantica
/// que WorkflowEngine.ResolveOutgoing). Asi la UI ofrece exactamente las salidas modeladas en el
/// BPMN, sin adivinar. Todo tenant-scoped (filtro global) y sin SQL crudo.
/// </summary>
public sealed class WorkflowInboxService : IWorkflowInboxService
{
    private const string ConflictMessage = "El paso ya fue reclamado por otro usuario.";

    private readonly IApplicationDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly INodeAssigneeResolver _resolver;
    private readonly IWorkflowEngine _engine;
    private readonly IWorkflowDesignService _design;
    private readonly IWorkflowAgentStepRunner _agentRunner;
    private readonly ITaskAdvanceGate? _advanceGate;

    public WorkflowInboxService(
        IApplicationDbContext db,
        ITenantContext tenantContext,
        INodeAssigneeResolver resolver,
        IWorkflowEngine engine,
        IWorkflowDesignService design,
        IWorkflowAgentStepRunner agentRunner,
        ITaskAdvanceGate? advanceGate = null)
    {
        _db = db;
        _tenantContext = tenantContext;
        _resolver = resolver;
        _engine = engine;
        _design = design;
        _agentRunner = agentRunner;
        _advanceGate = advanceGate;
    }

    public async Task<TaskFlowDiagramDto?> GetTaskFlowDiagramAsync(
        Guid taskId, Guid viewerTenantUserId, CancellationToken cancellationToken = default)
    {
        // La tarea debe venir de un flujo: instancia -> definicion (geometria) + historial (estado).
        var task = await _db.TaskItems.AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == taskId, cancellationToken);
        if (task?.WorkflowInstanceId is not Guid instanceId) { return null; }
        var instance = await _db.WorkflowInstances.AsNoTracking()
            .FirstOrDefaultAsync(i => i.Id == instanceId, cancellationToken);
        if (instance is null) { return null; }

        // Geometria + aristas + nombre (reusa el canvas del editor; solo lectura).
        var canvas = await _design.GetCanvasAsync(instance.DefinitionId, cancellationToken);
        if (canvas is null || canvas.Nodes.Count == 0) { return null; }

        // Estado por nodo: el step del CICLO vigente (mayor CycleIndex) de cada nodo de esta instancia.
        var histories = await _db.WorkflowStepHistories.AsNoTracking()
            .Where(s => s.InstanceId == instanceId)
            .Select(s => new
            {
                s.Id,
                s.NodeId,
                s.Status,
                s.IsCurrent,
                s.CycleIndex,
                s.ExecutedByTenantUserId,
                s.ApprovalComment,
                s.AssignedToTenantUserId,
                s.CreatedAt,
                s.CompletedAt,
                s.AgentAttemptedAt,
                s.AgentFailureReason,
                s.AgentRunLog,
                s.StartAt,
                s.PendingWhatsAppConversationId,
                s.PendingVoiceCallId,
                s.AgentNextRetryAt,
                s.AgentTokensUsed
            })
            .ToListAsync(cancellationToken);
        // Estado vigente de un nodo: mayor CicleIndex y, dentro del ciclo, el paso ACTUAL o el mas nuevo.
        // El tiebreak (IsCurrent/CreatedAt) importa cuando un nodo tiene VARIAS filas en el mismo ciclo
        // (rechazo o reapertura, que dejan la fila vieja y crean/reactivan otra): sin el, el diagrama podia
        // mostrar el paso viejo (p.ej. Skipped) en vez del vigente.
        var latestByNode = histories
            .GroupBy(h => h.NodeId)
            .ToDictionary(g => g.Key, g => g
                .OrderByDescending(h => h.CycleIndex).ThenByDescending(h => h.IsCurrent).ThenByDescending(h => h.CreatedAt)
                .First());
        var stepIdToNodeId = histories.ToDictionary(h => h.Id, h => h.NodeId);

        // Nodos con agente (automaticos): a lo sumo uno por nodo.
        var nodeIds = canvas.Nodes.Select(n => n.Id).ToList();
        // Nodos con formulario (independiente del viewer): asi HasForm es correcto para TODOS (incluido un
        // Owner/Admin que no es el asignado) y un paso con formulario se cierra por el formulario, no con
        // "Cerrar paso" a secas.
        var formNodeIds = (await _db.WorkflowNodeForms.AsNoTracking()
            .Where(f => nodeIds.Contains(f.NodeId))
            .Select(f => f.NodeId)
            .ToListAsync(cancellationToken)).ToHashSet();
        var agentRows = await (
            from a in _db.WorkflowNodeAgents.AsNoTracking()
            where nodeIds.Contains(a.NodeId)
            join ag in _db.AiAgents.AsNoTracking() on a.AiAgentId equals ag.Id into agj
            from ag in agj.DefaultIfEmpty()
            select new
            {
                a.NodeId,
                a.AiAgentId,
                AgentName = ag != null ? ag.Name : null,
                Web = a.ColmenaClientId != null,
                Voice = a.VoiceAiAgentId != null,
                WhatsApp = a.WhatsAppLineId != null,
                Email = a.CanSendEmail
            })
            .ToListAsync(cancellationToken);
        var agentByNode = agentRows.ToDictionary(x => x.NodeId, x => x.AgentName);
        var agentCapsByNode = agentRows.ToDictionary(
            x => x.NodeId, x => (x.Web, x.Voice, x.WhatsApp, x.Email));

        // Tokens de IA consumidos POR ESTA ACTIVIDAD (instancia), por nodo: se suman los AgentTokensUsed de los
        // pasos de ESTA instancia. Asi el contador es POR ACTIVIDAD (arranca en cero en cada actividad nueva) y
        // NO el acumulado global del agente a traves de todas las actividades (antes se sumaba AiUsageLog por
        // agente, lo que hacia que una actividad nueva ya mostrara el historico completo del agente).
        var tokensByNode = histories
            .GroupBy(h => h.NodeId)
            .ToDictionary(g => g.Key, g => g.Sum(h => (long)(h.AgentTokensUsed ?? 0)));

        // Etiqueta del usuario = NOMBRE (display_name del platform user); si no hay, el correo. Para que
        // el diagrama muestre "Lilian Loaiza" y no el correo/cedula.
        var userLabels = await (
                from tu in _db.TenantUsers.AsNoTracking()
                join pu in _db.PlatformUsers.AsNoTracking() on tu.PlatformUserId equals pu.Id into puj
                from pu in puj.DefaultIfEmpty()
                select new { tu.Id, Label = pu != null && pu.DisplayName != null && pu.DisplayName != "" ? pu.DisplayName : tu.Email })
            .ToDictionaryAsync(x => x.Id, x => x.Label, cancellationToken);

        // Cargo(s) del nodo (WorkflowNodePolicy -> OrgUnit del organigrama): el "cargo que atiende".
        var cargoRows = await (
            from p in _db.WorkflowNodePolicies.AsNoTracking()
            where nodeIds.Contains(p.WorkflowNodeId)
            join ou in _db.OrgUnits.AsNoTracking() on p.OrgUnitId equals ou.Id
            orderby p.SortOrder
            select new { p.WorkflowNodeId, ou.Name }).ToListAsync(cancellationToken);
        var cargoByNode = cargoRows
            .GroupBy(x => x.WorkflowNodeId)
            .ToDictionary(g => g.Key, g => string.Join(" / ", g.Select(x => x.Name)));

        // Pasos que el VIEWER puede atender en esta tarea (reusa candidatura + opciones de gateway).
        var myPending = (await GetMyPendingStepsAsync(viewerTenantUserId, cancellationToken))
            .Where(s => s.TaskItemId == taskId)
            .ToList();
        var myByNode = myPending
            .Where(p => stepIdToNodeId.ContainsKey(p.StepId))
            .GroupBy(p => stepIdToNodeId[p.StepId])
            .ToDictionary(g => g.Key, g => g.First());

        // Rutas de compuerta: si un nodo entra a un ExclusiveGateway AUTOMATICO, sus salidas son las RUTAS
        // (aprobado/rechazado + paso destino) que se muestran en el menu, coloreadas verde/rojo. Si la
        // compuerta es atendida, la ruta se elige EN ella y el paso anterior solo se cierra.
        var nameById = canvas.Nodes.ToDictionary(x => x.Id, x => x.Name);
        var gatewayIds = canvas.Nodes
            .Where(x => x.NodeType == WorkflowNodeType.ExclusiveGateway)
            .Select(x => x.Id).ToHashSet();
        var automaticGatewayIds = canvas.Nodes
            .Where(x => WorkflowInboxProjection.IsAutomaticGateway(x.NodeType, x.AllowsAssignment, x.NotifyJson))
            .Select(x => x.Id).ToHashSet();
        var routesByNode = new Dictionary<Guid, IReadOnlyList<TaskFlowRouteDto>>();
        foreach (var cn in canvas.Nodes)
        {
            var gwEdge = canvas.Edges.FirstOrDefault(x => x.SourceNodeId == cn.Id && automaticGatewayIds.Contains(x.TargetNodeId));
            if (gwEdge is null) { continue; }
            var routes = canvas.Edges
                .Where(x => x.SourceNodeId == gwEdge.TargetNodeId && !string.IsNullOrWhiteSpace(x.Name))
                .Select(x => new TaskFlowRouteDto(
                    x.Name!.Trim(),
                    nameById.TryGetValue(x.TargetNodeId, out var tn) ? tn : null,
                    ClassifyRoute(x.Name, x.ConditionExpression)))
                .ToList();
            if (routes.Count > 0) { routesByNode[cn.Id] = routes; }
        }
        // Compuerta ATENDIDA (ADR-0068) como paso ACTUAL: sus PROPIAS salidas son las rutas que el
        // encargado (o un Owner/Admin) elige EN la compuerta. Sin esto, el menu de la compuerta vigente
        // no ofrecia las rutas (solo se colgaban del paso ANTERIOR) y no se podia decidir (bug reportado).
        // Mismo Option que WorkflowInboxProjection.OwnRoutes (el Name de la arista) para que el motor enrute.
        foreach (var gwId in gatewayIds)
        {
            if (routesByNode.ContainsKey(gwId)) { continue; }
            // TODAS las salidas (aunque el edge no tenga nombre): la rama se ELIGE por su DESTINO. La
            // etiqueta es el nombre del edge si lo tiene; si no, el nombre del paso destino. El motor sigue
            // la rama por TargetNodeId (ADR-0072), asi que no depende de nombres ni condiciones.
            var ownRoutes = canvas.Edges
                .Where(x => x.SourceNodeId == gwId)
                .Select(x =>
                {
                    var targetName = nameById.TryGetValue(x.TargetNodeId, out var tn) ? tn : null;
                    var label = !string.IsNullOrWhiteSpace(x.Name) ? x.Name!.Trim() : (targetName ?? "(salida)");
                    return new TaskFlowRouteDto(
                        label, targetName,
                        ClassifyRoute(string.IsNullOrWhiteSpace(x.Name) ? targetName : x.Name, x.ConditionExpression),
                        x.TargetNodeId);
                })
                .ToList();
            if (ownRoutes.Count > 0) { routesByNode[gwId] = ownRoutes; }
        }

        // Notas colaborativas del equipo (ADR-0071): recados por nodo de esta instancia, en orden.
        var notesByNode = (await (
                from nt in _db.WorkflowNodeNotes.AsNoTracking()
                where nt.InstanceId == instanceId
                orderby nt.CreatedAt
                select new { nt.NodeId, nt.AuthorName, nt.Text, nt.CreatedAt })
            .ToListAsync(cancellationToken))
            .GroupBy(x => x.NodeId)
            .ToDictionary(
                g => g.Key,
                g => (IReadOnlyList<TaskFlowNoteDto>)g
                    .Select(x => new TaskFlowNoteDto(x.AuthorName, x.Text, x.CreatedAt)).ToList());

        // Reapertura de pasos (ADR-0070): SOLO el encargado que lo cerro (decision del usuario 2026-08-24;
        // sin override de Owner/Admin).
        var typeById = canvas.Nodes.ToDictionary(x => x.Id, x => x.NodeType);
        var adjacency = canvas.Edges
            .GroupBy(e => e.SourceNodeId)
            .ToDictionary(g => g.Key, g => g.Select(e => e.TargetNodeId).ToList());
        // True si HACIA ADELANTE de este nodo hay un cierre HUMANO (Task/EndEvent Completed) o un rechazo.
        // Las compuertas automaticas Completed (parte del avance normal) NO cuentan como cierre humano.
        bool DownstreamHasHumanClose(Guid startId)
        {
            var seen = new HashSet<Guid> { startId };
            var stack = new Stack<Guid>();
            stack.Push(startId);
            while (stack.Count > 0)
            {
                var id = stack.Pop();
                if (!adjacency.TryGetValue(id, out var outs)) { continue; }
                foreach (var t in outs)
                {
                    if (!seen.Add(t)) { continue; }
                    if (latestByNode.TryGetValue(t, out var th))
                    {
                        if (th.Status == WorkflowStepStatus.Rejected) { return true; }
                        if (th.Status == WorkflowStepStatus.Completed
                            && typeById.TryGetValue(t, out var tt)
                            && (tt == WorkflowNodeType.Task || tt == WorkflowNodeType.EndEvent))
                        {
                            return true;
                        }
                    }
                    stack.Push(t);
                }
            }
            return false;
        }

        // Ramas DESCARTADAS (ADR-0073): un nodo SIN historial que ya NO es alcanzable hacia adelante desde
        // ningun paso vigente quedo descartado (la compuerta tomo la otra ruta) -> se pinta en gris. Mientras
        // la compuerta NO se ha decidido, ambas salidas son alcanzables desde ella (vigente) y NO se griselan.
        var reachableFromCurrent = new HashSet<Guid>();
        {
            var stack = new Stack<Guid>();
            foreach (var kv in latestByNode)
            {
                if (kv.Value.IsCurrent && reachableFromCurrent.Add(kv.Key)) { stack.Push(kv.Key); }
            }
            while (stack.Count > 0)
            {
                var id = stack.Pop();
                if (!adjacency.TryGetValue(id, out var outs)) { continue; }
                foreach (var t in outs)
                {
                    if (reachableFromCurrent.Add(t)) { stack.Push(t); }
                }
            }
        }

        var nodes = canvas.Nodes.Select(n =>
        {
            latestByNode.TryGetValue(n.Id, out var h);
            var isAbandoned = h is null && !reachableFromCurrent.Contains(n.Id);
            var state = h is null
                ? TaskFlowNodeState.Pending
                : h.Status == WorkflowStepStatus.Completed ? TaskFlowNodeState.Completed
                : h.Status == WorkflowStepStatus.Rejected ? TaskFlowNodeState.Rejected
                : h.Status == WorkflowStepStatus.Skipped ? TaskFlowNodeState.Skipped
                : h.IsCurrent ? TaskFlowNodeState.Current
                : TaskFlowNodeState.Pending;
            myByNode.TryGetValue(n.Id, out var my);
            var isAuto = agentByNode.TryGetValue(n.Id, out var agentName);
            var by = h?.ExecutedByTenantUserId is Guid ex && userLabels.TryGetValue(ex, out var em) ? em : null;
            var assignee = h?.AssignedToTenantUserId is Guid asg && userLabels.TryGetValue(asg, out var al) ? al : null;
            // Ultima actividad reportada: cierre si ya cerro, si no el momento en que el paso quedo vigente.
            DateTimeOffset? lastAt = h?.CompletedAt ?? h?.CreatedAt;
            // En espera: solo tiene sentido en el paso vigente (aun sin cerrar).
            DateTimeOffset? waitingSince = state == TaskFlowNodeState.Current ? h?.CreatedAt : null;
            // Reapertura (ADR-0070): un paso Task CERRADO (no automatico) es reabrible por su encargado o un
            // Owner/Admin, siempre que la instancia siga Running y NINGUN paso posterior este cerrado/rechazado.
            var canReopen = state == TaskFlowNodeState.Completed
                && n.NodeType == WorkflowNodeType.Task
                && !isAuto
                && instance.Status == WorkflowInstanceStatus.Running
                && (h?.ExecutedByTenantUserId is Guid exu && exu == viewerTenantUserId)
                && !DownstreamHasHumanClose(n.Id);
            return new TaskFlowNodeDto(
                NodeId: n.Id,
                Name: n.Name,
                NodeType: n.NodeType,
                X: n.X, Y: n.Y, W: n.W, H: n.H,
                State: state,
                IsCurrent: h?.IsCurrent ?? false,
                IsMine: my?.IsMine ?? false,
                IsClaimable: my?.IsClaimable ?? false,
                // StepId del paso VIGENTE del nodo aunque el viewer no sea el asignado: asi un Owner/Admin
                // (o quien atiende) puede accionar sobre el paso actual desde el diagrama.
                StepId: my?.StepId ?? (h is { IsCurrent: true, Status: WorkflowStepStatus.Pending } ? h.Id : (Guid?)null),
                HasForm: formNodeIds.Contains(n.Id),
                ApprovalOptions: my?.ApprovalOptions ?? Array.Empty<string>(),
                IsAuto: isAuto,
                AgentName: agentName,
                ByLabel: by,
                Note: h?.ApprovalComment,
                HasNote: !string.IsNullOrWhiteSpace(h?.ApprovalComment),
                AssigneeLabel: assignee,
                LastActivityAt: lastAt,
                WaitingSince: waitingSince,
                Routes: routesByNode.TryGetValue(n.Id, out var nodeRoutes) ? nodeRoutes : null,
                CargoLabel: cargoByNode.TryGetValue(n.Id, out var cargo) ? cargo : null,
                // Apariencia configurada (editor de flujos): color de paleta + nota post-it del nodo.
                Color: n.Color,
                ConfigNote: n.Note,
                CanReopen: canReopen,
                ReopenStepId: canReopen ? h!.Id : (Guid?)null,
                IsAbandoned: isAbandoned,
                TeamNotes: notesByNode.TryGetValue(n.Id, out var teamNotes) ? teamNotes : null,
                AgentTokens: isAuto && tokensByNode.TryGetValue(n.Id, out var tk) && tk > 0 ? tk : null,
                AgentWeb: isAuto && agentCapsByNode.TryGetValue(n.Id, out var caps) && caps.Web,
                AgentVoice: isAuto && agentCapsByNode.TryGetValue(n.Id, out var capsV) && capsV.Voice,
                AgentWhatsApp: isAuto && agentCapsByNode.TryGetValue(n.Id, out var capsW) && capsW.WhatsApp,
                AgentEmail: isAuto && agentCapsByNode.TryGetValue(n.Id, out var capsE) && capsE.Email,
                AgentFailureReason: isAuto && h is { IsCurrent: true, Status: WorkflowStepStatus.Pending, AgentAttemptedAt: not null }
                    ? h.AgentFailureReason : null,
                AgentRunLog: isAuto ? h?.AgentRunLog : null,
                RuntimeDx: n.RuntimeLayoutDx,
                RuntimeDy: n.RuntimeLayoutDy,
                // Inicio programado del paso vigente (Plazos v2): si esta en el futuro, el agente aun no arranca.
                ScheduledStartAt: h is { IsCurrent: true } ? h.StartAt : null,
                // ADR-0092/0120: el agente del paso vigente quedo EN ESPERA de respuesta del cliente (WhatsApp o
                // llamada). La UI lo muestra como "en espera", no "trabajando" (no esta pensando).
                AwaitingReply: isAuto && h is { IsCurrent: true }
                    && (h.PendingWhatsAppConversationId != null || h.PendingVoiceCallId != null),
                // Proximo recordatorio programado (cadencia de seguimiento / reintento ADR-0121) del paso vigente.
                AgentNextRetryAt: isAuto && h is { IsCurrent: true } ? h.AgentNextRetryAt : null);
        }).ToList();

        var edges = canvas.Edges
            .Select(e => new TaskFlowEdgeDto(
                e.SourceNodeId, e.TargetNodeId, e.Name,
                !string.IsNullOrWhiteSpace(e.ConditionExpression),
                gatewayIds.Contains(e.SourceNodeId) ? ClassifyRoute(e.Name, e.ConditionExpression) : TaskFlowRouteKind.Neutral))
            .ToList();

        var minX = canvas.Nodes.Min(n => n.X);
        var minY = canvas.Nodes.Min(n => n.Y);
        var maxX = canvas.Nodes.Max(n => n.X + n.W);
        var maxY = canvas.Nodes.Max(n => n.Y + n.H);

        return new TaskFlowDiagramDto(
            FlowName: canvas.Name,
            MinX: minX, MinY: minY, Width: maxX - minX, Height: maxY - minY,
            Nodes: nodes, Edges: edges,
            InstanceId: instance.Id,
            IsCancelled: instance.Status == WorkflowInstanceStatus.Cancelled);
    }

    public async Task<WorkflowResult<bool>> SetNodeRuntimeOffsetAsync(
        Guid nodeId, int dx, int dy, CancellationToken cancellationToken = default)
    {
        // Tenant-scoped por el filtro global (no se filtra a mano por TenantId).
        var node = await _db.WorkflowNodes.FirstOrDefaultAsync(n => n.Id == nodeId, cancellationToken);
        if (node is null) { return WorkflowResult<bool>.NotFound("Nodo de flujo no encontrado."); }
        // (0,0) limpia el override (vuelve al auto-layout); si no, se guarda el desplazamiento.
        node.RuntimeLayoutDx = dx == 0 ? null : dx;
        node.RuntimeLayoutDy = dy == 0 ? null : dy;
        await _db.SaveChangesAsync(cancellationToken);
        return WorkflowResult<bool>.Ok(true);
    }

    public async Task<IReadOnlyList<PendingStepDto>> GetMyPendingStepsAsync(
        Guid tenantUserId, CancellationToken cancellationToken = default)
    {
        // Pasos current+Pending de instancias Running del tenant (filtro global) con su nodo,
        // instancia y (si la hay) tarea. Se trae el conjunto a memoria para resolver candidatos
        // por nodo (INodeAssigneeResolver hace su propia consulta del organigrama).
        var rows = await (
            from step in _db.WorkflowStepHistories.AsNoTracking()
            where step.IsCurrent && step.Status == WorkflowStepStatus.Pending
            join instance in _db.WorkflowInstances.AsNoTracking()
                on step.InstanceId equals instance.Id
            where instance.Status == WorkflowInstanceStatus.Running
            join node in _db.WorkflowNodes.AsNoTracking()
                on step.NodeId equals node.Id
            join definition in _db.WorkflowDefinitions.AsNoTracking()
                on instance.DefinitionId equals definition.Id
            select new
            {
                Step = step,
                Node = node,
                ProcessName = definition.Name,
                ProcessCode = definition.ProcessCode,
                DefinitionId = definition.Id,
                instance.TaskItemId
            }).ToListAsync(cancellationToken);

        if (rows.Count == 0)
        {
            return [];
        }

        // Datos de las tareas asociadas (numero + titulo) para el encabezado de cada paso.
        var taskIds = rows.Where(r => r.TaskItemId is not null).Select(r => r.TaskItemId!.Value).Distinct().ToList();
        var tasks = taskIds.Count == 0
            ? new Dictionary<Guid, (string? Number, string Title)>()
            : await _db.TaskItems.AsNoTracking()
                .Where(t => taskIds.Contains(t.Id))
                .Select(t => new { t.Id, t.Number, t.Title })
                .ToDictionaryAsync(
                    t => t.Id,
                    t => ((string? Number, string Title))((string?)t.Number, t.Title),
                    cancellationToken);

        // Etiquetas de usuario (asignado / candidatos) por email para mostrar "de Fulano".
        var userLabels = await _db.TenantUsers.AsNoTracking()
            .Select(u => new { u.Id, u.Email })
            .ToDictionaryAsync(u => u.Id, u => u.Email, cancellationToken);

        // Nodos con formulario (WorkflowNodeForm): "hasForm" del paso.
        var nodeIds = rows.Select(r => r.Node.Id).Distinct().ToList();
        var formNodeIds = (await _db.WorkflowNodeForms.AsNoTracking()
            .Where(f => nodeIds.Contains(f.NodeId))
            .Select(f => f.NodeId)
            .ToListAsync(cancellationToken)).ToHashSet();

        // Aristas de las definiciones involucradas: para detectar gateway adelante y sus opciones.
        var definitionIds = rows.Select(r => r.DefinitionId).Distinct().ToList();
        var edges = (await _db.WorkflowEdges.AsNoTracking()
            .Where(e => definitionIds.Contains(e.DefinitionId))
            .Select(e => new { e.SourceNodeId, e.TargetNodeId, e.Name })
            .ToListAsync(cancellationToken))
            .Select(e => new WorkflowInboxProjection.EdgeRow(e.SourceNodeId, e.TargetNodeId, e.Name))
            .ToList();
        // Solo las compuertas AUTOMATICAS (sin asignacion) cuentan como "gateway adelante" de un Task: alli la
        // decision la toma el paso anterior. Una compuerta ATENDIDA (ADR-0068) es un punto de decision en si
        // misma; el paso anterior se completa normal y la ruta se pide EN la compuerta.
        var gatewayNodeIds = (await _db.WorkflowNodes.AsNoTracking()
            .Where(n => definitionIds.Contains(n.DefinitionId)
                && n.NodeType == WorkflowNodeType.ExclusiveGateway && !n.AllowsAssignment)
            .Select(n => new { n.Id, n.NodeType, n.AllowsAssignment, n.NotifyJson })
            .ToListAsync(cancellationToken))
            .Where(n => WorkflowInboxProjection.IsAutomaticGateway(n.NodeType, n.AllowsAssignment, n.NotifyJson))
            .Select(n => n.Id)
            .ToHashSet();

        // Candidatos por nodo EN LOTE (mata el N+1): antes se llamaba al resolver por cada paso sin
        // reclamar dentro del loop, y cada llamada recargaba TODO el organigrama. Ahora se resuelven de
        // una sola vez los nodos que esperan a un humano y estan sin reclamar.
        var candidateNodeIds = rows
            .Where(r => r.Step.AssignedToTenantUserId is null && r.Node.WaitsForHuman)
            .Select(r => r.Node.Id)
            .Distinct()
            .ToList();
        var candidatesByNode = await _resolver.ResolveCandidatesForNodesAsync(candidateNodeIds, cancellationToken);

        var result = new List<PendingStepDto>();
        foreach (var row in rows)
        {
            var step = row.Step;
            var node = row.Node;
            var isMine = step.AssignedToTenantUserId == tenantUserId;
            var isUnassigned = step.AssignedToTenantUserId is null;

            // Candidato = asignado a mi, o (sin asignar y soy candidato de la policy del nodo). Aplica a los
            // nodos que ESPERAN a un humano (Task siempre; compuerta/fin atendidos, ADR-0068).
            var isCandidate = isMine;
            if (isUnassigned && node.WaitsForHuman)
            {
                isCandidate = candidatesByNode.TryGetValue(node.Id, out var candidates)
                    && candidates.Contains(tenantUserId);
            }
            if (!isMine && !isCandidate)
            {
                continue;
            }

            // Opciones de decision (logica pura): una compuerta ATENDIDA ofrece SUS PROPIAS rutas (ADR-0068);
            // los demas nodos, las de una compuerta AUTOMATICA que tengan adelante.
            var (isGatewayAhead, approvalOptions) =
                node.NodeType == WorkflowNodeType.ExclusiveGateway && node.WaitsForHuman
                    ? (true, WorkflowInboxProjection.OwnRoutes(node.Id, edges))
                    : WorkflowInboxProjection.ResolveGatewayAhead(node.Id, edges, gatewayNodeIds);

            string? taskNumber = null;
            string? taskTitle = null;
            if (row.TaskItemId is Guid tid && tasks.TryGetValue(tid, out var t))
            {
                taskNumber = t.Number;
                taskTitle = t.Title;
            }

            var assignedLabel = step.AssignedToTenantUserId is Guid assignee
                ? (userLabels.TryGetValue(assignee, out var email) ? email : "(usuario)")
                : "Sin reclamar";

            result.Add(new PendingStepDto(
                StepId: step.Id,
                InstanceId: step.InstanceId,
                TaskItemId: row.TaskItemId,
                TaskNumber: taskNumber,
                TaskTitle: taskTitle,
                ProcessName: row.ProcessName,
                ProcessCode: row.ProcessCode,
                NodeName: node.Name,
                NodeType: node.NodeType,
                AssignedToTenantUserId: step.AssignedToTenantUserId,
                AssignedToLabel: assignedLabel,
                IsMine: isMine,
                IsClaimable: isUnassigned && isCandidate,
                AllowsReassignment: node.AllowsAssignment,
                HasForm: formNodeIds.Contains(node.Id),
                IsGatewayAhead: isGatewayAhead,
                ApprovalOptions: approvalOptions,
                CycleIndex: step.CycleIndex,
                CreatedAt: step.CreatedAt));
        }

        return result
            .OrderBy(s => s.CreatedAt)
            .ThenBy(s => s.TaskNumber, StringComparer.Ordinal)
            .ToList();
    }

    public async Task<WorkflowResult<bool>> ClaimStepAsync(
        Guid stepId, Guid tenantUserId, CancellationToken cancellationToken = default)
    {
        var loaded = await LoadCurrentStepAsync(stepId, cancellationToken);
        if (loaded.Error is not null)
        {
            return loaded.Error;
        }
        var (step, node) = loaded.Value;

        if (step.AssignedToTenantUserId == tenantUserId)
        {
            return WorkflowResult<bool>.Ok(true);
        }
        if (step.AssignedToTenantUserId is not null && !node.AllowsAssignment)
        {
            return WorkflowResult<bool>.Conflict(ConflictMessage);
        }

        if (!await IsCandidateAsync(node, tenantUserId, cancellationToken))
        {
            return WorkflowResult<bool>.Invalid("No eres candidato para atender este paso.");
        }

        step.AssignedToTenantUserId = tenantUserId;
        await _db.SaveChangesAsync(cancellationToken);
        return WorkflowResult<bool>.Ok(true);
    }

    public async Task<WorkflowResult<bool>> ReassignStepAsync(
        Guid stepId, Guid toTenantUserId, Guid actorUserId, CancellationToken cancellationToken = default)
    {
        var loaded = await LoadCurrentStepAsync(stepId, cancellationToken);
        if (loaded.Error is not null)
        {
            return loaded.Error;
        }
        var (step, node) = loaded.Value;

        if (!node.AllowsAssignment)
        {
            return WorkflowResult<bool>.Invalid("El nodo no admite reasignacion.");
        }
        if (!await IsCandidateAsync(node, toTenantUserId, cancellationToken))
        {
            return WorkflowResult<bool>.Invalid("El destino no es candidato para atender este paso.");
        }

        step.AssignedToTenantUserId = toTenantUserId;

        // Auditoria en la actividad de la tarea (si el flujo esta ligado a una tarea).
        var instance = await _db.WorkflowInstances.AsNoTracking()
            .FirstOrDefaultAsync(i => i.Id == step.InstanceId, cancellationToken);
        if (instance?.TaskItemId is Guid taskId)
        {
            var task = await _db.TaskItems.FirstOrDefaultAsync(t => t.Id == taskId, cancellationToken);
            var toEmail = await _db.TenantUsers.AsNoTracking()
                .Where(u => u.Id == toTenantUserId).Select(u => u.Email)
                .FirstOrDefaultAsync(cancellationToken);
            if (task is not null)
            {
                _db.TaskItemActivities.Add(new TaskItemActivity
                {
                    TenantId = task.TenantId,
                    TaskItemId = task.Id,
                    Type = TaskActivityType.Action,
                    ActorUserId = actorUserId,
                    ActorName = "Usuario",
                    Text = $"reasigno el paso {node.Name ?? node.BpmnElementId} del flujo a {toEmail ?? "otro usuario"}"
                });
            }
        }

        await _db.SaveChangesAsync(cancellationToken);
        return WorkflowResult<bool>.Ok(true);
    }

    public async Task<WorkflowResult<WorkflowInstanceDto>> CompletePendingStepAsync(
        Guid stepId, Guid tenantUserId, string? approvalResult, string? approvalComment,
        CancellationToken cancellationToken = default)
    {
        var loaded = await LoadCurrentStepAsync(stepId, cancellationToken);
        if (loaded.Error is not null)
        {
            return WorkflowResult<WorkflowInstanceDto>.Invalid(loaded.Error.Error ?? "Paso no vigente.");
        }
        var (step, node) = loaded.Value;

        // Solo el ASIGNADO o, si el paso esta sin asignar, un CANDIDATO de su cargo puede cerrar (decision
        // del usuario 2026-08-24): se respeta la asignacion, sin override de Owner/Admin. Un candidato del
        // cargo primero RECLAMA el paso (ClaimStepAsync) y luego lo cierra.
        var authorized = step.AssignedToTenantUserId == tenantUserId
            || (step.AssignedToTenantUserId is null && await IsCandidateAsync(node, tenantUserId, cancellationToken));
        if (!authorized)
        {
            return WorkflowResult<WorkflowInstanceDto>.Invalid("Solo el encargado asignado (o su cargo) puede cerrar este paso.");
        }

        // Formulario OBLIGATORIO (ADR-0077): si el nodo tiene un formulario marcado requerido y aun no se
        // ha enviado, no se puede cerrar el paso. El mensaje NOMBRA cual falta.
        if (await FirstUnfilledRequiredFormAsync(step, node, cancellationToken) is { } missingForm)
        {
            return WorkflowResult<WorkflowInstanceDto>.Invalid(
                $"Este paso requiere el formulario '{missingForm}'. Diligencialo antes de cerrar (al cerrar se envia solo; no hace falta pulsar Enviar).");
        }

        // Guardas de los modulos (ADR-0267): se consultan tambien AQUI, antes del auto-envio, para que un "no" no
        // deje enviados los borradores del paso. El motor vuelve a preguntar al cerrarlo.
        if (_advanceGate is { HasGuards: true }
            && await _db.WorkflowInstances.AsNoTracking().Where(i => i.Id == step.InstanceId)
                .Select(i => i.TaskItemId).FirstOrDefaultAsync(cancellationToken) is Guid guardedTaskId)
        {
            var verdict = await _advanceGate.CheckAsync(new TaskAdvanceRequest(
                step.TenantId, guardedTaskId, TaskAdvanceKind.CompleteStep, step.InstanceId, step.Id,
                node.Id, node.BpmnElementId, node.Name, Decision: string.IsNullOrWhiteSpace(approvalResult) ? null : approvalResult.Trim(),
                ActorTenantUserId: tenantUserId, Reason: string.IsNullOrWhiteSpace(approvalComment) ? null : approvalComment.Trim()), cancellationToken);
            if (verdict.Outcome != TaskAdvanceOutcome.Allow)
            {
                return verdict.Outcome == TaskAdvanceOutcome.RequireReason
                    ? WorkflowResult<WorkflowInstanceDto>.ReasonRequired(verdict.Message!)
                    : WorkflowResult<WorkflowInstanceDto>.Invalid(verdict.Message!);
            }
        }

        // Auto-envio al cerrar (fix del "gotcha"): si el paso tiene formularios DILIGENCIADOS pero aun en
        // borrador (link Pending con datos), al cerrar el paso se dan por ENVIADOS (respuesta Submitted +
        // link Completed). Asi el dato llega a los pasos siguientes -p.ej. el agente que lee la 'necesidad'-
        // en vez de perderse porque la persona cerro el paso sin pulsar "Enviar". Solo aplica a formularios
        // CON datos; los obligatorios ya se validaron arriba, y un borrador vacio se deja como esta.
        await AutoSubmitFilledStepFormsAsync(step, tenantUserId, cancellationToken);
        // Ademas, los formularios OBLIGATORIOS del nodo diligenciados pero SIN link de paso (p.ej. el COT creado
        // desde la tarjeta de genero, anclado a "{numero}-{n}") tambien se dan por enviados al cerrar.
        await AutoSubmitRequiredNodeFormsByReferenceAsync(step, node, tenantUserId, cancellationToken);

        // La decision (approvalResult) se captura EN el paso Task que entra a la compuerta. El
        // motor la propaga: al avanzar, el exclusiveGateway se auto-resuelve heredando este
        // ApprovalResult y enruta por el ConditionExpression de sus aristas (ADR-0037). La
        // bandeja ya no completa el gateway a mano: es una responsabilidad del motor.
        return await _engine.CompleteStepAsync(
            step.InstanceId, step.Id, tenantUserId, approvalResult, approvalComment,
            cancellationToken: cancellationToken);
    }

    /// <summary>Da por ENVIADOS los formularios del paso que estan diligenciados pero aun en borrador (link
    /// Pending con datos): respuesta -> Submitted, link -> Completed. Solo los que tienen datos (un borrador
    /// vacio se ignora). Se usa al CERRAR el paso para que el dato llegue a los pasos siguientes aunque la
    /// persona no haya pulsado "Enviar" en el formulario.</summary>
    private async Task AutoSubmitFilledStepFormsAsync(
        Domain.Entities.WorkflowStepHistory step, Guid tenantUserId, CancellationToken cancellationToken)
    {
        var links = await _db.FormFlowLinks
            .Where(l => l.WorkflowInstanceId == step.InstanceId
                && l.WorkflowNodeId == step.NodeId
                && l.Status == FormFlowLinkStatus.Pending)
            .ToListAsync(cancellationToken);
        if (links.Count == 0) { return; }

        var responseIds = links.Select(l => l.FormResponseId).ToList();
        var responses = await _db.FormResponses
            .Where(r => responseIds.Contains(r.Id))
            .ToListAsync(cancellationToken);
        var byId = responses.ToDictionary(r => r.Id);

        var now = DateTimeOffset.UtcNow;
        var changed = false;
        foreach (var link in links)
        {
            if (!byId.TryGetValue(link.FormResponseId, out var response) || !FormHasData(response.Data))
            {
                continue;
            }
            if (response.Status != FormResponseStatus.Submitted)
            {
                response.Status = FormResponseStatus.Submitted;
                response.SubmittedAt = now;
                response.SubmittedByTenantUserId = tenantUserId;
            }
            link.Status = FormFlowLinkStatus.Completed;
            changed = true;
        }
        if (changed) { await _db.SaveChangesAsync(cancellationToken); }
    }

    /// <summary>Al cerrar el paso, da por ENVIADOS los formularios OBLIGATORIOS del nodo que estan DILIGENCIADOS
    /// (con datos) pero en borrador, anclados al numero de la tarea o a una variante "{numero}-{n}", AUNQUE no
    /// tengan FormFlowLink (p.ej. el COT creado desde la tarjeta de genero, no desde "Diligenciar" del paso).
    /// Complementa a AutoSubmitFilledStepFormsAsync (que solo cubre los links Pending del paso).</summary>
    private async Task AutoSubmitRequiredNodeFormsByReferenceAsync(
        Domain.Entities.WorkflowStepHistory step, Domain.Entities.WorkflowNode node, Guid tenantUserId,
        CancellationToken cancellationToken)
    {
        var requiredDefIds = await _db.WorkflowNodeForms.AsNoTracking()
            .Where(f => f.NodeId == node.Id && f.IsRequired)
            .Select(f => f.DefinitionId)
            .ToListAsync(cancellationToken);
        if (requiredDefIds.Count == 0) { return; }

        var taskNumber = await _db.WorkflowInstances.AsNoTracking()
            .Where(i => i.Id == step.InstanceId && i.TaskItemId != null)
            .Join(_db.TaskItems.AsNoTracking(), i => i.TaskItemId, t => t.Id, (i, t) => t.Number)
            .FirstOrDefaultAsync(cancellationToken);
        if (taskNumber == null) { return; }
        var variantPrefix = taskNumber + "-";

        var drafts = await _db.FormResponses
            .Where(r => requiredDefIds.Contains(r.DefinitionId) && r.Reference != null
                && (r.Reference == taskNumber || r.Reference.StartsWith(variantPrefix))
                && r.Status == FormResponseStatus.Draft)
            .ToListAsync(cancellationToken);
        if (drafts.Count == 0) { return; }

        var now = DateTimeOffset.UtcNow;
        var changed = false;
        foreach (var r in drafts)
        {
            if (!FormHasData(r.Data)) { continue; } // borrador vacio: no se envia
            r.Status = FormResponseStatus.Submitted;
            r.SubmittedAt = now;
            r.SubmittedByTenantUserId = tenantUserId;
            changed = true;
        }
        if (changed) { await _db.SaveChangesAsync(cancellationToken); }
    }

    /// <summary>true si el jsonb de la respuesta tiene ALGUN dato (no es null/vacio ni "{}").</summary>
    private static bool FormHasData(string? data)
    {
        if (string.IsNullOrWhiteSpace(data)) { return false; }
        var t = data.Trim();
        return t.Length > 2 && t != "{}" && t != "[]" && t != "null";
    }

    public async Task<WorkflowResult<bool>> ReopenStepAsync(
        Guid reopenStepId, Guid tenantUserId, CancellationToken cancellationToken = default)
    {
        var step = await _db.WorkflowStepHistories.AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == reopenStepId, cancellationToken);
        if (step is null)
        {
            return WorkflowResult<bool>.NotFound("El paso no existe.");
        }
        if (step.Status != WorkflowStepStatus.Completed)
        {
            return WorkflowResult<bool>.Invalid("Solo se puede reabrir un paso ya cerrado.");
        }

        // Reabre SOLO el ENCARGADO que lo cerro (decision del usuario 2026-08-24: se respeta la asignacion,
        // sin override de Owner/Admin). El motor revalida el estado (que no haya cierre humano posterior).
        var authorized = step.ExecutedByTenantUserId is Guid ex && ex == tenantUserId;
        if (!authorized)
        {
            return WorkflowResult<bool>.Invalid("Solo quien cerro el paso puede reabrirlo.");
        }

        var result = await _engine.ReopenStepAsync(step.InstanceId, step.Id, tenantUserId, cancellationToken);
        return result.IsOk
            ? WorkflowResult<bool>.Ok(true)
            : WorkflowResult<bool>.Invalid(result.Error ?? "No se pudo reabrir el paso.");
    }

    public async Task<WorkflowResult<bool>> CancelAgentStepAsync(
        Guid stepId, Guid tenantUserId, CancellationToken cancellationToken = default)
    {
        var loaded = await LoadCurrentStepAsync(stepId, cancellationToken);
        if (loaded.Error is not null)
        {
            return loaded.Error;
        }
        var (step, node) = loaded.Value;

        // Debe ser un paso atendido por un agente.
        var isAgent = await _db.WorkflowNodeAgents.AsNoTracking().AnyAsync(a => a.NodeId == step.NodeId, cancellationToken);
        if (!isAgent)
        {
            return WorkflowResult<bool>.Invalid("Este paso no lo atiende un agente de IA.");
        }

        // Misma autorizacion que "Retomar y cerrar" (CompletePendingStepAsync): el asignado o, si el paso
        // esta sin asignar, un candidato de su cargo. Asi el boton "Terminar" y este servicio coinciden.
        var authorized = step.AssignedToTenantUserId == tenantUserId
            || (step.AssignedToTenantUserId is null && await IsCandidateAsync(node, tenantUserId, cancellationToken));
        if (!authorized)
        {
            return WorkflowResult<bool>.Invalid("Solo el encargado (o su cargo) puede terminar este paso.");
        }

        var ok = await _agentRunner.CancelAsync(stepId, tenantUserId, cancellationToken);
        return ok
            ? WorkflowResult<bool>.Ok(true)
            : WorkflowResult<bool>.Invalid("El paso ya no esta atendido por un agente.");
    }

    public async Task<WorkflowResult<bool>> AddNodeNoteAsync(
        Guid taskId, Guid nodeId, Guid tenantUserId, string text, CancellationToken cancellationToken = default)
    {
        var body = (text ?? "").Trim();
        if (body.Length == 0)
        {
            return WorkflowResult<bool>.Invalid("La nota no puede estar vacia.");
        }
        if (body.Length > 2000)
        {
            body = SurrogateText.SafeTruncate(body, 2000)!;
        }

        var task = await _db.TaskItems.AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == taskId, cancellationToken);
        if (task?.WorkflowInstanceId is not Guid instanceId)
        {
            return WorkflowResult<bool>.Invalid("La tarea no tiene un flujo asociado.");
        }
        var instance = await _db.WorkflowInstances.AsNoTracking()
            .FirstOrDefaultAsync(i => i.Id == instanceId, cancellationToken);
        if (instance is null)
        {
            return WorkflowResult<bool>.NotFound("La instancia de flujo no existe.");
        }
        // El nodo debe pertenecer a la definicion de ESTA instancia (evita anotar nodos de otro flujo).
        var nodeOk = await _db.WorkflowNodes.AsNoTracking()
            .AnyAsync(n => n.Id == nodeId && n.DefinitionId == instance.DefinitionId, cancellationToken);
        if (!nodeOk)
        {
            return WorkflowResult<bool>.Invalid("El nodo no pertenece al flujo de la tarea.");
        }

        // Autor: nombre para mostrar (display_name del platform user) o el correo del tenant user.
        var authorName = await (
                from tu in _db.TenantUsers.AsNoTracking()
                where tu.Id == tenantUserId
                join pu in _db.PlatformUsers.AsNoTracking() on tu.PlatformUserId equals pu.Id into puj
                from pu in puj.DefaultIfEmpty()
                select pu != null && pu.DisplayName != null && pu.DisplayName != "" ? pu.DisplayName : tu.Email)
            .FirstOrDefaultAsync(cancellationToken);

        _db.WorkflowNodeNotes.Add(new WorkflowNodeNote
        {
            TenantId = instance.TenantId,
            InstanceId = instanceId,
            NodeId = nodeId,
            AuthorTenantUserId = tenantUserId,
            AuthorName = string.IsNullOrWhiteSpace(authorName) ? "Usuario" : authorName!,
            Text = body
        });
        await _db.SaveChangesAsync(cancellationToken);
        return WorkflowResult<bool>.Ok(true);
    }

    public async Task<WorkflowResult<WorkflowInstanceDto>> CompleteGatewayChoiceAsync(
        Guid stepId, Guid targetNodeId, Guid tenantUserId, string? note,
        CancellationToken cancellationToken = default)
    {
        var loaded = await LoadCurrentStepAsync(stepId, cancellationToken);
        if (loaded.Error is not null)
        {
            return WorkflowResult<WorkflowInstanceDto>.Invalid(loaded.Error.Error ?? "Paso no vigente.");
        }
        var (step, node) = loaded.Value;

        var authorized = step.AssignedToTenantUserId == tenantUserId
            || (step.AssignedToTenantUserId is null && await IsCandidateAsync(node, tenantUserId, cancellationToken));
        if (!authorized)
        {
            return WorkflowResult<WorkflowInstanceDto>.Invalid("Solo el encargado asignado (o su cargo) puede decidir en esta compuerta.");
        }

        // Formulario OBLIGATORIO (ADR-0077): en una compuerta atendida, no se puede ELEGIR la ruta (ni saltar
        // a otro nodo) hasta enviar el formulario requerido del nodo -- p.ej. confirmar que el cliente acepta.
        // ADR-0077 v2: el obligatorio puede configurarse POR SALIDA; se resuelve la clave (BpmnElementId) del nodo
        // destino elegido para que un form obligatorio solo en OTRAS salidas no bloquee esta.
        var chosenRouteBpmnId = (await _db.WorkflowNodes.AsNoTracking()
            .Where(n => n.Id == targetNodeId).Select(n => n.BpmnElementId).FirstOrDefaultAsync(cancellationToken))?.Trim();
        if (await FirstUnfilledRequiredFormAsync(step, node, cancellationToken, chosenRouteBpmnId) is { } missingForm)
        {
            return WorkflowResult<WorkflowInstanceDto>.Invalid(
                $"Esta compuerta requiere el formulario '{missingForm}'. Diligencialo antes de elegir la ruta (se envia solo al avanzar).");
        }

        return await _engine.ChooseGatewayRouteAsync(
            step.InstanceId, step.Id, targetNodeId, tenantUserId, note, cancellationToken: cancellationToken);
    }

    /// <summary>Nombre del PRIMER formulario OBLIGATORIO (ADR-0077) del nodo que aun NO se ha enviado en esta
    /// instancia, o null si todos estan enviados. "Enviado" = existe un FormFlowLink Completed para (instancia,
    /// nodo) de esa definicion, O una FormResponse Submitted anclada al numero de la tarea O a una VARIANTE
    /// "{numero}-{n}" (los generos/segundos formularios de la tarea, ADR-0078): antes se exigia el numero EXACTO,
    /// asi que enviar la variante "-1" dejaba el paso bloqueado. Devuelve el titulo (o el codigo) para nombrarlo.</summary>
    private async Task<string?> FirstUnfilledRequiredFormAsync(
        WorkflowStepHistory step, WorkflowNode node, CancellationToken cancellationToken,
        // ADR-0077 v2: en una compuerta, la clave de la salida ELEGIDA (BpmnElementId del nodo destino). Si viene,
        // un form obligatorio que tenga lista de salidas y NO incluya esta, se considera OPCIONAL (no bloquea).
        // Null (cierre de un paso Task) = sin filtro por salida: el obligatorio aplica como siempre.
        string? chosenRouteBpmnId = null)
    {
        var required = await _db.WorkflowNodeForms.AsNoTracking()
            .Where(f => f.NodeId == node.Id && f.IsRequired)
            .Join(_db.FormDefinitions.AsNoTracking(), f => f.DefinitionId, d => d.Id,
                (f, d) => new { d.Id, d.Title, d.Code, f.RequiredRoutesJson })
            .ToListAsync(cancellationToken);
        if (required.Count == 0) { return null; }

        // Filtro por salida (compuerta): deja fuera los obligatorios que NO aplican a la salida elegida.
        if (!string.IsNullOrWhiteSpace(chosenRouteBpmnId))
        {
            required = required.Where(x =>
            {
                var routes = ParseRequiredRouteKeys(x.RequiredRoutesJson);
                return routes.Count == 0 || routes.Contains(chosenRouteBpmnId!);
            }).ToList();
            if (required.Count == 0) { return null; }
        }

        var taskNumber = await _db.WorkflowInstances.AsNoTracking()
            .Where(i => i.Id == step.InstanceId && i.TaskItemId != null)
            .Join(_db.TaskItems.AsNoTracking(), i => i.TaskItemId, t => t.Id, (i, t) => t.Number)
            .FirstOrDefaultAsync(cancellationToken);
        var variantPrefix = taskNumber + "-";

        foreach (var def in required)
        {
            var linkDone = await (
                from l in _db.FormFlowLinks.AsNoTracking()
                where l.WorkflowInstanceId == step.InstanceId && l.WorkflowNodeId == node.Id
                    && l.Status == FormFlowLinkStatus.Completed
                join r in _db.FormResponses.AsNoTracking() on l.FormResponseId equals r.Id
                where r.DefinitionId == def.Id
                select l.Id).AnyAsync(cancellationToken);
            if (linkDone) { continue; }

            // "Listo" = enviado, O un BORRADOR CON DATOS anclado al numero base o a una variante "{numero}-{n}":
            // basta con que este DILIGENCIADO (no hace falta pulsar Enviar); al cerrar el paso se auto-envia. Se
            // evalua FormHasData en memoria (una tarea tiene pocas respuestas por definicion).
            var candidates = taskNumber == null
                ? new List<(FormResponseStatus Status, string? Data)>()
                : (await _db.FormResponses.AsNoTracking()
                    .Where(r => r.DefinitionId == def.Id && r.Reference != null
                        && (r.Reference == taskNumber || r.Reference.StartsWith(variantPrefix)))
                    .Select(r => new { r.Status, r.Data })
                    .ToListAsync(cancellationToken))
                    .Select(x => (x.Status, x.Data)).ToList();
            if (candidates.Any(c => c.Status == FormResponseStatus.Submitted || FormHasData(c.Data))) { continue; }

            return string.IsNullOrWhiteSpace(def.Title) ? def.Code : def.Title; // este obligatorio: ni enviado ni con datos
        }
        return null;
    }

    /// <summary>Claves de salida (BpmnElementId destino) donde un WorkflowNodeForm es obligatorio (ADR-0077 v2).
    /// Vacio = obligatorio en todas las salidas (compat. atras).</summary>
    private static IReadOnlyList<string> ParseRequiredRouteKeys(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) { return Array.Empty<string>(); }
        try
        {
            var list = System.Text.Json.JsonSerializer.Deserialize<List<string>>(json!);
            return list is null ? Array.Empty<string>()
                : list.Select(s => (s ?? string.Empty).Trim()).Where(s => s.Length > 0).ToList();
        }
        catch { return Array.Empty<string>(); }
    }

    // ---- Helpers ----

    private readonly record struct LoadedStep(
        (WorkflowStepHistory Step, WorkflowNode Node) Value, WorkflowResult<bool>? Error);

    /// <summary>Carga el paso vigente (current+Pending) y su nodo, ambos tenant-scoped.</summary>
    private async Task<LoadedStep> LoadCurrentStepAsync(Guid stepId, CancellationToken cancellationToken)
    {
        var step = await _db.WorkflowStepHistories.FirstOrDefaultAsync(s => s.Id == stepId, cancellationToken);
        if (step is null)
        {
            return new LoadedStep(default, WorkflowResult<bool>.NotFound("El paso no existe."));
        }
        if (!step.IsCurrent || step.Status != WorkflowStepStatus.Pending)
        {
            return new LoadedStep(default, WorkflowResult<bool>.Invalid("El paso ya no esta vigente."));
        }
        var node = await _db.WorkflowNodes.FirstOrDefaultAsync(n => n.Id == step.NodeId, cancellationToken);
        if (node is null)
        {
            return new LoadedStep(default, WorkflowResult<bool>.NotFound("El nodo del paso no existe."));
        }
        return new LoadedStep((step, node), null);
    }

    private async Task<bool> IsCandidateAsync(WorkflowNode node, Guid tenantUserId, CancellationToken cancellationToken)
    {
        var candidates = await _resolver.ResolveCandidatesAsync(node.Id, cancellationToken);
        return candidates.Contains(tenantUserId);
    }

    /// <summary>Clasifica una rama de compuerta: aprobado (verde) o rechazado (rojo). Prioriza el NOMBRE
    /// de la rama (lo que ve el usuario: "Aprobada"/"Rechazada") y solo cae a la condicion si el nombre no
    /// dice nada. Ojo: la condicion de "Rechazada" suele NEGAR "Approved" (contiene 'approv'), por eso NO
    /// se debe clasificar por la condicion cuando el nombre ya es claro (bug: rechazada salia verde).</summary>
    private static TaskFlowRouteKind ClassifyRoute(string? name, string? condition)
    {
        var n = (name ?? "").ToLowerInvariant();
        // Rechazo primero: si el nombre dice rechazo, es rojo aunque la condicion mencione "approved".
        if (n.Contains("rech") || n.Contains("reject") || n.Contains("deneg") || n.Contains("declin")) { return TaskFlowRouteKind.Reject; }
        if (n.Contains("aprob") || n.Contains("approv") || n.Contains("acept") || n.Contains("autoriz")) { return TaskFlowRouteKind.Approve; }
        // Fallback: solo si el nombre no clasifica, mirar la condicion (con el mismo orden rechazo-primero).
        var c = (condition ?? "").ToLowerInvariant();
        if (c.Contains("rech") || c.Contains("reject") || c.Contains("!=") || c.Contains("false")) { return TaskFlowRouteKind.Reject; }
        if (c.Contains("aprob") || c.Contains("approv") || c.Contains("==") || c.Contains("true")) { return TaskFlowRouteKind.Approve; }
        return TaskFlowRouteKind.Neutral;
    }
}
