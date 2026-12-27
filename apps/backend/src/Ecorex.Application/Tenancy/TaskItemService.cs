using System.Text.Json;
using Ecorex.Application.Common;
using Ecorex.Application.Notifications;
using Ecorex.Application.Organization;
using Ecorex.Application.Workflows;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Ecorex.Domain.Rules;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Ecorex.Application.Tenancy;

public sealed class TaskItemService : ITaskItemService
{
    /// <summary>Consecutivo de tareas: codigo "T05" = prefijo "T" con padding 5 ("T00001").</summary>
    public const string SequenceCode = "T05";
    public const string SequencePrefix = "T";
    public const int SequencePadding = 5;

    private const int MaxWorkLogSeconds = 86400;
    private const int RecentActivityLimit = 20;
    private const string ConflictMessage = "La tarea fue modificada por otro usuario. Recarga e intenta de nuevo.";
    private const string ClosedMessage = "La tarea esta cerrada (Closed) y es de solo lectura.";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly IApplicationDbContext _db;
    // ADR-0157 Ola 1 (tajada 3): contexto EF efimero por consulta para las LECTURAS calientes
    // (ListAsync/GetDetailAsync y sus helpers), para no chocar con operaciones concurrentes del
    // circuito Blazor sobre el _db compartido ("A second operation was started on this context").
    // Opcional: en pruebas es null y las lecturas caen al _db (single-threaded, sin circuito).
    // En produccion lo inyecta DI (Scoped, por proveedor, con el mismo ITenantContext -> filtro intacto).
    private readonly IApplicationDbContextFactory? _dbFactory;
    private readonly ITenantContext _tenantContext;
    private readonly ISequenceService _sequences;
    private readonly IWorkflowEngine _workflowEngine;
    private readonly Workflows.ITaskAdvanceGate? _advanceGate;
    private readonly IEmailSender _emailSender;
    private readonly INotificationBroadcaster? _notificationBroadcaster;
    // Ola A3: expande el cargo del nodo -> usuarios candidatos. Con esto el primer paso del flujo
    // nace ASIGNADO (no colgando) y se revalida en servidor que el encargado ocupe ese cargo (D2).
    private readonly INodeAssigneeResolver _nodeAssignees;

    // Para entregar el correo en SEGUNDO PLANO con su PROPIO scope: el IEmailSender es scoped (usa el
    // DbContext para su config), asi que no se puede reusar tras responder (el scope del request se
    // dispone). Opcional: en pruebas es null y el correo se entrega inline (NoOpEmailSender, instantaneo).
    private readonly IServiceScopeFactory? _scopeFactory;

    public TaskItemService(IApplicationDbContext db, ITenantContext tenantContext, ISequenceService sequences,
        IWorkflowEngine workflowEngine, IEmailSender emailSender, INodeAssigneeResolver nodeAssignees,
        INotificationBroadcaster? notificationBroadcaster = null, IServiceScopeFactory? scopeFactory = null,
        IApplicationDbContextFactory? dbFactory = null, Workflows.ITaskAdvanceGate? advanceGate = null)
    {
        _advanceGate = advanceGate;
        _nodeAssignees = nodeAssignees;
        _db = db;
        _tenantContext = tenantContext;
        _sequences = sequences;
        _workflowEngine = workflowEngine;
        _emailSender = emailSender;
        _notificationBroadcaster = notificationBroadcaster;
        _scopeFactory = scopeFactory;
        _dbFactory = dbFactory;
    }

    public async Task<TaskCoreResult<TaskItemDetailDto>> CreateAsync(CreateTaskItemRequest request, Guid actorUserId, string actorName, CancellationToken cancellationToken = default)
    {
        if (_tenantContext.TenantId is not Guid tenantId)
        {
            return TaskCoreResult<TaskItemDetailDto>.Invalid("No hay tenant activo.");
        }
        // El titulo puede venir vacio si el concepto define TituloAuto (se resuelve mas abajo,
        // cuando ya se cargo la subcategoria).
        var title = (request.Title ?? "").Trim();

        // Clasificacion (D1): la tarea se clasifica por concepto (subcategoria) y/o por el
        // ActivityType legacy. Debe venir al menos uno.
        if (request.ActivityTypeId is null && request.SubcategoriaId is null)
        {
            return TaskCoreResult<TaskItemDetailDto>.Invalid("Indica un concepto (subcategoria) o un tipo de actividad.");
        }

        // Validaciones de pertenencia al tenant: el filtro global oculta filas de otros
        // tenants, asi que un id ajeno simplemente "no existe".
        ActivityType? activityType = null;
        if (request.ActivityTypeId is Guid activityTypeId)
        {
            activityType = await _db.ActivityTypes.AsNoTracking()
                .FirstOrDefaultAsync(t => t.Id == activityTypeId, cancellationToken);
            if (activityType is null)
            {
                return TaskCoreResult<TaskItemDetailDto>.Invalid("El tipo de actividad no existe en el tenant.");
            }
            if (activityType.IsArchived)
            {
                return TaskCoreResult<TaskItemDetailDto>.Invalid("El tipo de actividad esta archivado.");
            }
        }

        // Concepto (subcategoria): valida; de el se derivan tablero/columna (Ola 1) y, mas abajo,
        // el arranque de flujo + titulo/detalle automaticos + notificaciones (Ola 2).
        ActividadSubcategoria? subcategoria = null;
        if (request.SubcategoriaId is Guid subcategoriaId)
        {
            subcategoria = await _db.ActividadSubcategorias.AsNoTracking()
                .FirstOrDefaultAsync(s => s.Id == subcategoriaId, cancellationToken);
            if (subcategoria is null)
            {
                return TaskCoreResult<TaskItemDetailDto>.Invalid("El concepto (subcategoria) no existe en el tenant.");
            }
            if (subcategoria.IsArchived)
            {
                return TaskCoreResult<TaskItemDetailDto>.Invalid("El concepto (subcategoria) esta archivado.");
            }
        }

        // Ola 2 (RQ07): titulo y detalle automaticos del concepto cuando el alta no los trae.
        // Soporta tokens basicos (@cliente). Los flags de inicio (IniciaModulo) habilitan esto.
        if (title.Length == 0 && subcategoria?.TituloAuto is { Length: > 0 } tituloAuto)
        {
            title = RenderConceptTemplate(tituloAuto, request).Trim();
        }
        if (title.Length == 0)
        {
            return TaskCoreResult<TaskItemDetailDto>.Invalid("El titulo es obligatorio.");
        }
        var description = Normalize(request.Description)
            ?? (subcategoria?.DetalleAuto is { Length: > 0 } detalleAuto
                ? Normalize(RenderConceptTemplate(detalleAuto, request))
                : null);

        if (request.EntidadId is Guid entidadId
            && !await _db.Entidades.AnyAsync(e => e.Id == entidadId, cancellationToken))
        {
            return TaskCoreResult<TaskItemDetailDto>.Invalid("La entidad (Empresa/Area) no existe en el tenant.");
        }
        if (request.ProjectId is Guid projectId
            && !await _db.Projects.AnyAsync(p => p.Id == projectId, cancellationToken))
        {
            return TaskCoreResult<TaskItemDetailDto>.Invalid("El proyecto no existe en el tenant.");
        }
        // Proyectos P3: el hito debe pertenecer al proyecto indicado.
        if (request.MilestoneId is Guid milestoneId)
        {
            if (request.ProjectId is not Guid milestoneProjectId)
            {
                return TaskCoreResult<TaskItemDetailDto>.Invalid("El hito requiere indicar el proyecto.");
            }
            if (!await _db.ProjectMilestones.AnyAsync(m => m.Id == milestoneId && m.ProjectId == milestoneProjectId, cancellationToken))
            {
                return TaskCoreResult<TaskItemDetailDto>.Invalid("El hito no pertenece al proyecto indicado.");
            }
        }
        TenantUser? assignee = null;
        if (request.AssigneeTenantUserId is Guid assigneeId)
        {
            assignee = await _db.TenantUsers.AsNoTracking()
                .FirstOrDefaultAsync(u => u.Id == assigneeId, cancellationToken);
            if (assignee is null)
            {
                return TaskCoreResult<TaskItemDetailDto>.Invalid("El asignado no pertenece al tenant.");
            }
        }
        var tagIds = (request.TagIds ?? Array.Empty<Guid>()).Distinct().ToList();
        if (tagIds.Count > 0)
        {
            var existing = await _db.TaskItemTags.CountAsync(t => tagIds.Contains(t.Id), cancellationToken);
            if (existing != tagIds.Count)
            {
                return TaskCoreResult<TaskItemDetailDto>.Invalid("Alguna etiqueta no existe en el tenant.");
            }
        }

        // ADR-0020: cuelgue opcional en un tablero de actividades. ColumnId debe pertenecer
        // al BoardId; sin ColumnId se usa la primera columna del tablero.
        Guid? boardId = request.BoardId;
        Guid? columnId = request.ColumnId;
        // Ola 1: si el request no fijo tablero y el concepto tiene uno, se hereda del concepto.
        // Solo el tablero: la columna inicial la resuelve el bloque de abajo (primera columna),
        // NO la TaskBoardColumnId del concepto (que marca "terminado", no el inicio).
        if (boardId is null && subcategoria?.TaskBoardId is Guid conceptBoardId)
        {
            boardId = conceptBoardId;
        }
        if (columnId is not null && boardId is null)
        {
            return TaskCoreResult<TaskItemDetailDto>.Invalid("ColumnId requiere BoardId.");
        }
        if (boardId is Guid targetBoardId)
        {
            var board = await _db.TaskBoards.AsNoTracking()
                .FirstOrDefaultAsync(b => b.Id == targetBoardId, cancellationToken);
            if (board is null || board.Kind != TaskBoardKind.Activities)
            {
                return TaskCoreResult<TaskItemDetailDto>.Invalid("El tablero de actividades no existe en el tenant.");
            }
            if (columnId is Guid targetColumnId)
            {
                if (!await _db.TaskBoardColumns.AnyAsync(c => c.Id == targetColumnId && c.BoardId == targetBoardId, cancellationToken))
                {
                    return TaskCoreResult<TaskItemDetailDto>.Invalid("La columna no pertenece al tablero.");
                }
            }
            else
            {
                columnId = await _db.TaskBoardColumns.AsNoTracking()
                    .Where(c => c.BoardId == targetBoardId)
                    .OrderBy(c => c.SortOrder).ThenBy(c => c.Name)
                    .Select(c => (Guid?)c.Id)
                    .FirstOrDefaultAsync(cancellationToken);
                if (columnId is null)
                {
                    return TaskCoreResult<TaskItemDetailDto>.Invalid("El tablero no tiene columnas.");
                }
            }
        }

        // Fila del consecutivo asegurada ANTES de la transaccion: una carrera de creacion
        // (violacion de unicidad) no debe abortar la transaccion principal (PostgreSQL).
        await _sequences.EnsureSequenceAsync(SequenceCode, cancellationToken);

        // Transaccion atomica: consecutivo + tarea + etiquetas + actividad "creo la tarea".
        await using var transaction = await _db.BeginTransactionAsync(cancellationToken);
        var number = await _sequences.NextAsync(SequenceCode, SequencePrefix, SequencePadding, cancellationToken);

        // Posicion al final de la columna destino (dentro de la transaccion).
        var boardSortOrder = 0;
        if (columnId is Guid placedColumnId)
        {
            boardSortOrder = (await _db.TaskItems
                .Where(t => t.ColumnId == placedColumnId)
                .Select(t => (int?)t.BoardSortOrder)
                .MaxAsync(cancellationToken) ?? -1) + 1;
        }

        var task = new TaskItem
        {
            TenantId = tenantId,
            Number = number,
            Title = title,
            Description = description,
            ActivityTypeId = request.ActivityTypeId,
            SubcategoriaId = request.SubcategoriaId,
            EntidadId = request.EntidadId,
            TerceroId = request.TerceroId,
            Priority = request.Priority,
            // Estado inicial: Pending; Active si nace asignada.
            Status = request.AssigneeTenantUserId is null ? TaskItemStatus.Pending : TaskItemStatus.Active,
            AssigneeTenantUserId = request.AssigneeTenantUserId,
            DueDate = request.DueDate,
            StartDate = request.StartDate,
            BoardId = boardId,
            ColumnId = columnId,
            BoardSortOrder = boardSortOrder,
            // Si nace dentro de una columna, el reloj de "tiempo en columna" arranca ahora.
            ColumnEnteredAt = columnId is null ? null : DateTimeOffset.UtcNow,
            RequesterName = Normalize(request.RequesterName, 200),
            RequesterEmail = Normalize(request.RequesterEmail, 256),
            RequesterPhone = Normalize(request.RequesterPhone, 200),
            RequesterDocument = Normalize(request.RequesterDocument, 60),
            CcEmails = SerializeCcEmails(request.CcEmails),
            ProjectId = request.ProjectId,
            MilestoneId = request.MilestoneId,
            Color = Normalize(request.Color),
            ParentId = request.ParentId,
            SourceTaskId = request.SourceTaskId,
            // ADR-0101 rev.2: conversacion de origen (idempotencia del cierre del agente). Solo la puebla el
            // camino del agente; el alta por wizard u otros modulos la deja en null.
            ConversationId = request.ConversationId
        };
        _db.TaskItems.Add(task);

        foreach (var tagId in tagIds)
        {
            _db.TaskItemTagAssignments.Add(new TaskItemTagAssignment
            {
                TenantId = tenantId,
                TaskItemId = task.Id,
                TagId = tagId
            });
        }

        // Lista de chequeo PRECONFIGURADA del concepto (subcategoria.Chequeo, items separados por ';'):
        // se materializa como items de checklist de la tarea nueva. Antes no se copiaba y la tarea nacia
        // sin la lista que el concepto tenia definida.
        if (subcategoria?.Chequeo is { Length: > 0 } chequeoTemplate)
        {
            var checkOrder = 0;
            foreach (var raw in chequeoTemplate.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                _db.TaskItemChecklistItems.Add(new TaskItemChecklistItem
                {
                    TenantId = tenantId,
                    TaskItemId = task.Id,
                    Text = SurrogateText.SafeTruncate(raw, 500)!,
                    SortOrder = checkOrder++
                });
            }
        }

        _db.TaskItemActivities.Add(BuildActivity(tenantId, task.Id, actorUserId, actorName,
            TaskActivityType.Action, $"creo la tarea {number}"));

        await _db.SaveChangesAsync(cancellationToken);

        // Entrega de notificaciones al CREAR (mismo criterio que AssignAsync, Ola 7): si la tarea NACE
        // asignada se notifica al encargado (in-app + email + badge); y a los destinatarios que el
        // concepto tenga configurados. Las filas in-app quedan dentro de la MISMA transaccion; el email
        // y la difusion SignalR son best-effort tras el commit.
        IReadOnlyList<(Guid Id, string Email)> conceptRecipients = Array.Empty<(Guid, string)>();
        if (assignee is not null)
        {
            _db.TaskItemActivities.Add(BuildActivity(tenantId, task.Id, actorUserId, actorName,
                TaskActivityType.Action, $"notifico a {assignee.Email}: le asignaron la tarea {number}"));
            _db.Notifications.Add(BuildNotification(tenantId, assignee.Id, NotificationKind.TaskAssigned,
                title: $"Te asignaron la tarea {number}",
                body: string.IsNullOrWhiteSpace(title) ? $"Tarea {number}" : title,
                actorName: actorName, relatedTaskItemId: task.Id));
        }
        if (subcategoria is not null)
        {
            conceptRecipients = await AddConceptNotificationAsync(tenantId, task.Id, subcategoria.Id,
                actorUserId, actorName, excludeEmail: assignee?.Email, cancellationToken: cancellationToken);
        }
        if (assignee is not null || conceptRecipients.Count > 0)
        {
            await _db.SaveChangesAsync(cancellationToken);
        }

        // FASE 4 / Ola 2 (ADR-0014): arranca el flujo PUBLICADO del CONCEPTO (preferente) o, si no,
        // del ActivityType legacy, dentro de la MISMA transaccion (el motor detecta la transaccion
        // abierta y se une; un fallo revierte tambien la tarea). El primer paso queda ruteado por
        // cargo y visible en el TABLERO ("mis pendientes") + en el detalle de la tarea (ADR-0038).
        var workflowDefinitionId = subcategoria?.WorkflowDefinitionId ?? activityType?.WorkflowDefinitionId;
        // Los avisos de llegada a pasos se DIFIEREN hasta el commit: corren en otro scope y, antes del commit,
        // no verian la tarea (sin {tarea.*} ni contacto). Si algo falla antes del commit, se descartan.
        // Historia: el hotfix v0.16.435 lo apago por el fallo de "Crear tarea" en Autorizacion compras DIAN
        // (SOLDARCO); la causa real era el DbContext del circuito "envenenado" por un SaveChanges fallido y quedo
        // corregida en v0.16.436 (DbContextHigieneExtensions). El diferido era inocuo alli (sin avisos en el nodo) y
        // se REACTIVA porque el aviso del primer paso (p.ej. el enlace de cotizacion al proveedor, {rfq.enlace})
        // necesita ver la tarea ya guardada.
        _workflowEngine.BeginDeferNotifications();
        try
        {
            if (workflowDefinitionId is Guid wfDefId
                && await _db.WorkflowDefinitions.AnyAsync(
                    d => d.Id == wfDefId && d.IsPublished && !d.IsArchived, cancellationToken))
            {
                var started = await _workflowEngine.StartInstanceAsync(
                    wfDefId, task.Id, actorUserId, actorName, cancellationToken);
                if (started.Status is not (WorkflowEngineStatus.Ok or WorkflowEngineStatus.StuckDetected))
                {
                    await transaction.RollbackAsync(cancellationToken);
                    _workflowEngine.DiscardDeferredNotifications();
                    return TaskCoreResult<TaskItemDetailDto>.Invalid(
                        $"No se pudo iniciar el flujo del concepto/tipo de actividad: {started.Error}");
                }

                // Ola A3: el paso que quedo activo NO debe nacer colgando. Hasta ahora AddStep lo dejaba
                // sin AssignedToTenantUserId y la asignacion se resolvia perezosamente cuando alguien lo
                // "reclamaba"; el candidato no se enteraba de nada. Aqui, en la MISMA transaccion:
                //   1. se revalida en SERVIDOR que el encargado ocupe el cargo del nodo (D2: el flujo
                //      manda; restringir el combo del wizard no basta, un API podria saltarselo);
                //   2. se FIJA el asignado del paso;
                //   3. la notificacion al encargado ya la emitio el bloque de arriba (TaskAssigned).
                var currentStep = task.WorkflowInstanceId is Guid instanceId
                    ? await _db.WorkflowStepHistories
                        .Where(s => s.InstanceId == instanceId
                            && s.IsCurrent
                            && s.Status == WorkflowStepStatus.Pending)
                        .OrderBy(s => s.CreatedAt)
                        .FirstOrDefaultAsync(cancellationToken)
                    : null;

                if (currentStep is not null)
                {
                    var candidates = await _nodeAssignees.ResolveCandidatesAsync(currentStep.NodeId, cancellationToken);
                    var nodeHasCargo = await _db.WorkflowNodePolicies
                        .AnyAsync(p => p.WorkflowNodeId == currentStep.NodeId, cancellationToken);

                    if (assignee is not null && nodeHasCargo && !candidates.Contains(assignee.Id))
                    {
                        // El encargado no ocupa el cargo que dicta el flujo para este paso.
                        await transaction.RollbackAsync(cancellationToken);
                        _workflowEngine.DiscardDeferredNotifications();
                        return TaskCoreResult<TaskItemDetailDto>.Invalid(
                            "El encargado debe ocupar el cargo que el flujo asigna al primer paso.");
                    }

                    if (assignee is not null)
                    {
                        currentStep.AssignedToTenantUserId = assignee.Id;
                        _db.TaskItemActivities.Add(BuildActivity(tenantId, task.Id, actorUserId, actorName,
                            TaskActivityType.Action,
                            $"ruto el primer paso del flujo a {assignee.Email}"));
                        await _db.SaveChangesAsync(cancellationToken);
                    }
                }
            }

            await transaction.CommitAsync(cancellationToken);
        }
        catch
        {
            _workflowEngine.DiscardDeferredNotifications();
            throw;
        }
        // Avisos de llegada del primer paso: DESPUES del commit, para que vean la tarea ya guardada.
        await _workflowEngine.FlushDeferredNotificationsAsync(cancellationToken);

        // Entrega best-effort FUERA de la transaccion: un fallo de SMTP/SignalR no revierte la tarea
        // ya creada (la notificacion in-app ya quedo). El badge en vivo (SignalR) es rapido y se espera;
        // el EMAIL va en SEGUNDO PLANO para NO bloquear el guardado (un SMTP lento colgaba la creacion
        // de la actividad decenas de segundos).
        var pendingEmails = new List<(string To, string Subject, string Html)>();
        if (assignee is not null)
        {
            var taskTitle = string.IsNullOrWhiteSpace(title) ? number : title;
            pendingEmails.Add((assignee.Email, $"Te asignaron la tarea {number}",
                $"Te asignaron la tarea <strong>{number}</strong>: {System.Net.WebUtility.HtmlEncode(taskTitle)}."));
            await BroadcastNotificationAsync(assignee.Id, cancellationToken);
        }
        foreach (var (recipientId, recipientEmail) in conceptRecipients)
        {
            pendingEmails.Add((recipientEmail, $"Nueva actividad del proceso ({number})",
                $"Se registro la actividad <strong>{number}</strong> de un proceso en el que estas configurado como destinatario."));
            await BroadcastNotificationAsync(recipientId, cancellationToken);
        }
        if (await TaskEmailsEnabledAsync(tenantId, cancellationToken)) { DeliverEmailsInBackground(pendingEmails); }

        return TaskCoreResult<TaskItemDetailDto>.Ok((await LoadDetailFreshAsync(task.Id, cancellationToken))!);
    }

    public async Task<TaskCoreResult<TaskItemDetailDto>> CopyAsync(Guid sourceTaskId, Guid actorUserId, string actorName, CancellationToken cancellationToken = default)
    {
        var src = await _db.TaskItems.AsNoTracking().FirstOrDefaultAsync(t => t.Id == sourceTaskId, cancellationToken);
        if (src is null) { return TaskCoreResult<TaskItemDetailDto>.NotFound("La actividad a copiar no existe."); }

        // Etiquetas y checklist (texto, sin marcar) de la actividad ORIGEN: la copia los replica.
        var tagIds = await _db.TaskItemTagAssignments.AsNoTracking()
            .Where(a => a.TaskItemId == sourceTaskId).Select(a => a.TagId).ToListAsync(cancellationToken);
        var sourceChecklist = await _db.TaskItemChecklistItems.AsNoTracking()
            .Where(i => i.TaskItemId == sourceTaskId)
            .OrderBy(i => i.SortOrder).ThenBy(i => i.CreatedAt)
            .Select(i => i.Text).ToListAsync(cancellationToken);

        var copyTitle = "Copia de " + (src.Title ?? string.Empty);
        copyTitle = SurrogateText.SafeTruncate(copyTitle, 300)!;

        // La copia nace como una tarea NUEVA con el mismo "molde": CreateAsync arranca el flujo en su
        // nodo inicial y la ubica en la columna de inicio del tablero del concepto (BoardId/ColumnId nulos).
        // NO se copia asignado ni fechas (avance/planeacion de la original); si el flujo inicial asigna,
        // lo hara al arrancar.
        var request = new CreateTaskItemRequest(
            Title: copyTitle,
            ActivityTypeId: src.ActivityTypeId,
            Description: src.Description,
            Priority: src.Priority,
            RequesterName: src.RequesterName,
            RequesterEmail: src.RequesterEmail,
            RequesterPhone: src.RequesterPhone,
            RequesterDocument: src.RequesterDocument,
            CcEmails: DeserializeCcEmails(src.CcEmails),
            ProjectId: src.ProjectId,
            Color: src.Color,
            TagIds: tagIds.Count > 0 ? tagIds : null,
            SubcategoriaId: src.SubcategoriaId,
            EntidadId: src.EntidadId,
            TerceroId: src.TerceroId,
            MilestoneId: src.MilestoneId,
            // La copia cae en el MISMO tablero de la original (su PRIMERA columna, sin ColumnId): asi
            // aparece junto a ella y no "desaparece" al tablero del concepto. Si la original no tiene
            // tablero, CreateAsync deriva el del concepto (BoardId null).
            BoardId: src.BoardId,
            SourceTaskId: sourceTaskId);

        var created = await CreateAsync(request, actorUserId, actorName, cancellationToken);
        if (!created.IsOk || created.Value is null) { return created; }
        var newId = created.Value.Item.Id;

        // Checklist COPIA FIEL del origen (sin marcar): CreateAsync sembro el del concepto; se reemplaza por
        // el de la actividad origen para reflejar sus items reales (agregados/quitados). Si el origen no tiene
        // checklist, la copia queda sin checklist.
        var seeded = await _db.TaskItemChecklistItems.Where(i => i.TaskItemId == newId).ToListAsync(cancellationToken);
        _db.TaskItemChecklistItems.RemoveRange(seeded);
        var order = 0;
        foreach (var text in sourceChecklist)
        {
            _db.TaskItemChecklistItems.Add(new TaskItemChecklistItem
            {
                TenantId = src.TenantId,
                TaskItemId = newId,
                Text = SurrogateText.SafeTruncate(text, 500)!,
                SortOrder = order++
            });
        }
        // Copiar los FORMULARIOS diligenciados del original: se enlazan a la tarea por Reference == numero
        // (o numero-N en los subformularios). Como la copia tiene numero NUEVO, no ve los del original; se
        // re-apuntan con sus DATOS al numero de la copia. Se crean como BORRADOR con los datos precargados
        // (sin consecutivo de registro ni estado de envio): la copia trae la misma informacion, editable,
        // sin duplicar consecutivos ni disparar reglas on-submit.
        var srcNumber = src.Number;
        var copyNumber = created.Value.Item.Number;
        if (!string.IsNullOrEmpty(srcNumber) && !string.IsNullOrEmpty(copyNumber))
        {
            var srcPrefix = srcNumber + "-";
            // Toma las respuestas ancladas al original (numero o numero-N), SIN exigir IsActive: IsActive es la
            // marca OPCIONAL de "activo por defecto" (ADR-0065) y lo normal en los modulos (COT, etc.) es
            // is_active=false, asi que filtrar por IsActive no copiaba NADA. Se excluyen las anuladas (VoidedAt).
            var allForms = await _db.FormResponses.AsNoTracking()
                .Where(r => r.VoidedAt == null && (r.Reference == srcNumber
                    || (r.Reference != null && r.Reference.StartsWith(srcPrefix))))
                .ToListAsync(cancellationToken);
            // Una respuesta por (DefinitionId, Reference): prefiere la marcada activa y, si ninguna lo esta, la
            // original/mas antigua (misma regla que usa la UI/PDF para elegir la respuesta de la tarea).
            var srcForms = allForms
                .GroupBy(r => (r.DefinitionId, r.Reference))
                .Select(g => g.OrderByDescending(r => r.IsActive).ThenBy(r => r.CreatedAt).First())
                .ToList();
            foreach (var f in srcForms)
            {
                // Re-apunta el Reference al numero de la copia conservando el sufijo "-N" de los subformularios.
                var newRef = f.Reference == srcNumber ? copyNumber : copyNumber + f.Reference![srcNumber.Length..];
                _db.FormResponses.Add(new FormResponse
                {
                    TenantId = f.TenantId,
                    DefinitionId = f.DefinitionId,
                    Reference = newRef,
                    Data = f.Data,
                    IsActive = true,
                    Status = FormResponseStatus.Draft
                });
            }
        }

        // Rastro en la actividad ORIGEN: dejo constancia de que genero una copia.
        _db.TaskItemActivities.Add(BuildActivity(src.TenantId, sourceTaskId, actorUserId, actorName,
            TaskActivityType.Action, $"copio la actividad a {created.Value.Item.Number}"));
        await _db.SaveChangesAsync(cancellationToken);

        var detail = await GetDetailAsync(newId, cancellationToken);
        return detail is null ? created : TaskCoreResult<TaskItemDetailDto>.Ok(detail);
    }

    public async Task<TaskCoreResult<TaskItemDetailDto>> UpdateAsync(Guid taskId, UpdateTaskItemRequest request, Guid actorUserId, string actorName, CancellationToken cancellationToken = default)
    {
        var task = await _db.TaskItems.FirstOrDefaultAsync(t => t.Id == taskId, cancellationToken);
        if (task is null)
        {
            return TaskCoreResult<TaskItemDetailDto>.NotFound("Tarea no encontrada.");
        }
        if (task.Status == TaskItemStatus.Closed)
        {
            return TaskCoreResult<TaskItemDetailDto>.Invalid(ClosedMessage);
        }
        // Token de concurrencia optimista (ADR-0013): token viejo -> conflicto tipado.
        // El ConcurrencyToken de EF cubre ademas la carrera entre esta lectura y el guardado.
        if (task.Version != request.Version)
        {
            return TaskCoreResult<TaskItemDetailDto>.Conflict(ConflictMessage);
        }
        var title = (request.Title ?? task.Title).Trim();
        if (title.Length == 0)
        {
            return TaskCoreResult<TaskItemDetailDto>.Invalid("El titulo es obligatorio.");
        }
        if (request.ActivityTypeId is Guid updActivityTypeId
            && !await _db.ActivityTypes.AnyAsync(t => t.Id == updActivityTypeId, cancellationToken))
        {
            return TaskCoreResult<TaskItemDetailDto>.Invalid("El tipo de actividad no existe en el tenant.");
        }
        if (request.SubcategoriaId is Guid updSubcategoriaId
            && !await _db.ActividadSubcategorias.AnyAsync(s => s.Id == updSubcategoriaId, cancellationToken))
        {
            return TaskCoreResult<TaskItemDetailDto>.Invalid("El concepto (subcategoria) no existe en el tenant.");
        }
        if (request.EntidadId is Guid updEntidadId
            && !await _db.Entidades.AnyAsync(e => e.Id == updEntidadId, cancellationToken))
        {
            return TaskCoreResult<TaskItemDetailDto>.Invalid("La entidad (Empresa/Area) no existe en el tenant.");
        }
        if (request.ProjectId is Guid projectId
            && !await _db.Projects.AnyAsync(p => p.Id == projectId, cancellationToken))
        {
            return TaskCoreResult<TaskItemDetailDto>.Invalid("El proyecto no existe en el tenant.");
        }
        // Proyectos P3: el hito debe pertenecer al proyecto indicado en el request.
        if (request.MilestoneId is Guid updMilestoneId)
        {
            if (request.ProjectId is not Guid updMilestoneProjectId)
            {
                return TaskCoreResult<TaskItemDetailDto>.Invalid("El hito requiere indicar el proyecto.");
            }
            if (!await _db.ProjectMilestones.AnyAsync(m => m.Id == updMilestoneId && m.ProjectId == updMilestoneProjectId, cancellationToken))
            {
                return TaskCoreResult<TaskItemDetailDto>.Invalid("El hito no pertenece al proyecto indicado.");
            }
        }

        task.Title = title;
        task.Description = Normalize(request.Description);
        // null = no tocar la clasificacion existente (Ola 1). El modal (Ola 3) hara la semantica
        // completa (incluido limpiar).
        if (request.ActivityTypeId is not null) { task.ActivityTypeId = request.ActivityTypeId; }
        if (request.SubcategoriaId is not null) { task.SubcategoriaId = request.SubcategoriaId; }
        if (request.EntidadId is not null) { task.EntidadId = request.EntidadId; }
        task.Priority = request.Priority;
        task.DueDate = request.DueDate;
        task.StartDate = request.StartDate;
        task.RequesterName = Normalize(request.RequesterName, 200);
        task.RequesterEmail = Normalize(request.RequesterEmail, 256);
        task.RequesterPhone = Normalize(request.RequesterPhone, 200);
        task.RequesterDocument = Normalize(request.RequesterDocument, 60);
        task.CcEmails = SerializeCcEmails(request.CcEmails);
        task.ProjectId = request.ProjectId;
        // Al reasignar proyecto, el hito sigue el request (coherente con ProjectId reemplazado).
        task.MilestoneId = request.ProjectId is null ? null : request.MilestoneId;
        task.Color = Normalize(request.Color);

        _db.TaskItemActivities.Add(BuildActivity(task.TenantId, task.Id, actorUserId, actorName,
            TaskActivityType.Action, "edito la tarea"));
        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return TaskCoreResult<TaskItemDetailDto>.Conflict(ConflictMessage);
        }
        return TaskCoreResult<TaskItemDetailDto>.Ok((await LoadDetailFreshAsync(taskId, cancellationToken))!);
    }

    public async Task<TaskCoreResult<TaskItemSummaryDto>> ChangeStatusAsync(Guid taskId, TaskItemStatus newStatus, string? reason, Guid actorUserId, string actorName, CancellationToken cancellationToken = default)
    {
        var task = await _db.TaskItems.FirstOrDefaultAsync(t => t.Id == taskId, cancellationToken);
        if (task is null)
        {
            return TaskCoreResult<TaskItemSummaryDto>.NotFound("Tarea no encontrada.");
        }
        if (task.Status == newStatus)
        {
            return TaskCoreResult<TaskItemSummaryDto>.Invalid("La tarea ya esta en ese estado.");
        }
        // Maquina de estados (Ecorex.Domain.Rules): transicion invalida -> error tipado.
        if (!TaskItemStateMachine.CanTransition(task.Status, newStatus))
        {
            return TaskCoreResult<TaskItemSummaryDto>.InvalidTransition(
                $"Transicion invalida: {task.Status} -> {newStatus}.");
        }

        // Terminar la tarea por estado cancela su flujo: los modulos pueden impedirlo (ADR-0267).
        if (newStatus is TaskItemStatus.Closed or TaskItemStatus.Done
            && await CheckAdvanceAsync(Workflows.TaskAdvanceKind.ChangeStatus, task, newStatus.ToString(), reason, actorUserId, cancellationToken) is { } blocked)
        {
            return blocked;
        }

        var previous = task.Status;
        task.Status = newStatus;
        task.ClosedAt = newStatus == TaskItemStatus.Closed ? DateTimeOffset.UtcNow : null;

        var text = $"cambio el estado de {previous} a {newStatus}";
        if (!string.IsNullOrWhiteSpace(reason))
        {
            text += $": {reason.Trim()}";
        }
        _db.TaskItemActivities.Add(BuildActivity(task.TenantId, task.Id, actorUserId, actorName,
            TaskActivityType.Action, text));

        // Al cerrar/completar la tarea por fuera del motor, cancela su flujo en marcha para que no quede
        // como "zombi" (instancia Running + paso vigente) que todo barrido siga tomando (ADR-0150).
        if (newStatus is TaskItemStatus.Closed or TaskItemStatus.Done)
        {
            var cancelados = await Ecorex.Application.Workflows.WorkflowInstanceLifecycle
                .CancelRunningForTaskAsync(_db, task.Id, DateTimeOffset.UtcNow, cancellationToken);
            if (cancelados > 0)
            {
                _db.TaskItemActivities.Add(BuildActivity(task.TenantId, task.Id, actorUserId, actorName,
                    TaskActivityType.Action,
                    $"cancelo el flujo en curso al {(newStatus == TaskItemStatus.Closed ? "cerrar" : "completar")} la tarea"));
            }
        }
        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return TaskCoreResult<TaskItemSummaryDto>.Conflict(ConflictMessage);
        }
        return TaskCoreResult<TaskItemSummaryDto>.Ok(await ToSummaryAsync(_db, task, cancellationToken));
    }

    public async Task<TaskCoreResult<TaskItemSummaryDto>> AssignAsync(Guid taskId, Guid tenantUserId, Guid actorUserId, string actorName, CancellationToken cancellationToken = default)
    {
        var task = await _db.TaskItems.FirstOrDefaultAsync(t => t.Id == taskId, cancellationToken);
        if (task is null)
        {
            return TaskCoreResult<TaskItemSummaryDto>.NotFound("Tarea no encontrada.");
        }
        if (task.Status == TaskItemStatus.Closed)
        {
            return TaskCoreResult<TaskItemSummaryDto>.Invalid(ClosedMessage);
        }
        var assignee = await _db.TenantUsers.AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == tenantUserId, cancellationToken);
        if (assignee is null)
        {
            return TaskCoreResult<TaskItemSummaryDto>.Invalid("El asignado no pertenece al tenant.");
        }

        // Sincronizar con el PASO ACTUAL del flujo: si la tarea nace de un flujo, reasignar el encargado
        // debe reasignar TAMBIEN el paso vigente (antes solo cambiaba el dueno de la tarea y el flujo seguia
        // enrutando al anterior). Misma regla que al crear (D2): si el nodo tiene cargo, el nuevo encargado
        // debe ser candidato de ese cargo; si no, se BLOQUEA. La validacion va ANTES de mutar nada.
        // Opcion "Permitir reasignar el flujo" (ADR-0220): el flujo completo sigue al nuevo encargado (pasos
        // humanos vigentes sin validar cargo + pasos siguientes que heredan del responsable).
        var flowReassign = await Ecorex.Application.Workflows.WorkflowReassignment
            .AllowsAsync(_db, task.WorkflowInstanceId, cancellationToken);
        var currentStep = flowReassign ? null : await ResolveCurrentAssignableStepAsync(task.WorkflowInstanceId, cancellationToken);
        if (flowReassign)
        {
            var moved = await Ecorex.Application.Workflows.WorkflowReassignment
                .ApplyAsync(_db, task.WorkflowInstanceId!.Value, tenantUserId, cancellationToken);
            if (moved is not null)
            {
                _db.TaskItemActivities.Add(BuildActivity(task.TenantId, task.Id, actorUserId, actorName,
                    TaskActivityType.Action,
                    $"reasigno el flujo a {assignee.Email}: {moved} paso(s) vigente(s) y los pasos siguientes que heredan del responsable"));
            }
        }
        if (currentStep is not null)
        {
            var nodeHasCargo = await _db.WorkflowNodePolicies
                .AnyAsync(p => p.WorkflowNodeId == currentStep.NodeId, cancellationToken);
            if (nodeHasCargo)
            {
                var candidates = await _nodeAssignees.ResolveCandidatesAsync(currentStep.NodeId, cancellationToken);
                if (!candidates.Contains(tenantUserId))
                {
                    return TaskCoreResult<TaskItemSummaryDto>.Invalid(
                        "El encargado debe ocupar el cargo que el flujo asigna al paso actual.");
                }
            }
            currentStep.AssignedToTenantUserId = tenantUserId;
            _db.TaskItemActivities.Add(BuildActivity(task.TenantId, task.Id, actorUserId, actorName,
                TaskActivityType.Action, $"reasigno el paso actual del flujo a {assignee.Email}"));
        }

        task.AssigneeTenantUserId = tenantUserId;
        _db.TaskItemActivities.Add(BuildActivity(task.TenantId, task.Id, actorUserId, actorName,
            TaskActivityType.Action, $"asigno la tarea a {assignee.Email}"));
        // Ola 7 (endurecimiento): notificacion al asignar. Ademas de la traza en la historia de la
        // tarea, se ENTREGA una notificacion in-app al encargado (bandeja/campana). La entrega por
        // email con plantilla queda como backlog (el canal existe: IEmailSender).
        _db.TaskItemActivities.Add(BuildActivity(task.TenantId, task.Id, actorUserId, actorName,
            TaskActivityType.Action, $"notifico a {assignee.Email}: le asignaron la tarea {task.Number}"));
        _db.Notifications.Add(BuildNotification(task.TenantId, tenantUserId, NotificationKind.TaskAssigned,
            title: $"Te asignaron la tarea {task.Number}",
            body: string.IsNullOrWhiteSpace(task.Title) ? $"Tarea {task.Number}" : task.Title!,
            actorName: actorName, relatedTaskItemId: task.Id));
        IReadOnlyList<(Guid Id, string Email)> conceptRecipients = Array.Empty<(Guid, string)>();
        if (task.SubcategoriaId is Guid subcategoriaId)
        {
            conceptRecipients = await AddConceptNotificationAsync(task.TenantId, task.Id, subcategoriaId, actorUserId, actorName,
                excludeEmail: assignee.Email, cancellationToken: cancellationToken);
        }
        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return TaskCoreResult<TaskItemSummaryDto>.Conflict(ConflictMessage);
        }

        // #4a: entrega por email en SEGUNDO PLANO (best-effort, FUERA de la transaccion). Si el correo
        // del tenant no esta configurado, IEmailSender devuelve Ok=false sin lanzar; cualquier fallo se
        // ignora (la notificacion in-app ya quedo). Va en background para NO colgar la asignacion con un
        // SMTP lento.
        var taskTitle = string.IsNullOrWhiteSpace(task.Title) ? task.Number : task.Title!;
        var pendingEmails = new List<(string To, string Subject, string Html)>
        {
            (assignee.Email, $"Te asignaron la tarea {task.Number}",
                $"Te asignaron la tarea <strong>{task.Number}</strong>: {System.Net.WebUtility.HtmlEncode(taskTitle)}.")
        };
        foreach (var (_, email) in conceptRecipients)
        {
            pendingEmails.Add((email, $"Nueva actividad del proceso ({task.Number})",
                $"Se registro la actividad <strong>{task.Number}</strong> de un proceso en el que estas configurado como destinatario."));
        }
        if (await TaskEmailsEnabledAsync(task.TenantId, cancellationToken)) { DeliverEmailsInBackground(pendingEmails); }

        // #4b: refresco EN VIVO del badge de la campana (SignalR) para el encargado y los destinatarios
        // del concepto. Best-effort: un fallo de difusion no afecta la asignacion ya persistida.
        await BroadcastNotificationAsync(tenantUserId, cancellationToken);
        foreach (var (id, _) in conceptRecipients)
        {
            await BroadcastNotificationAsync(id, cancellationToken);
        }

        return TaskCoreResult<TaskItemSummaryDto>.Ok(await ToSummaryAsync(_db, task, cancellationToken));
    }

    /// <summary>
    /// #4a: envia una notificacion por email best-effort. No lanza (los errores de SMTP no deben
    /// tumbar la operacion de negocio); si el correo del tenant no esta habilitado no hace nada.
    /// </summary>
    /// <summary>
    /// Entrega los correos de notificacion en SEGUNDO PLANO, sin bloquear la operacion que los dispara
    /// (crear/asignar una actividad). Usa un scope PROPIO porque el IEmailSender es scoped (lee su
    /// config del DbContext) y el del request se dispone al responder. Best-effort: cualquier fallo se
    /// ignora (la notificacion in-app ya quedo). En pruebas (_scopeFactory null) entrega inline con el
    /// sender inyectado (NoOpEmailSender, instantaneo), preservando el comportamiento determinista.
    /// </summary>
    // Carga el detalle en un SCOPE NUEVO (DbContext propio) para no chocar con operaciones concurrentes del
    // circuito Blazor sobre el _db compartido ("A second operation was started on this context"): al crear o
    // asignar, el arranque del flujo y sus broadcasts SignalR pueden estar usando el mismo contexto mientras
    // se recarga el detalle. La tarea ya esta commiteada, asi que una lectura fresca es segura. Sin
    // scopeFactory (tests) cae al _db normal.
    private async Task<TaskItemDetailDto?> LoadDetailFreshAsync(Guid taskId, CancellationToken cancellationToken)
    {
        if (_scopeFactory is null) { return await GetDetailAsync(taskId, cancellationToken); }
        using var scope = _scopeFactory.CreateScope();
        var svc = scope.ServiceProvider.GetRequiredService<ITaskItemService>();
        return await svc.GetDetailAsync(taskId, cancellationToken);
    }

    /// <summary>Toggle por tenant (Tenant.NotifyTaskAssignmentByEmail): apaga SOLO el correo de "tarea asignada" /
    /// "nueva actividad del proceso". La notificacion in-app y el badge en vivo (SignalR) no dependen de esto.
    /// Si no se puede leer, se asume encendido (comportamiento historico).</summary>
    private async Task<bool> TaskEmailsEnabledAsync(Guid tenantId, CancellationToken cancellationToken)
    {
        var flag = await _db.Tenants.AsNoTracking()
            .Where(t => t.Id == tenantId)
            .Select(t => (bool?)t.NotifyTaskAssignmentByEmail)
            .FirstOrDefaultAsync(cancellationToken);
        return flag ?? true;
    }

    private void DeliverEmailsInBackground(IReadOnlyList<(string To, string Subject, string Html)> emails)
    {
        if (emails.Count == 0) { return; }
        if (_scopeFactory is null)
        {
            _ = DeliverEmailsAsync(_emailSender, emails);
            return;
        }
        _ = Task.Run(async () =>
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var sender = scope.ServiceProvider.GetRequiredService<IEmailSender>();
                await DeliverEmailsAsync(sender, emails);
            }
            catch { /* best-effort: fuera del request, no hay a quien reportarle */ }
        });
    }

    private static async Task DeliverEmailsAsync(IEmailSender sender, IReadOnlyList<(string To, string Subject, string Html)> emails)
    {
        foreach (var (to, subject, body) in emails)
        {
            if (string.IsNullOrWhiteSpace(to)) { continue; }
            try
            {
                var html = $"<div style=\"font-family:system-ui,Segoe UI,Arial,sans-serif;font-size:14px;color:#222\">"
                    + $"<p>{body}</p>"
                    + "<p style=\"color:#888;font-size:12px\">ECOREX.tareas - notificacion automatica.</p></div>";
                await sender.SendAsync(to.Trim(), subject, html);
            }
            catch { /* best-effort: un fallo de SMTP no rompe la actividad ya creada/asignada */ }
        }
    }

    /// <summary>#4b: difunde por SignalR que un usuario recibio una notificacion (best-effort, no lanza).</summary>
    private async Task BroadcastNotificationAsync(Guid recipientTenantUserId, CancellationToken cancellationToken)
    {
        if (_notificationBroadcaster is null) { return; }
        try
        {
            await _notificationBroadcaster.NotificationAddedAsync(recipientTenantUserId, cancellationToken);
        }
        catch
        {
            // best-effort: si SignalR falla, la campana igual se actualiza al recargar/navegar.
        }
    }

    /// <summary>
    /// Ola 7: agrega la traza + notificacion in-app a los destinatarios configurados en el concepto
    /// (ActividadSubcategoriaNotificacion), opcionalmente excluyendo un correo (el encargado ya tiene
    /// su propia). No guarda: el llamador hace SaveChanges. Devuelve los correos de los destinatarios
    /// (para la entrega por email best-effort tras el commit, #4a).
    /// </summary>
    private async Task<IReadOnlyList<(Guid Id, string Email)>> AddConceptNotificationAsync(Guid tenantId, Guid taskId, Guid subcategoriaId,
        Guid actorUserId, string actorName, string? excludeEmail = null, CancellationToken cancellationToken = default)
    {
        var recipients = await _db.ActividadSubcategoriaNotificaciones.AsNoTracking()
            .Where(n => n.SubcategoriaId == subcategoriaId)
            .Join(_db.TenantUsers.AsNoTracking(), n => n.TenantUserId, u => u.Id,
                (n, u) => new { u.Id, u.Email })
            .Where(x => excludeEmail == null || x.Email != excludeEmail)
            .OrderBy(x => x.Email)
            .ToListAsync(cancellationToken);
        if (recipients.Count == 0)
        {
            return Array.Empty<(Guid, string)>();
        }
        _db.TaskItemActivities.Add(BuildActivity(tenantId, taskId, actorUserId, actorName,
            TaskActivityType.Action,
            $"notifico a {recipients.Count} usuario(s) del concepto: {string.Join(", ", recipients.Select(r => r.Email))}"));
        // Entrega real in-app: una notificacion por destinatario configurado en el concepto.
        foreach (var r in recipients)
        {
            _db.Notifications.Add(BuildNotification(tenantId, r.Id, NotificationKind.ConceptNotice,
                title: "Nueva actividad del proceso",
                body: "Se registro una actividad de un proceso en el que estas configurado como destinatario.",
                actorName: actorName, relatedTaskItemId: taskId));
        }
        return recipients.Select(r => (r.Id, r.Email)).ToList();
    }

    /// <summary>Construye una notificacion in-app (Ola 7) con TenantId explicito (no hay stamping automatico).</summary>
    private static Notification BuildNotification(Guid tenantId, Guid recipientTenantUserId, NotificationKind kind,
        string title, string body, string? actorName, Guid? relatedTaskItemId)
        => new()
        {
            TenantId = tenantId,
            RecipientTenantUserId = recipientTenantUserId,
            Kind = kind,
            Title = title,
            Body = body,
            LinkRoute = "actividades",
            RelatedTaskItemId = relatedTaskItemId,
            ActorName = string.IsNullOrWhiteSpace(actorName) ? null : actorName.Trim(),
        };

    public async Task<TaskCoreResult<TaskItemSummaryDto>> UnassignAsync(Guid taskId, Guid actorUserId, string actorName, CancellationToken cancellationToken = default)
    {
        var task = await _db.TaskItems.FirstOrDefaultAsync(t => t.Id == taskId, cancellationToken);
        if (task is null)
        {
            return TaskCoreResult<TaskItemSummaryDto>.NotFound("Tarea no encontrada.");
        }
        if (task.Status == TaskItemStatus.Closed)
        {
            return TaskCoreResult<TaskItemSummaryDto>.Invalid(ClosedMessage);
        }
        if (task.AssigneeTenantUserId is null)
        {
            return TaskCoreResult<TaskItemSummaryDto>.Invalid("La tarea no tiene asignado.");
        }

        task.AssigneeTenantUserId = null;
        _db.TaskItemActivities.Add(BuildActivity(task.TenantId, task.Id, actorUserId, actorName,
            TaskActivityType.Action, "quito la asignacion de la tarea"));

        // Sincronizar con el flujo: quitar el encargado devuelve el PASO ACTUAL al grupo (sin asignar), para
        // que lo pueda tomar cualquier candidato de su cargo (bandeja del grupo) en vez de quedar pegado a
        // la persona removida.
        var currentStep = await ResolveCurrentAssignableStepAsync(task.WorkflowInstanceId, cancellationToken);
        if (currentStep is not null && currentStep.AssignedToTenantUserId is not null)
        {
            currentStep.AssignedToTenantUserId = null;
            _db.TaskItemActivities.Add(BuildActivity(task.TenantId, task.Id, actorUserId, actorName,
                TaskActivityType.Action, "devolvio el paso actual del flujo al grupo (sin asignar)"));
        }
        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return TaskCoreResult<TaskItemSummaryDto>.Conflict(ConflictMessage);
        }
        return TaskCoreResult<TaskItemSummaryDto>.Ok(await ToSummaryAsync(_db, task, cancellationToken));
    }

    /// <summary>
    /// Paso VIGENTE (current+Pending) del flujo de la tarea que corresponde reasignar al cambiar el encargado.
    /// En un flujo con VARIOS pasos vigentes en paralelo (p.ej. un paso humano y uno de agente a la vez) se
    /// PREFIERE el paso humano: es el que una persona atiende. Devuelve la entidad RASTREADA (para que el
    /// cambio de asignado se persista con el SaveChanges del llamador), o null si la tarea no tiene flujo o no
    /// hay paso vigente.
    /// </summary>
    private async Task<Domain.Entities.WorkflowStepHistory?> ResolveCurrentAssignableStepAsync(
        Guid? workflowInstanceId, CancellationToken cancellationToken)
    {
        if (workflowInstanceId is not Guid instanceId) { return null; }
        var steps = await _db.WorkflowStepHistories
            .Where(s => s.InstanceId == instanceId && s.IsCurrent && s.Status == WorkflowStepStatus.Pending)
            .OrderBy(s => s.CreatedAt)
            .ToListAsync(cancellationToken);
        if (steps.Count <= 1) { return steps.FirstOrDefault(); }
        // Varios pasos en paralelo: preferir uno que NO sea de agente (el humano).
        var agentNodeIds = await _db.WorkflowNodeAgents.Select(a => a.NodeId).ToListAsync(cancellationToken);
        return steps.FirstOrDefault(s => !agentNodeIds.Contains(s.NodeId)) ?? steps[0];
    }

    /// <summary>Pregunta a los guardas de los modulos (ADR-0267) antes de modificar nada. Null = puede seguir.</summary>
    private async Task<TaskCoreResult<TaskItemSummaryDto>?> CheckAdvanceAsync(
        Workflows.TaskAdvanceKind kind, TaskItem task, string? decision, string? reason, Guid actorUserId, CancellationToken cancellationToken)
    {
        if (_advanceGate is not { HasGuards: true })
        {
            return null;
        }
        var actor = await _db.TenantUsers.AsNoTracking()
            .Where(u => u.PlatformUserId == actorUserId).Select(u => (Guid?)u.Id).FirstOrDefaultAsync(cancellationToken);
        var verdict = await _advanceGate.CheckAsync(new Workflows.TaskAdvanceRequest(
            task.TenantId, task.Id, kind, InstanceId: task.WorkflowInstanceId, Decision: decision, FromColumnId: task.ColumnId,
            ActorTenantUserId: actor, Reason: string.IsNullOrWhiteSpace(reason) ? null : reason.Trim()), cancellationToken);
        return verdict.Outcome switch
        {
            Workflows.TaskAdvanceOutcome.Allow => null,
            Workflows.TaskAdvanceOutcome.RequireReason => TaskCoreResult<TaskItemSummaryDto>.ReasonRequired(verdict.Message!),
            _ => TaskCoreResult<TaskItemSummaryDto>.Invalid(verdict.Message!)
        };
    }

    public async Task<TaskCoreResult<TaskItemSummaryDto>> ArchiveAsync(Guid taskId, Guid actorUserId, string actorName, CancellationToken cancellationToken = default)
    {
        // Archivado = visibilidad (IsArchived), NO transicion de estado: no pasa por
        // TaskItemStateMachine y se permite sobre tareas Closed (caso tipico: limpiar
        // el historial cerrado). Ver decision documentada en ITaskItemService.
        var task = await _db.TaskItems.FirstOrDefaultAsync(t => t.Id == taskId, cancellationToken);
        if (task is null)
        {
            return TaskCoreResult<TaskItemSummaryDto>.NotFound("Tarea no encontrada.");
        }
        if (task.IsArchived)
        {
            return TaskCoreResult<TaskItemSummaryDto>.Invalid("La tarea ya esta archivada.");
        }
        if (await CheckAdvanceAsync(Workflows.TaskAdvanceKind.Archive, task, null, null, actorUserId, cancellationToken) is { } blocked)
        {
            return blocked;
        }

        task.IsArchived = true;
        _db.TaskItemActivities.Add(BuildActivity(task.TenantId, task.Id, actorUserId, actorName,
            TaskActivityType.Action, "archivo la tarea"));

        // Archivar una tarea con flujo a medias dejaba la instancia Running colgada; cancelala para que
        // no la sigan tomando los barridos (ADR-0150).
        var cancelados = await Ecorex.Application.Workflows.WorkflowInstanceLifecycle
            .CancelRunningForTaskAsync(_db, task.Id, DateTimeOffset.UtcNow, cancellationToken);
        if (cancelados > 0)
        {
            _db.TaskItemActivities.Add(BuildActivity(task.TenantId, task.Id, actorUserId, actorName,
                TaskActivityType.Action, "cancelo el flujo en curso al archivar la tarea"));
        }
        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return TaskCoreResult<TaskItemSummaryDto>.Conflict(ConflictMessage);
        }
        return TaskCoreResult<TaskItemSummaryDto>.Ok(await ToSummaryAsync(_db, task, cancellationToken));
    }

    public async Task<TaskCoreResult<TaskItemSummaryDto>> RestoreAsync(Guid taskId, Guid actorUserId, string actorName, CancellationToken cancellationToken = default)
    {
        var task = await _db.TaskItems.FirstOrDefaultAsync(t => t.Id == taskId, cancellationToken);
        if (task is null)
        {
            return TaskCoreResult<TaskItemSummaryDto>.NotFound("Tarea no encontrada.");
        }
        if (!task.IsArchived)
        {
            return TaskCoreResult<TaskItemSummaryDto>.Invalid("La tarea no esta archivada.");
        }

        task.IsArchived = false;
        _db.TaskItemActivities.Add(BuildActivity(task.TenantId, task.Id, actorUserId, actorName,
            TaskActivityType.Action, "restauro la tarea"));
        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return TaskCoreResult<TaskItemSummaryDto>.Conflict(ConflictMessage);
        }
        return TaskCoreResult<TaskItemSummaryDto>.Ok(await ToSummaryAsync(_db, task, cancellationToken));
    }

    public async Task<IReadOnlyList<TaskItemTagDto>> ListTagsAsync(CancellationToken cancellationToken = default)
    {
        await using var lease = _dbFactory?.Create();
        var db = lease ?? _db;
        return await db.TaskItemTags.AsNoTracking()
            .OrderBy(t => t.Name)
            .Select(t => new TaskItemTagDto(t.Id, t.Name, t.Color))
            .ToListAsync(cancellationToken);
    }

    public async Task<TaskCoreResult<TaskItemTagDto>> CreateTagAsync(string name, string? color, CancellationToken cancellationToken = default)
    {
        if (_tenantContext.TenantId is not Guid tenantId)
        {
            return TaskCoreResult<TaskItemTagDto>.Invalid("No hay tenant activo.");
        }
        var trimmed = (name ?? "").Trim();
        if (trimmed.Length == 0)
        {
            return TaskCoreResult<TaskItemTagDto>.Invalid("El nombre de la etiqueta es obligatorio.");
        }
        // El indice unico (TenantId, Name) respalda esta validacion amigable.
        if (await _db.TaskItemTags.AnyAsync(t => t.Name == trimmed, cancellationToken))
        {
            return TaskCoreResult<TaskItemTagDto>.Invalid($"Ya existe la etiqueta '{trimmed}'.");
        }
        var tag = new TaskItemTag { TenantId = tenantId, Name = trimmed, Color = Normalize(color) };
        _db.TaskItemTags.Add(tag);
        await _db.SaveChangesAsync(cancellationToken);
        return TaskCoreResult<TaskItemTagDto>.Ok(new TaskItemTagDto(tag.Id, tag.Name, tag.Color));
    }

    public async Task<int> CountTagUsageAsync(Guid tagId, CancellationToken cancellationToken = default)
    {
        await using var lease = _dbFactory?.Create();
        var db = lease ?? _db;
        return await db.TaskItemTagAssignments.AsNoTracking()
            .CountAsync(a => a.TagId == tagId && !a.TaskItem!.IsArchived, cancellationToken);
    }

    public async Task<TaskCoreResult<bool>> DeleteTagAsync(Guid tagId, CancellationToken cancellationToken = default)
    {
        var tag = await _db.TaskItemTags.FirstOrDefaultAsync(t => t.Id == tagId, cancellationToken);
        if (tag is null)
        {
            return TaskCoreResult<bool>.NotFound("Etiqueta no encontrada.");
        }
        // La etiqueta es un catalogo (lookup), no un agregado de negocio con historia propia: se
        // borra de verdad. La BD limpia en cascada sus asignaciones (task_item_tag_assignments) y
        // las restricciones por columna (task_board_column_tags); no hace falta borrarlas a mano.
        _db.TaskItemTags.Remove(tag);
        await _db.SaveChangesAsync(cancellationToken);
        return TaskCoreResult<bool>.Ok(true);
    }

    public async Task<TaskCoreResult<bool>> AttachTagAsync(Guid taskId, Guid tagId, CancellationToken cancellationToken = default)
    {
        if (_tenantContext.TenantId is not Guid tenantId)
        {
            return TaskCoreResult<bool>.Invalid("No hay tenant activo.");
        }
        var task = await _db.TaskItems.AsNoTracking().FirstOrDefaultAsync(t => t.Id == taskId, cancellationToken);
        if (task is null)
        {
            return TaskCoreResult<bool>.NotFound("Tarea no encontrada.");
        }
        if (!await _db.TaskItemTags.AnyAsync(t => t.Id == tagId, cancellationToken))
        {
            return TaskCoreResult<bool>.NotFound("Etiqueta no encontrada.");
        }
        if (await _db.TaskItemTagAssignments.AnyAsync(a => a.TaskItemId == taskId && a.TagId == tagId, cancellationToken))
        {
            return TaskCoreResult<bool>.Ok(false);
        }
        // Restriccion por columna: si la columna de la tarea acota etiquetas, solo se aceptan las
        // suyas. Se valida AQUI y no solo en la UI: el servicio es el guardian, la pantalla es una
        // conveniencia. Columna sin restriccion (o tarea sin columna) => se permite cualquiera.
        if (task.ColumnId is Guid columnId)
        {
            var permitidas = await _db.TaskBoardColumnTags.AsNoTracking()
                .Where(ct => ct.ColumnId == columnId)
                .Select(ct => ct.TagId)
                .ToListAsync(cancellationToken);
            if (permitidas.Count > 0 && !permitidas.Contains(tagId))
            {
                return TaskCoreResult<bool>.Invalid("Esa etiqueta no esta permitida en la columna actual de la tarea.");
            }
        }
        _db.TaskItemTagAssignments.Add(new TaskItemTagAssignment
        {
            TenantId = tenantId,
            TaskItemId = taskId,
            TagId = tagId
        });
        await _db.SaveChangesAsync(cancellationToken);
        return TaskCoreResult<bool>.Ok(true);
    }

    public async Task<TaskCoreResult<bool>> DetachTagAsync(Guid taskId, Guid tagId, CancellationToken cancellationToken = default)
    {
        var assignment = await _db.TaskItemTagAssignments
            .FirstOrDefaultAsync(a => a.TaskItemId == taskId && a.TagId == tagId, cancellationToken);
        if (assignment is null)
        {
            return TaskCoreResult<bool>.NotFound("La tarea no tiene esa etiqueta.");
        }
        _db.TaskItemTagAssignments.Remove(assignment);
        await _db.SaveChangesAsync(cancellationToken);
        return TaskCoreResult<bool>.Ok(true);
    }

    // ---- Etiquetas permitidas por columna (restriccion) ----

    public async Task<IReadOnlyList<TaskItemTagDto>> ListColumnAllowedTagsAsync(Guid columnId, CancellationToken cancellationToken = default)
    {
        await using var lease = _dbFactory?.Create();
        var db = lease ?? _db;
        // Se ordena por la COLUMNA de la entidad (t.Name) antes de proyectar: ordenar por una
        // propiedad del DTO ya construido tras el Join no es traducible a SQL (crashea la query).
        return await db.TaskBoardColumnTags.AsNoTracking()
            .Where(ct => ct.ColumnId == columnId)
            .Join(db.TaskItemTags.AsNoTracking(), ct => ct.TagId, t => t.Id, (ct, t) => t)
            .OrderBy(t => t.Name)
            .Select(t => new TaskItemTagDto(t.Id, t.Name, t.Color))
            .ToListAsync(cancellationToken);
    }

    public async Task<TaskCoreResult<bool>> SetColumnAllowedTagsAsync(Guid columnId, IReadOnlyList<Guid> tagIds, CancellationToken cancellationToken = default)
    {
        if (_tenantContext.TenantId is not Guid tenantId)
        {
            return TaskCoreResult<bool>.Invalid("No hay tenant activo.");
        }
        var column = await _db.TaskBoardColumns.AsNoTracking().FirstOrDefaultAsync(c => c.Id == columnId, cancellationToken);
        if (column is null)
        {
            return TaskCoreResult<bool>.NotFound("Columna no encontrada.");
        }

        // Solo etiquetas del catalogo del tenant: el filtro global ya acota, pero se comprueba que
        // los ids existan para no guardar referencias muertas.
        var deseadas = tagIds.Distinct().ToList();
        var validas = deseadas.Count == 0
            ? new List<Guid>()
            : await _db.TaskItemTags.AsNoTracking()
                .Where(t => deseadas.Contains(t.Id))
                .Select(t => t.Id)
                .ToListAsync(cancellationToken);
        var validasSet = validas.ToHashSet();

        var actuales = await _db.TaskBoardColumnTags
            .Where(ct => ct.ColumnId == columnId)
            .ToListAsync(cancellationToken);
        var actualesSet = actuales.Select(ct => ct.TagId).ToHashSet();

        // Replace-all diferencial: se quita lo que sobra y se agrega lo que falta (evita reescribir
        // filas que no cambian). Toda la operacion en una transaccion.
        await using var tx = await _db.BeginTransactionAsync(cancellationToken);
        _db.TaskBoardColumnTags.RemoveRange(actuales.Where(ct => !validasSet.Contains(ct.TagId)));
        foreach (var tagId in validasSet.Where(id => !actualesSet.Contains(id)))
        {
            _db.TaskBoardColumnTags.Add(new TaskBoardColumnTag
            {
                TenantId = tenantId,
                ColumnId = columnId,
                TagId = tagId
            });
        }
        await _db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);
        return TaskCoreResult<bool>.Ok(true);
    }

    public async Task<IReadOnlyList<TaskItemTagDto>> ListAssignableTagsForTaskAsync(Guid taskId, CancellationToken cancellationToken = default)
    {
        Guid? columnId;
        await using (var lease = _dbFactory?.Create())
        {
            var db = lease ?? _db;
            columnId = await db.TaskItems.AsNoTracking()
                .Where(t => t.Id == taskId)
                .Select(t => t.ColumnId)
                .FirstOrDefaultAsync(cancellationToken);
        }

        if (columnId is Guid col)
        {
            var permitidas = await ListColumnAllowedTagsAsync(col, cancellationToken);
            // Columna que restringe: solo sus etiquetas. Columna sin restriccion: cae al catalogo.
            if (permitidas.Count > 0) { return permitidas; }
        }
        return await ListTagsAsync(cancellationToken);
    }

    // ---- Checklist (ADR-0020) ----

    public async Task<TaskCoreResult<TaskItemChecklistItemDto>> AddChecklistItemAsync(Guid taskId, string text, Guid actorUserId, string actorName, CancellationToken cancellationToken = default)
    {
        var trimmed = (text ?? "").Trim();
        if (trimmed.Length == 0)
        {
            return TaskCoreResult<TaskItemChecklistItemDto>.Invalid("El texto del item es obligatorio.");
        }
        if (trimmed.Length > 500)
        {
            return TaskCoreResult<TaskItemChecklistItemDto>.Invalid("El texto del item supera 500 caracteres.");
        }
        var task = await _db.TaskItems.AsNoTracking().FirstOrDefaultAsync(t => t.Id == taskId, cancellationToken);
        if (task is null)
        {
            return TaskCoreResult<TaskItemChecklistItemDto>.NotFound("Tarea no encontrada.");
        }
        if (task.Status == TaskItemStatus.Closed)
        {
            return TaskCoreResult<TaskItemChecklistItemDto>.Invalid(ClosedMessage);
        }

        var nextOrder = (await _db.TaskItemChecklistItems
            .Where(i => i.TaskItemId == taskId)
            .Select(i => (int?)i.SortOrder)
            .MaxAsync(cancellationToken) ?? -1) + 1;
        var item = new TaskItemChecklistItem
        {
            TenantId = task.TenantId,
            TaskItemId = taskId,
            Text = trimmed,
            SortOrder = nextOrder
        };
        _db.TaskItemChecklistItems.Add(item);
        await _db.SaveChangesAsync(cancellationToken);
        return TaskCoreResult<TaskItemChecklistItemDto>.Ok(ToChecklistDto(item));
    }

    public async Task<TaskCoreResult<TaskItemChecklistItemDto>> ToggleChecklistItemAsync(Guid checklistItemId, bool isCompleted, Guid? completedByTenantUserId, Guid actorUserId, string actorName, CancellationToken cancellationToken = default)
    {
        var item = await _db.TaskItemChecklistItems
            .FirstOrDefaultAsync(i => i.Id == checklistItemId, cancellationToken);
        if (item is null)
        {
            return TaskCoreResult<TaskItemChecklistItemDto>.NotFound("Item de checklist no encontrado.");
        }
        if (item.IsCompleted == isCompleted)
        {
            return TaskCoreResult<TaskItemChecklistItemDto>.Ok(ToChecklistDto(item));
        }

        item.IsCompleted = isCompleted;
        item.CompletedAt = isCompleted ? DateTimeOffset.UtcNow : null;
        item.CompletedByTenantUserId = isCompleted ? completedByTenantUserId : null;
        if (isCompleted)
        {
            // Solo el COMPLETAR deja traza (desmarcar es correccion, no hito).
            _db.TaskItemActivities.Add(BuildActivity(item.TenantId, item.TaskItemId, actorUserId, actorName,
                TaskActivityType.Action, $"completo el item de checklist '{item.Text}'"));
        }
        await _db.SaveChangesAsync(cancellationToken);
        return TaskCoreResult<TaskItemChecklistItemDto>.Ok(ToChecklistDto(item));
    }

    public async Task<TaskCoreResult<bool>> RemoveChecklistItemAsync(Guid checklistItemId, Guid actorUserId, string actorName, CancellationToken cancellationToken = default)
    {
        var item = await _db.TaskItemChecklistItems
            .FirstOrDefaultAsync(i => i.Id == checklistItemId, cancellationToken);
        if (item is null)
        {
            return TaskCoreResult<bool>.NotFound("Item de checklist no encontrado.");
        }
        _db.TaskItemChecklistItems.Remove(item);
        await _db.SaveChangesAsync(cancellationToken);
        return TaskCoreResult<bool>.Ok(true);
    }

    public async Task<TaskCoreResult<bool>> ReorderChecklistAsync(Guid taskId, IReadOnlyList<Guid> orderedItemIds, Guid actorUserId, string actorName, CancellationToken cancellationToken = default)
    {
        var items = await _db.TaskItemChecklistItems
            .Where(i => i.TaskItemId == taskId)
            .ToListAsync(cancellationToken);
        if (items.Count == 0)
        {
            return TaskCoreResult<bool>.NotFound("La tarea no tiene checklist.");
        }
        for (int i = 0; i < orderedItemIds.Count; i++)
        {
            var item = items.FirstOrDefault(x => x.Id == orderedItemIds[i]);
            if (item is not null) { item.SortOrder = i; }
        }
        await _db.SaveChangesAsync(cancellationToken);
        return TaskCoreResult<bool>.Ok(true);
    }

    // ---- Asignados M:N (ADR-0020) ----

    public async Task<TaskCoreResult<bool>> AddAssigneeAsync(Guid taskId, Guid tenantUserId, Guid actorUserId, string actorName, CancellationToken cancellationToken = default)
    {
        var task = await _db.TaskItems.AsNoTracking().FirstOrDefaultAsync(t => t.Id == taskId, cancellationToken);
        if (task is null)
        {
            return TaskCoreResult<bool>.NotFound("Tarea no encontrada.");
        }
        if (task.Status == TaskItemStatus.Closed)
        {
            return TaskCoreResult<bool>.Invalid(ClosedMessage);
        }
        var member = await _db.TenantUsers.AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == tenantUserId, cancellationToken);
        if (member is null)
        {
            return TaskCoreResult<bool>.Invalid("El asignado no pertenece al tenant.");
        }
        if (await _db.TaskItemAssignments.AnyAsync(a => a.TaskItemId == taskId && a.TenantUserId == tenantUserId, cancellationToken))
        {
            return TaskCoreResult<bool>.Ok(false);
        }

        _db.TaskItemAssignments.Add(new TaskItemAssignment
        {
            TenantId = task.TenantId,
            TaskItemId = taskId,
            TenantUserId = tenantUserId
        });
        _db.TaskItemActivities.Add(BuildActivity(task.TenantId, taskId, actorUserId, actorName,
            TaskActivityType.Action, $"agrego a {member.Email} al equipo de la tarea"));
        await _db.SaveChangesAsync(cancellationToken);
        return TaskCoreResult<bool>.Ok(true);
    }

    public async Task<TaskCoreResult<bool>> RemoveAssigneeAsync(Guid taskId, Guid tenantUserId, Guid actorUserId, string actorName, CancellationToken cancellationToken = default)
    {
        var assignment = await _db.TaskItemAssignments
            .FirstOrDefaultAsync(a => a.TaskItemId == taskId && a.TenantUserId == tenantUserId, cancellationToken);
        if (assignment is null)
        {
            return TaskCoreResult<bool>.NotFound("El usuario no esta asignado a la tarea.");
        }
        var member = await _db.TenantUsers.AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == tenantUserId, cancellationToken);
        _db.TaskItemAssignments.Remove(assignment);
        _db.TaskItemActivities.Add(BuildActivity(assignment.TenantId, taskId, actorUserId, actorName,
            TaskActivityType.Action, $"quito a {member?.Email ?? "un usuario"} del equipo de la tarea"));
        await _db.SaveChangesAsync(cancellationToken);
        return TaskCoreResult<bool>.Ok(true);
    }

    public async Task<TaskCoreResult<TaskItemActivityDto>> AddCommentAsync(Guid taskId, string text, Guid actorUserId, string actorName, CancellationToken cancellationToken = default)
    {
        var trimmed = (text ?? "").Trim();
        if (trimmed.Length == 0)
        {
            return TaskCoreResult<TaskItemActivityDto>.Invalid("El comentario no puede estar vacio.");
        }
        var task = await _db.TaskItems.AsNoTracking().FirstOrDefaultAsync(t => t.Id == taskId, cancellationToken);
        if (task is null)
        {
            return TaskCoreResult<TaskItemActivityDto>.NotFound("Tarea no encontrada.");
        }
        var activity = BuildActivity(task.TenantId, taskId, actorUserId, actorName, TaskActivityType.Comment, trimmed);
        _db.TaskItemActivities.Add(activity);
        await _db.SaveChangesAsync(cancellationToken);
        return TaskCoreResult<TaskItemActivityDto>.Ok(
            new TaskItemActivityDto(activity.Id, activity.Type, activity.ActorName, activity.Text, activity.CreatedAt));
    }

    public async Task<TaskCoreResult<TaskItemAttachmentDto>> AddAttachmentAsync(AddTaskAttachmentRequest request, Guid actorUserId, string actorName, CancellationToken cancellationToken = default)
    {
        var fileName = (request.FileName ?? "").Trim();
        var url = (request.Url ?? "").Trim();
        if (fileName.Length == 0 || url.Length == 0)
        {
            return TaskCoreResult<TaskItemAttachmentDto>.Invalid("Nombre de archivo y URL son obligatorios.");
        }
        var task = await _db.TaskItems.AsNoTracking().FirstOrDefaultAsync(t => t.Id == request.TaskItemId, cancellationToken);
        if (task is null)
        {
            return TaskCoreResult<TaskItemAttachmentDto>.NotFound("Tarea no encontrada.");
        }

        var attachment = new TaskItemAttachment
        {
            TenantId = task.TenantId,
            TaskItemId = request.TaskItemId,
            FileName = fileName,
            Url = url,
            MimeType = Normalize(request.MimeType),
            SizeBytes = request.SizeBytes,
            UploadedBy = actorUserId,
            UploadedByName = actorName
        };
        _db.TaskItemAttachments.Add(attachment);
        _db.TaskItemActivities.Add(BuildActivity(task.TenantId, task.Id, actorUserId, actorName,
            TaskActivityType.Action, $"adjunto el archivo {fileName}"));
        await _db.SaveChangesAsync(cancellationToken);
        return TaskCoreResult<TaskItemAttachmentDto>.Ok(new TaskItemAttachmentDto(
            attachment.Id, attachment.FileName, attachment.Url, attachment.MimeType,
            attachment.SizeBytes, attachment.UploadedByName, attachment.CreatedAt));
    }

    public async Task<TaskCoreResult<bool>> DeleteAttachmentAsync(Guid attachmentId, CancellationToken cancellationToken = default)
    {
        var attachment = await _db.TaskItemAttachments
            .FirstOrDefaultAsync(a => a.Id == attachmentId, cancellationToken);
        if (attachment is null)
        {
            return TaskCoreResult<bool>.NotFound("Adjunto no encontrado.");
        }
        _db.TaskItemAttachments.Remove(attachment);
        await _db.SaveChangesAsync(cancellationToken);
        return TaskCoreResult<bool>.Ok(true);
    }

    public async Task<TaskCoreResult<bool>> MoveAttachmentAsync(Guid attachmentId, string targetTaskNumber, Guid actorUserId, string actorName, CancellationToken cancellationToken = default)
    {
        var number = (targetTaskNumber ?? "").Trim();
        if (number.Length == 0)
        {
            return TaskCoreResult<bool>.Invalid("Indica el numero de la tarea destino (ej. T00451).");
        }
        var attachment = await _db.TaskItemAttachments
            .FirstOrDefaultAsync(a => a.Id == attachmentId, cancellationToken);
        if (attachment is null)
        {
            return TaskCoreResult<bool>.NotFound("Adjunto no encontrado.");
        }
        // Tarea destino por numero (tenant-scoped via filtro global). Comparacion case-insensitive y tolerante al
        // prefijo "T" por si el usuario escribe solo el consecutivo.
        var target = await _db.TaskItems
            .FirstOrDefaultAsync(t => t.Number == number || t.Number == "T" + number, cancellationToken);
        if (target is null)
        {
            return TaskCoreResult<bool>.NotFound($"No se encontro una tarea con el numero {number}.");
        }
        if (target.Id == attachment.TaskItemId)
        {
            return TaskCoreResult<bool>.Invalid("El adjunto ya esta en esa tarea.");
        }
        var origenNumber = await _db.TaskItems.AsNoTracking()
            .Where(t => t.Id == attachment.TaskItemId).Select(t => t.Number).FirstOrDefaultAsync(cancellationToken);

        var origenId = attachment.TaskItemId;
        attachment.TaskItemId = target.Id;
        _db.TaskItemActivities.Add(BuildActivity(target.TenantId, target.Id, actorUserId, actorName,
            TaskActivityType.Action, $"recibio el adjunto {attachment.FileName} movido desde {origenNumber ?? "otra tarea"}"));
        _db.TaskItemActivities.Add(BuildActivity(target.TenantId, origenId, actorUserId, actorName,
            TaskActivityType.Action, $"movio el adjunto {attachment.FileName} a {target.Number}"));
        await _db.SaveChangesAsync(cancellationToken);
        return TaskCoreResult<bool>.Ok(true);
    }

    public async Task<TaskCoreResult<TaskWorkLogDto>> AddWorkLogAsync(AddTaskWorkLogRequest request, Guid actorUserId, string actorName, CancellationToken cancellationToken = default)
    {
        if (request.Seconds <= 0 || request.Seconds > MaxWorkLogSeconds)
        {
            return TaskCoreResult<TaskWorkLogDto>.Invalid(
                $"Los segundos deben estar entre 1 y {MaxWorkLogSeconds} (24 horas).");
        }
        var task = await _db.TaskItems.AsNoTracking().FirstOrDefaultAsync(t => t.Id == request.TaskItemId, cancellationToken);
        if (task is null)
        {
            return TaskCoreResult<TaskWorkLogDto>.NotFound("Tarea no encontrada.");
        }
        if (!await _db.TenantUsers.AnyAsync(u => u.Id == request.TenantUserId, cancellationToken))
        {
            return TaskCoreResult<TaskWorkLogDto>.Invalid("El usuario del worklog no pertenece al tenant.");
        }

        var workLog = new TaskWorkLog
        {
            TenantId = task.TenantId,
            TaskItemId = request.TaskItemId,
            TenantUserId = request.TenantUserId,
            Seconds = request.Seconds,
            Note = Normalize(request.Note),
            Kind = request.Kind,
            LoggedAt = request.LoggedAt ?? DateTimeOffset.UtcNow
        };
        _db.TaskWorkLogs.Add(workLog);
        if (request.LogActivity)
        {
            // La Bitacora es ahora el UNICO historial del tiempo (se quito la lista aparte), asi que la
            // entrada muestra la DURACION real + la nota.
            var s = request.Seconds;
            var dur = s >= 3600 ? $"{s / 3600}h {(s % 3600) / 60:00}m" : s >= 60 ? $"{s / 60}m" : $"{s}s";
            var noteSuffix = string.IsNullOrWhiteSpace(request.Note) ? string.Empty : $": {request.Note.Trim()}";
            _db.TaskItemActivities.Add(BuildActivity(task.TenantId, task.Id, actorUserId, actorName,
                TaskActivityType.Action, $"registro {dur} de trabajo{noteSuffix}"));
        }
        await _db.SaveChangesAsync(cancellationToken);
        return TaskCoreResult<TaskWorkLogDto>.Ok(new TaskWorkLogDto(
            workLog.Id, workLog.TaskItemId, workLog.TenantUserId, workLog.Seconds,
            workLog.Note, workLog.Kind, workLog.LoggedAt));
    }

    public async Task<TaskCoreResult<TaskWorkLogDto>> UpdateWorkLogAsync(UpdateTaskWorkLogRequest request, Guid actorUserId, string actorName, CancellationToken cancellationToken = default)
    {
        if (request.Seconds <= 0 || request.Seconds > MaxWorkLogSeconds)
        {
            return TaskCoreResult<TaskWorkLogDto>.Invalid(
                $"Los segundos deben estar entre 1 y {MaxWorkLogSeconds} (24 horas).");
        }
        var (workLog, status, error) = await WorkLogEditableAsync(request.WorkLogId, actorUserId, cancellationToken);
        if (workLog is null)
        {
            return new TaskCoreResult<TaskWorkLogDto>(status, null, error);
        }
        var before = workLog.Seconds;
        var note = Normalize(request.Note);
        if (before == request.Seconds && note == workLog.Note)
        {
            return TaskCoreResult<TaskWorkLogDto>.Ok(ToDto(workLog));
        }
        workLog.Seconds = request.Seconds;
        workLog.Note = note;
        var noteSuffix = string.IsNullOrWhiteSpace(note) ? string.Empty : $": {note}";
        var detalle = before == request.Seconds
            ? $"corrigio la nota de un registro de {WorkDuration(before)} de trabajo{noteSuffix}"
            : $"corrigio un registro de trabajo de {WorkDuration(before)} a {WorkDuration(request.Seconds)}{noteSuffix}";
        _db.TaskItemActivities.Add(BuildActivity(workLog.TenantId, workLog.TaskItemId, actorUserId, actorName,
            TaskActivityType.Action, detalle));
        await _db.SaveChangesAsync(cancellationToken);
        return TaskCoreResult<TaskWorkLogDto>.Ok(ToDto(workLog));
    }

    public async Task<TaskCoreResult<bool>> DeleteWorkLogAsync(Guid workLogId, Guid actorUserId, string actorName, CancellationToken cancellationToken = default)
    {
        var (workLog, status, error) = await WorkLogEditableAsync(workLogId, actorUserId, cancellationToken);
        if (workLog is null)
        {
            return new TaskCoreResult<bool>(status, false, error);
        }
        // Registro hijo (como adjuntos o checklist): se borra; la Bitacora (inmutable) conserva que se anulo y cuanto era.
        var noteSuffix = string.IsNullOrWhiteSpace(workLog.Note) ? string.Empty : $" ({workLog.Note})";
        _db.TaskItemActivities.Add(BuildActivity(workLog.TenantId, workLog.TaskItemId, actorUserId, actorName,
            TaskActivityType.Action, $"anulo un registro de {WorkDuration(workLog.Seconds)} de trabajo{noteSuffix}"));
        _db.TaskWorkLogs.Remove(workLog);
        await _db.SaveChangesAsync(cancellationToken);
        return TaskCoreResult<bool>.Ok(true);
    }

    /// <summary>
    /// Carga un registro de tiempo si el actor puede corregirlo: quien lo registro o un Owner/Admin del tenant.
    /// NotFound si no existe (el filtro global ya oculta los de otros tenants).
    /// </summary>
    private async Task<(TaskWorkLog? WorkLog, TaskCoreStatus Status, string? Error)> WorkLogEditableAsync(Guid workLogId, Guid actorUserId, CancellationToken cancellationToken)
    {
        var workLog = await _db.TaskWorkLogs.FirstOrDefaultAsync(w => w.Id == workLogId, cancellationToken);
        if (workLog is null)
        {
            return (null, TaskCoreStatus.NotFound, "Registro de tiempo no encontrado.");
        }
        var me = await _db.TenantUsers.AsNoTracking().FirstOrDefaultAsync(u => u.PlatformUserId == actorUserId, cancellationToken);
        if (me is null)
        {
            return (null, TaskCoreStatus.Forbidden, "Tu usuario no pertenece al tenant.");
        }
        if (workLog.TenantUserId != me.Id && me.TenantRole is not (TenantRole.Owner or TenantRole.Admin))
        {
            return (null, TaskCoreStatus.Forbidden, "Solo quien registro el tiempo o un administrador puede corregirlo.");
        }
        var cerrada = await _db.TaskItems.AsNoTracking()
            .AnyAsync(t => t.Id == workLog.TaskItemId && t.Status == TaskItemStatus.Closed, cancellationToken);
        return cerrada
            ? (null, TaskCoreStatus.Invalid, "La tarea esta cerrada: no se pueden corregir sus tiempos.")
            : (workLog, TaskCoreStatus.Ok, null);
    }

    private static TaskWorkLogDto ToDto(TaskWorkLog w) =>
        new(w.Id, w.TaskItemId, w.TenantUserId, w.Seconds, w.Note, w.Kind, w.LoggedAt);

    private static string WorkDuration(int s) =>
        s >= 3600 ? $"{s / 3600}h {(s % 3600) / 60:00}m" : s >= 60 ? $"{s / 60}m" : $"{s}s";

    public async Task<IReadOnlyList<TaskWorkLogDto>> ListWorkLogsAsync(Guid taskId, CancellationToken cancellationToken = default)
    {
        await using var lease = _dbFactory?.Create();
        var db = lease ?? _db;
        return await db.TaskWorkLogs.AsNoTracking()
            .Where(w => w.TaskItemId == taskId)
            .OrderByDescending(w => w.LoggedAt)
            .Select(w => new TaskWorkLogDto(w.Id, w.TaskItemId, w.TenantUserId, w.Seconds, w.Note, w.Kind, w.LoggedAt))
            .ToListAsync(cancellationToken);
    }

    public async Task<long> TotalSecondsAsync(Guid taskId, CancellationToken cancellationToken = default)
    {
        await using var lease = _dbFactory?.Create();
        return await SumSecondsAsync(lease ?? _db, taskId, cancellationToken);
    }

    private static Task<long> SumSecondsAsync(IApplicationDbContext db, Guid taskId, CancellationToken cancellationToken)
        => db.TaskWorkLogs.AsNoTracking()
            .Where(w => w.TaskItemId == taskId)
            .SumAsync(w => (long)w.Seconds, cancellationToken);

    public async Task<PagedResult<TaskItemSummaryDto>> ListAsync(TaskItemListFilter filter, CancellationToken cancellationToken = default)
    {
        var page = Math.Max(1, filter.Page);
        var pageSize = Math.Clamp(filter.PageSize, 1, 200);

        // ADR-0157: lectura caliente de tablero/lista en contexto EF efimero (aislado del _db del circuito).
        await using var lease = _dbFactory?.Create();
        var db = lease ?? _db;

        // Filtros combinables AND, todos via LINQ parametrizado sobre el filtro global de tenant.
        var query = db.TaskItems.AsNoTracking().AsQueryable();
        if (!filter.IncludeArchived)
        {
            query = query.Where(t => !t.IsArchived);
        }
        if (filter.Statuses is { Count: > 0 })
        {
            var statuses = filter.Statuses.ToList();
            query = query.Where(t => statuses.Contains(t.Status));
        }
        if (filter.Priority is TaskPriority priority)
        {
            query = query.Where(t => t.Priority == priority);
        }
        if (filter.AssigneeTenantUserId is Guid assigneeId)
        {
            query = query.Where(t => t.AssigneeTenantUserId == assigneeId);
        }
        if (filter.ActivityTypeId is Guid activityTypeId)
        {
            query = query.Where(t => t.ActivityTypeId == activityTypeId);
        }
        if (filter.SubcategoriaId is Guid filterSubcategoriaId)
        {
            query = query.Where(t => t.SubcategoriaId == filterSubcategoriaId);
        }
        if (filter.EntidadId is Guid filterEntidadId)
        {
            query = query.Where(t => t.EntidadId == filterEntidadId);
        }
        if (filter.ProjectId is Guid projectId)
        {
            query = query.Where(t => t.ProjectId == projectId);
        }
        if (filter.MilestoneId is Guid filterMilestoneId)
        {
            query = query.Where(t => t.MilestoneId == filterMilestoneId);
        }
        if (filter.TagIds is { Count: > 0 })
        {
            var tagIds = filter.TagIds.ToList();
            query = query.Where(t => db.TaskItemTagAssignments.Any(a => a.TaskItemId == t.Id && tagIds.Contains(a.TagId)));
        }
        if (filter.DueFrom is DateTimeOffset dueFrom)
        {
            query = query.Where(t => t.DueDate != null && t.DueDate >= dueFrom);
        }
        if (filter.DueTo is DateTimeOffset dueTo)
        {
            query = query.Where(t => t.DueDate != null && t.DueDate <= dueTo);
        }
        if (!string.IsNullOrWhiteSpace(filter.Text))
        {
            // Busqueda de texto libre a traves de los campos de la tarea: ID (Number), Titulo, Descripcion
            // y los datos del solicitante. ToLower en ambos lados = contains case-insensitive portable
            // (PG es case-sensitive). Traducible en PG y SQL Server.
            var text = filter.Text.Trim().ToLowerInvariant();
            query = query.Where(t =>
                t.Number.ToLower().Contains(text)
                || t.Title.ToLower().Contains(text)
                || (t.Description != null && t.Description.ToLower().Contains(text))
                || (t.RequesterName != null && t.RequesterName.ToLower().Contains(text))
                || (t.RequesterEmail != null && t.RequesterEmail.ToLower().Contains(text))
                || (t.RequesterPhone != null && t.RequesterPhone.ToLower().Contains(text)));
        }

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(t => t.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        var summaries = await ToSummariesAsync(db, items, cancellationToken);
        return new PagedResult<TaskItemSummaryDto>(summaries, total, page, pageSize);
    }

    public async Task<TaskCoreResult<TaskItemDetailDto>> CreateSubtaskAsync(Guid parentId, string title, Guid? assigneeTenantUserId, Guid actorUserId, string actorName, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            return TaskCoreResult<TaskItemDetailDto>.Invalid("El titulo de la subtarea es obligatorio.");
        }
        var parent = await _db.TaskItems.AsNoTracking().FirstOrDefaultAsync(t => t.Id == parentId, cancellationToken);
        if (parent is null) { return TaskCoreResult<TaskItemDetailDto>.NotFound("Tarea padre no encontrada."); }
        if (parent.ParentId is not null) { return TaskCoreResult<TaskItemDetailDto>.Invalid("Una subtarea no puede tener subtareas (un solo nivel)."); }
        if (parent.Status == TaskItemStatus.Closed) { return TaskCoreResult<TaskItemDetailDto>.Invalid("La tarea padre esta cerrada."); }

        // Subtarea = tarea completa colgada del padre, en el MISMO tablero/columna. Se clasifica con
        // el tipo de actividad del padre (o el primero activo); SIN concepto para no arrastrar flujo.
        var activityTypeId = parent.ActivityTypeId
            ?? await _db.ActivityTypes.AsNoTracking()
                .Where(t => !t.IsArchived)
                .OrderBy(t => t.SortOrder).ThenBy(t => t.Category).ThenBy(t => t.Name)
                .Select(t => (Guid?)t.Id)
                .FirstOrDefaultAsync(cancellationToken);
        if (activityTypeId is null) { return TaskCoreResult<TaskItemDetailDto>.Invalid("El tenant no tiene tipos de actividad activos."); }

        return await CreateAsync(new CreateTaskItemRequest(
            Title: title.Trim(),
            ActivityTypeId: activityTypeId,
            AssigneeTenantUserId: assigneeTenantUserId,
            BoardId: parent.BoardId,
            ColumnId: parent.ColumnId,
            ProjectId: parent.ProjectId,
            ParentId: parentId), actorUserId, actorName, cancellationToken);
    }

    public async Task<TaskItemDetailDto?> GetDetailAsync(Guid taskId, CancellationToken cancellationToken = default)
    {
        // ADR-0157: lectura caliente del detalle en contexto EF efimero (aislado del _db del circuito).
        // Los llamadores que escriben antes (SetContactTercero/UpdateCustomFields/Copy) ya hicieron
        // SaveChanges sin transaccion abierta, asi que una lectura fresca ve los datos commiteados.
        await using var lease = _dbFactory?.Create();
        var db = lease ?? _db;

        var task = await db.TaskItems.AsNoTracking().FirstOrDefaultAsync(t => t.Id == taskId, cancellationToken);
        if (task is null) { return null; }

        var summary = await ToSummaryAsync(db, task, cancellationToken);
        var totalSeconds = await SumSecondsAsync(db, taskId, cancellationToken);
        var recentActivity = await db.TaskItemActivities.AsNoTracking()
            .Where(a => a.TaskItemId == taskId)
            .OrderByDescending(a => a.CreatedAt)
            .Take(RecentActivityLimit)
            .Select(a => new TaskItemActivityDto(a.Id, a.Type, a.ActorName, a.Text, a.CreatedAt))
            .ToListAsync(cancellationToken);
        var attachments = await db.TaskItemAttachments.AsNoTracking()
            .Where(a => a.TaskItemId == taskId)
            .OrderByDescending(a => a.CreatedAt)
            .Select(a => new TaskItemAttachmentDto(a.Id, a.FileName, a.Url, a.MimeType, a.SizeBytes, a.UploadedByName, a.CreatedAt))
            .ToListAsync(cancellationToken);
        var checklist = await db.TaskItemChecklistItems.AsNoTracking()
            .Where(i => i.TaskItemId == taskId)
            .OrderBy(i => i.SortOrder).ThenBy(i => i.CreatedAt)
            .Select(i => new TaskItemChecklistItemDto(i.Id, i.TaskItemId, i.Text, i.IsCompleted,
                i.CompletedAt, i.CompletedByTenantUserId, i.SortOrder))
            .ToListAsync(cancellationToken);
        var assignees = await LoadAssigneesAsync(db, taskId, cancellationToken);
        // Subtareas (tareas hijas) de esta tarea, mas antiguas primero.
        var subs = await db.TaskItems.AsNoTracking()
            .Where(t => t.ParentId == taskId && !t.IsArchived)
            .OrderBy(t => t.CreatedAt)
            .ToListAsync(cancellationToken);
        var subtasks = await ToSummariesAsync(db, subs, cancellationToken);
        // Copias generadas desde esta actividad (SourceTaskId == esta), mas antiguas primero.
        var copyEntities = await db.TaskItems.AsNoTracking()
            .Where(t => t.SourceTaskId == taskId && !t.IsArchived)
            .OrderBy(t => t.CreatedAt)
            .ToListAsync(cancellationToken);
        var copies = await ToSummariesAsync(db, copyEntities, cancellationToken);
        // Backlink: si esta actividad ES una copia, numero de la actividad origen.
        var sourceNumber = task.SourceTaskId is Guid srcId
            ? await db.TaskItems.AsNoTracking().Where(t => t.Id == srcId)
                .Select(t => t.Number).FirstOrDefaultAsync(cancellationToken)
            : null;

        return new TaskItemDetailDto(summary, task.Description,
            task.RequesterName, task.RequesterEmail, task.RequesterPhone, task.RequesterDocument,
            DeserializeCcEmails(task.CcEmails), totalSeconds, recentActivity, attachments,
            checklist, assignees, task.CustomFieldsJson, subtasks, copies, task.SourceTaskId, sourceNumber,
            TerceroId: task.TerceroId);
    }

    public async Task<TaskCoreResult<TaskItemDetailDto>> SetContactTerceroAsync(
        Guid taskId, Guid terceroId, Guid actorUserId, string actorName, CancellationToken cancellationToken = default)
    {
        var task = await _db.TaskItems.FirstOrDefaultAsync(t => t.Id == taskId, cancellationToken);
        if (task is null)
        {
            return TaskCoreResult<TaskItemDetailDto>.NotFound("Tarea no encontrada.");
        }
        // Mismo criterio que el resto del detalle: editable mientras no este Cerrada.
        if (task.Status == TaskItemStatus.Closed)
        {
            return TaskCoreResult<TaskItemDetailDto>.Invalid(ClosedMessage);
        }

        // El filtro global por tenant garantiza que el Tercero sea del MISMO tenant que la tarea
        // (una tarea no puede enlazar un contacto de otro tenant por construccion).
        // AsNoTracking: leemos los valores RECIEN guardados por el editor de contacto (TerceroModal ->
        // TerceroService.UpdateAsync commitea en otro contexto). Sin esto, el identity-map del contexto
        // rastreado podria devolver una instancia VIEJA del Tercero (p.ej. cargada en un enlace previo del
        // mismo circuito Blazor), haciendo que el guard de "nada cambio" (abajo) dispare y NO sincronice
        // los campos desnormalizados de vuelta a la tarea.
        var tercero = await _db.Terceros.AsNoTracking().FirstOrDefaultAsync(x => x.Id == terceroId, cancellationToken);
        if (tercero is null)
        {
            return TaskCoreResult<TaskItemDetailDto>.Invalid("El contacto del directorio no existe.");
        }

        // El Tercero es la fuente de verdad: enlaza y vuelca sus 4 datos a los campos de la tarea.
        var newName = Normalize(tercero.Nombre, 200);
        var newEmail = Normalize(tercero.Email, 256);
        var newPhone = Normalize(tercero.Telefono, 200);
        var newDoc = Normalize(tercero.IdValor, 60);

        // OnChanged del modal puede dispararse por sub-acciones (notas, relaciones) sin tocar el contacto:
        // si nada cambia, no se escribe ni se registra actividad (evita ruido en la bitacora).
        if (task.TerceroId == tercero.Id
            && string.Equals(task.RequesterName, newName, StringComparison.Ordinal)
            && string.Equals(task.RequesterEmail, newEmail, StringComparison.Ordinal)
            && string.Equals(task.RequesterPhone, newPhone, StringComparison.Ordinal)
            && string.Equals(task.RequesterDocument, newDoc, StringComparison.Ordinal))
        {
            return TaskCoreResult<TaskItemDetailDto>.Ok((await GetDetailAsync(taskId, cancellationToken))!);
        }

        task.TerceroId = tercero.Id;
        task.RequesterName = newName;
        task.RequesterEmail = newEmail;
        task.RequesterPhone = newPhone;
        task.RequesterDocument = newDoc;

        _db.TaskItemActivities.Add(BuildActivity(task.TenantId, task.Id, actorUserId, actorName,
            TaskActivityType.Action, "vinculo el contacto del directorio"));
        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return TaskCoreResult<TaskItemDetailDto>.Conflict(ConflictMessage);
        }

        return TaskCoreResult<TaskItemDetailDto>.Ok((await GetDetailAsync(taskId, cancellationToken))!);
    }

    public async Task<TaskCoreResult<TaskItemDetailDto>> UpdateCustomFieldsAsync(
        Guid taskId, string? customFieldsJson, Guid actorUserId, string actorName, CancellationToken cancellationToken = default)
    {
        var task = await _db.TaskItems.FirstOrDefaultAsync(t => t.Id == taskId, cancellationToken);
        if (task is null)
        {
            return TaskCoreResult<TaskItemDetailDto>.NotFound("Tarea no encontrada.");
        }
        // Editable mientras la tarea no este Cerrada (mismo criterio que el resto del detalle).
        if (task.Status == TaskItemStatus.Closed)
        {
            return TaskCoreResult<TaskItemDetailDto>.Invalid(ClosedMessage);
        }

        var normalized = string.IsNullOrWhiteSpace(customFieldsJson) ? null : customFieldsJson;
        if (string.Equals(task.CustomFieldsJson, normalized, StringComparison.Ordinal))
        {
            // Sin cambios reales: no se registra actividad ni se toca la fila.
            return TaskCoreResult<TaskItemDetailDto>.Ok((await GetDetailAsync(taskId, cancellationToken))!);
        }

        task.CustomFieldsJson = normalized;
        _db.TaskItemActivities.Add(BuildActivity(task.TenantId, task.Id, actorUserId, actorName,
            TaskActivityType.Action, "actualizo los campos personalizados"));
        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return TaskCoreResult<TaskItemDetailDto>.Conflict(ConflictMessage);
        }
        return TaskCoreResult<TaskItemDetailDto>.Ok((await LoadDetailFreshAsync(taskId, cancellationToken))!);
    }

    // ---- Helpers ----

    // ADR-0157: los helpers de armado de DTO reciben el contexto a usar (el efimero en lecturas,
    // el _db del circuito en escrituras, donde la entidad viene rastreada y recien guardada).
    private async Task<TaskItemSummaryDto> ToSummaryAsync(IApplicationDbContext db, TaskItem task, CancellationToken cancellationToken)
        => (await ToSummariesAsync(db, [task], cancellationToken))[0];

    private async Task<IReadOnlyList<TaskItemSummaryDto>> ToSummariesAsync(IApplicationDbContext db, IReadOnlyList<TaskItem> tasks, CancellationToken cancellationToken)
    {
        if (tasks.Count == 0) { return Array.Empty<TaskItemSummaryDto>(); }

        var taskIds = tasks.Select(t => t.Id).ToList();
        var tagsByTask = (await db.TaskItemTagAssignments.AsNoTracking()
                .Where(a => taskIds.Contains(a.TaskItemId))
                .Join(db.TaskItemTags.AsNoTracking(), a => a.TagId, t => t.Id,
                    (a, t) => new { a.TaskItemId, Tag = new TaskItemTagDto(t.Id, t.Name, t.Color) })
                .ToListAsync(cancellationToken))
            .GroupBy(x => x.TaskItemId)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<TaskItemTagDto>)g.Select(x => x.Tag).OrderBy(t => t.Name).ToList());

        var activityTypeIds = tasks.Where(t => t.ActivityTypeId.HasValue)
            .Select(t => t.ActivityTypeId!.Value).Distinct().ToList();
        var activityTypeNames = await db.ActivityTypes.AsNoTracking()
            .Where(t => activityTypeIds.Contains(t.Id))
            .ToDictionaryAsync(t => t.Id, t => $"{t.Category}/{t.Name}", cancellationToken);

        var subcategoriaIds = tasks.Where(t => t.SubcategoriaId.HasValue)
            .Select(t => t.SubcategoriaId!.Value).Distinct().ToList();
        var subcategoriaNames = subcategoriaIds.Count == 0
            ? new Dictionary<Guid, string>()
            : await db.ActividadSubcategorias.AsNoTracking()
                .Where(s => subcategoriaIds.Contains(s.Id))
                .ToDictionaryAsync(s => s.Id, s => s.Nombre, cancellationToken);

        // Proyectos P3: nombre del hito enlazado (para las tarjetas del tablero).
        var milestoneIds = tasks.Where(t => t.MilestoneId.HasValue)
            .Select(t => t.MilestoneId!.Value).Distinct().ToList();
        var milestoneNames = milestoneIds.Count == 0
            ? new Dictionary<Guid, string>()
            : await db.ProjectMilestones.AsNoTracking()
                .Where(m => milestoneIds.Contains(m.Id))
                .ToDictionaryAsync(m => m.Id, m => m.Name, cancellationToken);

        // Subtareas: numero de la tarea padre (para el indicador de subtarea).
        var parentIds = tasks.Where(t => t.ParentId.HasValue).Select(t => t.ParentId!.Value).Distinct().ToList();
        var parentNumbers = parentIds.Count == 0
            ? new Dictionary<Guid, string>()
            : await db.TaskItems.AsNoTracking()
                .Where(p => parentIds.Contains(p.Id))
                .ToDictionaryAsync(p => p.Id, p => p.Number, cancellationToken);

        return tasks.Select(t => new TaskItemSummaryDto(
            t.Id, t.Number, t.Title, t.ActivityTypeId,
            t.ActivityTypeId is Guid atid && activityTypeNames.TryGetValue(atid, out var name) ? name : null,
            t.Priority, t.Status, t.AssigneeTenantUserId, t.DueDate, t.ProjectId, t.Color,
            t.IsArchived, t.ClosedAt, t.Version, t.CreatedAt,
            tagsByTask.TryGetValue(t.Id, out var tags) ? tags : Array.Empty<TaskItemTagDto>(),
            t.StartDate, t.BoardId, t.ColumnId,
            t.SubcategoriaId,
            t.SubcategoriaId is Guid scid && subcategoriaNames.TryGetValue(scid, out var scname) ? scname : null,
            t.EntidadId,
            t.MilestoneId,
            t.MilestoneId is Guid msid && milestoneNames.TryGetValue(msid, out var msname) ? msname : null,
            t.ParentId,
            t.ParentId is Guid pid && parentNumbers.TryGetValue(pid, out var pnum) ? pnum : null,
            t.CloseReason)).ToList();
    }

    /// <summary>Equipo asignado (M:N, ADR-0020) con iniciales para los avatares.</summary>
    private async Task<IReadOnlyList<TaskItemAssigneeDto>> LoadAssigneesAsync(IApplicationDbContext db, Guid taskId, CancellationToken cancellationToken)
    {
        var rows = await db.TaskItemAssignments.AsNoTracking()
            .Where(a => a.TaskItemId == taskId)
            .Join(db.TenantUsers.AsNoTracking(), a => a.TenantUserId, u => u.Id,
                (a, u) => new { u.Id, u.Email, u.PlatformUserId })
            .ToListAsync(cancellationToken);
        if (rows.Count == 0) { return Array.Empty<TaskItemAssigneeDto>(); }

        var platformIds = rows.Select(r => r.PlatformUserId).Distinct().ToList();
        var displayNames = await db.PlatformUsers.AsNoTracking().IgnoreQueryFilters()
            .Where(p => platformIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, p => p.DisplayName ?? p.Email, cancellationToken);
        return rows.Select(r =>
        {
            var name = displayNames.TryGetValue(r.PlatformUserId, out var n) ? n : r.Email;
            return new TaskItemAssigneeDto(r.Id, MemberInitials.From(name), name);
        }).OrderBy(a => a.DisplayName).ToList();
    }

    private static TaskItemChecklistItemDto ToChecklistDto(TaskItemChecklistItem item)
        => new(item.Id, item.TaskItemId, item.Text, item.IsCompleted,
            item.CompletedAt, item.CompletedByTenantUserId, item.SortOrder);

    private static TaskItemActivity BuildActivity(Guid tenantId, Guid taskItemId, Guid? actorUserId, string actorName, TaskActivityType type, string text)
        => new()
        {
            TenantId = tenantId,
            TaskItemId = taskItemId,
            Type = type,
            ActorUserId = actorUserId,
            ActorName = string.IsNullOrWhiteSpace(actorName) ? "Sistema" : actorName.Trim(),
            Text = text
        };

    private static string? SerializeCcEmails(IReadOnlyList<string>? emails)
    {
        var cleaned = (emails ?? Array.Empty<string>())
            .Select(e => (e ?? "").Trim())
            .Where(e => e.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        return cleaned.Count == 0 ? null : JsonSerializer.Serialize(cleaned, JsonOptions);
    }

    private static IReadOnlyList<string> DeserializeCcEmails(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) { return Array.Empty<string>(); }
        try
        {
            return JsonSerializer.Deserialize<List<string>>(json, JsonOptions) ?? [];
        }
        catch (JsonException)
        {
            return Array.Empty<string>();
        }
    }

    private static string? Normalize(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    /// <summary>Normaliza y RECORTA a la longitud maxima de la columna: guard defensivo para que un
    /// valor largo (p.ej. varios telefonos pegados en el campo de contacto) nunca haga fallar el guardado.</summary>
    private static string? Normalize(string? value, int maxLength)
    {
        var v = Normalize(value);
        return v is not null && v.Length > maxLength ? v[..maxLength] : v;
    }

    /// <summary>
    /// Renderiza una plantilla de concepto (TituloAuto/DetalleAuto, RQ07) con tokens basicos.
    /// Hoy solo resuelve <c>@cliente</c> (por el solicitante del request); los tokens no resueltos
    /// quedan literales. El set completo de tokens (fecha, entidad, etc.) llega con el modal (Ola 3).
    /// </summary>
    private static string RenderConceptTemplate(string template, CreateTaskItemRequest request)
    {
        var cliente = (request.RequesterName ?? "").Trim();
        var rendered = template.Replace("@cliente", cliente, StringComparison.OrdinalIgnoreCase);

        // Si el token quedo vacio (p.ej. el arranque form-first no captura el cliente), la plantilla
        // "Requerimiento infra - @cliente" dejaria un separador colgando: "Requerimiento infra - ".
        // Se limpia el borde para que el titulo no nazca roto.
        return cliente.Length == 0 ? rendered.Trim().TrimEnd('-', ':', '|', ',', ' ').TrimEnd() : rendered;
    }
}
