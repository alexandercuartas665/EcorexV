using System.Text.Json;
using Ecorex.Application.Common;
using Ecorex.Application.Tenancy;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Ecorex.Application.Tests;

/// <summary>
/// Tests de la WHITELIST DURA de tableros por agente en <see cref="TasksToolset"/> (crear_tarea /
/// listar_tableros). La whitelist llega por <see cref="AiToolRunContext"/> (la inyecta el motor de
/// inferencia desde AiAgent.AllowedBoardIdsJson). Semantica: null/vacio = SIN restriccion (todos los
/// tableros del tenant), 1+ ids = SOLO esos. Con exactamente 1 permitido, un nombre ausente o que no
/// calza cae al unico permitido. Corre sobre EF InMemory con solo las entidades que el toolset toca.
/// </summary>
public class TasksToolsetBoardWhitelistTests
{
    private static readonly Guid Tenant = Guid.NewGuid();
    private static readonly Guid BoardA = Guid.NewGuid();
    private static readonly Guid BoardB = Guid.NewGuid();
    private static readonly Guid BoardC = Guid.NewGuid();

    private sealed class InnerDb(DbContextOptions<InnerDb> options) : DbContext(options)
    {
        public DbSet<TaskBoard> TaskBoards => Set<TaskBoard>();
        public DbSet<ActivityType> ActivityTypes => Set<ActivityType>();
        public DbSet<Asesor> Asesores => Set<Asesor>();
        public DbSet<TaskItemAttachment> TaskItemAttachments => Set<TaskItemAttachment>();
        public DbSet<Message> Messages => Set<Message>();
        public DbSet<TaskItem> TaskItems => Set<TaskItem>();
        public DbSet<Conversation> Conversations => Set<Conversation>();
        // ADR-0163: casos_del_cliente / anotar_caso leen el Directorio y la ultima anotacion.
        public DbSet<Tercero> Terceros => Set<Tercero>();
        public DbSet<TaskItemActivity> TaskItemActivities => Set<TaskItemActivity>();

        protected override void OnModelCreating(ModelBuilder b)
        {
            b.Entity<Tercero>(e =>
            {
                e.Ignore(x => x.Empresa); e.Ignore(x => x.Contactos); e.Ignore(x => x.Categorias);
                e.Ignore(x => x.VendedorAsesor); e.Ignore(x => x.BolsaColumna);
            });
            b.Entity<TaskItemActivity>().Ignore(x => x.TaskItem);
            b.Entity<ActivityType>().Ignore(x => x.WorkflowDefinition);
            b.Entity<Asesor>().Ignore(x => x.TenantUser);
            b.Entity<TaskItemAttachment>().Ignore(x => x.TaskItem);
            b.Entity<Message>().Ignore(x => x.Conversation);
            // Idempotencia (ADR-0101): el helper consulta TaskItems. Solo escalares (sin navegaciones).
            b.Entity<TaskItem>(e =>
            {
                e.Ignore(x => x.ActivityType); e.Ignore(x => x.Subcategoria); e.Ignore(x => x.Entidad);
                e.Ignore(x => x.AssigneeTenantUser); e.Ignore(x => x.Board); e.Ignore(x => x.Column);
                e.Ignore(x => x.Project); e.Ignore(x => x.Milestone); e.Ignore(x => x.WorkflowInstance);
                e.Ignore(x => x.Parent); e.Ignore(x => x.SourceTask);
            });
        }
    }

    private sealed class FakeTenant : ITenantContext
    {
        public Guid? TenantId => Tenant;
        public Guid? UserId => null;
    }

    // Stubs de las dependencias de reenviar_documento: estos tests solo ejercitan crear_tarea/listar_tableros,
    // nunca reenviar, asi que no se llaman.
    private sealed class FakeQuoteDoc : Ecorex.Application.Forms.IQuoteDocumentRenderer
    {
        public Task<Ecorex.Application.Forms.QuoteDocument?> RenderResponsePdfAsync(
            Guid responseId, Guid? templateId = null, CancellationToken cancellationToken = default)
            => Task.FromResult<Ecorex.Application.Forms.QuoteDocument?>(null);
    }

    private sealed class FakeSender : Ecorex.Application.Notifications.INotificationChannelSender
    {
        public Task<bool> SendEmailAsync(string toEmail, string subject, string htmlBody, CancellationToken cancellationToken = default)
            => Task.FromResult(false);
        public Task<Ecorex.Application.Notifications.WhatsAppSendOutcome> SendWhatsAppTemplateAsync(Guid lineId, string phone, string templateName, string? language,
            IReadOnlyDictionary<string, string> tokens, Guid actorUserId,
            string? attachmentBase64 = null, string? attachmentMime = null, string? attachmentFileName = null,
            string? headerMediaTypeOverride = null, string? headerMediaUrlOverride = null, string? headerMediaFileNameOverride = null,
            IReadOnlyDictionary<string, string>? decisionLinksByButtonLabel = null, CancellationToken cancellationToken = default)
            => Task.FromResult(new Ecorex.Application.Notifications.WhatsAppSendOutcome(false, "stub"));
        public Task<bool> SendWhatsAppGroupAsync(Guid lineId, string groupJid, string text, Guid actorUserId, CancellationToken cancellationToken = default)
            => Task.FromResult(false);
        public Task<bool> SendWhatsAppDocumentAsync(Guid lineId, string phone, string base64, string? mimeType, string? fileName,
            string? caption, Guid actorUserId, CancellationToken cancellationToken = default)
            => Task.FromResult(false);
        public Task<bool> SendTelegramAsync(string chatId, string text, CancellationToken cancellationToken = default)
            => Task.FromResult(false);
    }

    // ITaskItemService de mentira: captura el BoardId con el que se pidio crear y devuelve Ok.
    private sealed class FakeTasks : ITaskItemService
    {
        public Guid? LastBoardId { get; private set; }
        public CreateTaskItemRequest? LastRequest { get; private set; }
        public int CreateCalls { get; private set; }

        public Task<TaskCoreResult<TaskItemDetailDto>> CreateAsync(CreateTaskItemRequest request, Guid actorUserId, string actorName, CancellationToken cancellationToken = default)
        {
            LastBoardId = request.BoardId;
            LastRequest = request;
            CreateCalls++;
            var item = new TaskItemSummaryDto(
                Guid.NewGuid(), "T-1", request.Title, request.ActivityTypeId, null,
                request.Priority, TaskItemStatus.Pending, request.AssigneeTenantUserId,
                request.DueDate, null, null, false, null, 1, DateTimeOffset.UtcNow,
                Array.Empty<TaskItemTagDto>(), BoardId: request.BoardId);
            var detail = new TaskItemDetailDto(
                item, request.Description, null, null, null, null,
                Array.Empty<string>(), 0,
                Array.Empty<TaskItemActivityDto>(), Array.Empty<TaskItemAttachmentDto>(),
                Array.Empty<TaskItemChecklistItemDto>(), Array.Empty<TaskItemAssigneeDto>());
            return Task.FromResult(TaskCoreResult<TaskItemDetailDto>.Ok(detail));
        }

        // El toolset solo llama CreateAsync; el resto de la interfaz no se usa en estas pruebas.
        public Task<TaskCoreResult<TaskItemDetailDto>> CreateSubtaskAsync(Guid parentId, string title, Guid? assigneeTenantUserId, Guid actorUserId, string actorName, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<TaskCoreResult<TaskItemDetailDto>> UpdateAsync(Guid taskId, UpdateTaskItemRequest request, Guid actorUserId, string actorName, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<TaskCoreResult<TaskItemDetailDto>> CopyAsync(Guid sourceTaskId, Guid actorUserId, string actorName, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<TaskCoreResult<TaskItemDetailDto>> UpdateCustomFieldsAsync(Guid taskId, string? customFieldsJson, Guid actorUserId, string actorName, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<TaskCoreResult<TaskItemDetailDto>> SetContactTerceroAsync(Guid taskId, Guid terceroId, Guid actorUserId, string actorName, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<TaskCoreResult<TaskItemSummaryDto>> ChangeStatusAsync(Guid taskId, TaskItemStatus newStatus, string? reason, Guid actorUserId, string actorName, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<TaskCoreResult<TaskItemSummaryDto>> AssignAsync(Guid taskId, Guid tenantUserId, Guid actorUserId, string actorName, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<TaskCoreResult<TaskItemSummaryDto>> UnassignAsync(Guid taskId, Guid actorUserId, string actorName, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<TaskCoreResult<TaskItemSummaryDto>> ArchiveAsync(Guid taskId, Guid actorUserId, string actorName, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<TaskCoreResult<TaskItemSummaryDto>> RestoreAsync(Guid taskId, Guid actorUserId, string actorName, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<TaskItemTagDto>> ListTagsAsync(CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<TaskCoreResult<TaskItemTagDto>> CreateTagAsync(string name, string? color, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<int> CountTagUsageAsync(Guid tagId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<TaskCoreResult<bool>> DeleteTagAsync(Guid tagId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<TaskCoreResult<bool>> AttachTagAsync(Guid taskId, Guid tagId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<TaskCoreResult<bool>> DetachTagAsync(Guid taskId, Guid tagId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<TaskItemTagDto>> ListColumnAllowedTagsAsync(Guid columnId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<TaskCoreResult<bool>> SetColumnAllowedTagsAsync(Guid columnId, IReadOnlyList<Guid> tagIds, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<TaskItemTagDto>> ListAssignableTagsForTaskAsync(Guid taskId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<TaskCoreResult<TaskItemChecklistItemDto>> AddChecklistItemAsync(Guid taskId, string text, Guid actorUserId, string actorName, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<TaskCoreResult<TaskItemChecklistItemDto>> ToggleChecklistItemAsync(Guid checklistItemId, bool isCompleted, Guid? completedByTenantUserId, Guid actorUserId, string actorName, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<TaskCoreResult<bool>> RemoveChecklistItemAsync(Guid checklistItemId, Guid actorUserId, string actorName, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<TaskCoreResult<bool>> ReorderChecklistAsync(Guid taskId, IReadOnlyList<Guid> orderedItemIds, Guid actorUserId, string actorName, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<TaskCoreResult<bool>> AddAssigneeAsync(Guid taskId, Guid tenantUserId, Guid actorUserId, string actorName, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<TaskCoreResult<bool>> RemoveAssigneeAsync(Guid taskId, Guid tenantUserId, Guid actorUserId, string actorName, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        // anotar_caso (ADR-0163): registra la anotacion pedida.
        public List<(Guid TaskId, string Text)> Comments { get; } = new();
        public Task<TaskCoreResult<TaskItemActivityDto>> AddCommentAsync(Guid taskId, string text, Guid actorUserId, string actorName, CancellationToken cancellationToken = default)
        {
            Comments.Add((taskId, text));
            return Task.FromResult(TaskCoreResult<TaskItemActivityDto>.Ok(
                new TaskItemActivityDto(Guid.NewGuid(), TaskActivityType.Comment, actorName, text, DateTimeOffset.UtcNow)));
        }
        public Task<TaskCoreResult<TaskItemAttachmentDto>> AddAttachmentAsync(AddTaskAttachmentRequest request, Guid actorUserId, string actorName, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<TaskCoreResult<bool>> DeleteAttachmentAsync(Guid attachmentId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<TaskCoreResult<bool>> MoveAttachmentAsync(Guid attachmentId, string targetTaskNumber, Guid actorUserId, string actorName, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<TaskCoreResult<TaskWorkLogDto>> AddWorkLogAsync(AddTaskWorkLogRequest request, Guid actorUserId, string actorName, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<TaskWorkLogDto>> ListWorkLogsAsync(Guid taskId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<long> TotalSecondsAsync(Guid taskId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<TaskCoreResult<TaskWorkLogDto>> UpdateWorkLogAsync(UpdateTaskWorkLogRequest request, Guid actorUserId, string actorName, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<TaskCoreResult<bool>> DeleteWorkLogAsync(Guid workLogId, Guid actorUserId, string actorName, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<PagedResult<TaskItemSummaryDto>> ListAsync(TaskItemListFilter filter, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<TaskItemDetailDto?> GetDetailAsync(Guid taskId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }

    // IApplicationDbContext de mentira: solo respalda con InMemory los DbSet que TasksToolset toca
    // (TaskBoards, ActivityTypes, Asesores, TaskItemAttachments, Messages); el resto lanza.
    private sealed class FakeAppDb(InnerDb inner) : IApplicationDbContext
    {
        public DbSet<Ecorex.Domain.Entities.UserTablePreference> UserTablePreferences => throw new NotSupportedException();
        public DbSet<Ecorex.Domain.Entities.StoredFile> StoredFiles => throw new NotSupportedException();
        public DbSet<Ecorex.Domain.Entities.SavedFilter> SavedFilters => throw new NotSupportedException();
        public DbSet<Ecorex.Domain.Entities.ConciliacionRule> ConciliacionRules => throw new NotSupportedException();
        public DbSet<Ecorex.Domain.Entities.ConciliacionFieldDefinition> ConciliacionFieldDefinitions => throw new NotSupportedException();
        public DbSet<Ecorex.Domain.Entities.ConciliacionFieldValue> ConciliacionFieldValues => throw new NotSupportedException();
        public DbSet<Ecorex.Domain.Entities.ConciliacionDianAsignacion> ConciliacionDianAsignaciones => throw new NotSupportedException();
        public DbSet<Ecorex.Domain.Entities.RequerimientoOrigen> RequerimientoOrigenes => throw new NotSupportedException();
        public DbSet<Ecorex.Domain.Entities.RequerimientoProveedorRegla> RequerimientoProveedorReglas => throw new NotSupportedException();
        public DbSet<Ecorex.Domain.Entities.RequerimientoCompra> RequerimientosCompra => throw new NotSupportedException();
        public DbSet<Ecorex.Domain.Entities.RequerimientoCompraHijo> RequerimientoCompraHijos => throw new NotSupportedException();
        public DbSet<Ecorex.Domain.Entities.RequerimientoCotizacion> RequerimientoCotizaciones => throw new NotSupportedException();
        public DbSet<Ecorex.Domain.Entities.RequerimientoFieldDefinition> RequerimientoFieldDefinitions => throw new NotSupportedException();
        public DbSet<Ecorex.Domain.Entities.RequerimientoFieldValue> RequerimientoFieldValues => throw new NotSupportedException();
        public DbSet<Ecorex.Domain.Entities.RequerimientoRfq> RequerimientoRfqs => throw new NotSupportedException();
        public DbSet<Ecorex.Domain.Entities.RequerimientoRfqLinea> RequerimientoRfqLineas => throw new NotSupportedException();
        public DbSet<Ecorex.Domain.Entities.RequerimientoRfqToken> RequerimientoRfqTokens => throw new NotSupportedException();
        public DbSet<PlatformUser> PlatformUsers => throw new NotSupportedException();
        public DbSet<TenantUser> TenantUsers => throw new NotSupportedException();
        public DbSet<Tenant> Tenants => throw new NotSupportedException();
        public DbSet<TenantEmailConfig> TenantEmailConfigs => throw new NotSupportedException();
        public DbSet<TenantTelegramConfig> TenantTelegramConfigs => throw new NotSupportedException();
        public DbSet<Ecorex.Domain.Entities.RetellVoiceLine> RetellVoiceLines => throw new NotSupportedException();
        public DbSet<Ecorex.Domain.Entities.VoiceCall> VoiceCalls => throw new NotSupportedException();
        public DbSet<Ecorex.Domain.Entities.RetellAgentMap> RetellAgentMaps => throw new NotSupportedException();
        public DbSet<StorageConfig> StorageConfigs => throw new NotSupportedException();
        public DbSet<Asesor> Asesores => inner.Asesores;
        public DbSet<DataModelRelation> DataModelRelations => throw new NotSupportedException();
        public DbSet<DataModelRelationLink> DataModelRelationLinks => throw new NotSupportedException();
        public DbSet<ReportDefinition> ReportDefinitions => throw new NotSupportedException();
        public DbSet<ReportDefinitionRole> ReportDefinitionRoles => throw new NotSupportedException();
        public DbSet<ReportTemplate> ReportTemplates => throw new NotSupportedException();
        public DbSet<ExternalDataSource> ExternalDataSources => throw new NotSupportedException();
        public DbSet<ExternalDataSet> ExternalDataSets => throw new NotSupportedException();
        public DbSet<ExternalDataSourceGrant> ExternalDataSourceGrants => throw new NotSupportedException();
        public DbSet<DocumentoCategoria> DocumentoCategorias => throw new NotSupportedException();
        public DbSet<DocumentoCarpeta> DocumentoCarpetas => throw new NotSupportedException();
        public DbSet<Documento> Documentos => throw new NotSupportedException();
        public DbSet<DocumentoVersion> DocumentoVersiones => throw new NotSupportedException();
        public DbSet<DocumentoEtiquetaCatalogo> DocumentoEtiquetaCatalogos => throw new NotSupportedException();
        public DbSet<DocumentoEtiqueta> DocumentoEtiquetas => throw new NotSupportedException();
        public DbSet<DocumentoDestacadoPersonal> DocumentoDestacadosPersonales => throw new NotSupportedException();
        public DbSet<DocumentoAuditoria> DocumentoAuditorias => throw new NotSupportedException();
        public DbSet<DocumentoConsumo> DocumentoConsumos => throw new NotSupportedException();
        public DbSet<SerieDocumental> SeriesDocumentales => throw new NotSupportedException();
        public DbSet<SubserieDocumental> SubseriesDocumentales => throw new NotSupportedException();
        public DbSet<SubserieTipologia> SubserieTipologias => throw new NotSupportedException();
        public DbSet<SubserieCampo> SubserieCampos => throw new NotSupportedException();
        public DbSet<Expediente> Expedientes => throw new NotSupportedException();
        public DbSet<ExpedienteTipologia> ExpedienteTipologias => throw new NotSupportedException();
        public DbSet<ExpedienteCampo> ExpedienteCampos => throw new NotSupportedException();
        public DbSet<TerceroFormLink> TerceroFormLinks => throw new NotSupportedException();
        public DbSet<TenantConfiguration> TenantConfigurations => throw new NotSupportedException();
        public DbSet<ConceptoActividad> ConceptosActividad => throw new NotSupportedException();
        public DbSet<AnalisisLibro> AnalisisLibros => throw new NotSupportedException();
        public DbSet<AnalisisHoja> AnalisisHojas => throw new NotSupportedException();
        public DbSet<AnalisisWidget> AnalisisWidgets => throw new NotSupportedException();
        public DbSet<AnalisisLibroToken> AnalisisLibroTokens => throw new NotSupportedException();
        public DbSet<AgendaTipoRecurso> AgendaTiposRecurso => throw new NotSupportedException();
        public DbSet<AgendaRecurso> AgendaRecursos => throw new NotSupportedException();
        public DbSet<AgendaPlantilla> AgendaPlantillas => throw new NotSupportedException();
        public DbSet<AgendaPlantillaFranja> AgendaPlantillaFranjas => throw new NotSupportedException();
        public DbSet<AgendaRecursoVigencia> AgendaRecursoVigencias => throw new NotSupportedException();
        public DbSet<AgendaRecursoFranja> AgendaRecursoFranjas => throw new NotSupportedException();
        public DbSet<AgendaNovedad> AgendaNovedades => throw new NotSupportedException();
        public DbSet<AgendaServicio> AgendaServicios => throw new NotSupportedException();
        public DbSet<AgendaServicioRequisito> AgendaServicioRequisitos => throw new NotSupportedException();
        public DbSet<AgendaTurno> AgendaTurnos => throw new NotSupportedException();
        public DbSet<AgendaTurnoRecurso> AgendaTurnoRecursos => throw new NotSupportedException();
        public DbSet<AgendaRecordatorioRegla> AgendaRecordatorioReglas => throw new NotSupportedException();
        public DbSet<AgendaRecordatorioEnvio> AgendaRecordatorioEnvios => throw new NotSupportedException();
        public DbSet<ActividadSubcategoriaPlantillaGrupo> ActividadSubcategoriaPlantillaGrupos => throw new NotSupportedException();
        public DbSet<DocumentTemplateGroup> DocumentTemplateGroups => throw new NotSupportedException();
        public DbSet<DocumentTemplate> DocumentTemplates => throw new NotSupportedException();
        public DbSet<TenantEvolutionConfig> TenantEvolutionConfigs => throw new NotSupportedException();
        public DbSet<WhatsAppLine> WhatsAppLines => throw new NotSupportedException();
        public DbSet<PipelineStage> PipelineStages => throw new NotSupportedException();
        public DbSet<PipelineFieldDefinition> PipelineFieldDefinitions => throw new NotSupportedException();
        public DbSet<BusinessUnit> BusinessUnits => throw new NotSupportedException();
        public DbSet<Lead> Leads => throw new NotSupportedException();
        public DbSet<LeadActivity> LeadActivities => throw new NotSupportedException();
        public DbSet<LeadNote> LeadNotes => throw new NotSupportedException();
        public DbSet<LeadFile> LeadFiles => throw new NotSupportedException();
        public DbSet<ContactImportBatch> ContactImportBatches => throw new NotSupportedException();
        public DbSet<ContactSearchRun> ContactSearchRuns => throw new NotSupportedException();
        public DbSet<EmailTemplate> EmailTemplates => throw new NotSupportedException();
        public DbSet<FollowUpTask> FollowUpTasks => throw new NotSupportedException();
        public DbSet<Conversation> Conversations => inner.Conversations;
        public DbSet<Message> Messages => inner.Messages;
        public DbSet<TenantBlockedNumber> TenantBlockedNumbers => throw new NotSupportedException();
        public DbSet<MessageTemplate> MessageTemplates => throw new NotSupportedException();
        public DbSet<QuoteTemplate> QuoteTemplates => throw new NotSupportedException();
        public DbSet<TemplateAsset> TemplateAssets => throw new NotSupportedException();
        public DbSet<AiAgent> AiAgents => throw new NotSupportedException();
        public DbSet<AiAgentResource> AiAgentResources => throw new NotSupportedException();
        public DbSet<AiAgentPrompt> AiAgentPrompts => throw new NotSupportedException();
        public DbSet<AiAgentCacheField> AiAgentCacheFields => throw new NotSupportedException();
        public DbSet<AiAgentCacheValue> AiAgentCacheValues => throw new NotSupportedException();
        public DbSet<AiAgentLineBinding> AiAgentLineBindings => throw new NotSupportedException();
        public DbSet<AiAgentRunLog> AiAgentRunLogs => throw new NotSupportedException();
        public DbSet<AiUsageLog> AiUsageLogs => throw new NotSupportedException();
        public DbSet<AutomationRule> AutomationRules => throw new NotSupportedException();
        public DbSet<TaskBoard> TaskBoards => inner.TaskBoards;
        public DbSet<TaskBoardColumn> TaskBoardColumns => throw new NotSupportedException();
        public DbSet<TaskCard> TaskCards => throw new NotSupportedException();
        public DbSet<TaskCardAssignment> TaskCardAssignments => throw new NotSupportedException();
        public DbSet<TaskCardTag> TaskCardTags => throw new NotSupportedException();
        public DbSet<TaskCardTagAssignment> TaskCardTagAssignments => throw new NotSupportedException();
        public DbSet<TaskCardChecklistItem> TaskCardChecklistItems => throw new NotSupportedException();
        public DbSet<TaskCardActivity> TaskCardActivities => throw new NotSupportedException();
        public DbSet<TaskCardAttachment> TaskCardAttachments => throw new NotSupportedException();
        public DbSet<ActivityType> ActivityTypes => inner.ActivityTypes;
        public DbSet<Project> Projects => throw new NotSupportedException();
        public DbSet<ProjectMember> ProjectMembers => throw new NotSupportedException();
        public DbSet<ProjectMilestone> ProjectMilestones => throw new NotSupportedException();
        public DbSet<ProjectBudgetItem> ProjectBudgetItems => throw new NotSupportedException();
        public DbSet<ProjectDofa> ProjectDofas => throw new NotSupportedException();
        public DbSet<TaskItem> TaskItems => inner.TaskItems;
        public DbSet<TaskItemTag> TaskItemTags => throw new NotSupportedException();
        public DbSet<TaskItemTagAssignment> TaskItemTagAssignments => throw new NotSupportedException();
        public DbSet<TaskBoardColumnTag> TaskBoardColumnTags => throw new NotSupportedException();
        public DbSet<TaskWorkLog> TaskWorkLogs => throw new NotSupportedException();
        public DbSet<TaskItemActivity> TaskItemActivities => inner.TaskItemActivities;
        public DbSet<Notification> Notifications => throw new NotSupportedException();
        public DbSet<TaskItemAttachment> TaskItemAttachments => inner.TaskItemAttachments;
        public DbSet<TaskItemChecklistItem> TaskItemChecklistItems => throw new NotSupportedException();
        public DbSet<TaskItemAssignment> TaskItemAssignments => throw new NotSupportedException();
        public DbSet<TaskFieldDefinition> TaskFieldDefinitions => throw new NotSupportedException();
        public DbSet<TenantSequence> TenantSequences => throw new NotSupportedException();
        public DbSet<WorkflowDefinition> WorkflowDefinitions => throw new NotSupportedException();
        public DbSet<CardTag> CardTags => throw new NotSupportedException();
        public DbSet<FlowTag> FlowTags => throw new NotSupportedException();
        public DbSet<FormTag> FormTags => throw new NotSupportedException();
        public DbSet<MarketplaceItem> MarketplaceItems => throw new NotSupportedException();
        public DbSet<WorkflowNode> WorkflowNodes => throw new NotSupportedException();
        public DbSet<WorkflowEdge> WorkflowEdges => throw new NotSupportedException();
        public DbSet<WorkflowDecisionToken> WorkflowDecisionTokens => throw new NotSupportedException();
        public DbSet<WorkflowInstance> WorkflowInstances => throw new NotSupportedException();
        public DbSet<WorkflowStepHistory> WorkflowStepHistories => throw new NotSupportedException();
        public DbSet<FormDefinition> FormDefinitions => throw new NotSupportedException();
        public DbSet<FormContainer> FormContainers => throw new NotSupportedException();
        public DbSet<FormQuestion> FormQuestions => throw new NotSupportedException();
        public DbSet<FormResponse> FormResponses => throw new NotSupportedException();
        public DbSet<FormResponseAudit> FormResponseAudits => throw new NotSupportedException();
        public DbSet<FormBuilderSnapshot> FormBuilderSnapshots => throw new NotSupportedException();
        public DbSet<FormBuilderConversation> FormBuilderConversations => throw new NotSupportedException();
        public DbSet<FormBuilderMessage> FormBuilderMessages => throw new NotSupportedException();
        public DbSet<WorkflowNodeNote> WorkflowNodeNotes => throw new NotSupportedException();
        public DbSet<FormSubmitRule> FormSubmitRules => throw new NotSupportedException();
        public DbSet<FormFlowLink> FormFlowLinks => throw new NotSupportedException();
        public DbSet<FormToken> FormTokens => throw new NotSupportedException();
        public DbSet<ConfidentialityPolicy> ConfidentialityPolicies => throw new NotSupportedException();
        public DbSet<ConfidentialityPolicyAcceptance> ConfidentialityPolicyAcceptances => throw new NotSupportedException();
        public DbSet<FormSignatureToken> FormSignatureTokens => throw new NotSupportedException();
        public DbSet<FormRecordLink> FormRecordLinks => throw new NotSupportedException();
        public DbSet<WorkflowNodeForm> WorkflowNodeForms => throw new NotSupportedException();
        public DbSet<WorkflowNodeAgent> WorkflowNodeAgents => throw new NotSupportedException();
        public DbSet<ScheduledJob> ScheduledJobs => throw new NotSupportedException();
        public DbSet<ScheduledJobRule> ScheduledJobRules => throw new NotSupportedException();
        public DbSet<ScheduledJobChannel> ScheduledJobChannels => throw new NotSupportedException();
        public DbSet<ScheduledJobRun> ScheduledJobRuns => throw new NotSupportedException();
        public DbSet<RuleDocument> RuleDocuments => throw new NotSupportedException();
        public DbSet<Rule> Rules => throw new NotSupportedException();
        public DbSet<RuleExecutionLog> RuleExecutionLogs => throw new NotSupportedException();
        public DbSet<FormFieldRule> FormFieldRules => throw new NotSupportedException();
        public DbSet<WorkflowNodeRule> WorkflowNodeRules => throw new NotSupportedException();
        public DbSet<OrgUnit> OrgUnits => throw new NotSupportedException();
        public DbSet<OrgUnitMember> OrgUnitMembers => throw new NotSupportedException();
        public DbSet<WorkflowNodePolicy> WorkflowNodePolicies => throw new NotSupportedException();
        public DbSet<TenantOperatingDay> TenantOperatingDays => throw new NotSupportedException();
        public DbSet<ModuleDefinition> ModuleDefinitions => throw new NotSupportedException();
        public DbSet<TenantModule> TenantModules => throw new NotSupportedException();
        public DbSet<SaasPlan> SaasPlans => throw new NotSupportedException();
        public DbSet<SaasPlanLimit> SaasPlanLimits => throw new NotSupportedException();
        public DbSet<TenantSubscription> TenantSubscriptions => throw new NotSupportedException();
        public DbSet<TenantPayment> TenantPayments => throw new NotSupportedException();
        public DbSet<WompiMasterConfig> WompiMasterConfigs => throw new NotSupportedException();
        public DbSet<WompiWebhookEvent> WompiWebhookEvents => throw new NotSupportedException();
        public DbSet<EvolutionMasterConfig> EvolutionMasterConfigs => throw new NotSupportedException();
        public DbSet<AiProviderConfig> AiProviderConfigs => throw new NotSupportedException();
        public DbSet<PlatformBranding> PlatformBrandings => throw new NotSupportedException();
        public DbSet<EmailConfig> EmailConfigs => throw new NotSupportedException();
        public DbSet<GoogleAuthConfig> GoogleAuthConfigs => throw new NotSupportedException();
        public DbSet<TenantApiConfig> TenantApiConfigs => throw new NotSupportedException();
        public DbSet<PasswordResetToken> PasswordResetTokens => throw new NotSupportedException();
        public DbSet<AccountActivationCode> AccountActivationCodes => throw new NotSupportedException();
        public DbSet<SuperAdminAuditLog> SuperAdminAuditLogs => throw new NotSupportedException();
        public DbSet<ScrapeSource> ScrapeSources => throw new NotSupportedException();
        public DbSet<ScrapeRun> ScrapeRuns => throw new NotSupportedException();
        public DbSet<ScrapeFlow> ScrapeFlows => throw new NotSupportedException();
        public DbSet<ScrapeStep> ScrapeSteps => throw new NotSupportedException();
        public DbSet<ScrapeVariable> ScrapeVariables => throw new NotSupportedException();
        public DbSet<ScrapeFlowRun> ScrapeFlowRuns => throw new NotSupportedException();
        public DbSet<OtpMailboxConfig> OtpMailboxConfigs => throw new NotSupportedException();
        public DbSet<ConciliacionDianDocumento> ConciliacionDianDocumentos => throw new NotSupportedException();
        public DbSet<ConciliacionDianRenglon> ConciliacionDianRenglones => throw new NotSupportedException();
        public DbSet<ConciliacionDianBotDummy> ConciliacionDianBotDummies => throw new NotSupportedException();
        public DbSet<ConciliacionDianNewtonDummy> ConciliacionDianNewtonDummies => throw new NotSupportedException();
        public DbSet<ConciliacionDianErpRefDummy> ConciliacionDianErpRefDummies => throw new NotSupportedException();
        public DbSet<AgentActivityLog> AgentActivityLogs => throw new NotSupportedException();
        public DbSet<Warehouse> Warehouses => throw new NotSupportedException();
        public DbSet<Brand> Brands => throw new NotSupportedException();
        public DbSet<ItemGroup> ItemGroups => throw new NotSupportedException();
        public DbSet<ItemSubgroup> ItemSubgroups => throw new NotSupportedException();
        public DbSet<ItemType> ItemTypes => throw new NotSupportedException();
        public DbSet<Item> Items => throw new NotSupportedException();
        public DbSet<ItemImage> ItemImages => throw new NotSupportedException();
        public DbSet<ItemStock> ItemStocks => throw new NotSupportedException();
        public DbSet<ItemFieldDefinition> ItemFieldDefinitions => throw new NotSupportedException();
        public DbSet<Entidad> Entidades => throw new NotSupportedException();
        public DbSet<EntidadFieldDefinition> EntidadFieldDefinitions => throw new NotSupportedException();
        public DbSet<DataModel> DataModels => throw new NotSupportedException();
        public DbSet<DataDestination> DataDestinations => throw new NotSupportedException();
        public DbSet<DataContainer> DataContainers => throw new NotSupportedException();
        public DbSet<DataContainerColumn> DataContainerColumns => throw new NotSupportedException();
        public DbSet<DataContainerRow> DataContainerRows => throw new NotSupportedException();
        public DbSet<DataContainerCell> DataContainerCells => throw new NotSupportedException();
        public DbSet<DataContainerLink> DataContainerLinks => throw new NotSupportedException();
        public DbSet<DataConnector> DataConnectors => throw new NotSupportedException();
        public DbSet<DataClient> DataClients => throw new NotSupportedException();
        public DbSet<ImportProcess> ImportProcesses => throw new NotSupportedException();
        public DbSet<ImportRun> ImportRuns => throw new NotSupportedException();
        public DbSet<WhatsAppTemplate> WhatsAppTemplates => throw new NotSupportedException();
        public DbSet<MenuView> MenuViews => throw new NotSupportedException();
        public DbSet<MenuNode> MenuNodes => throw new NotSupportedException();
        public DbSet<Rol> Roles => throw new NotSupportedException();
        public DbSet<Ciudad> Ciudades => throw new NotSupportedException();
        public DbSet<TenantApiToken> TenantApiTokens => throw new NotSupportedException();
        public DbSet<ExternalTaskLink> ExternalTaskLinks => throw new NotSupportedException();
        public DbSet<RolPermiso> RolPermisos => throw new NotSupportedException();
        public DbSet<Tercero> Terceros => inner.Terceros;
        public DbSet<TerceroContacto> TerceroContactos => throw new NotSupportedException();
        public DbSet<TerceroFieldDefinition> TerceroFieldDefinitions => throw new NotSupportedException();
        public DbSet<ContactSearchDefinition> ContactSearchDefinitions => throw new NotSupportedException();
        public DbSet<TerceroFichaDefinition> TerceroFichaDefinitions => throw new NotSupportedException();
        public DbSet<TerceroNota> TerceroNotas => throw new NotSupportedException();
        public DbSet<BolsaColumna> BolsaColumnas => throw new NotSupportedException();
        public DbSet<Oportunidad> Oportunidades => throw new NotSupportedException();
        public DbSet<OportunidadEstado> OportunidadEstados => throw new NotSupportedException();
        public DbSet<Cita> Citas => throw new NotSupportedException();
        public DbSet<TerceroFiltro> TerceroFiltros => throw new NotSupportedException();
        public DbSet<ProspectoScrapeado> ProspectosScrapeados => throw new NotSupportedException();
        public DbSet<ContactWorkflow> ContactWorkflows => throw new NotSupportedException();
        public DbSet<ContactWorkflowStep> ContactWorkflowSteps => throw new NotSupportedException();
        public DbSet<ContactWorkflowSchedule> ContactWorkflowSchedules => throw new NotSupportedException();
        public DbSet<ContactWorkflowRun> ContactWorkflowRuns => throw new NotSupportedException();
        public DbSet<ActividadCategoria> ActividadCategorias => throw new NotSupportedException();
        public DbSet<ActividadSubcategoria> ActividadSubcategorias => throw new NotSupportedException();
        public DbSet<ActividadSubcategoriaCargo> ActividadSubcategoriaCargos => throw new NotSupportedException();
        public DbSet<ActividadSubcategoriaTercero> ActividadSubcategoriaTerceros => throw new NotSupportedException();
        public DbSet<ActividadSubcategoriaNotificacion> ActividadSubcategoriaNotificaciones => throw new NotSupportedException();
        public DbSet<ActividadSubcategoriaSede> ActividadSubcategoriaSedes => throw new NotSupportedException();
        public DbSet<ActivityPriority> ActivityPriorities => throw new NotSupportedException();
        public DbSet<ActivityState> ActivityStates => throw new NotSupportedException();
        public DbSet<ProjectType> ProjectTypes => throw new NotSupportedException();

        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) => inner.SaveChangesAsync(cancellationToken);
        public Task<IDbContextTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public bool HasActiveTransaction => false;
    }

    private static (TasksToolset Toolset, FakeTasks Tasks, InnerDb Inner) NewToolset()
    {
        var inner = new InnerDb(new DbContextOptionsBuilder<InnerDb>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        // Tres tableros no archivados + un tipo de actividad (para no auto-provisionar).
        inner.TaskBoards.AddRange(
            new TaskBoard { Id = BoardA, TenantId = Tenant, Name = "Tablero A" },
            new TaskBoard { Id = BoardB, TenantId = Tenant, Name = "Tablero B" },
            new TaskBoard { Id = BoardC, TenantId = Tenant, Name = "Tablero C" });
        inner.ActivityTypes.Add(new ActivityType { TenantId = Tenant, Category = "General", Name = "Solicitud" });
        inner.SaveChanges();

        var db = new FakeAppDb(inner);
        var tasks = new FakeTasks();
        return (new TasksToolset(db, tasks, new FakeTenant(), new FakeQuoteDoc(), new FakeSender(), new FakeAviso()), tasks, inner);
    }

    // Aviso de tarea asignada: no-op en estas pruebas (su logica se cubre aparte).
    private sealed class FakeAviso : IAgentAvisoTareaService
    {
        public Task NotifyTaskAssignedAsync(Guid agentId, Guid taskId, Guid? conversationId, Guid actorUserId, CancellationToken cancellationToken = default)
            => Task.CompletedTask;
    }

    private static async Task<JsonElement> CreateAsync(TasksToolset ts, string? tablero, string titulo = "Necesito ayuda")
    {
        var args = tablero is null
            ? JsonSerializer.Serialize(new { titulo })
            : JsonSerializer.Serialize(new { tablero, titulo });
        var res = await ts.ExecuteAsync("crear_tarea", args, Guid.NewGuid(), autonomous: true);
        return JsonDocument.Parse(res.Json).RootElement;
    }

    private static async Task<JsonElement> ListAsync(TasksToolset ts)
    {
        var res = await ts.ExecuteAsync("listar_tableros", "{}", Guid.NewGuid(), autonomous: true);
        return JsonDocument.Parse(res.Json).RootElement;
    }

    // (a) whitelist vacia (null) => permite cualquier tablero (comportamiento historico).
    [Fact]
    public async Task Whitelist_vacia_permite_cualquier_tablero()
    {
        var (ts, tasks, _) = NewToolset();
        using (AiToolRunContext.Begin(null, null, null, null, allowedBoardIds: null))
        {
            var r = await CreateAsync(ts, "Tablero B");
            Assert.True(r.GetProperty("ok").GetBoolean());
            Assert.Equal("Tablero B", r.GetProperty("tablero").GetString());
        }
        Assert.Equal(BoardB, tasks.LastBoardId);
    }

    // (b) whitelist [A] y pide A => crea en A.
    [Fact]
    public async Task Whitelist_unico_permite_ese_tablero()
    {
        var (ts, tasks, _) = NewToolset();
        using (AiToolRunContext.Begin(null, null, null, null, new[] { BoardA }))
        {
            var r = await CreateAsync(ts, "Tablero A");
            Assert.True(r.GetProperty("ok").GetBoolean());
            Assert.Equal("Tablero A", r.GetProperty("tablero").GetString());
        }
        Assert.Equal(BoardA, tasks.LastBoardId);
    }

    // (c1) whitelist [A] y pide B (un tablero que existe pero NO esta permitido) => la whitelist NUNCA se
    // escapa: con 1 solo permitido, cae al unico permitido (A). Jamas crea en B. (SEMANTICA + CAMBIOS s6.)
    [Fact]
    public async Task Whitelist_unico_no_escapa_a_un_tablero_fuera_de_lista()
    {
        var (ts, tasks, _) = NewToolset();
        using (AiToolRunContext.Begin(null, null, null, null, new[] { BoardA }))
        {
            var r = await CreateAsync(ts, "Tablero B");
            Assert.True(r.GetProperty("ok").GetBoolean());
            Assert.Equal("Tablero A", r.GetProperty("tablero").GetString());
        }
        Assert.Equal(BoardA, tasks.LastBoardId);   // creo en A, NUNCA en B
        Assert.NotEqual(BoardB, tasks.LastBoardId);
    }

    // (c2) whitelist [A] y NO pasa tablero => usa A por defecto (comodidad con 1 permitido).
    [Fact]
    public async Task Whitelist_unico_sin_tablero_usa_el_unico_permitido()
    {
        var (ts, tasks, _) = NewToolset();
        using (AiToolRunContext.Begin(null, null, null, null, new[] { BoardA }))
        {
            var r = await CreateAsync(ts, tablero: null);
            Assert.True(r.GetProperty("ok").GetBoolean());
            Assert.Equal("Tablero A", r.GetProperty("tablero").GetString());
        }
        Assert.Equal(BoardA, tasks.LastBoardId);
    }

    // (d) whitelist [A,B] y pide C => Err listando SOLO A,B; no crea. Con 2+, no hay default.
    [Fact]
    public async Task Whitelist_multiple_rechaza_y_lista_solo_permitidos()
    {
        var (ts, tasks, _) = NewToolset();
        using (AiToolRunContext.Begin(null, null, null, null, new[] { BoardA, BoardB }))
        {
            var r = await CreateAsync(ts, "Tablero C");
            Assert.False(r.GetProperty("ok").GetBoolean());
            var error = r.GetProperty("error").GetString()!;
            // La lista de tableros DISPONIBLES (tras "disponibles:") debe traer solo los permitidos A y B,
            // nunca C (el nombre pedido se puede citar en el mensaje, pero no en la lista de opciones).
            var disponibles = error[(error.IndexOf("disponibles:", StringComparison.Ordinal) + "disponibles:".Length)..];
            Assert.Contains("Tablero A", disponibles);
            Assert.Contains("Tablero B", disponibles);
            Assert.DoesNotContain("Tablero C", disponibles);
        }
        Assert.Equal(0, tasks.CreateCalls);
    }

    // (e) listar_tableros con whitelist [A] => solo A.
    [Fact]
    public async Task ListarTableros_con_whitelist_muestra_solo_permitidos()
    {
        var (ts, _, _) = NewToolset();
        using (AiToolRunContext.Begin(null, null, null, null, new[] { BoardA }))
        {
            var r = await ListAsync(ts);
            var nombres = r.GetProperty("tableros").EnumerateArray()
                .Select(t => t.GetProperty("nombre").GetString()).ToList();
            Assert.Equal(new[] { "Tablero A" }, nombres);
        }
    }

    // (e-bis) listar_tableros sin whitelist => todos.
    [Fact]
    public async Task ListarTableros_sin_whitelist_muestra_todos()
    {
        var (ts, _, _) = NewToolset();
        using (AiToolRunContext.Begin(null, null, null, null, allowedBoardIds: null))
        {
            var r = await ListAsync(ts);
            var nombres = r.GetProperty("tableros").EnumerateArray()
                .Select(t => t.GetProperty("nombre").GetString()).ToList();
            Assert.Equal(3, nombres.Count);
        }
    }

    // (f) crear_tarea LIGA el contacto: cliente_nombre/telefono/email/identificacion -> Requester* del request
    // (para que el RESUMEN del detalle muestre Contacto/Telefono/Email/Identificacion).
    [Fact]
    public async Task CrearTarea_liga_datos_del_contacto()
    {
        var (ts, tasks, _) = NewToolset();
        using (AiToolRunContext.Begin(null, null, null, null, allowedBoardIds: null))
        {
            var args = JsonSerializer.Serialize(new
            {
                tablero = "Tablero A",
                titulo = "Necesito cotizacion",
                cliente_nombre = "Juan Perez",
                cliente_telefono = "573001112233",
                cliente_email = "juan@correo.com",
                cliente_identificacion = "CC 79.123.456"
            });
            var res = await ts.ExecuteAsync("crear_tarea", args, Guid.NewGuid(), autonomous: true);
            Assert.True(JsonDocument.Parse(res.Json).RootElement.GetProperty("ok").GetBoolean());
        }
        Assert.NotNull(tasks.LastRequest);
        Assert.Equal("Juan Perez", tasks.LastRequest!.RequesterName);
        Assert.Equal("573001112233", tasks.LastRequest.RequesterPhone);
        Assert.Equal("juan@correo.com", tasks.LastRequest.RequesterEmail);
        Assert.Equal("CC 79.123.456", tasks.LastRequest.RequesterDocument);
    }

    // (f-bis) sin datos de contacto, los Requester* quedan null (compat con el comportamiento previo).
    [Fact]
    public async Task CrearTarea_sin_contacto_deja_requester_null()
    {
        var (ts, tasks, _) = NewToolset();
        using (AiToolRunContext.Begin(null, null, null, null, allowedBoardIds: null))
        {
            await CreateAsync(ts, "Tablero A");
        }
        Assert.NotNull(tasks.LastRequest);
        Assert.Null(tasks.LastRequest!.RequesterName);
        Assert.Null(tasks.LastRequest.RequesterPhone);
        Assert.Null(tasks.LastRequest.RequesterEmail);
        Assert.Null(tasks.LastRequest.RequesterDocument);
    }

    // ---- Idempotencia del cierre (ADR-0101) ----

    private static string CreateArgs(string tablero, string titulo, string? telefono = null, string? descripcion = null)
        => JsonSerializer.Serialize(new { tablero, titulo, cliente_telefono = telefono, descripcion });

    [Fact]
    public async Task CrearTarea_dos_veces_mismo_turno_no_duplica()
    {
        // Capa 1: dos llamadas identicas en el MISMO turno -> una sola tarea, mismo ticket.
        var (ts, tasks, _) = NewToolset();
        using (AiToolRunContext.Begin(null, null, null, null, allowedBoardIds: null))
        {
            var args = CreateArgs("Tablero A", "Necesito ayuda", telefono: "573001112233");
            var r1 = JsonDocument.Parse((await ts.ExecuteAsync("crear_tarea", args, Guid.NewGuid(), true)).Json).RootElement;
            var r2 = JsonDocument.Parse((await ts.ExecuteAsync("crear_tarea", args, Guid.NewGuid(), true)).Json).RootElement;
            Assert.Equal(1, tasks.CreateCalls);
            Assert.Equal(r1.GetProperty("ticket").GetString(), r2.GetProperty("ticket").GetString());
        }
    }

    private static TaskItem OpenTask(Guid conv, string number, string title, Guid board, DateTimeOffset createdAt)
        => new()
        {
            TenantId = Tenant,
            Number = number,
            Title = title,
            BoardId = board,
            RequesterPhone = "573001112233",
            IsArchived = false,
            ConversationId = conv,
            CreatedAt = createdAt
        };

    [Fact]
    public async Task CrearTarea_tema_distinto_con_caso_abierto_crea_caso_nuevo()
    {
        // ADR-0163 (regresion T00783): la conversacion tiene una COTIZACION abierta en el mismo tablero y el cliente
        // pide un RECLAMO. Antes (rev.3, sin ventana) se devolvia el ticket de la cotizacion y el reclamo se perdia.
        // Ahora un titulo distinto SIEMPRE crea caso nuevo.
        var conv = Guid.NewGuid();
        var (ts, tasks, inner) = NewToolset();
        inner.TaskItems.Add(OpenTask(conv, "T-777", "Cotizacion Corte Laser", BoardA, DateTimeOffset.UtcNow.AddDays(-1)));
        inner.SaveChanges();
        using (AiToolRunContext.Begin(conv, null, null, null, allowedBoardIds: null))
        {
            var r = JsonDocument.Parse((await ts.ExecuteAsync("crear_tarea",
                CreateArgs("Tablero A", "Reclamo por mala atencion"), Guid.NewGuid(), true)).Json).RootElement;
            Assert.Equal(1, tasks.CreateCalls);
            Assert.NotEqual("T-777", r.GetProperty("ticket").GetString());
            Assert.False(r.TryGetProperty("idempotente", out _));
        }
    }

    [Fact]
    public async Task CrearTarea_mismo_titulo_en_30_min_devuelve_existente()
    {
        // Red de seguridad (ADR-0163): mismo titulo (sin importar mayusculas/espacios), misma conversacion y tablero,
        // dentro de 30 min -> es una repeticion del modelo: devuelve el ticket existente sin crear.
        var conv = Guid.NewGuid();
        var (ts, tasks, inner) = NewToolset();
        inner.TaskItems.Add(OpenTask(conv, "T-777", "Reclamo por mala atencion", BoardA, DateTimeOffset.UtcNow.AddMinutes(-10)));
        inner.SaveChanges();
        using (AiToolRunContext.Begin(conv, null, null, null, allowedBoardIds: null))
        {
            var r = JsonDocument.Parse((await ts.ExecuteAsync("crear_tarea",
                CreateArgs("Tablero A", "  reclamo  por mala ATENCION "), Guid.NewGuid(), true)).Json).RootElement;
            Assert.Equal(0, tasks.CreateCalls);
            Assert.Equal("T-777", r.GetProperty("ticket").GetString());
            Assert.True(r.GetProperty("idempotente").GetBoolean());
        }
    }

    [Fact]
    public async Task CrearTarea_mismo_titulo_fuera_de_ventana_crea_nuevo()
    {
        // Pasados los 30 min, el mismo titulo ya no se trata como repeticion: crea (decidir si es el mismo caso lo
        // hace el agente con casos_del_cliente / anotar_caso).
        var conv = Guid.NewGuid();
        var (ts, tasks, inner) = NewToolset();
        inner.TaskItems.Add(OpenTask(conv, "T-777", "Reclamo por mala atencion", BoardA, DateTimeOffset.UtcNow.AddHours(-2)));
        inner.SaveChanges();
        using (AiToolRunContext.Begin(conv, null, null, null, allowedBoardIds: null))
        {
            await ts.ExecuteAsync("crear_tarea", CreateArgs("Tablero A", "Reclamo por mala atencion"), Guid.NewGuid(), true);
            Assert.Equal(1, tasks.CreateCalls);
        }
    }

    [Fact]
    public async Task CrearTarea_real_marca_el_caso_como_tocado_en_el_turno()
    {
        // ADR-0163: la alerta de cierre notifica al asignado de cada caso tocado; crear_tarea lo registra.
        var (ts, _, _) = NewToolset();
        using (AiToolRunContext.Begin(Guid.NewGuid(), null, null, null, allowedBoardIds: null))
        {
            var r = JsonDocument.Parse((await ts.ExecuteAsync("crear_tarea",
                CreateArgs("Tablero A", "Necesito ayuda"), Guid.NewGuid(), true)).Json).RootElement;
            var id = r.GetProperty("tarea_id").GetGuid();
            Assert.Equal(new[] { id }, AiToolRunContext.TouchedTaskIds);
        }
    }

    // ---- casos_del_cliente / anotar_caso (ADR-0163) ----

    private static async Task<(JsonElement Json, bool SessionCompleted)> RunAsync(TasksToolset ts, string tool, object args)
    {
        var res = await ts.ExecuteAsync(tool, JsonSerializer.Serialize(args), Guid.NewGuid(), autonomous: true);
        return (JsonDocument.Parse(res.Json).RootElement, res.SessionCompleted);
    }

    [Fact]
    public async Task CasosDelCliente_incluye_conversacion_y_contacto_del_directorio_y_excluye_otros()
    {
        var conv = Guid.NewGuid();
        var tercero = Guid.NewGuid();
        var (ts, _, inner) = NewToolset();
        inner.Conversations.Add(new Conversation { Id = conv, TenantId = Tenant, ContactPhone = "573001112233" });
        // Contacto del Directorio con el mismo telefono (sin prefijo de pais).
        inner.Terceros.Add(new Tercero { Id = tercero, TenantId = Tenant, Nombre = "Juan Perez", Telefono = "3001112233" });
        // (1) caso de esta conversacion (abierto)
        inner.TaskItems.Add(OpenTask(conv, "T-1", "Cotizacion laser", BoardA, DateTimeOffset.UtcNow.AddDays(-2)));
        // (2) caso del mismo contacto creado por otra via (sin conversacion), CERRADO
        var cerrado = OpenTask(Guid.NewGuid(), "T-2", "Pedido anterior", BoardB, DateTimeOffset.UtcNow.AddDays(-5));
        cerrado.ConversationId = null; cerrado.TerceroId = tercero; cerrado.RequesterPhone = null; cerrado.Status = TaskItemStatus.Closed;
        inner.TaskItems.Add(cerrado);
        // (3) caso de OTRO cliente: no debe aparecer
        var otro = OpenTask(Guid.NewGuid(), "T-3", "Otro cliente", BoardA, DateTimeOffset.UtcNow);
        otro.RequesterPhone = "573009998877";
        inner.TaskItems.Add(otro);
        inner.SaveChanges();

        using (AiToolRunContext.Begin(conv, null, null, null, allowedBoardIds: null))
        {
            var (r, closes) = await RunAsync(ts, "casos_del_cliente", new { });
            Assert.False(closes); // solo lectura: no cierra la atencion
            var casos = r.GetProperty("casos").EnumerateArray().ToList();
            Assert.Equal(new[] { "T-1", "T-2" }, casos.Select(c => c.GetProperty("numero").GetString()).ToArray());
            Assert.True(casos[0].GetProperty("abierto").GetBoolean());
            Assert.False(casos[1].GetProperty("abierto").GetBoolean());
            Assert.Equal("cerrado", casos[1].GetProperty("estado").GetString());
        }
    }

    [Fact]
    public async Task CasosDelCliente_devuelve_maximo_5_mas_recientes()
    {
        var conv = Guid.NewGuid();
        var (ts, _, inner) = NewToolset();
        for (var i = 1; i <= 7; i++)
        {
            inner.TaskItems.Add(OpenTask(conv, $"T-{i}", $"Caso {i}", BoardA, DateTimeOffset.UtcNow.AddDays(-i)));
        }
        inner.SaveChanges();
        using (AiToolRunContext.Begin(conv, null, null, null, allowedBoardIds: null))
        {
            var (r, _) = await RunAsync(ts, "casos_del_cliente", new { });
            var numeros = r.GetProperty("casos").EnumerateArray().Select(c => c.GetProperty("numero").GetString()).ToArray();
            Assert.Equal(new[] { "T-1", "T-2", "T-3", "T-4", "T-5" }, numeros);
        }
    }

    [Fact]
    public async Task AnotarCaso_abierto_agrega_anotacion_cierra_turno_y_marca_tocado()
    {
        var conv = Guid.NewGuid();
        var (ts, tasks, inner) = NewToolset();
        var caso = OpenTask(conv, "T-1", "Cotizacion laser", BoardA, DateTimeOffset.UtcNow.AddDays(-1));
        inner.TaskItems.Add(caso);
        inner.SaveChanges();
        using (AiToolRunContext.Begin(conv, null, null, null, allowedBoardIds: null))
        {
            var (r, closes) = await RunAsync(ts, "anotar_caso", new { numero = "T-1", texto = "El cliente pregunta por la entrega" });
            Assert.True(r.GetProperty("ok").GetBoolean());
            Assert.Equal("T-1", r.GetProperty("ticket").GetString());
            Assert.True(closes); // dispara la notificacion de cierre
            Assert.Equal(new[] { caso.Id }, AiToolRunContext.TouchedTaskIds);

            // Repetir en el mismo turno no duplica la anotacion.
            await RunAsync(ts, "anotar_caso", new { numero = "T-1", texto = "El cliente pregunta por la entrega" });
        }
        Assert.Single(tasks.Comments);
        Assert.Equal((caso.Id, "El cliente pregunta por la entrega"), tasks.Comments[0]);
        Assert.Equal(0, tasks.CreateCalls);
    }

    [Fact]
    public async Task AnotarCaso_cerrado_se_rechaza()
    {
        var conv = Guid.NewGuid();
        var (ts, tasks, inner) = NewToolset();
        var caso = OpenTask(conv, "T-1", "Cotizacion laser", BoardA, DateTimeOffset.UtcNow.AddDays(-1));
        caso.Status = TaskItemStatus.Done;
        inner.TaskItems.Add(caso);
        inner.SaveChanges();
        using (AiToolRunContext.Begin(conv, null, null, null, allowedBoardIds: null))
        {
            var (r, closes) = await RunAsync(ts, "anotar_caso", new { numero = "T-1", texto = "hola" });
            Assert.False(r.GetProperty("ok").GetBoolean());
            Assert.Contains("crear_tarea", r.GetProperty("error").GetString());
            Assert.False(closes);
            Assert.Empty(AiToolRunContext.TouchedTaskIds);
        }
        Assert.Empty(tasks.Comments);
    }

    [Fact]
    public async Task AnotarCaso_de_otro_cliente_se_rechaza()
    {
        var conv = Guid.NewGuid();
        var (ts, tasks, inner) = NewToolset();
        inner.Conversations.Add(new Conversation { Id = conv, TenantId = Tenant, ContactPhone = "573001112233" });
        var ajeno = OpenTask(Guid.NewGuid(), "T-9", "Caso ajeno", BoardA, DateTimeOffset.UtcNow);
        ajeno.RequesterPhone = "573009998877";
        inner.TaskItems.Add(ajeno);
        inner.SaveChanges();
        using (AiToolRunContext.Begin(conv, null, null, null, allowedBoardIds: null))
        {
            var (r, _) = await RunAsync(ts, "anotar_caso", new { numero = "T-9", texto = "hola" });
            Assert.False(r.GetProperty("ok").GetBoolean());
            Assert.Contains("no es de este cliente", r.GetProperty("error").GetString());
        }
        Assert.Empty(tasks.Comments);
    }

    [Fact]
    public async Task CrearTarea_otro_tablero_crea_nueva()
    {
        // Multi-tema: la tarea previa de la MISMA conversacion esta en OTRO tablero (Tablero B); un cierre que
        // enruta a Tablero A crea una tarea NUEVA ahi (board_id distinto -> no deduplica).
        var conv = Guid.NewGuid();
        var (ts, tasks, inner) = NewToolset();
        inner.TaskItems.Add(new TaskItem
        {
            TenantId = Tenant,
            Number = "T-777",
            Title = "Necesito ayuda",
            Description = null,
            BoardId = BoardB,
            RequesterPhone = "573001112233",
            IsArchived = false,
            ConversationId = conv,
            CreatedAt = DateTimeOffset.UtcNow
        });
        inner.SaveChanges();
        using (AiToolRunContext.Begin(conv, null, null, null, allowedBoardIds: null))
        {
            await ts.ExecuteAsync("crear_tarea",
                CreateArgs("Tablero A", "Necesito ayuda", telefono: "573001112233"), Guid.NewGuid(), true);
            Assert.Equal(1, tasks.CreateCalls);
        }
    }

    [Fact]
    public async Task CrearTarea_previa_archivada_crea_nueva()
    {
        // El lead previo ya se resolvio/archivo: un nuevo cierre en la misma conversacion+tablero crea nueva.
        var conv = Guid.NewGuid();
        var (ts, tasks, inner) = NewToolset();
        inner.TaskItems.Add(new TaskItem
        {
            TenantId = Tenant,
            Number = "T-777",
            Title = "Necesito ayuda",
            Description = null,
            BoardId = BoardA,
            RequesterPhone = "573001112233",
            IsArchived = true,
            ConversationId = conv,
            CreatedAt = DateTimeOffset.UtcNow
        });
        inner.SaveChanges();
        using (AiToolRunContext.Begin(conv, null, null, null, allowedBoardIds: null))
        {
            await ts.ExecuteAsync("crear_tarea",
                CreateArgs("Tablero A", "Necesito ayuda", telefono: "573001112233"), Guid.NewGuid(), true);
            Assert.Equal(1, tasks.CreateCalls);
        }
    }

    [Fact]
    public async Task CrearTarea_telefono_real_de_conversacion_gana_sobre_el_del_modelo()
    {
        // ADR-0101 rev.2: el telefono REAL (ContactPhone de la conversacion) gana sobre el que pasa el modelo
        // en cliente_telefono (que suele alucinar). Ademas se estampa el ConversationId en la tarea.
        var conv = Guid.NewGuid();
        var (ts, tasks, inner) = NewToolset();
        inner.Conversations.Add(new Conversation { Id = conv, TenantId = Tenant, ContactPhone = "573001112233" });
        inner.SaveChanges();
        using (AiToolRunContext.Begin(conv, null, null, null, allowedBoardIds: null))
        {
            await ts.ExecuteAsync("crear_tarea",
                CreateArgs("Tablero A", "Necesito ayuda", telefono: "999-INVENTADO"), Guid.NewGuid(), true);
            Assert.Equal(1, tasks.CreateCalls);
            Assert.Equal("573001112233", tasks.LastRequest!.RequesterPhone);
            Assert.Equal(conv, tasks.LastRequest!.ConversationId);
        }
    }
}
