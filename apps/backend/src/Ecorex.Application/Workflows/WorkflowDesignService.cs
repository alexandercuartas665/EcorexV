using System.Text.Json;
using Ecorex.Application.Common;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Ecorex.Application.Workflows;

/// <summary>
/// Implementacion del servicio de diseno de flujos (ADR-0022). Ver el contrato en
/// IWorkflowDesignService: grafo editable SOLO en borradores, BpmnXml regenerado en cada
/// mutacion (BpmnXmlWriter) y metricas del indice calculadas sobre instancias reales.
/// Sin SQL crudo; todo tenant-scoped por el filtro global.
/// </summary>
public sealed class WorkflowDesignService : IWorkflowDesignService
{
    /// <summary>Estados del indice del prototipo (badge de la tarjeta).</summary>
    public const string EstadoEnMarcha = "En marcha";
    public const string EstadoPausado = "Pausado";
    public const string EstadoBorrador = "Borrador";

    private readonly IApplicationDbContext _db;
    private readonly IWorkflowEngine _engine;
    private readonly ITaskAdvanceGate? _advanceGate;

    public WorkflowDesignService(IApplicationDbContext db, IWorkflowEngine engine, ITaskAdvanceGate? advanceGate = null)
    {
        _db = db;
        _engine = engine;
        _advanceGate = advanceGate;
    }

    // ---- Indice ----

    public async Task<FlowIndexDto> ListForIndexAsync(CancellationToken cancellationToken = default)
    {
        var definitions = await _db.WorkflowDefinitions.AsNoTracking()
            .Where(d => !d.IsArchived)
            .ToListAsync(cancellationToken);

        var definitionIds = definitions.Select(d => d.Id).ToList();
        var nodeCounts = await _db.WorkflowNodes.AsNoTracking()
            .Where(n => definitionIds.Contains(n.DefinitionId))
            .GroupBy(n => n.DefinitionId)
            .Select(g => new { DefinitionId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.DefinitionId, x => x.Count, cancellationToken);

        // Instancias del tenant sobre esas definiciones: el grafo de metricas es pequeno
        // (conteos por definicion) y se agrega en memoria por ProcessCode.
        var instances = await _db.WorkflowInstances.AsNoTracking()
            .Where(i => definitionIds.Contains(i.DefinitionId))
            .Select(i => new { i.DefinitionId, i.Status, i.StartedAt })
            .ToListAsync(cancellationToken);

        // Ejecuciones (mes) = instancias INICIADAS en el mes calendario UTC en curso.
        // Deuda documentada: usar la zona horaria del tenant cuando exista en el modelo.
        var now = DateTimeOffset.UtcNow;
        var monthStart = new DateTimeOffset(now.Year, now.Month, 1, 0, 0, 0, TimeSpan.Zero);

        var byProcess = definitions
            .GroupBy(d => d.ProcessCode, StringComparer.Ordinal)
            .Select(group =>
            {
                // Cabeza de la tarjeta: la version publicada; si no hay, la mas reciente.
                var head = group.FirstOrDefault(d => d.IsPublished)
                    ?? group.OrderByDescending(d => d.Version).First();
                var versionIds = group.Select(d => d.Id).ToHashSet();
                var processInstances = instances.Where(i => versionIds.Contains(i.DefinitionId)).ToList();

                var running = processInstances.Count(i => i.Status == WorkflowInstanceStatus.Running);
                var month = processInstances.Count(i => i.StartedAt >= monthStart);
                // Exito = Completed / (Completed + Stuck + Cancelled), en % redondeado.
                // Las Running no cuentan (aun no terminan); sin terminadas el exito es 0.
                var completed = processInstances.Count(i => i.Status == WorkflowInstanceStatus.Completed);
                var finished = processInstances.Count(i => i.Status is WorkflowInstanceStatus.Completed
                    or WorkflowInstanceStatus.Stuck or WorkflowInstanceStatus.Cancelled);
                var success = finished == 0 ? 0 : (int)Math.Round(completed * 100.0 / finished);

                return new FlowCardDto(
                    head.Id, head.ProcessCode, head.Version, head.Name, head.Category,
                    EstadoOf(head), nodeCounts.GetValueOrDefault(head.Id), running, month, success);
            })
            .OrderBy(c => c.ProcessCode, StringComparer.Ordinal)
            .ToList();

        var kpis = new FlowIndexKpisDto(
            Flows: byProcess.Count,
            RunningFlows: byProcess.Count(c => c.Estado == EstadoEnMarcha),
            ActiveInstances: instances.Count(i => i.Status == WorkflowInstanceStatus.Running),
            MonthExecutions: instances.Count(i => i.StartedAt >= monthStart));
        return new FlowIndexDto(kpis, byProcess);
    }

    public async Task<FlowCanvasDto?> GetCanvasAsync(Guid definitionId, CancellationToken cancellationToken = default)
    {
        var definition = await _db.WorkflowDefinitions.AsNoTracking()
            .FirstOrDefaultAsync(d => d.Id == definitionId, cancellationToken);
        return definition is null ? null : await BuildCanvasAsync(definition, cancellationToken);
    }

    public async Task<Guid?> GetFlowDefinitionForFormAsync(Guid formDefinitionId, CancellationToken cancellationToken = default)
    {
        // La subcategoria de actividad que usa este formulario apunta al flujo que lo ejecuta.
        return await _db.ActividadSubcategorias.AsNoTracking()
            .Where(s => s.FormDefinitionId == formDefinitionId && s.WorkflowDefinitionId != null)
            .OrderByDescending(s => s.CreatedAt)
            .Select(s => s.WorkflowDefinitionId)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<string?> GetBpmnXmlAsync(Guid definitionId, CancellationToken cancellationToken = default)
    {
        return await _db.WorkflowDefinitions.AsNoTracking()
            .Where(d => d.Id == definitionId)
            .Select(d => d.BpmnXml)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<WorkflowResult<FlowCanvasDto>> CreateDraftAsync(string name, string? category, CancellationToken cancellationToken = default)
    {
        var trimmed = (name ?? "").Trim();
        if (trimmed.Length is 0 or > 150)
        {
            return WorkflowResult<FlowCanvasDto>.Invalid("El nombre es obligatorio (maximo 150 caracteres).");
        }

        // Codigo FLW-### siguiente (consecutivo simple sobre los codigos existentes).
        var codes = await _db.WorkflowDefinitions.AsNoTracking()
            .Where(d => d.ProcessCode.StartsWith("FLW-"))
            .Select(d => d.ProcessCode)
            .ToListAsync(cancellationToken);
        var next = 1;
        foreach (var code in codes)
        {
            var tail = code.Split('-')[^1];
            if (int.TryParse(tail, out var n) && n >= next)
            {
                next = n + 1;
            }
        }
        var processCode = $"FLW-{next:000}";

        // Borrador minimo del prototipo: Inicio -> Fin, ya valido para el motor.
        var (evW, evH) = BpmnXmlWriter.DefaultSize(WorkflowNodeType.StartEvent);
        var nodes = new List<BpmnWriterNode>
        {
            new("Start_1", "Inicio", WorkflowNodeType.StartEvent, 80, 150, evW, evH),
            new("End_1", "Fin", WorkflowNodeType.EndEvent, 440, 150, evW, evH)
        };
        var edges = new List<BpmnWriterEdge> { new("Flow_1", "Start_1", "End_1", null, null) };
        var xml = BpmnXmlWriter.Write(processCode, nodes, edges);

        await using var transaction = await BeginTransactionIfNoneAsync(cancellationToken);
        var imported = await _engine.ImportBpmnAsync(new ImportBpmnRequest(processCode, trimmed, xml), cancellationToken);
        if (!imported.IsOk || imported.Value is null)
        {
            return WorkflowResult<FlowCanvasDto>.Invalid(imported.Error ?? "No se pudo crear el flujo.");
        }
        if (!string.IsNullOrWhiteSpace(category))
        {
            var created = await _db.WorkflowDefinitions
                .FirstAsync(d => d.Id == imported.Value.Id, cancellationToken);
            created.Category = category.Trim();
            await _db.SaveChangesAsync(cancellationToken);
        }
        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        var canvas = await GetCanvasAsync(imported.Value.Id, cancellationToken);
        return WorkflowResult<FlowCanvasDto>.Ok(canvas!);
    }

    public async Task<WorkflowResult<FlowCanvasDto>> EnsureDraftAsync(Guid definitionId, CancellationToken cancellationToken = default)
    {
        var definition = await _db.WorkflowDefinitions.AsNoTracking()
            .FirstOrDefaultAsync(d => d.Id == definitionId, cancellationToken);
        if (definition is null)
        {
            return WorkflowResult<FlowCanvasDto>.NotFound("Definicion de flujo no encontrada.");
        }
        if (definition.IsArchived)
        {
            return WorkflowResult<FlowCanvasDto>.Invalid("La definicion esta archivada.");
        }
        if (!definition.IsPublished)
        {
            return WorkflowResult<FlowCanvasDto>.Ok((await BuildCanvasAsync(definition, cancellationToken))!);
        }

        // Ya existe un borrador posterior del mismo proceso? Se reutiliza (no se crean
        // versiones nuevas en cada click).
        var existingDraft = await _db.WorkflowDefinitions.AsNoTracking()
            .Where(d => d.ProcessCode == definition.ProcessCode && !d.IsPublished && !d.IsArchived
                && d.Version > definition.Version)
            .OrderByDescending(d => d.Version)
            .FirstOrDefaultAsync(cancellationToken);
        if (existingDraft is not null)
        {
            return WorkflowResult<FlowCanvasDto>.Ok((await BuildCanvasAsync(existingDraft, cancellationToken))!);
        }

        // Version borrador nueva por el camino del motor (max+1, NO publicada).
        var sourceNodes = await _db.WorkflowNodes.AsNoTracking()
            .Where(n => n.DefinitionId == definition.Id).OrderBy(n => n.StepNumber)
            .ToListAsync(cancellationToken);
        var sourceEdges = await _db.WorkflowEdges.AsNoTracking()
            .Where(e => e.DefinitionId == definition.Id).OrderBy(e => e.CreatedAt)
            .ToListAsync(cancellationToken);
        // Se REUTILIZA el XML verbatim de la definicion origen (mismo ProcessCode) para CONSERVAR el
        // layout completo: waypoints/curvas de las flechas y bounds. Antes se regeneraba desde las tablas
        // (WriteXml), que NO guardan waypoints, y al publicar->editar las flechas se enderezaban. Si por
        // algun motivo no hay XML guardado, se cae a la regeneracion desde tablas.
        var xml = string.IsNullOrWhiteSpace(definition.BpmnXml)
            ? WriteXml(definition.ProcessCode, sourceNodes, sourceEdges)
            : definition.BpmnXml;

        await using var transaction = await BeginTransactionIfNoneAsync(cancellationToken);
        var imported = await _engine.ImportBpmnAsync(
            new ImportBpmnRequest(definition.ProcessCode, definition.Name, xml, definition.Description), cancellationToken);
        if (!imported.IsOk || imported.Value is null)
        {
            return WorkflowResult<FlowCanvasDto>.Invalid(imported.Error ?? "No se pudo crear la version borrador.");
        }

        // Copiar lo que NO viaja en el XML: categoria, reinicios, AllowsAssignment y
        // vinculos de formulario/reglas, mapeando por BpmnElementId.
        var draft = await _db.WorkflowDefinitions.FirstAsync(d => d.Id == imported.Value.Id, cancellationToken);
        draft.Category = definition.Category;
        draft.AllowTaskReassignment = definition.AllowTaskReassignment;
        draft.ReopenFormsOnRestart = definition.ReopenFormsOnRestart;

        var draftNodes = await _db.WorkflowNodes
            .Where(n => n.DefinitionId == draft.Id).ToListAsync(cancellationToken);
        var draftByElement = draftNodes.ToDictionary(n => n.BpmnElementId, StringComparer.Ordinal);
        var sourceById = sourceNodes.ToDictionary(n => n.Id);
        // Mapa nodo VIEJO -> nodo NUEVO (por BpmnElementId, que si sobrevive al clonado). Lo usan los enlaces
        // de decision del NotifyJson, cuyo targetNodeId apunta a OTRO nodo: sin re-mapear, el borrador guardaba
        // un id de la version anterior y el desplegable "salida a la que resuelve" aparecia VACIO.
        var oldToNewNodeId = new Dictionary<Guid, Guid>();
        foreach (var sn in sourceNodes)
        {
            if (draftByElement.TryGetValue(sn.BpmnElementId, out var dn)) { oldToNewNodeId[sn.Id] = dn.Id; }
        }
        foreach (var sourceNode in sourceNodes)
        {
            if (!draftByElement.TryGetValue(sourceNode.BpmnElementId, out var draftNode))
            {
                continue;
            }
            draftNode.AllowsAssignment = sourceNode.AllowsAssignment;
            // Apariencia y destino tablero/estado NO viajan en el XML BPMN: se copian al derivar el
            // borrador para que color/nota y tablero/columna SOBREVIVAN a publicar -> editar (antes se
            // perdian y el color "parpadeaba" tras guardar).
            draftNode.Color = sourceNode.Color;
            draftNode.Note = sourceNode.Note;
            draftNode.TargetBoardId = sourceNode.TargetBoardId;
            draftNode.TargetColumnId = sourceNode.TargetColumnId;
            draftNode.CloseReason = sourceNode.CloseReason;
            draftNode.JumpToDefinitionId = sourceNode.JumpToDefinitionId;
            draftNode.AssigneeSource = sourceNode.AssigneeSource;
            draftNode.AssigneeFormFieldCode = sourceNode.AssigneeFormFieldCode;
            // Reglas de notificacion (ADR-0100) y plazos/SLA del paso: son metadatos del nodo que TAMPOCO
            // viajan en el XML BPMN. Sin esto, editar un flujo publicado creaba un borrador que PERDIA la
            // notificacion configurada (y los plazos): el usuario la configuraba, publicaba, volvia a editar
            // y "ya no estaba". Se copian igual que color/nota/tablero.
            // Re-mapea el targetNodeId de los enlaces de decision a los nodos de ESTA version (antes se copiaba
            // el id de la version anterior -> la salida de la compuerta se "perdia" al re-editar/publicar).
            draftNode.NotifyJson = RemapDecisionTargets(sourceNode.NotifyJson, oldToNewNodeId);
            draftNode.SlaJson = sourceNode.SlaJson;
            draftNode.StartDelayJson = sourceNode.StartDelayJson; // Plazos v2 (ADR-0119): metadato, no viaja en el XML.
            draftNode.AgentFollowUpJson = sourceNode.AgentFollowUpJson; // Cadencia de seguimiento: metadato, no viaja en el XML.
            draftNode.AgentMaxAsks = sourceNode.AgentMaxAsks; // Tope de preguntas configurable: metadato, no viaja en el XML.
            draftNode.AgentRouteHandoffJson = sourceNode.AgentRouteHandoffJson; // Traspaso por salida a SARA: metadato, no viaja en el XML.
            draftNode.RuntimeLayoutDx = sourceNode.RuntimeLayoutDx; // Layout del runtime (ADR-0051 v2): se conserva al publicar.
            draftNode.RuntimeLayoutDy = sourceNode.RuntimeLayoutDy;
            if (sourceNode.RestartNodeId is Guid restartId
                && sourceById.TryGetValue(restartId, out var restartSource)
                && draftByElement.TryGetValue(restartSource.BpmnElementId, out var restartDraft))
            {
                draftNode.RestartNodeId = restartDraft.Id;
            }
        }

        var sourceNodeIds = sourceNodes.Select(n => n.Id).ToList();
        var sourceForms = await _db.WorkflowNodeForms
            .AsNoTracking().Where(f => sourceNodeIds.Contains(f.NodeId)).ToListAsync(cancellationToken);
        foreach (var form in sourceForms)
        {
            if (draftByElement.TryGetValue(sourceById[form.NodeId].BpmnElementId, out var draftNode))
            {
                _db.WorkflowNodeForms.Add(new WorkflowNodeForm
                {
                    TenantId = draft.TenantId,
                    NodeId = draftNode.Id,
                    DefinitionId = form.DefinitionId,
                    SortOrder = form.SortOrder,
                    IsRequired = form.IsRequired,
                    // Sin esto, al editar un flujo publicado el "cargar al llegar" (AutoCreateOnArrival, que
                    // por defecto es true) se reseteaba a true en TODOS los formularios de nodo: si el usuario
                    // lo habia puesto en false, se perdia al derivar el borrador. Se copia como IsRequired.
                    AutoCreateOnArrival = form.AutoCreateOnArrival,
                    // Obligatorio por salida (las claves son BpmnElementId del destino, estables entre versiones).
                    RequiredRoutesJson = form.RequiredRoutesJson
                });
            }
        }
        var sourceRules = await _db.WorkflowNodeRules
            .AsNoTracking().Where(r => sourceNodeIds.Contains(r.WorkflowNodeId)).ToListAsync(cancellationToken);
        foreach (var rule in sourceRules)
        {
            if (draftByElement.TryGetValue(sourceById[rule.WorkflowNodeId].BpmnElementId, out var draftNode))
            {
                _db.WorkflowNodeRules.Add(new WorkflowNodeRule
                {
                    TenantId = draft.TenantId,
                    WorkflowNodeId = draftNode.Id,
                    RuleId = rule.RuleId,
                    SortOrder = rule.SortOrder,
                    IsAutonomous = rule.IsAutonomous
                });
            }
        }

        // Asignaciones de CARGO/DEPENDENCIA por nodo (WorkflowNodePolicy): tampoco viajan en el XML. Sin
        // esto, al editar+publicar un flujo los usuarios asignados "se borraban solos" (quedaban en la
        // version vieja). Se copian mapeando por BpmnElementId, como formularios y reglas.
        var sourcePolicies = await _db.WorkflowNodePolicies
            .AsNoTracking().Where(p => sourceNodeIds.Contains(p.WorkflowNodeId)).ToListAsync(cancellationToken);
        foreach (var policy in sourcePolicies)
        {
            if (draftByElement.TryGetValue(sourceById[policy.WorkflowNodeId].BpmnElementId, out var draftNode))
            {
                _db.WorkflowNodePolicies.Add(new WorkflowNodePolicy
                {
                    TenantId = draft.TenantId,
                    WorkflowNodeId = draftNode.Id,
                    OrgUnitId = policy.OrgUnitId,
                    SortOrder = policy.SortOrder
                });
            }
        }

        // Agentes por nodo (WorkflowNodeAgent): mismo criterio, para no perder los pasos automaticos.
        var sourceAgents = await _db.WorkflowNodeAgents
            .AsNoTracking().Where(a => sourceNodeIds.Contains(a.NodeId)).ToListAsync(cancellationToken);
        foreach (var agent in sourceAgents)
        {
            if (draftByElement.TryGetValue(sourceById[agent.NodeId].BpmnElementId, out var draftNode))
            {
                _db.WorkflowNodeAgents.Add(new WorkflowNodeAgent
                {
                    TenantId = draft.TenantId,
                    NodeId = draftNode.Id,
                    AiAgentId = agent.AiAgentId,
                    Autonomy = agent.Autonomy,
                    // Config COMPLETA del agente del nodo: recursos (Colmena/voz/WhatsApp), instrucciones por paso
                    // y politica de fallo. Antes solo se copiaban AiAgentId+Autonomy, asi que editar un flujo
                    // publicado PERDIA el ExtraPrompt, la linea/plantilla de WhatsApp, el ColmenaClientId, etc.
                    // (los FK apuntan a entidades del tenant, no al nodo, por eso se copian tal cual).
                    ColmenaClientId = agent.ColmenaClientId,
                    ColmenaSessionKey = agent.ColmenaSessionKey,
                    VoiceAiAgentId = agent.VoiceAiAgentId,
                    WhatsAppLineId = agent.WhatsAppLineId,
                    WhatsAppTemplateName = agent.WhatsAppTemplateName,
                    WhatsAppTemplateLang = agent.WhatsAppTemplateLang,
                    ColdWindowMinutes = agent.ColdWindowMinutes,
                    WhatsAppTemplateVarsJson = agent.WhatsAppTemplateVarsJson,
                    WhatsAppTemplateHeaderMediaUrl = agent.WhatsAppTemplateHeaderMediaUrl,
                    ExtraPrompt = agent.ExtraPrompt,
                    CanSendEmail = agent.CanSendEmail,
                    OnFailure = agent.OnFailure,
                    FailureRetries = agent.FailureRetries,
                    FailureRoute = agent.FailureRoute
                });
            }
        }

        await _db.SaveChangesAsync(cancellationToken);
        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }
        return WorkflowResult<FlowCanvasDto>.Ok((await GetCanvasAsync(draft.Id, cancellationToken))!);
    }

    // Re-mapea el targetNodeId de los enlaces de decision del NotifyJson a los nodos de la version nueva
    // (<paramref name="oldToNew"/> = nodo viejo -> nodo nuevo, por BpmnElementId). Si un target ya no existe
    // en el mapa (nodo eliminado), se deja tal cual (el desplegable lo mostrara vacio, como antes del fix).
    private static string? RemapDecisionTargets(string? notifyJson, IReadOnlyDictionary<Guid, Guid> oldToNew)
    {
        if (string.IsNullOrWhiteSpace(notifyJson)) { return notifyJson; }
        var cfg = NodeNotifyConfig.Parse(notifyJson);
        if (cfg.IsEmpty) { return notifyJson; }
        var changed = false;
        var reglas = cfg.Reglas!.Select(r =>
        {
            if (r.EnlacesDecision is not { Count: > 0 }) { return r; }
            var links = r.EnlacesDecision.Select(d =>
            {
                if (oldToNew.TryGetValue(d.TargetNodeId, out var nid) && nid != d.TargetNodeId)
                {
                    changed = true;
                    return d with { TargetNodeId = nid };
                }
                return d;
            }).ToList();
            return r with { EnlacesDecision = links };
        }).ToList();
        return changed ? new NodeNotifyConfig(reglas).Serialize() : notifyJson;
    }

    // ---- Guardado desde bpmn-js (ADR-0034) ----

    public async Task<WorkflowResult<FlowCanvasDto>> SaveBpmnAsync(
        Guid definitionId, string bpmnXml, CancellationToken cancellationToken = default)
    {
        // Editar publicadas es imposible: primero se deriva/reusa el borrador (EnsureDraft).
        var ensured = await EnsureDraftAsync(definitionId, cancellationToken);
        if (!ensured.IsOk || ensured.Value is null)
        {
            return ensured;
        }
        var draftId = ensured.Value.DefinitionId;

        var parsed = BpmnProcessParser.Parse(bpmnXml);
        if (!parsed.IsValid)
        {
            return WorkflowResult<FlowCanvasDto>.Invalid(
                "XML BPMN invalido: " + string.Join(" | ", parsed.Errors));
        }

        var definition = await _db.WorkflowDefinitions.FirstOrDefaultAsync(d => d.Id == draftId, cancellationToken);
        if (definition is null)
        {
            return WorkflowResult<FlowCanvasDto>.NotFound("Definicion de flujo no encontrada.");
        }
        if (definition.IsPublished || definition.IsArchived)
        {
            return WorkflowResult<FlowCanvasDto>.Invalid("El grafo publicado/archivado no se edita.");
        }

        await using var transaction = await BeginTransactionIfNoneAsync(cancellationToken);

        var existingNodes = await _db.WorkflowNodes
            .Where(n => n.DefinitionId == draftId).ToListAsync(cancellationToken);
        var existingByElement = existingNodes.ToDictionary(n => n.BpmnElementId, StringComparer.Ordinal);
        var parsedByElement = parsed.Nodes.ToDictionary(n => n.BpmnElementId, StringComparer.Ordinal);

        // Nodos que ya no estan en el XML: se eliminan con sus aristas, vinculos y
        // referencias de reinicio (equivalente a EliminarNodos del legacy).
        var removedNodes = existingNodes.Where(n => !parsedByElement.ContainsKey(n.BpmnElementId)).ToList();
        if (removedNodes.Count > 0)
        {
            var removedIds = removedNodes.Select(n => n.Id).ToHashSet();
            var removedForms = await _db.WorkflowNodeForms
                .Where(f => removedIds.Contains(f.NodeId)).ToListAsync(cancellationToken);
            _db.WorkflowNodeForms.RemoveRange(removedForms);
            var removedRules = await _db.WorkflowNodeRules
                .Where(r => removedIds.Contains(r.WorkflowNodeId)).ToListAsync(cancellationToken);
            _db.WorkflowNodeRules.RemoveRange(removedRules);
            foreach (var reference in existingNodes.Where(n => n.RestartNodeId is Guid rid && removedIds.Contains(rid)))
            {
                reference.RestartNodeId = null;
            }
        }

        // Alta/actualizacion de nodos por BpmnElementId (conserva config y vinculos).
        var nodeByElement = new Dictionary<string, WorkflowNode>(StringComparer.Ordinal);
        foreach (var parsedNode in parsed.Nodes)
        {
            var (dw, dh) = BpmnXmlWriter.DefaultSize(parsedNode.NodeType);
            if (existingByElement.TryGetValue(parsedNode.BpmnElementId, out var node))
            {
                node.Name = parsedNode.Name;
                node.NodeType = parsedNode.NodeType;
                node.StepNumber = parsedNode.StepNumber;
                node.X = parsedNode.X ?? node.X;
                node.Y = parsedNode.Y ?? node.Y;
                node.W = parsedNode.W ?? node.W ?? dw;
                node.H = parsedNode.H ?? node.H ?? dh;
            }
            else
            {
                node = new WorkflowNode
                {
                    TenantId = definition.TenantId,
                    DefinitionId = draftId,
                    BpmnElementId = parsedNode.BpmnElementId,
                    Name = parsedNode.Name,
                    NodeType = parsedNode.NodeType,
                    StepNumber = parsedNode.StepNumber,
                    AllowsAssignment = parsedNode.NodeType == WorkflowNodeType.Task,
                    X = parsedNode.X ?? 0,
                    Y = parsedNode.Y ?? 0,
                    W = parsedNode.W ?? dw,
                    H = parsedNode.H ?? dh
                };
                _db.WorkflowNodes.Add(node);
            }
            nodeByElement[parsedNode.BpmnElementId] = node;
        }
        _db.WorkflowNodes.RemoveRange(removedNodes);

        // Aristas: se reemplazan por completo (mucho mas simple que diffear y con el mismo
        // efecto neto; las condiciones se conservan re-aplicando desde el XML).
        var existingEdges = await _db.WorkflowEdges
            .Where(e => e.DefinitionId == draftId).ToListAsync(cancellationToken);
        _db.WorkflowEdges.RemoveRange(existingEdges);
        // SaveChanges intermedio: materializa las bajas antes de insertar las aristas nuevas
        // (evita choques del indice unico BpmnElementId en la misma definicion).
        await _db.SaveChangesAsync(cancellationToken);

        foreach (var parsedEdge in parsed.Edges)
        {
            if (!nodeByElement.TryGetValue(parsedEdge.SourceRef, out var source)
                || !nodeByElement.TryGetValue(parsedEdge.TargetRef, out var target))
            {
                continue;
            }
            _db.WorkflowEdges.Add(new WorkflowEdge
            {
                TenantId = definition.TenantId,
                DefinitionId = draftId,
                SourceNodeId = source.Id,
                TargetNodeId = target.Id,
                BpmnElementId = parsedEdge.BpmnElementId,
                Name = parsedEdge.Name,
                ConditionExpression = parsedEdge.ConditionExpression
            });
        }

        // El XML se guarda TAL CUAL lo produjo bpmn-js (portabilidad bpmn.io, ADR-0014):
        // el editor ya es la fuente del layout, no se regenera con BpmnXmlWriter.
        definition.BpmnXml = bpmnXml;
        await _db.SaveChangesAsync(cancellationToken);
        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }
        return WorkflowResult<FlowCanvasDto>.Ok((await GetCanvasAsync(draftId, cancellationToken))!);
    }

    // ---- Mutaciones del grafo (solo borradores) ----

    public async Task<WorkflowResult<FlowCanvasNodeDto>> AddNodeAsync(
        Guid definitionId, WorkflowNodeType nodeType, int x, int y, CancellationToken cancellationToken = default)
    {
        var guarded = await LoadDraftAsync(definitionId, cancellationToken);
        if (guarded.Error is not null)
        {
            return Fail<FlowCanvasNodeDto>(guarded.Error);
        }
        var definition = guarded.Definition!;

        var nodes = await _db.WorkflowNodes
            .Where(n => n.DefinitionId == definition.Id).ToListAsync(cancellationToken);
        if (nodeType == WorkflowNodeType.StartEvent && nodes.Any(n => n.NodeType == WorkflowNodeType.StartEvent))
        {
            return WorkflowResult<FlowCanvasNodeDto>.Invalid(
                "El flujo ya tiene un startEvent (el estandar del motor exige exactamente uno).");
        }

        var usedIds = nodes.Select(n => n.BpmnElementId).ToHashSet(StringComparer.Ordinal);
        var elementId = NewElementId(nodeType, usedIds);
        var (w, h) = BpmnXmlWriter.DefaultSize(nodeType);
        var node = new WorkflowNode
        {
            TenantId = definition.TenantId,
            DefinitionId = definition.Id,
            BpmnElementId = elementId,
            Name = DefaultLabel(nodeType),
            NodeType = nodeType,
            StepNumber = (nodes.Max(n => (int?)n.StepNumber) ?? 0) + 1,
            AllowsAssignment = nodeType == WorkflowNodeType.Task,
            X = Math.Max(0, x),
            Y = Math.Max(0, y),
            W = w,
            H = h
        };
        _db.WorkflowNodes.Add(node);

        await using var transaction = await BeginTransactionIfNoneAsync(cancellationToken);
        await RegenerateXmlAsync(definition, cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);
        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }
        return WorkflowResult<FlowCanvasNodeDto>.Ok(new FlowCanvasNodeDto(
            node.Id, node.BpmnElementId, node.Name, node.NodeType, node.X, node.Y, w, h,
            node.AllowsAssignment, null, null, null, null, []));
    }

    public async Task<WorkflowResult<bool>> MoveNodeAsync(Guid nodeId, int x, int y, CancellationToken cancellationToken = default)
        => await MutateNodeAsync(nodeId, node =>
        {
            node.X = Math.Max(0, x);
            node.Y = Math.Max(0, y);
            return null;
        }, cancellationToken);

    public async Task<WorkflowResult<bool>> RenameNodeAsync(Guid nodeId, string? name, CancellationToken cancellationToken = default)
        => await MutateNodeAsync(nodeId, node =>
        {
            var trimmed = (name ?? "").Trim();
            if (trimmed.Length > 300)
            {
                return "El nombre del nodo supera los 300 caracteres.";
            }
            node.Name = trimmed.Length == 0 ? null : trimmed;
            return null;
        }, cancellationToken);

    public async Task<WorkflowResult<FlowCanvasEdgeDto>> ConnectAsync(
        Guid sourceNodeId, Guid targetNodeId, CancellationToken cancellationToken = default)
    {
        if (sourceNodeId == targetNodeId)
        {
            return WorkflowResult<FlowCanvasEdgeDto>.Invalid("Un nodo no se puede conectar consigo mismo.");
        }
        var source = await _db.WorkflowNodes.FirstOrDefaultAsync(n => n.Id == sourceNodeId, cancellationToken);
        var target = await _db.WorkflowNodes.FirstOrDefaultAsync(n => n.Id == targetNodeId, cancellationToken);
        if (source is null || target is null)
        {
            return WorkflowResult<FlowCanvasEdgeDto>.NotFound("Nodo de flujo no encontrado.");
        }
        if (source.DefinitionId != target.DefinitionId)
        {
            return WorkflowResult<FlowCanvasEdgeDto>.Invalid("Los nodos pertenecen a definiciones distintas.");
        }
        var guarded = await LoadDraftAsync(source.DefinitionId, cancellationToken);
        if (guarded.Error is not null)
        {
            return Fail<FlowCanvasEdgeDto>(guarded.Error);
        }
        var definition = guarded.Definition!;
        var duplicated = await _db.WorkflowEdges.AnyAsync(
            e => e.SourceNodeId == sourceNodeId && e.TargetNodeId == targetNodeId, cancellationToken);
        if (duplicated)
        {
            return WorkflowResult<FlowCanvasEdgeDto>.Invalid("Ya existe una conexion entre esos nodos.");
        }

        var usedIds = await _db.WorkflowEdges
            .Where(e => e.DefinitionId == definition.Id && e.BpmnElementId != null)
            .Select(e => e.BpmnElementId!).ToListAsync(cancellationToken);
        var edge = new WorkflowEdge
        {
            TenantId = definition.TenantId,
            DefinitionId = definition.Id,
            SourceNodeId = sourceNodeId,
            TargetNodeId = targetNodeId,
            BpmnElementId = NewFlowId(usedIds.ToHashSet(StringComparer.Ordinal))
        };
        _db.WorkflowEdges.Add(edge);

        await using var transaction = await BeginTransactionIfNoneAsync(cancellationToken);
        await RegenerateXmlAsync(definition, cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);
        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }
        return WorkflowResult<FlowCanvasEdgeDto>.Ok(new FlowCanvasEdgeDto(
            edge.Id, edge.SourceNodeId, edge.TargetNodeId, edge.BpmnElementId, null, null));
    }

    public async Task<WorkflowResult<bool>> DeleteDefinitionAsync(Guid definitionId, CancellationToken cancellationToken = default)
    {
        var def = await _db.WorkflowDefinitions.FirstOrDefaultAsync(d => d.Id == definitionId, cancellationToken);
        if (def is null) { return WorkflowResult<bool>.NotFound("El flujo no existe."); }

        // Un "flujo" son TODAS las versiones del mismo ProcessCode; se archivan juntas.
        var versions = await _db.WorkflowDefinitions
            .Where(d => d.ProcessCode == def.ProcessCode)
            .ToListAsync(cancellationToken);
        var versionIds = versions.Select(d => d.Id).ToList();

        // Guarda: no se elimina si hay instancias EN MARCHA (podrian quedar huerfanas a medio proceso).
        var running = await _db.WorkflowInstances
            .CountAsync(i => versionIds.Contains(i.DefinitionId) && i.Status == WorkflowInstanceStatus.Running, cancellationToken);
        if (running > 0)
        {
            return WorkflowResult<bool>.Invalid(
                $"No se puede eliminar: el flujo tiene {running} instancia(s) en marcha. Deten o cancela esas instancias primero.");
        }

        // Soft-delete: archiva todas las versiones (salen del indice) y las despublica.
        foreach (var d in versions) { d.IsArchived = true; d.IsPublished = false; }
        await _db.SaveChangesAsync(cancellationToken);
        return WorkflowResult<bool>.Ok(true);
    }

    public async Task<WorkflowResult<IReadOnlyList<FlowRunningInstanceDto>>> ListRunningInstancesAsync(
        Guid definitionId, CancellationToken cancellationToken = default)
    {
        var def = await _db.WorkflowDefinitions.AsNoTracking()
            .FirstOrDefaultAsync(d => d.Id == definitionId, cancellationToken);
        if (def is null) { return WorkflowResult<IReadOnlyList<FlowRunningInstanceDto>>.NotFound("El flujo no existe."); }

        // El "flujo" son TODAS las versiones del mismo ProcessCode (igual que el guard de borrado).
        var versionById = await _db.WorkflowDefinitions.AsNoTracking()
            .Where(d => d.ProcessCode == def.ProcessCode)
            .Select(d => new { d.Id, d.Version })
            .ToDictionaryAsync(x => x.Id, x => x.Version, cancellationToken);
        var versionIds = versionById.Keys.ToList();

        // Instancias en marcha + la tarea que las ejecuta (si la hay). LEFT JOIN: una instancia podria no
        // tener tarea. Filtro global de tenant aplica en ambos lados.
        var rows = await (
            from i in _db.WorkflowInstances.AsNoTracking()
            where versionIds.Contains(i.DefinitionId) && i.Status == WorkflowInstanceStatus.Running
            join t in _db.TaskItems.AsNoTracking() on i.Id equals t.WorkflowInstanceId into tj
            from t in tj.DefaultIfEmpty()
            orderby i.StartedAt
            select new { i.Id, i.DefinitionId, i.StartedAt, TaskId = (Guid?)t.Id, t.Number, t.Title })
            .ToListAsync(cancellationToken);

        var list = rows.Select(r => new FlowRunningInstanceDto(
            r.Id, versionById.TryGetValue(r.DefinitionId, out var v) ? v : 0,
            r.TaskId, r.Number, r.Title, r.StartedAt)).ToList();
        return WorkflowResult<IReadOnlyList<FlowRunningInstanceDto>>.Ok(list);
    }

    public async Task<WorkflowResult<bool>> CancelInstanceAsync(Guid instanceId, Guid? actorUserId, CancellationToken cancellationToken = default)
    {
        var instance = await _db.WorkflowInstances.FirstOrDefaultAsync(i => i.Id == instanceId, cancellationToken);
        if (instance is null) { return WorkflowResult<bool>.NotFound("La instancia no existe."); }
        if (instance.Status != WorkflowInstanceStatus.Running)
        {
            // Ya no esta en marcha: idempotente, nada que hacer.
            return WorkflowResult<bool>.Ok(true);
        }
        if (_advanceGate is { HasGuards: true } && instance.TaskItemId is Guid guardedTaskId)
        {
            var actor = actorUserId is null ? null : await _db.TenantUsers.AsNoTracking()
                .Where(u => u.PlatformUserId == actorUserId).Select(u => (Guid?)u.Id).FirstOrDefaultAsync(cancellationToken);
            var verdict = await _advanceGate.CheckAsync(new TaskAdvanceRequest(
                instance.TenantId, guardedTaskId, TaskAdvanceKind.CancelFlow, instance.Id, ActorTenantUserId: actor), cancellationToken);
            if (verdict.Outcome != TaskAdvanceOutcome.Allow) { return WorkflowResult<bool>.Invalid(verdict.Message!); }
        }
        instance.Status = WorkflowInstanceStatus.Cancelled;
        instance.CompletedAt = DateTimeOffset.UtcNow;
        // Al cancelar, resolver su paso vigente para no dejarlo huerfano (IsCurrent + Pending sobre una
        // instancia ya terminal), que todo barrido seguiria tomando. Mismo helper que el cierre en vivo.
        await WorkflowInstanceLifecycle.ResolveCurrentStepsForInstancesAsync(
            _db, new[] { instance.Id }, DateTimeOffset.UtcNow, cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);
        return WorkflowResult<bool>.Ok(true);
    }

    public async Task<WorkflowResult<int>> ResumeInstanceAsync(
        Guid instanceId, Guid? actorUserId, string? actorName, CancellationToken cancellationToken = default)
    {
        var instance = await _db.WorkflowInstances.FirstOrDefaultAsync(i => i.Id == instanceId, cancellationToken);
        if (instance is null) { return WorkflowResult<int>.NotFound("La instancia no existe."); }
        if (instance.Status != WorkflowInstanceStatus.Cancelled || instance.CompletedAt is not DateTimeOffset cancelledAt)
        {
            return WorkflowResult<int>.Invalid("Solo se puede reanudar un flujo cancelado.");
        }

        TaskItem? task = null;
        if (instance.TaskItemId is Guid taskId)
        {
            task = await _db.TaskItems.FirstOrDefaultAsync(t => t.Id == taskId, cancellationToken);
            if (task is not null)
            {
                if (task.IsArchived)
                {
                    return WorkflowResult<int>.Invalid("La tarea esta archivada: restaurala antes de reanudar el flujo.");
                }
                if (task.Status == TaskItemStatus.Closed)
                {
                    return WorkflowResult<int>.Invalid("La tarea esta cerrada: no se puede reanudar su flujo.");
                }
                if (task.WorkflowInstanceId is Guid current && current != instance.Id)
                {
                    return WorkflowResult<int>.Invalid("La tarea ya tiene otro flujo asociado.");
                }
            }
            if (await _db.WorkflowInstances.AnyAsync(i => i.TaskItemId == taskId && i.Id != instance.Id
                    && i.Status == WorkflowInstanceStatus.Running, cancellationToken))
            {
                return WorkflowResult<int>.Invalid("La tarea ya tiene un flujo en marcha.");
            }
        }

        // Los pasos que estaban VIGENTES al cancelar quedaron Skipped + !IsCurrent con CompletedAt = momento de la
        // cancelacion (WorkflowInstanceLifecycle). Ventana de +-5 s: CancelInstanceAsync toma dos UtcNow seguidos.
        var from = cancelledAt.AddSeconds(-5);
        var to = cancelledAt.AddSeconds(5);
        var steps = await _db.WorkflowStepHistories
            .Where(s => s.InstanceId == instance.Id && !s.IsCurrent && s.Status == WorkflowStepStatus.Skipped
                && s.CompletedAt != null && s.CompletedAt >= from && s.CompletedAt <= to)
            .ToListAsync(cancellationToken);
        if (steps.Count == 0)
        {
            return WorkflowResult<int>.Invalid("No se encontro el paso en el que quedo el flujo al cancelarse.");
        }

        await using var transaction = await BeginTransactionIfNoneAsync(cancellationToken);
        // Se reaniman tal cual (mismo encargado). Un paso de AGENTE conserva su marca de intento: no se relanza
        // solo (evita reenviar mensajes al cliente); lo atiende una persona desde la tarea.
        foreach (var s in steps)
        {
            s.Status = WorkflowStepStatus.Pending;
            s.IsCurrent = true;
            s.CompletedAt = null;
        }
        instance.Status = WorkflowInstanceStatus.Running;
        instance.CompletedAt = null;
        await _db.SaveChangesAsync(cancellationToken);

        int? moved = null;
        if (task?.AssigneeTenantUserId is Guid owner && await WorkflowReassignment.AllowsAsync(_db, instance.Id, cancellationToken))
        {
            moved = await WorkflowReassignment.ApplyAsync(_db, instance.Id, owner, cancellationToken);
        }
        if (task is not null)
        {
            var text = $"reanudo el flujo cancelado: {steps.Count} paso(s) vuelven a estar vigentes"
                + (moved is > 0 ? " y quedan a cargo del encargado de la tarea" : "");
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
        await _db.SaveChangesAsync(cancellationToken);
        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }
        return WorkflowResult<int>.Ok(steps.Count);
    }

    public async Task<WorkflowResult<bool>> DeleteNodeAsync(Guid nodeId, CancellationToken cancellationToken = default)
    {
        var node = await _db.WorkflowNodes.FirstOrDefaultAsync(n => n.Id == nodeId, cancellationToken);
        if (node is null)
        {
            return WorkflowResult<bool>.NotFound("Nodo de flujo no encontrado.");
        }
        var guarded = await LoadDraftAsync(node.DefinitionId, cancellationToken);
        if (guarded.Error is not null)
        {
            return Fail<bool>(guarded.Error);
        }
        if (node.NodeType == WorkflowNodeType.StartEvent)
        {
            // El motor exige exactamente 1 startEvent: nunca se borra (es el unico).
            return WorkflowResult<bool>.Invalid("No se puede eliminar el evento de inicio del flujo.");
        }
        var definition = guarded.Definition!;

        await using var transaction = await BeginTransactionIfNoneAsync(cancellationToken);
        var edges = await _db.WorkflowEdges
            .Where(e => e.SourceNodeId == nodeId || e.TargetNodeId == nodeId).ToListAsync(cancellationToken);
        _db.WorkflowEdges.RemoveRange(edges);
        var forms = await _db.WorkflowNodeForms.Where(f => f.NodeId == nodeId).ToListAsync(cancellationToken);
        _db.WorkflowNodeForms.RemoveRange(forms);
        var rules = await _db.WorkflowNodeRules.Where(r => r.WorkflowNodeId == nodeId).ToListAsync(cancellationToken);
        _db.WorkflowNodeRules.RemoveRange(rules);
        // Nodos que reiniciaban hacia este: el reinicio queda sin destino (null).
        var restartReferences = await _db.WorkflowNodes
            .Where(n => n.RestartNodeId == nodeId).ToListAsync(cancellationToken);
        foreach (var reference in restartReferences)
        {
            reference.RestartNodeId = null;
        }
        _db.WorkflowNodes.Remove(node);

        await RegenerateXmlAsync(definition, cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);
        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }
        return WorkflowResult<bool>.Ok(true);
    }

    public async Task<WorkflowResult<bool>> DeleteEdgeAsync(Guid edgeId, CancellationToken cancellationToken = default)
    {
        var edge = await _db.WorkflowEdges.FirstOrDefaultAsync(e => e.Id == edgeId, cancellationToken);
        if (edge is null)
        {
            return WorkflowResult<bool>.NotFound("Conexion de flujo no encontrada.");
        }
        var guarded = await LoadDraftAsync(edge.DefinitionId, cancellationToken);
        if (guarded.Error is not null)
        {
            return Fail<bool>(guarded.Error);
        }
        _db.WorkflowEdges.Remove(edge);

        await using var transaction = await BeginTransactionIfNoneAsync(cancellationToken);
        await RegenerateXmlAsync(guarded.Definition!, cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);
        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }
        return WorkflowResult<bool>.Ok(true);
    }

    public async Task<WorkflowResult<bool>> SetEdgeConditionAsync(
        Guid edgeId, string? conditionExpression, CancellationToken cancellationToken = default)
    {
        var edge = await _db.WorkflowEdges.FirstOrDefaultAsync(e => e.Id == edgeId, cancellationToken);
        if (edge is null)
        {
            return WorkflowResult<bool>.NotFound("Conexion de flujo no encontrada.");
        }
        var guarded = await LoadDraftAsync(edge.DefinitionId, cancellationToken);
        if (guarded.Error is not null)
        {
            return Fail<bool>(guarded.Error);
        }
        var normalized = string.IsNullOrWhiteSpace(conditionExpression) ? null : conditionExpression.Trim();
        if (normalized?.Length > 400)
        {
            return WorkflowResult<bool>.Invalid("La condicion supera los 400 caracteres.");
        }
        edge.ConditionExpression = normalized;

        await using var transaction = await BeginTransactionIfNoneAsync(cancellationToken);
        await RegenerateXmlAsync(guarded.Definition!, cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);
        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }
        return WorkflowResult<bool>.Ok(true);
    }


    public async Task<WorkflowResult<bool>> SetEdgeNameAsync(
        Guid edgeId, string? name, CancellationToken cancellationToken = default)
    {
        var edge = await _db.WorkflowEdges.FirstOrDefaultAsync(e => e.Id == edgeId, cancellationToken);
        if (edge is null)
        {
            return WorkflowResult<bool>.NotFound("Conexion de flujo no encontrada.");
        }
        var guarded = await LoadDraftAsync(edge.DefinitionId, cancellationToken);
        if (guarded.Error is not null)
        {
            return Fail<bool>(guarded.Error);
        }
        var normalized = string.IsNullOrWhiteSpace(name) ? null : name.Trim();
        if (normalized?.Length > 120)
        {
            return WorkflowResult<bool>.Invalid("El nombre de la salida supera los 120 caracteres.");
        }
        edge.Name = normalized;

        await using var transaction = await BeginTransactionIfNoneAsync(cancellationToken);
        await RegenerateXmlAsync(guarded.Definition!, cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);
        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }
        return WorkflowResult<bool>.Ok(true);
    }

    public async Task<WorkflowResult<bool>> SetNodeConfigAsync(
        Guid nodeId, bool allowsAssignment, Guid? restartNodeId, CancellationToken cancellationToken = default)
    {
        var node = await _db.WorkflowNodes.FirstOrDefaultAsync(n => n.Id == nodeId, cancellationToken);
        if (node is null)
        {
            return WorkflowResult<bool>.NotFound("Nodo de flujo no encontrado.");
        }
        var guarded = await LoadDraftAsync(node.DefinitionId, cancellationToken);
        if (guarded.Error is not null)
        {
            return Fail<bool>(guarded.Error);
        }

        await using var transaction = await BeginTransactionIfNoneAsync(cancellationToken);
        // Reinicio: se REUSA el camino del motor (valida que el destino pertenezca a la
        // misma definicion). AllowsAssignment no esta en el XML: no hay que regenerarlo.
        var restart = await _engine.SetRestartTargetAsync(nodeId, restartNodeId, cancellationToken);
        if (!restart.IsOk)
        {
            return WorkflowResult<bool>.Invalid(restart.Error ?? "No se pudo configurar el reinicio.");
        }
        node.AllowsAssignment = allowsAssignment;
        await _db.SaveChangesAsync(cancellationToken);
        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }
        return WorkflowResult<bool>.Ok(true);
    }

    /// <summary>Paleta de colores permitida para el nodo (la conoce el JS del editor). Null = sin color.</summary>
    private static readonly HashSet<string> NodeColorPalette = new(StringComparer.OrdinalIgnoreCase)
    {
        "violet", "blue", "green", "amber", "rose", "slate"
    };

    public async Task<WorkflowResult<bool>> SetNodeAppearanceAsync(
        Guid nodeId, string? color, string? note, CancellationToken cancellationToken = default)
    {
        var node = await _db.WorkflowNodes.FirstOrDefaultAsync(n => n.Id == nodeId, cancellationToken);
        if (node is null)
        {
            return WorkflowResult<bool>.NotFound("Nodo de flujo no encontrado.");
        }
        // Color/nota SI se pueden editar sobre una definicion publicada (son metadatos, como el
        // formulario/regla por nodo): no cambian la topologia ni el XML. No requieren borrador.
        var key = string.IsNullOrWhiteSpace(color) ? null : color.Trim().ToLowerInvariant();
        if (key is not null && !NodeColorPalette.Contains(key))
        {
            return WorkflowResult<bool>.Invalid($"Color de nodo no valido: '{color}'.");
        }
        var trimmedNote = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
        if (trimmedNote is { Length: > 1000 })
        {
            trimmedNote = SurrogateText.SafeTruncate(trimmedNote, 1000);
        }
        node.Color = key;
        node.Note = trimmedNote;
        await _db.SaveChangesAsync(cancellationToken);
        return WorkflowResult<bool>.Ok(true);
    }

    public async Task<WorkflowResult<bool>> SetNodeNotifyAsync(
        Guid nodeId, string? notifyJson, CancellationToken cancellationToken = default)
    {
        var node = await _db.WorkflowNodes.FirstOrDefaultAsync(n => n.Id == nodeId, cancellationToken);
        if (node is null)
        {
            return WorkflowResult<bool>.NotFound("Nodo de flujo no encontrado.");
        }
        // Reglas de notificacion: metadato del nodo (como color/nota/tablero), editable sobre publicada, no
        // regenera el XML. Se normaliza vacio -> null; se valida que sea un JSON parseable (si no, se ignora).
        var trimmed = string.IsNullOrWhiteSpace(notifyJson) ? null : notifyJson.Trim();
        if (trimmed is not null)
        {
            var parsed = NodeNotifyConfig.Parse(trimmed);
            trimmed = parsed.IsEmpty ? null : parsed.Serialize();
        }
        node.NotifyJson = trimmed;
        await _db.SaveChangesAsync(cancellationToken);
        return WorkflowResult<bool>.Ok(true);
    }

    public async Task<WorkflowResult<bool>> SetNodeSlaAsync(
        Guid nodeId, string? slaJson, CancellationToken cancellationToken = default)
    {
        var node = await _db.WorkflowNodes.FirstOrDefaultAsync(n => n.Id == nodeId, cancellationToken);
        if (node is null)
        {
            return WorkflowResult<bool>.NotFound("Nodo de flujo no encontrado.");
        }
        // Plazo (SLA) del paso (Fase 2): metadato del nodo, editable sobre publicada, no regenera el XML.
        // Se normaliza vacio -> null (StepSla.Read/Build); un plazo con todo en cero no se guarda.
        var trimmed = string.IsNullOrWhiteSpace(slaJson) ? null : slaJson.Trim();
        if (trimmed is not null)
        {
            var parsed = StepSla.Read(trimmed);
            trimmed = parsed.IsEmpty ? null : StepSla.Build(parsed.Days, parsed.Hours, parsed.Minutes, parsed.DayMode);
        }
        node.SlaJson = trimmed;
        await _db.SaveChangesAsync(cancellationToken);
        return WorkflowResult<bool>.Ok(true);
    }

    public async Task<WorkflowResult<bool>> SetNodeStartDelayAsync(
        Guid nodeId, string? startDelayJson, CancellationToken cancellationToken = default)
    {
        var node = await _db.WorkflowNodes.FirstOrDefaultAsync(n => n.Id == nodeId, cancellationToken);
        if (node is null)
        {
            return WorkflowResult<bool>.NotFound("Nodo de flujo no encontrado.");
        }
        // Tiempo para arrancar (Plazos v2, ADR-0119): metadato del nodo, editable sobre publicada, no regenera
        // el XML. Mismo parser que el plazo; vacio/todo-en-cero -> null (= Inmediato).
        var trimmed = string.IsNullOrWhiteSpace(startDelayJson) ? null : startDelayJson.Trim();
        if (trimmed is not null)
        {
            var parsed = StepSla.Read(trimmed);
            trimmed = parsed.IsEmpty ? null : StepSla.Build(parsed.Days, parsed.Hours, parsed.Minutes, parsed.DayMode);
        }
        node.StartDelayJson = trimmed;
        await _db.SaveChangesAsync(cancellationToken);
        return WorkflowResult<bool>.Ok(true);
    }

    public async Task<WorkflowResult<bool>> SetNodeAgentFollowUpAsync(
        Guid nodeId, string? agentFollowUpJson, CancellationToken cancellationToken = default)
    {
        var node = await _db.WorkflowNodes.FirstOrDefaultAsync(n => n.Id == nodeId, cancellationToken);
        if (node is null)
        {
            return WorkflowResult<bool>.NotFound("Nodo de flujo no encontrado.");
        }
        // Cadencia de seguimiento por plazos: metadato del nodo, editable sobre publicada, no regenera el XML.
        // Se re-normaliza por StepSlaList (lista de {days,hours,minutes}) CONSERVANDO la ventana horaria embebida
        // (horario de envio de los recordatorios); lista vacia -> null (sin cadencia; la ventana sola no aplica).
        var trimmed = string.IsNullOrWhiteSpace(agentFollowUpJson) ? null : agentFollowUpJson.Trim();
        if (trimmed is not null)
        {
            trimmed = StepSlaList.Build(StepSlaList.ReadRows(trimmed), PulseSendWindow.Read(trimmed));
        }
        node.AgentFollowUpJson = trimmed;
        await _db.SaveChangesAsync(cancellationToken);
        return WorkflowResult<bool>.Ok(true);
    }

    public async Task<WorkflowResult<bool>> SetNodeAgentMaxAsksAsync(
        Guid nodeId, int? maxAsks, CancellationToken cancellationToken = default)
    {
        var node = await _db.WorkflowNodes.FirstOrDefaultAsync(n => n.Id == nodeId, cancellationToken);
        if (node is null)
        {
            return WorkflowResult<bool>.NotFound("Nodo de flujo no encontrado.");
        }
        // null o <=0 = usar el valor por defecto del codigo; si no, se acota a un rango sano [1, 50].
        node.AgentMaxAsks = maxAsks is int v && v > 0 ? Math.Clamp(v, 1, 50) : null;
        await _db.SaveChangesAsync(cancellationToken);
        return WorkflowResult<bool>.Ok(true);
    }

    public async Task<WorkflowResult<bool>> SetNodeAgentRouteHandoffAsync(
        Guid nodeId, string? handoffJson, CancellationToken cancellationToken = default)
    {
        var node = await _db.WorkflowNodes.FirstOrDefaultAsync(n => n.Id == nodeId, cancellationToken);
        if (node is null)
        {
            return WorkflowResult<bool>.NotFound("Nodo de flujo no encontrado.");
        }
        // Traspaso por salida: mapa { BpmnElementId destino -> nota }. Metadato del nodo, editable sobre publicada,
        // no regenera el XML. Se re-normaliza: se descartan claves/valores vacios; mapa vacio -> null (sin traspaso).
        node.AgentRouteHandoffJson = NormalizeRouteHandoff(handoffJson);
        await _db.SaveChangesAsync(cancellationToken);
        return WorkflowResult<bool>.Ok(true);
    }

    /// <summary>Re-normaliza el mapa de traspaso por salida { BpmnElementId -> nota }: descarta claves/notas vacias;
    /// devuelve null si queda vacio o el JSON es invalido. Acota cada nota a 2000 chars.</summary>
    private static string? NormalizeRouteHandoff(string? handoffJson)
    {
        if (string.IsNullOrWhiteSpace(handoffJson)) { return null; }
        Dictionary<string, string>? map;
        try { map = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, string>>(handoffJson); }
        catch (System.Text.Json.JsonException) { return null; }
        if (map is null || map.Count == 0) { return null; }
        var clean = new Dictionary<string, string>();
        foreach (var (k, val) in map)
        {
            var key = (k ?? string.Empty).Trim();
            var note = (val ?? string.Empty).Trim();
            if (key.Length == 0 || note.Length == 0) { continue; }
            clean[key] = SurrogateText.SafeTruncate(note, 2000)!;
        }
        return clean.Count == 0 ? null : System.Text.Json.JsonSerializer.Serialize(clean);
    }

    public async Task<WorkflowResult<bool>> SetNodeNotePositionAsync(
        Guid nodeId, int? offsetX, int? offsetY, CancellationToken cancellationToken = default)
    {
        var node = await _db.WorkflowNodes.FirstOrDefaultAsync(n => n.Id == nodeId, cancellationToken);
        if (node is null)
        {
            return WorkflowResult<bool>.NotFound("Nodo de flujo no encontrado.");
        }
        // La posicion de la nota es metadato del editor (como color/nota): editable sobre publicada, no
        // regenera el XML. Se acota a un rango razonable para no perder la nota fuera del lienzo.
        static int? Clamp(int? v) => v is int x ? Math.Clamp(x, -4000, 4000) : null;
        node.NoteOffsetX = Clamp(offsetX);
        node.NoteOffsetY = Clamp(offsetY);
        await _db.SaveChangesAsync(cancellationToken);
        return WorkflowResult<bool>.Ok(true);
    }

    /// <summary>Fija el TABLERO y la COLUMNA destino del nodo (enlace flujo &lt;-&gt; tableros): al activarse
    /// este paso, la actividad salta alli. Son metadatos por nodo (no viajan en el XML), editables tambien
    /// sobre una definicion publicada. boardId null = el paso no mueve la actividad de tablero. columnId
    /// null = primera columna del tablero. Se valida que la columna pertenezca al tablero.</summary>
    public async Task<WorkflowResult<bool>> SetNodeBoardTargetAsync(
        Guid nodeId, Guid? boardId, Guid? columnId, CancellationToken cancellationToken = default)
    {
        var node = await _db.WorkflowNodes.FirstOrDefaultAsync(n => n.Id == nodeId, cancellationToken);
        if (node is null)
        {
            return WorkflowResult<bool>.NotFound("Nodo de flujo no encontrado.");
        }
        if (boardId is Guid bid)
        {
            var board = await _db.TaskBoards.AsNoTracking().FirstOrDefaultAsync(b => b.Id == bid, cancellationToken);
            if (board is null) { return WorkflowResult<bool>.Invalid("El tablero destino no existe."); }
            var columnIsDone = false;
            if (columnId is Guid cid)
            {
                var col = await _db.TaskBoardColumns.AsNoTracking()
                    .Where(c => c.Id == cid && c.BoardId == bid)
                    .Select(c => new { c.IsDone }).FirstOrDefaultAsync(cancellationToken);
                if (col is null) { return WorkflowResult<bool>.Invalid("La columna no pertenece al tablero destino."); }
                columnIsDone = col.IsDone;
            }
            node.TargetBoardId = bid;
            node.TargetColumnId = columnId;
            // El concepto de cierre (ADR-0123) solo aplica a columnas de cierre: si la nueva columna no es de
            // cierre, se limpia el concepto que hubiera quedado de una seleccion anterior.
            if (!columnIsDone) { node.CloseReason = null; }
        }
        else
        {
            node.TargetBoardId = null;
            node.TargetColumnId = null;
            node.CloseReason = null;
        }
        await _db.SaveChangesAsync(cancellationToken);
        return WorkflowResult<bool>.Ok(true);
    }

    /// <summary>Fija el CONCEPTO DE CIERRE (ADR-0123) que el flujo estampara en la tarea cuando este nodo la
    /// lleve a su columna de cierre. Solo valido si el nodo apunta a una columna con IsDone del tablero
    /// destino; el concepto debe ser uno de los motivos de cierre del tablero. closeReason null/blanco = limpia.</summary>
    public async Task<WorkflowResult<bool>> SetNodeCloseReasonAsync(
        Guid nodeId, string? closeReason, CancellationToken cancellationToken = default)
    {
        var node = await _db.WorkflowNodes.FirstOrDefaultAsync(n => n.Id == nodeId, cancellationToken);
        if (node is null) { return WorkflowResult<bool>.NotFound("Nodo de flujo no encontrado."); }

        var chosen = (closeReason ?? string.Empty).Trim();
        if (chosen.Length == 0) { node.CloseReason = null; await _db.SaveChangesAsync(cancellationToken); return WorkflowResult<bool>.Ok(true); }

        if (node.TargetBoardId is not Guid bid || node.TargetColumnId is not Guid cid)
        {
            return WorkflowResult<bool>.Invalid("Primero elige el tablero y la columna de cierre.");
        }
        var col = await _db.TaskBoardColumns.AsNoTracking()
            .Where(c => c.Id == cid && c.BoardId == bid).Select(c => new { c.IsDone }).FirstOrDefaultAsync(cancellationToken);
        if (col is null || !col.IsDone)
        {
            return WorkflowResult<bool>.Invalid("El concepto de cierre solo aplica a una columna de cierre.");
        }
        var reasonsJson = await _db.TaskBoards.AsNoTracking()
            .Where(b => b.Id == bid).Select(b => b.CloseReasonsJson).FirstOrDefaultAsync(cancellationToken);
        var reasons = ParseBoardCloseReasons(reasonsJson);
        if (reasons.Count == 0)
        {
            return WorkflowResult<bool>.Invalid("El tablero destino no tiene conceptos de cierre configurados.");
        }
        if (!reasons.Any(r => string.Equals(r, chosen, StringComparison.CurrentCultureIgnoreCase)))
        {
            return WorkflowResult<bool>.Invalid("El concepto no es uno de los conceptos de cierre del tablero.");
        }
        node.CloseReason = SurrogateText.SafeTruncate(chosen, 200)!;
        await _db.SaveChangesAsync(cancellationToken);
        return WorkflowResult<bool>.Ok(true);
    }

    /// <summary>Parsea el arreglo JSON de conceptos de cierre del tablero (TaskBoard.CloseReasonsJson).</summary>
    private static IReadOnlyList<string> ParseBoardCloseReasons(string? json)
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

    public async Task<WorkflowResult<bool>> SetNodeJumpAsync(
        Guid nodeId, Guid? jumpToDefinitionId, CancellationToken cancellationToken = default)
    {
        var node = await _db.WorkflowNodes.FirstOrDefaultAsync(n => n.Id == nodeId, cancellationToken);
        if (node is null)
        {
            return WorkflowResult<bool>.NotFound("Nodo de flujo no encontrado.");
        }
        if (jumpToDefinitionId is Guid targetId)
        {
            if (targetId == node.DefinitionId)
            {
                return WorkflowResult<bool>.Invalid("Un nodo no puede saltar a su propio flujo.");
            }
            var exists = await _db.WorkflowDefinitions.AsNoTracking().AnyAsync(d => d.Id == targetId, cancellationToken);
            if (!exists) { return WorkflowResult<bool>.Invalid("El flujo destino no existe."); }
            node.JumpToDefinitionId = targetId;
        }
        else
        {
            node.JumpToDefinitionId = null;
        }
        await _db.SaveChangesAsync(cancellationToken);
        return WorkflowResult<bool>.Ok(true);
    }

    public async Task<WorkflowResult<bool>> SetNodeAssigneeAsync(
        Guid nodeId, WorkflowAssigneeSource source, string? formFieldCode, CancellationToken cancellationToken = default)
    {
        var node = await _db.WorkflowNodes.FirstOrDefaultAsync(n => n.Id == nodeId, cancellationToken);
        if (node is null)
        {
            return WorkflowResult<bool>.NotFound("Nodo de flujo no encontrado.");
        }
        var field = (formFieldCode ?? string.Empty).Trim();
        node.AssigneeSource = source;
        // El campo solo aplica al modo FormField; en los demas se limpia. Se permite guardar FormField sin
        // campo aun (el editor muestra el input para escribirlo); en runtime, sin campo, cae al fallback.
        node.AssigneeFormFieldCode = source == WorkflowAssigneeSource.FormField
            ? (string.IsNullOrWhiteSpace(field) ? null : field)
            : null;
        await _db.SaveChangesAsync(cancellationToken);
        return WorkflowResult<bool>.Ok(true);
    }

    // ---- Propiedades y ciclo de vida ----

    public async Task<WorkflowResult<bool>> UpdateDefinitionPropsAsync(
        Guid definitionId, string name, string? category, string? description, CancellationToken cancellationToken = default)
    {
        var definition = await _db.WorkflowDefinitions.FirstOrDefaultAsync(d => d.Id == definitionId, cancellationToken);
        if (definition is null)
        {
            return WorkflowResult<bool>.NotFound("Definicion de flujo no encontrada.");
        }
        if (definition.IsArchived)
        {
            return WorkflowResult<bool>.Invalid("La definicion esta archivada.");
        }
        var trimmed = (name ?? "").Trim();
        if (trimmed.Length is 0 or > 150)
        {
            return WorkflowResult<bool>.Invalid("El nombre es obligatorio (maximo 150 caracteres).");
        }
        var trimmedCategory = string.IsNullOrWhiteSpace(category) ? null : category.Trim();
        if (trimmedCategory?.Length > 100)
        {
            return WorkflowResult<bool>.Invalid("La categoria supera los 100 caracteres.");
        }
        var trimmedDescription = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        if (trimmedDescription?.Length > 600)
        {
            return WorkflowResult<bool>.Invalid("La descripcion supera los 600 caracteres.");
        }

        definition.Name = trimmed;
        definition.Category = trimmedCategory;
        definition.Description = trimmedDescription;
        await _db.SaveChangesAsync(cancellationToken);
        return WorkflowResult<bool>.Ok(true);
    }

    public async Task<WorkflowResult<bool>> PauseAsync(Guid definitionId, CancellationToken cancellationToken = default)
        => await SetPausedAsync(definitionId, paused: true, cancellationToken);

    public async Task<WorkflowResult<bool>> ResumeAsync(Guid definitionId, CancellationToken cancellationToken = default)
        => await SetPausedAsync(definitionId, paused: false, cancellationToken);

    private async Task<WorkflowResult<bool>> SetPausedAsync(Guid definitionId, bool paused, CancellationToken cancellationToken)
    {
        var definition = await _db.WorkflowDefinitions.FirstOrDefaultAsync(d => d.Id == definitionId, cancellationToken);
        if (definition is null)
        {
            return WorkflowResult<bool>.NotFound("Definicion de flujo no encontrada.");
        }
        if (paused && !definition.IsPublished)
        {
            return WorkflowResult<bool>.Invalid("Solo se pausan flujos publicados (los borradores no ejecutan instancias).");
        }
        definition.IsPaused = paused;
        await _db.SaveChangesAsync(cancellationToken);
        return WorkflowResult<bool>.Ok(true);
    }

    public Task<WorkflowResult<bool>> SetAllowTaskReassignmentAsync(Guid definitionId, bool allow, CancellationToken cancellationToken = default)
        => SetOnAllVersionsAsync(definitionId, v => v.AllowTaskReassignment = allow, cancellationToken);

    public Task<WorkflowResult<bool>> SetReopenFormsOnRestartAsync(Guid definitionId, bool reopen, CancellationToken cancellationToken = default)
        => SetOnAllVersionsAsync(definitionId, v => v.ReopenFormsOnRestart = reopen, cancellationToken);

    private async Task<WorkflowResult<bool>> SetOnAllVersionsAsync(Guid definitionId, Action<WorkflowDefinition> apply, CancellationToken cancellationToken)
    {
        var definition = await _db.WorkflowDefinitions.AsNoTracking()
            .FirstOrDefaultAsync(d => d.Id == definitionId, cancellationToken);
        if (definition is null)
        {
            return WorkflowResult<bool>.NotFound("Definicion de flujo no encontrada.");
        }
        // Todas las versiones del proceso: una instancia vieja corre sobre su version y debe ver la opcion.
        var versions = await _db.WorkflowDefinitions
            .Where(d => d.ProcessCode == definition.ProcessCode)
            .ToListAsync(cancellationToken);
        foreach (var v in versions) { apply(v); }
        await _db.SaveChangesAsync(cancellationToken);
        return WorkflowResult<bool>.Ok(true);
    }

    // ---- Importar BPMN (XML del modeler / archivo .bpmn) ----

    public async Task<WorkflowResult<FlowCanvasDto>> ImportBpmnAsync(string bpmnXml, CancellationToken cancellationToken = default)
    {
        var parsed = BpmnProcessParser.Parse(bpmnXml);
        if (!parsed.IsValid)
        {
            return WorkflowResult<FlowCanvasDto>.Invalid(
                "XML BPMN invalido: " + string.Join(" | ", parsed.Errors));
        }

        // Nombre: primer nodo con nombre, o un rotulo generico. Codigo: FLW-### siguiente.
        var name = parsed.Nodes.FirstOrDefault(n => !string.IsNullOrWhiteSpace(n.Name))?.Name
            ?? "Flujo importado";
        var codes = await _db.WorkflowDefinitions.AsNoTracking()
            .Where(d => d.ProcessCode.StartsWith("FLW-"))
            .Select(d => d.ProcessCode)
            .ToListAsync(cancellationToken);
        var next = 1;
        foreach (var code in codes)
        {
            var tail = code.Split('-')[^1];
            if (int.TryParse(tail, out var n) && n >= next)
            {
                next = n + 1;
            }
        }
        var processCode = $"FLW-{next:000}";

        await using var transaction = await BeginTransactionIfNoneAsync(cancellationToken);
        var imported = await _engine.ImportBpmnAsync(new ImportBpmnRequest(processCode, name, bpmnXml), cancellationToken);
        if (!imported.IsOk || imported.Value is null)
        {
            return WorkflowResult<FlowCanvasDto>.Invalid(imported.Error ?? "No se pudo importar el flujo.");
        }
        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }
        return WorkflowResult<FlowCanvasDto>.Ok((await GetCanvasAsync(imported.Value.Id, cancellationToken))!);
    }

    // ---- Exportar / importar JSON (formato del prototipo) ----

    public async Task<string?> ExportJsonAsync(Guid definitionId, CancellationToken cancellationToken = default)
    {
        var definition = await _db.WorkflowDefinitions.AsNoTracking()
            .FirstOrDefaultAsync(d => d.Id == definitionId, cancellationToken);
        if (definition is null)
        {
            return null;
        }
        var nodes = await _db.WorkflowNodes.AsNoTracking()
            .Where(n => n.DefinitionId == definitionId).OrderBy(n => n.StepNumber)
            .ToListAsync(cancellationToken);
        var nodesById = nodes.ToDictionary(n => n.Id);
        var edges = await _db.WorkflowEdges.AsNoTracking()
            .Where(e => e.DefinitionId == definitionId).OrderBy(e => e.CreatedAt)
            .ToListAsync(cancellationToken);

        var payload = new
        {
            id = definition.ProcessCode,
            version = definition.Version,
            nombre = definition.Name,
            categoria = definition.Category,
            estado = EstadoOf(definition),
            descripcion = definition.Description,
            nodos = nodes.Select(n => new
            {
                id = n.BpmnElementId,
                tipo = TipoOf(n.NodeType),
                label = n.Name,
                x = n.X,
                y = n.Y,
                w = n.W ?? BpmnXmlWriter.DefaultSize(n.NodeType).W,
                h = n.H ?? BpmnXmlWriter.DefaultSize(n.NodeType).H,
                // Metadatos del nodo que NO viajan en el XML BPMN: se exportan aparte para que el
                // export->import conserve el asignado ("Desde campo de formulario" y su codigo), si el nodo
                // es punto de atencion (permiteAsignado) y la apariencia. Antes se perdian al re-importar.
                permiteAsignado = n.AllowsAssignment,
                asignadoFuente = n.AssigneeSource.ToString(),
                asignadoCampo = n.AssigneeFormFieldCode,
                color = n.Color,
                nota = n.Note
            }),
            conexiones = edges.Select(e => new
            {
                de = nodesById[e.SourceNodeId].BpmnElementId,
                a = nodesById[e.TargetNodeId].BpmnElementId,
                nombre = e.Name,
                condicion = e.ConditionExpression
            })
        };
        return JsonSerializer.Serialize(payload, new JsonSerializerOptions { WriteIndented = true });
    }

    public async Task<WorkflowResult<FlowCanvasDto>> ImportJsonAsync(string json, CancellationToken cancellationToken = default)
    {
        JsonDocument doc;
        try
        {
            doc = JsonDocument.Parse(json);
        }
        catch (JsonException ex)
        {
            return WorkflowResult<FlowCanvasDto>.Invalid($"JSON invalido: {ex.Message}");
        }

        using (doc)
        {
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                return WorkflowResult<FlowCanvasDto>.Invalid("El JSON debe ser un objeto con nombre, nodos y conexiones.");
            }
            var name = GetString(root, "nombre");
            if (string.IsNullOrWhiteSpace(name))
            {
                return WorkflowResult<FlowCanvasDto>.Invalid("El JSON no trae 'nombre'.");
            }
            var processCode = GetString(root, "id");
            if (string.IsNullOrWhiteSpace(processCode))
            {
                processCode = $"FLW-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";
            }
            if (processCode.Length > 25)
            {
                return WorkflowResult<FlowCanvasDto>.Invalid("El 'id' (ProcessCode) supera los 25 caracteres.");
            }

            if (!root.TryGetProperty("nodos", out var nodesJson) || nodesJson.ValueKind != JsonValueKind.Array)
            {
                return WorkflowResult<FlowCanvasDto>.Invalid("El JSON no trae el arreglo 'nodos'.");
            }
            var rawNodes = new List<(string Id, string? Label, WorkflowNodeType Type, int? X, int? Y, int? W, int? H,
                bool? AllowsAssignment, WorkflowAssigneeSource? AssigneeSource, string? AssigneeFieldCode,
                string? Color, string? Note)>();
            var index = 0;
            foreach (var nodeJson in nodesJson.EnumerateArray())
            {
                index++;
                var id = GetString(nodeJson, "id") ?? $"Node_{index}";
                var tipo = GetString(nodeJson, "tipo");
                var type = ParseTipo(tipo);
                if (type is null)
                {
                    return WorkflowResult<FlowCanvasDto>.Invalid(
                        $"Tipo de nodo no soportado: '{tipo}' (usa startEvent, task, exclusiveGateway o endEvent).");
                }
                rawNodes.Add((id, GetString(nodeJson, "label") ?? GetString(nodeJson, "nombre"), type.Value,
                    GetInt(nodeJson, "x"), GetInt(nodeJson, "y"), GetInt(nodeJson, "w"), GetInt(nodeJson, "h"),
                    GetBool(nodeJson, "permiteAsignado"), GetAssigneeSource(nodeJson, "asignadoFuente"),
                    GetString(nodeJson, "asignadoCampo"), GetString(nodeJson, "color"), GetString(nodeJson, "nota")));
            }

            var rawEdges = new List<(string From, string To, string? Name, string? Condition)>();
            if (root.TryGetProperty("conexiones", out var edgesJson) && edgesJson.ValueKind == JsonValueKind.Array)
            {
                foreach (var edgeJson in edgesJson.EnumerateArray())
                {
                    var from = GetString(edgeJson, "de");
                    var to = GetString(edgeJson, "a");
                    if (string.IsNullOrWhiteSpace(from) || string.IsNullOrWhiteSpace(to))
                    {
                        return WorkflowResult<FlowCanvasDto>.Invalid("Toda conexion necesita 'de' y 'a'.");
                    }
                    rawEdges.Add((from, to, GetString(edgeJson, "nombre"), GetString(edgeJson, "condicion")));
                }
            }

            // Nodos sin coordenadas: auto-layout de todo el grafo (mismo respaldo del import).
            var needsLayout = rawNodes.Any(n => n.X is null || n.Y is null);
            var layout = needsLayout
                ? WorkflowAutoLayout.Compute(
                    rawNodes.Select((n, i) => (n.Id, n.Type, i + 1)).ToList(),
                    rawEdges.Select(e => (e.From, e.To)).ToList())
                : null;
            var writerNodes = rawNodes.Select(n =>
            {
                var (dw, dh) = BpmnXmlWriter.DefaultSize(n.Type);
                var slot = layout is not null && layout.TryGetValue(n.Id, out var s)
                    ? s
                    : default((int X, int Y, int W, int H)?);
                return new BpmnWriterNode(n.Id, n.Label, n.Type,
                    n.X ?? slot?.X ?? 0, n.Y ?? slot?.Y ?? 0, n.W ?? dw, n.H ?? dh);
            }).ToList();
            var usedFlowIds = new HashSet<string>(StringComparer.Ordinal);
            var writerEdges = rawEdges
                .Select(e => new BpmnWriterEdge(NewFlowId(usedFlowIds), e.From, e.To, e.Name, e.Condition))
                .ToList();

            var xml = BpmnXmlWriter.Write(processCode, writerNodes, writerEdges);

            await using var transaction = await BeginTransactionIfNoneAsync(cancellationToken);
            var imported = await _engine.ImportBpmnAsync(new ImportBpmnRequest(
                processCode, name.Trim(), xml, GetString(root, "descripcion")), cancellationToken);
            if (!imported.IsOk || imported.Value is null)
            {
                return WorkflowResult<FlowCanvasDto>.Invalid(imported.Error ?? "No se pudo importar el flujo.");
            }
            var category = GetString(root, "categoria");
            if (!string.IsNullOrWhiteSpace(category))
            {
                var created = await _db.WorkflowDefinitions.FirstAsync(d => d.Id == imported.Value.Id, cancellationToken);
                created.Category = category.Trim();
                await _db.SaveChangesAsync(cancellationToken);
            }

            // Metadatos del nodo que NO viajan en el XML BPMN (asignado y apariencia): se re-aplican por
            // BpmnElementId sobre los nodos recien creados, igual que al derivar un borrador (EnsureDraftAsync).
            // Sin esto, el export->import perdia el asignado "Desde campo de formulario" (y permiteAsignado,
            // que vuelve a su default por tipo), rompiendo el enrutado del paso. JSON viejo sin estos campos:
            // los getters devuelven null y se conserva el default del import (sin regresion).
            var draftNodes = await _db.WorkflowNodes
                .Where(n => n.DefinitionId == imported.Value.Id).ToListAsync(cancellationToken);
            var draftByElement = draftNodes.ToDictionary(n => n.BpmnElementId, StringComparer.Ordinal);
            var patched = false;
            foreach (var raw in rawNodes)
            {
                if (!draftByElement.TryGetValue(raw.Id, out var node)) { continue; }
                if (raw.AllowsAssignment is bool allows) { node.AllowsAssignment = allows; }
                if (raw.AssigneeSource is WorkflowAssigneeSource src) { node.AssigneeSource = src; }
                if (raw.AssigneeFieldCode is not null) { node.AssigneeFormFieldCode = raw.AssigneeFieldCode; }
                if (raw.Color is not null) { node.Color = raw.Color; }
                if (raw.Note is not null) { node.Note = raw.Note; }
                patched = true;
            }
            if (patched) { await _db.SaveChangesAsync(cancellationToken); }

            if (transaction is not null)
            {
                await transaction.CommitAsync(cancellationToken);
            }
            return WorkflowResult<FlowCanvasDto>.Ok((await GetCanvasAsync(imported.Value.Id, cancellationToken))!);
        }
    }

    // ---- Vinculos por nodo ----

    public async Task<IReadOnlyList<FlowRuleCatalogItemDto>> ListRuleCatalogAsync(CancellationToken cancellationToken = default)
    {
        var rows = await _db.Rules.AsNoTracking()
            .Join(_db.RuleDocuments.AsNoTracking().Where(d => !d.IsArchived),
                r => r.DocumentId, d => d.Id, (r, d) => new { Rule = r, Document = d })
            .OrderBy(x => x.Document.Name).ThenBy(x => x.Rule.SortOrder).ThenBy(x => x.Rule.Name)
            .ToListAsync(cancellationToken);
        return rows.Select(x => new FlowRuleCatalogItemDto(
            x.Rule.Id, x.Rule.Name, x.Rule.VerbName, x.Rule.Status, x.Document.Name)).ToList();
    }

    public async Task<WorkflowResult<bool>> SetNodeFormAsync(Guid nodeId, Guid formDefinitionId, CancellationToken cancellationToken = default)
    {
        var node = await _db.WorkflowNodes.AsNoTracking().FirstOrDefaultAsync(n => n.Id == nodeId, cancellationToken);
        if (node is null)
        {
            return WorkflowResult<bool>.NotFound("Nodo de flujo no encontrado.");
        }
        var form = await _db.FormDefinitions.AsNoTracking()
            .FirstOrDefaultAsync(f => f.Id == formDefinitionId, cancellationToken);
        if (form is null)
        {
            return WorkflowResult<bool>.NotFound("Formulario no encontrado.");
        }
        if (form.Status != FormStatus.Active || form.IsArchived)
        {
            return WorkflowResult<bool>.Invalid("Solo se vinculan formularios publicados (activos).");
        }

        // Un nodo puede tener VARIOS formularios: se AGREGA (idempotente por {NodeId, DefinitionId}).
        var already = await _db.WorkflowNodeForms
            .AnyAsync(f => f.NodeId == nodeId && f.DefinitionId == formDefinitionId, cancellationToken);
        if (!already)
        {
            var maxOrder = await _db.WorkflowNodeForms.Where(f => f.NodeId == nodeId)
                .Select(f => (int?)f.SortOrder).MaxAsync(cancellationToken) ?? -1;
            _db.WorkflowNodeForms.Add(new WorkflowNodeForm
            {
                TenantId = node.TenantId,
                NodeId = nodeId,
                DefinitionId = formDefinitionId,
                SortOrder = maxOrder + 1
            });
            await _db.SaveChangesAsync(cancellationToken);
        }
        return WorkflowResult<bool>.Ok(true);
    }

    public async Task<WorkflowResult<bool>> RemoveNodeFormAsync(Guid nodeId, Guid formDefinitionId, CancellationToken cancellationToken = default)
    {
        var existing = await _db.WorkflowNodeForms
            .FirstOrDefaultAsync(f => f.NodeId == nodeId && f.DefinitionId == formDefinitionId, cancellationToken);
        if (existing is null)
        {
            return WorkflowResult<bool>.NotFound("El nodo no tiene ese formulario vinculado.");
        }
        _db.WorkflowNodeForms.Remove(existing);
        await _db.SaveChangesAsync(cancellationToken);
        return WorkflowResult<bool>.Ok(true);
    }

    public async Task<WorkflowResult<bool>> SetNodeFormRequiredAsync(Guid nodeId, Guid formDefinitionId, bool required, CancellationToken cancellationToken = default)
    {
        var existing = await _db.WorkflowNodeForms
            .FirstOrDefaultAsync(f => f.NodeId == nodeId && f.DefinitionId == formDefinitionId, cancellationToken);
        if (existing is null)
        {
            return WorkflowResult<bool>.NotFound("El nodo no tiene ese formulario vinculado.");
        }
        existing.IsRequired = required;
        // Al volver al obligatorio simple (todo/nada) se limpia la config por salida para no dejar restos.
        existing.RequiredRoutesJson = null;
        await _db.SaveChangesAsync(cancellationToken);
        return WorkflowResult<bool>.Ok(true);
    }

    /// <summary>Obligatorio POR SALIDA (compuertas, ADR-0077 v2). <paramref name="requiredRouteKeys"/> = claves de
    /// salida (BpmnElementId del nodo destino) donde el form es obligatorio. Vacio = no obligatorio en ninguna
    /// (IsRequired=false). Con elementos = obligatorio solo en esas (IsRequired=true + lista). El enforcement en la
    /// compuerta usa esta lista; null en BD sigue significando "obligatorio en todas" (compat. atras).</summary>
    public async Task<WorkflowResult<bool>> SetNodeFormRequiredRoutesAsync(Guid nodeId, Guid formDefinitionId, IReadOnlyList<string>? requiredRouteKeys, CancellationToken cancellationToken = default)
    {
        var existing = await _db.WorkflowNodeForms
            .FirstOrDefaultAsync(f => f.NodeId == nodeId && f.DefinitionId == formDefinitionId, cancellationToken);
        if (existing is null)
        {
            return WorkflowResult<bool>.NotFound("El nodo no tiene ese formulario vinculado.");
        }
        var keys = (requiredRouteKeys ?? Array.Empty<string>())
            .Select(k => (k ?? string.Empty).Trim()).Where(k => k.Length > 0).Distinct().ToList();
        if (keys.Count == 0)
        {
            existing.IsRequired = false;
            existing.RequiredRoutesJson = null;
        }
        else
        {
            existing.IsRequired = true;
            existing.RequiredRoutesJson = System.Text.Json.JsonSerializer.Serialize(keys);
        }
        await _db.SaveChangesAsync(cancellationToken);
        return WorkflowResult<bool>.Ok(true);
    }

    /// <summary>Parsea el arreglo JSON de claves de salida (BpmnElementId destino) de un WorkflowNodeForm.</summary>
    private static IReadOnlyList<string> ParseRouteKeys(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) { return Array.Empty<string>(); }
        try
        {
            var list = System.Text.Json.JsonSerializer.Deserialize<List<string>>(json!);
            return list is null ? Array.Empty<string>()
                : list.Select(s => (s ?? string.Empty).Trim()).Where(s => s.Length > 0).Distinct().ToList();
        }
        catch { return Array.Empty<string>(); }
    }

    public async Task<WorkflowResult<bool>> SetNodeFormAutoCreateAsync(Guid nodeId, Guid formDefinitionId, bool autoCreate, CancellationToken cancellationToken = default)
    {
        var existing = await _db.WorkflowNodeForms
            .FirstOrDefaultAsync(f => f.NodeId == nodeId && f.DefinitionId == formDefinitionId, cancellationToken);
        if (existing is null)
        {
            return WorkflowResult<bool>.NotFound("El nodo no tiene ese formulario vinculado.");
        }
        existing.AutoCreateOnArrival = autoCreate;
        await _db.SaveChangesAsync(cancellationToken);
        return WorkflowResult<bool>.Ok(true);
    }

    // ---- Agente de IA por nodo (ola 1) ----

    public async Task<IReadOnlyList<FlowAgentCatalogItemDto>> ListAgentCatalogAsync(
        CancellationToken cancellationToken = default)
    {
        // Los activos primero: asignar un agente apagado es valido pero poco util.
        return await _db.AiAgents.AsNoTracking()
            .OrderByDescending(a => a.IsActive).ThenBy(a => a.SortOrder).ThenBy(a => a.Name)
            .Select(a => new FlowAgentCatalogItemDto(a.Id, a.Name, a.Role, a.IsActive))
            .ToListAsync(cancellationToken);
    }

    public async Task<FlowNodeAgentDto?> GetNodeAgentAsync(Guid nodeId, CancellationToken cancellationToken = default)
    {
        return await _db.WorkflowNodeAgents.AsNoTracking()
            .Where(x => x.NodeId == nodeId)
            .Join(_db.AiAgents.AsNoTracking(), x => x.AiAgentId, a => a.Id,
                (x, a) => new FlowNodeAgentDto(x.Id, a.Id, a.Name, a.Role, a.IsActive, x.Autonomy,
                    x.ColmenaClientId, x.ColmenaSessionKey, x.VoiceAiAgentId,
                    x.WhatsAppLineId, x.WhatsAppTemplateName, x.WhatsAppTemplateLang,
                    x.ColdWindowMinutes,
                    x.ExtraPrompt, x.CanSendEmail, x.OnFailure, x.FailureRetries, x.FailureRoute,
                    x.WhatsAppTemplateVarsJson, x.WhatsAppTemplateHeaderMediaUrl,
                    x.VoiceLineId, x.AllowedChannels,
                    x.MaxVoiceCalls, x.VoiceRetryMinutes, x.CallWindowStartHour, x.CallWindowEndHour))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<WorkflowResult<FlowNodeAgentDto>> SetNodeAgentAsync(
        Guid nodeId, Guid aiAgentId, WorkflowAgentAutonomy autonomy, CancellationToken cancellationToken = default)
    {
        var node = await _db.WorkflowNodes.AsNoTracking().FirstOrDefaultAsync(n => n.Id == nodeId, cancellationToken);
        if (node is null)
        {
            return WorkflowResult<FlowNodeAgentDto>.NotFound("Nodo de flujo no encontrado.");
        }
        // El filtro global ya restringe al tenant activo: un agente de OTRO tenant no aparece
        // aqui y cae como NotFound (nunca se filtra a mano por TenantId, regla 1 de CLAUDE.md).
        var agent = await _db.AiAgents.AsNoTracking().FirstOrDefaultAsync(a => a.Id == aiAgentId, cancellationToken);
        if (agent is null)
        {
            return WorkflowResult<FlowNodeAgentDto>.NotFound("Agente de IA no encontrado.");
        }
        // Admiten agente los nodos que se ATIENDEN: un paso Task (decide/llena) y una COMPUERTA ATENDIDA
        // (AllowsAssignment/WaitsForHuman, ADR-0068/0072) donde el agente ELIGE la ruta (ADR-0090 ola B).
        // Una compuerta automatica o un evento no se atienden: asignarles agente seria configuracion muerta
        // (para el patron Task->compuerta automatica, el agente va en el Task previo).
        var esCompuertaAtendida = node.NodeType == WorkflowNodeType.ExclusiveGateway && node.AllowsAssignment;
        if (node.NodeType != WorkflowNodeType.Task && !esCompuertaAtendida)
        {
            return WorkflowResult<FlowNodeAgentDto>.Invalid(
                "Solo un paso (Task) o una compuerta ATENDIDA (con 'Permite asignacion') admite agente de IA.");
        }

        // A lo sumo un agente por nodo (indice unico): upsert, igual que SetNodeFormAsync.
        var existing = await _db.WorkflowNodeAgents.FirstOrDefaultAsync(x => x.NodeId == nodeId, cancellationToken);
        if (existing is null)
        {
            existing = new WorkflowNodeAgent
            {
                TenantId = node.TenantId,
                NodeId = nodeId,
                AiAgentId = aiAgentId,
                Autonomy = autonomy
            };
            _db.WorkflowNodeAgents.Add(existing);
        }
        else
        {
            existing.AiAgentId = aiAgentId;
            existing.Autonomy = autonomy;
        }
        await _db.SaveChangesAsync(cancellationToken);

        return WorkflowResult<FlowNodeAgentDto>.Ok(new FlowNodeAgentDto(
            existing.Id, agent.Id, agent.Name, agent.Role, agent.IsActive, autonomy,
            existing.ColmenaClientId, existing.ColmenaSessionKey, existing.VoiceAiAgentId,
            existing.WhatsAppLineId, existing.WhatsAppTemplateName, existing.WhatsAppTemplateLang,
            existing.ColdWindowMinutes,
            existing.ExtraPrompt, existing.CanSendEmail, existing.OnFailure, existing.FailureRetries, existing.FailureRoute,
            existing.WhatsAppTemplateVarsJson, existing.WhatsAppTemplateHeaderMediaUrl,
            existing.VoiceLineId, existing.AllowedChannels,
            existing.MaxVoiceCalls, existing.VoiceRetryMinutes, existing.CallWindowStartHour, existing.CallWindowEndHour));
    }

    public async Task<IReadOnlyList<FlowColmenaClientDto>> ListColmenaClientsAsync(CancellationToken cancellationToken = default)
    {
        // Clientes Colmena del tenant (filtro global); activos primero, como el catalogo de agentes.
        return await _db.DataClients.AsNoTracking()
            .OrderByDescending(c => c.IsActive).ThenBy(c => c.Name)
            .Select(c => new FlowColmenaClientDto(c.Id, c.Name, c.IsActive))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<FlowWhatsAppLineDto>> ListWhatsAppLinesAsync(CancellationToken cancellationToken = default)
    {
        // Lineas WhatsApp del tenant (filtro global); conectadas primero. El nombre visible es el numero o la
        // instancia (lo que exista), suficiente para el selector del editor.
        return await _db.WhatsAppLines.AsNoTracking()
            .OrderByDescending(l => l.Status == WhatsAppLineStatus.Connected).ThenBy(l => l.PhoneNumber)
            .Select(l => new FlowWhatsAppLineDto(
                l.Id,
                l.PhoneNumber ?? l.InstanceName,
                l.Status == WhatsAppLineStatus.Connected))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<FlowVoiceLineDto>> ListVoiceLinesAsync(CancellationToken cancellationToken = default)
    {
        // Lineas de voz del tenant (filtro global); habilitadas primero, luego la por defecto, luego por nombre.
        return await _db.RetellVoiceLines.AsNoTracking()
            .OrderByDescending(l => l.IsEnabled).ThenByDescending(l => l.IsDefault).ThenBy(l => l.Name)
            .Select(l => new FlowVoiceLineDto(l.Id, l.Name, l.IsEnabled, l.IsDefault))
            .ToListAsync(cancellationToken);
    }

    public async Task<WorkflowResult<FlowNodeAgentDto>> SetNodeAgentResourcesAsync(
        Guid nodeId, FlowNodeAgentResourcesInput input, CancellationToken cancellationToken = default)
    {
        var existing = await _db.WorkflowNodeAgents.FirstOrDefaultAsync(x => x.NodeId == nodeId, cancellationToken);
        if (existing is null)
        {
            return WorkflowResult<FlowNodeAgentDto>.Invalid("Primero asigna un agente al nodo.");
        }
        // El filtro global valida tenant: un cliente/agente/linea de otro tenant no existe aqui -> NotFound.
        if (input.ColmenaClientId is Guid cc && !await _db.DataClients.AnyAsync(c => c.Id == cc, cancellationToken))
        {
            return WorkflowResult<FlowNodeAgentDto>.NotFound("Cliente Colmena no encontrado.");
        }
        if (input.VoiceAiAgentId is Guid va && !await _db.AiAgents.AnyAsync(a => a.Id == va, cancellationToken))
        {
            return WorkflowResult<FlowNodeAgentDto>.NotFound("Agente de voz no encontrado.");
        }
        if (input.WhatsAppLineId is Guid wl && !await _db.WhatsAppLines.AnyAsync(l => l.Id == wl, cancellationToken))
        {
            return WorkflowResult<FlowNodeAgentDto>.NotFound("Linea de WhatsApp no encontrada.");
        }
        // Ola 2 (ADR-0190): la linea de voz debe existir en el tenant (filtro global); sin agente de voz es config muerta.
        if (input.VoiceLineId is Guid vl && !await _db.RetellVoiceLines.AnyAsync(l => l.Id == vl, cancellationToken))
        {
            return WorkflowResult<FlowNodeAgentDto>.NotFound("Linea de voz no encontrada.");
        }

        existing.ColmenaClientId = input.ColmenaClientId;
        existing.ColmenaSessionKey = string.IsNullOrWhiteSpace(input.ColmenaSessionKey) ? null : input.ColmenaSessionKey.Trim();
        existing.VoiceAiAgentId = input.VoiceAiAgentId;
        // Ola 2 (ADR-0190): la linea de voz solo tiene sentido con agente de voz; sin agente se limpia para no
        // dejar config muerta (espejo de plantilla/linea de WhatsApp). AllowedChannels: null = todos permitidos.
        existing.VoiceLineId = input.VoiceAiAgentId is null ? null : input.VoiceLineId;
        existing.AllowedChannels = input.AllowedChannels;
        // Ola 3 (ADR-0190): politica de reintento de la llamada. Solo tiene sentido con agente de voz; sin agente se
        // limpia para no dejar config muerta. Tope de intentos acotado a [1,10]; intervalo a [1, 1440] min (24h);
        // horas de ventana a su rango valido (inicio 0-23, fin 1-24). Null = sin auto-reintento / sin ventana.
        if (input.VoiceAiAgentId is null)
        {
            existing.MaxVoiceCalls = null;
            existing.VoiceRetryMinutes = null;
            existing.CallWindowStartHour = null;
            existing.CallWindowEndHour = null;
        }
        else
        {
            existing.MaxVoiceCalls = input.MaxVoiceCalls is int mvc && mvc > 0 ? Math.Clamp(mvc, 1, 10) : null;
            existing.VoiceRetryMinutes = input.VoiceRetryMinutes is int vrm && vrm > 0 ? Math.Clamp(vrm, 1, 1440) : null;
            existing.CallWindowStartHour = input.CallWindowStartHour is int cs ? Math.Clamp(cs, 0, 23) : null;
            existing.CallWindowEndHour = input.CallWindowEndHour is int ce ? Math.Clamp(ce, 1, 24) : null;
            // Ventana invalida (fin <= inicio): se descarta la ventana para no bloquear llamadas por error de captura.
            if (existing.CallWindowStartHour is int s && existing.CallWindowEndHour is int e && e <= s)
            {
                existing.CallWindowStartHour = null;
                existing.CallWindowEndHour = null;
            }
        }
        existing.WhatsAppLineId = input.WhatsAppLineId;
        // La plantilla solo tiene sentido si hay linea; sin linea se limpia para no dejar config muerta.
        existing.WhatsAppTemplateName = input.WhatsAppLineId is null || string.IsNullOrWhiteSpace(input.WhatsAppTemplateName)
            ? null : input.WhatsAppTemplateName.Trim();
        existing.WhatsAppTemplateLang = existing.WhatsAppTemplateName is null || string.IsNullOrWhiteSpace(input.WhatsAppTemplateLang)
            ? null : input.WhatsAppTemplateLang.Trim();
        // Umbral de frio: solo tiene sentido con plantilla (es cuando se usa en frio); si no hay plantilla o el valor
        // no es positivo, se limpia. Tope duro de 30 dias para evitar valores absurdos.
        existing.ColdWindowMinutes = existing.WhatsAppTemplateName is null || input.ColdWindowMinutes is not int cw || cw <= 0
            ? null : Math.Min(cw, 43200);
        // Binding de parametros + archivo del header: solo tienen sentido con plantilla; sin plantilla se limpian.
        existing.WhatsAppTemplateVarsJson = existing.WhatsAppTemplateName is null || string.IsNullOrWhiteSpace(input.WhatsAppTemplateVarsJson)
            ? null : input.WhatsAppTemplateVarsJson.Trim();
        existing.WhatsAppTemplateHeaderMediaUrl = existing.WhatsAppTemplateName is null || string.IsNullOrWhiteSpace(input.WhatsAppTemplateHeaderMediaUrl)
            ? null : input.WhatsAppTemplateHeaderMediaUrl.Trim();
        // ADR-0093: instrucciones por paso + permiso de correo.
        existing.ExtraPrompt = string.IsNullOrWhiteSpace(input.ExtraPrompt) ? null : input.ExtraPrompt.Trim();
        existing.CanSendEmail = input.CanSendEmail;
        // Politica de FALLO: que hacer si el agente no resuelve. La ruta solo se guarda si el modo es TakeRoute;
        // los reintentos solo si es Retry (evita config muerta si luego cambia el modo).
        existing.OnFailure = input.OnFailure;
        existing.FailureRetries = input.OnFailure == WorkflowAgentFailureAction.Retry ? Math.Clamp(input.FailureRetries, 0, 10) : 0;
        existing.FailureRoute = input.OnFailure == WorkflowAgentFailureAction.TakeRoute && !string.IsNullOrWhiteSpace(input.FailureRoute)
            ? input.FailureRoute.Trim() : null;
        await _db.SaveChangesAsync(cancellationToken);

        var agent = await _db.AiAgents.AsNoTracking().FirstAsync(a => a.Id == existing.AiAgentId, cancellationToken);
        return WorkflowResult<FlowNodeAgentDto>.Ok(new FlowNodeAgentDto(
            existing.Id, agent.Id, agent.Name, agent.Role, agent.IsActive, existing.Autonomy,
            existing.ColmenaClientId, existing.ColmenaSessionKey, existing.VoiceAiAgentId,
            existing.WhatsAppLineId, existing.WhatsAppTemplateName, existing.WhatsAppTemplateLang,
            existing.ColdWindowMinutes,
            existing.ExtraPrompt, existing.CanSendEmail, existing.OnFailure, existing.FailureRetries, existing.FailureRoute,
            existing.WhatsAppTemplateVarsJson, existing.WhatsAppTemplateHeaderMediaUrl,
            existing.VoiceLineId, existing.AllowedChannels,
            existing.MaxVoiceCalls, existing.VoiceRetryMinutes, existing.CallWindowStartHour, existing.CallWindowEndHour));
    }

    public async Task<WorkflowResult<bool>> RemoveNodeAgentAsync(Guid nodeId, CancellationToken cancellationToken = default)
    {
        var existing = await _db.WorkflowNodeAgents.FirstOrDefaultAsync(x => x.NodeId == nodeId, cancellationToken);
        if (existing is null)
        {
            return WorkflowResult<bool>.NotFound("El nodo no tiene agente de IA asignado.");
        }
        _db.WorkflowNodeAgents.Remove(existing);
        await _db.SaveChangesAsync(cancellationToken);
        return WorkflowResult<bool>.Ok(true);
    }

    public async Task<WorkflowResult<FlowNodeRuleDto>> AddNodeRuleAsync(Guid nodeId, Guid ruleId, CancellationToken cancellationToken = default)
    {
        var node = await _db.WorkflowNodes.AsNoTracking().FirstOrDefaultAsync(n => n.Id == nodeId, cancellationToken);
        if (node is null)
        {
            return WorkflowResult<FlowNodeRuleDto>.NotFound("Nodo de flujo no encontrado.");
        }
        var rule = await _db.Rules.AsNoTracking().FirstOrDefaultAsync(r => r.Id == ruleId, cancellationToken);
        if (rule is null)
        {
            return WorkflowResult<FlowNodeRuleDto>.NotFound("Regla no encontrada.");
        }
        if (await _db.WorkflowNodeRules.AnyAsync(l => l.WorkflowNodeId == nodeId && l.RuleId == ruleId, cancellationToken))
        {
            return WorkflowResult<FlowNodeRuleDto>.Invalid("La regla ya esta vinculada a este nodo.");
        }
        var maxOrder = await _db.WorkflowNodeRules
            .Where(l => l.WorkflowNodeId == nodeId)
            .MaxAsync(l => (int?)l.SortOrder, cancellationToken) ?? 0;
        var link = new WorkflowNodeRule
        {
            TenantId = node.TenantId,
            WorkflowNodeId = nodeId,
            RuleId = ruleId,
            SortOrder = maxOrder + 1,
            IsAutonomous = true
        };
        _db.WorkflowNodeRules.Add(link);
        await _db.SaveChangesAsync(cancellationToken);
        return WorkflowResult<FlowNodeRuleDto>.Ok(new FlowNodeRuleDto(
            link.Id, rule.Id, rule.Name, rule.VerbName, rule.Status, link.IsAutonomous));
    }

    public async Task<WorkflowResult<bool>> RemoveNodeRuleAsync(Guid linkId, CancellationToken cancellationToken = default)
    {
        var link = await _db.WorkflowNodeRules.FirstOrDefaultAsync(l => l.Id == linkId, cancellationToken);
        if (link is null)
        {
            return WorkflowResult<bool>.NotFound("Vinculo de regla no encontrado.");
        }
        _db.WorkflowNodeRules.Remove(link);
        await _db.SaveChangesAsync(cancellationToken);
        return WorkflowResult<bool>.Ok(true);
    }

    public async Task<WorkflowResult<bool>> SetNodeRuleAutonomousAsync(Guid linkId, bool isAutonomous, CancellationToken cancellationToken = default)
    {
        var link = await _db.WorkflowNodeRules.FirstOrDefaultAsync(l => l.Id == linkId, cancellationToken);
        if (link is null)
        {
            return WorkflowResult<bool>.NotFound("Vinculo de regla no encontrado.");
        }
        link.IsAutonomous = isAutonomous;
        await _db.SaveChangesAsync(cancellationToken);
        return WorkflowResult<bool>.Ok(true);
    }

    // ---- Helpers ----

    private static string EstadoOf(WorkflowDefinition definition)
        => !definition.IsPublished ? EstadoBorrador : definition.IsPaused ? EstadoPausado : EstadoEnMarcha;

    private static string TipoOf(WorkflowNodeType type) => type switch
    {
        WorkflowNodeType.StartEvent => "startEvent",
        WorkflowNodeType.Task => "task",
        WorkflowNodeType.ExclusiveGateway => "exclusiveGateway",
        _ => "endEvent"
    };

    /// <summary>Acepta los nombres BPMN y los alias del prototipo (start/end/gw/task).</summary>
    private static WorkflowNodeType? ParseTipo(string? tipo) => tipo?.Trim().ToLowerInvariant() switch
    {
        "startevent" or "start" => WorkflowNodeType.StartEvent,
        "task" or "danger" => WorkflowNodeType.Task,
        "exclusivegateway" or "gateway" or "gw" => WorkflowNodeType.ExclusiveGateway,
        "endevent" or "end" => WorkflowNodeType.EndEvent,
        _ => null
    };

    private static string? GetString(JsonElement element, string property)
        => element.ValueKind == JsonValueKind.Object
            && element.TryGetProperty(property, out var value)
            && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;

    private static int? GetInt(JsonElement element, string property)
        => element.ValueKind == JsonValueKind.Object
            && element.TryGetProperty(property, out var value)
            && value.ValueKind == JsonValueKind.Number
            ? (int)Math.Round(value.GetDouble())
            : null;

    private static bool? GetBool(JsonElement element, string property)
        => element.ValueKind == JsonValueKind.Object
            && element.TryGetProperty(property, out var value)
            && (value.ValueKind == JsonValueKind.True || value.ValueKind == JsonValueKind.False)
            ? value.GetBoolean()
            : null;

    /// <summary>Lee el origen del asignado (enum por nombre: Policy/InheritStart/InheritPrevious/FormField).</summary>
    private static WorkflowAssigneeSource? GetAssigneeSource(JsonElement element, string property)
        => GetString(element, property) is string s
            && Enum.TryParse<WorkflowAssigneeSource>(s, ignoreCase: true, out var v)
            ? v
            : null;

    private static string DefaultLabel(WorkflowNodeType type) => type switch
    {
        WorkflowNodeType.StartEvent => "Inicio",
        WorkflowNodeType.EndEvent => "Fin",
        WorkflowNodeType.ExclusiveGateway => "?",
        _ => "Nueva tarea"
    };

    private static string NewElementId(WorkflowNodeType type, HashSet<string> used)
    {
        var prefix = type switch
        {
            WorkflowNodeType.StartEvent => "Start_",
            WorkflowNodeType.EndEvent => "End_",
            WorkflowNodeType.ExclusiveGateway => "Gateway_",
            _ => "Task_"
        };
        string candidate;
        do
        {
            candidate = prefix + Guid.NewGuid().ToString("N")[..7];
        } while (!used.Add(candidate));
        return candidate;
    }

    private static string NewFlowId(HashSet<string> used)
    {
        string candidate;
        do
        {
            candidate = "Flow_" + Guid.NewGuid().ToString("N")[..7];
        } while (!used.Add(candidate));
        return candidate;
    }

    private static WorkflowResult<T> Fail<T>(WorkflowResult<bool> error)
        => new(error.Status, default, error.Error);

    private readonly record struct GuardedDefinition(WorkflowDefinition? Definition, WorkflowResult<bool>? Error);

    /// <summary>Carga la definicion y exige que sea BORRADOR (regla del editor, ADR-0022).</summary>
    private async Task<GuardedDefinition> LoadDraftAsync(Guid definitionId, CancellationToken cancellationToken)
    {
        var definition = await _db.WorkflowDefinitions.FirstOrDefaultAsync(d => d.Id == definitionId, cancellationToken);
        if (definition is null)
        {
            return new GuardedDefinition(null, WorkflowResult<bool>.NotFound("Definicion de flujo no encontrada."));
        }
        if (definition.IsArchived)
        {
            return new GuardedDefinition(null, WorkflowResult<bool>.Invalid("La definicion esta archivada."));
        }
        if (definition.IsPublished)
        {
            return new GuardedDefinition(null, WorkflowResult<bool>.Invalid(
                "El grafo de una definicion publicada no se edita: usa la version borrador (EnsureDraft)."));
        }
        return new GuardedDefinition(definition, null);
    }

    private async Task<WorkflowResult<bool>> MutateNodeAsync(
        Guid nodeId, Func<WorkflowNode, string?> mutate, CancellationToken cancellationToken)
    {
        var node = await _db.WorkflowNodes.FirstOrDefaultAsync(n => n.Id == nodeId, cancellationToken);
        if (node is null)
        {
            return WorkflowResult<bool>.NotFound("Nodo de flujo no encontrado.");
        }
        var guarded = await LoadDraftAsync(node.DefinitionId, cancellationToken);
        if (guarded.Error is not null)
        {
            return guarded.Error;
        }
        var error = mutate(node);
        if (error is not null)
        {
            return WorkflowResult<bool>.Invalid(error);
        }

        await using var transaction = await BeginTransactionIfNoneAsync(cancellationToken);
        await RegenerateXmlAsync(guarded.Definition!, cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);
        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }
        return WorkflowResult<bool>.Ok(true);
    }

    /// <summary>
    /// Regenera el BpmnXml de la definicion desde el grafo materializado EN EL CHANGE
    /// TRACKER (incluye altas/bajas pendientes del llamador): process + bpmndi con las
    /// coordenadas actuales, para conservar la portabilidad bpmn.io (ADR-0014/0022).
    /// </summary>
    private async Task RegenerateXmlAsync(WorkflowDefinition definition, CancellationToken cancellationToken)
    {
        // Carga tracked + pendientes locales (Local incluye Added; los Removed ya no estan).
        await _db.WorkflowNodes.Where(n => n.DefinitionId == definition.Id).LoadAsync(cancellationToken);
        await _db.WorkflowEdges.Where(e => e.DefinitionId == definition.Id).LoadAsync(cancellationToken);
        var nodes = _db.WorkflowNodes.Local
            .Where(n => n.DefinitionId == definition.Id)
            .OrderBy(n => n.StepNumber).ThenBy(n => n.BpmnElementId, StringComparer.Ordinal)
            .ToList();
        var edges = _db.WorkflowEdges.Local
            .Where(e => e.DefinitionId == definition.Id)
            .OrderBy(e => e.CreatedAt).ThenBy(e => e.BpmnElementId, StringComparer.Ordinal)
            .ToList();
        // MERGE, no reescritura: se sincroniza SOLO el grafo del motor dentro del XML existente. Antes esto
        // regeneraba el documento entero y borraba todo lo que el motor no modela (objeto de datos, almacen,
        // grupo, subproceso, pool, anotaciones...), que el graficador ahora ofrece para DOCUMENTAR.
        definition.BpmnXml = MergeXml(definition.BpmnXml, definition.ProcessCode, nodes, edges);
    }

    /// <summary>
    /// Serializa el grafo materializado a XML BPMN con DI (asigna BpmnElementId a las
    /// aristas que no tengan, mutandolas). Publico para reuso del seeder (backfill de
    /// definiciones anteriores al layout).
    /// </summary>
    public static string WriteXml(string processCode, IReadOnlyList<WorkflowNode> nodes, IReadOnlyList<WorkflowEdge> edges)
    {
        var (writerNodes, writerEdges) = ToWriterGraph(nodes, edges);
        return BpmnXmlWriter.Write(processCode, writerNodes, writerEdges);
    }

    /// <summary>
    /// Sincroniza el grafo del motor DENTRO del XML existente en vez de regenerarlo: preserva las figuras
    /// que el motor no modela (objeto de datos, almacen, grupo, subproceso, pool, anotaciones), que el
    /// graficador ofrece para DOCUMENTAR el proceso. Cae a <see cref="WriteXml"/> si no hay XML utilizable.
    /// </summary>
    public static string MergeXml(
        string? existingXml, string processCode,
        IReadOnlyList<WorkflowNode> nodes, IReadOnlyList<WorkflowEdge> edges)
    {
        var (writerNodes, writerEdges) = ToWriterGraph(nodes, edges);
        return BpmnXmlMerger.Merge(existingXml, processCode, writerNodes, writerEdges);
    }

    /// <summary>Convierte el grafo materializado (entidades) al modelo del serializador BPMN.</summary>
    private static (List<BpmnWriterNode> Nodes, List<BpmnWriterEdge> Edges) ToWriterGraph(
        IReadOnlyList<WorkflowNode> nodes, IReadOnlyList<WorkflowEdge> edges)
    {
        var byId = nodes.ToDictionary(n => n.Id);
        var used = new HashSet<string>(StringComparer.Ordinal);
        var writerNodes = nodes.Select(n =>
        {
            var (dw, dh) = BpmnXmlWriter.DefaultSize(n.NodeType);
            return new BpmnWriterNode(n.BpmnElementId, n.Name, n.NodeType, n.X, n.Y, n.W ?? dw, n.H ?? dh);
        }).ToList();
        foreach (var edge in edges.Where(e => e.BpmnElementId is not null))
        {
            used.Add(edge.BpmnElementId!);
        }
        var writerEdges = new List<BpmnWriterEdge>();
        foreach (var edge in edges)
        {
            // Aristas heredadas sin id: se les asigna uno estable ANTES de serializar.
            edge.BpmnElementId ??= NewFlowId(used);
            if (!byId.ContainsKey(edge.SourceNodeId) || !byId.ContainsKey(edge.TargetNodeId))
            {
                continue;
            }
            writerEdges.Add(new BpmnWriterEdge(
                edge.BpmnElementId, byId[edge.SourceNodeId].BpmnElementId,
                byId[edge.TargetNodeId].BpmnElementId, edge.Name, edge.ConditionExpression));
        }
        return (writerNodes, writerEdges);
    }

    private async Task<FlowCanvasDto?> BuildCanvasAsync(WorkflowDefinition definition, CancellationToken cancellationToken)
    {
        var nodes = await _db.WorkflowNodes.AsNoTracking()
            .Where(n => n.DefinitionId == definition.Id).OrderBy(n => n.StepNumber)
            .ToListAsync(cancellationToken);
        var edges = await _db.WorkflowEdges.AsNoTracking()
            .Where(e => e.DefinitionId == definition.Id).OrderBy(e => e.CreatedAt)
            .ToListAsync(cancellationToken);
        var nodeIds = nodes.Select(n => n.Id).ToList();

        var forms = await _db.WorkflowNodeForms.AsNoTracking()
            .Where(f => nodeIds.Contains(f.NodeId))
            .Join(_db.FormDefinitions.AsNoTracking(), f => f.DefinitionId, d => d.Id,
                (f, d) => new { f.NodeId, f.SortOrder, f.IsRequired, f.AutoCreateOnArrival, f.RequiredRoutesJson, d.Id, d.Code, d.Title })
            .ToListAsync(cancellationToken);
        // Un nodo puede tener VARIOS formularios: se agrupan en orden.
        var formsByNode = forms
            .GroupBy(f => f.NodeId)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<FlowNodeFormDto>)g
                .OrderBy(x => x.SortOrder)
                .Select(x => new FlowNodeFormDto(x.Id, x.Code, x.Title, x.IsRequired, x.AutoCreateOnArrival, ParseRouteKeys(x.RequiredRoutesJson)))
                .ToList());

        var rules = await _db.WorkflowNodeRules.AsNoTracking()
            .Where(l => nodeIds.Contains(l.WorkflowNodeId))
            .Join(_db.Rules.AsNoTracking(), l => l.RuleId, r => r.Id,
                (l, r) => new { l.WorkflowNodeId, Link = l, Rule = r })
            .ToListAsync(cancellationToken);
        var rulesByNode = rules
            .GroupBy(x => x.WorkflowNodeId)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<FlowNodeRuleDto>)g
                .OrderBy(x => x.Link.SortOrder)
                .Select(x => new FlowNodeRuleDto(
                    x.Link.Id, x.Rule.Id, x.Rule.Name, x.Rule.VerbName, x.Rule.Status, x.Link.IsAutonomous))
                .ToList());

        // Nombre del flujo destino del salto (handoff) por nodo, para mostrarlo en el panel (no en el lienzo).
        var jumpDefIds = nodes.Where(n => n.JumpToDefinitionId is Guid)
            .Select(n => n.JumpToDefinitionId!.Value).Distinct().ToList();
        var jumpNames = jumpDefIds.Count == 0
            ? new Dictionary<Guid, string>()
            : await _db.WorkflowDefinitions.AsNoTracking()
                .Where(d => jumpDefIds.Contains(d.Id))
                .Select(d => new { d.Id, d.Name })
                .ToDictionaryAsync(x => x.Id, x => x.Name, cancellationToken);

        var nodeDtos = nodes.Select(n =>
        {
            var (dw, dh) = BpmnXmlWriter.DefaultSize(n.NodeType);
            var nodeForms = formsByNode.GetValueOrDefault(n.Id) ?? [];
            var firstForm = nodeForms.Count > 0 ? nodeForms[0] : null;
            var jumpName = n.JumpToDefinitionId is Guid jd ? jumpNames.GetValueOrDefault(jd) : null;
            return new FlowCanvasNodeDto(
                n.Id, n.BpmnElementId, n.Name, n.NodeType, n.X, n.Y, n.W ?? dw, n.H ?? dh,
                n.AllowsAssignment, n.RestartNodeId,
                firstForm?.DefinitionId, firstForm?.Code, firstForm?.Title,
                rulesByNode.GetValueOrDefault(n.Id) ?? [],
                n.Color, n.Note, n.NoteOffsetX, n.NoteOffsetY, n.TargetBoardId, n.TargetColumnId, nodeForms,
                n.JumpToDefinitionId, jumpName,
                n.AssigneeSource, n.AssigneeFormFieldCode, n.NotifyJson, n.SlaJson, n.StartDelayJson,
                n.AgentFollowUpJson, n.AgentMaxAsks, n.AgentRouteHandoffJson,
                n.RuntimeLayoutDx, n.RuntimeLayoutDy, n.CloseReason);
        }).ToList();
        var edgeDtos = edges.Select(e => new FlowCanvasEdgeDto(
            e.Id, e.SourceNodeId, e.TargetNodeId, e.BpmnElementId, e.Name, e.ConditionExpression)).ToList();

        return new FlowCanvasDto(
            definition.Id, definition.ProcessCode, definition.Version, definition.Name,
            definition.Category, definition.Description, definition.IsPublished,
            definition.IsPaused, definition.IsArchived, EstadoOf(definition),
            IsEditable: !definition.IsPublished && !definition.IsArchived,
            nodeDtos, edgeDtos,
            AllowTaskReassignment: definition.AllowTaskReassignment,
            ReopenFormsOnRestart: definition.ReopenFormsOnRestart);
    }

    /// <summary>Se une a la transaccion del llamador si ya hay una abierta (null = unida).</summary>
    private async Task<IDbContextTransaction?> BeginTransactionIfNoneAsync(CancellationToken cancellationToken)
        => _db.HasActiveTransaction ? null : await _db.BeginTransactionAsync(cancellationToken);
}
