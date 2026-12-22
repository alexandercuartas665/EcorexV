using System.Text.Json;
using Ecorex.Application.Admin;
using Ecorex.Application.Common;
using Ecorex.Application.Gestor;
using Ecorex.Application.Tenancy;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Ecorex.Application.Tests;

/// <summary>
/// Tests unitarios del MOTOR de acciones por filtro de contactos (ADR-0056, Fase 2). Se corren sobre un
/// IApplicationDbContext en memoria (EF InMemory) con solo las entidades que el dispatcher toca; los
/// servicios de ejecucion (WhatsApp/Email/CRM) son dobles verificables. Comprueban:
///   1. un workflow con 2 contactos y 1 paso WhatsApp en ventana corre UNA vez (2 envios, 2 runs Sent);
///   2. re-correr NO reenvia (dedupe por ContactWorkflowRun);
///   3. si la ventana de horario NO esta vigente, no se envia nada.
/// El aislamiento cross-tenant vive en la matriz dual de Integration.Tests (no aqui).
/// </summary>
public class ContactWorkflowDispatcherTests
{
    private static readonly Guid TenantId = Guid.NewGuid();

    // ---- EF InMemory con solo lo que toca el dispatcher ----

    private sealed class InnerDb(DbContextOptions<InnerDb> options) : DbContext(options)
    {
        public DbSet<Tenant> Tenants => Set<Tenant>();
        public DbSet<Tercero> Terceros => Set<Tercero>();
        public DbSet<TerceroFiltro> TerceroFiltros => Set<TerceroFiltro>();
        public DbSet<ContactWorkflow> ContactWorkflows => Set<ContactWorkflow>();
        public DbSet<ContactWorkflowStep> ContactWorkflowSteps => Set<ContactWorkflowStep>();
        public DbSet<ContactWorkflowSchedule> ContactWorkflowSchedules => Set<ContactWorkflowSchedule>();
        public DbSet<ContactWorkflowRun> ContactWorkflowRuns => Set<ContactWorkflowRun>();
        public DbSet<WhatsAppLine> WhatsAppLines => Set<WhatsAppLine>();
        public DbSet<Conversation> Conversations => Set<Conversation>();
        public DbSet<EmailTemplate> EmailTemplates => Set<EmailTemplate>();
        public DbSet<TenantBlockedNumber> TenantBlockedNumbers => Set<TenantBlockedNumber>();

        protected override void OnModelCreating(ModelBuilder b)
        {
            // Ignora las navegaciones del Tercero que arrastran entidades ajenas al modelo de prueba.
            // 'Empresa' NO se ignora: es un self-FK (EmpresaId -> Tercero) que usa el dispatcher en su
            // proyeccion (t.Empresa.Nombre); ignorarla hace que EF InMemory no pueda resolver la navegacion
            // y la query lance NullReference. Al mapearla (self-ref del mismo Tercero) no se arrastra nada.
            b.Entity<Tercero>().Ignore(t => t.Contactos).Ignore(t => t.BolsaColumna).Ignore(t => t.Categorias);
            // Llamada IA (ADR-0190): llamadas de voz y preguntas de formulario.
            b.Entity<Ecorex.Domain.Entities.VoiceCall>();
            b.Entity<FormQuestion>(e => { e.Ignore(q => q.Definition); e.Ignore(q => q.Container); });
        }
    }

    private sealed class FakeTenantContext(Guid tenantId) : ITenantContext
    {
        public Guid? TenantId { get; } = tenantId;
        public Guid? UserId => null;
    }

    // Doble de WhatsApp: cuenta los envios y devuelve Ok; el resto de la interfaz no se ejercita.
    private sealed class FakeWhatsApp : IWhatsAppConnectorService
    {
        public int Sends { get; private set; }
        // Cuando es true el proveedor "falla" (para probar el reintento sobre la misma fila).
        public bool Fail { get; set; }
        public string? LastPhone { get; private set; }
        public string? LastText { get; private set; }
        public Task<LineSendResult> SendTestAsync(Guid lineId, string phone, string text, Guid actorUserId, string? remoteJid = null, CancellationToken cancellationToken = default)
        {
            Sends++;
            LastPhone = phone;
            LastText = text;
            return Task.FromResult(Fail
                ? new LineSendResult(false, "proveedor caido")
                : new LineSendResult(true, null, $"wamid-{Sends}"));
        }
        public Task<EvolutionServerSettingDto> GetServerAsync(CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<EvolutionServerSettingDto?> SetServerAsync(SetEvolutionServerRequest request, Guid actorUserId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<LineConnectResult> ConnectLineAsync(Guid lineId, Guid actorUserId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<WhatsAppLineDto?> RefreshAsync(Guid lineId, Guid actorUserId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<bool> DisconnectAsync(Guid lineId, Guid actorUserId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<bool> DeleteLineAsync(Guid lineId, Guid actorUserId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<int> ApplyWebhookToConnectedLinesAsync(Guid actorUserId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<LineSendResult> SendTemplateAsync(Guid lineId, string phone, string templateName, string language, IReadOnlyList<string> bodyParams, Guid actorUserId, string? headerMediaType = null, string? headerMediaUrl = null, string? headerMediaFileName = null, string? attachmentBase64 = null, string? attachmentMime = null, string? attachmentFileName = null, IReadOnlyList<WhatsAppUrlButtonParam>? urlButtons = null, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<LineSendResult> SendMediaAsync(Guid lineId, string phone, MessageMediaType mediaType, string base64, string? mimeType, string? fileName, string? caption, Guid actorUserId, string? remoteJid = null, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<LineSendResult> SendLocationAsync(Guid lineId, string phone, double latitude, double longitude, string? name, Guid actorUserId, string? remoteJid = null, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<LineSendResult> DeleteMessageForEveryoneAsync(Guid lineId, string phone, string messageId, string? remoteJid = null, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<LineSendResult> SendReactionAsync(Guid lineId, string phone, string externalMessageId, string emoji, string? remoteJid = null, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<EvolutionMediaResult> FetchInboundMediaAsync(Guid lineId, string messageKeyId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<WhatsAppDeliveryProbeResult> ProbeDeliveryStatusAsync(Guid lineId, string externalId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    }

    private sealed class FakeEmail : IEmailSender
    {
        public int Sends { get; private set; }
        public string? LastHtml { get; private set; }
        public string? LastTo { get; private set; }
        public Task<EmailSendResult> SendAsync(string toEmail, string subject, string htmlBody, CancellationToken cancellationToken = default)
        {
            Sends++;
            LastTo = toEmail;
            LastHtml = htmlBody;
            return Task.FromResult(new EmailSendResult(true, null));
        }
    }

    // Doble de bajas de correo (ADR-0175): conjunto fijo + enlace determinista.
    private sealed class FakeUnsubscribes(params string[] emails) : IEmailUnsubscribeService
    {
        public string? BuildLink(Guid tenantId, string email) => "https://app.test/baja/" + email;
        public Task<UnsubscribeLinkInfo> ValidateAsync(string token, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<bool> UnsubscribeAsync(string token, string? motivo, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<HashSet<string>> GetUnsubscribedSetAsync(CancellationToken cancellationToken = default)
            => Task.FromResult(new HashSet<string>(emails, StringComparer.OrdinalIgnoreCase));
        public Task<IReadOnlyList<EmailUnsubscribeDto>> ListAsync(CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<bool> RemoveAsync(Guid id, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }

    // Doble de voz IA: registra cada peticion; con Ok = true simula que Retell coloco la llamada.
    private sealed class FakeVoice : Ecorex.Application.Voice.IRetellVoiceService
    {
        public bool Ok { get; init; }
        public List<Ecorex.Application.Voice.VoicePlaceCallRequest> Requests { get; } = new();

        public Task<Ecorex.Application.Voice.VoicePlaceCallResult> PlaceCallAsync(
            Ecorex.Application.Voice.VoicePlaceCallRequest request, CancellationToken cancellationToken = default)
        {
            Requests.Add(request);
            return Task.FromResult(Ok
                ? new Ecorex.Application.Voice.VoicePlaceCallResult(true, "call_" + Requests.Count, null, false)
                : new Ecorex.Application.Voice.VoicePlaceCallResult(false, null, "no usado en test", false));
        }

        public Task<Ecorex.Application.Voice.VoiceCallResultDto?> GetCallResultAsync(
            string callId, CancellationToken cancellationToken = default)
            => Task.FromResult<Ecorex.Application.Voice.VoiceCallResultDto?>(null);

        public Task<Ecorex.Application.Voice.VoiceTestAgentInfoDto?> GetTestAgentInfoAsync(
            Guid lineId, Guid? aiAgentId, string? promptExtra, string? objetivo, CancellationToken cancellationToken = default)
            => Task.FromResult<Ecorex.Application.Voice.VoiceTestAgentInfoDto?>(null);
    }

    // Doble de tareas: el paso Llamada no se ejercita en estos tests (solo WhatsApp), asi que todos los
    // metodos lanzan; basta para construir el dispatcher.
    private sealed class FakeTasks : ITaskItemService
    {
        public Task<TaskCoreResult<TaskItemDetailDto>> CreateAsync(CreateTaskItemRequest request, Guid actorUserId, string actorName, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<TaskCoreResult<TaskItemDetailDto>> CreateSubtaskAsync(Guid parentId, string title, Guid? assigneeTenantUserId, Guid actorUserId, string actorName, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<TaskCoreResult<TaskItemDetailDto>> UpdateAsync(Guid taskId, UpdateTaskItemRequest request, Guid actorUserId, string actorName, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<TaskCoreResult<TaskItemDetailDto>> CopyAsync(Guid sourceTaskId, Guid actorUserId, string actorName, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<TaskCoreResult<TaskItemDetailDto>> UpdateCustomFieldsAsync(Guid taskId, string? customFieldsJson, Guid actorUserId, string actorName, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<TaskCoreResult<TaskItemDetailDto>> SetContactTerceroAsync(Guid taskId, Guid terceroId, Guid actorUserId, string actorName, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<TaskCoreResult<TaskItemSummaryDto>> ChangeStatusAsync(Guid taskId, TaskItemStatus newStatus, string? reason, Guid actorUserId, string actorName, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<TaskCoreResult<TaskItemSummaryDto>> AssignAsync(Guid taskId, Guid tenantUserId, Guid actorUserId, string actorName, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<TaskCoreResult<TaskItemSummaryDto>> UnassignAsync(Guid taskId, Guid actorUserId, string actorName, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<TaskCoreResult<TaskItemSummaryDto>> ArchiveAsync(Guid taskId, Guid actorUserId, string actorName, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<TaskCoreResult<TaskItemSummaryDto>> RestoreAsync(Guid taskId, Guid actorUserId, string actorName, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<IReadOnlyList<TaskItemTagDto>> ListTagsAsync(CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<TaskCoreResult<TaskItemTagDto>> CreateTagAsync(string name, string? color, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<int> CountTagUsageAsync(Guid tagId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<TaskCoreResult<bool>> DeleteTagAsync(Guid tagId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<TaskCoreResult<bool>> AttachTagAsync(Guid taskId, Guid tagId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<TaskCoreResult<bool>> DetachTagAsync(Guid taskId, Guid tagId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<IReadOnlyList<TaskItemTagDto>> ListColumnAllowedTagsAsync(Guid columnId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<TaskCoreResult<bool>> SetColumnAllowedTagsAsync(Guid columnId, IReadOnlyList<Guid> tagIds, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<IReadOnlyList<TaskItemTagDto>> ListAssignableTagsForTaskAsync(Guid taskId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<TaskCoreResult<TaskItemChecklistItemDto>> AddChecklistItemAsync(Guid taskId, string text, Guid actorUserId, string actorName, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<TaskCoreResult<TaskItemChecklistItemDto>> ToggleChecklistItemAsync(Guid checklistItemId, bool isCompleted, Guid? completedByTenantUserId, Guid actorUserId, string actorName, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<TaskCoreResult<bool>> RemoveChecklistItemAsync(Guid checklistItemId, Guid actorUserId, string actorName, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<TaskCoreResult<bool>> ReorderChecklistAsync(Guid taskId, IReadOnlyList<Guid> orderedItemIds, Guid actorUserId, string actorName, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<TaskCoreResult<bool>> AddAssigneeAsync(Guid taskId, Guid tenantUserId, Guid actorUserId, string actorName, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<TaskCoreResult<bool>> RemoveAssigneeAsync(Guid taskId, Guid tenantUserId, Guid actorUserId, string actorName, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<TaskCoreResult<TaskItemActivityDto>> AddCommentAsync(Guid taskId, string text, Guid actorUserId, string actorName, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<TaskCoreResult<TaskItemAttachmentDto>> AddAttachmentAsync(AddTaskAttachmentRequest request, Guid actorUserId, string actorName, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<TaskCoreResult<bool>> DeleteAttachmentAsync(Guid attachmentId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<TaskCoreResult<bool>> MoveAttachmentAsync(Guid attachmentId, string targetTaskNumber, Guid actorUserId, string actorName, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<TaskCoreResult<TaskWorkLogDto>> AddWorkLogAsync(AddTaskWorkLogRequest request, Guid actorUserId, string actorName, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<IReadOnlyList<TaskWorkLogDto>> ListWorkLogsAsync(Guid taskId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<long> TotalSecondsAsync(Guid taskId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<TaskCoreResult<TaskWorkLogDto>> UpdateWorkLogAsync(UpdateTaskWorkLogRequest request, Guid actorUserId, string actorName, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<TaskCoreResult<bool>> DeleteWorkLogAsync(Guid workLogId, Guid actorUserId, string actorName, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<PagedResult<TaskItemSummaryDto>> ListAsync(TaskItemListFilter filter, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<TaskItemDetailDto?> GetDetailAsync(Guid taskId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    }

    // Adaptador IApplicationDbContext: expone los 9 conjuntos que usa el dispatcher sobre el InnerDb;
    // el resto de la interfaz no se toca (NotUsed) -mismo patron que ScheduledUpsertRunTests-.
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
        public DbSet<Tenant> Tenants => inner.Tenants;
        public DbSet<Tercero> Terceros => inner.Terceros;
        public DbSet<TerceroFiltro> TerceroFiltros => inner.TerceroFiltros;
        public DbSet<ContactWorkflow> ContactWorkflows => inner.ContactWorkflows;
        public DbSet<ContactWorkflowStep> ContactWorkflowSteps => inner.ContactWorkflowSteps;
        public DbSet<ContactWorkflowSchedule> ContactWorkflowSchedules => inner.ContactWorkflowSchedules;
        public DbSet<ContactWorkflowRun> ContactWorkflowRuns => inner.ContactWorkflowRuns;
        public DbSet<EmailTemplate> EmailTemplates => inner.EmailTemplates;
        public DbSet<WhatsAppLine> WhatsAppLines => inner.WhatsAppLines;
        public DbSet<Conversation> Conversations => inner.Conversations;

        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) => inner.SaveChangesAsync(cancellationToken);
        public Task<IDbContextTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public bool HasActiveTransaction => false;

        public DbSet<T> NotUsed<T>() where T : class => throw new NotSupportedException();
        public DbSet<Ecorex.Domain.Entities.RetellVoiceLine> RetellVoiceLines => NotUsed<Ecorex.Domain.Entities.RetellVoiceLine>();
        public DbSet<Ecorex.Domain.Entities.VoiceCall> VoiceCalls => inner.Set<Ecorex.Domain.Entities.VoiceCall>();
        public DbSet<Ecorex.Domain.Entities.RetellAgentMap> RetellAgentMaps => NotUsed<Ecorex.Domain.Entities.RetellAgentMap>();
        public DbSet<ContactSearchRun> ContactSearchRuns => NotUsed<ContactSearchRun>();
        public DbSet<PlatformUser> PlatformUsers => NotUsed<PlatformUser>();
        public DbSet<TenantUser> TenantUsers => NotUsed<TenantUser>();
        public DbSet<TenantEmailConfig> TenantEmailConfigs => NotUsed<TenantEmailConfig>();
        public DbSet<TenantTelegramConfig> TenantTelegramConfigs => NotUsed<TenantTelegramConfig>();
        public DbSet<StorageConfig> StorageConfigs => NotUsed<StorageConfig>();
        public DbSet<Asesor> Asesores => NotUsed<Asesor>();
        public DbSet<DataModelRelation> DataModelRelations => NotUsed<DataModelRelation>();
        public DbSet<DataModelRelationLink> DataModelRelationLinks => NotUsed<DataModelRelationLink>();
        public DbSet<ReportDefinition> ReportDefinitions => NotUsed<ReportDefinition>();
        public DbSet<ReportDefinitionRole> ReportDefinitionRoles => NotUsed<ReportDefinitionRole>();
        public DbSet<ReportTemplate> ReportTemplates => NotUsed<ReportTemplate>();
        public DbSet<ExternalDataSource> ExternalDataSources => NotUsed<ExternalDataSource>();
        public DbSet<ExternalDataSet> ExternalDataSets => NotUsed<ExternalDataSet>();
        public DbSet<ExternalDataSourceGrant> ExternalDataSourceGrants => NotUsed<ExternalDataSourceGrant>();
        public DbSet<DocumentoCategoria> DocumentoCategorias => NotUsed<DocumentoCategoria>();
        public DbSet<DocumentoCarpeta> DocumentoCarpetas => NotUsed<DocumentoCarpeta>();
        public DbSet<Documento> Documentos => NotUsed<Documento>();
        public DbSet<DocumentoVersion> DocumentoVersiones => NotUsed<DocumentoVersion>();
        public DbSet<DocumentoEtiquetaCatalogo> DocumentoEtiquetaCatalogos => NotUsed<DocumentoEtiquetaCatalogo>();
        public DbSet<DocumentoEtiqueta> DocumentoEtiquetas => NotUsed<DocumentoEtiqueta>();
        public DbSet<DocumentoDestacadoPersonal> DocumentoDestacadosPersonales => NotUsed<DocumentoDestacadoPersonal>();
        public DbSet<DocumentoAuditoria> DocumentoAuditorias => NotUsed<DocumentoAuditoria>();
        public DbSet<DocumentoConsumo> DocumentoConsumos => NotUsed<DocumentoConsumo>();
        public DbSet<SerieDocumental> SeriesDocumentales => NotUsed<SerieDocumental>();
        public DbSet<SubserieDocumental> SubseriesDocumentales => NotUsed<SubserieDocumental>();
        public DbSet<SubserieTipologia> SubserieTipologias => NotUsed<SubserieTipologia>();
        public DbSet<SubserieCampo> SubserieCampos => NotUsed<SubserieCampo>();
        public DbSet<Expediente> Expedientes => NotUsed<Expediente>();
        public DbSet<ExpedienteTipologia> ExpedienteTipologias => NotUsed<ExpedienteTipologia>();
        public DbSet<ExpedienteCampo> ExpedienteCampos => NotUsed<ExpedienteCampo>();
        public DbSet<TerceroFormLink> TerceroFormLinks => NotUsed<TerceroFormLink>();
        public DbSet<TenantConfiguration> TenantConfigurations => NotUsed<TenantConfiguration>();
        public DbSet<ConceptoActividad> ConceptosActividad => NotUsed<ConceptoActividad>();
        public DbSet<AnalisisLibro> AnalisisLibros => NotUsed<AnalisisLibro>();
        public DbSet<AnalisisHoja> AnalisisHojas => NotUsed<AnalisisHoja>();
        public DbSet<AnalisisWidget> AnalisisWidgets => NotUsed<AnalisisWidget>();
        public DbSet<AnalisisLibroToken> AnalisisLibroTokens => NotUsed<AnalisisLibroToken>();
        public DbSet<AgendaTipoRecurso> AgendaTiposRecurso => NotUsed<AgendaTipoRecurso>();
        public DbSet<AgendaRecurso> AgendaRecursos => NotUsed<AgendaRecurso>();
        public DbSet<AgendaPlantilla> AgendaPlantillas => NotUsed<AgendaPlantilla>();
        public DbSet<AgendaPlantillaFranja> AgendaPlantillaFranjas => NotUsed<AgendaPlantillaFranja>();
        public DbSet<AgendaRecursoVigencia> AgendaRecursoVigencias => NotUsed<AgendaRecursoVigencia>();
        public DbSet<AgendaRecursoFranja> AgendaRecursoFranjas => NotUsed<AgendaRecursoFranja>();
        public DbSet<AgendaNovedad> AgendaNovedades => NotUsed<AgendaNovedad>();
        public DbSet<AgendaServicio> AgendaServicios => NotUsed<AgendaServicio>();
        public DbSet<AgendaServicioRequisito> AgendaServicioRequisitos => NotUsed<AgendaServicioRequisito>();
        public DbSet<AgendaTurno> AgendaTurnos => NotUsed<AgendaTurno>();
        public DbSet<AgendaTurnoRecurso> AgendaTurnoRecursos => NotUsed<AgendaTurnoRecurso>();
        public DbSet<AgendaRecordatorioRegla> AgendaRecordatorioReglas => NotUsed<AgendaRecordatorioRegla>();
        public DbSet<AgendaRecordatorioEnvio> AgendaRecordatorioEnvios => NotUsed<AgendaRecordatorioEnvio>();
        public DbSet<ActividadSubcategoriaPlantillaGrupo> ActividadSubcategoriaPlantillaGrupos => NotUsed<ActividadSubcategoriaPlantillaGrupo>();
        public DbSet<DocumentTemplateGroup> DocumentTemplateGroups => NotUsed<DocumentTemplateGroup>();
        public DbSet<DocumentTemplate> DocumentTemplates => NotUsed<DocumentTemplate>();
        public DbSet<TenantEvolutionConfig> TenantEvolutionConfigs => NotUsed<TenantEvolutionConfig>();
        public DbSet<PipelineStage> PipelineStages => NotUsed<PipelineStage>();
        public DbSet<PipelineFieldDefinition> PipelineFieldDefinitions => NotUsed<PipelineFieldDefinition>();
        public DbSet<BusinessUnit> BusinessUnits => NotUsed<BusinessUnit>();
        public DbSet<Lead> Leads => NotUsed<Lead>();
        public DbSet<LeadActivity> LeadActivities => NotUsed<LeadActivity>();
        public DbSet<LeadNote> LeadNotes => NotUsed<LeadNote>();
        public DbSet<LeadFile> LeadFiles => NotUsed<LeadFile>();
        public DbSet<ContactImportBatch> ContactImportBatches => NotUsed<ContactImportBatch>();
        public DbSet<FollowUpTask> FollowUpTasks => NotUsed<FollowUpTask>();
        public DbSet<Message> Messages => NotUsed<Message>();
        public DbSet<TenantBlockedNumber> TenantBlockedNumbers => inner.TenantBlockedNumbers;
        public DbSet<MessageTemplate> MessageTemplates => NotUsed<MessageTemplate>();
        public DbSet<QuoteTemplate> QuoteTemplates => NotUsed<QuoteTemplate>();
        public DbSet<TemplateAsset> TemplateAssets => NotUsed<TemplateAsset>();
        public DbSet<AiAgent> AiAgents => NotUsed<AiAgent>();
        public DbSet<AiAgentResource> AiAgentResources => NotUsed<AiAgentResource>();
        public DbSet<AiAgentPrompt> AiAgentPrompts => NotUsed<AiAgentPrompt>();
        public DbSet<AiAgentCacheField> AiAgentCacheFields => NotUsed<AiAgentCacheField>();
        public DbSet<AiAgentCacheValue> AiAgentCacheValues => NotUsed<AiAgentCacheValue>();
        public DbSet<AiAgentLineBinding> AiAgentLineBindings => NotUsed<AiAgentLineBinding>();
        public DbSet<AiAgentRunLog> AiAgentRunLogs => NotUsed<AiAgentRunLog>();
        public DbSet<AiUsageLog> AiUsageLogs => NotUsed<AiUsageLog>();
        public DbSet<AutomationRule> AutomationRules => NotUsed<AutomationRule>();
        public DbSet<TaskBoard> TaskBoards => NotUsed<TaskBoard>();
        public DbSet<TaskBoardColumn> TaskBoardColumns => NotUsed<TaskBoardColumn>();
        public DbSet<TaskCard> TaskCards => NotUsed<TaskCard>();
        public DbSet<TaskCardAssignment> TaskCardAssignments => NotUsed<TaskCardAssignment>();
        public DbSet<TaskCardTag> TaskCardTags => NotUsed<TaskCardTag>();
        public DbSet<TaskCardTagAssignment> TaskCardTagAssignments => NotUsed<TaskCardTagAssignment>();
        public DbSet<TaskCardChecklistItem> TaskCardChecklistItems => NotUsed<TaskCardChecklistItem>();
        public DbSet<TaskCardActivity> TaskCardActivities => NotUsed<TaskCardActivity>();
        public DbSet<TaskCardAttachment> TaskCardAttachments => NotUsed<TaskCardAttachment>();
        public DbSet<ActivityType> ActivityTypes => NotUsed<ActivityType>();
        public DbSet<Project> Projects => NotUsed<Project>();
        public DbSet<ProjectMember> ProjectMembers => NotUsed<ProjectMember>();
        public DbSet<ProjectMilestone> ProjectMilestones => NotUsed<ProjectMilestone>();
        public DbSet<ProjectBudgetItem> ProjectBudgetItems => NotUsed<ProjectBudgetItem>();
        public DbSet<ProjectDofa> ProjectDofas => NotUsed<ProjectDofa>();
        public DbSet<TaskItem> TaskItems => NotUsed<TaskItem>();
        public DbSet<TaskItemTag> TaskItemTags => NotUsed<TaskItemTag>();
        public DbSet<TaskItemTagAssignment> TaskItemTagAssignments => NotUsed<TaskItemTagAssignment>();
        public DbSet<TaskBoardColumnTag> TaskBoardColumnTags => NotUsed<TaskBoardColumnTag>();
        public DbSet<TaskWorkLog> TaskWorkLogs => NotUsed<TaskWorkLog>();
        public DbSet<TaskItemActivity> TaskItemActivities => NotUsed<TaskItemActivity>();
        public DbSet<Notification> Notifications => NotUsed<Notification>();
        public DbSet<TaskItemAttachment> TaskItemAttachments => NotUsed<TaskItemAttachment>();
        public DbSet<TaskItemChecklistItem> TaskItemChecklistItems => NotUsed<TaskItemChecklistItem>();
        public DbSet<TaskItemAssignment> TaskItemAssignments => NotUsed<TaskItemAssignment>();
        public DbSet<TaskFieldDefinition> TaskFieldDefinitions => NotUsed<TaskFieldDefinition>();
        public DbSet<TenantSequence> TenantSequences => NotUsed<TenantSequence>();
        public DbSet<WorkflowDefinition> WorkflowDefinitions => NotUsed<WorkflowDefinition>();
        public DbSet<CardTag> CardTags => NotUsed<CardTag>();
        public DbSet<FlowTag> FlowTags => NotUsed<FlowTag>();
        public DbSet<FormTag> FormTags => NotUsed<FormTag>();
        public DbSet<MarketplaceItem> MarketplaceItems => NotUsed<MarketplaceItem>();
        public DbSet<WorkflowNode> WorkflowNodes => NotUsed<WorkflowNode>();
        public DbSet<WorkflowEdge> WorkflowEdges => NotUsed<WorkflowEdge>();
        public DbSet<WorkflowDecisionToken> WorkflowDecisionTokens => NotUsed<WorkflowDecisionToken>();
        public DbSet<WorkflowInstance> WorkflowInstances => NotUsed<WorkflowInstance>();
        public DbSet<WorkflowStepHistory> WorkflowStepHistories => NotUsed<WorkflowStepHistory>();
        public DbSet<FormDefinition> FormDefinitions => NotUsed<FormDefinition>();
        public DbSet<FormContainer> FormContainers => NotUsed<FormContainer>();
        public DbSet<FormQuestion> FormQuestions => inner.Set<FormQuestion>();
        public DbSet<FormResponse> FormResponses => NotUsed<FormResponse>();
        public DbSet<FormResponseAudit> FormResponseAudits => NotUsed<FormResponseAudit>();
        public DbSet<FormBuilderSnapshot> FormBuilderSnapshots => NotUsed<FormBuilderSnapshot>();
        public DbSet<FormBuilderConversation> FormBuilderConversations => NotUsed<FormBuilderConversation>();
        public DbSet<FormBuilderMessage> FormBuilderMessages => NotUsed<FormBuilderMessage>();
        public DbSet<WorkflowNodeNote> WorkflowNodeNotes => NotUsed<WorkflowNodeNote>();
        public DbSet<FormSubmitRule> FormSubmitRules => NotUsed<FormSubmitRule>();
        public DbSet<FormFlowLink> FormFlowLinks => NotUsed<FormFlowLink>();
        public DbSet<FormToken> FormTokens => NotUsed<FormToken>();
        public DbSet<ConfidentialityPolicy> ConfidentialityPolicies => NotUsed<ConfidentialityPolicy>();
        public DbSet<ConfidentialityPolicyAcceptance> ConfidentialityPolicyAcceptances => NotUsed<ConfidentialityPolicyAcceptance>();
        public DbSet<FormSignatureToken> FormSignatureTokens => NotUsed<FormSignatureToken>();
        public DbSet<FormRecordLink> FormRecordLinks => NotUsed<FormRecordLink>();
        public DbSet<WorkflowNodeForm> WorkflowNodeForms => NotUsed<WorkflowNodeForm>();
        public DbSet<WorkflowNodeAgent> WorkflowNodeAgents => NotUsed<WorkflowNodeAgent>();
        public DbSet<ScheduledJob> ScheduledJobs => NotUsed<ScheduledJob>();
        public DbSet<ScheduledJobRule> ScheduledJobRules => NotUsed<ScheduledJobRule>();
        public DbSet<ScheduledJobChannel> ScheduledJobChannels => NotUsed<ScheduledJobChannel>();
        public DbSet<ScheduledJobRun> ScheduledJobRuns => NotUsed<ScheduledJobRun>();
        public DbSet<RuleDocument> RuleDocuments => NotUsed<RuleDocument>();
        public DbSet<Rule> Rules => NotUsed<Rule>();
        public DbSet<RuleExecutionLog> RuleExecutionLogs => NotUsed<RuleExecutionLog>();
        public DbSet<FormFieldRule> FormFieldRules => NotUsed<FormFieldRule>();
        public DbSet<WorkflowNodeRule> WorkflowNodeRules => NotUsed<WorkflowNodeRule>();
        public DbSet<OrgUnit> OrgUnits => NotUsed<OrgUnit>();
        public DbSet<OrgUnitMember> OrgUnitMembers => NotUsed<OrgUnitMember>();
        public DbSet<WorkflowNodePolicy> WorkflowNodePolicies => NotUsed<WorkflowNodePolicy>();
        public DbSet<TenantOperatingDay> TenantOperatingDays => NotUsed<TenantOperatingDay>();
        public DbSet<ModuleDefinition> ModuleDefinitions => NotUsed<ModuleDefinition>();
        public DbSet<TenantModule> TenantModules => NotUsed<TenantModule>();
        public DbSet<SaasPlan> SaasPlans => NotUsed<SaasPlan>();
        public DbSet<SaasPlanLimit> SaasPlanLimits => NotUsed<SaasPlanLimit>();
        public DbSet<TenantSubscription> TenantSubscriptions => NotUsed<TenantSubscription>();
        public DbSet<TenantPayment> TenantPayments => NotUsed<TenantPayment>();
        public DbSet<WompiMasterConfig> WompiMasterConfigs => NotUsed<WompiMasterConfig>();
        public DbSet<WompiWebhookEvent> WompiWebhookEvents => NotUsed<WompiWebhookEvent>();
        public DbSet<EvolutionMasterConfig> EvolutionMasterConfigs => NotUsed<EvolutionMasterConfig>();
        public DbSet<AiProviderConfig> AiProviderConfigs => NotUsed<AiProviderConfig>();
        public DbSet<PlatformBranding> PlatformBrandings => NotUsed<PlatformBranding>();
        public DbSet<EmailConfig> EmailConfigs => NotUsed<EmailConfig>();
        public DbSet<GoogleAuthConfig> GoogleAuthConfigs => NotUsed<GoogleAuthConfig>();
        public DbSet<TenantApiConfig> TenantApiConfigs => NotUsed<TenantApiConfig>();
        public DbSet<PasswordResetToken> PasswordResetTokens => NotUsed<PasswordResetToken>();
        public DbSet<AccountActivationCode> AccountActivationCodes => NotUsed<AccountActivationCode>();
        public DbSet<SuperAdminAuditLog> SuperAdminAuditLogs => NotUsed<SuperAdminAuditLog>();
        public DbSet<ScrapeSource> ScrapeSources => NotUsed<ScrapeSource>();
        public DbSet<ScrapeRun> ScrapeRuns => NotUsed<ScrapeRun>();
        public DbSet<ScrapeFlow> ScrapeFlows => NotUsed<ScrapeFlow>();
        public DbSet<ScrapeStep> ScrapeSteps => NotUsed<ScrapeStep>();
        public DbSet<ScrapeVariable> ScrapeVariables => NotUsed<ScrapeVariable>();
        public DbSet<ScrapeFlowRun> ScrapeFlowRuns => NotUsed<ScrapeFlowRun>();
        public DbSet<OtpMailboxConfig> OtpMailboxConfigs => throw new NotSupportedException();
        public DbSet<ConciliacionDianDocumento> ConciliacionDianDocumentos => throw new NotSupportedException();
        public DbSet<ConciliacionDianRenglon> ConciliacionDianRenglones => throw new NotSupportedException();
        public DbSet<ConciliacionDianBotDummy> ConciliacionDianBotDummies => throw new NotSupportedException();
        public DbSet<ConciliacionDianNewtonDummy> ConciliacionDianNewtonDummies => throw new NotSupportedException();
        public DbSet<ConciliacionDianErpRefDummy> ConciliacionDianErpRefDummies => throw new NotSupportedException();
        public DbSet<AgentActivityLog> AgentActivityLogs => NotUsed<AgentActivityLog>();
        public DbSet<Warehouse> Warehouses => NotUsed<Warehouse>();
        public DbSet<Brand> Brands => NotUsed<Brand>();
        public DbSet<ItemGroup> ItemGroups => NotUsed<ItemGroup>();
        public DbSet<ItemSubgroup> ItemSubgroups => NotUsed<ItemSubgroup>();
        public DbSet<ItemType> ItemTypes => NotUsed<ItemType>();
        public DbSet<Item> Items => NotUsed<Item>();
        public DbSet<ItemImage> ItemImages => NotUsed<ItemImage>();
        public DbSet<ItemStock> ItemStocks => NotUsed<ItemStock>();
        public DbSet<ItemFieldDefinition> ItemFieldDefinitions => NotUsed<ItemFieldDefinition>();
        public DbSet<Entidad> Entidades => NotUsed<Entidad>();
        public DbSet<EntidadFieldDefinition> EntidadFieldDefinitions => NotUsed<EntidadFieldDefinition>();
        public DbSet<DataModel> DataModels => NotUsed<DataModel>();
        public DbSet<DataDestination> DataDestinations => NotUsed<DataDestination>();
        public DbSet<DataContainer> DataContainers => NotUsed<DataContainer>();
        public DbSet<DataContainerColumn> DataContainerColumns => NotUsed<DataContainerColumn>();
        public DbSet<DataContainerRow> DataContainerRows => NotUsed<DataContainerRow>();
        public DbSet<DataContainerCell> DataContainerCells => NotUsed<DataContainerCell>();
        public DbSet<DataContainerLink> DataContainerLinks => NotUsed<DataContainerLink>();
        public DbSet<DataConnector> DataConnectors => NotUsed<DataConnector>();
        public DbSet<DataClient> DataClients => NotUsed<DataClient>();
        public DbSet<ImportProcess> ImportProcesses => NotUsed<ImportProcess>();
        public DbSet<ImportRun> ImportRuns => NotUsed<ImportRun>();
        public DbSet<WhatsAppTemplate> WhatsAppTemplates => NotUsed<WhatsAppTemplate>();
        public DbSet<MenuView> MenuViews => NotUsed<MenuView>();
        public DbSet<MenuNode> MenuNodes => NotUsed<MenuNode>();
        public DbSet<Rol> Roles => NotUsed<Rol>();
        public DbSet<Ciudad> Ciudades => NotUsed<Ciudad>();
        public DbSet<TenantApiToken> TenantApiTokens => NotUsed<TenantApiToken>();
        public DbSet<ExternalTaskLink> ExternalTaskLinks => NotUsed<ExternalTaskLink>();
        public DbSet<RolPermiso> RolPermisos => NotUsed<RolPermiso>();
        public DbSet<TerceroContacto> TerceroContactos => NotUsed<TerceroContacto>();
        public DbSet<TerceroFieldDefinition> TerceroFieldDefinitions => NotUsed<TerceroFieldDefinition>();
        public DbSet<ContactSearchDefinition> ContactSearchDefinitions => NotUsed<ContactSearchDefinition>();
        public DbSet<TerceroFichaDefinition> TerceroFichaDefinitions => NotUsed<TerceroFichaDefinition>();
        public DbSet<TerceroNota> TerceroNotas => NotUsed<TerceroNota>();
        public DbSet<BolsaColumna> BolsaColumnas => NotUsed<BolsaColumna>();
        public DbSet<Oportunidad> Oportunidades => NotUsed<Oportunidad>();
        public DbSet<OportunidadEstado> OportunidadEstados => NotUsed<OportunidadEstado>();
        public DbSet<Cita> Citas => NotUsed<Cita>();
        public DbSet<ProspectoScrapeado> ProspectosScrapeados => NotUsed<ProspectoScrapeado>();
        public DbSet<ActividadCategoria> ActividadCategorias => NotUsed<ActividadCategoria>();
        public DbSet<ActividadSubcategoria> ActividadSubcategorias => NotUsed<ActividadSubcategoria>();
        public DbSet<ActividadSubcategoriaCargo> ActividadSubcategoriaCargos => NotUsed<ActividadSubcategoriaCargo>();
        public DbSet<ActividadSubcategoriaTercero> ActividadSubcategoriaTerceros => NotUsed<ActividadSubcategoriaTercero>();
        public DbSet<ActividadSubcategoriaNotificacion> ActividadSubcategoriaNotificaciones => NotUsed<ActividadSubcategoriaNotificacion>();
        public DbSet<ActividadSubcategoriaSede> ActividadSubcategoriaSedes => NotUsed<ActividadSubcategoriaSede>();
        public DbSet<ActivityPriority> ActivityPriorities => NotUsed<ActivityPriority>();
        public DbSet<ActivityState> ActivityStates => NotUsed<ActivityState>();
        public DbSet<ProjectType> ProjectTypes => NotUsed<ProjectType>();
    }

    private static (ContactWorkflowDispatcher Dispatcher, FakeWhatsApp Whatsapp, FakeAppDb Db, InnerDb Inner) Build(
        DateTimeOffset nowUtc, string activeDays, TimeOnly start, TimeOnly end)
    {
        var inner = new InnerDb(new DbContextOptionsBuilder<InnerDb>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

        // Tenant en UTC para que la ventana local == UTC (test determinista).
        inner.Tenants.Add(new Tenant { Id = TenantId, Name = "Demo", TimeZoneId = "UTC" });

        // Linea WhatsApp conectada (la ventana la resuelve por fallback: AccountId nulo).
        inner.WhatsAppLines.Add(new WhatsAppLine
        {
            TenantId = TenantId,
            InstanceName = "Linea 1",
            Status = WhatsAppLineStatus.Connected,
            PhoneNumber = "570000"
        });

        // Filtro sin criterios: su segmento es TODOS los terceros no inactivos.
        var filtro = new TerceroFiltro { TenantId = TenantId, Nombre = "Todos", CriteriosJson = "[]" };
        inner.TerceroFiltros.Add(filtro);

        // 2 contactos con telefono.
        inner.Terceros.Add(new Tercero { TenantId = TenantId, Nombre = "Ana", Tipo = TerceroTipo.Persona, Estado = TerceroEstado.Activo, Telefono = "573001112233" });
        inner.Terceros.Add(new Tercero { TenantId = TenantId, Nombre = "Beto", Tipo = TerceroTipo.Persona, Estado = TerceroEstado.Activo, Telefono = "573004445566" });

        var wf = new ContactWorkflow { TenantId = TenantId, TerceroFiltroId = filtro.Id, Nombre = "Acciones", Activo = true };
        inner.ContactWorkflows.Add(wf);
        var step = new ContactWorkflowStep
        {
            TenantId = TenantId,
            ContactWorkflowId = wf.Id,
            StepType = ContactWorkflowStepType.WhatsApp,
            Label = "WhatsApp",
            Orden = 0
        };
        inner.ContactWorkflowSteps.Add(step);
        inner.ContactWorkflowSchedules.Add(new ContactWorkflowSchedule
        {
            TenantId = TenantId,
            ContactWorkflowStepId = step.Id,
            StartTime = start,
            EndTime = end,
            ActiveDays = activeDays,
            TemplateId = "Hola, te contactamos.",
            AccountId = null,
            PackageSize = null,
            RepeatEvery = null
        });
        inner.SaveChanges();

        var db = new FakeAppDb(inner);
        var whatsapp = new FakeWhatsApp();
        var dispatcher = new ContactWorkflowDispatcher(
            db, new FakeTenantContext(TenantId), whatsapp, new FakeEmail(), new FakeTasks(), new FakeVoice(),
            TimeProvider.System, NullLogger<ContactWorkflowDispatcher>.Instance);
        return (dispatcher, whatsapp, db, inner);
    }

    // Escenario E-mail (ADR-0175): 2 contactos con correo, uno con asesor vinculado a un usuario con firma.
    private static (ContactWorkflowDispatcher, FakeEmail, InnerDb) BuildEmail(params string[] unsubscribed)
    {
        var inner = new InnerDb(new DbContextOptionsBuilder<InnerDb>()
            .UseInMemoryDatabase("cwd-email-" + Guid.NewGuid()).Options);
        inner.Tenants.Add(new Tenant { Id = TenantId, Name = "Tenant", TimeZoneId = "UTC" });
        var filtro = new TerceroFiltro { TenantId = TenantId, Nombre = "Todos", CriteriosJson = "[]" };
        inner.TerceroFiltros.Add(filtro);

        var user = new TenantUser { TenantId = TenantId, PlatformUserId = Guid.NewGuid(), Email = "maria@acme.test", FirmaHtml = "<b>Maria Gomez</b>" };
        var asesor = new Asesor { TenantId = TenantId, Nombre = "Maria Gomez", TenantUserId = user.Id, TenantUser = user };
        inner.Terceros.Add(new Tercero { TenantId = TenantId, Nombre = "Ana", Tipo = TerceroTipo.Persona, Estado = TerceroEstado.Activo, Email = "ana@cliente.test", Telefono = "3001112233", Sector = "Construccion", VendedorAsesor = asesor, VendedorAsesorId = asesor.Id });
        inner.Terceros.Add(new Tercero { TenantId = TenantId, Nombre = "Beto", Tipo = TerceroTipo.Persona, Estado = TerceroEstado.Activo, Email = "BETO@cliente.test" });

        var tpl = new EmailTemplate
        {
            TenantId = TenantId,
            Nombre = "Promo",
            Asunto = "Hola {nombre}",
            Activa = true,
            CuerpoHtml = "<p>{nombre} | {vendedor} | {telefono} | {sector}</p>{firma}<a href=\"{enlace_baja}\">baja</a>"
        };
        inner.EmailTemplates.Add(tpl);

        var wf = new ContactWorkflow { TenantId = TenantId, TerceroFiltroId = filtro.Id, Nombre = "Acciones", Activo = true };
        inner.ContactWorkflows.Add(wf);
        var step = new ContactWorkflowStep { TenantId = TenantId, ContactWorkflowId = wf.Id, StepType = ContactWorkflowStepType.Email, Label = "Correo", Orden = 0 };
        inner.ContactWorkflowSteps.Add(step);
        inner.ContactWorkflowSchedules.Add(new ContactWorkflowSchedule
        {
            TenantId = TenantId,
            ContactWorkflowStepId = step.Id,
            StartTime = new TimeOnly(0, 0),
            EndTime = new TimeOnly(23, 59),
            ActiveDays = AllDays,
            TemplateId = tpl.Id.ToString()
        });
        inner.SaveChanges();

        var email = new FakeEmail();
        var dispatcher = new ContactWorkflowDispatcher(
            new FakeAppDb(inner), new FakeTenantContext(TenantId), new FakeWhatsApp(), email, new FakeTasks(), new FakeVoice(),
            TimeProvider.System, NullLogger<ContactWorkflowDispatcher>.Instance, new FakeUnsubscribes(unsubscribed));
        return (dispatcher, email, inner);
    }

    [Fact]
    public async Task Email_lleva_vendedor_firma_telefono_sector_y_enlace_de_baja()
    {
        var now = new DateTimeOffset(2026, 8, 3, 12, 0, 0, TimeSpan.Zero);
        var (dispatcher, email, inner) = BuildEmail("beto@cliente.test");

        await dispatcher.RunDueForTenantAsync(now);

        // Solo Ana recibe: Beto se dio de baja (comparacion sin importar mayusculas).
        Assert.Equal(1, email.Sends);
        Assert.Equal("ana@cliente.test", email.LastTo);
        Assert.Contains("Ana | Maria Gomez | 3001112233 | Construccion", email.LastHtml);
        Assert.Contains("<b>Maria Gomez</b>", email.LastHtml); // firma HTML sin escapar
        Assert.Contains("https://app.test/baja/ana@cliente.test", email.LastHtml);

        var runs = await inner.ContactWorkflowRuns.ToListAsync();
        Assert.Equal(2, runs.Count);
        var skipped = Assert.Single(runs, r => r.Status == ContactWorkflowRunStatus.Skipped);
        Assert.Contains("baja", skipped.Error ?? string.Empty);
    }

    /// <summary>Todos los dias ISO como CSV (para que la ventana no dependa del dia en que corre el test).</summary>
    private const string AllDays = "1,2,3,4,5,6,7";

    [Fact]
    public async Task Corre_una_vez_sobre_dos_contactos_y_luego_dedupe_no_reenvia()
    {
        var now = new DateTimeOffset(2026, 8, 3, 12, 0, 0, TimeSpan.Zero); // dentro de una ventana amplia
        var (dispatcher, whatsapp, _, inner) = Build(now, AllDays, new TimeOnly(0, 0), new TimeOnly(23, 59));

        // Primera corrida: 2 envios, 2 runs Sent.
        var written1 = await dispatcher.RunDueForTenantAsync(now);
        Assert.Equal(2, written1);
        Assert.Equal(2, whatsapp.Sends);
        var runs = await inner.ContactWorkflowRuns.ToListAsync();
        Assert.Equal(2, runs.Count);
        Assert.All(runs, r => Assert.Equal(ContactWorkflowRunStatus.Sent, r.Status));
        Assert.All(runs, r => Assert.Equal("whatsapp", r.Channel));

        // Segunda corrida el MISMO dia: dedupe, no reenvia.
        var written2 = await dispatcher.RunDueForTenantAsync(now.AddMinutes(1));
        Assert.Equal(0, written2);
        Assert.Equal(2, whatsapp.Sends);
        Assert.Equal(2, await inner.ContactWorkflowRuns.CountAsync());
    }

    [Fact]
    public async Task Lista_negra_se_omite_y_al_quitarla_se_envia_el_mismo_dia()
    {
        var now = new DateTimeOffset(2026, 8, 3, 12, 0, 0, TimeSpan.Zero);
        var (dispatcher, whatsapp, _, inner) = Build(now, AllDays, new TimeOnly(0, 0), new TimeOnly(23, 59));
        // Guardado en 10 digitos (bloqueo manual); el contacto lo tiene con el 57.
        var blocked = new TenantBlockedNumber { TenantId = TenantId, Phone = "3001112233" };
        inner.TenantBlockedNumbers.Add(blocked);
        await inner.SaveChangesAsync();

        await dispatcher.RunDueForTenantAsync(now);
        Assert.Equal(1, whatsapp.Sends);
        Assert.EndsWith("3004445566", whatsapp.LastPhone);
        var skipped = await inner.ContactWorkflowRuns.AsNoTracking().SingleAsync(r => r.Status == ContactWorkflowRunStatus.Skipped);
        Assert.Equal(ContactWorkflowDispatcher.BlockedReason, skipped.Error);

        // La lista se vuelve a leer en cada corrida: al quitarlo, el reintento le escribe.
        inner.TenantBlockedNumbers.Remove(blocked);
        await inner.SaveChangesAsync();
        await dispatcher.RunDueForTenantAsync(now.AddMinutes(16));
        Assert.Equal(2, whatsapp.Sends);
        Assert.EndsWith("3001112233", whatsapp.LastPhone);
    }

    [Fact]
    public async Task Fuera_de_la_ventana_de_horario_no_envia_nada()
    {
        // Ventana 09:00-10:00 pero "ahora" son las 12:00: fuera de franja.
        var now = new DateTimeOffset(2026, 8, 3, 12, 0, 0, TimeSpan.Zero);
        var (dispatcher, whatsapp, _, inner) = Build(now, AllDays, new TimeOnly(9, 0), new TimeOnly(10, 0));

        var written = await dispatcher.RunDueForTenantAsync(now);
        Assert.Equal(0, written);
        Assert.Equal(0, whatsapp.Sends);
        Assert.Equal(0, await inner.ContactWorkflowRuns.CountAsync());
    }

    [Fact]
    public async Task Failed_se_reintenta_en_la_misma_fila_y_Sent_no_se_repite()
    {
        var now = new DateTimeOffset(2026, 8, 3, 12, 0, 0, TimeSpan.Zero);
        var (dispatcher, whatsapp, _, inner) = Build(now, AllDays, new TimeOnly(0, 0), new TimeOnly(23, 59));

        // 1er intento: el proveedor falla -> 2 filas Failed, Attempts = 1.
        whatsapp.Fail = true;
        await dispatcher.RunDueForTenantAsync(now);
        var runs = await inner.ContactWorkflowRuns.AsNoTracking().ToListAsync();
        Assert.Equal(2, runs.Count);
        Assert.All(runs, r => Assert.Equal(ContactWorkflowRunStatus.Failed, r.Status));
        Assert.All(runs, r => Assert.Equal(1, r.Attempts));

        // Antes de la espera minima no reintenta.
        await dispatcher.RunDueForTenantAsync(now.AddMinutes(5));
        Assert.Equal(2, whatsapp.Sends);

        // Pasada la espera: reintenta sobre la MISMA fila (sin insertar otra) y ahora entrega.
        whatsapp.Fail = false;
        await dispatcher.RunDueForTenantAsync(now.AddMinutes(16));
        runs = await inner.ContactWorkflowRuns.AsNoTracking().ToListAsync();
        Assert.Equal(2, runs.Count);
        Assert.All(runs, r => Assert.Equal(ContactWorkflowRunStatus.Sent, r.Status));
        Assert.All(runs, r => Assert.Equal(2, r.Attempts));
        Assert.Equal(4, whatsapp.Sends);

        // Sent nunca se repite, por mucho que pase el tiempo dentro del dia.
        await dispatcher.RunDueForTenantAsync(now.AddMinutes(60));
        Assert.Equal(4, whatsapp.Sends);
        Assert.Equal(2, await inner.ContactWorkflowRuns.CountAsync());
    }

    [Fact]
    public async Task Failed_se_detiene_al_llegar_al_tope_de_intentos()
    {
        var now = new DateTimeOffset(2026, 8, 3, 8, 0, 0, TimeSpan.Zero);
        var (dispatcher, whatsapp, _, inner) = Build(now, AllDays, new TimeOnly(0, 0), new TimeOnly(23, 59));
        whatsapp.Fail = true;

        for (var i = 0; i < 6; i++)
        {
            await dispatcher.RunDueForTenantAsync(now.AddMinutes(20 * i));
        }

        var runs = await inner.ContactWorkflowRuns.AsNoTracking().ToListAsync();
        Assert.Equal(2, runs.Count);
        Assert.All(runs, r => Assert.Equal(ContactWorkflowRetryPolicy.MaxFailedAttempts, r.Attempts));
        Assert.All(runs, r => Assert.Equal(ContactWorkflowRunStatus.Failed, r.Status));
        Assert.Equal(2 * ContactWorkflowRetryPolicy.MaxFailedAttempts, whatsapp.Sends);
    }

    [Fact]
    public async Task Telefono_de_10_digitos_se_envia_en_E164_y_el_texto_lleva_las_variables()
    {
        var now = new DateTimeOffset(2026, 8, 3, 12, 0, 0, TimeSpan.Zero);
        var (dispatcher, whatsapp, _, inner) = Build(now, AllDays, new TimeOnly(0, 0), new TimeOnly(23, 59));
        inner.Terceros.RemoveRange(inner.Terceros);
        inner.Terceros.Add(new Tercero { TenantId = TenantId, Nombre = "Carla", Tipo = TerceroTipo.Persona, Estado = TerceroEstado.Activo, Telefono = "300 111 2233" });
        var step = await inner.ContactWorkflowSteps.FirstAsync();
        step.ParamsJson = "{\"texto\":\"Hola {nombre}, te escribimos.\"}";
        await inner.SaveChangesAsync();

        await dispatcher.RunDueForTenantAsync(now);

        Assert.Equal(1, whatsapp.Sends);
        Assert.Equal("+573001112233", whatsapp.LastPhone);
        Assert.Equal("Hola Carla, te escribimos.", whatsapp.LastText);
    }

    [Fact]
    public async Task Dia_inactivo_no_envia_nada()
    {
        // 2026-08-03 es lunes (ISO 1). ActiveDays solo domingo (7): la ventana no aplica hoy.
        var now = new DateTimeOffset(2026, 8, 3, 12, 0, 0, TimeSpan.Zero);
        var (dispatcher, whatsapp, _, inner) = Build(now, "7", new TimeOnly(0, 0), new TimeOnly(23, 59));

        var written = await dispatcher.RunDueForTenantAsync(now);
        Assert.Equal(0, written);
        Assert.Equal(0, whatsapp.Sends);
        Assert.Equal(0, await inner.ContactWorkflowRuns.CountAsync());
    }

    // ---- Llamada IA (ADR-0190): preguntas del formulario + reintento si no contesta ----

    private static readonly Guid PerfilFormId = Guid.NewGuid();

    private static (ContactWorkflowDispatcher Dispatcher, FakeVoice Voice, InnerDb Inner) BuildVoiceCall(int? reintentos, int? cadaMin)
    {
        var inner = new InnerDb(new DbContextOptionsBuilder<InnerDb>()
            .UseInMemoryDatabase("cwd-voz-" + Guid.NewGuid()).Options);
        inner.Tenants.Add(new Tenant { Id = TenantId, Name = "Tenant", TimeZoneId = "UTC" });
        var filtro = new TerceroFiltro { TenantId = TenantId, Nombre = "Todos", CriteriosJson = "[]" };
        inner.TerceroFiltros.Add(filtro);
        inner.Terceros.Add(new Tercero { TenantId = TenantId, Nombre = "Ana", Tipo = TerceroTipo.Persona, Estado = TerceroEstado.Activo, Telefono = "3001112233" });
        inner.Set<FormQuestion>().AddRange(
            new FormQuestion
            {
                TenantId = TenantId,
                DefinitionId = PerfilFormId,
                FieldCode = "canal",
                Label = "Canal preferido",
                SortOrder = 1,
                ControlType = FormControlType.Select,
                OptionsJson = "[{\"id\":\"wa\",\"label\":\"WhatsApp\"},{\"id\":\"mail\",\"label\":\"Correo\"}]"
            },
            new FormQuestion
            {
                TenantId = TenantId,
                DefinitionId = PerfilFormId,
                FieldCode = "opinion",
                Label = "Que opina del servicio",
                SortOrder = 2,
                ControlType = FormControlType.TextArea
            });

        var wf = new ContactWorkflow { TenantId = TenantId, TerceroFiltroId = filtro.Id, Nombre = "Acciones", Activo = true };
        inner.ContactWorkflows.Add(wf);
        var call = new ContactWorkflowCallParams(Modo: "ia", AgenteId: Guid.NewGuid(), PromptExtra: "Somos BITCODE.",
            Objetivo: "Personalizado", FormulariosPermitidos: new[] { PerfilFormId }, Reintentos: reintentos, ReintentarCadaMin: cadaMin);
        var step = new ContactWorkflowStep
        {
            TenantId = TenantId,
            ContactWorkflowId = wf.Id,
            StepType = ContactWorkflowStepType.Llamada,
            Label = "Perfilamiento",
            Orden = 0,
            ParamsJson = JsonSerializer.Serialize(call, new JsonSerializerOptions(JsonSerializerDefaults.Web))
        };
        inner.ContactWorkflowSteps.Add(step);
        inner.ContactWorkflowSchedules.Add(new ContactWorkflowSchedule
        {
            TenantId = TenantId,
            ContactWorkflowStepId = step.Id,
            StartTime = new TimeOnly(0, 0),
            EndTime = new TimeOnly(23, 59),
            ActiveDays = AllDays
        });
        inner.SaveChanges();

        var voice = new FakeVoice { Ok = true };
        var dispatcher = new ContactWorkflowDispatcher(
            new FakeAppDb(inner), new FakeTenantContext(TenantId), new FakeWhatsApp(), new FakeEmail(), new FakeTasks(), voice,
            TimeProvider.System, NullLogger<ContactWorkflowDispatcher>.Instance);
        return (dispatcher, voice, inner);
    }

    private static void AddVoiceCall(InnerDb inner, string callId, VoiceCallStatus status, string? reason)
    {
        inner.Set<Ecorex.Domain.Entities.VoiceCall>().Add(new Ecorex.Domain.Entities.VoiceCall
        {
            TenantId = TenantId,
            CallId = callId,
            FromNumber = "+5710000000",
            ToNumber = "+573001112233",
            Status = status,
            DisconnectionReason = reason
        });
        inner.SaveChanges();
    }

    [Fact]
    public async Task Llamada_IA_entrega_las_preguntas_del_formulario_y_los_campos_a_extraer()
    {
        var now = new DateTimeOffset(2026, 8, 3, 12, 0, 0, TimeSpan.Zero);
        var (dispatcher, voice, inner) = BuildVoiceCall(reintentos: null, cadaMin: null);

        Assert.Equal(1, await dispatcher.RunDueForTenantAsync(now));

        var req = Assert.Single(voice.Requests);
        Assert.Equal("+573001112233", req.ToNumber);
        Assert.StartsWith("Somos BITCODE.", req.PromptExtra);
        Assert.Contains("1. Canal preferido (opciones: WhatsApp, Correo)", req.PromptExtra);
        Assert.Contains("2. Que opina del servicio", req.PromptExtra);
        Assert.Equal(new[] { "canal", "opinion" }, req.AnalysisFields!.Select(f => f.Name));
        Assert.Equal(new[] { PerfilFormId }, req.FormulariosPermitidos);
        var run = await inner.ContactWorkflowRuns.SingleAsync();
        Assert.Equal(run.Id, req.ContactWorkflowRunId);
        Assert.Equal("voz-ia", run.Channel);
        Assert.Equal("call_1", run.ExternalRef);
    }

    [Fact]
    public async Task Si_no_contesta_reintenta_despues_de_la_espera_y_respeta_el_tope()
    {
        var now = new DateTimeOffset(2026, 8, 3, 12, 0, 0, TimeSpan.Zero);
        var (dispatcher, voice, inner) = BuildVoiceCall(reintentos: 1, cadaMin: 15);

        await dispatcher.RunDueForTenantAsync(now);
        AddVoiceCall(inner, "call_1", VoiceCallStatus.Ended, "dial_no_answer");

        // Antes de la espera: no vuelve a llamar.
        await dispatcher.RunDueForTenantAsync(now.AddMinutes(10));
        Assert.Single(voice.Requests);

        // Cumplida la espera: reintenta sobre la MISMA fila del run.
        await dispatcher.RunDueForTenantAsync(now.AddMinutes(16));
        Assert.Equal(2, voice.Requests.Count);
        var run = await inner.ContactWorkflowRuns.AsNoTracking().SingleAsync();
        Assert.Equal(2, run.Attempts);
        Assert.Equal("call_2", run.ExternalRef);

        // Tope alcanzado (1 reintento): aunque tampoco conteste, no llama mas.
        AddVoiceCall(inner, "call_2", VoiceCallStatus.Ended, "voicemail_reached");
        await dispatcher.RunDueForTenantAsync(now.AddMinutes(60));
        Assert.Equal(2, voice.Requests.Count);
    }

    [Fact]
    public async Task Si_contesto_no_reintenta()
    {
        var now = new DateTimeOffset(2026, 8, 3, 12, 0, 0, TimeSpan.Zero);
        var (dispatcher, voice, inner) = BuildVoiceCall(reintentos: 3, cadaMin: 5);

        await dispatcher.RunDueForTenantAsync(now);
        AddVoiceCall(inner, "call_1", VoiceCallStatus.Analyzed, "user_hangup");
        await dispatcher.RunDueForTenantAsync(now.AddMinutes(30));

        Assert.Single(voice.Requests);
    }
    // ---- Completar datos (ADR-0230): el motor solo ENCOLA empresas sin telefono/correo ----

    private static (ContactWorkflowDispatcher Dispatcher, InnerDb Inner, Guid StepId, Dictionary<string, Guid> Ids) BuildEnrich(
        string? paramsJson, int? packageSize = null, int? repeatEvery = null)
    {
        var inner = new InnerDb(new DbContextOptionsBuilder<InnerDb>()
            .UseInMemoryDatabase("cwd-enrich-" + Guid.NewGuid()).Options);
        inner.Tenants.Add(new Tenant { Id = TenantId, Name = "Tenant", TimeZoneId = "UTC" });
        var filtro = new TerceroFiltro { TenantId = TenantId, Nombre = "Todos", CriteriosJson = "[]" };
        inner.TerceroFiltros.Add(filtro);

        var ids = new Dictionary<string, Guid>();
        void Add(string key, TerceroTipo tipo, string? tel, string? mail)
        {
            var t = new Tercero { TenantId = TenantId, Nombre = key, Tipo = tipo, Estado = TerceroEstado.Activo, Telefono = tel, Email = mail };
            inner.Terceros.Add(t);
            ids[key] = t.Id;
        }
        Add("EmpresaVacia", TerceroTipo.Empresa, null, null);
        Add("EmpresaSinCorreo", TerceroTipo.Empresa, "3001112233", null);
        Add("EmpresaCompleta", TerceroTipo.Empresa, "3001112233", "a@b.co");
        Add("PersonaVacia", TerceroTipo.Persona, null, null);

        var wf = new ContactWorkflow { TenantId = TenantId, TerceroFiltroId = filtro.Id, Nombre = "Acciones", Activo = true };
        inner.ContactWorkflows.Add(wf);
        var step = new ContactWorkflowStep
        {
            TenantId = TenantId,
            ContactWorkflowId = wf.Id,
            StepType = ContactWorkflowStepType.CompletarDatos,
            Label = "Completar datos",
            Orden = 0,
            ParamsJson = paramsJson
        };
        inner.ContactWorkflowSteps.Add(step);
        inner.ContactWorkflowSchedules.Add(new ContactWorkflowSchedule
        {
            TenantId = TenantId,
            ContactWorkflowStepId = step.Id,
            StartTime = new TimeOnly(0, 0),
            EndTime = new TimeOnly(23, 59),
            ActiveDays = AllDays,
            PackageSize = packageSize,
            RepeatEvery = repeatEvery
        });
        inner.SaveChanges();

        var dispatcher = new ContactWorkflowDispatcher(
            new FakeAppDb(inner), new FakeTenantContext(TenantId), new FakeWhatsApp(), new FakeEmail(), new FakeTasks(), new FakeVoice(),
            TimeProvider.System, NullLogger<ContactWorkflowDispatcher>.Instance);
        return (dispatcher, inner, step.Id, ids);
    }

    private static readonly string EnrichParams = JsonSerializer.Serialize(
        new ContactWorkflowEnrichParams("cli_test", Guid.NewGuid()), new JsonSerializerOptions(JsonSerializerDefaults.Web));

    [Fact]
    public async Task CompletarDatos_encola_solo_empresas_con_datos_faltantes_y_no_repite()
    {
        var now = new DateTimeOffset(2026, 12, 9, 12, 0, 0, TimeSpan.Zero);
        var (dispatcher, inner, _, ids) = BuildEnrich(EnrichParams);

        var written = await dispatcher.RunDueForTenantAsync(now);

        Assert.Equal(2, written);
        var runs = await inner.ContactWorkflowRuns.AsNoTracking().ToListAsync();
        Assert.Equal(new[] { ids["EmpresaSinCorreo"], ids["EmpresaVacia"] }.OrderBy(x => x), runs.Select(r => r.TerceroId).OrderBy(x => x));
        Assert.All(runs, r => Assert.Equal(ContactWorkflowRunStatus.Pending, r.Status));
        Assert.All(runs, r => Assert.Equal(ContactEnrichChannel.Name, r.Channel));

        // Aunque la cola se vacie (procesados) y pase el dia, a quien ya se le busco no se le vuelve a buscar.
        foreach (var r in await inner.ContactWorkflowRuns.ToListAsync()) { r.Status = ContactWorkflowRunStatus.Sent; }
        await inner.SaveChangesAsync();
        Assert.Equal(0, await dispatcher.RunDueForTenantAsync(now.AddDays(1)));
        Assert.Equal(2, await inner.ContactWorkflowRuns.CountAsync());
    }

    [Fact]
    public async Task CompletarDatos_el_paquete_es_el_tope_del_dia()
    {
        var now = new DateTimeOffset(2026, 12, 9, 12, 0, 0, TimeSpan.Zero);
        var (dispatcher, inner, _, _) = BuildEnrich(EnrichParams, packageSize: 1);

        Assert.Equal(1, await dispatcher.RunDueForTenantAsync(now));
        // Sigue 1 Pending en cola: no se encola otra hasta que se procese.
        Assert.Equal(0, await dispatcher.RunDueForTenantAsync(now.AddMinutes(1)));
        foreach (var r in await inner.ContactWorkflowRuns.ToListAsync()) { r.Status = ContactWorkflowRunStatus.Sent; }
        await inner.SaveChangesAsync();
        // Ya se proceso, pero el paquete del dia se gasto: la cola NO se rellena hasta manana.
        Assert.Equal(0, await dispatcher.RunDueForTenantAsync(now.AddMinutes(2)));
        Assert.Equal(0, await dispatcher.RunDueForTenantAsync(now.AddHours(5)));
        Assert.Equal(1, await dispatcher.RunDueForTenantAsync(now.AddDays(1)));
        Assert.Equal(2, await inner.ContactWorkflowRuns.CountAsync());
    }

    [Fact]
    public async Task CompletarDatos_con_Repetir_cada_encola_otro_paquete_al_cumplirse_el_intervalo()
    {
        var now = new DateTimeOffset(2026, 12, 9, 12, 0, 0, TimeSpan.Zero);
        var (dispatcher, inner, _, _) = BuildEnrich(EnrichParams, packageSize: 1, repeatEvery: 60);

        Assert.Equal(1, await dispatcher.RunDueForTenantAsync(now));
        // El procesador la toma 30 min despues (DispatchedAtUtc cambia): el intervalo se mide desde que se ENCOLO.
        foreach (var r in await inner.ContactWorkflowRuns.ToListAsync())
        {
            r.Status = ContactWorkflowRunStatus.NoData;
            r.DispatchedAtUtc = now.AddMinutes(30);
        }
        await inner.SaveChangesAsync();
        Assert.Equal(0, await dispatcher.RunDueForTenantAsync(now.AddMinutes(45)));
        Assert.Equal(1, await dispatcher.RunDueForTenantAsync(now.AddMinutes(60)));
        Assert.Equal(2, await inner.ContactWorkflowRuns.CountAsync());
    }

    [Fact]
    public async Task CompletarDatos_sin_datos_no_se_reintenta()
    {
        var now = new DateTimeOffset(2026, 12, 9, 12, 0, 0, TimeSpan.Zero);
        var (dispatcher, inner, _, _) = BuildEnrich(EnrichParams);
        await dispatcher.RunDueForTenantAsync(now);
        foreach (var r in await inner.ContactWorkflowRuns.ToListAsync()) { r.Status = ContactWorkflowRunStatus.NoData; }
        await inner.SaveChangesAsync();

        Assert.Equal(0, await dispatcher.RunDueForTenantAsync(now.AddMinutes(30)));
        Assert.Equal(0, await dispatcher.RunDueForTenantAsync(now.AddDays(1)));
    }

    [Fact]
    public async Task CompletarDatos_Failed_vuelve_a_la_cola_en_la_misma_fila_tras_la_espera()
    {
        var now = new DateTimeOffset(2026, 12, 9, 12, 0, 0, TimeSpan.Zero);
        var (dispatcher, inner, _, _) = BuildEnrich(EnrichParams);
        await dispatcher.RunDueForTenantAsync(now);
        foreach (var r in await inner.ContactWorkflowRuns.ToListAsync())
        {
            r.Status = ContactWorkflowRunStatus.Failed;
            r.Error = "Colmena apagada";
        }
        await inner.SaveChangesAsync();

        Assert.Equal(0, await dispatcher.RunDueForTenantAsync(now.AddMinutes(5)));   // antes de la espera
        Assert.Equal(2, await dispatcher.RunDueForTenantAsync(now.AddMinutes(16)));  // pasada la espera
        var runs = await inner.ContactWorkflowRuns.AsNoTracking().ToListAsync();
        Assert.Equal(2, runs.Count);
        Assert.All(runs, r => Assert.Equal(ContactWorkflowRunStatus.Pending, r.Status));
        Assert.All(runs, r => Assert.Equal(2, r.Attempts));
        Assert.All(runs, r => Assert.Null(r.Error));
    }

    [Fact]
    public async Task CompletarDatos_sin_Colmena_o_agente_no_encola()
    {
        var now = new DateTimeOffset(2026, 12, 9, 12, 0, 0, TimeSpan.Zero);
        var (dispatcher, inner, _, _) = BuildEnrich(paramsJson: null);
        Assert.Equal(0, await dispatcher.RunDueForTenantAsync(now));
        Assert.Equal(0, await inner.ContactWorkflowRuns.CountAsync());
    }

    // ---- Ritmo de la accion (ADR-0256): tope por dia + repeticion al mismo contacto ----

    /// <summary>
    /// Paso WhatsApp sobre <paramref name="contacts"/> contactos (los de indice en <paramref name="sinTelefono"/> no
    /// tienen telefono, asi que quedan Saltados), con el ritmo dado y ventana abierta todo el dia.
    /// </summary>
    private static (ContactWorkflowDispatcher Dispatcher, FakeWhatsApp Whatsapp, InnerDb Inner) BuildPaced(
        int contacts, int? dailyCap, ContactRepeatMode mode, int? repeatAfterDays, params int[] sinTelefono)
    {
        var inner = new InnerDb(new DbContextOptionsBuilder<InnerDb>()
            .UseInMemoryDatabase("cwd-pace-" + Guid.NewGuid()).Options);
        inner.Tenants.Add(new Tenant { Id = TenantId, Name = "Demo", TimeZoneId = "UTC" });
        inner.WhatsAppLines.Add(new WhatsAppLine
        {
            TenantId = TenantId,
            InstanceName = "Linea 1",
            Status = WhatsAppLineStatus.Connected,
            PhoneNumber = "570000"
        });
        var filtro = new TerceroFiltro { TenantId = TenantId, Nombre = "Todos", CriteriosJson = "[]" };
        inner.TerceroFiltros.Add(filtro);
        for (var i = 0; i < contacts; i++)
        {
            inner.Terceros.Add(new Tercero
            {
                TenantId = TenantId,
                Nombre = "Contacto " + i,
                Tipo = TerceroTipo.Persona,
                Estado = TerceroEstado.Activo,
                Telefono = sinTelefono.Contains(i) ? null : "57300000" + i.ToString("D4")
            });
        }
        var wf = new ContactWorkflow { TenantId = TenantId, TerceroFiltroId = filtro.Id, Nombre = "Acciones", Activo = true };
        inner.ContactWorkflows.Add(wf);
        var step = new ContactWorkflowStep
        {
            TenantId = TenantId,
            ContactWorkflowId = wf.Id,
            StepType = ContactWorkflowStepType.WhatsApp,
            Label = "WhatsApp",
            Orden = 0,
            DailyCap = dailyCap,
            RepeatMode = mode,
            RepeatAfterDays = repeatAfterDays
        };
        inner.ContactWorkflowSteps.Add(step);
        inner.ContactWorkflowSchedules.Add(new ContactWorkflowSchedule
        {
            TenantId = TenantId,
            ContactWorkflowStepId = step.Id,
            StartTime = new TimeOnly(0, 0),
            EndTime = new TimeOnly(23, 59),
            ActiveDays = AllDays,
            TemplateId = "Hola, te contactamos."
        });
        inner.SaveChanges();

        var whatsapp = new FakeWhatsApp();
        var dispatcher = new ContactWorkflowDispatcher(
            new FakeAppDb(inner), new FakeTenantContext(TenantId), whatsapp, new FakeEmail(), new FakeTasks(), new FakeVoice(),
            TimeProvider.System, NullLogger<ContactWorkflowDispatcher>.Instance);
        return (dispatcher, whatsapp, inner);
    }

    private static async Task<List<Guid>> SentToAsync(InnerDb inner)
        => await inner.ContactWorkflowRuns.AsNoTracking()
            .Where(r => r.Status == ContactWorkflowRunStatus.Sent)
            .Select(r => r.TerceroId)
            .ToListAsync();

    [Fact]
    public async Task Goteo_una_vez_con_tope_avanza_por_el_filtro_sin_repetir()
    {
        // El caso del usuario: filtro de 5, tope 2 por dia, "una sola vez": 2 + 2 + 1 y para; nadie recibe dos veces.
        var day1 = new DateTimeOffset(2026, 12, 21, 12, 0, 0, TimeSpan.Zero);
        var (dispatcher, whatsapp, inner) = BuildPaced(5, dailyCap: 2, ContactRepeatMode.Once, null);

        await dispatcher.RunDueForTenantAsync(day1);
        Assert.Equal(2, whatsapp.Sends);
        // Mas pasadas el mismo dia: el tope del dia ya se lleno.
        await dispatcher.RunDueForTenantAsync(day1.AddMinutes(1));
        await dispatcher.RunDueForTenantAsync(day1.AddHours(3));
        Assert.Equal(2, whatsapp.Sends);

        await dispatcher.RunDueForTenantAsync(day1.AddDays(1));
        Assert.Equal(4, whatsapp.Sends);
        await dispatcher.RunDueForTenantAsync(day1.AddDays(2));
        Assert.Equal(5, whatsapp.Sends);
        // Filtro cubierto: no vuelve a nadie.
        await dispatcher.RunDueForTenantAsync(day1.AddDays(3));
        Assert.Equal(5, whatsapp.Sends);

        var sent = await SentToAsync(inner);
        Assert.Equal(5, sent.Count);
        Assert.Equal(5, sent.Distinct().Count());
    }

    [Fact]
    public async Task Goteo_suma_los_contactos_que_entran_al_filtro_despues()
    {
        var day1 = new DateTimeOffset(2026, 12, 21, 12, 0, 0, TimeSpan.Zero);
        var (dispatcher, whatsapp, inner) = BuildPaced(2, dailyCap: 10, ContactRepeatMode.Once, null);
        await dispatcher.RunDueForTenantAsync(day1);
        Assert.Equal(2, whatsapp.Sends);

        inner.Terceros.Add(new Tercero { TenantId = TenantId, Nombre = "Nuevo", Tipo = TerceroTipo.Persona, Estado = TerceroEstado.Activo, Telefono = "573009998877" });
        await inner.SaveChangesAsync();
        await dispatcher.RunDueForTenantAsync(day1.AddDays(1));
        Assert.Equal(3, whatsapp.Sends);
        Assert.EndsWith("3009998877", whatsapp.LastPhone);
    }

    [Fact]
    public async Task Cada_dia_con_tope_limita_el_dia_y_vuelve_a_empezar_al_otro()
    {
        // Comportamiento historico ("cada dia") con tope: el tope se respeta y al dia siguiente vuelve a empezar.
        var day1 = new DateTimeOffset(2026, 12, 21, 12, 0, 0, TimeSpan.Zero);
        var (dispatcher, whatsapp, inner) = BuildPaced(5, dailyCap: 2, ContactRepeatMode.Daily, null);

        await dispatcher.RunDueForTenantAsync(day1);
        await dispatcher.RunDueForTenantAsync(day1.AddMinutes(1));
        Assert.Equal(2, whatsapp.Sends);
        await dispatcher.RunDueForTenantAsync(day1.AddDays(1));
        Assert.Equal(4, whatsapp.Sends);
        Assert.Equal(2, await inner.ContactWorkflowRuns.CountAsync(r => r.WindowDate == DateOnly.FromDateTime(day1.AddDays(1).UtcDateTime)));
    }

    [Fact]
    public async Task Rotacion_cada_N_dias_vuelve_a_los_mismos_cuando_cumplen_la_espera()
    {
        var day1 = new DateTimeOffset(2026, 12, 21, 12, 0, 0, TimeSpan.Zero);
        var (dispatcher, whatsapp, inner) = BuildPaced(3, dailyCap: null, ContactRepeatMode.AfterDays, repeatAfterDays: 2);

        await dispatcher.RunDueForTenantAsync(day1);
        Assert.Equal(3, whatsapp.Sends);
        // Al dia siguiente aun no cumplen los 2 dias.
        await dispatcher.RunDueForTenantAsync(day1.AddDays(1));
        Assert.Equal(3, whatsapp.Sends);
        // Cumplidos los 2 dias: nueva vuelta, una fila nueva por contacto.
        await dispatcher.RunDueForTenantAsync(day1.AddDays(2));
        Assert.Equal(6, whatsapp.Sends);
        var sent = await SentToAsync(inner);
        Assert.Equal(3, sent.Distinct().Count());
        Assert.All(sent.GroupBy(x => x), g => Assert.Equal(2, g.Count()));
    }

    [Fact]
    public async Task Los_saltados_no_gastan_el_cupo_del_dia()
    {
        // 4 contactos, uno sin telefono (Saltado) y tope 2: el dia termina con 2 ENVIADOS, no con 1.
        var day1 = new DateTimeOffset(2026, 12, 21, 12, 0, 0, TimeSpan.Zero);
        var (dispatcher, whatsapp, inner) = BuildPaced(4, dailyCap: 2, ContactRepeatMode.Once, null, sinTelefono: 0);

        for (var i = 0; i < 4; i++)
        {
            await dispatcher.RunDueForTenantAsync(day1.AddMinutes(i));
        }
        Assert.Equal(2, whatsapp.Sends);
        Assert.Equal(2, await inner.ContactWorkflowRuns.CountAsync(r => r.Status == ContactWorkflowRunStatus.Sent));
    }
}
