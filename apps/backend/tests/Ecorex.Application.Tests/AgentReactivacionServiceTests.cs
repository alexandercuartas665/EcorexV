using Ecorex.Application.Admin;
using Ecorex.Application.Common;
using Ecorex.Application.Notifications;
using Ecorex.Application.Tenancy;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Xunit;

namespace Ecorex.Application.Tests;

/// <summary>
/// Motor de la SECUENCIA DE REACTIVACION (AgentReactivacionService.RunTenantAsync): elige el siguiente paso
/// pendiente segun las horas de inactividad desde el ultimo entrante y respeta la ventana de 24h de Meta
/// (texto libre &lt;=24h, plantilla &gt;24h, omitir si no hay plantilla). Reinicia al responder el cliente y
/// no toca conversaciones cerradas ni con opt-out. Corre sobre EF InMemory + fakes de envio.
/// </summary>
public class AgentReactivacionServiceTests
{
    private static readonly Guid Tenant = Guid.NewGuid();

    private sealed class InnerDb(DbContextOptions<InnerDb> options) : DbContext(options)
    {
        public DbSet<AiAgent> AiAgents => Set<AiAgent>();
        public DbSet<AiAgentLineBinding> AiAgentLineBindings => Set<AiAgentLineBinding>();
        public DbSet<Conversation> Conversations => Set<Conversation>();
        public DbSet<Message> Messages => Set<Message>();
        public DbSet<TenantBlockedNumber> TenantBlockedNumbers => Set<TenantBlockedNumber>();
        public DbSet<Lead> Leads => Set<Lead>();
        public DbSet<TaskItem> TaskItems => Set<TaskItem>();
        public DbSet<WorkflowStepHistory> WorkflowStepHistories => Set<WorkflowStepHistory>();
        public DbSet<AiAgentRunLog> AiAgentRunLogs => Set<AiAgentRunLog>();
        public DbSet<Tenant> Tenants => Set<Tenant>();

        protected override void OnModelCreating(ModelBuilder b)
        {
            b.Entity<Message>(e => e.Ignore(x => x.Conversation));
            b.Entity<AiAgentLineBinding>(e => { e.Ignore(x => x.Agent); e.Ignore(x => x.WhatsAppLine); });
            b.Entity<Lead>(e => e.Ignore(x => x.Stage));
            b.Entity<TaskItem>(e =>
            {
                e.Ignore(x => x.ActivityType); e.Ignore(x => x.Subcategoria); e.Ignore(x => x.Entidad);
                e.Ignore(x => x.Tercero); e.Ignore(x => x.AssigneeTenantUser); e.Ignore(x => x.Board);
                e.Ignore(x => x.Column); e.Ignore(x => x.Project); e.Ignore(x => x.Milestone);
                e.Ignore(x => x.WorkflowInstance); e.Ignore(x => x.Parent); e.Ignore(x => x.SourceTask);
            });
            b.Entity<WorkflowStepHistory>(e => { e.Ignore(x => x.Instance); e.Ignore(x => x.Node); });
        }
    }

    // Reloj fijo para controlar "ahora".
    private sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    // Conector: registra los envios de texto libre; el resto no se usa en estos tests.
    private sealed class FakeConnector : IWhatsAppConnectorService
    {
        public List<(Guid LineId, string Phone, string Text)> TextSends { get; } = new();
        public bool NextOk = true;

        public Task<LineSendResult> SendTestAsync(Guid lineId, string phone, string text, Guid actorUserId, string? remoteJid = null, CancellationToken cancellationToken = default)
        {
            TextSends.Add((lineId, phone, text));
            return Task.FromResult(new LineSendResult(NextOk, NextOk ? null : "fallo", NextOk ? "ext-" + TextSends.Count : null));
        }

        public Task<EvolutionServerSettingDto> GetServerAsync(CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<EvolutionServerSettingDto?> SetServerAsync(SetEvolutionServerRequest request, Guid actorUserId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<LineConnectResult> ConnectLineAsync(Guid lineId, Guid actorUserId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<WhatsAppLineDto?> RefreshAsync(Guid lineId, Guid actorUserId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<bool> DisconnectAsync(Guid lineId, Guid actorUserId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<bool> DeleteLineAsync(Guid lineId, Guid actorUserId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<int> ApplyWebhookToConnectedLinesAsync(Guid actorUserId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<LineSendResult> SendTemplateAsync(Guid lineId, string phone, string templateName, string language, IReadOnlyList<string> bodyParams, Guid actorUserId, string? headerMediaType = null, string? headerMediaUrl = null, string? headerMediaFileName = null, string? attachmentBase64 = null, string? attachmentMime = null, string? attachmentFileName = null, IReadOnlyList<WhatsAppUrlButtonParam>? urlButtons = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<LineSendResult> SendMediaAsync(Guid lineId, string phone, MessageMediaType mediaType, string base64, string? mimeType, string? fileName, string? caption, Guid actorUserId, string? remoteJid = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<LineSendResult> SendLocationAsync(Guid lineId, string phone, double latitude, double longitude, string? name, Guid actorUserId, string? remoteJid = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<LineSendResult> DeleteMessageForEveryoneAsync(Guid lineId, string phone, string messageId, string? remoteJid = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<LineSendResult> SendReactionAsync(Guid lineId, string phone, string externalMessageId, string emoji, string? remoteJid = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<EvolutionMediaResult> FetchInboundMediaAsync(Guid lineId, string messageKeyId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<WhatsAppDeliveryProbeResult> ProbeDeliveryStatusAsync(Guid lineId, string externalId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }

    // Sender de notificaciones: registra los envios de plantilla; el resto no se usa.
    private sealed class FakeSender : INotificationChannelSender
    {
        public List<(Guid LineId, string Phone, string Template)> TemplateSends { get; } = new();
        public bool NextOk = true;
        public string Error = "test-fail";
        public HashSet<Guid> LineasQueFallan { get; } = new();

        public Task<WhatsAppSendOutcome> SendWhatsAppTemplateAsync(Guid lineId, string phone, string templateName, string? language, IReadOnlyDictionary<string, string> tokens, Guid actorUserId, string? attachmentBase64 = null, string? attachmentMime = null, string? attachmentFileName = null, string? headerMediaTypeOverride = null, string? headerMediaUrlOverride = null, string? headerMediaFileNameOverride = null, IReadOnlyDictionary<string, string>? decisionLinksByButtonLabel = null, CancellationToken cancellationToken = default)
        {
            TemplateSends.Add((lineId, phone, templateName));
            var ok = NextOk && !LineasQueFallan.Contains(lineId);
            return Task.FromResult(new WhatsAppSendOutcome(ok, ok ? null : Error));
        }

        public Task<bool> SendEmailAsync(string toEmail, string subject, string htmlBody, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<bool> SendWhatsAppGroupAsync(Guid lineId, string groupJid, string text, Guid actorUserId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<bool> SendWhatsAppDocumentAsync(Guid lineId, string phone, string base64, string? mimeType, string? fileName, string? caption, Guid actorUserId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<bool> SendTelegramAsync(string chatId, string text, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }

    private sealed class FakeAudit : IAuditWriter
    {
        public void Write(Guid actorUserId, string actionName, string entityName, Guid? entityId, object? previousValue, object? newValue, Guid? tenantId = null, string? reason = null, AuditActorType actorType = AuditActorType.Human) { }
    }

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
        public DbSet<Tercero> Terceros => throw new NotSupportedException();
        public DbSet<Conversation> Conversations => inner.Conversations;

        public DbSet<PlatformUser> PlatformUsers => throw new NotSupportedException();
        public DbSet<TenantUser> TenantUsers => throw new NotSupportedException();
        public DbSet<Tenant> Tenants => inner.Tenants;
        public DbSet<TenantEmailConfig> TenantEmailConfigs => throw new NotSupportedException();
        public DbSet<TenantTelegramConfig> TenantTelegramConfigs => throw new NotSupportedException();
        public DbSet<Ecorex.Domain.Entities.RetellVoiceLine> RetellVoiceLines => throw new NotSupportedException();
        public DbSet<Ecorex.Domain.Entities.VoiceCall> VoiceCalls => throw new NotSupportedException();
        public DbSet<Ecorex.Domain.Entities.RetellAgentMap> RetellAgentMaps => throw new NotSupportedException();
        public DbSet<StorageConfig> StorageConfigs => throw new NotSupportedException();
        public DbSet<Asesor> Asesores => throw new NotSupportedException();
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
        public DbSet<Lead> Leads => inner.Leads;
        public DbSet<LeadActivity> LeadActivities => throw new NotSupportedException();
        public DbSet<LeadNote> LeadNotes => throw new NotSupportedException();
        public DbSet<LeadFile> LeadFiles => throw new NotSupportedException();
        public DbSet<ContactImportBatch> ContactImportBatches => throw new NotSupportedException();
        public DbSet<ContactSearchRun> ContactSearchRuns => throw new NotSupportedException();
        public DbSet<EmailTemplate> EmailTemplates => throw new NotSupportedException();
        public DbSet<FollowUpTask> FollowUpTasks => throw new NotSupportedException();
        public DbSet<Message> Messages => inner.Messages;
        public DbSet<TenantBlockedNumber> TenantBlockedNumbers => inner.TenantBlockedNumbers;
        public DbSet<MessageTemplate> MessageTemplates => throw new NotSupportedException();
        public DbSet<QuoteTemplate> QuoteTemplates => throw new NotSupportedException();
        public DbSet<TemplateAsset> TemplateAssets => throw new NotSupportedException();
        public DbSet<AiAgent> AiAgents => inner.AiAgents;
        public DbSet<AiAgentResource> AiAgentResources => throw new NotSupportedException();
        public DbSet<AiAgentPrompt> AiAgentPrompts => throw new NotSupportedException();
        public DbSet<AiAgentCacheField> AiAgentCacheFields => throw new NotSupportedException();
        public DbSet<AiAgentCacheValue> AiAgentCacheValues => throw new NotSupportedException();
        public DbSet<AiAgentLineBinding> AiAgentLineBindings => inner.AiAgentLineBindings;
        public DbSet<AiAgentRunLog> AiAgentRunLogs => inner.AiAgentRunLogs;
        public DbSet<AiUsageLog> AiUsageLogs => throw new NotSupportedException();
        public DbSet<AutomationRule> AutomationRules => throw new NotSupportedException();
        public DbSet<TaskBoard> TaskBoards => throw new NotSupportedException();
        public DbSet<TaskBoardColumn> TaskBoardColumns => throw new NotSupportedException();
        public DbSet<TaskCard> TaskCards => throw new NotSupportedException();
        public DbSet<TaskCardAssignment> TaskCardAssignments => throw new NotSupportedException();
        public DbSet<TaskCardTag> TaskCardTags => throw new NotSupportedException();
        public DbSet<TaskCardTagAssignment> TaskCardTagAssignments => throw new NotSupportedException();
        public DbSet<TaskCardChecklistItem> TaskCardChecklistItems => throw new NotSupportedException();
        public DbSet<TaskCardActivity> TaskCardActivities => throw new NotSupportedException();
        public DbSet<TaskCardAttachment> TaskCardAttachments => throw new NotSupportedException();
        public DbSet<ActivityType> ActivityTypes => throw new NotSupportedException();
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
        public DbSet<TaskItemActivity> TaskItemActivities => throw new NotSupportedException();
        public DbSet<Notification> Notifications => throw new NotSupportedException();
        public DbSet<TaskItemAttachment> TaskItemAttachments => throw new NotSupportedException();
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
        public DbSet<WorkflowStepHistory> WorkflowStepHistories => inner.WorkflowStepHistories;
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
    // ---- Helpers ----

    private static (AgentReactivacionService Svc, InnerDb Inner, FakeConnector Conn, FakeSender Sender) NewService(DateTimeOffset now)
    {
        var inner = new InnerDb(new DbContextOptionsBuilder<InnerDb>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        var conn = new FakeConnector();
        var sender = new FakeSender();
        var svc = new AgentReactivacionService(new FakeAppDb(inner), conn, sender, new FakeAudit(), new FixedClock(now));
        return (svc, inner, conn, sender);
    }

    private static Guid SeedAgent(InnerDb inner, AgentReactivacionConfig cfg)
    {
        var agent = new AiAgent
        {
            TenantId = Tenant,
            Name = "Agente",
            SystemPrompt = "",
            IsActive = true,
            Provider = AiProvider.Gemini,
            ReactivacionJson = cfg.Serialize()
        };
        inner.AiAgents.Add(agent);
        return agent.Id;
    }

    private static Guid SeedLine(InnerDb inner, Guid agentId)
    {
        var lineId = Guid.NewGuid();
        inner.AiAgentLineBindings.Add(new AiAgentLineBinding
        {
            TenantId = Tenant,
            AgentId = agentId,
            WhatsAppLineId = lineId,
            IsConnected = true
        });
        return lineId;
    }

    private static Conversation SeedConversation(InnerDb inner, Guid lineId, string phone = "573001112233", Guid? leadId = null)
    {
        var conv = new Conversation
        {
            TenantId = Tenant,
            ContactPhone = phone,
            WhatsAppLineId = lineId,
            LeadId = leadId,
            LastMessageAt = DateTimeOffset.UtcNow
        };
        inner.Conversations.Add(conv);
        return conv;
    }

    private static void SeedInbound(InnerDb inner, Guid convId, DateTimeOffset at)
    {
        inner.Messages.Add(new Message
        {
            TenantId = Tenant,
            ConversationId = convId,
            Direction = MessageDirection.Inbound,
            Body = "hola",
            MessageType = "text",
            SentAt = at
        });
    }

    private static AgentReactivacionConfig Cfg(params AgentReactivacionPaso[] pasos) => new(true, pasos);

    private static void SeedTenant(InnerDb inner, string? tz = "America/Bogota")
    {
        inner.Tenants.Add(new Tenant { Id = Tenant, Name = "Tenant", TimeZoneId = tz });
    }

    // Escenario estandar: paso de texto a las 4h, ultimo entrante hace 5h, corrida a la hora UTC dada.
    private static async Task<(int Sent, InnerDb Inner, FakeConnector Conn)> RunConVentana(
        DateTimeOffset nowUtc, int? inicio, int? fin, IReadOnlyList<DayOfWeek>? dias = null, string? tz = "America/Bogota")
    {
        var (svc, inner, conn, _) = NewService(nowUtc);
        SeedTenant(inner, tz);
        var agentId = SeedAgent(inner, new AgentReactivacionConfig(true,
            new[] { new AgentReactivacionPaso(4, "Sigues ahi?") }, inicio, fin, dias));
        var lineId = SeedLine(inner, agentId);
        var conv = SeedConversation(inner, lineId);
        SeedInbound(inner, conv.Id, nowUtc.AddHours(-5));
        inner.SaveChanges();
        var sent = await svc.RunTenantAsync();
        return (sent, inner, conn);
    }

    // 2026-12-09 es miercoles. Bogota = UTC-5 (sin horario de verano).
    private static DateTimeOffset Bogota(int day, int hour) => new DateTimeOffset(2026, 12, day, 0, 0, 0, TimeSpan.FromHours(-5)).AddHours(hour);

    // ---- Ventana horaria ----

    [Fact]
    public async Task Ventana_dentro_envia_y_avanza()
    {
        var (sent, inner, conn) = await RunConVentana(Bogota(9, 9), 7, 20);
        Assert.Equal(1, sent);
        Assert.Single(conn.TextSends);
        Assert.Equal(1, inner.Conversations.Single().ReactivacionUltimoPaso);
    }

    [Fact]
    public async Task Ventana_madrugada_pospone_sin_avanzar()
    {
        var (sent, inner, conn) = await RunConVentana(Bogota(9, 1), 7, 20);   // 01:00 Bogota
        Assert.Equal(0, sent);
        Assert.Empty(conn.TextSends);
        var conv = inner.Conversations.Single();
        Assert.Equal(0, conv.ReactivacionUltimoPaso);
        Assert.Null(conv.ReactivacionUltimoEnvioAt);
        Assert.Empty(inner.AiAgentRunLogs);   // sin bitacora por ciclo nocturno
    }

    [Fact]
    public async Task Ventana_hora_fin_es_exclusiva()
    {
        var (sent, _, _) = await RunConVentana(Bogota(9, 20), 7, 20);   // 20:00 ya esta fuera
        Assert.Equal(0, sent);
    }

    [Fact]
    public async Task Sin_ventana_corre_24_7()
    {
        var (sent, _, conn) = await RunConVentana(Bogota(9, 1), null, null);
        Assert.Equal(1, sent);
        Assert.Single(conn.TextSends);
    }

    [Fact]
    public async Task Ventana_que_cruza_medianoche()
    {
        Assert.Equal(1, (await RunConVentana(Bogota(9, 1), 20, 6)).Sent);   // 01:00 dentro de 20..6
        Assert.Equal(0, (await RunConVentana(Bogota(9, 9), 20, 6)).Sent);   // 09:00 fuera
    }

    [Fact]
    public async Task Dia_no_permitido_pospone()
    {
        var lunASab = new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday };
        var (domingo, innerDom, _) = await RunConVentana(Bogota(13, 9), 7, 20, lunASab);   // 13-dic = domingo
        Assert.Equal(0, domingo);
        Assert.Equal(0, innerDom.Conversations.Single().ReactivacionUltimoPaso);
        Assert.Equal(1, (await RunConVentana(Bogota(12, 9), 7, 20, lunASab)).Sent);         // sabado
    }

    [Fact]
    public async Task Ventana_usa_la_zona_del_tenant_no_UTC()
    {
        // 23:00 UTC = 18:00 Bogota: en UTC estaria FUERA de 7..20, en la zona del tenant esta DENTRO -> envia.
        var at = new DateTimeOffset(2026, 12, 9, 23, 0, 0, TimeSpan.Zero);
        Assert.Equal(1, (await RunConVentana(at, 7, 20)).Sent);
    }

    [Fact]
    public async Task Tenant_sin_zona_usa_Bogota()
    {
        var at = new DateTimeOffset(2026, 12, 9, 23, 0, 0, TimeSpan.Zero);   // 18:00 Bogota
        Assert.Equal(1, (await RunConVentana(at, 7, 20, tz: null)).Sent);
    }

    [Fact]
    public void Config_ventana_round_trip_json()
    {
        var cfg = new AgentReactivacionConfig(true, new[] { new AgentReactivacionPaso(4, "x") }, 7, 20,
            new[] { DayOfWeek.Monday, DayOfWeek.Saturday });
        var back = AgentReactivacionConfig.Parse(cfg.Serialize());
        Assert.Equal(7, back.VentanaInicioHora);
        Assert.Equal(20, back.VentanaFinHora);
        Assert.Equal(new[] { DayOfWeek.Monday, DayOfWeek.Saturday }, back.DiasPermitidos);
        Assert.True(back.TieneVentana);
        // JSON viejo (sin ventana) sigue siendo 24/7.
        var viejo = AgentReactivacionConfig.Parse("{\"habilitada\":true,\"pasos\":[{\"offsetHoras\":4,\"mensajeTexto\":\"x\"}]}");
        Assert.False(viejo.TieneVentana);
        Assert.True(viejo.PermiteEnviar(new DateTime(2026, 12, 9, 3, 0, 0)));
    }

    // ---- Tests ----

    [Fact]
    public async Task Paso_dentro_de_24h_usa_texto_libre()
    {
        var now = DateTimeOffset.UtcNow;
        var (svc, inner, conn, sender) = NewService(now);
        var agentId = SeedAgent(inner, Cfg(
            new AgentReactivacionPaso(4, "Sigues ahi?"),
            new AgentReactivacionPaso(24, null, "plantilla24", "es"),
            new AgentReactivacionPaso(72, null, "plantilla72", "es")));
        var lineId = SeedLine(inner, agentId);
        var conv = SeedConversation(inner, lineId);
        SeedInbound(inner, conv.Id, now.AddHours(-5));   // ultimo entrante hace 5h
        inner.SaveChanges();

        var sent = await svc.RunTenantAsync();

        Assert.Equal(1, sent);
        Assert.Single(conn.TextSends);                       // texto libre (<=24h)
        Assert.Equal("Sigues ahi?", conn.TextSends[0].Text);
        Assert.Empty(sender.TemplateSends);                  // NO plantilla
        Assert.Equal(1, inner.Conversations.Single().ReactivacionUltimoPaso);
    }

    [Fact]
    public async Task Paso_fuera_de_24h_usa_plantilla()
    {
        var now = DateTimeOffset.UtcNow;
        var (svc, inner, conn, sender) = NewService(now);
        var agentId = SeedAgent(inner, Cfg(new AgentReactivacionPaso(24, "texto", "plantilla24", "es")));
        var lineId = SeedLine(inner, agentId);
        var conv = SeedConversation(inner, lineId);
        SeedInbound(inner, conv.Id, now.AddHours(-30));   // hace 30h -> ventana cerrada
        inner.SaveChanges();

        var sent = await svc.RunTenantAsync();

        Assert.Equal(1, sent);
        Assert.Single(sender.TemplateSends);                 // PLANTILLA (>24h)
        Assert.Equal("plantilla24", sender.TemplateSends[0].Template);
        Assert.Empty(conn.TextSends);                        // NUNCA texto libre >24h
        Assert.Equal(1, inner.Conversations.Single().ReactivacionUltimoPaso);
    }

    [Fact]
    public async Task Fuera_de_24h_sin_plantilla_se_omite_y_loguea()
    {
        var now = DateTimeOffset.UtcNow;
        var (svc, inner, conn, sender) = NewService(now);
        var agentId = SeedAgent(inner, Cfg(new AgentReactivacionPaso(24, "solo texto", null, null)));
        var lineId = SeedLine(inner, agentId);
        var conv = SeedConversation(inner, lineId);
        SeedInbound(inner, conv.Id, now.AddHours(-30));   // >24h y sin plantilla
        inner.SaveChanges();

        var sent = await svc.RunTenantAsync();

        Assert.Equal(0, sent);
        Assert.Empty(conn.TextSends);
        Assert.Empty(sender.TemplateSends);
        Assert.Equal(1, inner.Conversations.Single().ReactivacionUltimoPaso);   // paso omitido = avanzado
        Assert.Contains(inner.AiAgentRunLogs, l => l.Title!.Contains("omitido"));
    }

    [Fact]
    public async Task Cliente_responde_reinicia_la_secuencia()
    {
        var now = DateTimeOffset.UtcNow;
        var (svc, inner, conn, _) = NewService(now);
        var agentId = SeedAgent(inner, Cfg(new AgentReactivacionPaso(4, "Sigues ahi?")));
        var lineId = SeedLine(inner, agentId);
        var conv = SeedConversation(inner, lineId);
        // Ya se envio el paso 1 hace 2h; luego el cliente respondio hace 1h (DESPUES del seguimiento).
        conv.ReactivacionUltimoPaso = 1;
        conv.ReactivacionUltimoEnvioAt = now.AddHours(-2);
        SeedInbound(inner, conv.Id, now.AddHours(-1));
        inner.SaveChanges();

        var sent = await svc.RunTenantAsync();

        Assert.Equal(0, sent);                                   // el cliente revivio: no reenvia
        Assert.Empty(conn.TextSends);
        Assert.Equal(0, inner.Conversations.Single().ReactivacionUltimoPaso);   // secuencia reiniciada
    }

    [Fact]
    public async Task Lead_cerrado_no_envia()
    {
        var now = DateTimeOffset.UtcNow;
        var (svc, inner, conn, sender) = NewService(now);
        var agentId = SeedAgent(inner, Cfg(new AgentReactivacionPaso(4, "Sigues ahi?")));
        var lineId = SeedLine(inner, agentId);
        var lead = new Lead { TenantId = Tenant, ContactName = "Cliente", Status = LeadStatus.Lost };
        inner.Leads.Add(lead);
        var conv = SeedConversation(inner, lineId, leadId: lead.Id);
        SeedInbound(inner, conv.Id, now.AddHours(-5));
        inner.SaveChanges();

        var sent = await svc.RunTenantAsync();

        Assert.Equal(0, sent);
        Assert.Empty(conn.TextSends);
        Assert.Empty(sender.TemplateSends);
    }

    // ---- Solo rescate: quien ya llego a tarea o lead no recibe nada ----

    private static async Task<(int Sent, InnerDb Inner, FakeConnector Conn)> RunRescate(Action<InnerDb, Conversation> seed)
    {
        var now = DateTimeOffset.UtcNow;
        var (svc, inner, conn, _) = NewService(now);
        var agentId = SeedAgent(inner, Cfg(new AgentReactivacionPaso(4, "Sigues ahi?")));
        var conv = SeedConversation(inner, SeedLine(inner, agentId), phone: "573001112233");
        SeedInbound(inner, conv.Id, now.AddHours(-5));
        seed(inner, conv);
        inner.SaveChanges();
        return (await svc.RunTenantAsync(), inner, conn);
    }

    private static TaskItem Tarea(Guid? convId = null, string? phone = null, TaskItemStatus status = TaskItemStatus.Active)
        => new() { TenantId = Tenant, Number = "T1", Title = "Lead", ConversationId = convId, RequesterPhone = phone, Status = status };

    private static void AssertNoEscribe((int Sent, InnerDb Inner, FakeConnector Conn) r)
    {
        Assert.Equal(0, r.Sent);
        Assert.Empty(r.Conn.TextSends);
        Assert.Equal(0, r.Inner.Conversations.Single().ReactivacionUltimoPaso);
    }

    [Theory]
    [InlineData(TaskItemStatus.Active)]
    [InlineData(TaskItemStatus.Closed)]
    public async Task Con_tarea_de_la_conversacion_no_envia(TaskItemStatus status)
        => AssertNoEscribe(await RunRescate((db, c) => db.TaskItems.Add(Tarea(c.Id, status: status))));

    [Theory]
    [InlineData("3001112233")]
    [InlineData("+57 300 111 2233")]
    public async Task Con_tarea_o_lead_de_su_telefono_no_envia(string phone)
    {
        AssertNoEscribe(await RunRescate((db, _) => db.TaskItems.Add(Tarea(phone: phone))));
        AssertNoEscribe(await RunRescate((db, _) => db.Leads.Add(new Lead { TenantId = Tenant, ContactName = "C", ContactPhone = phone })));
    }

    [Fact]
    public async Task Con_lead_abierto_no_envia()
    {
        var lead = new Lead { TenantId = Tenant, ContactName = "Cliente", Status = LeadStatus.Open };
        AssertNoEscribe(await RunRescate((db, c) => { db.Leads.Add(lead); c.LeadId = lead.Id; }));
    }

    [Fact]
    public async Task Tarea_o_lead_de_otro_contacto_si_rescata()
    {
        var r = await RunRescate((db, _) =>
        {
            db.TaskItems.Add(Tarea(Guid.NewGuid(), "3109992233"));   // mismos 4 ultimos digitos, otro numero
            db.Leads.Add(new Lead { TenantId = Tenant, ContactName = "Otro", ContactPhone = "3109992233" });
        });
        Assert.Equal(1, r.Sent);
        Assert.Single(r.Conn.TextSends);
    }

    [Fact]
    public async Task Numero_en_lista_negra_no_recibe_reactivacion()
    {
        var now = DateTimeOffset.UtcNow;
        var (svc, inner, conn, _) = NewService(now);
        var agentId = SeedAgent(inner, Cfg(new AgentReactivacionPaso(4, "Sigues ahi?")));
        var lineId = SeedLine(inner, agentId);
        var conv = SeedConversation(inner, lineId, phone: "573001112233");
        inner.TenantBlockedNumbers.Add(new TenantBlockedNumber { TenantId = Tenant, Phone = "573001112233" });
        SeedInbound(inner, conv.Id, now.AddHours(-5));
        inner.SaveChanges();

        var sent = await svc.RunTenantAsync();

        Assert.Equal(0, sent);
        Assert.Empty(conn.TextSends);
    }

    [Fact]
    public async Task Solo_conversaciones_de_las_lineas_del_agente()
    {
        var now = DateTimeOffset.UtcNow;
        var (svc, inner, conn, _) = NewService(now);
        var agentId = SeedAgent(inner, Cfg(new AgentReactivacionPaso(4, "Sigues ahi?")));
        SeedLine(inner, agentId);                            // el agente esta en su propia linea
        var otraLinea = Guid.NewGuid();                      // linea SIN binding a este agente
        var conv = SeedConversation(inner, otraLinea);
        SeedInbound(inner, conv.Id, now.AddHours(-5));
        inner.SaveChanges();

        var sent = await svc.RunTenantAsync();

        Assert.Equal(0, sent);                               // no toca conversaciones de otras lineas
        Assert.Empty(conn.TextSends);
    }

    // ---- Rechazos del proveedor, saldo y vencimiento ----

    private const string SinSaldo = "The account balance is insufficient.";

    // Otra corrida sobre la misma base, a otra hora.
    private static Task<int> Corrida(InnerDb inner, FakeSender sender, DateTimeOffset at)
        => new AgentReactivacionService(new FakeAppDb(inner), new FakeConnector(), sender, new FakeAudit(), new FixedClock(at)).RunTenantAsync();

    private static Conversation SeedDormida(InnerDb inner, Guid lineId, DateTimeOffset lastInbound, string phone = "573001112233")
    {
        var conv = SeedConversation(inner, lineId, phone);
        conv.LastMessageAt = lastInbound;
        SeedInbound(inner, conv.Id, lastInbound);
        return conv;
    }

    [Fact]
    public async Task Sin_saldo_pausa_la_linea_una_hora_y_luego_prueba_uno()
    {
        var now = DateTimeOffset.UtcNow;
        var (_, inner, _, sender) = NewService(now);
        var lineId = SeedLine(inner, SeedAgent(inner, Cfg(new AgentReactivacionPaso(48, null, "p48", "es"))));
        for (var i = 0; i < 3; i++) { SeedDormida(inner, lineId, now.AddHours(-50), "57300111220" + i); }
        inner.SaveChanges();
        sender.NextOk = false;
        sender.Error = SinSaldo;

        await Corrida(inner, sender, now);
        Assert.Single(sender.TemplateSends);                       // el primer rechazo detiene la linea
        await Corrida(inner, sender, now.AddMinutes(55));
        Assert.Single(sender.TemplateSends);                       // en pausa: nada
        await Corrida(inner, sender, now.AddMinutes(65));
        Assert.Equal(2, sender.TemplateSends.Count);               // una sola prueba por hora

        Assert.Equal(2, inner.AiAgentRunLogs.Count(l => l.Title == AgentReactivacionService.TituloSinSaldo));
        Assert.All(inner.Conversations, c => Assert.Equal(0, c.ReactivacionUltimoPaso));

        sender.NextOk = true;                                      // recargaron
        Assert.Equal(3, await Corrida(inner, sender, now.AddMinutes(130)));
    }

    [Fact]
    public async Task Sin_saldo_en_una_linea_no_frena_las_otras()
    {
        var now = DateTimeOffset.UtcNow;
        var (_, inner, _, sender) = NewService(now);
        var agentId = SeedAgent(inner, Cfg(new AgentReactivacionPaso(48, null, "p48", "es")));
        var sinSaldo = SeedLine(inner, agentId);
        var conSaldo = SeedLine(inner, agentId);
        SeedDormida(inner, sinSaldo, now.AddHours(-51), "573001112201");
        SeedDormida(inner, conSaldo, now.AddHours(-50), "573001112202");
        inner.SaveChanges();
        sender.LineasQueFallan.Add(sinSaldo);
        sender.Error = SinSaldo;

        Assert.Equal(1, await Corrida(inner, sender, now));
    }

    [Fact]
    public async Task Rechazo_del_contacto_espera_1h_y_luego_6h_y_guarda_el_motivo()
    {
        var now = DateTimeOffset.UtcNow;
        var (_, inner, _, sender) = NewService(now);
        var lineId = SeedLine(inner, SeedAgent(inner, Cfg(new AgentReactivacionPaso(48, null, "p48", "es"))));
        SeedDormida(inner, lineId, now.AddHours(-50));
        inner.SaveChanges();
        sender.NextOk = false;
        sender.Error = "Destino no soportado.";

        await Corrida(inner, sender, now);
        await Corrida(inner, sender, now.AddMinutes(30));
        Assert.Single(sender.TemplateSends);
        await Corrida(inner, sender, now.AddMinutes(61));          // 1h despues del primero
        Assert.Equal(2, sender.TemplateSends.Count);
        await Corrida(inner, sender, now.AddHours(6));             // aun no van 6h desde el segundo
        Assert.Equal(2, sender.TemplateSends.Count);
        await Corrida(inner, sender, now.AddHours(7.5));
        Assert.Equal(3, sender.TemplateSends.Count);

        Assert.All(inner.AiAgentRunLogs, l => Assert.Contains("Destino no soportado.", l.Content));
    }

    [Fact]
    public async Task Paso_vencido_no_se_envia_y_el_siguiente_vigente_si()
    {
        var now = DateTimeOffset.UtcNow;
        var (svc, inner, conn, sender) = NewService(now);
        var lineId = SeedLine(inner, SeedAgent(inner, Cfg(
            new AgentReactivacionPaso(4, "texto", "p4", "es"), new AgentReactivacionPaso(48, null, "p48", "es"))));
        var vigente = SeedDormida(inner, lineId, now.AddHours(-100), "573001112201");   // vencio el de 4h, no el de 48h
        var vencida = SeedDormida(inner, lineId, now.AddHours(-121), "573001112202");
        vencida.LastMessageAt = now.AddHours(-1);                                     // un asesor le escribio hace poco
        inner.SaveChanges();

        Assert.Equal(1, await svc.RunTenantAsync());
        Assert.Equal(("573001112201", "p48"), (sender.TemplateSends.Single().Phone, sender.TemplateSends.Single().Template));
        Assert.Empty(conn.TextSends);
        Assert.Equal(2, vigente.ReactivacionUltimoPaso);
        Assert.Equal(2, vencida.ReactivacionUltimoPaso);

        // Si el cliente vuelve a escribir, la secuencia arranca de nuevo.
        SeedInbound(inner, vencida.Id, now.AddHours(1));
        vencida.LastMessageAt = now.AddHours(1);
        inner.SaveChanges();
        var otro = new FakeConnector();
        await new AgentReactivacionService(new FakeAppDb(inner), otro, sender, new FakeAudit(), new FixedClock(now.AddHours(6))).RunTenantAsync();
        Assert.Equal("573001112202", otro.TextSends.Single().Phone);
    }

    [Fact]
    public async Task Las_conversaciones_viejas_no_tapan_a_las_recientes()
    {
        var now = DateTimeOffset.UtcNow;
        var (svc, inner, _, sender) = NewService(now);
        var lineId = SeedLine(inner, SeedAgent(inner, Cfg(new AgentReactivacionPaso(48, null, "p48", "es"))));
        for (var i = 0; i < 510; i++) { SeedDormida(inner, lineId, now.AddDays(-20), "5730011" + i.ToString("00000")); }
        SeedDormida(inner, lineId, now.AddHours(-50), "573109998877");
        inner.SaveChanges();

        Assert.Equal(1, await svc.RunTenantAsync());
        Assert.Equal("573109998877", sender.TemplateSends.Single().Phone);
    }

    [Theory]
    [InlineData("The account balance is insufficient.", true)]
    [InlineData("Insufficient funds", true)]
    [InlineData("Insufficient permissions", false)]
    [InlineData("Sending WhatsApp messages to Mainland China (+86) recipients is not supported.", false)]
    [InlineData(null, false)]
    public void Reconoce_la_falta_de_saldo(string? error, bool esperado)
        => Assert.Equal(esperado, AgentReactivacionService.EsSinSaldo(error));
}
