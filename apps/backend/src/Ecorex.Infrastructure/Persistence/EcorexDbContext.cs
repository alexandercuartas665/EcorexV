using System.Reflection;
using Ecorex.Application.Common;
using Ecorex.Domain.Common;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Infrastructure.Persistence;

public class EcorexDbContext : DbContext, IApplicationDbContext, IScopedDbContext, IDirectorioModularDbContext, IDataProtectionKeyContext
{
    private readonly ITenantContext _tenantContext;

    public EcorexDbContext(DbContextOptions<EcorexDbContext> options, ITenantContext tenantContext)
        : base(options)
    {
        _tenantContext = tenantContext;
    }

    /// <summary>
    /// Constructor para contextos derivados por proveedor (p.ej. SqlServerEcorexDbContext),
    /// que existen unicamente para separar las migraciones por motor (ADR-001).
    /// </summary>
    protected EcorexDbContext(DbContextOptions options, ITenantContext tenantContext)
        : base(options)
    {
        _tenantContext = tenantContext;
    }

    // Globales (administradas por Super Admin / plataforma)
    public DbSet<Tenant> Tenants => Set<Tenant>();
    public DbSet<SaasPlan> SaasPlans => Set<SaasPlan>();
    public DbSet<MarketplaceItem> MarketplaceItems => Set<MarketplaceItem>();
    public DbSet<SaasPlanLimit> SaasPlanLimits => Set<SaasPlanLimit>();
    public DbSet<TenantSubscription> TenantSubscriptions => Set<TenantSubscription>();
    public DbSet<TenantPayment> TenantPayments => Set<TenantPayment>();
    public DbSet<WompiMasterConfig> WompiMasterConfigs => Set<WompiMasterConfig>();
    public DbSet<WompiWebhookEvent> WompiWebhookEvents => Set<WompiWebhookEvent>();
    public DbSet<EvolutionMasterConfig> EvolutionMasterConfigs => Set<EvolutionMasterConfig>();
    public DbSet<AiProviderConfig> AiProviderConfigs => Set<AiProviderConfig>();
    public DbSet<PlatformBranding> PlatformBrandings => Set<PlatformBranding>();
    public DbSet<EmailConfig> EmailConfigs => Set<EmailConfig>();
    public DbSet<TenantEmailConfig> TenantEmailConfigs => Set<TenantEmailConfig>();
    public DbSet<TenantTelegramConfig> TenantTelegramConfigs => Set<TenantTelegramConfig>();
    public DbSet<StorageConfig> StorageConfigs => Set<StorageConfig>();
    public DbSet<GoogleAuthConfig> GoogleAuthConfigs => Set<GoogleAuthConfig>();
    public DbSet<TenantApiConfig> TenantApiConfigs => Set<TenantApiConfig>();
    public DbSet<PasswordResetToken> PasswordResetTokens => Set<PasswordResetToken>();
    public DbSet<AccountActivationCode> AccountActivationCodes => Set<AccountActivationCode>();
    public DbSet<PlatformUser> PlatformUsers => Set<PlatformUser>();
    public DbSet<SuperAdminAuditLog> SuperAdminAuditLogs => Set<SuperAdminAuditLog>();
    // Catalogo GLOBAL de plantillas de reportes reutilizables entre tenants (ADR-0062): metadato de
    // plataforma (sin TenantId ni filtro de consulta), administrado por PlatformAdmin.
    public DbSet<ReportTemplate> ReportTemplates => Set<ReportTemplate>();
    public DbSet<SqlConsoleLog> SqlConsoleLogs => Set<SqlConsoleLog>();

    // Llaves de Data Protection compartidas entre apps (Api, SuperAdmin, Workers) para
    // que los secretos cifrados (Wompi, Evolution) se descifren en cualquiera de ellas.
    public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();

    // Tenant-scoped (con filtro global de consulta)
    public DbSet<TenantUser> TenantUsers => Set<TenantUser>();
    public DbSet<TenantConfiguration> TenantConfigurations => Set<TenantConfiguration>();
    public DbSet<TenantEvolutionConfig> TenantEvolutionConfigs => Set<TenantEvolutionConfig>();
    public DbSet<WhatsAppLine> WhatsAppLines => Set<WhatsAppLine>();
    public DbSet<PipelineStage> PipelineStages => Set<PipelineStage>();
    public DbSet<BusinessUnit> BusinessUnits => Set<BusinessUnit>();
    public DbSet<PipelineFieldDefinition> PipelineFieldDefinitions => Set<PipelineFieldDefinition>();
    public DbSet<Lead> Leads => Set<Lead>();
    public DbSet<LeadActivity> LeadActivities => Set<LeadActivity>();
    public DbSet<LeadNote> LeadNotes => Set<LeadNote>();
    public DbSet<LeadFile> LeadFiles => Set<LeadFile>();
    public DbSet<ContactImportBatch> ContactImportBatches => Set<ContactImportBatch>();
    // Extraccion de datos / web scraping acotado (modulo 000730, ADR-0025).
    public DbSet<ScrapeSource> ScrapeSources => Set<ScrapeSource>();
    public DbSet<ScrapeRun> ScrapeRuns => Set<ScrapeRun>();
    // Flujos de extraccion por navegador (modulo 000730, capitulo "Extraccion de Datos").
    public DbSet<ScrapeFlow> ScrapeFlows => Set<ScrapeFlow>();
    public DbSet<ContactSearchDefinition> ContactSearchDefinitions => Set<ContactSearchDefinition>();
    public DbSet<ContactSearchRun> ContactSearchRuns => Set<ContactSearchRun>();
    public DbSet<ScrapeStep> ScrapeSteps => Set<ScrapeStep>();
    public DbSet<ScrapeVariable> ScrapeVariables => Set<ScrapeVariable>();
    public DbSet<ScrapeFlowRun> ScrapeFlowRuns => Set<ScrapeFlowRun>();
    public DbSet<OtpMailboxConfig> OtpMailboxConfigs => Set<OtpMailboxConfig>();
    public DbSet<AgentActivityLog> AgentActivityLogs => Set<AgentActivityLog>();
    public DbSet<FollowUpTask> FollowUpTasks => Set<FollowUpTask>();
    public DbSet<Conversation> Conversations => Set<Conversation>();
    public DbSet<Message> Messages => Set<Message>();
    public DbSet<TenantBlockedNumber> TenantBlockedNumbers => Set<TenantBlockedNumber>();
    public DbSet<MessageTemplate> MessageTemplates => Set<MessageTemplate>();
    public DbSet<QuoteTemplate> QuoteTemplates => Set<QuoteTemplate>();
    public DbSet<EmailTemplate> EmailTemplates => Set<EmailTemplate>();
    public DbSet<TemplateAsset> TemplateAssets => Set<TemplateAsset>();
    public DbSet<EmailBrand> EmailBrands => Set<EmailBrand>();
    public DbSet<AiAgent> AiAgents => Set<AiAgent>();
    public DbSet<AiAgentResource> AiAgentResources => Set<AiAgentResource>();
    public DbSet<AiAgentPrompt> AiAgentPrompts => Set<AiAgentPrompt>();
    public DbSet<AiAgentCacheField> AiAgentCacheFields => Set<AiAgentCacheField>();
    public DbSet<AiAgentCacheValue> AiAgentCacheValues => Set<AiAgentCacheValue>();
    public DbSet<AiAgentLineBinding> AiAgentLineBindings => Set<AiAgentLineBinding>();
    public DbSet<AiAgentRunLog> AiAgentRunLogs => Set<AiAgentRunLog>();
    public DbSet<AiUsageLog> AiUsageLogs => Set<AiUsageLog>();
    public DbSet<AutomationRule> AutomationRules => Set<AutomationRule>();

    // Modulo Tableros (Kanban de tareas/proyectos por agencia).
    public DbSet<TaskBoard> TaskBoards => Set<TaskBoard>();
    public DbSet<TaskBoardColumn> TaskBoardColumns => Set<TaskBoardColumn>();
    public DbSet<TaskCard> TaskCards => Set<TaskCard>();
    public DbSet<TaskCardAssignment> TaskCardAssignments => Set<TaskCardAssignment>();
    public DbSet<TaskCardTag> TaskCardTags => Set<TaskCardTag>();
    public DbSet<TaskCardTagAssignment> TaskCardTagAssignments => Set<TaskCardTagAssignment>();
    public DbSet<TaskCardChecklistItem> TaskCardChecklistItems => Set<TaskCardChecklistItem>();
    public DbSet<TaskCardActivity> TaskCardActivities => Set<TaskCardActivity>();
    public DbSet<TaskCardAttachment> TaskCardAttachments => Set<TaskCardAttachment>();

    // Nucleo de tareas/proyectos (FASE 3, ADR-0013): TaskItem de primera clase con
    // consecutivo por tenant, estados propios, proyectos con ACL y worklogs.
    public DbSet<ActivityType> ActivityTypes => Set<ActivityType>();
    public DbSet<Project> Projects => Set<Project>();
    public DbSet<ProjectMember> ProjectMembers => Set<ProjectMember>();
    public DbSet<ProjectMilestone> ProjectMilestones => Set<ProjectMilestone>();
    public DbSet<ProjectBudgetItem> ProjectBudgetItems => Set<ProjectBudgetItem>();
    public DbSet<ProjectDofa> ProjectDofas => Set<ProjectDofa>();
    public DbSet<TaskItem> TaskItems => Set<TaskItem>();
    public DbSet<TaskItemTag> TaskItemTags => Set<TaskItemTag>();
    public DbSet<TaskItemTagAssignment> TaskItemTagAssignments => Set<TaskItemTagAssignment>();
    public DbSet<TaskBoardColumnTag> TaskBoardColumnTags => Set<TaskBoardColumnTag>();
    public DbSet<TaskWorkLog> TaskWorkLogs => Set<TaskWorkLog>();
    public DbSet<TaskItemActivity> TaskItemActivities => Set<TaskItemActivity>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<TaskItemAttachment> TaskItemAttachments => Set<TaskItemAttachment>();

    // Tableros de actividades unificados (ADR-0020): checklist y asignados M:N del TaskItem.
    public DbSet<TaskItemChecklistItem> TaskItemChecklistItems => Set<TaskItemChecklistItem>();
    public DbSet<TaskItemAssignment> TaskItemAssignments => Set<TaskItemAssignment>();
    // Campos personalizados de la tarea por tablero (ADR-0065).
    public DbSet<TaskFieldDefinition> TaskFieldDefinitions => Set<TaskFieldDefinition>();
    public DbSet<TenantSequence> TenantSequences => Set<TenantSequence>();

    // Motor de flujos BPMN (FASE 4, ADR-0014): definiciones versionadas, grafo materializado
    // (nodos + aristas), instancias por caso y historial de pasos append-only.
    public DbSet<WorkflowDefinition> WorkflowDefinitions => Set<WorkflowDefinition>();
    public DbSet<WorkflowNode> WorkflowNodes => Set<WorkflowNode>();
    public DbSet<WorkflowEdge> WorkflowEdges => Set<WorkflowEdge>();
    public DbSet<WorkflowDecisionToken> WorkflowDecisionTokens => Set<WorkflowDecisionToken>();
    public DbSet<WorkflowInstance> WorkflowInstances => Set<WorkflowInstance>();
    public DbSet<WorkflowStepHistory> WorkflowStepHistories => Set<WorkflowStepHistory>();

    // Formularios dinamicos (FASE 4, ADR-0015): definiciones con arbol contenedores ->
    // preguntas, respuestas como documento JSON, tokens de publicacion por URL y vinculos
    // formulario <-> paso de flujo.
    public DbSet<FormDefinition> FormDefinitions => Set<FormDefinition>();
    public DbSet<FormContainer> FormContainers => Set<FormContainer>();
    public DbSet<FormQuestion> FormQuestions => Set<FormQuestion>();
    public DbSet<FormResponse> FormResponses => Set<FormResponse>();
    public DbSet<FormResponseAudit> FormResponseAudits => Set<FormResponseAudit>();
    // Asistente de creacion de formularios por chat (Excel/PDF/imagen -> formulario).
    public DbSet<FormBuilderConversation> FormBuilderConversations => Set<FormBuilderConversation>();
    public DbSet<FormBuilderMessage> FormBuilderMessages => Set<FormBuilderMessage>();
    public DbSet<FormBuilderSnapshot> FormBuilderSnapshots => Set<FormBuilderSnapshot>();
    // Agente editor de plantillas de correo/WhatsApp (ADR-0175) + bajas de correo.
    public DbSet<TemplateAgentConversation> TemplateAgentConversations => Set<TemplateAgentConversation>();
    public DbSet<TemplateAgentMessage> TemplateAgentMessages => Set<TemplateAgentMessage>();
    public DbSet<TemplateSnapshot> TemplateSnapshots => Set<TemplateSnapshot>();
    public DbSet<EmailUnsubscribe> EmailUnsubscribes => Set<EmailUnsubscribe>();
    public DbSet<FormFlowLink> FormFlowLinks => Set<FormFlowLink>();
    public DbSet<FormToken> FormTokens => Set<FormToken>();
    public DbSet<FormSignatureToken> FormSignatureTokens => Set<FormSignatureToken>();
    public DbSet<FormRecordLink> FormRecordLinks => Set<FormRecordLink>();
    public DbSet<ConfidentialityPolicy> ConfidentialityPolicies => Set<ConfidentialityPolicy>();
    public DbSet<ConfidentialityPolicyAcceptance> ConfidentialityPolicyAcceptances => Set<ConfidentialityPolicyAcceptance>();
    public DbSet<WorkflowNodeForm> WorkflowNodeForms => Set<WorkflowNodeForm>();

    /// <summary>Agente de IA que atiende un nodo (a lo sumo uno por nodo). Ola 1: modelo y asignacion.</summary>
    public DbSet<WorkflowNodeAgent> WorkflowNodeAgents => Set<WorkflowNodeAgent>();
    public DbSet<WorkflowNodeNote> WorkflowNodeNotes => Set<WorkflowNodeNote>();

    // Motor de reglas (FASE 4 ola 3, ADR-0016): documentos de reglas, reglas con verbo
    // tipado, historial append-only con TTL y vinculos a preguntas de formulario y nodos
    // de flujo.
    public DbSet<RuleDocument> RuleDocuments => Set<RuleDocument>();
    public DbSet<Rule> Rules => Set<Rule>();
    public DbSet<RuleExecutionLog> RuleExecutionLogs => Set<RuleExecutionLog>();
    public DbSet<FormFieldRule> FormFieldRules => Set<FormFieldRule>();
    public DbSet<FormSubmitRule> FormSubmitRules => Set<FormSubmitRule>();
    public DbSet<WorkflowNodeRule> WorkflowNodeRules => Set<WorkflowNodeRule>();

    // Modulos de sistema (FASE 5, ADR-0017): organigrama del tenant (Dependencias, legacy
    // 000850) y registro de modulos (Modulos web, legacy 000109). ModuleDefinition es el
    // catalogo GLOBAL de plataforma (sin TenantId ni query filter); TenantModule es el
    // estado por tenant (scoped).
    public DbSet<OrgUnit> OrgUnits => Set<OrgUnit>();
    public DbSet<OrgUnitMember> OrgUnitMembers => Set<OrgUnitMember>();
    public DbSet<CardTag> CardTags => Set<CardTag>();
    public DbSet<FlowTag> FlowTags => Set<FlowTag>();
    public DbSet<FormTag> FormTags => Set<FormTag>();
    public DbSet<WorkflowNodePolicy> WorkflowNodePolicies => Set<WorkflowNodePolicy>();
    public DbSet<TenantOperatingDay> TenantOperatingDays => Set<TenantOperatingDay>();
    public DbSet<ModuleDefinition> ModuleDefinitions => Set<ModuleDefinition>();
    public DbSet<TenantModule> TenantModules => Set<TenantModule>();

    // Inventarios (grupo Sistema - Inventarios): catalogos normalizados (bodegas, marcas,
    // grupos, subgrupos, tipos) + items con imagenes por URL y existencias por bodega.
    public DbSet<ActivityPriority> ActivityPriorities => Set<ActivityPriority>();
    public DbSet<ActivityState> ActivityStates => Set<ActivityState>();
    public DbSet<ProjectType> ProjectTypes => Set<ProjectType>();
    public DbSet<Warehouse> Warehouses => Set<Warehouse>();
    public DbSet<Brand> Brands => Set<Brand>();
    public DbSet<ItemGroup> ItemGroups => Set<ItemGroup>();
    public DbSet<ItemSubgroup> ItemSubgroups => Set<ItemSubgroup>();
    public DbSet<ItemType> ItemTypes => Set<ItemType>();
    public DbSet<Item> Items => Set<Item>();
    public DbSet<ItemImage> ItemImages => Set<ItemImage>();
    public DbSet<ItemStock> ItemStocks => Set<ItemStock>();
    public DbSet<ItemFieldDefinition> ItemFieldDefinitions => Set<ItemFieldDefinition>();

    // Configuracion de la entidad (agencias/areas/sucursales del tenant + campos dinamicos).
    public DbSet<Entidad> Entidades => Set<Entidad>();
    public DbSet<EntidadFieldDefinition> EntidadFieldDefinitions => Set<EntidadFieldDefinition>();

    // Contenedor de datos (un DataModel agrupa varias tablas EAV + config de importacion).
    public DbSet<DataModel> DataModels => Set<DataModel>();
    public DbSet<DataDestination> DataDestinations => Set<DataDestination>();
    public DbSet<DataContainer> DataContainers => Set<DataContainer>();
    public DbSet<DataContainerColumn> DataContainerColumns => Set<DataContainerColumn>();
    public DbSet<DataContainerRow> DataContainerRows => Set<DataContainerRow>();
    public DbSet<DataContainerCell> DataContainerCells => Set<DataContainerCell>();
    public DbSet<DataContainerLink> DataContainerLinks => Set<DataContainerLink>();
    public DbSet<DataModelRelation> DataModelRelations => Set<DataModelRelation>();
    public DbSet<DataModelRelationLink> DataModelRelationLinks => Set<DataModelRelationLink>();
    public DbSet<DataConnector> DataConnectors => Set<DataConnector>();
    public DbSet<DataClient> DataClients => Set<DataClient>();
    public DbSet<ImportProcess> ImportProcesses => Set<ImportProcess>();
    public DbSet<ImportRun> ImportRuns => Set<ImportRun>();

    // Gestor Documental: Archivo central + Expedientes (TRD).
    public DbSet<DocumentoCategoria> DocumentoCategorias => Set<DocumentoCategoria>();
    public DbSet<DocumentoCarpeta> DocumentoCarpetas => Set<DocumentoCarpeta>();
    public DbSet<Documento> Documentos => Set<Documento>();
    public DbSet<DocumentoVersion> DocumentoVersiones => Set<DocumentoVersion>();
    public DbSet<DocumentoEtiquetaCatalogo> DocumentoEtiquetaCatalogos => Set<DocumentoEtiquetaCatalogo>();
    public DbSet<DocumentoEtiqueta> DocumentoEtiquetas => Set<DocumentoEtiqueta>();
    public DbSet<DocumentoDestacadoPersonal> DocumentoDestacadosPersonales => Set<DocumentoDestacadoPersonal>();
    public DbSet<DocumentoAuditoria> DocumentoAuditorias => Set<DocumentoAuditoria>();
    public DbSet<DocumentoConsumo> DocumentoConsumos => Set<DocumentoConsumo>();
    public DbSet<SerieDocumental> SeriesDocumentales => Set<SerieDocumental>();
    public DbSet<SubserieDocumental> SubseriesDocumentales => Set<SubserieDocumental>();
    public DbSet<SubserieTipologia> SubserieTipologias => Set<SubserieTipologia>();
    public DbSet<SubserieCampo> SubserieCampos => Set<SubserieCampo>();
    public DbSet<Expediente> Expedientes => Set<Expediente>();
    public DbSet<ExpedienteTipologia> ExpedienteTipologias => Set<ExpedienteTipologia>();
    public DbSet<ExpedienteCampo> ExpedienteCampos => Set<ExpedienteCampo>();

    // Plantillas HSM de WhatsApp (ADR-0029): mensajes plantilla con ciclo de aprobacion.
    public DbSet<WhatsAppTemplate> WhatsAppTemplates => Set<WhatsAppTemplate>();

    // Menu configurable por perfil (Ola 1): vistas del menu por tenant y sus nodos (arbol).
    public DbSet<MenuView> MenuViews => Set<MenuView>();
    public DbSet<MenuNode> MenuNodes => Set<MenuNode>();

    // Roles de permisos dinamicos (Ola B1, ADR-0032): matriz Modulo x Accion por tenant.
    public DbSet<Rol> Roles => Set<Rol>();
    public DbSet<RolPermiso> RolPermisos => Set<RolPermiso>();

    // Directorio General (modulo 000232): terceros (empresas / personas) con perfiles de
    // negocio, contactos embebidos y fichas dinamicas (jsonb). Multi-tenant (filtro global).
    public DbSet<Tercero> Terceros => Set<Tercero>();
    public DbSet<Asesor> Asesores => Set<Asesor>();
    public DbSet<TerceroContacto> TerceroContactos => Set<TerceroContacto>();
    public DbSet<TerceroFieldDefinition> TerceroFieldDefinitions => Set<TerceroFieldDefinition>();
    public DbSet<TerceroFichaDefinition> TerceroFichaDefinitions => Set<TerceroFichaDefinition>();
    public DbSet<TerceroFormLink> TerceroFormLinks => Set<TerceroFormLink>();
    public DbSet<TerceroNota> TerceroNotas => Set<TerceroNota>();
    // 2do motor de contactos (Directorio Modular, Capa 8): categorias componibles + multi-membership.
    public DbSet<DirectorioCategoria> DirectorioCategorias => Set<DirectorioCategoria>();
    public DbSet<DirectorioCategoriaSeccion> DirectorioCategoriaSecciones => Set<DirectorioCategoriaSeccion>();
    public DbSet<TerceroCategoria> TerceroCategorias => Set<TerceroCategoria>();
    public DbSet<TerceroVinculo> TerceroVinculos => Set<TerceroVinculo>();
    // ---- Gestor de Clientes (000740) ----
    public DbSet<BolsaColumna> BolsaColumnas => Set<BolsaColumna>();
    public DbSet<Oportunidad> Oportunidades => Set<Oportunidad>();
    public DbSet<OportunidadEstado> OportunidadEstados => Set<OportunidadEstado>();
    public DbSet<Cita> Citas => Set<Cita>();
    public DbSet<TerceroFiltro> TerceroFiltros => Set<TerceroFiltro>();
    public DbSet<ProspectoScrapeado> ProspectosScrapeados => Set<ProspectoScrapeado>();
    // Conciliacion DIAN de compras (Automatizaciones). CCD (encabezado) + renglones + 3 fuentes dummy (Fase 1).
    public DbSet<ConciliacionDianDocumento> ConciliacionDianDocumentos => Set<ConciliacionDianDocumento>();
    public DbSet<ConciliacionDianRenglon> ConciliacionDianRenglones => Set<ConciliacionDianRenglon>();
    public DbSet<ConciliacionDianBotDummy> ConciliacionDianBotDummies => Set<ConciliacionDianBotDummy>();
    public DbSet<ConciliacionDianNewtonDummy> ConciliacionDianNewtonDummies => Set<ConciliacionDianNewtonDummy>();
    public DbSet<ConciliacionDianErpRefDummy> ConciliacionDianErpRefDummies => Set<ConciliacionDianErpRefDummy>();
    public DbSet<UserTablePreference> UserTablePreferences => Set<UserTablePreference>();
    public DbSet<SavedFilter> SavedFilters => Set<SavedFilter>();
    public DbSet<ConciliacionRule> ConciliacionRules => Set<ConciliacionRule>();
    public DbSet<ConciliacionFieldDefinition> ConciliacionFieldDefinitions => Set<ConciliacionFieldDefinition>();
    public DbSet<ConciliacionFieldValue> ConciliacionFieldValues => Set<ConciliacionFieldValue>();
    public DbSet<ConciliacionDianAsignacion> ConciliacionDianAsignaciones => Set<ConciliacionDianAsignacion>();
    public DbSet<StoredFile> StoredFiles => Set<StoredFile>();
    // Analizador de documentos (carga de lotes de PDF al almacenamiento unificado).
    public DbSet<DocumentoAnalisis> DocumentosAnalisis => Set<DocumentoAnalisis>();
    // Config del Analizador: prompt principal por agente seleccionado (seleccion, no creacion, de agentes).
    public DbSet<DocumentoAnalisisAgentePrompt> DocumentosAnalisisAgentePrompts => Set<DocumentoAnalisisAgentePrompt>();
    // Modulo de Analisis (ADR-0158): libros de indicadores -> hojas -> widgets.
    public DbSet<AnalisisLibro> AnalisisLibros => Set<AnalisisLibro>();
    public DbSet<AnalisisHoja> AnalisisHojas => Set<AnalisisHoja>();
    public DbSet<AnalisisWidget> AnalisisWidgets => Set<AnalisisWidget>();
    public DbSet<AnalisisLibroToken> AnalisisLibroTokens => Set<AnalisisLibroToken>();
    // Modulo de Agendas (ADR-0165).
    public DbSet<AgendaTipoRecurso> AgendaTiposRecurso => Set<AgendaTipoRecurso>();
    public DbSet<AgendaRecurso> AgendaRecursos => Set<AgendaRecurso>();
    public DbSet<AgendaPlantilla> AgendaPlantillas => Set<AgendaPlantilla>();
    public DbSet<AgendaPlantillaFranja> AgendaPlantillaFranjas => Set<AgendaPlantillaFranja>();
    public DbSet<AgendaRecursoVigencia> AgendaRecursoVigencias => Set<AgendaRecursoVigencia>();
    public DbSet<AgendaRecursoFranja> AgendaRecursoFranjas => Set<AgendaRecursoFranja>();
    public DbSet<AgendaNovedad> AgendaNovedades => Set<AgendaNovedad>();
    public DbSet<AgendaServicio> AgendaServicios => Set<AgendaServicio>();
    public DbSet<AgendaServicioRequisito> AgendaServicioRequisitos => Set<AgendaServicioRequisito>();
    public DbSet<AgendaTurno> AgendaTurnos => Set<AgendaTurno>();
    public DbSet<AgendaTurnoRecurso> AgendaTurnoRecursos => Set<AgendaTurnoRecurso>();
    public DbSet<AgendaRecordatorioRegla> AgendaRecordatorioReglas => Set<AgendaRecordatorioRegla>();
    public DbSet<AgendaRecordatorioEnvio> AgendaRecordatorioEnvios => Set<AgendaRecordatorioEnvio>();
    // Paquetes resultantes de separar un documento unido (un PDF nuevo por soporte de pago).
    public DbSet<DocumentoAnalisisPaquete> DocumentosAnalisisPaquetes => Set<DocumentoAnalisisPaquete>();
    // Config del Analizador: campos de metadata que extrae el agente y columnas del modal (self-serve).
    public DbSet<DocumentoAnalisisMetadataCampo> DocumentosAnalisisMetadataCampos => Set<DocumentoAnalisisMetadataCampo>();
    // Requerimientos y Compras (Capa 10).
    public DbSet<RequerimientoOrigen> RequerimientoOrigenes => Set<RequerimientoOrigen>();
    public DbSet<RequerimientoProveedorRegla> RequerimientoProveedorReglas => Set<RequerimientoProveedorRegla>();
    public DbSet<RequerimientoCompra> RequerimientosCompra => Set<RequerimientoCompra>();
    public DbSet<RequerimientoCompraHijo> RequerimientoCompraHijos => Set<RequerimientoCompraHijo>();
    public DbSet<RequerimientoCotizacion> RequerimientoCotizaciones => Set<RequerimientoCotizacion>();
    public DbSet<RequerimientoFieldDefinition> RequerimientoFieldDefinitions => Set<RequerimientoFieldDefinition>();
    public DbSet<RequerimientoFieldValue> RequerimientoFieldValues => Set<RequerimientoFieldValue>();
    public DbSet<RequerimientoRfq> RequerimientoRfqs => Set<RequerimientoRfq>();
    public DbSet<RequerimientoRfqLinea> RequerimientoRfqLineas => Set<RequerimientoRfqLinea>();
    public DbSet<RequerimientoRfqToken> RequerimientoRfqTokens => Set<RequerimientoRfqToken>();
    // Disenador de acciones por filtro de contactos (ADR-0056): workflow 1:1 con el filtro.
    public DbSet<ContactWorkflow> ContactWorkflows => Set<ContactWorkflow>();
    public DbSet<ContactWorkflowStep> ContactWorkflowSteps => Set<ContactWorkflowStep>();
    public DbSet<ContactWorkflowSchedule> ContactWorkflowSchedules => Set<ContactWorkflowSchedule>();
    public DbSet<ContactWorkflowRun> ContactWorkflowRuns => Set<ContactWorkflowRun>();
    public DbSet<RetellVoiceLine> RetellVoiceLines => Set<RetellVoiceLine>();
    public DbSet<VoiceCall> VoiceCalls => Set<VoiceCall>();
    public DbSet<RetellAgentMap> RetellAgentMaps => Set<RetellAgentMap>();

    // Conceptos de actividades (modulo 000270): catalogo de dos niveles Categoria ->
    // Subcategoria (concepto). Multi-tenant (filtro global por reflexion).
    public DbSet<ActividadCategoria> ActividadCategorias => Set<ActividadCategoria>();
    public DbSet<ActividadSubcategoria> ActividadSubcategorias => Set<ActividadSubcategoria>();
    public DbSet<ConceptoActividad> ConceptosActividad => Set<ConceptoActividad>();
    public DbSet<ActividadSubcategoriaCargo> ActividadSubcategoriaCargos => Set<ActividadSubcategoriaCargo>();
    public DbSet<ActividadSubcategoriaTercero> ActividadSubcategoriaTerceros => Set<ActividadSubcategoriaTercero>();
    public DbSet<ActividadSubcategoriaNotificacion> ActividadSubcategoriaNotificaciones => Set<ActividadSubcategoriaNotificacion>();
    public DbSet<ActividadSubcategoriaSede> ActividadSubcategoriaSedes => Set<ActividadSubcategoriaSede>();
    public DbSet<ActividadSubcategoriaPlantillaGrupo> ActividadSubcategoriaPlantillaGrupos => Set<ActividadSubcategoriaPlantillaGrupo>();

    // Plantillas de documento (HTML rico con tokens) agrupadas por categoria: catalogo de configuracion
    // que alimenta el editor de documentos de una tarea (Gestor Documental).
    public DbSet<DocumentTemplateGroup> DocumentTemplateGroups => Set<DocumentTemplateGroup>();
    public DbSet<DocumentTemplate> DocumentTemplates => Set<DocumentTemplate>();

    // Motor de programaciones (modulo 000889 "Programar actividad"): "cron de negocio" gobernado.
    // Cabecera + reglas de recurrencia 1:N + canales N + bitacora de ejecucion (KPIs/idempotencia).
    public DbSet<ScheduledJob> ScheduledJobs => Set<ScheduledJob>();
    public DbSet<ScheduledJobRule> ScheduledJobRules => Set<ScheduledJobRule>();
    public DbSet<ScheduledJobChannel> ScheduledJobChannels => Set<ScheduledJobChannel>();
    public DbSet<ScheduledJobRun> ScheduledJobRuns => Set<ScheduledJobRun>();
    public DbSet<ReportDefinition> ReportDefinitions => Set<ReportDefinition>();
    public DbSet<ReportDefinitionRole> ReportDefinitionRoles => Set<ReportDefinitionRole>();
    // Conector de datos externos gobernado (ADR-0064): catalogo GLOBAL de plataforma + concesiones.
    public DbSet<ExternalDataSource> ExternalDataSources => Set<ExternalDataSource>();
    public DbSet<ExternalDataSet> ExternalDataSets => Set<ExternalDataSet>();
    public DbSet<ExternalDataSourceGrant> ExternalDataSourceGrants => Set<ExternalDataSourceGrant>();

    // Catalogo GLOBAL de ciudades / municipios (no tenant-scoped): compartido por todos los tenants.
    public DbSet<Ciudad> Ciudades => Set<Ciudad>();

    // API REST de configuracion (FASE 1): tokens Bearer por-tenant (hash SHA-256, nunca el valor).
    public DbSet<TenantApiToken> TenantApiTokens => Set<TenantApiToken>();

    // ADR-0176: vinculo tarea <-> registro de un sistema externo (idempotencia de integraciones).
    public DbSet<ExternalTaskLink> ExternalTaskLinks => Set<ExternalTaskLink>();

    // ADR-0179: maquetas en la nube (proyecto + versiones inmutables por ZIP).
    public DbSet<MockupProject> MockupProjects => Set<MockupProject>();
    public DbSet<MockupVersion> MockupVersions => Set<MockupVersion>();
    public DbSet<MockupShareLink> MockupShareLinks => Set<MockupShareLink>();
    // ADR-0262: sugerencias de los visitantes de esos enlaces.
    public DbSet<MockupSuggestion> MockupSuggestions => Set<MockupSuggestion>();
    // ADR-0183: cerebro digital (notas enlazadas) de cada proyecto de maqueta.
    public DbSet<MockupNote> MockupNotes => Set<MockupNote>();
    public DbSet<MockupNoteLink> MockupNoteLinks => Set<MockupNoteLink>();
    public DbSet<BrainFolder> BrainFolders => Set<BrainFolder>();
    // ADR-0200: cerebros como modulo propio (categorias + vinculo N:M con maquetas).
    public DbSet<Brain> Brains => Set<Brain>();
    public DbSet<BrainCategory> BrainCategories => Set<BrainCategory>();
    public DbSet<MockupProjectBrain> MockupProjectBrains => Set<MockupProjectBrain>();
    // ADR-0202: modulo de Formacion.
    public DbSet<Curso> Cursos => Set<Curso>();
    public DbSet<CursoModulo> CursoModulos => Set<CursoModulo>();
    public DbSet<CursoLeccion> CursoLecciones => Set<CursoLeccion>();
    public DbSet<CursoAsignacion> CursoAsignaciones => Set<CursoAsignacion>();
    public DbSet<CursoProgreso> CursoProgresos => Set<CursoProgreso>();
    public DbSet<CursoLeccionVista> CursoLeccionVistas => Set<CursoLeccionVista>();
    // ADR-0225: modulo de Mantenimientos.
    public DbSet<MttoTipoEquipo> MttoTiposEquipo => Set<MttoTipoEquipo>();
    public DbSet<MttoBloque> MttoBloques => Set<MttoBloque>();
    public DbSet<MttoTipoSeccion> MttoTipoSecciones => Set<MttoTipoSeccion>();
    public DbSet<MttoCampo> MttoCampos => Set<MttoCampo>();
    public DbSet<MttoEquipo> MttoEquipos => Set<MttoEquipo>();
    public DbSet<MttoEquipoValor> MttoEquipoValores => Set<MttoEquipoValor>();
    public DbSet<MttoEquipoFila> MttoEquipoFilas => Set<MttoEquipoFila>();
    public DbSet<MttoIntervencion> MttoIntervenciones => Set<MttoIntervencion>();
    public DbSet<MttoAjustes> MttoAjustes => Set<MttoAjustes>();
    public DbSet<MttoProgramacion> MttoProgramaciones => Set<MttoProgramacion>();
    public DbSet<MttoActividad> MttoActividades => Set<MttoActividad>();
    public DbSet<MttoMovimiento> MttoMovimientos => Set<MttoMovimiento>();
    // ADR-0264: Precios de Transferencia.
    public DbSet<PtMiembro> PtMiembros => Set<PtMiembro>();
    public DbSet<PtParametroAnio> PtParametrosAnio => Set<PtParametroAnio>();
    public DbSet<PtParametroFuente> PtParametroFuentes => Set<PtParametroFuente>();
    public DbSet<PtParametroFestivo> PtParametroFestivos => Set<PtParametroFestivo>();
    public DbSet<PtParametroJnc> PtParametroJurisdicciones => Set<PtParametroJnc>();
    public DbSet<PtParametroTarifa> PtParametroTarifas => Set<PtParametroTarifa>();
    public DbSet<PtParametroCambio> PtParametroCambios => Set<PtParametroCambio>();
    public DbSet<PtParametroReapertura> PtParametroReaperturas => Set<PtParametroReapertura>();
    public DbSet<PtCliente> PtClientes => Set<PtCliente>();
    public DbSet<PtEncargo> PtEncargos => Set<PtEncargo>();
    public DbSet<PtEncargoObligacion> PtEncargoObligaciones => Set<PtEncargoObligacion>();
    public DbSet<PtEncargoVinculado> PtEncargoVinculados => Set<PtEncargoVinculado>();
    public DbSet<PtVinculadoDireccion> PtVinculadoDirecciones => Set<PtVinculadoDireccion>();
    public DbSet<PtEncargoOperacion> PtEncargoOperaciones => Set<PtEncargoOperacion>();
    public DbSet<PtEncargoProgramacion> PtEncargoProgramaciones => Set<PtEncargoProgramacion>();
    public DbSet<PtEncargoBitacora> PtEncargoBitacora => Set<PtEncargoBitacora>();
    public DbSet<PtEncargoAviso> PtEncargoAvisos => Set<PtEncargoAviso>();
    public DbSet<PtSuplencia> PtSuplencias => Set<PtSuplencia>();
    public DbSet<PtEncargoLimite> PtEncargoLimites => Set<PtEncargoLimite>();
    public DbSet<PtConcepto> PtConceptos => Set<PtConcepto>();
    public DbSet<PtCargo> PtCargos => Set<PtCargo>();
    public DbSet<PtAcceso> PtAccesos => Set<PtAcceso>();
    public DbSet<PtAccesoFormulario> PtAccesoFormularios => Set<PtAccesoFormulario>();
    public DbSet<PtInvitacion> PtInvitaciones => Set<PtInvitacion>();
    public DbSet<PtCorreo> PtCorreos => Set<PtCorreo>();
    public DbSet<PtFormulario> PtFormularios => Set<PtFormulario>();
    public DbSet<PtFormularioVersion> PtFormularioVersiones => Set<PtFormularioVersion>();
    public DbSet<PtFormularioObservacion> PtFormularioObservaciones => Set<PtFormularioObservacion>();
    public DbSet<PtBrecha> PtBrechas => Set<PtBrecha>();
    public DbSet<PtArchivo> PtArchivos => Set<PtArchivo>();
    public DbSet<PtCompuertaEvento> PtCompuertaEventos => Set<PtCompuertaEvento>();
    public DbSet<PtEncargoCifra> PtEncargoCifras => Set<PtEncargoCifra>();
    public DbSet<PtPaquete1125> PtPaquetes1125 => Set<PtPaquete1125>();
    public DbSet<PtAnalisis> PtAnalisisEconomicos => Set<PtAnalisis>();
    public DbSet<PtComparable> PtComparables => Set<PtComparable>();
    public DbSet<PtComparableCambio> PtComparableCambios => Set<PtComparableCambio>();
    public DbSet<PtConsultaExterna> PtConsultasExternas => Set<PtConsultaExterna>();
    public DbSet<PtSoporteJnc> PtSoportesJnc => Set<PtSoporteJnc>();
    public DbSet<PtBibliotecaVersion> PtBibliotecaVersiones => Set<PtBibliotecaVersion>();
    public DbSet<PtDocumentoSeccion> PtDocumentoSecciones => Set<PtDocumentoSeccion>();
    public DbSet<PtDocumentoTexto> PtDocumentoTextos => Set<PtDocumentoTexto>();
    public DbSet<PtHallazgo> PtHallazgos => Set<PtHallazgo>();
    public DbSet<PtRevisionCalidad> PtRevisionesCalidad => Set<PtRevisionCalidad>();
    public DbSet<PtPublicacion> PtPublicaciones => Set<PtPublicacion>();
    public DbSet<PtEntregable> PtEntregables => Set<PtEntregable>();
    public DbSet<PtDescarga> PtDescargas => Set<PtDescarga>();
    public DbSet<PtRespuestaDian> PtRespuestasDian => Set<PtRespuestaDian>();
    public DbSet<PtPropuestaMejora> PtPropuestasMejora => Set<PtPropuestaMejora>();
    public DbSet<PtEnlaceAprobacion> PtEnlacesAprobacion => Set<PtEnlaceAprobacion>();
    public DbSet<PtAcuse> PtAcuses => Set<PtAcuse>();
    public DbSet<PtCbcJurisdiccion> PtCbcJurisdicciones => Set<PtCbcJurisdiccion>();
    public DbSet<PtCbcEntidad> PtCbcEntidades => Set<PtCbcEntidad>();

    // ADR-0263: Conciliacion bancaria.
    public DbSet<CbanCuenta> CbanCuentas => Set<CbanCuenta>();
    public DbSet<CbanPlantilla> CbanPlantillas => Set<CbanPlantilla>();
    public DbSet<CbanClase> CbanClases => Set<CbanClase>();
    public DbSet<CbanRegla> CbanReglas => Set<CbanRegla>();
    public DbSet<CbanAjustes> CbanAjustes => Set<CbanAjustes>();
    public DbSet<CbanCampo> CbanCampos => Set<CbanCampo>();
    public DbSet<CbanConciliacion> CbanConciliaciones => Set<CbanConciliacion>();
    public DbSet<CbanMovimiento> CbanMovimientos => Set<CbanMovimiento>();
    public DbSet<CbanRenglon> CbanRenglones => Set<CbanRenglon>();
    public DbSet<CbanArchivo> CbanArchivos => Set<CbanArchivo>();
    public DbSet<CbanComprobante> CbanComprobantes => Set<CbanComprobante>();
    public DbSet<CbanComprobanteLinea> CbanComprobanteLineas => Set<CbanComprobanteLinea>();
    public DbSet<CbanTasa> CbanTasas => Set<CbanTasa>();
    public DbSet<CbanBitacora> CbanBitacoras => Set<CbanBitacora>();
    public DbSet<CbanTarea> CbanTareas => Set<CbanTarea>();
    // ADR-0247: carga masiva de contactos.
    public DbSet<ContactBulkImport> ContactBulkImports => Set<ContactBulkImport>();
    public DbSet<ContactBulkImportRow> ContactBulkImportRows => Set<ContactBulkImportRow>();
    // ADR-0232: Historico de gran volumen.
    public DbSet<HistoricoContenedor> HistoricoContenedores => Set<HistoricoContenedor>();
    public DbSet<HistoricoRegistro> HistoricoRegistros => Set<HistoricoRegistro>();
    public DbSet<HistoricoCarga> HistoricoCargas => Set<HistoricoCarga>();
    public DbSet<HistoricoDia> HistoricoDias => Set<HistoricoDia>();
    public DbSet<HistoricoMes> HistoricoMeses => Set<HistoricoMes>();
    public DbSet<HistoricoArticulo> HistoricoArticulos => Set<HistoricoArticulo>();
    public DbSet<HistoricoMesCero> HistoricoMesesCero => Set<HistoricoMesCero>();
    public DbSet<ExistenciaContenedor> ExistenciaContenedores => Set<ExistenciaContenedor>();
    // ADR-0242: Cartera (cuando pagaria cada cliente).
    public DbSet<CarteraContenedor> CarteraContenedores => Set<CarteraContenedor>();
    // ADR-0234: Pronosticos.
    public DbSet<PronosticoModelo> PronosticoModelos => Set<PronosticoModelo>();
    public DbSet<PronosticoCorrida> PronosticoCorridas => Set<PronosticoCorrida>();
    public DbSet<PronosticoResultado> PronosticoResultados => Set<PronosticoResultado>();
    public DbSet<PronosticoCampoValor> PronosticoCampoValores => Set<PronosticoCampoValor>();
    public DbSet<PronosticoEleccion> PronosticoElecciones => Set<PronosticoEleccion>();
    public DbSet<PronosticoArticulo> PronosticoArticulos => Set<PronosticoArticulo>();
    public DbSet<PronosticoEnvio> PronosticoEnvios => Set<PronosticoEnvio>();
    public DbSet<CursoPregunta> CursoPreguntas => Set<CursoPregunta>();
    public DbSet<CursoIntento> CursoIntentos => Set<CursoIntento>();
    // ADR-0217: modulo Marketing - Estudio de contenido.
    public DbSet<MarketingCampaign> MarketingCampaigns => Set<MarketingCampaign>();
    public DbSet<MarketingAsset> MarketingAssets => Set<MarketingAsset>();
    public DbSet<MarketingPost> MarketingPosts => Set<MarketingPost>();
    public DbSet<MarketingPostAsset> MarketingPostAssets => Set<MarketingPostAsset>();
    public DbSet<MarketingPublication> MarketingPublications => Set<MarketingPublication>();
    public DbSet<MarketingPostEvent> MarketingPostEvents => Set<MarketingPostEvent>();
    public DbSet<MarketingPublicationView> MarketingPublicationViews => Set<MarketingPublicationView>();
    public DbSet<MarketingPublicationStats> MarketingPublicationStats => Set<MarketingPublicationStats>();
    public DbSet<MarketingMetaConnection> MarketingMetaConnections => Set<MarketingMetaConnection>();
    public DbSet<MetaAppConfig> MetaAppConfigs => Set<MetaAppConfig>();
    public DbSet<MarketingTikTokConnection> MarketingTikTokConnections => Set<MarketingTikTokConnection>();
    public DbSet<TikTokAppConfig> TikTokAppConfigs => Set<TikTokAppConfig>();
    public DbSet<MarketingAdAccount> MarketingAdAccounts => Set<MarketingAdAccount>();
    public DbSet<MarketingAdCampaign> MarketingAdCampaigns => Set<MarketingAdCampaign>();
    public DbSet<MarketingAdStats> MarketingAdStats => Set<MarketingAdStats>();
    public DbSet<MarketingAdAudience> MarketingAdAudiences => Set<MarketingAdAudience>();
    // ADR-0200 ola 3: cerebros plantilla de plataforma (Super Admin).
    public DbSet<BrainTemplate> BrainTemplates => Set<BrainTemplate>();
    public DbSet<BrainTemplateNote> BrainTemplateNotes => Set<BrainTemplateNote>();
    public DbSet<PlatformApiToken> PlatformApiTokens => Set<PlatformApiToken>();

    /// <summary>
    /// Transaccion explicita para casos de uso multi-paso (IApplicationDbContext).
    /// </summary>
    public Task<Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction> BeginTransactionAsync(
        CancellationToken cancellationToken = default)
        => Database.BeginTransactionAsync(cancellationToken);

    /// <summary>Hay una transaccion abierta (los casos de uso anidados se unen a ella).</summary>
    public bool HasActiveTransaction => Database.CurrentTransaction is not null;

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // Todos los enums se persisten como texto (legibles y estables ante reordenamientos).
        configurationBuilder.Properties<TenantStatus>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<TenantKind>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<SubscriptionStatus>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<BillingFrequency>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<PaymentStatus>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<PlatformRole>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<FormBuilderConversationStatus>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<FormBuilderMessageRole>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<FormSnapshotTrigger>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<FormBuilderProposalState>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<TemplateAgentKind>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<LimitEnforcementMode>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<AuditActorType>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<TenantRole>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<PlatformUserStatus>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<LeadVisibility>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<WhatsAppLineStatus>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<LeadStatus>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<FollowUpTaskStatus>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<MessageDirection>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<MessageMediaType>().HaveConversion<string>().HaveMaxLength(40);
        // ADR-0125 v2: estado de ruteo del soporte del cliente, como texto legible (consistente con MessageMediaType).
        configurationBuilder.Properties<ClientSupportStatus>().HaveConversion<string>().HaveMaxLength(20);
        configurationBuilder.Properties<AiProvider>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<AgentResourceType>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<AutomationTrigger>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<AutomationAction>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<WompiEnvironment>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<WompiIntegrationStatus>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<EvolutionIntegrationStatus>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<WebhookProcessingStatus>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<PipelineFieldType>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<BusinessUnitModalKind>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<TaskActivityType>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<NotificationKind>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<MockupSuggestionStatus>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<DofaQuadrant>().HaveConversion<string>().HaveMaxLength(20);
        configurationBuilder.Properties<OportunidadEtapa>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<OportunidadEstadoTipo>().HaveConversion<string>().HaveMaxLength(20);
        configurationBuilder.Properties<ContactWorkflowStepType>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<ContactWorkflowRunStatus>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<ContactRepeatMode>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<EmailDeliveryStatus>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<CitaTipo>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<AgendaVinculo>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<AgendaNovedadTipo>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<AgendaTurnoEstado>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<AgendaTurnoOrigen>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<AgendaRecordatorioCanal>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<AgendaRecordatorioFueraHorario>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<AgendaRecordatorioEnvioEstado>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<AiAgentRunLogKind>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<WhatsAppProvider>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<ProjectStatus>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<TaskPriority>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<TaskItemStatus>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<WorkLogKind>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<WorkflowNodeType>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<WorkflowAssigneeSource>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<WorkflowInstanceStatus>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<WorkflowStepStatus>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<FormStatus>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<FormContainerType>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<FormControlType>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<FormResponseStatus>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<FormFlowLinkStatus>().HaveConversion<string>().HaveMaxLength(40);
        // Origen de datos / lookup (ola F1): enums persistidos como string para DAL dual.
        configurationBuilder.Properties<FormSourceKind>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<FormFieldPresentation>().HaveConversion<string>().HaveMaxLength(40);
        // Calculo / agregacion (ola F2).
        configurationBuilder.Properties<FormAggregate>().HaveConversion<string>().HaveMaxLength(40);
        // Transaccionalidad (ola F3).
        configurationBuilder.Properties<FormIdentityMode>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<FormCardLayout>().HaveConversion<string>().HaveMaxLength(20);
        configurationBuilder.Properties<FormRecordStatus>().HaveConversion<string>().HaveMaxLength(40);
        // Transversales (ola F6).
        configurationBuilder.Properties<FormDefaultDynamic>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<RuleStatus>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<RuleTriggerKind>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<RuleExecutionStatus>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<OrgUnitKind>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<OrgUnitClassifier>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<ModuleArea>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<TaskBoardStatus>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<TaskBoardKind>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<ScrapeSourceKind>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<ScrapeSourceStatus>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<ScrapeRunStatus>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<ScrapeStepKind>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<ScrapeWarningAction>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<AgentActivityKind>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<AgentActivityResult>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<WhatsAppTemplateCategory>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<WhatsAppTemplateHeaderType>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<WhatsAppTemplateStatus>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<MenuNodeKind>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<MenuNodeState>().HaveConversion<string>().HaveMaxLength(40);
        // Directorio General (000232): Tipo/Estado/IdTipo como texto legible. TerceroPerfil NO
        // se convierte a texto: es [Flags] y se guarda como int para filtrar por bits en SQL.
        configurationBuilder.Properties<TerceroTipo>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<TerceroEstado>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<TerceroIdTipo>().HaveConversion<string>().HaveMaxLength(40);
        // Campos configurables por ficha (000232): el tipo del campo se guarda como texto legible.
        configurationBuilder.Properties<TerceroFieldType>().HaveConversion<string>().HaveMaxLength(40);
        // 2do motor de contactos (Directorio Modular, Capa 8): marca de motor como texto legible.
        configurationBuilder.Properties<DirectoryEngine>().HaveConversion<string>().HaveMaxLength(20);
        // Configuracion de la entidad (000615): naturaleza de la entidad (Sede/Area) como texto.
        configurationBuilder.Properties<EntidadKind>().HaveConversion<string>().HaveMaxLength(20);
        // Contenedor de datos: enums como texto.
        configurationBuilder.Properties<DataContainerColumnType>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<DataModelRelationKind>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<DataSourceKind>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<ConnectorAuthKind>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<ImportScheduleKind>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<ImportRunTrigger>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<ImportRunResult>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<ConnectorKind>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<DbEngine>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<DestinationKind>().HaveConversion<string>().HaveMaxLength(40);
        // Gestor Documental: enums como texto (legibles en la BD y estables ante reordenamientos).
        configurationBuilder.Properties<OrigenDocumento>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<EstadoDocumento>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<VisibilidadDocumento>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<TipoEventoDocumento>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<TipoEventoConsumo>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<DispositivoConsumo>().HaveConversion<string>().HaveMaxLength(40);
        // Motor de programaciones (000889 "Programar actividad"): enums como texto legible.
        configurationBuilder.Properties<ScheduledJobType>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<ScheduledJobStatus>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<ScheduledJobPriority>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<ScheduledJobFrequency>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<ScheduledJobChannelType>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<ScheduledJobRunResult>().HaveConversion<string>().HaveMaxLength(40);
        // Motor de Reportes y BI (ADR-0051).
        configurationBuilder.Properties<ReportDefinitionKind>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<ReportDefinitionStatus>().HaveConversion<string>().HaveMaxLength(40);
        // Plantillas de reportes reutilizables entre tenants (ADR-0062).
        configurationBuilder.Properties<ReportTemplateKind>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<ReportTemplateSourceKind>().HaveConversion<string>().HaveMaxLength(40);
        // Conector de datos externos gobernado (ADR-0064): el proveedor se persiste como texto.
        configurationBuilder.Properties<ExternalDataProvider>().HaveConversion<string>().HaveMaxLength(40);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // DAL dual (ADR-001): el modelo es neutro salvo los puntos marcados con este flag,
        // donde cada proveedor (PostgreSQL / SQL Server) recibe su tipo o sintaxis equivalente.
        var isNpgsql = Database.IsNpgsql();

        ConfigureEntities(modelBuilder, isNpgsql);
        ConfigureDbFunctions(modelBuilder, isNpgsql);
        ApplyTenantQueryFilters(modelBuilder);
    }

    /// <summary>
    /// Funciones de BD de conversion segura de celdas de contenedor (ADR-0194 adenda v0.16.451). Las crea la migracion
    /// AddContainerValueFunctions en cada motor; aqui solo se mapean para que EF las traduzca (parametrizado, sin SQL
    /// crudo en el codigo). En SQL Server las escalares de usuario exigen esquema (dbo).
    /// </summary>
    private static void ConfigureDbFunctions(ModelBuilder modelBuilder, bool isNpgsql)
    {
        var schema = isNpgsql ? null : "dbo";
        var fns = typeof(Ecorex.Application.Reporting.Sources.ContainerValueFunctions);

        var dateKey = modelBuilder.HasDbFunction(fns.GetMethod(nameof(Ecorex.Application.Reporting.Sources.ContainerValueFunctions.DateKey))!)
            .HasName(Ecorex.Application.Reporting.Sources.ContainerValueFunctions.DateKeyFunction)
            .HasStoreType(isNpgsql ? "text" : "nvarchar(10)");
        dateKey.HasSchema(schema);
        dateKey.HasParameter("value").HasStoreType(isNpgsql ? "text" : "nvarchar(max)");

        var number = modelBuilder.HasDbFunction(fns.GetMethod(nameof(Ecorex.Application.Reporting.Sources.ContainerValueFunctions.Number))!)
            .HasName(Ecorex.Application.Reporting.Sources.ContainerValueFunctions.NumberFunction)
            .HasStoreType(isNpgsql ? "numeric" : "decimal(38,10)");
        number.HasSchema(schema);
        number.HasParameter("value").HasStoreType(isNpgsql ? "text" : "nvarchar(max)");
    }

    private static void ConfigureEntities(ModelBuilder modelBuilder, bool isNpgsql)
    {
        // jsonb existe solo en PostgreSQL; en SQL Server el equivalente practico es nvarchar(max).
        var jsonColumnType = isNpgsql ? "jsonb" : "nvarchar(max)";
        // "text" en SQL Server esta deprecado y no soporta operadores de comparacion (=);
        // el equivalente correcto es nvarchar(max).
        var longTextColumnType = isNpgsql ? "text" : "nvarchar(max)";
        modelBuilder.Entity<Tenant>(b =>
        {
            b.Property(x => x.Name).HasMaxLength(200).IsRequired();
            b.Property(x => x.LegalName).HasMaxLength(250);
            b.Property(x => x.TaxId).HasMaxLength(80);
            b.Property(x => x.Country).HasMaxLength(80);
            // Zona horaria IANA del tenant (regla 9): la usa el motor de programaciones (000889).
            b.Property(x => x.TimeZoneId).HasMaxLength(60);
            b.Property(x => x.Currency).HasMaxLength(10);
            b.Property(x => x.City).HasMaxLength(120);
            b.Property(x => x.Address).HasMaxLength(300);
            b.Property(x => x.Phone).HasMaxLength(80);
            b.Property(x => x.Email).HasMaxLength(200);
            b.Property(x => x.LogoUrl).HasMaxLength(500);
            b.Property(x => x.PublicBookingToken).HasMaxLength(64);
            b.Property(x => x.PublicBookingBaseUrl).HasMaxLength(300);
            b.HasIndex(x => x.PublicBookingToken).IsUnique()
                .HasFilter(isNpgsql ? "public_booking_token IS NOT NULL" : "[public_booking_token] IS NOT NULL");
        });

        modelBuilder.Entity<SaasPlan>(b =>
        {
            b.Property(x => x.Name).HasMaxLength(150).IsRequired();
            b.Property(x => x.Currency).HasMaxLength(10);
            b.Property(x => x.MonthlyPrice).HasPrecision(12, 2);
            b.Property(x => x.YearlyPrice).HasPrecision(12, 2);
            b.HasMany(x => x.Limits)
                .WithOne(x => x.Plan!)
                .HasForeignKey(x => x.PlanId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<SaasPlanLimit>(b =>
        {
            b.Property(x => x.LimitKey).HasMaxLength(150).IsRequired();
            b.Property(x => x.LimitUnit).HasMaxLength(50);
            b.HasIndex(x => new { x.PlanId, x.LimitKey }).IsUnique();
        });

        modelBuilder.Entity<TenantSubscription>(b =>
        {
            b.HasOne(x => x.Tenant).WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne(x => x.Plan).WithMany().HasForeignKey(x => x.PlanId).OnDelete(DeleteBehavior.Restrict);
            b.Property(x => x.PaymentMethodLabel).HasMaxLength(80);
            b.HasIndex(x => x.TenantId);
        });

        modelBuilder.Entity<TenantPayment>(b =>
        {
            b.Property(x => x.Amount).HasPrecision(12, 2);
            b.Property(x => x.Currency).HasMaxLength(10).IsRequired();
            b.Property(x => x.Provider).HasMaxLength(50).IsRequired();
            b.Property(x => x.ProviderReference).HasMaxLength(200);
            b.HasOne(x => x.Subscription).WithMany().HasForeignKey(x => x.SubscriptionId).OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(x => x.TenantId);
        });

        modelBuilder.Entity<PlatformUser>(b =>
        {
            b.Property(x => x.Email).HasMaxLength(256).IsRequired();
            b.Property(x => x.DisplayName).HasMaxLength(200);
            b.Property(x => x.GoogleSubject).HasMaxLength(255);
            b.Property(x => x.AuthProvider).HasMaxLength(50).IsRequired();
            b.HasIndex(x => x.Email).IsUnique();
            b.HasIndex(x => x.GoogleSubject).IsUnique()
                .HasFilter(isNpgsql ? "google_subject IS NOT NULL" : "[google_subject] IS NOT NULL");
        });

        modelBuilder.Entity<SuperAdminAuditLog>(b =>
        {
            b.Property(x => x.ActionName).HasMaxLength(200).IsRequired();
            b.Property(x => x.EntityName).HasMaxLength(150).IsRequired();
            b.Property(x => x.IpAddress).HasMaxLength(80);
            b.Property(x => x.PreviousValue).HasColumnType(jsonColumnType);
            b.Property(x => x.NewValue).HasColumnType(jsonColumnType);
            b.HasIndex(x => x.TenantId);
            b.HasIndex(x => x.CreatedAt);
        });

        modelBuilder.Entity<PlatformBranding>(b =>
        {
            b.Property(x => x.PlatformName).HasMaxLength(120).IsRequired();
            b.Property(x => x.Tagline).HasMaxLength(160);
            b.Property(x => x.LoginLogoUrl).HasMaxLength(500);
            b.Property(x => x.LoginHeadline).HasMaxLength(160);
            b.Property(x => x.LoginSubtext).HasMaxLength(600);
        });

        modelBuilder.Entity<EmailConfig>(b =>
        {
            b.Property(x => x.SmtpHost).HasMaxLength(200);
            b.Property(x => x.SmtpUser).HasMaxLength(200);
            b.Property(x => x.FromEmail).HasMaxLength(200);
            b.Property(x => x.FromName).HasMaxLength(160);
            b.Property(x => x.EventWebhookToken).HasMaxLength(64);
        });

        // Almacenamiento global (Azure Blob). Singleton de plataforma; la cadena va cifrada.
        modelBuilder.Entity<StorageConfig>(b =>
        {
            b.Property(x => x.Provider).HasMaxLength(40);
            b.Property(x => x.ContainerName).HasMaxLength(120);
        });

        // Servidor SMTP propio del tenant (uno por tenant): el filtro global lo acota; el indice
        // unico por TenantId garantiza el singleton por empresa.
        modelBuilder.Entity<TenantEmailConfig>(b =>
        {
            b.Property(x => x.SmtpHost).HasMaxLength(200);
            b.Property(x => x.SmtpUser).HasMaxLength(200);
            b.Property(x => x.FromEmail).HasMaxLength(200);
            b.Property(x => x.FromName).HasMaxLength(160);
            b.Property(x => x.EventWebhookToken).HasMaxLength(64);
            b.HasIndex(x => x.TenantId).IsUnique();
        });

        // Bot de Telegram del tenant (Ola 3 del Cierre): un registro por tenant; token cifrado.
        modelBuilder.Entity<TenantTelegramConfig>(b =>
        {
            b.Property(x => x.BotUsername).HasMaxLength(100);
            b.HasIndex(x => x.TenantId).IsUnique();
        });

        // Voz IA (Retell/Telnyx, ADR-0056): config por tenant (unica), llamadas, y mapa de agentes.
        modelBuilder.Entity<RetellVoiceLine>(b =>
        {
            b.Property(x => x.Name).HasMaxLength(120).IsRequired();
            b.Property(x => x.FromNumber).HasMaxLength(24);
            b.Property(x => x.TerminationUri).HasMaxLength(200);
            b.Property(x => x.SipUsername).HasMaxLength(120);
            b.Property(x => x.VoiceId).HasMaxLength(120);
            b.Property(x => x.RetellAgentId).HasMaxLength(120);
            b.Property(x => x.Language).HasMaxLength(16);
            // Varias lineas por tenant (no unico); indice por tenant para el listado.
            b.HasIndex(x => x.TenantId);
        });
        modelBuilder.Entity<VoiceCall>(b =>
        {
            b.Property(x => x.CallId).HasMaxLength(120).IsRequired();
            b.Property(x => x.RetellAgentId).HasMaxLength(120);
            b.Property(x => x.FromNumber).HasMaxLength(24);
            b.Property(x => x.ToNumber).HasMaxLength(24);
            b.Property(x => x.Objetivo).HasMaxLength(40);
            b.HasIndex(x => new { x.TenantId, x.CallId }).IsUnique();
        });
        modelBuilder.Entity<RetellAgentMap>(b =>
        {
            b.Property(x => x.PromptHash).HasMaxLength(64).IsRequired();
            b.Property(x => x.RetellLlmId).HasMaxLength(120).IsRequired();
            b.Property(x => x.RetellAgentId).HasMaxLength(120).IsRequired();
            b.HasIndex(x => new { x.TenantId, x.PromptHash }).IsUnique();
        });

        modelBuilder.Entity<PasswordResetToken>(b =>
        {
            b.Property(x => x.TokenHash).HasMaxLength(80).IsRequired();
            b.HasIndex(x => x.TokenHash);
            b.HasIndex(x => x.PlatformUserId);
        });

        modelBuilder.Entity<AccountActivationCode>(b =>
        {
            b.Property(x => x.CodeHash).HasMaxLength(80).IsRequired();
            b.HasIndex(x => x.PlatformUserId);
        });

        modelBuilder.Entity<GoogleAuthConfig>(b =>
        {
            b.Property(x => x.ClientId).HasMaxLength(300);
        });

        modelBuilder.Entity<TenantApiConfig>(b =>
        {
            b.Property(x => x.ApiKeyHash).HasMaxLength(80);
            b.HasIndex(x => x.ApiKeyHash);
            b.HasIndex(x => x.TenantId).IsUnique();
        });

        modelBuilder.Entity<WompiMasterConfig>(b =>
        {
            b.Property(x => x.PublicKey).HasMaxLength(200);
            b.Property(x => x.WebhookEndpoint).HasMaxLength(500);
            b.Property(x => x.Currency).HasMaxLength(10).IsRequired();
        });

        modelBuilder.Entity<EvolutionMasterConfig>(b =>
        {
            b.Property(x => x.BaseUrl).HasMaxLength(500);
            b.Property(x => x.WebhookMode).HasMaxLength(20).HasDefaultValue("Development");
            b.Property(x => x.WebhookPublicUrl).HasMaxLength(500);
            b.Property(x => x.WebhookActiveUrl).HasMaxLength(500);
            b.Property(x => x.WebhookToken).HasMaxLength(200);
        });

        modelBuilder.Entity<AiProviderConfig>(b =>
        {
            b.Property(x => x.Model).HasMaxLength(120);
            b.Property(x => x.BaseUrl).HasMaxLength(500);
            b.Property(x => x.TranscriptionModel).HasMaxLength(120);
            b.HasIndex(x => x.Provider).IsUnique();
        });

        modelBuilder.Entity<WompiWebhookEvent>(b =>
        {
            b.Property(x => x.ProviderEventId).HasMaxLength(250).IsRequired();
            b.Property(x => x.TransactionId).HasMaxLength(200);
            b.Property(x => x.Reference).HasMaxLength(200);
            b.Property(x => x.Note).HasMaxLength(500);
            b.Property(x => x.RawPayload).HasColumnType(jsonColumnType);
            // Idempotencia: un evento (transaction + timestamp) no se procesa dos veces.
            b.HasIndex(x => x.ProviderEventId).IsUnique();
        });

        modelBuilder.Entity<TenantUser>(b =>
        {
            b.Property(x => x.Email).HasMaxLength(256).IsRequired();
            b.Property(x => x.InvitationToken).HasMaxLength(128);
            b.Property(x => x.DocumentCode).HasMaxLength(60);
            b.Property(x => x.Phone).HasMaxLength(40);
            b.Property(x => x.FirmaHtml).HasMaxLength(4000);
            b.Property(x => x.ExternalPortal).HasMaxLength(60); // ADR-0270
            b.HasOne(x => x.PlatformUser).WithMany().HasForeignKey(x => x.PlatformUserId).OnDelete(DeleteBehavior.Restrict);
            // Asignacion usuario->vista del menu (Ola 1). NO ACTION: borrar una vista no arrastra
            // al usuario por cascada (la app deja MenuViewId en null antes de borrar la vista).
            b.HasOne(x => x.MenuView).WithMany().HasForeignKey(x => x.MenuViewId).OnDelete(DeleteBehavior.Restrict);
            // Rol de permisos (Ola B1). NO ACTION: borrar un rol no arrastra al usuario por cascada
            // (la app bloquea el borrado de un rol con usuarios asignados). Ver ADR-0032.
            b.HasOne(x => x.Rol).WithMany().HasForeignKey(x => x.RolId).OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(x => new { x.TenantId, x.PlatformUserId }).IsUnique();
            b.HasIndex(x => new { x.TenantId, x.Email }).IsUnique();
            b.HasIndex(x => x.InvitationToken);
            b.HasIndex(x => x.MenuViewId);
            b.HasIndex(x => x.RolId);
        });

        modelBuilder.Entity<TenantConfiguration>(b =>
        {
            b.Property(x => x.ConfigKey).HasMaxLength(150).IsRequired();
            b.HasIndex(x => new { x.TenantId, x.ConfigKey }).IsUnique();
        });

        modelBuilder.Entity<TenantEvolutionConfig>(b =>
        {
            // Campos del servidor propio: opcionales (cuando la agencia usa el servidor maestro quedan nulos).
            b.Property(x => x.BaseUrl).HasMaxLength(500);
            b.Property(x => x.InstanceName).HasMaxLength(200);
            b.Property(x => x.WebhookUrl).HasMaxLength(500);
            // Una configuracion Evolution por tenant.
            b.HasIndex(x => x.TenantId).IsUnique();
        });

        modelBuilder.Entity<WhatsAppLine>(b =>
        {
            b.Property(x => x.InstanceName).HasMaxLength(200).IsRequired();
            b.Property(x => x.PhoneNumber).HasMaxLength(40);
            b.Property(x => x.CloudPhoneNumberId).HasMaxLength(60);
            b.Property(x => x.CloudBusinessAccountId).HasMaxLength(60);
            b.Property(x => x.CloudAccessTokenEncrypted).HasColumnType(longTextColumnType);
            b.Property(x => x.YCloudApiKeyEncrypted).HasColumnType(longTextColumnType);
            b.Property(x => x.YCloudPhoneNumberId).HasMaxLength(40);
            b.Property(x => x.YCloudWabaId).HasMaxLength(60);
            // Gupshup (ADR-0215): el webhook es POR LINEA (/webhooks/gupshup/{lineId}), no se enruta por numero.
            b.Property(x => x.GupshupMode).HasMaxLength(20);
            b.Property(x => x.GupshupAppId).HasMaxLength(80);
            b.Property(x => x.GupshupAppName).HasMaxLength(120);
            b.Property(x => x.GupshupSourcePhone).HasMaxLength(40);
            b.Property(x => x.GupshupApiKeyEncrypted).HasColumnType(longTextColumnType);
            b.Property(x => x.GupshupWebhookTokenEncrypted).HasColumnType(longTextColumnType);
            b.HasIndex(x => new { x.TenantId, x.InstanceName }).IsUnique();
            b.HasIndex(x => x.AssignedToTenantUserId);
            // El webhook entrante de Meta resuelve la linea por phone_number_id.
            b.HasIndex(x => x.CloudPhoneNumberId);
            // El emisor YCloud tambien enruta el webhook entrante (paridad con Meta Cloud).
            b.HasIndex(x => x.YCloudPhoneNumberId);
        });

        // Consola SQL admin (000077): auditoria append-only, NO tenant-scoped (evento cross-tenant
        // que el Owner/Admin puede ejecutar; el tenant del actor se guarda como dato, no como filtro).
        modelBuilder.Entity<SqlConsoleLog>(b =>
        {
            b.Property(x => x.Query).HasColumnType(longTextColumnType).IsRequired();
            b.Property(x => x.ErrorMessage).HasColumnType(longTextColumnType);
            b.Property(x => x.QueryType).HasMaxLength(20);
            b.Property(x => x.UserName).HasMaxLength(320);
            b.HasIndex(x => x.ExecutedAt);
            b.HasIndex(x => x.TenantId);
        });

        modelBuilder.Entity<PipelineStage>(b =>
        {
            b.Property(x => x.Name).HasMaxLength(150).IsRequired();
            b.HasIndex(x => new { x.TenantId, x.Name }).IsUnique();
            b.HasIndex(x => new { x.TenantId, x.SortOrder });
        });

        modelBuilder.Entity<BusinessUnit>(b =>
        {
            b.Property(x => x.Name).HasMaxLength(120).IsRequired();
            b.Property(x => x.Color).HasMaxLength(20).IsRequired();
            b.HasIndex(x => new { x.TenantId, x.SortOrder });
        });

        modelBuilder.Entity<PipelineFieldDefinition>(b =>
        {
            b.Property(x => x.FieldKey).HasMaxLength(80).IsRequired();
            b.Property(x => x.Label).HasMaxLength(150).IsRequired();
            b.Property(x => x.Options).HasMaxLength(2000);
            b.Property(x => x.Description).HasMaxLength(600);
            b.Property(x => x.RepeatWithFieldKey).HasMaxLength(80);
            b.HasOne(x => x.Stage).WithMany().HasForeignKey(x => x.StageId).OnDelete(DeleteBehavior.Cascade);
            b.HasIndex(x => new { x.TenantId, x.StageId, x.SortOrder });
            b.HasIndex(x => new { x.StageId, x.FieldKey }).IsUnique();
        });

        modelBuilder.Entity<Lead>(b =>
        {
            b.Property(x => x.ContactName).HasMaxLength(200).IsRequired();
            b.Property(x => x.ContactPhone).HasMaxLength(40);
            b.Property(x => x.Destination).HasMaxLength(200);
            b.Property(x => x.Currency).HasMaxLength(10);
            b.Property(x => x.LossReason).HasMaxLength(500);
            b.Property(x => x.EstimatedValue).HasPrecision(14, 2);
            b.Property(x => x.FieldValuesJson).HasColumnType(jsonColumnType);
            b.Property(x => x.ArchiveReason).HasMaxLength(80);
            b.Property(x => x.ArchiveNote).HasMaxLength(1000);
            b.Property(x => x.ArchivedByName).HasMaxLength(200);
            b.HasOne(x => x.Stage).WithMany().HasForeignKey(x => x.StageId).OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(x => new { x.TenantId, x.StageId });
            b.HasIndex(x => x.AssignedToTenantUserId);
            b.HasIndex(x => new { x.TenantId, x.ArchivedAt });
        });

        modelBuilder.Entity<LeadActivity>(b =>
        {
            b.Property(x => x.ActivityType).HasMaxLength(80).IsRequired();
            b.Property(x => x.Description).HasMaxLength(1000);
            b.HasOne(x => x.Lead).WithMany().HasForeignKey(x => x.LeadId).OnDelete(DeleteBehavior.Cascade);
            b.HasIndex(x => new { x.TenantId, x.LeadId });
        });

        modelBuilder.Entity<LeadNote>(b =>
        {
            b.Property(x => x.Content).HasMaxLength(2000).IsRequired();
            b.Property(x => x.Color).HasMaxLength(20).IsRequired();
            b.HasOne(x => x.Lead).WithMany().HasForeignKey(x => x.LeadId).OnDelete(DeleteBehavior.Cascade);
            b.HasIndex(x => new { x.TenantId, x.LeadId });
        });

        modelBuilder.Entity<LeadFile>(b =>
        {
            b.Property(x => x.FileName).HasMaxLength(255).IsRequired();
            b.Property(x => x.Url).HasMaxLength(500).IsRequired();
            b.Property(x => x.ContentType).HasMaxLength(120).IsRequired();
            b.HasOne(x => x.Lead).WithMany().HasForeignKey(x => x.LeadId).OnDelete(DeleteBehavior.Cascade);
            b.HasIndex(x => new { x.TenantId, x.LeadId });
        });

        modelBuilder.Entity<ContactImportBatch>(b =>
        {
            b.Property(x => x.FileName).HasMaxLength(255).IsRequired();
            // El historial de cargas se lista de la mas reciente a la mas vieja, por tenant.
            b.HasIndex(x => new { x.TenantId, x.CreatedAt });
        });

        // Extraccion de datos / web scraping acotado (modulo 000730, ADR-0025).
        modelBuilder.Entity<ScrapeSource>(b =>
        {
            b.Property(x => x.Name).HasMaxLength(200).IsRequired();
            b.Property(x => x.Url).HasMaxLength(1000).IsRequired();
            b.Property(x => x.Selector).HasMaxLength(300);
            b.Property(x => x.LastResultSummary).HasMaxLength(400);
            // El nombre identifica la fuente dentro del tenant (el servicio valida el duplicado
            // con mensaje claro; el indice unico es la defensa en profundidad).
            b.HasIndex(x => new { x.TenantId, x.Name }).IsUnique();
        });

        modelBuilder.Entity<ScrapeRun>(b =>
        {
            b.Property(x => x.ErrorMessage).HasMaxLength(1000);
            // Resultado estructurado de la corrida: jsonb en PG, nvarchar(max) en SQL Server.
            // Siempre JSON valido y recortado a 64 KB (ScrapeContentParser.BuildResultJson).
            b.Property(x => x.ResultJson).HasColumnType(jsonColumnType);
            b.HasOne(x => x.Source).WithMany(x => x.Runs)
                .HasForeignKey(x => x.SourceId).OnDelete(DeleteBehavior.Cascade);
            // El historial se lista por fuente, de la corrida mas reciente a la mas vieja.
            b.HasIndex(x => new { x.TenantId, x.SourceId, x.CreatedAt });
        });

        // Flujos de extraccion por navegador (modulo 000730, capitulo "Extraccion de Datos", Ola 1).
        modelBuilder.Entity<OtpMailboxConfig>(b =>
        {
            b.Property(x => x.Nombre).HasMaxLength(150).IsRequired();
            b.Property(x => x.Proveedor).HasMaxLength(30).IsRequired();
            b.Property(x => x.Host).HasMaxLength(200).IsRequired();
            b.Property(x => x.Usuario).HasMaxLength(200).IsRequired();
            b.Property(x => x.AuthMode).HasMaxLength(20).IsRequired();
            b.Property(x => x.OauthTenantId).HasMaxLength(100);
            b.Property(x => x.OauthClientId).HasMaxLength(100);
            // PasswordCifrada sin maxlength (ciphertext).
            b.HasIndex(x => new { x.TenantId, x.Nombre }).IsUnique();
        });

        modelBuilder.Entity<ScrapeFlow>(b =>
        {
            b.Property(x => x.Name).HasMaxLength(200).IsRequired();
            b.Property(x => x.Codigo).HasMaxLength(40);
            b.Property(x => x.StartUrl).HasMaxLength(1000).IsRequired();
            b.Property(x => x.Description).HasMaxLength(2000);
            b.Property(x => x.LastResultSummary).HasMaxLength(400);
            b.Property(x => x.PageVar).HasMaxLength(120);
            // NO ACTION: borrar el agente o el contenedor NO borra el flujo (queda sin destino/agente,
            // el operador lo re-asigna). SetNull en ambos, que es ruta unica y valida en los dos motores.
            b.HasOne(x => x.Client).WithMany()
                .HasForeignKey(x => x.ClientId).OnDelete(DeleteBehavior.SetNull);
            b.HasOne(x => x.Container).WithMany()
                .HasForeignKey(x => x.ContainerId).OnDelete(DeleteBehavior.SetNull);
            // El nombre identifica el flujo dentro del tenant (el servicio valida el duplicado con
            // mensaje claro; el indice unico es la defensa en profundidad).
            b.HasIndex(x => new { x.TenantId, x.Name }).IsUnique();
        });

        // Busquedas de contactos configuradas (Cargador de contactos 000873): el agente Colmena navega
        // guiado por un agente IA y el resultado aterriza como ProspectoScrapeado. SourceType como texto.
        modelBuilder.Entity<ContactSearchDefinition>(b =>
        {
            b.Property(x => x.Name).HasMaxLength(200).IsRequired();
            b.Property(x => x.SourceType).HasConversion<string>().HasMaxLength(30).IsRequired();
            b.Property(x => x.Query).HasMaxLength(400);
            b.Property(x => x.SubQuery).HasMaxLength(400);
            b.Property(x => x.Country).HasMaxLength(120);
            b.Property(x => x.Region).HasMaxLength(120);
            b.Property(x => x.City).HasMaxLength(120);
            b.Property(x => x.ExtractionPrompt).HasMaxLength(4000).IsRequired();
            b.Property(x => x.ClientId).HasMaxLength(120);
            b.Property(x => x.Schedule).HasConversion<string>().HasMaxLength(20).IsRequired();
            b.Property(x => x.RunTime).HasMaxLength(5);
            // SchedulesJson: lista de programaciones (varios horarios). Texto largo, sin tope.
            b.HasIndex(x => new { x.TenantId, x.Name }).IsUnique();
        });

        // Corridas de busquedas de contactos: bitacora para el TOPE DIARIO por fuente. El indice
        // (TenantId, Source, RunAt) sirve el conteo "corridas de hoy de esta fuente".
        modelBuilder.Entity<ContactSearchRun>(b =>
        {
            b.Property(x => x.Source).HasMaxLength(30).IsRequired();
            b.HasIndex(x => new { x.TenantId, x.Source, x.RunAt });
        });

        modelBuilder.Entity<ScrapeStep>(b =>
        {
            b.Property(x => x.Name).HasMaxLength(200).IsRequired();
            b.Property(x => x.Url).HasMaxLength(1000);
            b.Property(x => x.Selector).HasMaxLength(300);
            b.Property(x => x.Instruction).HasMaxLength(2000);
            b.Property(x => x.AiModel).HasMaxLength(120);
            b.Property(x => x.WarningLabel).HasMaxLength(200);
            b.Property(x => x.OutputVar).HasMaxLength(60);
            b.Property(x => x.LoopOverVar).HasMaxLength(120);
            b.Property(x => x.IngestPath).HasMaxLength(120);
            b.Property(x => x.PageCountVar).HasMaxLength(120);
            b.Property(x => x.RuleInputVar).HasMaxLength(120);
            // RuleId: referencia SUAVE (sin FK) a Rule, como TargetContainerId, para no crear otro camino de cascada.
            // Script / MappingJson / ToolAllowListJson pueden ser largos: sin tope de longitud.
            b.HasOne(x => x.Flow).WithMany(x => x.Steps)
                .HasForeignKey(x => x.FlowId).OnDelete(DeleteBehavior.Cascade);
            // TargetContainerId es referencia SUAVE (sin FK): una FK dura crearia un segundo camino
            // DataContainer -> ScrapeStep (el otro via ScrapeFlow.ContainerId) que SQL Server rechaza
            // (error 1785). Es un override de runtime casi siempre nulo; el runtime valida que la tabla
            // exista y sea del tenant, como ya hace el conector con su tabla destino.
            // Los pasos se leen en orden dentro del flujo.
            b.HasIndex(x => new { x.TenantId, x.FlowId, x.Order });
        });

        modelBuilder.Entity<ScrapeVariable>(b =>
        {
            b.Property(x => x.Name).HasMaxLength(120).IsRequired();
            b.Property(x => x.Prompt).HasMaxLength(200);
            b.HasOne(x => x.Flow).WithMany(x => x.Variables)
                .HasForeignKey(x => x.FlowId).OnDelete(DeleteBehavior.Cascade);
            // Una variable por (flujo, nombre): {{Name}} tiene que ser univoco.
            b.HasIndex(x => new { x.TenantId, x.FlowId, x.Name }).IsUnique();
        });

        modelBuilder.Entity<ScrapeFlowRun>(b =>
        {
            b.Property(x => x.CorrelationId).HasMaxLength(40);
            b.Property(x => x.Detail).HasMaxLength(600);
            b.HasOne(x => x.Flow).WithMany()
                .HasForeignKey(x => x.FlowId).OnDelete(DeleteBehavior.Cascade);
            // El cierre llega por el hub y busca la corrida por su correlationId; indexado para no
            // recorrer la bitacora entera. La lista de la UI lee por flujo, mas recientes primero.
            b.HasIndex(x => new { x.TenantId, x.CorrelationId });
            b.HasIndex(x => new { x.TenantId, x.FlowId, x.FiredAt });
        });

        modelBuilder.Entity<AgentActivityLog>(b =>
        {
            b.Property(x => x.ClientId).HasMaxLength(80).IsRequired();
            b.Property(x => x.ClientName).HasMaxLength(150);
            b.Property(x => x.CorrelationId).HasMaxLength(40).IsRequired();
            b.Property(x => x.Origin).HasMaxLength(300);
            b.Property(x => x.Detail).HasMaxLength(600);
            // La UI del modulo Agentes Colmena lista lo mas reciente primero, filtrando por cliente/tipo.
            b.HasIndex(x => new { x.TenantId, x.StartedAt });
            b.HasIndex(x => new { x.TenantId, x.ClientId, x.StartedAt });
        });

        modelBuilder.Entity<FollowUpTask>(b =>
        {
            b.Property(x => x.Title).HasMaxLength(200).IsRequired();
            b.Property(x => x.Notes).HasMaxLength(1000);
            b.HasOne(x => x.Lead).WithMany().HasForeignKey(x => x.LeadId).OnDelete(DeleteBehavior.Cascade);
            b.HasIndex(x => new { x.TenantId, x.Status });
            b.HasIndex(x => new { x.TenantId, x.DueAt });
        });

        modelBuilder.Entity<Conversation>(b =>
        {
            b.Property(x => x.ContactPhone).HasMaxLength(40).IsRequired();
            b.Property(x => x.RemoteJid).HasMaxLength(120);
            b.Property(x => x.ContactName).HasMaxLength(200);
            // ADR-0276: anuncio de Meta por el que llego el cliente.
            b.Property(x => x.OrigenAnuncioId).HasMaxLength(64);
            b.Property(x => x.OrigenAnuncioTitulo).HasMaxLength(200);
            b.HasIndex(x => new { x.TenantId, x.OrigenAnuncioId });
            // Una conversacion por (tenant, linea, contacto): permite que el mismo numero escriba a
            // dos lineas distintas del tenant como hilos separados (clave de sesion del agente de IA).
            b.HasIndex(x => new { x.TenantId, x.WhatsAppLineId, x.ContactPhone }).IsUnique();
        });

        modelBuilder.Entity<Message>(b =>
        {
            b.Property(x => x.Body).HasMaxLength(4000);
            b.Property(x => x.MessageType).HasMaxLength(40).IsRequired();
            b.Property(x => x.ExternalId).HasMaxLength(200);
            b.Property(x => x.MediaUrl).HasMaxLength(500);
            b.Property(x => x.MediaMimeType).HasMaxLength(120);
            // Nombre original del archivo entrante (documentos WhatsApp traen 'filename'); solo para mostrar/registrar.
            b.Property(x => x.MediaFileName).HasMaxLength(260);
            b.Property(x => x.SentByName).HasMaxLength(200);
            b.Property(x => x.Reaction).HasMaxLength(40);
            b.HasOne(x => x.Conversation).WithMany().HasForeignKey(x => x.ConversationId).OnDelete(DeleteBehavior.Cascade);
            b.HasIndex(x => new { x.TenantId, x.ConversationId });
            // Idempotencia de ingesta: un mensaje externo no se inserta dos veces.
            b.HasIndex(x => new { x.TenantId, x.ExternalId }).IsUnique()
                .HasFilter(isNpgsql ? "external_id IS NOT NULL" : "[external_id] IS NOT NULL");
            // ADR-0125 v2: bandeja de soportes sin tarea = Messages Pending; indexado por (tenant, estado).
            b.HasIndex(x => new { x.TenantId, x.SupportStatus });
        });

        modelBuilder.Entity<TenantBlockedNumber>(b =>
        {
            b.Property(x => x.Phone).HasMaxLength(40).IsRequired();
            b.Property(x => x.Note).HasMaxLength(200);
            b.HasIndex(x => new { x.TenantId, x.Phone }).IsUnique();
        });

        modelBuilder.Entity<MessageTemplate>(b =>
        {
            b.Property(x => x.Category).HasMaxLength(40).IsRequired();
            b.Property(x => x.Name).HasMaxLength(120);
            b.Property(x => x.Body).HasMaxLength(4000);
            b.Property(x => x.MediaUrl).HasMaxLength(500);
            b.Property(x => x.MediaMimeType).HasMaxLength(120);
            b.HasIndex(x => new { x.TenantId, x.Category, x.SortOrder });
        });

        modelBuilder.Entity<QuoteTemplate>(b =>
        {
            b.Property(x => x.Name).HasMaxLength(150).IsRequired();
            b.Property(x => x.HtmlContent).HasColumnType(longTextColumnType);
            b.HasIndex(x => new { x.TenantId, x.IsDefault });
        });

        // Plantillas de correo del motor de acciones por filtro (ADR-0056, paso E-mail).
        modelBuilder.Entity<EmailTemplate>(b =>
        {
            b.Property(x => x.Nombre).HasMaxLength(200).IsRequired();
            b.Property(x => x.Asunto).HasMaxLength(300).IsRequired();
            b.Property(x => x.CuerpoHtml).HasColumnType(longTextColumnType);
            b.Property(x => x.Estilo).HasMaxLength(40);
            b.HasIndex(x => new { x.TenantId, x.Activa });
            // Soft-delete (ADR-0175): nunca DELETE fisico. El filtro global excluye IsDeleted.
            b.Property(x => x.IsDeleted).HasDefaultValue(false);
        });

        // Agente editor de plantillas (ADR-0175): conversacion + mensajes + versiones + bajas de correo.
        modelBuilder.Entity<TemplateAgentConversation>(b =>
        {
            b.Property(x => x.Title).HasMaxLength(200).IsRequired();
            b.Property(x => x.Model).HasMaxLength(100);
            b.HasIndex(x => new { x.TenantId, x.Kind, x.TemplateId });
        });

        modelBuilder.Entity<TemplateAgentMessage>(b =>
        {
            b.Property(x => x.Content).HasColumnType(longTextColumnType);
            b.Property(x => x.AttachmentsJson).HasColumnType(longTextColumnType);
            b.Property(x => x.ToolCallId).HasMaxLength(100);
            b.Property(x => x.ToolName).HasMaxLength(100);
            b.Property(x => x.ToolArgsJson).HasColumnType(longTextColumnType);
            b.Property(x => x.ToolResultJson).HasColumnType(longTextColumnType);
            b.HasOne(x => x.Conversation).WithMany(x => x.Messages)
                .HasForeignKey(x => x.ConversationId).OnDelete(DeleteBehavior.Cascade);
            b.HasIndex(x => new { x.ConversationId, x.Sequence });
        });

        modelBuilder.Entity<TemplateSnapshot>(b =>
        {
            b.Property(x => x.Label).HasMaxLength(200).IsRequired();
            b.Property(x => x.PayloadJson).HasColumnType(longTextColumnType).IsRequired();
            b.HasIndex(x => new { x.TenantId, x.Kind, x.TemplateId, x.CreatedAt });
        });

        modelBuilder.Entity<EmailUnsubscribe>(b =>
        {
            b.Property(x => x.Email).HasMaxLength(320).IsRequired();
            b.Property(x => x.Origen).HasMaxLength(40).IsRequired();
            b.Property(x => x.Motivo).HasMaxLength(500);
            b.HasIndex(x => new { x.TenantId, x.Email }).IsUnique();
        });

        modelBuilder.Entity<TemplateAsset>(b =>
        {
            b.Property(x => x.FileName).HasMaxLength(255).IsRequired();
            b.Property(x => x.Url).HasMaxLength(500).IsRequired();
            b.Property(x => x.MimeType).HasMaxLength(120);
            b.Property(x => x.Alt).HasMaxLength(200);
            b.HasIndex(x => new { x.TenantId, x.CreatedAt });
            // Soft-delete (ADR-0177): el binario se sigue sirviendo para los correos ya enviados.
            b.Property(x => x.IsDeleted).HasDefaultValue(false);
        });

        // Marca de correo del tenant (ADR-0177): una fila por tenant.
        modelBuilder.Entity<EmailBrand>(b =>
        {
            b.Property(x => x.LogoUrl).HasMaxLength(500);
            b.Property(x => x.ColorPrimario).HasMaxLength(9);
            b.Property(x => x.ColorAcento).HasMaxLength(9);
            b.Property(x => x.EstiloPorDefecto).HasMaxLength(40);
            b.Property(x => x.SitioWeb).HasMaxLength(300);
            b.Property(x => x.PieTexto).HasMaxLength(1000);
            b.HasIndex(x => x.TenantId).IsUnique();
        });

        modelBuilder.Entity<AiAgent>(b =>
        {
            b.Property(x => x.Name).HasMaxLength(150).IsRequired();
            b.Property(x => x.Role).HasMaxLength(100);
            b.Property(x => x.Model).HasMaxLength(100);
            b.Property(x => x.SystemPrompt).HasColumnType(longTextColumnType);
            b.Property(x => x.MediaReaderPrompt).HasColumnType(longTextColumnType);
            b.Property(x => x.DisabledToolsJson).HasColumnType(jsonColumnType);
            b.Property(x => x.AllowedBoardIdsJson).HasColumnType(jsonColumnType);
            b.Property(x => x.PromptHistoryJson).HasColumnType(longTextColumnType);
            b.Property(x => x.CierreJson).HasColumnType(jsonColumnType);
            b.Property(x => x.ReactivacionJson).HasColumnType(jsonColumnType);
            b.Property(x => x.AssigneeUserIdsJson).HasColumnType(jsonColumnType);
            // Concepto por defecto de las tareas del agente (FK logica a actividad_subcategorias; SET NULL al
            // borrar el concepto, nunca cascade). Nullable -> retrocompatible.
            b.HasOne<ActividadSubcategoria>()
                .WithMany()
                .HasForeignKey(x => x.DefaultSubcategoriaId)
                .OnDelete(DeleteBehavior.SetNull);
            b.HasIndex(x => new { x.TenantId, x.SortOrder });
        });

        modelBuilder.Entity<AiAgentResource>(b =>
        {
            b.Property(x => x.Name).HasMaxLength(150).IsRequired();
            b.Property(x => x.Detail).HasColumnType(longTextColumnType);
            b.Property(x => x.FileUrl).HasMaxLength(500);
            b.Property(x => x.FileName).HasMaxLength(255);
            b.HasOne(x => x.Agent).WithMany().HasForeignKey(x => x.AgentId).OnDelete(DeleteBehavior.Cascade);
            b.HasIndex(x => new { x.TenantId, x.AgentId, x.SortOrder });
        });

        modelBuilder.Entity<AiAgentPrompt>(b =>
        {
            b.Property(x => x.Name).HasMaxLength(150).IsRequired();
            b.Property(x => x.Rule).HasMaxLength(500);
            b.Property(x => x.Body).HasColumnType(longTextColumnType);
            b.HasOne(x => x.Agent).WithMany().HasForeignKey(x => x.AgentId).OnDelete(DeleteBehavior.Cascade);
            b.HasIndex(x => new { x.TenantId, x.AgentId, x.SortOrder });
        });

        modelBuilder.Entity<AiAgentCacheField>(b =>
        {
            b.Property(x => x.FieldKey).HasMaxLength(80).IsRequired();
            b.Property(x => x.Label).HasMaxLength(150).IsRequired();
            b.Property(x => x.Description).HasMaxLength(600);
            // Default true: por defecto el motor puede actualizar el dato si lo necesita.
            b.Property(x => x.IsUpdatable).HasDefaultValue(true);
            b.HasOne(x => x.Agent).WithMany().HasForeignKey(x => x.AgentId).OnDelete(DeleteBehavior.Cascade);
            b.HasIndex(x => new { x.TenantId, x.AgentId, x.SortOrder });
            // FieldKey unica por agente: el motor identifica el dato por esta clave.
            b.HasIndex(x => new { x.AgentId, x.FieldKey }).IsUnique();
        });

        modelBuilder.Entity<AiAgentCacheValue>(b =>
        {
            b.Property(x => x.FieldKey).HasMaxLength(80).IsRequired();
            b.Property(x => x.Value).HasMaxLength(2000);
            b.Property(x => x.Source).HasMaxLength(40);
            b.HasOne(x => x.Agent).WithMany().HasForeignKey(x => x.AgentId).OnDelete(DeleteBehavior.Cascade);
            b.HasIndex(x => new { x.TenantId, x.AgentId, x.SessionId });
            // Un valor por (sesion, campo): si llega otro dato, se actualiza el registro.
            b.HasIndex(x => new { x.AgentId, x.SessionId, x.FieldKey }).IsUnique();
        });

        modelBuilder.Entity<AiAgentLineBinding>(b =>
        {
            b.HasOne(x => x.Agent).WithMany().HasForeignKey(x => x.AgentId).OnDelete(DeleteBehavior.Cascade);
            b.HasOne(x => x.WhatsAppLine).WithMany().HasForeignKey(x => x.WhatsAppLineId).OnDelete(DeleteBehavior.Cascade);
            // Una linea es atendida por a lo sumo un agente.
            b.HasIndex(x => new { x.TenantId, x.WhatsAppLineId }).IsUnique();
            b.HasIndex(x => new { x.TenantId, x.AgentId });
        });

        modelBuilder.Entity<AiAgentRunLog>(b =>
        {
            b.Property(x => x.Title).HasMaxLength(300).IsRequired();
            b.Property(x => x.Content).HasColumnType(longTextColumnType);
            b.Property(x => x.Response).HasColumnType(longTextColumnType);
            b.HasIndex(x => new { x.TenantId, x.ConversationId, x.OccurredAt });
            // Ola 4 (ADR-0190, opcion A): la bitacora cuelga de una conversacion de WhatsApp O de una llamada de
            // voz, nunca de ambas. Indice para el riel de voz y candado "exactamente uno de los dos" (portable PG +
            // SQL Server: sin comparar predicados IS NULL como booleanos, que SQL Server no admite).
            b.HasIndex(x => new { x.TenantId, x.VoiceCallId, x.OccurredAt });
            b.ToTable(t => t.HasCheckConstraint(
                "ck_ai_agent_run_log_conv_xor_voice",
                "(conversation_id IS NOT NULL AND voice_call_id IS NULL) OR (conversation_id IS NULL AND voice_call_id IS NOT NULL)"));
        });

        modelBuilder.Entity<AiUsageLog>(b =>
        {
            b.Property(x => x.Model).HasMaxLength(120);
            b.Property(x => x.Source).HasMaxLength(40);
            b.Property(x => x.EstimatedCostUsd).HasPrecision(12, 6);
            b.HasIndex(x => new { x.TenantId, x.AgentId });
            b.HasIndex(x => new { x.TenantId, x.CreatedAt });
        });

        modelBuilder.Entity<AutomationRule>(b =>
        {
            b.Property(x => x.Name).HasMaxLength(150).IsRequired();
            b.Property(x => x.FollowUpTitle).HasMaxLength(200);
            b.Property(x => x.TimeWindowStart).HasMaxLength(5);
            b.Property(x => x.TimeWindowEnd).HasMaxLength(5);
            b.Property(x => x.TemplateCategory).HasMaxLength(40);
            b.Property(x => x.ShiftName).HasMaxLength(60);
            b.HasIndex(x => new { x.TenantId, x.SortOrder });
        });

        // ---- Modulo Tableros (Kanban) ----

        modelBuilder.Entity<TaskBoard>(b =>
        {
            b.Property(x => x.Name).HasMaxLength(150).IsRequired();
            b.Property(x => x.Description).HasMaxLength(2000);
            b.Property(x => x.Color).HasMaxLength(20);
            // Ola 2 ADR-0065: config de la vista Lista (columnas/orden/color/titulos) por tablero.
            b.Property(x => x.ListViewConfigJson).HasColumnType(jsonColumnType);
            // Restriccion de visibilidad por usuario (arreglo de TenantUserId). Null/vacio = todos.
            b.Property(x => x.AllowedUserIdsJson).HasColumnType(jsonColumnType);
            // Alcance por usuario: quienes ven TODAS las tareas (arreglo de TenantUserId). Null/vacio = todos ven todo.
            b.Property(x => x.SeeAllUserIdsJson).HasColumnType(jsonColumnType);
            // ADR-0020: codigo legible de los tableros de actividades (PRY-0042); los CRM
            // heredados no tienen (null). Unico por tenant cuando existe (indice filtrado).
            b.Property(x => x.Code).HasMaxLength(20);
            b.HasIndex(x => new { x.TenantId, x.Code }).IsUnique()
                .HasFilter(isNpgsql ? "code IS NOT NULL" : "[code] IS NOT NULL");
            b.HasIndex(x => new { x.TenantId, x.SortOrder });
            b.HasIndex(x => new { x.TenantId, x.Kind, x.IsArchived });
        });

        modelBuilder.Entity<TaskBoardColumn>(b =>
        {
            b.Property(x => x.Name).HasMaxLength(120).IsRequired();
            b.Property(x => x.Color).HasMaxLength(20);
            b.HasOne(x => x.Board).WithMany().HasForeignKey(x => x.BoardId).OnDelete(DeleteBehavior.Cascade);
            b.HasIndex(x => new { x.TenantId, x.BoardId, x.SortOrder });
        });

        modelBuilder.Entity<TaskCard>(b =>
        {
            b.Property(x => x.Title).HasMaxLength(200).IsRequired();
            b.Property(x => x.Description).HasColumnType(longTextColumnType);
            b.HasOne(x => x.Board).WithMany().HasForeignKey(x => x.BoardId).OnDelete(DeleteBehavior.Cascade);
            b.HasOne(x => x.Column).WithMany().HasForeignKey(x => x.ColumnId).OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(x => new { x.TenantId, x.BoardId, x.ColumnId, x.SortOrder });
            b.HasIndex(x => new { x.TenantId, x.IsArchived });
        });

        modelBuilder.Entity<TaskCardAssignment>(b =>
        {
            b.HasOne(x => x.TaskCard).WithMany().HasForeignKey(x => x.TaskCardId).OnDelete(DeleteBehavior.Cascade);
            b.HasOne(x => x.TenantUser).WithMany().HasForeignKey(x => x.TenantUserId).OnDelete(DeleteBehavior.Cascade);
            // Un usuario no se asigna dos veces a la misma tarjeta.
            b.HasIndex(x => new { x.TaskCardId, x.TenantUserId }).IsUnique();
        });

        modelBuilder.Entity<TaskCardTag>(b =>
        {
            b.Property(x => x.Name).HasMaxLength(80).IsRequired();
            b.Property(x => x.Color).HasMaxLength(20);
            b.HasOne(x => x.Board).WithMany().HasForeignKey(x => x.BoardId).OnDelete(DeleteBehavior.Cascade);
            // El nombre de etiqueta es unico por tablero.
            b.HasIndex(x => new { x.BoardId, x.Name }).IsUnique();
        });

        modelBuilder.Entity<TaskCardTagAssignment>(b =>
        {
            b.HasOne(x => x.TaskCard).WithMany().HasForeignKey(x => x.TaskCardId).OnDelete(DeleteBehavior.Cascade);
            // SQL Server no admite dos rutas de cascada hacia esta tabla (error 1785:
            // board->cards->tag_assignments y board->tags->tag_assignments). En ese motor la FK
            // hacia la etiqueta queda NO ACTION en BD (ClientCascade) y la limpieza explicita la
            // hacen TaskBoardService.DeleteBoardTagAsync/DeleteBoardAsync (neutra entre motores).
            b.HasOne(x => x.Tag).WithMany().HasForeignKey(x => x.TagId)
                .OnDelete(isNpgsql ? DeleteBehavior.Cascade : DeleteBehavior.ClientCascade);
            b.HasIndex(x => new { x.TaskCardId, x.TagId }).IsUnique();
        });

        modelBuilder.Entity<TaskCardChecklistItem>(b =>
        {
            b.Property(x => x.Text).HasMaxLength(500).IsRequired();
            b.HasOne(x => x.TaskCard).WithMany().HasForeignKey(x => x.TaskCardId).OnDelete(DeleteBehavior.Cascade);
            b.HasIndex(x => new { x.TaskCardId, x.SortOrder });
        });

        modelBuilder.Entity<TaskCardActivity>(b =>
        {
            b.Property(x => x.ActorName).HasMaxLength(200).IsRequired();
            b.Property(x => x.Text).HasColumnType(longTextColumnType).IsRequired();
            b.HasOne(x => x.TaskCard).WithMany().HasForeignKey(x => x.TaskCardId).OnDelete(DeleteBehavior.Cascade);
            b.HasIndex(x => new { x.TaskCardId, x.CreatedAt });
        });

        modelBuilder.Entity<TaskCardAttachment>(b =>
        {
            b.Property(x => x.FileName).HasMaxLength(255).IsRequired();
            b.Property(x => x.Url).HasMaxLength(500).IsRequired();
            b.Property(x => x.MimeType).HasMaxLength(120);
            b.Property(x => x.UploadedByName).HasMaxLength(200);
            b.HasOne(x => x.TaskCard).WithMany().HasForeignKey(x => x.TaskCardId).OnDelete(DeleteBehavior.Cascade);
            b.HasIndex(x => new { x.TaskCardId, x.CreatedAt });
        });

        // ---- Nucleo de tareas/proyectos (FASE 3, ADR-0013) ----

        modelBuilder.Entity<ActivityType>(b =>
        {
            b.Property(x => x.Category).HasMaxLength(100).IsRequired();
            b.Property(x => x.Name).HasMaxLength(150).IsRequired();
            b.Property(x => x.Description).HasMaxLength(600);
            b.HasIndex(x => new { x.TenantId, x.Category, x.Name }).IsUnique();
            // FASE 4 (ADR-0014): FK real hacia la definicion de flujo, NO ACTION (borrar o
            // archivar definiciones nunca toca el catalogo de tipos).
            b.HasOne(x => x.WorkflowDefinition).WithMany()
                .HasForeignKey(x => x.WorkflowDefinitionId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Project>(b =>
        {
            b.Property(x => x.Code).HasMaxLength(30).IsRequired();
            b.Property(x => x.Name).HasMaxLength(150).IsRequired();
            b.Property(x => x.Description).HasMaxLength(2000);
            // Concurrencia optimista portable (ADR-0013): Version es ConcurrencyToken en
            // ambos motores; la incrementa el AuditableTenantInterceptor en cada UPDATE.
            b.Property(x => x.Version).IsConcurrencyToken();
            b.HasOne(x => x.OwnerTenantUser).WithMany().HasForeignKey(x => x.OwnerTenantUserId).OnDelete(DeleteBehavior.Restrict);
            // Tipo de proyecto (catalogo 000690): NO ACTION, archivar el tipo no toca el proyecto.
            b.HasOne(x => x.ProjectType).WithMany().HasForeignKey(x => x.ProjectTypeId).OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(x => new { x.TenantId, x.Code }).IsUnique();
            b.HasIndex(x => new { x.TenantId, x.IsArchived });
        });

        modelBuilder.Entity<ProjectMember>(b =>
        {
            b.HasOne(x => x.Project).WithMany().HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.Cascade);
            // La FK del owner del proyecto es Restrict, asi que esta cascada no crea doble
            // ruta tenant_users->project_members en SQL Server.
            b.HasOne(x => x.TenantUser).WithMany().HasForeignKey(x => x.TenantUserId).OnDelete(DeleteBehavior.Cascade);
            b.HasIndex(x => new { x.ProjectId, x.TenantUserId }).IsUnique();
            b.HasIndex(x => new { x.TenantId, x.TenantUserId });
        });

        // Proyectos P1: hitos del proyecto (legacy PROYECTOS_HITO). Cascada al borrar el proyecto.
        modelBuilder.Entity<ProjectMilestone>(b =>
        {
            b.Property(x => x.Name).HasMaxLength(200).IsRequired();
            b.Property(x => x.Description).HasColumnType(longTextColumnType);
            b.HasOne(x => x.Project).WithMany().HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.Cascade);
            b.HasIndex(x => new { x.ProjectId, x.SortOrder });
        });

        // Proyectos P2: presupuesto/costos (legacy PROYECTOS_PRESUPUESTO + PROYECTOS_COS). Una sola ruta
        // de cascada (Project->BudgetItem), valida en ambos motores.
        modelBuilder.Entity<ProjectBudgetItem>(b =>
        {
            b.Property(x => x.Name).HasMaxLength(200).IsRequired();
            b.Property(x => x.Category).HasMaxLength(120);
            b.Property(x => x.Notes).HasMaxLength(1000);
            b.Property(x => x.PlannedAmount).HasColumnType(isNpgsql ? "numeric(18,2)" : "decimal(18,2)");
            b.Property(x => x.ActualAmount).HasColumnType(isNpgsql ? "numeric(18,2)" : "decimal(18,2)");
            b.HasOne(x => x.Project).WithMany().HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.Cascade);
            b.HasIndex(x => new { x.ProjectId, x.SortOrder });
        });

        // Proyectos P2: analisis DOFA/SWOT (legacy PROYECTOS_DOFA).
        modelBuilder.Entity<ProjectDofa>(b =>
        {
            b.Property(x => x.Text).HasMaxLength(1000).IsRequired();
            b.HasOne(x => x.Project).WithMany().HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.Cascade);
            b.HasIndex(x => new { x.ProjectId, x.Quadrant, x.SortOrder });
        });

        modelBuilder.Entity<TaskItem>(b =>
        {
            b.Property(x => x.Number).HasMaxLength(20).IsRequired();
            b.Property(x => x.Title).HasMaxLength(200).IsRequired();
            b.Property(x => x.Description).HasColumnType(longTextColumnType);
            b.Property(x => x.RequesterName).HasMaxLength(200);
            b.Property(x => x.RequesterEmail).HasMaxLength(256);
            b.Property(x => x.RequesterPhone).HasMaxLength(200);
            b.Property(x => x.RequesterDocument).HasMaxLength(60);
            b.Property(x => x.CcEmails).HasColumnType(jsonColumnType);
            // Campos personalizados del tablero (ADR-0065): documento JSON { fieldKey: valor }.
            // jsonb en PG / nvarchar(max) en SQL Server (DAL dual), como CcEmails.
            b.Property(x => x.CustomFieldsJson).HasColumnType(jsonColumnType);
            b.Property(x => x.Color).HasMaxLength(20);
            // Concurrencia optimista portable (ADR-0013), igual que Project.
            b.Property(x => x.Version).IsConcurrencyToken();
            b.HasOne(x => x.ActivityType).WithMany().HasForeignKey(x => x.ActivityTypeId).OnDelete(DeleteBehavior.Restrict);
            // Ola 1 (puente Concepto->Tarea): clasificacion por concepto (subcategoria) y
            // Empresa/Area (entidad). Ambas nullable, FK Restrict (NO ACTION en ambos motores).
            b.HasOne(x => x.Subcategoria).WithMany()
                .HasForeignKey(x => x.SubcategoriaId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne(x => x.Entidad).WithMany()
                .HasForeignKey(x => x.EntidadId).OnDelete(DeleteBehavior.Restrict);
            // Ola 3 (plantillas de documento): tercero (cliente del Directorio) elegido en el wizard,
            // para tokens {tercero.*}/{directorio.*}. Nullable, FK Restrict (NO ACTION en ambos motores).
            b.HasOne(x => x.Tercero).WithMany()
                .HasForeignKey(x => x.TerceroId).OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(x => new { x.TenantId, x.SubcategoriaId });
            b.HasIndex(x => new { x.TenantId, x.EntidadId });
            b.HasIndex(x => new { x.TenantId, x.TerceroId });
            b.HasOne(x => x.Project).WithMany().HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.Restrict);
            // Proyectos P3: enlace opcional a un hito del proyecto. Restrict (NO ACTION en ambos motores).
            b.HasOne(x => x.Milestone).WithMany()
                .HasForeignKey(x => x.MilestoneId).OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(x => new { x.TenantId, x.MilestoneId });
            b.HasOne(x => x.AssigneeTenantUser).WithMany().HasForeignKey(x => x.AssigneeTenantUserId).OnDelete(DeleteBehavior.Restrict);
            // FASE 4 (ADR-0014): la instancia de flujo que gobierna la tarea; sin cascada
            // (referencia circular controlada con workflow_instances.task_item_id).
            b.HasOne(x => x.WorkflowInstance).WithMany()
                .HasForeignKey(x => x.WorkflowInstanceId).OnDelete(DeleteBehavior.Restrict);
            // ADR-0020: la tarea como tarjeta de un tablero de actividades. FKs SIN cascada
            // (Restrict = NO ACTION en ambos motores): borrar tablero/columna exige desacoplar
            // o mover las tarjetas antes (ActivityBoardService lo hace explicito).
            b.HasOne(x => x.Board).WithMany()
                .HasForeignKey(x => x.BoardId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne(x => x.Column).WithMany()
                .HasForeignKey(x => x.ColumnId).OnDelete(DeleteBehavior.Restrict);
            // Subtareas (tareas hijas): auto-relacion SIN cascada (Restrict) para no crear rutas
            // de cascada multiples en SQL Server.
            b.HasOne(x => x.Parent).WithMany()
                .HasForeignKey(x => x.ParentId).OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(x => new { x.TenantId, x.ParentId });
            // Tarea origen que genero esta (regla/flujo). Sin cascada (Restrict); indice para seguir la cadena.
            b.HasOne(x => x.SourceTask).WithMany()
                .HasForeignKey(x => x.SourceTaskId).OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(x => new { x.TenantId, x.SourceTaskId });
            // Consecutivo legible unico por tenant (emitido por TenantSequence).
            b.HasIndex(x => new { x.TenantId, x.Number }).IsUnique();
            b.HasIndex(x => new { x.TenantId, x.Status, x.DueDate });
            b.HasIndex(x => new { x.TenantId, x.ProjectId });
            b.HasIndex(x => new { x.TenantId, x.AssigneeTenantUserId, x.Status });
            b.HasIndex(x => new { x.TenantId, x.BoardId, x.ColumnId, x.BoardSortOrder });
            // ADR-0101 rev.2: enlace a la conversacion que origino la tarea (llave de idempotencia del cierre).
            // Indice para la busqueda de dedup por conversacion + ventana corta. Columna escalar (sin FK).
            b.HasIndex(x => new { x.TenantId, x.ConversationId });
        });

        modelBuilder.Entity<TaskItemChecklistItem>(b =>
        {
            b.Property(x => x.Text).HasMaxLength(500).IsRequired();
            b.HasOne(x => x.TaskItem).WithMany()
                .HasForeignKey(x => x.TaskItemId).OnDelete(DeleteBehavior.Cascade);
            // CompletedByTenantUserId es informativo (sin FK dura): la traza de quien completo
            // no debe bloquear el borrado del usuario del tenant.
            b.HasIndex(x => new { x.TaskItemId, x.SortOrder });
        });

        modelBuilder.Entity<TaskItemAssignment>(b =>
        {
            b.HasOne(x => x.TaskItem).WithMany()
                .HasForeignKey(x => x.TaskItemId).OnDelete(DeleteBehavior.Cascade);
            // Ambas FKs pueden ser Cascade en los dos motores: tenant_users NO cascadea hacia
            // task_items (la FK del encargado es Restrict), asi que no hay doble ruta en
            // SQL Server (mismo razonamiento que TaskItemTagAssignment).
            b.HasOne(x => x.TenantUser).WithMany()
                .HasForeignKey(x => x.TenantUserId).OnDelete(DeleteBehavior.Cascade);
            // Un usuario no se asigna dos veces a la misma tarea.
            b.HasIndex(x => new { x.TaskItemId, x.TenantUserId }).IsUnique();
            b.HasIndex(x => new { x.TenantId, x.TenantUserId });
        });

        // Campos personalizados de la tarea POR tablero (ADR-0065). Calcado de ItemFieldDefinition,
        // agrupando por TaskBoard en vez de por ItemType. FK al tablero NO ACTION (Restrict): borrar
        // el tablero exige quitar sus campos antes. FieldKey unico por (tenant, tablero).
        modelBuilder.Entity<TaskFieldDefinition>(b =>
        {
            b.Property(x => x.FieldKey).HasMaxLength(80).IsRequired();
            b.Property(x => x.Label).HasMaxLength(150).IsRequired();
            b.Property(x => x.Options).HasMaxLength(2000);
            b.Property(x => x.Description).HasMaxLength(600);
            b.Property(x => x.Formula).HasMaxLength(1000);
            b.Property(x => x.RepeatWithFieldKey).HasMaxLength(80);
            b.HasOne(x => x.Board).WithMany()
                .HasForeignKey(x => x.BoardId).OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(x => new { x.TenantId, x.BoardId, x.SortOrder });
            b.HasIndex(x => new { x.TenantId, x.BoardId, x.FieldKey }).IsUnique();
        });

        modelBuilder.Entity<TaskItemTag>(b =>
        {
            b.Property(x => x.Name).HasMaxLength(80).IsRequired();
            b.Property(x => x.Color).HasMaxLength(20);
            // Catalogo por TENANT (no por tablero): nombre unico por tenant.
            b.HasIndex(x => new { x.TenantId, x.Name }).IsUnique();
        });

        modelBuilder.Entity<TaskItemTagAssignment>(b =>
        {
            b.HasOne(x => x.TaskItem).WithMany().HasForeignKey(x => x.TaskItemId).OnDelete(DeleteBehavior.Cascade);
            // A diferencia de TaskCardTagAssignment, aqui no hay doble ruta de cascada en
            // SQL Server (tags y task_items no comparten un ancestro con cascade), por lo
            // que ambas FKs pueden ser Cascade en los dos motores.
            b.HasOne(x => x.Tag).WithMany().HasForeignKey(x => x.TagId).OnDelete(DeleteBehavior.Cascade);
            b.HasIndex(x => new { x.TaskItemId, x.TagId }).IsUnique();
        });

        modelBuilder.Entity<TaskBoardColumnTag>(b =>
        {
            // Dos cascadas de ORIGENES distintos (columna y etiqueta) hacia esta tabla: no forman
            // rutas multiples desde un mismo origen, asi que ambas son Cascade en los dos motores
            // (misma situacion que TaskItemTagAssignment). Borrar la columna o la etiqueta retira
            // la relacion; ni la columna ni el catalogo de etiquetas dependen de esta tabla.
            b.HasOne(x => x.Column).WithMany().HasForeignKey(x => x.ColumnId).OnDelete(DeleteBehavior.Cascade);
            b.HasOne(x => x.Tag).WithMany().HasForeignKey(x => x.TagId).OnDelete(DeleteBehavior.Cascade);
            b.HasIndex(x => new { x.ColumnId, x.TagId }).IsUnique();
            b.HasIndex(x => new { x.TenantId, x.ColumnId });
        });

        modelBuilder.Entity<TaskWorkLog>(b =>
        {
            b.Property(x => x.Note).HasMaxLength(500);
            b.HasOne(x => x.TaskItem).WithMany().HasForeignKey(x => x.TaskItemId).OnDelete(DeleteBehavior.Cascade);
            b.HasOne(x => x.TenantUser).WithMany().HasForeignKey(x => x.TenantUserId).OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(x => new { x.TaskItemId, x.LoggedAt });
        });

        modelBuilder.Entity<TaskItemActivity>(b =>
        {
            b.Property(x => x.ActorName).HasMaxLength(200).IsRequired();
            b.Property(x => x.Text).HasColumnType(longTextColumnType).IsRequired();
            b.HasOne(x => x.TaskItem).WithMany().HasForeignKey(x => x.TaskItemId).OnDelete(DeleteBehavior.Cascade);
            b.HasIndex(x => new { x.TaskItemId, x.CreatedAt });
        });

        // Ola 7 (endurecimiento): bandeja de notificaciones in-app por usuario (entrega real).
        modelBuilder.Entity<Notification>(b =>
        {
            b.Property(x => x.Title).HasMaxLength(200).IsRequired();
            b.Property(x => x.Body).HasColumnType(longTextColumnType).IsRequired();
            b.Property(x => x.LinkRoute).HasMaxLength(300);
            b.Property(x => x.ActorName).HasMaxLength(200);
            b.HasOne(x => x.RecipientTenantUser).WithMany()
                .HasForeignKey(x => x.RecipientTenantUserId).OnDelete(DeleteBehavior.Cascade);
            // Consulta caliente: no leidas del usuario, mas recientes primero.
            b.HasIndex(x => new { x.RecipientTenantUserId, x.IsRead, x.CreatedAt });
        });

        modelBuilder.Entity<TaskItemAttachment>(b =>
        {
            b.Property(x => x.FileName).HasMaxLength(255).IsRequired();
            b.Property(x => x.Url).HasMaxLength(500).IsRequired();
            b.Property(x => x.MimeType).HasMaxLength(120);
            b.Property(x => x.UploadedByName).HasMaxLength(200);
            b.HasOne(x => x.TaskItem).WithMany().HasForeignKey(x => x.TaskItemId).OnDelete(DeleteBehavior.Cascade);
            b.HasIndex(x => new { x.TaskItemId, x.CreatedAt });
        });

        modelBuilder.Entity<TenantSequence>(b =>
        {
            b.Property(x => x.Code).HasMaxLength(10).IsRequired();
            // Un consecutivo por (tenant, codigo). SequenceService lo incrementa con
            // UPDATE condicional atomico (CAS con retry), sin SQL crudo (ADR-0013).
            b.HasIndex(x => new { x.TenantId, x.Code }).IsUnique();
        });

        // ---- Motor de flujos BPMN (FASE 4, ADR-0014) ----

        modelBuilder.Entity<WorkflowDefinition>(b =>
        {
            b.Property(x => x.ProcessCode).HasMaxLength(25).IsRequired();
            b.Property(x => x.Name).HasMaxLength(150).IsRequired();
            b.Property(x => x.Description).HasMaxLength(600);
            // El XML BPMN original, sin modificar (round-trip con bpmn.io).
            b.Property(x => x.BpmnXml).HasColumnType(longTextColumnType).IsRequired();
            b.Property(x => x.Version).HasDefaultValue(1);
            // Editor de flujos del prototipo (ADR-0022): categoria del indice y pausa.
            b.Property(x => x.Category).HasMaxLength(100);
            b.Property(x => x.IsPaused).HasDefaultValue(false);
            // Versionado inmutable: una fila por version del proceso.
            b.HasIndex(x => new { x.TenantId, x.ProcessCode, x.Version }).IsUnique();
            b.HasIndex(x => new { x.TenantId, x.IsPublished });
        });

        modelBuilder.Entity<WorkflowNode>(b =>
        {
            b.Property(x => x.BpmnElementId).HasMaxLength(100).IsRequired();
            b.Property(x => x.Name).HasMaxLength(300);
            b.HasOne(x => x.Definition).WithMany()
                .HasForeignKey(x => x.DefinitionId).OnDelete(DeleteBehavior.Cascade);
            // Self-FK del reinicio (ID_REINICIO legacy): NO ACTION siempre (nunca cascada).
            b.HasOne(x => x.RestartNode).WithMany()
                .HasForeignKey(x => x.RestartNodeId).OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(x => new { x.DefinitionId, x.BpmnElementId }).IsUnique();
            // Layout del canvas (ADR-0022): coordenadas del bpmndi, con default 0
            // para filas preexistentes (el seeder les aplica auto-layout).
            b.Property(x => x.X).HasDefaultValue(0);
            b.Property(x => x.Y).HasDefaultValue(0);
            // Apariencia del nodo en el graficador (color de paleta + nota post-it). Aditivas, nullable.
            b.Property(x => x.Color).HasMaxLength(20);
            b.Property(x => x.Note).HasMaxLength(1000);
            // Reglas de notificacion del nodo (ADR-0100): jsonb.
            b.Property(x => x.NotifyJson).HasColumnType(jsonColumnType);
            // Plazo (SLA) del paso (Fase 1 - plazos de flujo): jsonb {days,hours,minutes,dayMode}.
            b.Property(x => x.SlaJson).HasColumnType(jsonColumnType);
            // Tiempo para arrancar (Plazos v2 - ADR-0119): jsonb, mismo shape que SlaJson.
            b.Property(x => x.StartDelayJson).HasColumnType(jsonColumnType);
            // Cadencia de seguimiento por plazos (lista de esperas entre recordatorios del agente): jsonb array.
            b.Property(x => x.AgentFollowUpJson).HasColumnType(jsonColumnType);
            // Traspaso por salida de compuerta (mapa BpmnElementId destino -> nota para SARA): jsonb objeto.
            b.Property(x => x.AgentRouteHandoffJson).HasColumnType(jsonColumnType);
            // Origen del asignado (ADR-0056): campo de formulario para el modo FormField.
            b.Property(x => x.AssigneeFormFieldCode).HasMaxLength(100);
            // Concepto de cierre que el flujo estampa al llegar a una columna de cierre (ADR-0123).
            b.Property(x => x.CloseReason).HasMaxLength(200);
        });

        // Dias no operativos del tenant (Fase 1 - plazos de flujo): festivos/no operativos que el modo habil
        // salta. Filtro por tenant global (ITenantScoped). Unico por (TenantId, Date).
        modelBuilder.Entity<TenantOperatingDay>(b =>
        {
            b.Property(x => x.Reason).HasMaxLength(200);
            b.HasIndex(x => new { x.TenantId, x.Date }).IsUnique();
        });

        modelBuilder.Entity<WorkflowEdge>(b =>
        {
            b.Property(x => x.BpmnElementId).HasMaxLength(100);
            b.Property(x => x.Name).HasMaxLength(300);
            b.Property(x => x.ConditionExpression).HasMaxLength(400);
            b.HasOne(x => x.Definition).WithMany()
                .HasForeignKey(x => x.DefinitionId).OnDelete(DeleteBehavior.Cascade);
            // SQL Server no admite dos rutas de cascada hacia esta tabla (error 1785:
            // definition->edges y definition->nodes->edges). Igual que TaskCardTagAssignment,
            // en ese motor las FKs hacia los nodos quedan NO ACTION en BD (ClientCascade);
            // los nodos y aristas de una definicion viven y mueren juntos via la FK de la
            // definicion, asi que no queda basura.
            b.HasOne(x => x.SourceNode).WithMany().HasForeignKey(x => x.SourceNodeId)
                .OnDelete(isNpgsql ? DeleteBehavior.Cascade : DeleteBehavior.ClientCascade);
            b.HasOne(x => x.TargetNode).WithMany().HasForeignKey(x => x.TargetNodeId)
                .OnDelete(isNpgsql ? DeleteBehavior.Cascade : DeleteBehavior.ClientCascade);
            b.HasIndex(x => new { x.DefinitionId, x.SourceNodeId });
        });

        modelBuilder.Entity<WorkflowDecisionToken>(b =>
        {
            // El secreto del enlace publico de decision: unico y consultable en la validacion anonima
            // (por Token exacto, con IgnoreQueryFilters). Sin FKs de navegacion (append-only-ish): las
            // filas viven ligadas a la instancia/paso por id, sin cascada.
            b.Property(x => x.Token).HasMaxLength(80).IsRequired();
            b.HasIndex(x => x.Token).IsUnique();
            b.Property(x => x.ButtonLabel).HasMaxLength(120);
            // Footer HTML dinamico (Ola 2) y definicion de encuesta (Ola 3): texto largo por proveedor.
            b.Property(x => x.FooterHtml).HasColumnType(longTextColumnType);
            b.Property(x => x.SurveyJson).HasColumnType(jsonColumnType);
            b.HasIndex(x => new { x.TenantId, x.StepId });
        });

        modelBuilder.Entity<WorkflowInstance>(b =>
        {
            // Concurrencia optimista portable (ADR-0013), igual que TaskItem.
            b.Property(x => x.Version).IsConcurrencyToken();
            b.HasOne(x => x.Definition).WithMany()
                .HasForeignKey(x => x.DefinitionId).OnDelete(DeleteBehavior.Restrict);
            // Vinculo 1:1 opcional con la tarea del nucleo; sin cascada en ninguna direccion.
            b.HasOne(x => x.TaskItem).WithMany()
                .HasForeignKey(x => x.TaskItemId).OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(x => x.TaskItemId).IsUnique()
                .HasFilter(isNpgsql ? "task_item_id IS NOT NULL" : "[task_item_id] IS NOT NULL");
            b.HasIndex(x => new { x.TenantId, x.Status });
        });

        modelBuilder.Entity<WorkflowStepHistory>(b =>
        {
            // En una compuerta exclusiva el resultado del paso es el NOMBRE de la salida elegida
            // (WorkflowEdge.Name, max 300), no un enum corto. Debe caber el nombre completo o el
            // avance falla en BD (22001 value too long). Se alinea con el largo de la arista (300).
            b.Property(x => x.ApprovalResult).HasMaxLength(300);
            b.Property(x => x.ApprovalComment).HasMaxLength(2000);
            // Agentes de IA en nodos (ola 2). Todo aditivo y nullable: los pasos ya existentes
            // quedan con null (los atendio gente). ExecutedByAiAgentId NO lleva FK a AiAgent: el
            // historial es append-only y no puede depender de que el agente siga configurado.
            // El agente tambien puede proponer una salida por NOMBRE: mismo largo que ApprovalResult.
            b.Property(x => x.AgentProposalResult).HasMaxLength(300);
            b.Property(x => x.AgentProposalComment).HasMaxLength(2000);
            b.Property(x => x.AgentFailureReason).HasMaxLength(500);
            b.Property(x => x.AgentAttemptCount).HasDefaultValue(0);
            // ADR-0091: CallId de Retell que el paso espera (llamada del agente). Acotado.
            b.Property(x => x.PendingVoiceCallId).HasMaxLength(120);
            // ADR-0092: Id de la conversacion WhatsApp que el paso espera. Indexado: la reanudacion
            // (webhook de entrada) y el guard de colision (SARA) lo consultan por conversacion.
            b.HasIndex(x => x.PendingWhatsAppConversationId);
            b.HasOne(x => x.Instance).WithMany()
                .HasForeignKey(x => x.InstanceId).OnDelete(DeleteBehavior.Cascade);
            // NO ACTION hacia el nodo: el historial es append-only y sobrevive a la
            // definicion (que de todos modos solo se archiva, nunca se borra).
            b.HasOne(x => x.Node).WithMany()
                .HasForeignKey(x => x.NodeId).OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(x => new { x.InstanceId, x.IsCurrent });
            b.HasIndex(x => new { x.InstanceId, x.NodeId, x.CycleIndex });
            // Barrido del worker de agentes: pasos vigentes que ningun agente intento todavia.
            // Sin este indice el sweep seria un scan de TODO el historial (append-only, crece sin fin).
            b.HasIndex(x => new { x.IsCurrent, x.AgentAttemptedAt });
        });

        // ---- Formularios dinamicos (FASE 4, ADR-0015) ----

        modelBuilder.Entity<FormDefinition>(b =>
        {
            b.Property(x => x.Code).HasMaxLength(20).IsRequired();
            b.Property(x => x.Title).HasMaxLength(200).IsRequired();
            b.Property(x => x.Description).HasMaxLength(600);
            // Version de NEGOCIO (Revision, int) separada del token de concurrencia
            // (Version, long): comparten proposito distinto y por eso nombres distintos.
            b.Property(x => x.Revision).HasDefaultValue(1);
            // Concurrencia optimista portable (ADR-0013), igual que TaskItem.
            b.Property(x => x.Version).IsConcurrencyToken();
            // Transaccionalidad (ola F3, doc 01 D2/D3). Aditivas: enum con default, resto nullable.
            b.Property(x => x.IdentityMode).HasDefaultValue(FormIdentityMode.None);
            b.Property(x => x.IdentitySourceFieldCode).HasMaxLength(60);
            b.Property(x => x.UniqueKeyFieldsJson).HasColumnType(jsonColumnType);
            // Formulario como modulo (ola F4, doc 01 D1/D6). Aditivas.
            b.Property(x => x.ModuleIcon).HasMaxLength(60);
            b.Property(x => x.ListColumnsJson).HasColumnType(jsonColumnType);
            b.Property(x => x.FilterFieldsJson).HasColumnType(jsonColumnType);
            // Ancho de tarjeta configurable (aditiva): default Normal para no alterar los existentes.
            b.Property(x => x.CardLayout).HasDefaultValue(FormCardLayout.Normal);
            // Ocultar barra de envio en el wizard (aditiva): default false = comportamiento actual.
            b.Property(x => x.HideSubmitBar).HasDefaultValue(false);
            // Reportable-no-modulo (ADR-0068 ext): fuente de reportes sin ser modulo. Aditiva, default false.
            b.Property(x => x.IsReportable).HasDefaultValue(false);
            // Escalon de estados calculados (P1#5): JSON dual (jsonb / nvarchar(max)).
            b.Property(x => x.StatusLadderJson).HasColumnType(jsonColumnType);
            // Apariencia / tema (Ola 5): JSON dual (jsonb / nvarchar(max)). Null = clasico.
            b.Property(x => x.ThemeJson).HasColumnType(jsonColumnType);
            // KPIs configurables de la bandeja (Ola 6/A1): JSON dual. Null = KPIs por defecto.
            b.Property(x => x.KpisJson).HasColumnType(jsonColumnType);
            // Cierre por evento (Ola 6/A3): JSON dual {field,op,value}. Null = sin cierre automatico.
            b.Property(x => x.CloseRuleJson).HasColumnType(jsonColumnType);
            // Codigo automatico al crear (iniciales del asignado + consecutivo global). Aditivas.
            b.Property(x => x.AutoCodeEnabled).HasDefaultValue(false);
            b.Property(x => x.AutoCodeTargetFieldCode).HasMaxLength(60);
            b.Property(x => x.AutoCodePadWidth).HasDefaultValue(4);
            b.HasIndex(x => new { x.TenantId, x.Code }).IsUnique();
            b.HasIndex(x => new { x.TenantId, x.IsArchived });
        });

        modelBuilder.Entity<FormContainer>(b =>
        {
            b.Property(x => x.Name).HasMaxLength(150).IsRequired();
            b.Property(x => x.Style).HasMaxLength(300);
            // Constructor del prototipo (ADR-0021).
            b.Property(x => x.TabsJson).HasColumnType(jsonColumnType);
            // Acceso por cargo (ADR-0082): arreglo JSON de Guids de OrgUnit-Cargo (dual PG jsonb / SQL nvarchar).
            b.Property(x => x.AllowedCargosJson).HasColumnType(jsonColumnType);
            // Visibilidad condicional por valor (motor de formularios): JSON {field,op,value}.
            b.Property(x => x.VisibleWhenJson).HasColumnType(jsonColumnType);
            // Crecer para ocupar el ancho libre de la fila si un hermano se oculta (layout).
            b.Property(x => x.FillFreeWidth).HasDefaultValue(false);
            b.Property(x => x.EditableOnMobile).HasDefaultValue(false);
            // Diseno por contenedor (espaciado, caja, titulo). Aditiva, JSON nullable.
            b.Property(x => x.StyleJson).HasColumnType(jsonColumnType);
            b.Property(x => x.Width).HasDefaultValue(12);
            b.HasOne(x => x.Definition).WithMany()
                .HasForeignKey(x => x.DefinitionId).OnDelete(DeleteBehavior.Cascade);
            // Self-FK del arbol: NO ACTION siempre (el servicio borra el subarbol explicitamente).
            b.HasOne(x => x.Parent).WithMany()
                .HasForeignKey(x => x.ParentId).OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(x => new { x.DefinitionId, x.SortOrder });
            b.HasIndex(x => x.ParentId);
        });

        modelBuilder.Entity<FormQuestion>(b =>
        {
            b.Property(x => x.FieldCode).HasMaxLength(60).IsRequired();
            b.Property(x => x.Label).HasMaxLength(500).IsRequired();
            b.Property(x => x.Caption).HasMaxLength(300);
            b.Property(x => x.HelpText).HasMaxLength(600);
            b.Property(x => x.OptionsJson).HasColumnType(jsonColumnType);
            b.Property(x => x.GridCol).HasMaxLength(20).IsRequired();
            b.Property(x => x.Numeral).HasMaxLength(20);
            b.Property(x => x.ValidationJson).HasColumnType(jsonColumnType);
            // Constructor del prototipo (ADR-0021): Width es la fuente del layout;
            // GridCol queda sincronizado por el servicio (renderer bootstrap + E2E).
            b.Property(x => x.Width).HasDefaultValue(12);
            b.Property(x => x.PlaceholderText).HasMaxLength(200);
            b.Property(x => x.DefaultValue).HasMaxLength(2000);
            // Origen de datos / lookup (ola F1, doc 01 D4). Columnas ADITIVAS: los enums llevan
            // default de string para no romper las filas existentes; los JSON usan el tipo dual.
            b.Property(x => x.SourceKind).HasDefaultValue(FormSourceKind.Options);
            b.Property(x => x.SourceRef).HasMaxLength(200);
            b.Property(x => x.DisplayField).HasMaxLength(120);
            b.Property(x => x.ValueField).HasMaxLength(120);
            b.Property(x => x.FilterJson).HasColumnType(jsonColumnType);
            b.Property(x => x.AutofillMapJson).HasColumnType(jsonColumnType);
            b.Property(x => x.Presentation).HasDefaultValue(FormFieldPresentation.Autocomplete);
            // Calculo / agregacion (ola F2). Aditivas: CalcExpression nullable, Aggregate con default.
            b.Property(x => x.CalcExpression).HasMaxLength(1000);
            b.Property(x => x.Aggregate).HasDefaultValue(FormAggregate.None);
            // Transversales (ola F6). Aditivas.
            b.Property(x => x.DefaultDynamic).HasDefaultValue(FormDefaultDynamic.None);
            b.Property(x => x.Format).HasMaxLength(40);
            b.Property(x => x.FieldVisibilityJson).HasColumnType(jsonColumnType);
            // Visibilidad condicional por valor de otra pregunta (config-driven): JSON {field,op,value}.
            b.Property(x => x.VisibleWhenJson).HasColumnType(jsonColumnType);
            // Configurador en cascada (config-driven): aditiva, nullable, tipo dual (jsonb / nvarchar(max)).
            b.Property(x => x.CascadeConfigJson).HasColumnType(jsonColumnType);
            // No editable para todos + diseno por control. Aditivas (bool con default false, JSON nullable).
            b.Property(x => x.IsReadOnly).HasDefaultValue(false);
            b.Property(x => x.StyleJson).HasColumnType(jsonColumnType);
            b.HasOne(x => x.Definition).WithMany()
                .HasForeignKey(x => x.DefinitionId).OnDelete(DeleteBehavior.Cascade);
            // NO ACTION hacia el contenedor: evita la doble ruta de cascada en SQL Server
            // (definition->questions y definition->containers->questions); el servicio decide
            // que pasa con las preguntas al borrar un contenedor (las mueve a la raiz).
            b.HasOne(x => x.Container).WithMany()
                .HasForeignKey(x => x.ContainerId).OnDelete(DeleteBehavior.Restrict);
            // FieldCode es la clave del documento JSON de respuestas: unico por definicion.
            b.HasIndex(x => new { x.DefinitionId, x.FieldCode }).IsUnique();
            b.HasIndex(x => new { x.DefinitionId, x.ContainerId, x.SortOrder });
        });

        modelBuilder.Entity<FormResponse>(b =>
        {
            b.Property(x => x.Reference).HasMaxLength(100);
            // Documento JSON { fieldCode: { value, type } }: jsonb en PG, nvarchar(max) en
            // SQL Server (mismo patron dual de TaskItem.CcEmails).
            b.Property(x => x.Data).HasColumnType(jsonColumnType).IsRequired();
            // ADR-0065: formulario activo por defecto de la tarea (exclusivo por tarea).
            b.Property(x => x.IsActive).HasDefaultValue(false);
            // Concurrencia optimista portable (ADR-0013): autosave + submit concurrentes.
            b.Property(x => x.Version).IsConcurrencyToken();
            // Sin cascada: las respuestas sobreviven (la definicion se archiva, no se borra).
            b.HasOne(x => x.Definition).WithMany()
                .HasForeignKey(x => x.DefinitionId).OnDelete(DeleteBehavior.Restrict);
            // Registro transaccional (ola F3, doc 01 D2). Aditivas: enum con default, resto nullable.
            b.Property(x => x.RecordNumber).HasMaxLength(100);
            b.Property(x => x.RecordStatus).HasDefaultValue(FormRecordStatus.Draft);
            b.Property(x => x.VoidReason).HasMaxLength(500);
            // ADR-0078: origen de una conversion (CONVERTIR_A_FORMULARIO). Escalar auto-referente sin
            // navegacion/FK (evita cascadas cruzadas SQL Server); indice para idempotencia + marca "convertida".
            b.HasIndex(x => new { x.TenantId, x.DerivedFromResponseId });
            b.HasIndex(x => new { x.TenantId, x.DefinitionId, x.Reference });
            // Numero de registro unico por tenant+definicion cuando existe (indice filtrado).
            b.HasIndex(x => new { x.TenantId, x.DefinitionId, x.RecordNumber }).IsUnique()
                .HasFilter(isNpgsql ? "record_number IS NOT NULL" : "[record_number] IS NOT NULL");
            // Soft-delete (integridad): nunca DELETE fisico. El filtro global excluye IsDeleted.
            b.Property(x => x.IsDeleted).HasDefaultValue(false);
        });

        // Auditoria INMUTABLE de respuestas de formulario (integridad): append-only, tenant-scoped.
        modelBuilder.Entity<FormResponseAudit>(b =>
        {
            b.Property(x => x.Reference).HasMaxLength(100);
            b.Property(x => x.Note).HasMaxLength(500);
            // Snapshot del jsonb anterior (jsonb en PG / nvarchar(max) en SQL Server).
            b.Property(x => x.DataSnapshot).HasColumnType(jsonColumnType);
            // Sin FK de navegacion dura: la respuesta puede soft-borrarse y el audit sobrevive.
            b.HasIndex(x => new { x.TenantId, x.FormResponseId });
            b.HasIndex(x => new { x.TenantId, x.CreatedAt });
        });

        // Asistente de creacion de formularios por chat (Excel/PDF/imagen -> formulario).
        modelBuilder.Entity<FormBuilderConversation>(b =>
        {
            b.Property(x => x.Title).HasMaxLength(200).IsRequired();
            b.Property(x => x.Model).HasMaxLength(100);
            b.HasIndex(x => new { x.TenantId, x.CreatedAt });
            b.HasIndex(x => x.FormDefinitionId);
        });

        modelBuilder.Entity<FormBuilderMessage>(b =>
        {
            b.Property(x => x.Content).HasColumnType(longTextColumnType);
            b.Property(x => x.AttachmentsJson).HasColumnType(longTextColumnType);
            b.Property(x => x.ToolCallId).HasMaxLength(100);
            b.Property(x => x.ToolName).HasMaxLength(100);
            b.Property(x => x.ToolArgsJson).HasColumnType(longTextColumnType);
            b.Property(x => x.ToolResultJson).HasColumnType(longTextColumnType);
            b.HasOne(x => x.Conversation).WithMany(x => x.Messages)
                .HasForeignKey(x => x.ConversationId).OnDelete(DeleteBehavior.Cascade);
            b.HasIndex(x => new { x.ConversationId, x.Sequence });
        });

        modelBuilder.Entity<FormBuilderSnapshot>(b =>
        {
            b.Property(x => x.Label).HasMaxLength(200).IsRequired();
            b.Property(x => x.FormJson).HasColumnType(longTextColumnType).IsRequired();
            b.Property(x => x.TemplatesJson).HasColumnType(longTextColumnType);
            b.HasIndex(x => new { x.FormDefinitionId, x.CreatedAt });
        });

        modelBuilder.Entity<FormFlowLink>(b =>
        {
            b.HasOne(x => x.FormResponse).WithMany()
                .HasForeignKey(x => x.FormResponseId).OnDelete(DeleteBehavior.Cascade);
            b.HasOne(x => x.WorkflowInstance).WithMany()
                .HasForeignKey(x => x.WorkflowInstanceId).OnDelete(DeleteBehavior.Cascade);
            // NO ACTION hacia el nodo (igual que WorkflowStepHistory): el vinculo es parte
            // de la historia del caso y el nodo nunca se borra por cascada desde aqui.
            b.HasOne(x => x.WorkflowNode).WithMany()
                .HasForeignKey(x => x.WorkflowNodeId).OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(x => new { x.WorkflowInstanceId, x.WorkflowNodeId, x.FormResponseId }).IsUnique();
            b.HasIndex(x => new { x.FormResponseId, x.Status });
        });

        // Maestro-detalle entre formularios (ola F5, doc 01 D7).
        modelBuilder.Entity<FormRecordLink>(b =>
        {
            b.Property(x => x.ParentFieldCode).HasMaxLength(60).IsRequired();
            // Fila del GridDetail a la que cuelga el hijo (ADR-0085); null = subform clasico a nivel de campo.
            b.Property(x => x.ParentRowId).HasMaxLength(64);
            // Restrict en ambos lados: los FormResponse sobreviven (soft-delete del agregado); el
            // servicio decide que pasa con los enlaces. Evita la doble ruta de cascada en SQL Server.
            b.HasOne(x => x.ParentResponse).WithMany()
                .HasForeignKey(x => x.ParentResponseId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne(x => x.ChildResponse).WithMany()
                .HasForeignKey(x => x.ChildResponseId).OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(x => new { x.ParentResponseId, x.ParentFieldCode, x.ChildResponseId }).IsUnique();
            // Consulta por fila: gestiones de una persona/fila del grid.
            b.HasIndex(x => new { x.ParentResponseId, x.ParentFieldCode, x.ParentRowId });
        });

        // Motor de programaciones (000889): cabecera + reglas 1:N + canales N + bitacora.
        modelBuilder.Entity<ScheduledJob>(b =>
        {
            b.Property(x => x.Code).HasMaxLength(20).IsRequired();
            b.Property(x => x.Name).HasMaxLength(200).IsRequired();
            // Concurrencia optimista portable (ADR-0013), igual que FormDefinition/TaskItem.
            b.Property(x => x.Version).IsConcurrencyToken();
            b.HasIndex(x => new { x.TenantId, x.Code }).IsUnique();
            b.HasIndex(x => new { x.TenantId, x.Status });
        });

        // Motor de Reportes y BI (ADR-0051): definiciones guardadas (dashboards/imprimibles). El
        // SpecJson es el artefacto declarativo compartido IA<->usuario; el Rdl llega en la Ola 2.
        modelBuilder.Entity<ReportDefinition>(b =>
        {
            b.Property(x => x.Name).HasMaxLength(200).IsRequired();
            b.Property(x => x.Description).HasMaxLength(1000);
            // Categoria libre con la que la galeria agrupa los reportes (ADR-0192). Null = "Sin categoria".
            b.Property(x => x.Category).HasMaxLength(80);
            b.Property(x => x.SourceKey).HasMaxLength(200);
            b.Property(x => x.SpecJson).HasColumnType(jsonColumnType).IsRequired();
            b.Property(x => x.Rdl).HasColumnType(longTextColumnType);
            // Vinculo a datos externos (ADR-0064): JSON con el mapeo dataset RDL -> ExternalDataSet + inputs.
            b.Property(x => x.ExternalBindingJson).HasColumnType(jsonColumnType);
            // Concurrencia optimista portable (ADR-0013), igual que ScheduledJob/TaskItem.
            b.Property(x => x.Version).IsConcurrencyToken();
            b.HasIndex(x => new { x.TenantId, x.Name });
            b.HasIndex(x => new { x.TenantId, x.Status });
            // Vinculo a la plantilla de plataforma (ADR-0062). Sin FK dura (la plantilla es GLOBAL y
            // este reporte es tenant-scoped); el indice acelera la idempotencia/desactivacion por tenant.
            b.HasIndex(x => new { x.TenantId, x.TemplateId });
        });

        // Plantillas de reportes reutilizables entre tenants (ADR-0062): catalogo GLOBAL de plataforma,
        // sin TenantId ni filtro de consulta (igual que ModuleDefinition / SaasPlan). El unico punto
        // cross-tenant es su administracion, que va por PlatformAdmin y AUDITADA.
        modelBuilder.Entity<ReportTemplate>(b =>
        {
            b.Property(x => x.Name).HasMaxLength(200).IsRequired();
            b.Property(x => x.Description).HasMaxLength(1000);
            b.Property(x => x.SourceKey).HasMaxLength(200).IsRequired();
            b.Property(x => x.SpecJson).HasColumnType(jsonColumnType);
            b.Property(x => x.Rdl).HasColumnType(longTextColumnType);
            b.Property(x => x.RequiredContainerName).HasMaxLength(200);
            b.Property(x => x.Category).HasMaxLength(120);
            b.Property(x => x.Icon).HasMaxLength(80);
            b.HasIndex(x => x.SourceKey);
            b.HasIndex(x => x.IsPublished);
        });

        // Conector de datos externos gobernado (ADR-0064). Catalogo GLOBAL de plataforma, sin TenantId ni
        // filtro de consulta (igual que ReportTemplate / ModuleDefinition). La cadena de conexion va
        // CIFRADA en la fuente; nunca en claro. El unico punto cross-tenant (CRUD) va por PlatformAdmin y
        // AUDITADO. La concesion es la unica via de acceso de un tenant al dato externo.
        modelBuilder.Entity<ExternalDataSource>(b =>
        {
            b.Property(x => x.Name).HasMaxLength(200).IsRequired();
            b.Property(x => x.Description).HasMaxLength(1000);
            b.Property(x => x.ConnectionStringEncrypted).HasColumnType(longTextColumnType);
            // OwnerTenantId: NULL = fuente global de plataforma; con valor = conexion propia de un tenant.
            // NO se usa HasQueryFilter (la entidad es de plataforma); el aislamiento por tenant es explicito
            // en TenantDataConnectionService.
            b.HasIndex(x => x.OwnerTenantId);
            b.HasIndex(x => x.Name);
            b.HasIndex(x => x.IsEnabled);
        });

        modelBuilder.Entity<ExternalDataSet>(b =>
        {
            b.Property(x => x.Name).HasMaxLength(200).IsRequired();
            b.Property(x => x.Description).HasMaxLength(1000);
            b.Property(x => x.CommandText).HasColumnType(longTextColumnType).IsRequired();
            b.Property(x => x.ParametersJson).HasColumnType(jsonColumnType);
            b.Property(x => x.FieldsJson).HasColumnType(jsonColumnType);
            b.HasOne(x => x.ExternalDataSource).WithMany()
                .HasForeignKey(x => x.ExternalDataSourceId).OnDelete(DeleteBehavior.Cascade);
            b.HasIndex(x => x.ExternalDataSourceId);
        });

        modelBuilder.Entity<ExternalDataSourceGrant>(b =>
        {
            b.HasOne(x => x.ExternalDataSource).WithMany()
                .HasForeignKey(x => x.ExternalDataSourceId).OnDelete(DeleteBehavior.Cascade);
            // Una concesion por (fuente, tenant, rol). TenantId aqui NO es campo de aislamiento (tabla
            // global): es el tenant beneficiario. Sin FK a Tenant para no crear caminos de cascada extra.
            b.HasIndex(x => new { x.ExternalDataSourceId, x.TenantId, x.RolId }).IsUnique();
            b.HasIndex(x => x.TenantId);
        });

        // Gobernanza de reportes por rol (ADR-0051): que reportes ve cada rol. La asignacion vive y
        // muere con el reporte (cascade). El FK a Rol es NoAction para no crear multiples caminos de
        // cascada en SQL Server; la limpieza al borrar un rol la hace el servicio de roles.
        modelBuilder.Entity<ReportDefinitionRole>(b =>
        {
            b.HasOne(x => x.ReportDefinition).WithMany()
                .HasForeignKey(x => x.ReportDefinitionId).OnDelete(DeleteBehavior.Cascade);
            b.HasOne(x => x.Rol).WithMany()
                .HasForeignKey(x => x.RolId).OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(x => new { x.TenantId, x.ReportDefinitionId, x.RolId }).IsUnique();
            b.HasIndex(x => new { x.TenantId, x.RolId });
        });

        // Catalogo GLOBAL de ciudades (no tenant-scoped): sin filtro de tenant, indice por Nombre
        // para el autocompletar del selector de ciudad (Directorio / modal de Tercero).
        modelBuilder.Entity<Ciudad>(b =>
        {
            b.Property(x => x.Nombre).HasMaxLength(160).IsRequired();
            b.Property(x => x.Departamento).HasMaxLength(160);
            b.Property(x => x.CodigoDane).HasMaxLength(10);
            b.Property(x => x.Pais).HasMaxLength(80).IsRequired().HasDefaultValue("Colombia");
            b.HasIndex(x => x.Nombre);
            b.HasIndex(x => new { x.Departamento, x.Nombre });
            b.HasIndex(x => new { x.Pais, x.Nombre });
        });

        modelBuilder.Entity<ScheduledJobRule>(b =>
        {
            b.Property(x => x.IntervalNum).HasDefaultValue(1);
            b.Property(x => x.Weekdays).HasMaxLength(40);
            b.Property(x => x.MonthOrdinal).HasMaxLength(20);
            b.Property(x => x.MonthWeekday).HasMaxLength(20);
            b.Property(x => x.AtTime).HasMaxLength(8);
            b.Property(x => x.RepeatFrom).HasMaxLength(8);
            b.Property(x => x.RepeatTo).HasMaxLength(8);
            b.Property(x => x.Description).HasMaxLength(300);
            // Las reglas cuelgan de la programacion: cascada al borrar la cabecera.
            b.HasOne(x => x.Job).WithMany(x => x.Rules)
                .HasForeignKey(x => x.JobId).OnDelete(DeleteBehavior.Cascade);
            b.HasIndex(x => new { x.JobId, x.SortOrder });
            // Barrido del worker (P2): reglas con proxima ejecucion vencida.
            b.HasIndex(x => x.NextRunAt);
        });

        modelBuilder.Entity<ScheduledJobChannel>(b =>
        {
            b.HasOne(x => x.Job).WithMany(x => x.Channels)
                .HasForeignKey(x => x.JobId).OnDelete(DeleteBehavior.Cascade);
            // Un canal no se repite dentro de la misma programacion.
            b.HasIndex(x => new { x.JobId, x.Channel }).IsUnique();
        });

        modelBuilder.Entity<ScheduledJobRun>(b =>
        {
            b.Property(x => x.Detail).HasMaxLength(600);
            b.Property(x => x.CreatedEntityRef).HasMaxLength(100);
            // La bitacora sobrevive a la cabecera para conservar historia: NO ACTION.
            b.HasOne(x => x.Job).WithMany()
                .HasForeignKey(x => x.JobId).OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(x => new { x.TenantId, x.JobId, x.FiredAt });
            b.Property(x => x.Attempt).HasDefaultValue(1);
            // IDEMPOTENCIA (olas P2/P4, doc D5): una VENTANA + INTENTO = un disparo. Si dos instancias del
            // worker corren a la vez, la segunda choca contra este indice y su insercion se descarta. El
            // Attempt entra en la clave para que los REINTENTOS de una ventana fallida dejen su propia fila.
            b.HasIndex(x => new { x.TenantId, x.JobId, x.RuleId, x.FiredAt, x.Attempt }).IsUnique();
        });

        modelBuilder.Entity<FormToken>(b =>
        {
            b.Property(x => x.TokenHash).HasMaxLength(64).IsRequired();
            b.Property(x => x.Reference).HasMaxLength(100);
            b.Property(x => x.ResponsePerVisit).HasDefaultValue(false);
            b.HasOne(x => x.Definition).WithMany()
                .HasForeignKey(x => x.DefinitionId).OnDelete(DeleteBehavior.Cascade);
            // Unico por tenant (spec); el hash aleatorio de 256 bits no colisiona entre
            // tenants en la practica y la resolucion anonima usa el indice global no-unico.
            b.HasIndex(x => new { x.TenantId, x.TokenHash }).IsUnique();
            // Busqueda del visor anonimo (IgnoreQueryFilters, ver FormTokenService).
            b.HasIndex(x => x.TokenHash);
        });

        modelBuilder.Entity<FormSignatureToken>(b =>
        {
            // FEATURE E (firma por link, por fila). Mismo esquema de token solo-hash que FormToken.
            b.Property(x => x.TokenHash).HasMaxLength(64).IsRequired();
            b.Property(x => x.FieldCode).HasMaxLength(120).IsRequired();
            b.Property(x => x.RowId).HasMaxLength(64).IsRequired();
            b.Property(x => x.ColumnId).HasMaxLength(120).IsRequired();
            b.Property(x => x.SignerName).HasMaxLength(160);
            b.Property(x => x.TargetPhone).HasMaxLength(32);
            // El token vive y muere con la respuesta firmada.
            b.HasOne(x => x.Response).WithMany()
                .HasForeignKey(x => x.ResponseId).OnDelete(DeleteBehavior.Cascade);
            b.HasIndex(x => new { x.TenantId, x.TokenHash }).IsUnique();
            // Resolucion del visor anonimo (IgnoreQueryFilters).
            b.HasIndex(x => x.TokenHash);
            // Revocar/listar los tokens vivos de UNA celda de fila.
            b.HasIndex(x => new { x.TenantId, x.ResponseId, x.FieldCode, x.RowId, x.ColumnId });
        });

        modelBuilder.Entity<ConfidentialityPolicy>(b =>
        {
            // Politica de confidencialidad por tenant + link permanente /pc/{token} (ADR-0160).
            b.Property(x => x.Titulo).HasMaxLength(200).IsRequired();
            b.Property(x => x.Contenido).HasColumnType(longTextColumnType);
            b.Property(x => x.PublicToken).HasMaxLength(64).IsRequired();
            b.Property(x => x.Version).IsConcurrencyToken();
            // UNA politica (no borrada) por tenant.
            b.HasIndex(x => x.TenantId)
                .IsUnique()
                .HasFilter(isNpgsql ? "is_deleted = false" : "[is_deleted] = 0");
            // Resolucion del visor anonimo (IgnoreQueryFilters, ver ConfidentialityPolicyService).
            b.HasIndex(x => x.PublicToken);
        });

        modelBuilder.Entity<ConfidentialityPolicyAcceptance>(b =>
        {
            // Constancia inmutable (append-only).
            b.Property(x => x.Nombre).HasMaxLength(200).IsRequired();
            b.Property(x => x.Identificacion).HasMaxLength(80).IsRequired();
            b.Property(x => x.Correo).HasMaxLength(200);
            b.Property(x => x.Ip).HasMaxLength(64);
            b.Property(x => x.UserAgent).HasMaxLength(400);
            b.Property(x => x.ContenidoHashSnapshot).HasMaxLength(64).IsRequired();
            // La constancia vive y muere con la politica (cascada; la politica es soft-delete).
            b.HasOne(x => x.Policy).WithMany(x => x.Acceptances)
                .HasForeignKey(x => x.PolicyId).OnDelete(DeleteBehavior.Cascade);
            // Listado de constancias de una politica, mas reciente primero.
            b.HasIndex(x => new { x.TenantId, x.PolicyId, x.AceptadoAt });
        });

        modelBuilder.Entity<WorkflowNodeForm>(b =>
        {
            // Un nodo puede tener VARIOS formularios; el unico impide repetir el MISMO en el nodo.
            b.HasIndex(x => new { x.NodeId, x.DefinitionId }).IsUnique();
            b.HasIndex(x => x.DefinitionId);
            // El vinculo vive y muere con el nodo (definicion de flujo); la definicion de
            // formulario NO se borra mientras este asignada (restrict).
            b.HasOne(x => x.Node).WithMany()
                .HasForeignKey(x => x.NodeId).OnDelete(DeleteBehavior.Cascade);
            b.HasOne(x => x.Definition).WithMany()
                .HasForeignKey(x => x.DefinitionId).OnDelete(DeleteBehavior.Restrict);
            // Carga automatica al llegar al paso: por defecto true (comportamiento previo).
            b.Property(x => x.AutoCreateOnArrival).HasDefaultValue(true);
            // Obligatorio por salida (compuertas): jsonb con las claves de salida donde el form es obligatorio.
            b.Property(x => x.RequiredRoutesJson).HasColumnType(jsonColumnType);
        });

        // Agente de IA por nodo (ola 1): el gemelo no humano de WorkflowNodePolicy.
        modelBuilder.Entity<WorkflowNodeAgent>(b =>
        {
            // Un nodo tiene a lo sumo UN agente: el resultado de un paso es uno solo.
            // Con TenantId al frente igual que el resto de indices de negocio del contexto.
            b.HasIndex(x => new { x.TenantId, x.NodeId }).IsUnique();
            b.HasIndex(x => x.AiAgentId);
            // Mismo criterio que WorkflowNodePolicy/WorkflowNodeForm: el vinculo vive y muere
            // con el nodo (cascade), pero el agente NO se borra mientras este asignado
            // (restrict): un agente en uso por un flujo se apaga (IsActive), no se elimina.
            b.HasOne(x => x.Node).WithMany()
                .HasForeignKey(x => x.NodeId).OnDelete(DeleteBehavior.Cascade);
            b.HasOne(x => x.AiAgent).WithMany()
                .HasForeignKey(x => x.AiAgentId).OnDelete(DeleteBehavior.Restrict);
            // ADR-0091: recursos opcionales para conseguir datos (Colmena web + llamada de voz). Restrict:
            // un cliente/agente en uso por un flujo se apaga, no se borra. SessionKey acotado.
            b.Property(x => x.ColmenaSessionKey).HasMaxLength(60);
            b.HasOne(x => x.ColmenaClient).WithMany()
                .HasForeignKey(x => x.ColmenaClientId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne(x => x.VoiceAiAgent).WithMany()
                .HasForeignKey(x => x.VoiceAiAgentId).OnDelete(DeleteBehavior.Restrict);
            // Ola 2 (ADR-0190): linea de voz por nodo (numero saliente). Restrict: una linea en uso por un flujo
            // se deshabilita, no se borra. AllowedChannels (flags int nullable) sin default: null = todos permitidos.
            b.HasOne(x => x.VoiceLine).WithMany()
                .HasForeignKey(x => x.VoiceLineId).OnDelete(DeleteBehavior.Restrict);
            // ADR-0092: linea WhatsApp + plantilla para 'preguntar_whatsapp'. Restrict: una linea en uso por
            // un flujo se desconecta, no se borra. Nombre/idioma de plantilla acotados.
            b.Property(x => x.WhatsAppTemplateName).HasMaxLength(200);
            b.Property(x => x.WhatsAppTemplateLang).HasMaxLength(20);
            // Binding de parametros de la plantilla de frio (jsonb) + URL del archivo del header por nodo.
            b.Property(x => x.WhatsAppTemplateVarsJson).HasColumnType(jsonColumnType);
            b.Property(x => x.WhatsAppTemplateHeaderMediaUrl).HasMaxLength(1024);
            b.HasOne(x => x.WhatsAppLine).WithMany()
                .HasForeignKey(x => x.WhatsAppLineId).OnDelete(DeleteBehavior.Restrict);
            // ADR-0093: instrucciones por paso + permiso de correo. Prompt acotado; bool con default para las
            // filas existentes (migracion aditiva).
            b.Property(x => x.ExtraPrompt).HasMaxLength(4000);
            b.Property(x => x.CanSendEmail).HasDefaultValue(false);
            // Politica de FALLO del agente (que hacer si no resuelve el paso). Migracion aditiva: enum como
            // int con default ReturnToHuman(0), reintentos default 0, ruta de contingencia acotada.
            b.Property(x => x.OnFailure).HasDefaultValue(WorkflowAgentFailureAction.ReturnToHuman);
            b.Property(x => x.FailureRetries).HasDefaultValue(0);
            b.Property(x => x.FailureRoute).HasMaxLength(64);
        });

        // Notas colaborativas del equipo por nodo de una instancia (ADR-0071): recados entre companeros.
        modelBuilder.Entity<WorkflowNodeNote>(b =>
        {
            b.Property(x => x.AuthorName).HasMaxLength(150).IsRequired();
            b.Property(x => x.Text).HasMaxLength(2000).IsRequired();
            // Menu del nodo en el diagrama: notas de un nodo de una instancia, en orden.
            b.HasIndex(x => new { x.InstanceId, x.NodeId });
            // La nota vive y muere con la instancia (cascade); hacia el nodo NO ACTION (la definicion
            // solo se archiva, nunca se borra), igual criterio que WorkflowStepHistory.
            b.HasOne(x => x.Instance).WithMany()
                .HasForeignKey(x => x.InstanceId).OnDelete(DeleteBehavior.Cascade);
            b.HasOne(x => x.Node).WithMany()
                .HasForeignKey(x => x.NodeId).OnDelete(DeleteBehavior.Restrict);
        });

        // ---- Motor de reglas (FASE 4 ola 3, ADR-0016) ----

        modelBuilder.Entity<RuleDocument>(b =>
        {
            b.Property(x => x.DocumentCode).HasMaxLength(25).IsRequired();
            b.Property(x => x.Name).HasMaxLength(100).IsRequired();
            b.Property(x => x.Category).HasMaxLength(100).IsRequired();
            b.Property(x => x.Description).HasMaxLength(600);
            b.HasIndex(x => new { x.TenantId, x.DocumentCode }).IsUnique();
            b.HasIndex(x => new { x.TenantId, x.IsArchived });
        });

        modelBuilder.Entity<Rule>(b =>
        {
            b.Property(x => x.Name).HasMaxLength(100).IsRequired();
            b.Property(x => x.Description).HasMaxLength(600);
            // Clave del registro TIPADO de verbos en DI (nunca reflexion, ADR-0016).
            b.Property(x => x.VerbName).HasMaxLength(100).IsRequired();
            b.Property(x => x.ParamsJson).HasColumnType(jsonColumnType);
            b.HasOne(x => x.Document).WithMany()
                .HasForeignKey(x => x.DocumentId).OnDelete(DeleteBehavior.Cascade);
            b.HasIndex(x => new { x.DocumentId, x.SortOrder });
        });

        modelBuilder.Entity<RuleExecutionLog>(b =>
        {
            b.Property(x => x.RuleNameSnapshot).HasMaxLength(100).IsRequired();
            b.Property(x => x.ContextJson).HasColumnType(jsonColumnType);
            b.Property(x => x.ErrorMessage).HasMaxLength(2000);
            // Historial append-only: NO ACTION hacia la regla (el historial sobrevive; una
            // regla con ejecuciones no se borra fisicamente, se inactiva o vence el TTL).
            b.HasOne(x => x.Rule).WithMany()
                .HasForeignKey(x => x.RuleId).OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(x => new { x.TenantId, x.RuleId, x.CreatedAt });
            // El worker de limpieza TTL barre por vencimiento (unico DELETE fisico permitido).
            b.HasIndex(x => x.ExpiresAt);
        });

        modelBuilder.Entity<FormFieldRule>(b =>
        {
            // El vinculo vive y muere con la pregunta; NO ACTION hacia la regla.
            b.HasOne(x => x.FormQuestion).WithMany()
                .HasForeignKey(x => x.FormQuestionId).OnDelete(DeleteBehavior.Cascade);
            b.HasOne(x => x.Rule).WithMany()
                .HasForeignKey(x => x.RuleId).OnDelete(DeleteBehavior.Restrict);
            b.Property(x => x.ParamsOverrideJson).HasColumnType(jsonColumnType);
            b.HasIndex(x => new { x.FormQuestionId, x.RuleId }).IsUnique();
            b.HasIndex(x => x.RuleId);
        });

        modelBuilder.Entity<FormSubmitRule>(b =>
        {
            // Vinculo on-submit a nivel de definicion; vive y muere con la definicion, NO ACTION a la regla.
            b.HasOne(x => x.Definition).WithMany()
                .HasForeignKey(x => x.DefinitionId).OnDelete(DeleteBehavior.Cascade);
            b.HasOne(x => x.Rule).WithMany()
                .HasForeignKey(x => x.RuleId).OnDelete(DeleteBehavior.Restrict);
            b.Property(x => x.ParamsOverrideJson).HasColumnType(jsonColumnType);
            b.HasIndex(x => new { x.DefinitionId, x.RuleId }).IsUnique();
            b.HasIndex(x => x.RuleId);
        });

        modelBuilder.Entity<WorkflowNodeRule>(b =>
        {
            // El vinculo vive y muere con el nodo (definicion de flujo); NO ACTION a la regla.
            b.HasOne(x => x.WorkflowNode).WithMany()
                .HasForeignKey(x => x.WorkflowNodeId).OnDelete(DeleteBehavior.Cascade);
            b.HasOne(x => x.Rule).WithMany()
                .HasForeignKey(x => x.RuleId).OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(x => new { x.WorkflowNodeId, x.RuleId }).IsUnique();
            b.HasIndex(x => x.RuleId);
        });

        // ---- Modulos de sistema (FASE 5, ADR-0017) ----

        modelBuilder.Entity<OrgUnit>(b =>
        {
            b.Property(x => x.Name).HasMaxLength(150).IsRequired();
            b.Property(x => x.Description).HasMaxLength(600);
            // Self-FK del arbol con NO ACTION: una unidad con hijos no se borra en cascada
            // (y las unidades nunca se borran fisicamente: se archivan).
            b.HasOne(x => x.Parent).WithMany()
                .HasForeignKey(x => x.ParentId).OnDelete(DeleteBehavior.Restrict);
            // Clasificador de asignacion por nodo (ADR-0035): default Dependencia para las
            // filas heredadas; TenantUserId solo se usa cuando Classifier=Funcionario.
            b.Property(x => x.Classifier).HasDefaultValue(OrgUnitClassifier.Dependencia);
            b.HasIndex(x => new { x.TenantId, x.ParentId });
            b.HasIndex(x => new { x.TenantId, x.IsArchived });
            b.HasIndex(x => x.ResponsibleTenantUserId);
            b.HasIndex(x => x.TenantUserId);
        });

        modelBuilder.Entity<OrgUnitMember>(b =>
        {
            b.Property(x => x.Role).HasMaxLength(100);
            // El miembro vive y muere con su unidad.
            b.HasOne(x => x.OrgUnit).WithMany()
                .HasForeignKey(x => x.OrgUnitId).OnDelete(DeleteBehavior.Cascade);
            b.HasIndex(x => new { x.OrgUnitId, x.TenantUserId }).IsUnique();
            b.HasIndex(x => x.TenantUserId);
        });

        // Asignacion por nodo (ADR-0035, ola F1): que Dependencia/Cargo atiende un paso Task.
        modelBuilder.Entity<WorkflowNodePolicy>(b =>
        {
            // El vinculo vive y muere con el nodo (definicion de flujo); NO ACTION a la unidad
            // (una unidad del organigrama nunca se borra fisicamente: se archiva).
            b.HasOne(x => x.WorkflowNode).WithMany()
                .HasForeignKey(x => x.WorkflowNodeId).OnDelete(DeleteBehavior.Cascade);
            b.HasOne(x => x.OrgUnit).WithMany()
                .HasForeignKey(x => x.OrgUnitId).OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(x => new { x.WorkflowNodeId, x.OrgUnitId }).IsUnique();
            b.HasIndex(x => x.OrgUnitId);
        });

        // Etiquetas de tarjetas (ADR-0097 Fase A): catalogo por tenant + enlaces N:N a flujos/formularios.
        modelBuilder.Entity<CardTag>(b =>
        {
            b.Property(x => x.Name).HasMaxLength(60).IsRequired();
            b.Property(x => x.Color).HasMaxLength(16);
            // Una etiqueta unica por (tenant, ambito, nombre).
            b.HasIndex(x => new { x.TenantId, x.Scope, x.Name }).IsUnique();
            b.HasIndex(x => new { x.TenantId, x.Scope });
        });
        modelBuilder.Entity<FlowTag>(b =>
        {
            b.Property(x => x.ProcessCode).HasMaxLength(32).IsRequired();
            b.HasOne(x => x.CardTag).WithMany()
                .HasForeignKey(x => x.CardTagId).OnDelete(DeleteBehavior.Cascade);
            b.HasIndex(x => new { x.TenantId, x.ProcessCode, x.CardTagId }).IsUnique();
            b.HasIndex(x => new { x.TenantId, x.ProcessCode });
            b.HasIndex(x => x.CardTagId);
        });
        modelBuilder.Entity<FormTag>(b =>
        {
            b.Property(x => x.FormCode).HasMaxLength(64).IsRequired();
            b.HasOne(x => x.CardTag).WithMany()
                .HasForeignKey(x => x.CardTagId).OnDelete(DeleteBehavior.Cascade);
            b.HasIndex(x => new { x.TenantId, x.FormCode, x.CardTagId }).IsUnique();
            b.HasIndex(x => new { x.TenantId, x.FormCode });
            b.HasIndex(x => x.CardTagId);
        });

        // Marketplace de plantillas (ADR-0097 Ola B2): de PLATAFORMA (BaseEntity, sin filtro de tenant).
        modelBuilder.Entity<MarketplaceItem>(b =>
        {
            b.Property(x => x.Title).HasMaxLength(200).IsRequired();
            b.Property(x => x.Category).HasMaxLength(60);
            b.Property(x => x.SourceCode).HasMaxLength(64);
            b.Property(x => x.SnapshotJson).IsRequired();
            b.HasIndex(x => new { x.Kind, x.IsActive });
            b.HasIndex(x => x.Category);
        });

        modelBuilder.Entity<ModuleDefinition>(b =>
        {
            // Catalogo GLOBAL de plataforma (ADR-0017): sin TenantId y sin query filter.
            b.Property(x => x.LegacyCode).HasMaxLength(6).IsRequired();
            b.Property(x => x.Name).HasMaxLength(150).IsRequired();
            b.Property(x => x.Description).HasMaxLength(600);
            b.Property(x => x.Route).HasMaxLength(200);
            b.HasIndex(x => x.LegacyCode).IsUnique();
        });

        modelBuilder.Entity<TenantModule>(b =>
        {
            // Settings del tenant como documento JSON: jsonb en PG, nvarchar(max) en SQL Server.
            b.Property(x => x.SettingsJson).HasColumnType(jsonColumnType);
            // Restrict: el catalogo global no arrastra estados de tenants al borrarse
            // (una definicion con estados por tenant no se elimina).
            b.HasOne(x => x.ModuleDefinition).WithMany()
                .HasForeignKey(x => x.ModuleDefinitionId).OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(x => new { x.TenantId, x.ModuleDefinitionId }).IsUnique();
        });

        // ---- Directorio General (modulo 000232) ----
        // Terceros (empresas / personas) con perfiles de negocio ([Flags] como int), contactos
        // embebidos y fichas dinamicas por perfil (jsonb en PG / nvarchar(max) en SQL Server).

        // Catalogo de asesores/vendedores del tenant (000074). Un asesor puede estar vinculado a un
        // usuario del tenant (TenantUser) o ser un vendedor "suelto" del catalogo sin login.
        modelBuilder.Entity<Asesor>(b =>
        {
            b.Property(x => x.Nombre).HasMaxLength(200).IsRequired();
            b.Property(x => x.Documento).HasMaxLength(100);
            b.Property(x => x.Email).HasMaxLength(200);
            b.Property(x => x.Telefono).HasMaxLength(80);
            // Vinculo opcional a un usuario/login. Restrict: no se borra el usuario por borrar al
            // asesor (y viceversa); la baja del login se gestiona en Administracion de usuarios.
            b.HasOne(x => x.TenantUser).WithMany()
                .HasForeignKey(x => x.TenantUserId).OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(x => new { x.TenantId, x.IsActive });
            b.HasIndex(x => x.TenantUserId);
            // Reparto round-robin del agente: elegibles por tenant, ordenados por ultima asignacion.
            b.HasIndex(x => new { x.TenantId, x.AssignableByAgent });
        });

        modelBuilder.Entity<Tercero>(b =>
        {
            b.Property(x => x.Nombre).HasMaxLength(200).IsRequired();
            b.Property(x => x.Vendedor).HasMaxLength(150);
            b.Property(x => x.Ciudad).HasMaxLength(120);
            b.Property(x => x.IdValor).HasMaxLength(100);
            b.Property(x => x.Sector).HasMaxLength(150);
            b.Property(x => x.Cargo).HasMaxLength(150);
            b.Property(x => x.Email).HasMaxLength(200);
            b.Property(x => x.Telefono).HasMaxLength(80);
            // Fichas dinamicas por perfil: documento JSON (jsonb en PG, nvarchar(max) en SQL Server).
            b.Property(x => x.FichasJson).HasColumnType(jsonColumnType);
            // 2do motor de contactos (Directorio Modular, Capa 8): marca de motor. Default Clasico para
            // que las filas existentes (y el motor actual) queden marcadas sin intervencion manual.
            b.Property(x => x.DirectoryEngine).HasDefaultValue(DirectoryEngine.Clasico);
            // Self-FK opcional persona -> empresa. NO ACTION (Restrict): una empresa con personas
            // asignadas no se borra en cascada, y se evitan rutas multiples de cascada (SQL Server).
            b.HasOne(x => x.Empresa).WithMany()
                .HasForeignKey(x => x.EmpresaId).OnDelete(DeleteBehavior.Restrict);
            // Vendedor asignado -> Asesor del catalogo (000074). Restrict: un asesor con terceros
            // no se puede borrar (ademas se valida en el servicio con un mensaje claro). Null = sin asesor.
            b.HasOne(x => x.VendedorAsesor).WithMany()
                .HasForeignKey(x => x.VendedorAsesorId).OnDelete(DeleteBehavior.Restrict);
            b.HasMany(x => x.Contactos).WithOne(x => x.Tercero!)
                .HasForeignKey(x => x.TerceroId).OnDelete(DeleteBehavior.Cascade);
            b.HasIndex(x => new { x.TenantId, x.Tipo });
            b.HasIndex(x => x.VendedorAsesorId);
            b.HasIndex(x => new { x.TenantId, x.Estado });
            b.HasIndex(x => new { x.TenantId, x.EmpresaId });
            b.HasIndex(x => x.Nombre);
        });

        modelBuilder.Entity<TerceroContacto>(b =>
        {
            b.Property(x => x.Nombre).HasMaxLength(200).IsRequired();
            b.Property(x => x.Cargo).HasMaxLength(150);
            b.Property(x => x.Email).HasMaxLength(200);
            b.Property(x => x.Telefono).HasMaxLength(80);
            // El contacto vive y muere con su empresa (la relacion se declara desde Tercero arriba).
            b.HasIndex(x => x.TerceroId);
        });

        // Campos configurables por ficha (fiscal/comercial/cliente/proveedor/empleado): datos que
        // vuelven las fichas del tercero personalizables por tenant. FieldType como texto.
        modelBuilder.Entity<TerceroFieldDefinition>(b =>
        {
            b.Property(x => x.FichaKey).HasMaxLength(40).IsRequired();
            b.Property(x => x.FieldKey).HasMaxLength(80).IsRequired();
            b.Property(x => x.Label).HasMaxLength(150).IsRequired();
            b.Property(x => x.Options).HasMaxLength(2000);
            b.Property(x => x.Description).HasMaxLength(600);
            b.Property(x => x.Formula).HasMaxLength(1000);
            b.Property(x => x.RepeatWithFieldKey).HasMaxLength(80);
            // 2do motor de contactos (Directorio Modular, Capa 8): obligatorio por naturaleza.
            b.Property(x => x.RequeridoEn).HasMaxLength(40);
            // Notas internas del configurador sobre el campo (Directorio Modular). No se muestra en la ficha.
            b.Property(x => x.NotasDesarrollador).HasMaxLength(2000);
            // Valor con el que nace el campo en un registro nuevo (ADR-0231).
            b.Property(x => x.DefaultOnCreate).HasMaxLength(200);
            b.HasIndex(x => new { x.TenantId, x.FichaKey, x.SortOrder });
            b.HasIndex(x => new { x.TenantId, x.FichaKey, x.FieldKey }).IsUnique();
        });

        // Fichas (pildoras/categorias) configurables por tenant del Directorio General (000232).
        // Data-driven: reemplaza el catalogo hardcodeado. La FichaKey es la llave estable que usan
        // los campos; unica por tenant.
        modelBuilder.Entity<TerceroFichaDefinition>(b =>
        {
            b.Property(x => x.FichaKey).HasMaxLength(40).IsRequired();
            b.Property(x => x.Title).HasMaxLength(80).IsRequired();
            b.Property(x => x.Description).HasMaxLength(300);
            b.Property(x => x.Color).HasMaxLength(20);
            b.Property(x => x.Perfil).HasMaxLength(20);
            // 2do motor de contactos (Directorio Modular, Capa 8): la ficha pasa a ser "seccion" componible.
            b.Property(x => x.AplicaA).HasMaxLength(40);
            b.Property(x => x.Areas).HasMaxLength(200);
            b.Property(x => x.Icono).HasMaxLength(40);
            b.HasIndex(x => new { x.TenantId, x.SortOrder });
            b.HasIndex(x => new { x.TenantId, x.FichaKey }).IsUnique();
        });

        // ---- 2do motor de contactos (Directorio Modular, Capa 8) ----
        // Categoria componible: arma su ficha con secciones y autoriza areas. CategoriaKey unica por tenant.
        modelBuilder.Entity<DirectorioCategoria>(b =>
        {
            b.Property(x => x.CategoriaKey).HasMaxLength(40).IsRequired();
            b.Property(x => x.Title).HasMaxLength(80).IsRequired();
            b.Property(x => x.Description).HasMaxLength(300);
            b.Property(x => x.Icono).HasMaxLength(40);
            b.Property(x => x.Color).HasMaxLength(20);
            b.Property(x => x.Areas).HasMaxLength(200);
            b.Property(x => x.HomologaSeccion).HasMaxLength(40);
            b.HasIndex(x => new { x.TenantId, x.SortOrder });
            b.HasIndex(x => new { x.TenantId, x.CategoriaKey }).IsUnique();
        });

        // Composicion categoria <-> seccion (que secciones arma cada categoria, en que orden).
        modelBuilder.Entity<DirectorioCategoriaSeccion>(b =>
        {
            b.Property(x => x.CategoriaKey).HasMaxLength(40).IsRequired();
            b.Property(x => x.FichaKey).HasMaxLength(40).IsRequired();
            b.HasIndex(x => new { x.TenantId, x.CategoriaKey, x.Orden });
            b.HasIndex(x => new { x.TenantId, x.CategoriaKey, x.FichaKey }).IsUnique();
        });

        // Pertenencia tercero <-> categoria (multi-membership). Muere con el tercero (cascade).
        modelBuilder.Entity<TerceroCategoria>(b =>
        {
            b.Property(x => x.CategoriaKey).HasMaxLength(40).IsRequired();
            b.HasOne(x => x.Tercero).WithMany(x => x.Categorias)
                .HasForeignKey(x => x.TerceroId).OnDelete(DeleteBehavior.Cascade);
            b.HasIndex(x => new { x.TenantId, x.CategoriaKey });
            b.HasIndex(x => new { x.TenantId, x.TerceroId, x.CategoriaKey }).IsUnique();
        });

        // Vinculo Persona <-> Organizacion con cargo por vinculo (Capa 8, regla 3.1, O4-2). Dos FK a
        // Tercero: AMBAS Restrict (NO ACTION) para no crear rutas multiples de cascada en SQL Server; el
        // servicio limpia los vinculos al borrar un tercero. Unico por (persona, organizacion) del tenant.
        modelBuilder.Entity<TerceroVinculo>(b =>
        {
            b.Property(x => x.Cargo).HasMaxLength(150);
            b.HasOne(x => x.Persona).WithMany()
                .HasForeignKey(x => x.PersonaId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne(x => x.Organizacion).WithMany()
                .HasForeignKey(x => x.OrganizacionId).OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(x => new { x.TenantId, x.PersonaId });
            b.HasIndex(x => new { x.TenantId, x.OrganizacionId });
            b.HasIndex(x => new { x.TenantId, x.PersonaId, x.OrganizacionId }).IsUnique();
        });

        // Formularios ofrecidos en el modal de tercero (config por tenant desde "Configurar campos").
        // Solo la CONFIG: las respuestas son FormResponse ancladas por Reference = "TERCERO:{id}".
        // Restrict: quitar un formulario del modal es una accion explicita, no un efecto de borrar
        // la definicion del formulario.
        modelBuilder.Entity<TerceroFormLink>(b =>
        {
            b.HasOne(x => x.FormDefinition).WithMany()
                .HasForeignKey(x => x.FormDefinitionId).OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(x => new { x.TenantId, x.SortOrder });
            b.HasIndex(x => new { x.TenantId, x.FormDefinitionId }).IsUnique();
        });

        // Notas / gestiones "Contacto cliente" del tercero. Viven y mueren con el tercero (cascade).
        modelBuilder.Entity<TerceroNota>(b =>
        {
            b.Property(x => x.Texto).HasMaxLength(4000).IsRequired();
            b.Property(x => x.Accion).HasMaxLength(40).IsRequired();
            b.Property(x => x.Categoria).HasMaxLength(120);
            b.Property(x => x.Subcategoria).HasMaxLength(120);
            b.Property(x => x.Autor).HasMaxLength(150);
            b.Property(x => x.Valor).HasPrecision(18, 2);
            b.HasOne(x => x.Tercero).WithMany()
                .HasForeignKey(x => x.TerceroId).OnDelete(DeleteBehavior.Cascade);
            // Concepto de actividad y respuesta de formulario: NO ACTION (no arrastran la bitacora).
            b.HasOne(x => x.ConceptoActividad).WithMany()
                .HasForeignKey(x => x.ConceptoActividadId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne(x => x.FormResponse).WithMany()
                .HasForeignKey(x => x.FormResponseId).OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(x => new { x.TenantId, x.TerceroId });
        });

        // ---- Conceptos de actividades (modulo 000270) ----
        // Jerarquia de dos niveles Categoria -> Subcategoria (concepto). Los vinculos a otros
        // modulos (flujo/formulario/tablero/columna) y a cargos/terceros son NO ACTION (Restrict)
        // para evitar rutas multiples de cascada en SQL Server; las subcategorias y sus relaciones
        // hijas mueren con la categoria (Cascade). Codigos unicos por (TenantId, Codigo).

        modelBuilder.Entity<ActividadCategoria>(b =>
        {
            b.Property(x => x.Codigo).HasMaxLength(40).IsRequired();
            b.Property(x => x.Nombre).HasMaxLength(150).IsRequired();
            b.Property(x => x.Descripcion).HasMaxLength(600);
            b.HasMany(x => x.Subcategorias).WithOne(x => x.Categoria!)
                .HasForeignKey(x => x.CategoriaId).OnDelete(DeleteBehavior.Cascade);
            b.HasIndex(x => new { x.TenantId, x.Codigo }).IsUnique();
            b.HasIndex(x => new { x.TenantId, x.IsArchived, x.SortOrder });
        });

        modelBuilder.Entity<ActividadSubcategoria>(b =>
        {
            b.Property(x => x.Codigo).HasMaxLength(60).IsRequired();
            b.Property(x => x.Nombre).HasMaxLength(200).IsRequired();
            b.Property(x => x.Chequeo).HasMaxLength(2000);
            b.Property(x => x.Descripcion).HasMaxLength(2000);
            b.Property(x => x.TituloAuto).HasMaxLength(300);
            b.Property(x => x.DetalleAuto).HasMaxLength(2000);
            // Vinculos opcionales a otros modulos: NO ACTION (borrar el destino no toca el catalogo).
            b.HasOne(x => x.WorkflowDefinition).WithMany()
                .HasForeignKey(x => x.WorkflowDefinitionId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne(x => x.FormDefinition).WithMany()
                .HasForeignKey(x => x.FormDefinitionId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne(x => x.TaskBoard).WithMany()
                .HasForeignKey(x => x.TaskBoardId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne(x => x.TaskBoardColumn).WithMany()
                .HasForeignKey(x => x.TaskBoardColumnId).OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(x => new { x.TenantId, x.Codigo }).IsUnique();
            b.HasIndex(x => new { x.TenantId, x.CategoriaId, x.SortOrder });
        });

        modelBuilder.Entity<ConceptoActividad>(b =>
        {
            b.Property(x => x.Code).HasMaxLength(60).IsRequired();
            b.Property(x => x.Name).HasMaxLength(200).IsRequired();
            b.Property(x => x.Description).HasMaxLength(2000);
            // Formulario asociado: NO ACTION (archivar el formulario no toca el concepto).
            b.HasOne(x => x.FormDefinition).WithMany()
                .HasForeignKey(x => x.FormDefinitionId).OnDelete(DeleteBehavior.Restrict);
            // Tarea-proceso que produce el concepto: NO ACTION igual que el resto de vinculos
            // del catalogo 000270 (evita rutas multiples de cascada en SQL Server).
            b.HasOne(x => x.Subcategoria).WithMany()
                .HasForeignKey(x => x.SubcategoriaId).OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(x => new { x.TenantId, x.Code }).IsUnique();
            b.HasIndex(x => new { x.TenantId, x.SortOrder });
        });

        modelBuilder.Entity<ActividadSubcategoriaCargo>(b =>
        {
            // Vive y muere con la subcategoria (Cascade). La FK al cargo es NO ACTION.
            b.HasOne(x => x.Subcategoria).WithMany(x => x.Cargos)
                .HasForeignKey(x => x.SubcategoriaId).OnDelete(DeleteBehavior.Cascade);
            b.HasOne(x => x.OrgUnit).WithMany()
                .HasForeignKey(x => x.OrgUnitId).OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(x => new { x.SubcategoriaId, x.OrgUnitId }).IsUnique();
            b.HasIndex(x => new { x.TenantId, x.OrgUnitId });
        });

        modelBuilder.Entity<ActividadSubcategoriaTercero>(b =>
        {
            b.HasOne(x => x.Subcategoria).WithMany(x => x.Terceros)
                .HasForeignKey(x => x.SubcategoriaId).OnDelete(DeleteBehavior.Cascade);
            b.HasOne(x => x.Tercero).WithMany()
                .HasForeignKey(x => x.TerceroId).OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(x => new { x.SubcategoriaId, x.TerceroId }).IsUnique();
            b.HasIndex(x => new { x.TenantId, x.TerceroId });
        });

        modelBuilder.Entity<ActividadSubcategoriaNotificacion>(b =>
        {
            // Vive y muere con la subcategoria (Cascade). La FK al usuario es NO ACTION.
            b.HasOne(x => x.Subcategoria).WithMany(x => x.Notificaciones)
                .HasForeignKey(x => x.SubcategoriaId).OnDelete(DeleteBehavior.Cascade);
            b.HasOne(x => x.TenantUser).WithMany()
                .HasForeignKey(x => x.TenantUserId).OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(x => new { x.SubcategoriaId, x.TenantUserId }).IsUnique();
            b.HasIndex(x => new { x.TenantId, x.TenantUserId });
        });

        modelBuilder.Entity<ActividadSubcategoriaSede>(b =>
        {
            // Vive y muere con la subcategoria (Cascade). La FK a la entidad es NO ACTION.
            b.HasOne(x => x.Subcategoria).WithMany(x => x.Sedes)
                .HasForeignKey(x => x.SubcategoriaId).OnDelete(DeleteBehavior.Cascade);
            b.HasOne(x => x.Entidad).WithMany()
                .HasForeignKey(x => x.EntidadId).OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(x => new { x.SubcategoriaId, x.EntidadId }).IsUnique();
            b.HasIndex(x => new { x.TenantId, x.EntidadId });
        });

        // ---- Plantillas de documento (catalogo de configuracion) ----

        modelBuilder.Entity<DocumentTemplateGroup>(b =>
        {
            b.Property(x => x.Name).HasMaxLength(150).IsRequired();
            b.Property(x => x.Description).HasMaxLength(500);
            b.Property(x => x.HeaderHtml).HasColumnType(longTextColumnType);
            b.HasIndex(x => new { x.TenantId, x.Name }).IsUnique();
            b.HasIndex(x => new { x.TenantId, x.IsActive, x.SortOrder });
        });

        modelBuilder.Entity<DocumentTemplate>(b =>
        {
            b.Property(x => x.Name).HasMaxLength(200).IsRequired();
            b.Property(x => x.HtmlContent).HasColumnType(longTextColumnType);
            // Vive y muere con su grupo (Cascade).
            b.HasOne(x => x.Group).WithMany(x => x.Templates)
                .HasForeignKey(x => x.GroupId).OnDelete(DeleteBehavior.Cascade);
            b.HasIndex(x => new { x.TenantId, x.GroupId, x.SortOrder });
        });

        modelBuilder.Entity<ActividadSubcategoriaPlantillaGrupo>(b =>
        {
            // Vive y muere con la subcategoria (Cascade). La FK al grupo es NO ACTION.
            b.HasOne(x => x.Subcategoria).WithMany(x => x.PlantillaGrupos)
                .HasForeignKey(x => x.SubcategoriaId).OnDelete(DeleteBehavior.Cascade);
            b.HasOne(x => x.Group).WithMany()
                .HasForeignKey(x => x.GroupId).OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(x => new { x.SubcategoriaId, x.GroupId }).IsUnique();
            b.HasIndex(x => new { x.TenantId, x.GroupId });
        });

        // ---- Gestor de Clientes (000740): bolsa, oportunidades, citas, filtros, prospectos ----

        modelBuilder.Entity<BolsaColumna>(b =>
        {
            b.Property(x => x.Nombre).HasMaxLength(120).IsRequired();
            b.Property(x => x.Color).HasMaxLength(40).IsRequired();
            b.HasIndex(x => new { x.TenantId, x.IsArchived, x.SortOrder });
        });

        // El tercero apunta a su columna de bolsa (NO ACTION: borrar la columna no borra terceros).
        modelBuilder.Entity<Tercero>(b =>
        {
            b.HasOne(x => x.BolsaColumna).WithMany()
                .HasForeignKey(x => x.BolsaColumnaId).OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(x => new { x.TenantId, x.BolsaColumnaId });
        });

        modelBuilder.Entity<Oportunidad>(b =>
        {
            b.Property(x => x.Nombre).HasMaxLength(200).IsRequired();
            b.Property(x => x.Responsable).HasMaxLength(150);
            b.Property(x => x.Fuente).HasMaxLength(80);
            b.Property(x => x.Descripcion).HasMaxLength(2000);
            b.Property(x => x.Valor).HasColumnType(isNpgsql ? "numeric(18,2)" : "decimal(18,2)");
            // DAL-dual: Tercero llega a citas por 2 rutas (directa + via oportunidad); en SQL Server
            // esta cascada forma la 2a ruta (error 1785) -> Restrict. En PG se conserva la cascada.
            b.HasOne(x => x.Tercero).WithMany()
                .HasForeignKey(x => x.TerceroId)
                .OnDelete(isNpgsql ? DeleteBehavior.Cascade : DeleteBehavior.Restrict);
            b.HasIndex(x => new { x.TenantId, x.TerceroId });
            b.HasIndex(x => new { x.TenantId, x.Etapa, x.SortOrder });
            // Pipeline configurable (000740): FK a la etapa configurable. NO ACTION (archivar/reasignar
            // la etapa es responsabilidad del servicio; no se borra en cascada la oportunidad).
            b.HasOne(x => x.Estado).WithMany()
                .HasForeignKey(x => x.EstadoId).OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(x => new { x.TenantId, x.EstadoId, x.SortOrder });
        });

        modelBuilder.Entity<OportunidadEstado>(b =>
        {
            b.Property(x => x.Name).HasMaxLength(80).IsRequired();
            b.Property(x => x.Color).HasMaxLength(40).IsRequired();
            b.HasIndex(x => new { x.TenantId, x.SortOrder });
        });

        modelBuilder.Entity<Cita>(b =>
        {
            b.Property(x => x.Titulo).HasMaxLength(200).IsRequired();
            b.Property(x => x.Nota).HasMaxLength(2000);
            // Tercero/Oportunidad opcionales: al borrarlos la cita queda huerfana (SetNull), no se borra.
            b.HasOne(x => x.Tercero).WithMany()
                .HasForeignKey(x => x.TerceroId).OnDelete(DeleteBehavior.SetNull);
            b.HasOne(x => x.Oportunidad).WithMany()
                .HasForeignKey(x => x.OportunidadId).OnDelete(DeleteBehavior.SetNull);
            b.HasIndex(x => new { x.TenantId, x.Inicio });
            b.HasIndex(x => new { x.TenantId, x.TerceroId });
        });

        modelBuilder.Entity<TerceroFiltro>(b =>
        {
            b.Property(x => x.Nombre).HasMaxLength(150).IsRequired();
            b.Property(x => x.Descripcion).HasMaxLength(600);
            b.Property(x => x.Fuente).HasMaxLength(80);
            b.Property(x => x.CriteriosJson).HasColumnType(jsonColumnType);
            b.HasIndex(x => new { x.TenantId, x.SortOrder });
        });

        modelBuilder.Entity<ProspectoScrapeado>(b =>
        {
            b.Property(x => x.Fuente).HasMaxLength(40).IsRequired();
            b.Property(x => x.NombreCompleto).HasMaxLength(200).IsRequired();
            b.Property(x => x.Cargo).HasMaxLength(200);
            b.Property(x => x.Empresa).HasMaxLength(200);
            b.Property(x => x.Ciudad).HasMaxLength(120);
            b.Property(x => x.Metrica).HasMaxLength(200);
            b.Property(x => x.Badge).HasMaxLength(40);
            b.Property(x => x.Telefono).HasMaxLength(80);
            b.Property(x => x.Correo).HasMaxLength(200);
            b.Property(x => x.Perfil).HasMaxLength(1000);
            b.Property(x => x.PerfilDetalle).HasMaxLength(4000);
            b.Property(x => x.DataJson).HasColumnType(jsonColumnType);
            b.HasOne(x => x.Tercero).WithMany()
                .HasForeignKey(x => x.TerceroId).OnDelete(DeleteBehavior.SetNull);
            // Amarre self (persona -> prospecto-empresa) del enriquecimiento LinkedIn. Restrict: el borrado
            // de la empresa-prospecto no cascada a sus personas en SQL Server (evita rutas de cascada
            // multiples); la limpieza logica la maneja el servicio.
            b.HasOne(x => x.EmpresaProspecto).WithMany()
                .HasForeignKey(x => x.EmpresaProspectoId).OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(x => x.EmpresaProspectoId);
            b.HasIndex(x => new { x.TenantId, x.Fuente });
        });

        // ---- Conciliacion DIAN de compras (modulo Automatizaciones) ----

        modelBuilder.Entity<ConciliacionDianDocumento>(b =>
        {
            b.Property(x => x.Consecutivo).HasMaxLength(40).IsRequired();
            b.Property(x => x.Estado).HasMaxLength(20).IsRequired();
            // Un documento CCD por tenant y periodo (reemplaza el unico por SUCURSAL+ANIO+MES del molde).
            b.HasIndex(x => new { x.TenantId, x.Anio, x.Mes }).IsUnique();
            b.HasIndex(x => new { x.TenantId, x.Consecutivo }).IsUnique();
        });

        modelBuilder.Entity<ConciliacionDianRenglon>(b =>
        {
            b.Property(x => x.Estado).HasConversion<int>();
            // Origen del renglon (DIAN=0 / NEWTON=1). Default 0: las filas existentes nacen como DIAN.
            b.Property(x => x.Origen).HasConversion<int>().HasDefaultValue(OrigenRenglonConciliacionDian.Dian);
            b.Property(x => x.Cufe).HasMaxLength(120).IsRequired();
            b.Property(x => x.TipoDocDian).HasMaxLength(60);
            b.Property(x => x.NombreProveedor).HasMaxLength(250);
            b.Property(x => x.NitProveedor).HasMaxLength(40);
            b.Property(x => x.NumFacturaProveedor).HasMaxLength(80);
            b.Property(x => x.NumFacturaSoldarco).HasMaxLength(80);
            b.Property(x => x.OrdenCompraSoldarco).HasMaxLength(80);
            b.Property(x => x.TipoPago).HasMaxLength(60);
            b.Property(x => x.RutEscaneado).HasMaxLength(200);
            foreach (var money in new[] { nameof(ConciliacionDianRenglon.SubtotalBruto), nameof(ConciliacionDianRenglon.DescuentoComercial),
                nameof(ConciliacionDianRenglon.SubtotalNeto), nameof(ConciliacionDianRenglon.IvaDescontable),
                nameof(ConciliacionDianRenglon.TotalAntesRetenciones), nameof(ConciliacionDianRenglon.RetRetefuente),
                nameof(ConciliacionDianRenglon.RetIca), nameof(ConciliacionDianRenglon.TotalFactura) })
            {
                b.Property(money).HasPrecision(18, 2);
            }
            // FK al CCD. Restrict: el borrado del encabezado lo maneja el servicio (evita cascada implicita).
            b.HasOne(x => x.Documento).WithMany(d => d.Renglones)
                .HasForeignKey(x => x.DocumentoId).OnDelete(DeleteBehavior.Restrict);
            // Flag de devuelto/rechazado al conciliador: default false (las filas existentes nacen no rechazadas).
            b.Property(x => x.Rechazado).HasDefaultValue(false);
            b.HasIndex(x => new { x.TenantId, x.DocumentoId, x.Estado });
            // Ingesta idempotente del bot: no duplicar la misma factura (CUFE) en el mismo documento.
            b.HasIndex(x => new { x.TenantId, x.DocumentoId, x.Cufe }).IsUnique();
        });

        modelBuilder.Entity<ConciliacionDianBotDummy>(b =>
        {
            b.Property(x => x.Cufe).HasMaxLength(120).IsRequired();
            b.Property(x => x.TipoDoc).HasMaxLength(60);
            b.Property(x => x.NombreEmisor).HasMaxLength(250);
            b.Property(x => x.NitEmisor).HasMaxLength(40);
            b.Property(x => x.PrefijoFolio).HasMaxLength(80);
            b.Property(x => x.IdCompra).HasMaxLength(80);
            b.Property(x => x.TipoPago).HasMaxLength(60);
            b.Property(x => x.ProveedorTecnologico).HasMaxLength(120);
            foreach (var money in new[] { nameof(ConciliacionDianBotDummy.SubtotalBruto), nameof(ConciliacionDianBotDummy.DescuentoComercial),
                nameof(ConciliacionDianBotDummy.Subtotal), nameof(ConciliacionDianBotDummy.Iva),
                nameof(ConciliacionDianBotDummy.TotalAntesRet), nameof(ConciliacionDianBotDummy.RetencionFuente),
                nameof(ConciliacionDianBotDummy.RetencionIca), nameof(ConciliacionDianBotDummy.Total) })
            {
                b.Property(money).HasPrecision(18, 2);
            }
            b.HasIndex(x => new { x.TenantId, x.Cufe }).IsUnique();
        });

        modelBuilder.Entity<ConciliacionDianNewtonDummy>(b =>
        {
            b.Property(x => x.Cufe).HasMaxLength(120).IsRequired();
            b.Property(x => x.GuidPdf).HasMaxLength(200);
            b.Property(x => x.EventId).HasMaxLength(120);
            // Datos de negocio (para materializar fantasmas y acotar por periodo). Default "" / 0.
            b.Property(x => x.TipoDoc).HasMaxLength(60);
            b.Property(x => x.NombreEmisor).HasMaxLength(250);
            b.Property(x => x.NitEmisor).HasMaxLength(40);
            b.Property(x => x.NumeroFactura).HasMaxLength(80);
            b.Property(x => x.TipoPago).HasMaxLength(60);
            foreach (var money in new[] { nameof(ConciliacionDianNewtonDummy.SubtotalBruto), nameof(ConciliacionDianNewtonDummy.DescuentoComercial),
                nameof(ConciliacionDianNewtonDummy.SubtotalNeto), nameof(ConciliacionDianNewtonDummy.Iva),
                nameof(ConciliacionDianNewtonDummy.TotalAntesRet), nameof(ConciliacionDianNewtonDummy.RetencionFuente),
                nameof(ConciliacionDianNewtonDummy.RetencionIca), nameof(ConciliacionDianNewtonDummy.Total) })
            {
                b.Property(money).HasPrecision(18, 2);
            }
            b.HasIndex(x => new { x.TenantId, x.Cufe }).IsUnique();
        });

        modelBuilder.Entity<ConciliacionDianErpRefDummy>(b =>
        {
            b.Property(x => x.Referencia).HasMaxLength(80).IsRequired();
            b.Property(x => x.DocumentoInterno).HasMaxLength(80);
            b.HasIndex(x => new { x.TenantId, x.Referencia });
        });

        modelBuilder.Entity<UserTablePreference>(b =>
        {
            b.Property(x => x.TableKey).HasMaxLength(80).IsRequired();
            // Contenido como jsonb (PostgreSQL) / nvarchar(max) (SQL Server): flexible, evoluciona sin migraciones.
            b.Property(x => x.PreferencesJson).HasColumnType(jsonColumnType).IsRequired();
            // Una preferencia por (tenant, usuario, tabla).
            b.HasIndex(x => new { x.TenantId, x.UserId, x.TableKey }).IsUnique();
        });

        modelBuilder.Entity<SavedFilter>(b =>
        {
            b.Property(x => x.Module).HasMaxLength(60).IsRequired();
            b.Property(x => x.Name).HasMaxLength(120).IsRequired();
            b.Property(x => x.CreatedByName).HasMaxLength(160);
            // Arbol de condiciones como jsonb (PostgreSQL) / nvarchar(max) (SQL Server).
            b.Property(x => x.DefinitionJson).HasColumnType(jsonColumnType).IsRequired();
            // Un filtro por (tenant, modulo, nombre): "Guardar" con nombre existente reemplaza.
            b.HasIndex(x => new { x.TenantId, x.Module, x.Name }).IsUnique();
        });

        modelBuilder.Entity<ConciliacionRule>(b =>
        {
            b.Property(x => x.Name).HasMaxLength(150).IsRequired();
            b.Property(x => x.Kind).HasMaxLength(20).IsRequired();
            b.Property(x => x.DefinitionJson).HasColumnType(jsonColumnType).IsRequired();
            // Un juego por tenant; se ejecutan en SortOrder.
            b.HasIndex(x => new { x.TenantId, x.SortOrder });
        });

        modelBuilder.Entity<ConciliacionFieldDefinition>(b =>
        {
            b.Property(x => x.FieldKey).HasMaxLength(60).IsRequired();
            b.Property(x => x.Label).HasMaxLength(150).IsRequired();
            b.Property(x => x.Type).HasMaxLength(20).IsRequired();
            b.Property(x => x.OptionsJson).HasColumnType(jsonColumnType);
            b.Property(x => x.Description).HasMaxLength(300);
            b.Property(x => x.ShowInFilter).HasDefaultValue(true);
            b.Property(x => x.UniqueValue).HasDefaultValue(false);
            // Una definicion por (tenant, clave).
            b.HasIndex(x => new { x.TenantId, x.FieldKey }).IsUnique();
        });

        modelBuilder.Entity<ConciliacionFieldValue>(b =>
        {
            b.Property(x => x.Value).HasMaxLength(2000);
            b.HasOne(x => x.Renglon).WithMany().HasForeignKey(x => x.RenglonId).OnDelete(DeleteBehavior.Cascade);
            b.HasOne(x => x.FieldDefinition).WithMany().HasForeignKey(x => x.FieldDefinitionId).OnDelete(DeleteBehavior.Cascade);
            // Un valor por (renglon, campo). Busqueda tipica: todos los valores de un renglon.
            b.HasIndex(x => new { x.TenantId, x.RenglonId, x.FieldDefinitionId }).IsUnique();
        });

        // Historial de asignaciones del renglon (append-only): cuenta veces direccionado + quienes/cuando + rechazos.
        modelBuilder.Entity<ConciliacionDianAsignacion>(b =>
        {
            b.Property(x => x.Accion).HasConversion<int>();
            b.Property(x => x.TaskNumber).HasMaxLength(40);
            b.HasOne(x => x.Renglon).WithMany().HasForeignKey(x => x.RenglonId).OnDelete(DeleteBehavior.Cascade);
            // Busqueda tipica: todos los eventos de un renglon (o de un conjunto de renglones) por fecha.
            b.HasIndex(x => new { x.TenantId, x.RenglonId });
        });

        // Campos dinamicos de Requerimientos (Ola 12): definicion por tenant + ambito, valores por dueno (EAV).
        modelBuilder.Entity<RequerimientoFieldDefinition>(b =>
        {
            b.Property(x => x.FieldKey).HasMaxLength(60).IsRequired();
            b.Property(x => x.Label).HasMaxLength(150).IsRequired();
            b.Property(x => x.Scope).HasMaxLength(10).IsRequired();
            b.Property(x => x.Type).HasMaxLength(20).IsRequired();
            b.Property(x => x.OptionsJson).HasColumnType(jsonColumnType);
            b.Property(x => x.Description).HasMaxLength(300);
            b.Property(x => x.ShowInFilter).HasDefaultValue(true);
            // Una definicion por (tenant, ambito, clave).
            b.HasIndex(x => new { x.TenantId, x.Scope, x.FieldKey }).IsUnique();
        });

        modelBuilder.Entity<RequerimientoFieldValue>(b =>
        {
            b.Property(x => x.Value).HasMaxLength(2000);
            b.HasOne(x => x.FieldDefinition).WithMany().HasForeignKey(x => x.FieldDefinitionId).OnDelete(DeleteBehavior.Cascade);
            // Un valor por (dueno, campo). Busqueda tipica: todos los valores de un conjunto de duenos.
            b.HasIndex(x => new { x.TenantId, x.OwnerId, x.FieldDefinitionId }).IsUnique();
        });

        modelBuilder.Entity<StoredFile>(b =>
        {
            b.Property(x => x.Module).HasMaxLength(60).IsRequired();
            b.Property(x => x.Ref1).HasMaxLength(160);
            b.Property(x => x.Ref2).HasMaxLength(60);
            b.Property(x => x.FileName).HasMaxLength(260).IsRequired();
            b.Property(x => x.ContentType).HasMaxLength(160);
            b.Property(x => x.Extension).HasMaxLength(16);
            b.Property(x => x.BlobPath).HasMaxLength(512).IsRequired();
            b.Property(x => x.Provider).HasMaxLength(20).IsRequired();
            // Busqueda tipica: por modulo + referencia de negocio (p. ej. todos los archivos de un CUFE).
            b.HasIndex(x => new { x.TenantId, x.Module, x.Ref1 });
            // Idempotencia: no duplicar el mismo archivo logico (modulo + ref1 + ref2 + nombre) por tenant.
            b.HasIndex(x => new { x.TenantId, x.Module, x.Ref1, x.Ref2, x.FileName }).IsUnique();
        });

        // Analizador de documentos: una fila por PDF recibido. El binario vive en StoredFile (blob/disco);
        // aqui solo metadatos + estado. Tenant-scoped + soft-delete por el filtro global (reflexion).
        modelBuilder.Entity<DocumentoAnalisis>(b =>
        {
            b.Property(x => x.FileName).HasMaxLength(260).IsRequired();
            b.Property(x => x.Extension).HasMaxLength(16).IsRequired();
            b.Property(x => x.ContentType).HasMaxLength(160);
            b.Property(x => x.Estado).HasConversion<int>();
            b.Property(x => x.MotivoError).HasMaxLength(1000);
            // Resultado del analisis (fase 2).
            b.Property(x => x.Proveedor).HasConversion<int>();
            b.Property(x => x.Modelo).HasMaxLength(120);
            b.Property(x => x.ResultadoJson).HasColumnType(longTextColumnType);
            b.Property(x => x.PromptEnviado).HasColumnType(longTextColumnType);
            // Parrilla tipica: los documentos del tenant por lote, mas reciente primero.
            b.HasIndex(x => new { x.TenantId, x.LoteId });
            b.HasIndex(x => new { x.TenantId, x.StoredFileId });
        });

        // Config del Analizador: un prompt por (tenant, agente). Tenant-scoped; borrado real (no soft-delete).
        modelBuilder.Entity<DocumentoAnalisisAgentePrompt>(b =>
        {
            b.Property(x => x.PromptPrincipal).HasColumnType(longTextColumnType);
            // Un unico prompt de config por agente dentro del tenant.
            b.HasIndex(x => new { x.TenantId, x.AgentId }).IsUnique();
        });

        // ---- Modulo de Analisis (ADR-0158): libro -> hojas -> widgets. Tenant-scoped + soft-delete por
        // el filtro global (reflexion). FKs Restrict: los agregados nunca se borran en fisico (regla 5).
        modelBuilder.Entity<AnalisisLibro>(b =>
        {
            b.Property(x => x.Nombre).HasMaxLength(150).IsRequired();
            b.Property(x => x.Descripcion).HasMaxLength(1000);
            b.Property(x => x.Visibilidad).HasConversion<int>();
            b.Property(x => x.AllowedUserIdsJson).HasColumnType(longTextColumnType);
            b.Property(x => x.Version).IsConcurrencyToken();
            b.HasIndex(x => new { x.TenantId, x.Nombre });
        });

        modelBuilder.Entity<AnalisisHoja>(b =>
        {
            b.Property(x => x.Nombre).HasMaxLength(120).IsRequired();
            b.Property(x => x.FiltrosJson).HasColumnType(longTextColumnType);
            b.HasOne(x => x.Libro).WithMany(l => l.Hojas).HasForeignKey(x => x.LibroId).OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(x => new { x.TenantId, x.LibroId, x.Orden });
        });

        modelBuilder.Entity<AnalisisWidget>(b =>
        {
            b.Property(x => x.Tipo).HasConversion<int>();
            b.Property(x => x.Titulo).HasMaxLength(150).IsRequired();
            b.Property(x => x.SpecJson).HasColumnType(longTextColumnType);
            b.Property(x => x.IndicadorKey).HasMaxLength(120);
            b.Property(x => x.ConfigJson).HasColumnType(longTextColumnType);
            b.Property(x => x.ContextBindingsJson).HasColumnType(longTextColumnType);
            b.HasOne(x => x.Hoja).WithMany(h => h.Widgets).HasForeignKey(x => x.HojaId).OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(x => new { x.TenantId, x.HojaId, x.Orden });
        });

        modelBuilder.Entity<AnalisisLibroToken>(b =>
        {
            b.Property(x => x.TokenHash).HasMaxLength(64).IsRequired();
            b.Property(x => x.TokenProtected).HasMaxLength(1000);
            b.HasIndex(x => x.TokenHash).IsUnique();
            b.HasIndex(x => new { x.TenantId, x.LibroId });
            b.HasOne<AnalisisLibro>().WithMany().HasForeignKey(x => x.LibroId).OnDelete(DeleteBehavior.Restrict);
        });

        // ---- Modulo de Agendas (ADR-0165): tipo de recurso -> recurso -> vigencias (copias de una agenda base)
        // -> franjas; novedades por recurso. Tenant-scoped + soft-delete por el filtro global (reflexion). FKs
        // Restrict en los agregados (regla 5); las franjas son hijas sin identidad propia y se reemplazan en
        // bloque dentro de una transaccion (Cascade solo hacia ellas).
        modelBuilder.Entity<AgendaTipoRecurso>(b =>
        {
            b.Property(x => x.Nombre).HasMaxLength(80).IsRequired();
            b.Property(x => x.Icono).HasMaxLength(30).IsRequired();
            b.Property(x => x.Color).HasMaxLength(20).IsRequired();
            b.HasIndex(x => new { x.TenantId, x.Nombre });
        });

        modelBuilder.Entity<AgendaRecurso>(b =>
        {
            b.Property(x => x.Nombre).HasMaxLength(150).IsRequired();
            b.Property(x => x.Descripcion).HasMaxLength(500);
            b.Property(x => x.Version).IsConcurrencyToken();
            b.HasOne(x => x.TipoRecurso).WithMany().HasForeignKey(x => x.TipoRecursoId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne<Entidad>().WithMany().HasForeignKey(x => x.SedeId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne<TenantUser>().WithMany().HasForeignKey(x => x.TenantUserId).OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(x => new { x.TenantId, x.Nombre });
            b.HasIndex(x => new { x.TenantId, x.TipoRecursoId });
        });

        modelBuilder.Entity<AgendaPlantilla>(b =>
        {
            b.Property(x => x.Nombre).HasMaxLength(120).IsRequired();
            b.Property(x => x.Descripcion).HasMaxLength(300);
            b.Property(x => x.Version).IsConcurrencyToken();
            b.HasIndex(x => new { x.TenantId, x.Nombre });
        });

        modelBuilder.Entity<AgendaPlantillaFranja>(b =>
        {
            b.Property(x => x.DiaSemana).HasConversion<int>();
            b.HasOne(x => x.Plantilla).WithMany(p => p.Franjas).HasForeignKey(x => x.PlantillaId).OnDelete(DeleteBehavior.Cascade);
            b.HasIndex(x => new { x.TenantId, x.PlantillaId, x.DiaSemana });
        });

        modelBuilder.Entity<AgendaRecursoVigencia>(b =>
        {
            b.Property(x => x.Nombre).HasMaxLength(120).IsRequired();
            b.HasOne(x => x.Recurso).WithMany(r => r.Vigencias).HasForeignKey(x => x.RecursoId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne<AgendaPlantilla>().WithMany().HasForeignKey(x => x.PlantillaOrigenId).OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(x => new { x.TenantId, x.RecursoId, x.VigenteDesde });
        });

        modelBuilder.Entity<AgendaRecursoFranja>(b =>
        {
            b.Property(x => x.DiaSemana).HasConversion<int>();
            b.HasOne(x => x.Vigencia).WithMany(v => v.Franjas).HasForeignKey(x => x.VigenciaId).OnDelete(DeleteBehavior.Cascade);
            b.HasIndex(x => new { x.TenantId, x.VigenciaId, x.DiaSemana });
        });

        modelBuilder.Entity<AgendaNovedad>(b =>
        {
            b.Property(x => x.Nota).HasMaxLength(300);
            b.HasOne(x => x.Recurso).WithMany().HasForeignKey(x => x.RecursoId).OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(x => new { x.TenantId, x.RecursoId, x.FechaDesde });
        });

        // Agendas olas 3 y 4 (ADR-0165): servicio -> requisitos; turno -> recursos ocupados.
        modelBuilder.Entity<AgendaServicio>(b =>
        {
            b.Property(x => x.Nombre).HasMaxLength(150).IsRequired();
            b.Property(x => x.Descripcion).HasMaxLength(500);
            b.Property(x => x.Version).IsConcurrencyToken();
            b.HasOne<ActividadSubcategoria>().WithMany().HasForeignKey(x => x.ConceptoId).OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(x => new { x.TenantId, x.Nombre });
        });

        modelBuilder.Entity<AgendaServicioRequisito>(b =>
        {
            b.Property(x => x.Nombre).HasMaxLength(80).IsRequired();
            b.Property(x => x.RecursoIdsJson).HasColumnType(longTextColumnType).IsRequired();
            b.HasOne(x => x.Servicio).WithMany(s => s.Requisitos).HasForeignKey(x => x.ServicioId).OnDelete(DeleteBehavior.Cascade);
            b.HasIndex(x => new { x.TenantId, x.ServicioId, x.Orden });
        });

        modelBuilder.Entity<AgendaTurno>(b =>
        {
            b.Property(x => x.ClienteNombre).HasMaxLength(150).IsRequired();
            b.Property(x => x.ClienteTelefono).HasMaxLength(40);
            b.Property(x => x.Nota).HasMaxLength(500);
            b.Property(x => x.Historial).HasColumnType(longTextColumnType);
            b.Property(x => x.Version).IsConcurrencyToken();
            b.HasOne(x => x.Servicio).WithMany().HasForeignKey(x => x.ServicioId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne<Tercero>().WithMany().HasForeignKey(x => x.TerceroId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne<TaskItem>().WithMany().HasForeignKey(x => x.TaskItemId).OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(x => new { x.TenantId, x.Fecha });
            b.HasIndex(x => new { x.TenantId, x.TerceroId });
            b.HasIndex(x => new { x.TenantId, x.ConversationId });
            b.HasIndex(x => new { x.TenantId, x.ServicioId, x.Fecha });
        });

        // Recordatorios de turnos (ADR-0167). El indice unico (regla, turno, inicio) garantiza que un mismo horario
        // nunca se recuerda dos veces, ni con dos workers ni con reintentos.
        modelBuilder.Entity<AgendaRecordatorioRegla>(b =>
        {
            b.Property(x => x.Nombre).HasMaxLength(120).IsRequired();
            b.Property(x => x.ServicioIdsJson).HasColumnType(longTextColumnType).IsRequired();
            b.Property(x => x.VariablesJson).HasColumnType(longTextColumnType).IsRequired();
            b.Property(x => x.Objetivo).HasMaxLength(1000);
            b.Property(x => x.Version).IsConcurrencyToken();
            b.HasOne<WhatsAppLine>().WithMany().HasForeignKey(x => x.WhatsAppLineId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne<WhatsAppTemplate>().WithMany().HasForeignKey(x => x.PlantillaId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne<AiAgent>().WithMany().HasForeignKey(x => x.AiAgentId).OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(x => new { x.TenantId, x.Activa });
        });

        modelBuilder.Entity<AgendaRecordatorioEnvio>(b =>
        {
            b.Property(x => x.Detalle).HasMaxLength(500);
            b.Property(x => x.ReferenciaExterna).HasMaxLength(200);
            b.HasOne<AgendaRecordatorioRegla>().WithMany().HasForeignKey(x => x.ReglaId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne<AgendaTurno>().WithMany().HasForeignKey(x => x.TurnoId).OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(x => new { x.TenantId, x.ReglaId, x.TurnoId, x.InicioTurnoUtc }).IsUnique();
            b.HasIndex(x => new { x.TenantId, x.ProcesadoUtc });
        });

        modelBuilder.Entity<AgendaTurnoRecurso>(b =>
        {
            b.Property(x => x.Requisito).HasMaxLength(80).IsRequired();
            b.HasOne(x => x.Turno).WithMany(t => t.Recursos).HasForeignKey(x => x.TurnoId).OnDelete(DeleteBehavior.Cascade);
            b.HasOne<AgendaRecurso>().WithMany().HasForeignKey(x => x.RecursoId).OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(x => new { x.TenantId, x.RecursoId, x.Fecha });
        });

        // Paquetes de un documento separado. Tenant-scoped + soft-delete por el filtro global (reflexion).
        modelBuilder.Entity<DocumentoAnalisisPaquete>(b =>
        {
            b.Property(x => x.NombreSugerido).HasMaxLength(260).IsRequired();
            b.Property(x => x.MetadataJson).HasColumnType(longTextColumnType);
            b.Property(x => x.DocumentosJson).HasColumnType(longTextColumnType);
            b.Property(x => x.RevisionEstado).HasConversion<int>();
            b.Property(x => x.RevisadoPor).HasMaxLength(200);
            // Listar los paquetes de un documento, en orden.
            b.HasIndex(x => new { x.TenantId, x.DocumentoAnalisisId, x.Orden });
        });

        // Config del Analizador: campos de metadata por tenant. Borrado real (no soft-delete), como el prompt.
        modelBuilder.Entity<DocumentoAnalisisMetadataCampo>(b =>
        {
            b.Property(x => x.Clave).HasMaxLength(80).IsRequired();
            b.Property(x => x.Etiqueta).HasMaxLength(160).IsRequired();
            b.Property(x => x.Tipo).HasMaxLength(20).IsRequired();
            b.Property(x => x.Descripcion).HasMaxLength(500);
            // Una clave unica de campo por tenant.
            b.HasIndex(x => new { x.TenantId, x.Clave }).IsUnique();
        });

        // ---- Requerimientos y Compras (Capa 10) ----

        modelBuilder.Entity<RequerimientoOrigen>(b =>
        {
            b.Property(x => x.Nombre).HasMaxLength(160).IsRequired();
            b.Property(x => x.Area).HasMaxLength(160);
            b.Property(x => x.TipoFuente).HasConversion<int>();
            b.HasIndex(x => new { x.TenantId, x.Nombre }).IsUnique();
        });

        modelBuilder.Entity<RequerimientoProveedorRegla>(b =>
        {
            b.Property(x => x.Dimension).HasConversion<int>();
            b.Property(x => x.ValorDimension).HasMaxLength(200).IsRequired();
            // Una regla por (tenant, dimension, valor, proveedor); evita duplicar la misma sugerencia.
            b.HasIndex(x => new { x.TenantId, x.Dimension, x.ValorDimension, x.ProveedorId }).IsUnique();
        });

        modelBuilder.Entity<RequerimientoCompra>(b =>
        {
            b.Property(x => x.Area).HasMaxLength(160);
            b.Property(x => x.Descripcion).HasMaxLength(400);
            b.Property(x => x.UnidadMedida).HasMaxLength(40);
            b.Property(x => x.ClaveAgrupacion).HasMaxLength(200);
            b.Property(x => x.Estado).HasConversion<int>();
            b.Property(x => x.Cantidad).HasPrecision(18, 4);
            b.HasOne(x => x.Origen).WithMany().HasForeignKey(x => x.OrigenId).OnDelete(DeleteBehavior.SetNull);
            // Soft-delete: nunca DELETE fisico. El filtro global excluye IsDeleted.
            b.Property(x => x.IsDeleted).HasDefaultValue(false);
            b.HasIndex(x => new { x.TenantId, x.Estado });
            b.HasIndex(x => new { x.TenantId, x.ClaveAgrupacion });
        });

        modelBuilder.Entity<RequerimientoCompraHijo>(b =>
        {
            b.Property(x => x.CaracteristicasDespacho).HasMaxLength(400);
            b.Property(x => x.TiempoEntrega).HasMaxLength(120);
            b.Property(x => x.Estado).HasConversion<int>();
            b.Property(x => x.Cantidad).HasPrecision(18, 4);
            b.Property(x => x.PrecioUnitario).HasPrecision(18, 4);
            b.Property(x => x.IvaPct).HasPrecision(5, 2);
            b.Property(x => x.DescuentoPct).HasPrecision(5, 2);
            b.Property(x => x.DescuentoValor).HasPrecision(18, 4);
            // FK al padre. Restrict: el borrado del padre lo maneja el servicio (sin cascada implicita).
            b.HasOne(x => x.Requerimiento).WithMany(r => r.Hijos)
                .HasForeignKey(x => x.RequerimientoId).OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(x => new { x.TenantId, x.RequerimientoId });
        });

        modelBuilder.Entity<RequerimientoCotizacion>(b =>
        {
            b.Property(x => x.ClaveProducto).HasMaxLength(200).IsRequired();
            b.Property(x => x.TiempoEntrega).HasMaxLength(120);
            b.Property(x => x.CaracteristicasDespacho).HasMaxLength(400);
            b.Property(x => x.CondicionesPago).HasMaxLength(200);
            b.Property(x => x.Notas).HasMaxLength(1000);
            b.Property(x => x.Fuente).HasConversion<int>();
            b.Property(x => x.PrecioUnitario).HasPrecision(18, 4);
            b.Property(x => x.IvaPct).HasPrecision(5, 2);
            b.Property(x => x.DescuentoPct).HasPrecision(5, 2);
            b.Property(x => x.DescuentoValor).HasPrecision(18, 4);
            // Busqueda tipica: las ofertas de un producto. Y una oferta por (tenant, producto, proveedor).
            b.HasIndex(x => new { x.TenantId, x.ClaveProducto });
            b.HasIndex(x => new { x.TenantId, x.ClaveProducto, x.ProveedorId }).IsUnique();
        });

        // ---- Solicitudes de Cotizacion (RFQ) (Ola A del proceso de cotizacion gobernado) ----

        modelBuilder.Entity<RequerimientoRfq>(b =>
        {
            b.Property(x => x.Numero).HasMaxLength(40).IsRequired();
            b.Property(x => x.Estado).HasConversion<int>();
            b.Property(x => x.SolicitanteNombre).HasMaxLength(200);
            b.Property(x => x.Notas).HasMaxLength(1000);
            b.Property(x => x.CondicionesJson).HasColumnType(jsonColumnType);
            b.HasIndex(x => new { x.TenantId, x.Numero }).IsUnique();
            b.HasIndex(x => new { x.TenantId, x.ProveedorId });
            b.HasIndex(x => new { x.TenantId, x.Estado });
        });

        modelBuilder.Entity<RequerimientoRfqLinea>(b =>
        {
            b.Property(x => x.ClaveProducto).HasMaxLength(200).IsRequired();
            b.Property(x => x.Descripcion).HasMaxLength(400);
            b.Property(x => x.UnidadMedida).HasMaxLength(40);
            b.Property(x => x.LeadTime).HasMaxLength(120);
            b.Property(x => x.Marca).HasMaxLength(160);
            b.Property(x => x.Nota).HasMaxLength(1000);
            b.Property(x => x.Cantidad).HasPrecision(18, 4);
            b.Property(x => x.PrecioUnitario).HasPrecision(18, 4);
            b.Property(x => x.Disponibilidad).HasMaxLength(20);
            b.Property(x => x.ModoEntrega).HasMaxLength(20);
            b.Property(x => x.CantidadOfrecida).HasPrecision(18, 4);
            b.Property(x => x.IvaPct).HasPrecision(9, 4);
            b.Property(x => x.FleteMonto).HasPrecision(18, 4);
            // Borrar la RFQ arrastra sus lineas (agregado). El vinculo al hijo es por Id (sin FK con cascada).
            b.HasOne(x => x.Rfq).WithMany(r => r.Lineas)
                .HasForeignKey(x => x.RfqId).OnDelete(DeleteBehavior.Cascade);
            b.HasIndex(x => new { x.TenantId, x.RfqId });
            b.HasIndex(x => new { x.TenantId, x.RequerimientoCompraHijoId });
        });

        modelBuilder.Entity<RequerimientoRfqToken>(b =>
        {
            // Secreto del portal publico del proveedor: unico y consultable sin tenant (IgnoreQueryFilters) en la
            // validacion anonima, igual que WorkflowDecisionToken. Ligado a la tarea portadora por id (sin FK).
            b.Property(x => x.Token).HasMaxLength(80).IsRequired();
            b.HasIndex(x => x.Token).IsUnique();
            b.HasIndex(x => new { x.TenantId, x.TaskItemId });
        });

        // ---- Disenador de acciones por filtro de contactos (ADR-0056, Fase 1) ----

        modelBuilder.Entity<ContactWorkflow>(b =>
        {
            b.Property(x => x.Nombre).HasMaxLength(150).IsRequired();
            // Concurrencia optimista portable (ADR-0013), igual que ScheduledJob/TaskItem.
            b.Property(x => x.Version).IsConcurrencyToken();
            // Vinculo FORMAL 1:1 con el filtro: indice unico. Restrict (el borrado del filtro lo
            // maneja el servicio; no queremos cascada multiple hacia pasos/ventanas en SQL Server).
            b.HasOne(x => x.TerceroFiltro).WithMany()
                .HasForeignKey(x => x.TerceroFiltroId).OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(x => new { x.TenantId, x.TerceroFiltroId }).IsUnique();
        });

        modelBuilder.Entity<ContactWorkflowStep>(b =>
        {
            b.Property(x => x.Label).HasMaxLength(120).IsRequired();
            // Params propios del tipo Llamada: jsonb en PG, nvarchar(max) en SQL Server (DAL dual).
            b.Property(x => x.ParamsJson).HasColumnType(jsonColumnType);
            // Los pasos cuelgan del workflow: cascada al borrar la cabecera.
            b.HasOne(x => x.ContactWorkflow).WithMany(x => x.Steps)
                .HasForeignKey(x => x.ContactWorkflowId).OnDelete(DeleteBehavior.Cascade);
            b.HasIndex(x => new { x.ContactWorkflowId, x.Orden });
            // Ritmo de la accion (ADR-0256): las filas existentes quedan en "cada dia", el comportamiento historico.
            b.Property(x => x.RepeatMode).HasDefaultValue(ContactRepeatMode.Daily);
        });

        modelBuilder.Entity<ContactWorkflowSchedule>(b =>
        {
            b.Property(x => x.ActiveDays).HasMaxLength(40).IsRequired();
            b.Property(x => x.TemplateId).HasMaxLength(120);
            // Las ventanas cuelgan del paso: cascada al borrar el paso.
            b.HasOne(x => x.ContactWorkflowStep).WithMany(x => x.Schedules)
                .HasForeignKey(x => x.ContactWorkflowStepId).OnDelete(DeleteBehavior.Cascade);
            b.HasIndex(x => x.ContactWorkflowStepId);
        });

        modelBuilder.Entity<ContactWorkflowRun>(b =>
        {
            b.Property(x => x.Channel).HasMaxLength(40).IsRequired();
            b.Property(x => x.ExternalRef).HasMaxLength(200);
            b.Property(x => x.Error).HasMaxLength(600);
            // Estado real de entrega del correo (ADR-0188); default None para las filas existentes.
            b.Property(x => x.DeliveryStatus).HasDefaultValue(EmailDeliveryStatus.None);
            b.Property(x => x.DeliveryDetail).HasMaxLength(300);
            // Reintento sobre la misma fila: default 1 para las filas existentes; token de concurrencia para
            // que dos instancias del worker no reintenten (ni envien) dos veces el mismo contacto.
            b.Property(x => x.Attempts).HasDefaultValue(1).IsConcurrencyToken();
            // UNICA FK dura: al paso, con cascada. La ventana y el contacto se guardan como Guid planos
            // (sin navegacion) para no bloquear el reemplazo fisico de pasos/ventanas al re-guardar el
            // disenador, ni arrastrar cascadas multiples en SQL Server (misma filosofia que ScheduledJobRun).
            b.HasOne(x => x.ContactWorkflowStep).WithMany()
                .HasForeignKey(x => x.ContactWorkflowStepId).OnDelete(DeleteBehavior.Cascade);
            // IDEMPOTENCIA/dedupe: un (paso, ventana, contacto) en un dia = un solo disparo. Si dos
            // instancias del worker corren a la vez, la segunda choca contra este indice y su insercion
            // se descarta (no es error). La "ventana" es (ScheduleId + WindowDate en zona del tenant).
            b.HasIndex(x => new { x.TenantId, x.ContactWorkflowStepId, x.ContactWorkflowScheduleId, x.TerceroId, x.WindowDate })
                .IsUnique();
            // Consulta del rate-gate: ultimo disparo por ventana (RepeatEvery).
            b.HasIndex(x => new { x.TenantId, x.ContactWorkflowScheduleId, x.WindowDate });
        });

        // ---- Inventarios (grupo Sistema - Inventarios) ----
        // Catalogos normalizados: nombre unico por tenant; FKs de catalogo NO ACTION (Restrict)
        // para evitar rutas multiples de cascada en SQL Server. Los items no se borran
        // fisicamente (IsActive); las imagenes y el stock viven y mueren con el item (cascade).

        modelBuilder.Entity<Warehouse>(b =>
        {
            b.Property(x => x.Name).HasMaxLength(150).IsRequired();
            b.Property(x => x.Description).HasMaxLength(600);
            b.Property(x => x.City).HasMaxLength(120).IsRequired();
            b.Property(x => x.Address).HasMaxLength(300);
            b.Property(x => x.Phone).HasMaxLength(80);
            b.HasIndex(x => new { x.TenantId, x.Name }).IsUnique();
            b.HasIndex(x => new { x.TenantId, x.IsActive, x.SortOrder });
        });

        modelBuilder.Entity<Brand>(b =>
        {
            b.Property(x => x.Name).HasMaxLength(150).IsRequired();
            b.Property(x => x.Description).HasMaxLength(600);
            b.HasIndex(x => new { x.TenantId, x.Name }).IsUnique();
            b.HasIndex(x => new { x.TenantId, x.IsActive, x.SortOrder });
        });

        // Catalogos configurables del modulo de actividades (000621/000653/000690). Mismo patron
        // que los catalogos de inventario: nombre unico por tenant, color, activo y orden.
        modelBuilder.Entity<ActivityPriority>(b =>
        {
            b.Property(x => x.Name).HasMaxLength(120).IsRequired();
            b.Property(x => x.Description).HasMaxLength(600);
            b.Property(x => x.Color).HasMaxLength(20);
            b.Property(x => x.MappedPriority).HasConversion<string>().HasMaxLength(20);
            b.HasIndex(x => new { x.TenantId, x.Name }).IsUnique();
            b.HasIndex(x => new { x.TenantId, x.IsActive, x.SortOrder });
        });
        modelBuilder.Entity<ActivityState>(b =>
        {
            b.Property(x => x.Name).HasMaxLength(120).IsRequired();
            b.Property(x => x.Description).HasMaxLength(600);
            b.Property(x => x.Color).HasMaxLength(20);
            b.HasIndex(x => new { x.TenantId, x.Name }).IsUnique();
            b.HasIndex(x => new { x.TenantId, x.IsActive, x.SortOrder });
        });
        modelBuilder.Entity<ProjectType>(b =>
        {
            b.Property(x => x.Name).HasMaxLength(120).IsRequired();
            b.Property(x => x.Description).HasMaxLength(600);
            b.Property(x => x.Color).HasMaxLength(20);
            b.HasIndex(x => new { x.TenantId, x.Name }).IsUnique();
            b.HasIndex(x => new { x.TenantId, x.IsActive, x.SortOrder });
        });

        modelBuilder.Entity<ItemGroup>(b =>
        {
            b.Property(x => x.Name).HasMaxLength(150).IsRequired();
            b.Property(x => x.Description).HasMaxLength(600);
            b.HasIndex(x => new { x.TenantId, x.Name }).IsUnique();
            b.HasIndex(x => new { x.TenantId, x.IsActive, x.SortOrder });
        });

        modelBuilder.Entity<ItemSubgroup>(b =>
        {
            b.Property(x => x.Name).HasMaxLength(150).IsRequired();
            b.Property(x => x.Description).HasMaxLength(600);
            // NO ACTION: un grupo con subgrupos no se borra por cascada (se archiva).
            b.HasOne(x => x.Group).WithMany()
                .HasForeignKey(x => x.GroupId).OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(x => new { x.TenantId, x.Name }).IsUnique();
            b.HasIndex(x => new { x.TenantId, x.GroupId });
            b.HasIndex(x => new { x.TenantId, x.IsActive, x.SortOrder });
        });

        modelBuilder.Entity<ItemType>(b =>
        {
            b.Property(x => x.Name).HasMaxLength(150).IsRequired();
            b.Property(x => x.Description).HasMaxLength(600);
            b.HasIndex(x => new { x.TenantId, x.Name }).IsUnique();
            b.HasIndex(x => new { x.TenantId, x.IsActive, x.SortOrder });
        });

        modelBuilder.Entity<Item>(b =>
        {
            b.Property(x => x.Sku).HasMaxLength(80);
            b.Property(x => x.Name).HasMaxLength(200).IsRequired();
            b.Property(x => x.Description).HasMaxLength(2000);
            b.Property(x => x.Specifications).HasColumnType(longTextColumnType);
            b.Property(x => x.Price).HasPrecision(14, 2);
            b.Property(x => x.IvaRate).HasPrecision(5, 2);
            b.Property(x => x.FieldValuesJson).HasColumnType(jsonColumnType);
            // "Datos tienda": pares etiqueta/valor ad-hoc del propio item (jsonb en PG / nvarchar(max) en SQL Server).
            b.Property(x => x.DatosTiendaJson).HasColumnType(jsonColumnType);
            // Catalogos normalizados: todas las FKs NO ACTION (Restrict = NO ACTION en ambos
            // motores). Borrar/archivar un catalogo nunca arrastra items por cascada.
            b.HasOne(x => x.Brand).WithMany()
                .HasForeignKey(x => x.BrandId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne(x => x.Group).WithMany()
                .HasForeignKey(x => x.GroupId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne(x => x.Subgroup).WithMany()
                .HasForeignKey(x => x.SubgroupId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne(x => x.ItemType).WithMany()
                .HasForeignKey(x => x.ItemTypeId).OnDelete(DeleteBehavior.Restrict);
            // SKU unico por tenant cuando no esta vacio (indice filtrado; el servicio valida el
            // duplicado con mensaje claro, el indice es la defensa en profundidad).
            b.HasIndex(x => new { x.TenantId, x.Sku }).IsUnique()
                .HasFilter(isNpgsql ? "sku IS NOT NULL" : "[sku] IS NOT NULL");
            b.HasIndex(x => new { x.TenantId, x.IsActive });
            b.HasIndex(x => new { x.TenantId, x.BrandId });
            b.HasIndex(x => new { x.TenantId, x.GroupId });
            b.HasIndex(x => new { x.TenantId, x.ItemTypeId });
        });

        modelBuilder.Entity<ItemImage>(b =>
        {
            b.Property(x => x.Url).HasMaxLength(500).IsRequired();
            b.Property(x => x.FileName).HasMaxLength(255);
            b.Property(x => x.Texto).HasMaxLength(200);
            // La imagen vive y muere con el item.
            b.HasOne(x => x.Item).WithMany()
                .HasForeignKey(x => x.ItemId).OnDelete(DeleteBehavior.Cascade);
            b.HasIndex(x => new { x.TenantId, x.ItemId, x.SortOrder });
        });

        // Campos configurables del item POR tipo (000066). Calcado de TerceroFieldDefinition,
        // agrupando por ItemType en vez de por ficha. FK al tipo NO ACTION (Restrict): borrar el
        // catalogo de tipo no arrastra sus definiciones por cascada. FieldKey unico por (tenant, tipo).
        modelBuilder.Entity<ItemFieldDefinition>(b =>
        {
            b.Property(x => x.FieldKey).HasMaxLength(80).IsRequired();
            b.Property(x => x.Label).HasMaxLength(150).IsRequired();
            b.Property(x => x.Options).HasMaxLength(2000);
            b.Property(x => x.Description).HasMaxLength(600);
            b.Property(x => x.Formula).HasMaxLength(1000);
            b.Property(x => x.RepeatWithFieldKey).HasMaxLength(80);
            b.HasOne(x => x.ItemType).WithMany()
                .HasForeignKey(x => x.ItemTypeId).OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(x => new { x.TenantId, x.ItemTypeId, x.SortOrder });
            b.HasIndex(x => new { x.TenantId, x.ItemTypeId, x.FieldKey }).IsUnique();
        });

        // Configuracion de la entidad (000615). Entidad = agencia/area/sucursal del tenant; varias
        // por tenant, con identidad legal + ubicacion + config + logo + campos dinamicos. Codigo
        // unico por tenant; los valores de campos dinamicos van en FieldValuesJson (jsonb/nvarchar).
        modelBuilder.Entity<Entidad>(b =>
        {
            b.Property(x => x.Codigo).HasMaxLength(40).IsRequired();
            b.Property(x => x.Kind).HasMaxLength(20);
            b.Property(x => x.Nombre).HasMaxLength(250).IsRequired();
            b.Property(x => x.NombreComercial).HasMaxLength(250);
            b.Property(x => x.Sigla).HasMaxLength(60);
            b.Property(x => x.TipoEntidad).HasMaxLength(80);
            b.Property(x => x.TaxId).HasMaxLength(40);
            b.Property(x => x.TaxIdDv).HasMaxLength(5);
            b.Property(x => x.RepresentanteLegal).HasMaxLength(200);
            b.Property(x => x.NaturalezaJuridica).HasMaxLength(120);
            b.Property(x => x.Pais).HasMaxLength(80);
            b.Property(x => x.Departamento).HasMaxLength(120);
            b.Property(x => x.Ciudad).HasMaxLength(120);
            b.Property(x => x.Direccion).HasMaxLength(300);
            b.Property(x => x.Telefono).HasMaxLength(60);
            b.Property(x => x.Email).HasMaxLength(150);
            b.Property(x => x.Web).HasMaxLength(200);
            b.Property(x => x.ZonaHoraria).HasMaxLength(60);
            b.Property(x => x.Idioma).HasMaxLength(40);
            b.Property(x => x.Observaciones).HasMaxLength(2000);
            b.Property(x => x.LogoBase64).HasColumnType(longTextColumnType);
            b.Property(x => x.FieldValuesJson).HasColumnType(jsonColumnType);
            b.HasIndex(x => new { x.TenantId, x.IsArchived });
            b.HasIndex(x => new { x.TenantId, x.Codigo }).IsUnique();
        });

        // Campos dinamicos de la entidad, a nivel de tenant (aplican a todas las entidades).
        modelBuilder.Entity<EntidadFieldDefinition>(b =>
        {
            b.Property(x => x.FieldKey).HasMaxLength(80).IsRequired();
            b.Property(x => x.Label).HasMaxLength(150).IsRequired();
            b.Property(x => x.Options).HasMaxLength(2000);
            b.Property(x => x.Description).HasMaxLength(600);
            b.HasIndex(x => new { x.TenantId, x.SortOrder });
            b.HasIndex(x => new { x.TenantId, x.FieldKey }).IsUnique();
        });

        modelBuilder.Entity<ItemStock>(b =>
        {
            // Cascade hacia el item; NO ACTION hacia la bodega (una bodega con existencias no
            // se borra por cascada). En SQL Server la doble ruta item->stock y warehouse->stock
            // no aplica porque la FK de bodega es Restrict (una sola ruta de cascada).
            b.HasOne(x => x.Item).WithMany()
                .HasForeignKey(x => x.ItemId).OnDelete(DeleteBehavior.Cascade);
            b.HasOne(x => x.Warehouse).WithMany()
                .HasForeignKey(x => x.WarehouseId).OnDelete(DeleteBehavior.Restrict);
            // Una fila de stock por (item, bodega).
            b.HasIndex(x => new { x.ItemId, x.WarehouseId }).IsUnique();
            // Listado de stock por bodega (filtro de disponibles).
            b.HasIndex(x => new { x.TenantId, x.WarehouseId });
        });

        // ---- Contenedor de datos (un DataModel agrupa varias tablas EAV + config de importacion) ----
        // Cascadas recursivas PG-friendly: borrar un contenedor arrastra su arbol completo (tablas,
        // sub-tablas, columnas, filas, celdas, conectores, destino y procesos). Nota DAL-dual: las
        // cascadas auto-referenciales y multi-ruta son validas en PostgreSQL; el proveedor SQL
        // Server (backlog) requerira revisarlas (se documenta como deuda, igual que el resto del DAL dual).
        modelBuilder.Entity<DataModel>(b =>
        {
            b.Property(x => x.Name).HasMaxLength(200).IsRequired();
            b.Property(x => x.Description).HasMaxLength(1000);
            // Nombre de contenedor unico por tenant.
            b.HasIndex(x => new { x.TenantId, x.Name }).IsUnique();
        });

        // Relacion inter-tabla (arista del ER): entidad propia, ortogonal al tipo de columna.
        modelBuilder.Entity<DataModelRelation>(b =>
        {
            b.Property(x => x.Name).HasMaxLength(150);
            // Borrar el modelo borra sus relaciones.
            b.HasOne(x => x.Model).WithMany()
                .HasForeignKey(x => x.ModelId).OnDelete(DeleteBehavior.Cascade);
            // From/To -> tablas: Restrict (evita rutas de cascada multiple en SQL Server, error 1785;
            // el borrado de una tabla limpia primero sus relaciones a nivel de aplicacion, regla #5).
            b.HasOne(x => x.FromTable).WithMany()
                .HasForeignKey(x => x.FromTableId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne(x => x.ToTable).WithMany()
                .HasForeignKey(x => x.ToTableId).OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(x => x.ModelId);
            b.HasIndex(x => x.FromTableId);
            b.HasIndex(x => x.ToTableId);
            b.HasIndex(x => new { x.TenantId, x.ModelId });
        });

        // Vinculo dato-a-dato de una relacion (FASE 2 del rediseno de relaciones).
        modelBuilder.Entity<DataModelRelationLink>(b =>
        {
            // Borrar la arista borra sus vinculos (el esquema manda sobre el dato).
            b.HasOne(x => x.Relation).WithMany()
                .HasForeignKey(x => x.RelationId).OnDelete(DeleteBehavior.Cascade);
            // From/To -> filas: Restrict (evita rutas de cascada multiple en SQL Server, error 1785;
            // al borrar una fila el servicio limpia antes sus vinculos, regla #5 cascada diferida).
            b.HasOne(x => x.FromRow).WithMany()
                .HasForeignKey(x => x.FromRowId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne(x => x.ToRow).WithMany()
                .HasForeignKey(x => x.ToRowId).OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(x => x.RelationId);
            b.HasIndex(x => x.ToRowId);
            // Lectura tipica: los vinculos de una fila bajo una arista.
            b.HasIndex(x => new { x.RelationId, x.FromRowId });
            // Idempotencia: no se duplica el mismo vinculo.
            b.HasIndex(x => new { x.RelationId, x.FromRowId, x.ToRowId }).IsUnique();
            b.HasIndex(x => new { x.TenantId, x.RelationId });
        });

        modelBuilder.Entity<DataDestination>(b =>
        {
            b.Property(x => x.Host).HasMaxLength(255);
            b.Property(x => x.DatabaseName).HasMaxLength(150);
            b.Property(x => x.Username).HasMaxLength(150);
            b.Property(x => x.CredentialsEncrypted).HasColumnType(longTextColumnType);
            // 1:1 con el contenedor: borrar el contenedor borra su destino.
            b.HasOne(x => x.Model).WithMany()
                .HasForeignKey(x => x.ModelId).OnDelete(DeleteBehavior.Cascade);
            b.HasIndex(x => x.ModelId).IsUnique();
        });

        modelBuilder.Entity<DataContainer>(b =>
        {
            b.Property(x => x.Name).HasMaxLength(200).IsRequired();
            b.Property(x => x.Description).HasMaxLength(1000);
            b.Property(x => x.Tipo).HasConversion<string>().HasMaxLength(20).HasDefaultValue(DataContainerTipo.Normal);
            // Tabla -> contenedor (modelo): borrar el contenedor borra sus tablas.
            b.HasOne(x => x.Model).WithMany(x => x.Tables)
                .HasForeignKey(x => x.ModelId).OnDelete(DeleteBehavior.Cascade);
            // Arbol de sub-tablas (matrices anidadas): al borrar el padre se borran las hijas.
            // DAL-dual: la auto-referencia con cascada es un ciclo prohibido en SQL Server (error 1785);
            // ahi se usa Restrict y el borrado del arbol lo hace la aplicacion (regla #5, cascada diferida).
            b.HasOne(x => x.ParentContainer).WithMany()
                .HasForeignKey(x => x.ParentContainerId)
                .OnDelete(isNpgsql ? DeleteBehavior.Cascade : DeleteBehavior.Restrict);
            // Nombre de tabla unico DENTRO del contenedor (modelo).
            b.HasIndex(x => new { x.ModelId, x.Name }).IsUnique()
                .HasFilter(isNpgsql ? "model_id IS NOT NULL AND parent_container_id IS NULL" : "[model_id] IS NOT NULL AND [parent_container_id] IS NULL");
            b.HasIndex(x => new { x.TenantId, x.ModelId });
            b.HasIndex(x => new { x.TenantId, x.ParentContainerId });
            // Tabla DERIVADA -> tabla origen (ADR-0127). Restrict en AMBOS motores a proposito: el
            // origen no se borra mientras tenga derivadas (el servicio lo explica), y asi no se suma
            // otra ruta de cascada auto-referenciada (SQL Server error 1785). Borrar la derivada no
            // toca al origen.
            b.HasOne(x => x.DerivedFromContainer).WithMany()
                .HasForeignKey(x => x.DerivedFromContainerId)
                .OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(x => new { x.TenantId, x.DerivedFromContainerId });

            // ---- Publicacion como modulo del menu ----
            b.Property(x => x.ModuleRoute).HasMaxLength(160);
            b.Property(x => x.ModuleIcon).HasMaxLength(60);
            b.Property(x => x.ListColumnsJson).HasColumnType(jsonColumnType);
            b.Property(x => x.FilterColumnsJson).HasColumnType(jsonColumnType);
            // Despublicar/borrar el nodo de menu NO debe borrar la tabla ni sus datos: SetNull.
            b.HasOne(x => x.MenuNode).WithMany()
                .HasForeignKey(x => x.MenuNodeId).OnDelete(DeleteBehavior.SetNull);
            // La ruta es la CLAVE del modulo en la matriz de roles: unica por tenant entre las publicadas.
            b.HasIndex(x => new { x.TenantId, x.ModuleRoute }).IsUnique()
                .HasFilter(isNpgsql ? "module_route IS NOT NULL" : "[module_route] IS NOT NULL");
        });

        modelBuilder.Entity<DataContainerColumn>(b =>
        {
            b.Property(x => x.Name).HasMaxLength(150).IsRequired();
            b.Property(x => x.Description).HasMaxLength(600);
            b.HasOne(x => x.Container).WithMany(x => x.Columns)
                .HasForeignKey(x => x.ContainerId).OnDelete(DeleteBehavior.Cascade);
            // Campo Submodel -> contenedor hijo: borrar el campo borra la sub-tabla anidada.
            // DAL-dual: en SQL Server esta ruta hacia data_containers se suma a la del padre y forma
            // una ruta de cascada multiple (error 1785) -> Restrict; el borrado lo hace la aplicacion.
            b.HasOne(x => x.ChildContainer).WithMany()
                .HasForeignKey(x => x.ChildContainerId)
                .OnDelete(isNpgsql ? DeleteBehavior.Cascade : DeleteBehavior.Restrict);
            b.HasIndex(x => new { x.ContainerId, x.Name }).IsUnique();
            b.HasIndex(x => new { x.TenantId, x.ContainerId, x.SortOrder });
        });

        modelBuilder.Entity<DataContainerRow>(b =>
        {
            b.HasOne(x => x.Container).WithMany(x => x.Rows)
                .HasForeignKey(x => x.ContainerId).OnDelete(DeleteBehavior.Cascade);
            // Arbol de filas: borrar la fila padre borra las filas hijas de sus sub-tablas.
            // DAL-dual: auto-referencia con cascada = ciclo prohibido en SQL Server -> Restrict.
            b.HasOne(x => x.ParentRow).WithMany()
                .HasForeignKey(x => x.ParentRowId)
                .OnDelete(isNpgsql ? DeleteBehavior.Cascade : DeleteBehavior.Restrict);
            b.HasIndex(x => new { x.TenantId, x.ContainerId, x.CreatedAt });
            b.HasIndex(x => new { x.ParentRowId, x.ParentFieldId });
        });

        modelBuilder.Entity<DataContainerCell>(b =>
        {
            b.Property(x => x.Value).HasColumnType(longTextColumnType);
            b.HasOne(x => x.Row).WithMany(x => x.Cells)
                .HasForeignKey(x => x.RowId).OnDelete(DeleteBehavior.Cascade);
            // DAL-dual: la celda ya cae por su fila (arriba); la 2a ruta por columna es multi-cascada
            // en SQL Server (error 1785) -> Restrict alli. En PG se conserva la cascada por columna.
            b.HasOne(x => x.Column).WithMany()
                .HasForeignKey(x => x.ColumnId)
                .OnDelete(isNpgsql ? DeleteBehavior.Cascade : DeleteBehavior.Restrict);
            // Una celda por (fila, columna).
            b.HasIndex(x => new { x.RowId, x.ColumnId }).IsUnique();
        });

        modelBuilder.Entity<DataContainerLink>(b =>
        {
            // Vinculo N:N. Muere con la columna de relacion o con cualquiera de los dos registros
            // (cascadas multi-ruta validas en PG). El registro destino (TargetRow) es NO ACTION para
            // evitar tercera ruta de cascada ambigua; el servicio limpia los vinculos al borrar filas.
            // DAL-dual: el vinculo cae por su fila (Row, abajo). La ruta por columna es una 2a ruta de
            // cascada en SQL Server (error 1785) -> Restrict alli; en PG se conserva la cascada.
            b.HasOne(x => x.Column).WithMany()
                .HasForeignKey(x => x.ColumnId)
                .OnDelete(isNpgsql ? DeleteBehavior.Cascade : DeleteBehavior.Restrict);
            b.HasOne(x => x.Row).WithMany()
                .HasForeignKey(x => x.RowId).OnDelete(DeleteBehavior.Cascade);
            b.HasOne(x => x.TargetRow).WithMany()
                .HasForeignKey(x => x.TargetRowId).OnDelete(DeleteBehavior.Restrict);
            // Un vinculo por (columna, fila, destino).
            b.HasIndex(x => new { x.ColumnId, x.RowId, x.TargetRowId }).IsUnique();
            b.HasIndex(x => new { x.TenantId, x.TargetRowId });
        });

        // ===================================================================
        // Gestor Documental - Archivo central.
        //
        // Criterio de borrado (regla 5, cascada diferida): los AGREGADOS no se borran en cascada.
        // Una categoria o carpeta con documentos NO se puede borrar (Restrict): se desactiva. Solo
        // los DETALLES que no significan nada sin su documento (etiquetas, pines, bitacora, consumo)
        // caen con el. La version es la excepcion: cae por Restrict porque documento.version_actual_id
        // apunta de vuelta a ella y ese ciclo lo rechaza SQL Server (error 1785); el purgado lo hace
        // la aplicacion, en transaccion.
        // ===================================================================
        modelBuilder.Entity<DocumentoCategoria>(b =>
        {
            b.Property(x => x.Nombre).HasMaxLength(150).IsRequired();
            b.Property(x => x.Descripcion).HasMaxLength(600);
            b.Property(x => x.Icono).HasMaxLength(60);
            b.Property(x => x.Color).HasMaxLength(20);
            // Nombre unico por tenant: dos categorias homonimas hacen inutil el arbol.
            b.HasIndex(x => new { x.TenantId, x.Nombre }).IsUnique();
            b.HasIndex(x => new { x.TenantId, x.Activa, x.Orden });
        });

        modelBuilder.Entity<DocumentoCarpeta>(b =>
        {
            b.Property(x => x.Nombre).HasMaxLength(200).IsRequired();
            b.Property(x => x.Descripcion).HasMaxLength(600);
            // La carpeta pertenece a la categoria: si la categoria muriera, sus carpetas no tienen sentido.
            b.HasOne(x => x.Categoria).WithMany(x => x.Carpetas)
                .HasForeignKey(x => x.CategoriaId).OnDelete(DeleteBehavior.Restrict);
            // Arbol de carpetas. DAL-dual: la auto-referencia con cascada es un ciclo prohibido en
            // SQL Server (error 1785) -> Restrict alli; el borrado del subarbol lo hace la aplicacion.
            b.HasOne(x => x.Padre).WithMany(x => x.Subcarpetas)
                .HasForeignKey(x => x.PadreId)
                .OnDelete(isNpgsql ? DeleteBehavior.Cascade : DeleteBehavior.Restrict);
            // No se pone UNIQUE sobre (categoria, padre, nombre): PadreId es nullable y los dos
            // motores tratan los NULL distinto en indices unicos. La unicidad la valida el servicio.
            b.HasIndex(x => new { x.TenantId, x.CategoriaId, x.PadreId });
        });

        modelBuilder.Entity<Documento>(b =>
        {
            b.Property(x => x.Titulo).HasMaxLength(300).IsRequired();
            b.Property(x => x.Descripcion).HasMaxLength(2000);
            b.Property(x => x.NombreArchivoOriginal).HasMaxLength(255).IsRequired();
            b.Property(x => x.MembreteHtml).HasColumnType(longTextColumnType);
            // Restrict: una categoria/carpeta con documentos se desactiva, no se borra.
            b.HasOne(x => x.Categoria).WithMany()
                .HasForeignKey(x => x.CategoriaId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne(x => x.Carpeta).WithMany()
                .HasForeignKey(x => x.CarpetaId).OnDelete(DeleteBehavior.Restrict);
            // Puntero a la version vigente. NoAction en AMBOS motores: junto con
            // DocumentoVersion.DocumentoId formaria un ciclo de cascada.
            b.HasOne(x => x.VersionActual).WithMany()
                .HasForeignKey(x => x.VersionActualId).OnDelete(DeleteBehavior.NoAction);
            b.HasIndex(x => new { x.TenantId, x.Activo, x.CategoriaId });
            b.HasIndex(x => new { x.TenantId, x.CarpetaId });
            b.HasIndex(x => new { x.TenantId, x.Estado });
            // El origen es polimorfico (tarea, flujo, formulario...): se indexa el par, sin FK.
            b.HasIndex(x => new { x.TenantId, x.Origen, x.OrigenEntidadId });
        });

        modelBuilder.Entity<DocumentoVersion>(b =>
        {
            b.Property(x => x.NombreArchivo).HasMaxLength(255).IsRequired();
            b.Property(x => x.TipoMime).HasMaxLength(150).IsRequired();
            b.Property(x => x.UrlStorage).HasMaxLength(1000).IsRequired();
            // SHA-256 en hex = 64 caracteres exactos.
            b.Property(x => x.HashSha256).HasMaxLength(64).IsRequired();
            b.Property(x => x.NotasCambio).HasMaxLength(1000);
            b.HasOne(x => x.Documento).WithMany(x => x.Versiones)
                .HasForeignKey(x => x.DocumentoId).OnDelete(DeleteBehavior.Restrict);
            // Un numero de version por documento: es lo que hace citable "la v3".
            b.HasIndex(x => new { x.DocumentoId, x.Numero }).IsUnique();
        });

        modelBuilder.Entity<DocumentoEtiquetaCatalogo>(b =>
        {
            b.Property(x => x.Nombre).HasMaxLength(100).IsRequired();
            b.Property(x => x.Color).HasMaxLength(20);
            b.HasIndex(x => new { x.TenantId, x.Nombre }).IsUnique();
        });

        modelBuilder.Entity<DocumentoEtiqueta>(b =>
        {
            b.HasOne(x => x.Documento).WithMany(x => x.Etiquetas)
                .HasForeignKey(x => x.DocumentoId).OnDelete(DeleteBehavior.Cascade);
            // Restrict: una etiqueta en uso se desactiva, no se borra dejando documentos sin marca.
            b.HasOne(x => x.EtiquetaCatalogo).WithMany()
                .HasForeignKey(x => x.EtiquetaCatalogoId).OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(x => new { x.DocumentoId, x.EtiquetaCatalogoId }).IsUnique();
            b.HasIndex(x => new { x.TenantId, x.EtiquetaCatalogoId });
        });

        modelBuilder.Entity<DocumentoDestacadoPersonal>(b =>
        {
            b.HasOne(x => x.Documento).WithMany()
                .HasForeignKey(x => x.DocumentoId).OnDelete(DeleteBehavior.Cascade);
            // Un pin por (documento, usuario): marcar dos veces no debe duplicar.
            b.HasIndex(x => new { x.DocumentoId, x.UsuarioId }).IsUnique();
            b.HasIndex(x => new { x.TenantId, x.UsuarioId });
        });

        modelBuilder.Entity<DocumentoAuditoria>(b =>
        {
            b.Property(x => x.DetalleJson).HasColumnType(jsonColumnType);
            b.HasOne(x => x.Documento).WithMany()
                .HasForeignKey(x => x.DocumentoId).OnDelete(DeleteBehavior.Cascade);
            b.HasIndex(x => new { x.TenantId, x.DocumentoId, x.OcurridoAt });
        });

        modelBuilder.Entity<DocumentoConsumo>(b =>
        {
            b.HasOne(x => x.Documento).WithMany()
                .HasForeignKey(x => x.DocumentoId).OnDelete(DeleteBehavior.Cascade);
            // Segunda ruta hacia el mismo agregado: Restrict para no crear multi-cascada (error 1785).
            b.HasOne(x => x.Version).WithMany()
                .HasForeignKey(x => x.VersionId).OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(x => new { x.TenantId, x.DocumentoId, x.OcurridoAt });
        });

        // ===================================================================
        // Gestor Documental - Expedientes (Tabla de Retencion Documental).
        // La TRD es configuracion pura (serie -> subserie -> tipologias/campos) y se borra en
        // cascada de arriba abajo: una tipologia sin su subserie no significa nada. Los
        // EXPEDIENTES ya abiertos NO cuelgan de la subserie (guardan snapshot), asi que borrar
        // la TRD no se lleva por delante la historia.
        // ===================================================================
        modelBuilder.Entity<SerieDocumental>(b =>
        {
            b.Property(x => x.Nombre).HasMaxLength(200).IsRequired();
            b.HasIndex(x => new { x.TenantId, x.Nombre }).IsUnique();
        });

        modelBuilder.Entity<SubserieDocumental>(b =>
        {
            b.Property(x => x.Nombre).HasMaxLength(200).IsRequired();
            b.HasOne(x => x.Serie).WithMany(x => x.Subseries)
                .HasForeignKey(x => x.SerieId).OnDelete(DeleteBehavior.Cascade);
            b.HasIndex(x => new { x.SerieId, x.Nombre }).IsUnique();
        });

        modelBuilder.Entity<SubserieTipologia>(b =>
        {
            b.Property(x => x.Nombre).HasMaxLength(200).IsRequired();
            b.HasOne(x => x.Subserie).WithMany(x => x.Tipologias)
                .HasForeignKey(x => x.SubserieId).OnDelete(DeleteBehavior.Cascade);
            b.HasIndex(x => new { x.SubserieId, x.Orden });
        });

        modelBuilder.Entity<SubserieCampo>(b =>
        {
            b.Property(x => x.Clave).HasMaxLength(80).IsRequired();
            b.Property(x => x.Label).HasMaxLength(200).IsRequired();
            b.HasOne(x => x.Subserie).WithMany(x => x.Campos)
                .HasForeignKey(x => x.SubserieId).OnDelete(DeleteBehavior.Cascade);
            // La clave viaja en el JSON de metadatos: repetida, el valor seria ambiguo.
            b.HasIndex(x => new { x.SubserieId, x.Clave }).IsUnique();
        });

        modelBuilder.Entity<Expediente>(b =>
        {
            b.Property(x => x.Codigo).HasMaxLength(60).IsRequired();
            b.Property(x => x.Nombre).HasMaxLength(300).IsRequired();
            b.Property(x => x.Serie).HasMaxLength(200).IsRequired();
            b.Property(x => x.Subserie).HasMaxLength(200).IsRequired();
            // SubserieId es un puntero de trazabilidad, NO una FK: la subserie puede desaparecer y
            // el expediente debe sobrevivir con su snapshot de serie/subserie.
            b.HasIndex(x => new { x.TenantId, x.Codigo }).IsUnique();
            b.HasIndex(x => new { x.TenantId, x.Activo });
        });

        modelBuilder.Entity<ExpedienteTipologia>(b =>
        {
            b.Property(x => x.Nombre).HasMaxLength(200).IsRequired();
            b.Property(x => x.ArchivoUrl).HasMaxLength(1000);
            b.Property(x => x.ArchivoNombre).HasMaxLength(255);
            b.Property(x => x.ArchivoMime).HasMaxLength(150);
            b.Property(x => x.ArchivoHashSha256).HasMaxLength(64);
            b.Property(x => x.MetaJson).HasColumnType(jsonColumnType);
            b.HasOne(x => x.Expediente).WithMany(x => x.Tipologias)
                .HasForeignKey(x => x.ExpedienteId).OnDelete(DeleteBehavior.Cascade);
            b.HasIndex(x => new { x.ExpedienteId, x.Orden });
        });

        modelBuilder.Entity<ExpedienteCampo>(b =>
        {
            b.Property(x => x.Clave).HasMaxLength(80).IsRequired();
            b.Property(x => x.Label).HasMaxLength(200).IsRequired();
            b.HasOne(x => x.Expediente).WithMany(x => x.Campos)
                .HasForeignKey(x => x.ExpedienteId).OnDelete(DeleteBehavior.Cascade);
            b.HasIndex(x => new { x.ExpedienteId, x.Clave }).IsUnique();
        });

        modelBuilder.Entity<DataConnector>(b =>
        {
            b.Property(x => x.Name).HasMaxLength(150).IsRequired();
            b.Property(x => x.EndpointUrl).HasMaxLength(1000);
            b.Property(x => x.HttpMethod).HasMaxLength(10);
            b.Property(x => x.Host).HasMaxLength(255);
            b.Property(x => x.DatabaseName).HasMaxLength(150);
            b.Property(x => x.Username).HasMaxLength(150);
            b.Property(x => x.CredentialsEncrypted).HasColumnType(longTextColumnType);
            b.Property(x => x.MappingJson).HasColumnType(jsonColumnType);
            // Headers estaticos y config del intercambio de token: JSON no secreto (mismo tipo que MappingJson).
            b.Property(x => x.HeadersJson).HasColumnType(jsonColumnType);
            b.Property(x => x.TokenExchangeJson).HasColumnType(jsonColumnType);
            // Conector cuelga del contenedor (modelo): borrar el modelo borra sus conectores.
            b.HasOne(x => x.Model).WithMany()
                .HasForeignKey(x => x.ModelId).OnDelete(DeleteBehavior.Cascade);
            // ContainerId deprecado (diseno anterior): SetNull para no bloquear. DAL-dual: en SQL Server
            // el SetNull sumado a la cascada Model->Connector forma una 2a ruta (error 1785) -> Restrict.
            b.HasOne(x => x.Container).WithMany()
                .HasForeignKey(x => x.ContainerId)
                .OnDelete(isNpgsql ? DeleteBehavior.SetNull : DeleteBehavior.Restrict);
            b.HasIndex(x => new { x.TenantId, x.ModelId });
        });

        modelBuilder.Entity<DataClient>(b =>
        {
            b.Property(x => x.Name).HasMaxLength(150).IsRequired();
            b.Property(x => x.Description).HasMaxLength(600);
            b.Property(x => x.ClientId).HasMaxLength(80).IsRequired();
            b.Property(x => x.ClientSecretEncrypted).HasColumnType(longTextColumnType);
            // ClientId publico unico por tenant.
            b.HasIndex(x => new { x.TenantId, x.ClientId }).IsUnique();
            b.HasIndex(x => new { x.TenantId, x.IsActive });
        });

        // API REST de configuracion (FASE 1, ADR-0058): tokens Bearer por-tenant. Solo se guarda el
        // hash SHA-256 (hex, 64 chars); el valor en claro se muestra una vez al emitirlo. El hash es
        // UNICO GLOBAL (no por tenant) porque el Bearer entrante resuelve el tenant justamente por el.
        modelBuilder.Entity<TenantApiToken>(b =>
        {
            b.Property(x => x.Name).HasMaxLength(150).IsRequired();
            b.Property(x => x.TokenHash).HasMaxLength(64).IsRequired();
            b.Property(x => x.Scope).HasMaxLength(60).IsRequired();
            b.HasIndex(x => x.TokenHash).IsUnique();
            b.HasIndex(x => new { x.TenantId, x.RevokedAt });
            // ADR-0159: tokens personales (MCP) listados por su dueno.
            b.HasIndex(x => new { x.TenantId, x.TenantUserId });
        });

        // ADR-0176: idempotencia de integraciones externas (un registro externo = una tarea).
        modelBuilder.Entity<ExternalTaskLink>(b =>
        {
            b.Property(x => x.Source).HasMaxLength(60).IsRequired();
            b.Property(x => x.ExternalKey).HasMaxLength(150).IsRequired();
            b.Property(x => x.LastCaptureSha256).HasMaxLength(64);
            b.HasIndex(x => new { x.TenantId, x.Source, x.ExternalKey }).IsUnique();
            b.HasIndex(x => new { x.TenantId, x.TaskItemId });
            b.HasOne(x => x.TaskItem).WithMany().HasForeignKey(x => x.TaskItemId).OnDelete(DeleteBehavior.Cascade);
        });

        // ADR-0179: maquetas en la nube. Slug unico por tenant; versiones correlativas por proyecto.
        modelBuilder.Entity<MockupProject>(b =>
        {
            b.Property(x => x.Slug).HasMaxLength(40).IsRequired();
            b.Property(x => x.Name).HasMaxLength(150).IsRequired();
            b.Property(x => x.Description).HasMaxLength(600);
            b.Property(x => x.BoardName).HasMaxLength(150);
            b.HasIndex(x => new { x.TenantId, x.Slug }).IsUnique();
        });
        modelBuilder.Entity<MockupVersion>(b =>
        {
            b.Property(x => x.RootPrefix).HasMaxLength(200);
            b.Property(x => x.EntryPath).HasMaxLength(300).IsRequired();
            b.Property(x => x.Notes).HasMaxLength(600);
            b.Property(x => x.UploadedByName).HasMaxLength(150);
            b.HasIndex(x => new { x.TenantId, x.MockupProjectId, x.Number }).IsUnique();
            b.HasOne(x => x.MockupProject).WithMany(p => p.Versions).HasForeignKey(x => x.MockupProjectId)
                .OnDelete(DeleteBehavior.Restrict);
        });
        // ADR-0259: enlaces publicos con clave y vencimiento. El hash del token es unico en TODA la plataforma porque el
        // visitante anonimo no trae empresa.
        modelBuilder.Entity<MockupShareLink>(b =>
        {
            b.Property(x => x.Label).HasMaxLength(150);
            b.Property(x => x.TokenHash).HasMaxLength(64).IsRequired();
            b.Property(x => x.TokenProtected).HasMaxLength(1000).IsRequired();
            b.Property(x => x.PasswordHash).HasMaxLength(300).IsRequired();
            b.Property(x => x.CreatedByName).HasMaxLength(150);
            b.HasIndex(x => x.TokenHash).IsUnique();
            b.HasIndex(x => new { x.TenantId, x.MockupProjectId });
            b.HasOne(x => x.MockupProject).WithMany().HasForeignKey(x => x.MockupProjectId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // ADR-0262: sugerencias de visitantes; contenido externo, siempre acotado.
        modelBuilder.Entity<MockupSuggestion>(b =>
        {
            b.Property(x => x.AuthorName).HasMaxLength(80).IsRequired();
            b.Property(x => x.Body).HasMaxLength(2000).IsRequired();
            b.Property(x => x.PageFile).HasMaxLength(400);
            b.Property(x => x.PageTitle).HasMaxLength(200);
            b.Property(x => x.Selector).HasMaxLength(600);
            b.Property(x => x.ElementTag).HasMaxLength(40);
            b.Property(x => x.ElementText).HasMaxLength(200);
            b.Property(x => x.Viewport).HasMaxLength(20);
            b.Property(x => x.DecidedByName).HasMaxLength(150);
            b.HasIndex(x => new { x.TenantId, x.MockupProjectId, x.Status });
            b.HasIndex(x => new { x.MockupShareLinkId, x.CreatedAt });
            b.HasOne(x => x.MockupShareLink).WithMany().HasForeignKey(x => x.MockupShareLinkId)
                .OnDelete(DeleteBehavior.Restrict);
            b.HasOne(x => x.MockupProject).WithMany().HasForeignKey(x => x.MockupProjectId)
                .OnDelete(DeleteBehavior.Restrict);
            b.HasOne(x => x.TaskItem).WithMany().HasForeignKey(x => x.TaskItemId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // ADR-0183: cerebro digital. Titulo unico por proyecto entre las notas ACTIVAS (indice filtrado); los enlaces
        // son una tabla derivada que se reescribe al guardar la nota.
        modelBuilder.Entity<MockupNote>(b =>
        {
            b.Property(x => x.Title).HasMaxLength(200).IsRequired();
            b.Property(x => x.TitleKey).HasMaxLength(200).IsRequired();
            b.Property(x => x.Body).IsRequired();
            b.Property(x => x.AuthorName).HasMaxLength(150);
            b.Property(x => x.UpdatedByName).HasMaxLength(150);
            b.Property(x => x.ImportedFrom).HasMaxLength(400);
            b.Property(x => x.Folder).HasMaxLength(400);
            b.Property(x => x.Version).IsConcurrencyToken();
            b.HasIndex(x => new { x.TenantId, x.BrainId, x.TitleKey }).IsUnique()
                .HasFilter(isNpgsql ? "is_deleted = false" : "[is_deleted] = 0");
            b.HasOne(x => x.Brain).WithMany().HasForeignKey(x => x.BrainId)
                .OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<MockupNoteLink>(b =>
        {
            b.Property(x => x.TargetKind).HasMaxLength(10).IsRequired();
            b.Property(x => x.TargetKey).HasMaxLength(200).IsRequired();
            b.Property(x => x.Label).HasMaxLength(200);
            b.HasIndex(x => new { x.TenantId, x.BrainId, x.TargetKind, x.TargetKey });
            b.HasIndex(x => new { x.TenantId, x.FromNoteId });
            b.HasOne(x => x.FromNote).WithMany().HasForeignKey(x => x.FromNoteId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // v0.16.450: carpetas del cerebro (arbol tipo Obsidian). Una fila por carpeta (y por cada ancestro).
        modelBuilder.Entity<BrainFolder>(b =>
        {
            b.Property(x => x.Path).HasMaxLength(400).IsRequired();
            b.Property(x => x.PathKey).HasMaxLength(400).IsRequired();
            b.HasIndex(x => new { x.TenantId, x.BrainId, x.PathKey }).IsUnique();
        });

        // ADR-0200: cerebro como modulo propio. Slug unico por tenant entre los ACTIVOS; categorias del tenant; vinculo
        // N:M con maquetas (el de menor SortOrder es el principal de la maqueta).
        modelBuilder.Entity<Brain>(b =>
        {
            b.Property(x => x.Slug).HasMaxLength(40).IsRequired();
            b.Property(x => x.Name).HasMaxLength(150).IsRequired();
            b.Property(x => x.Description).HasMaxLength(600);
            b.Property(x => x.CreatedByName).HasMaxLength(150);
            b.Property(x => x.Version).IsConcurrencyToken();
            b.HasIndex(x => new { x.TenantId, x.Slug }).IsUnique()
                .HasFilter(isNpgsql ? "is_deleted = false" : "[is_deleted] = 0");
            b.HasIndex(x => new { x.TenantId, x.CategoryId });
            b.HasOne(x => x.Category).WithMany().HasForeignKey(x => x.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<BrainCategory>(b =>
        {
            b.Property(x => x.Name).HasMaxLength(80).IsRequired();
            b.Property(x => x.Color).HasMaxLength(9);
            b.HasIndex(x => new { x.TenantId, x.Name }).IsUnique()
                .HasFilter(isNpgsql ? "is_deleted = false" : "[is_deleted] = 0");
        });
        modelBuilder.Entity<MockupProjectBrain>(b =>
        {
            b.HasIndex(x => new { x.TenantId, x.MockupProjectId, x.BrainId }).IsUnique();
            b.HasIndex(x => new { x.TenantId, x.BrainId });
            b.HasOne(x => x.MockupProject).WithMany().HasForeignKey(x => x.MockupProjectId)
                .OnDelete(DeleteBehavior.Restrict);
            b.HasOne(x => x.Brain).WithMany().HasForeignKey(x => x.BrainId)
                .OnDelete(DeleteBehavior.Restrict);
        });
        // ADR-0200 ola 3: cerebros plantilla de PLATAFORMA (sin tenant). El sembrado en cada tenant es un Brain con
        // SourceTemplateId (sin FK: la plantilla vive fuera del tenant y su archivo no debe tocar los cerebros).
        modelBuilder.Entity<BrainTemplate>(b =>
        {
            b.Property(x => x.Name).HasMaxLength(150).IsRequired();
            b.Property(x => x.Description).HasMaxLength(600);
            b.Property(x => x.CategoryName).HasMaxLength(80);
            b.Property(x => x.CategoryColor).HasMaxLength(9);
            b.Property(x => x.TargetMode).HasMaxLength(10).IsRequired();
            b.Property(x => x.IsMcpGuide).HasDefaultValue(false);
            b.Property(x => x.McpGuideTopic).HasMaxLength(40);
        });
        modelBuilder.Entity<BrainTemplateNote>(b =>
        {
            b.Property(x => x.Title).HasMaxLength(200).IsRequired();
            b.Property(x => x.TitleKey).HasMaxLength(200).IsRequired();
            b.Property(x => x.Body).IsRequired();
            b.Property(x => x.Folder).HasMaxLength(400);
            b.HasIndex(x => new { x.TemplateId, x.TitleKey }).IsUnique();
            b.HasOne(x => x.Template).WithMany(t => t.Notes).HasForeignKey(x => x.TemplateId)
                .OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<Brain>(b => b.HasIndex(x => new { x.TenantId, x.SourceTemplateId }));

        // ADR-0213: tokens de la API de PLATAFORMA (sin tenant). Solo el hash SHA-256; el hash es UNICO porque el
        // Bearer entrante resuelve al operador por el. Restrict al usuario: no se borra historia de auditoria.
        modelBuilder.Entity<PlatformApiToken>(b =>
        {
            b.Property(x => x.Name).HasMaxLength(150).IsRequired();
            b.Property(x => x.TokenHash).HasMaxLength(64).IsRequired();
            b.Property(x => x.Scope).HasMaxLength(60).IsRequired();
            b.HasIndex(x => x.TokenHash).IsUnique();
            b.HasIndex(x => new { x.PlatformUserId, x.RevokedAt });
            b.HasOne(x => x.PlatformUser).WithMany().HasForeignKey(x => x.PlatformUserId).OnDelete(DeleteBehavior.Restrict);
        });

        // ADR-0202: modulo de Formacion. Curso = agregado (borrado logico); modulos/lecciones viven y mueren con el
        // curso (Cascade); el avance cuelga del curso y del usuario (Restrict al usuario: no se borra historia).
        modelBuilder.Entity<Curso>(b =>
        {
            b.Property(x => x.Titulo).HasMaxLength(200).IsRequired();
            b.Property(x => x.Descripcion).HasMaxLength(2000);
            b.Property(x => x.Categoria).HasMaxLength(80);
            b.Property(x => x.CreatedByName).HasMaxLength(150);
            b.Property(x => x.PuntajeMinimo).HasDefaultValue(70);
            b.Property(x => x.IntentosMax).HasDefaultValue(3);
            b.HasIndex(x => new { x.TenantId, x.Publicado });
        });
        modelBuilder.Entity<CursoModulo>(b =>
        {
            b.Property(x => x.Titulo).HasMaxLength(200).IsRequired();
            b.Property(x => x.Descripcion).HasMaxLength(1000);
            b.HasIndex(x => new { x.CursoId, x.Orden });
            b.HasOne(x => x.Curso).WithMany(c => c.Modulos).HasForeignKey(x => x.CursoId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<CursoLeccion>(b =>
        {
            b.Property(x => x.Titulo).HasMaxLength(200).IsRequired();
            b.Property(x => x.Descripcion).HasMaxLength(1000);
            b.Property(x => x.Tipo).HasConversion<string>().HasMaxLength(20);
            b.Property(x => x.ArchivoNombre).HasMaxLength(255);
            b.Property(x => x.ArchivoMime).HasMaxLength(120);
            b.Property(x => x.Url).HasMaxLength(500);
            b.Property(x => x.WizardRootPrefix).HasMaxLength(300);
            b.Property(x => x.WizardEntryPath).HasMaxLength(300);
            b.HasIndex(x => new { x.ModuloId, x.Orden });
            b.HasIndex(x => new { x.TenantId, x.CursoId });
            b.HasOne(x => x.Modulo).WithMany(m => m.Lecciones).HasForeignKey(x => x.ModuloId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<CursoAsignacion>(b =>
        {
            b.Property(x => x.Destino).HasConversion<string>().HasMaxLength(20);
            b.HasIndex(x => new { x.TenantId, x.CursoId });
            b.HasIndex(x => new { x.TenantId, x.TenantUserId });
            b.HasOne(x => x.Curso).WithMany().HasForeignKey(x => x.CursoId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<CursoProgreso>(b =>
        {
            b.Property(x => x.CertificadoCodigo).HasMaxLength(20);
            b.HasIndex(x => x.CertificadoCodigo).IsUnique()
                .HasFilter(isNpgsql ? "certificado_codigo IS NOT NULL" : "[certificado_codigo] IS NOT NULL");
            b.HasIndex(x => new { x.TenantId, x.CursoId, x.TenantUserId }).IsUnique();
            b.HasIndex(x => new { x.TenantId, x.TenantUserId });
            b.HasOne(x => x.Curso).WithMany().HasForeignKey(x => x.CursoId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<CursoPregunta>(b =>
        {
            b.Property(x => x.Enunciado).HasMaxLength(2000).IsRequired();
            b.Property(x => x.OpcionesJson).HasMaxLength(8000).IsRequired();
            b.Property(x => x.Retroalimentacion).HasMaxLength(2000);
            b.HasIndex(x => new { x.CursoId, x.Orden });
            b.HasOne(x => x.Curso).WithMany().HasForeignKey(x => x.CursoId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<CursoIntento>(b =>
        {
            b.Property(x => x.RespuestasJson).HasMaxLength(8000).IsRequired();
            b.HasIndex(x => new { x.TenantId, x.CursoId, x.TenantUserId });
            b.HasOne(x => x.Curso).WithMany().HasForeignKey(x => x.CursoId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<CursoLeccionVista>(b =>
        {
            b.HasIndex(x => new { x.TenantId, x.LeccionId, x.TenantUserId }).IsUnique();
            b.HasIndex(x => new { x.TenantId, x.CursoId, x.TenantUserId });
            b.HasOne(x => x.Leccion).WithMany().HasForeignKey(x => x.LeccionId).OnDelete(DeleteBehavior.Cascade);
        });

        // ADR-0225: modulo de Mantenimientos. Tipo, bloque y equipo son agregados con borrado logico; secciones,
        // campos, valores y filas viven con su dueno (Cascade). El equipo no arrastra al tipo ni al cliente (Restrict).
        modelBuilder.Entity<MttoTipoEquipo>(b =>
        {
            b.Property(x => x.Nombre).HasMaxLength(120).IsRequired();
            b.Property(x => x.Ilustracion).HasMaxLength(30).IsRequired();
            b.Property(x => x.Tono).HasMaxLength(20).IsRequired();
            b.Property(x => x.MarcasJson).HasColumnType(jsonColumnType);
            b.HasIndex(x => new { x.TenantId, x.Orden });
        });
        modelBuilder.Entity<MttoBloque>(b =>
        {
            b.Property(x => x.Nombre).HasMaxLength(120).IsRequired();
            b.Property(x => x.Descripcion).HasMaxLength(300);
            b.Property(x => x.Kind).HasConversion<string>().HasMaxLength(20);
            b.Property(x => x.Ambito).HasConversion<string>().HasMaxLength(20);
            b.HasIndex(x => new { x.TenantId, x.Ambito });
        });
        modelBuilder.Entity<MttoTipoSeccion>(b =>
        {
            b.HasIndex(x => new { x.TipoEquipoId, x.Orden });
            b.HasIndex(x => new { x.TenantId, x.BloqueId });
            b.HasOne(x => x.TipoEquipo).WithMany(t => t.Secciones).HasForeignKey(x => x.TipoEquipoId).OnDelete(DeleteBehavior.Cascade);
            b.HasOne(x => x.Bloque).WithMany().HasForeignKey(x => x.BloqueId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<MttoCampo>(b =>
        {
            b.Property(x => x.FieldKey).HasMaxLength(60).IsRequired();
            b.Property(x => x.Label).HasMaxLength(120).IsRequired();
            b.Property(x => x.Type).HasMaxLength(20).IsRequired();
            b.Property(x => x.OptionsJson).HasColumnType(jsonColumnType);
            b.Property(x => x.Unidad).HasMaxLength(20);
            b.Property(x => x.Description).HasMaxLength(300);
            b.HasIndex(x => new { x.TenantId, x.BloqueId, x.FieldKey }).IsUnique();
            b.HasOne(x => x.Bloque).WithMany(k => k.Campos).HasForeignKey(x => x.BloqueId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<MttoEquipo>(b =>
        {
            b.Property(x => x.Codigo).HasMaxLength(20).IsRequired();
            b.Property(x => x.Nombre).HasMaxLength(200).IsRequired();
            b.Property(x => x.Sede).HasMaxLength(150);
            b.Property(x => x.Ubicacion).HasMaxLength(200);
            b.Property(x => x.Marca).HasMaxLength(80);
            b.Property(x => x.Modelo).HasMaxLength(80);
            b.Property(x => x.Serial).HasMaxLength(80);
            b.Property(x => x.Notas).HasMaxLength(2000);
            b.Property(x => x.MarcaColor).HasMaxLength(20);
            b.Property(x => x.Ilustracion).HasMaxLength(30);
            b.Property(x => x.Tono).HasMaxLength(20);
            b.Property(x => x.Estado).HasConversion<string>().HasMaxLength(30);
            b.Property(x => x.Criticidad).HasConversion<string>().HasMaxLength(20);
            b.Property(x => x.Custodia).HasConversion<string>().HasMaxLength(30).HasDefaultValue(MttoCustodia.EnSitio).HasSentinel((MttoCustodia)0);
            b.Property(x => x.Version).IsConcurrencyToken();
            b.HasIndex(x => new { x.TenantId, x.Codigo }).IsUnique();
            b.HasIndex(x => new { x.TenantId, x.ClienteId });
            b.HasIndex(x => new { x.TenantId, x.TipoEquipoId });
            b.HasOne(x => x.TipoEquipo).WithMany().HasForeignKey(x => x.TipoEquipoId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne(x => x.Cliente).WithMany().HasForeignKey(x => x.ClienteId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<MttoEquipoValor>(b =>
        {
            b.Property(x => x.Value).HasMaxLength(4000);
            b.HasIndex(x => new { x.TenantId, x.EquipoId, x.CampoId }).IsUnique();
            b.HasIndex(x => new { x.TenantId, x.CampoId });
            b.HasOne(x => x.Equipo).WithMany().HasForeignKey(x => x.EquipoId).OnDelete(DeleteBehavior.Cascade);
            b.HasOne(x => x.Campo).WithMany().HasForeignKey(x => x.CampoId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<MttoEquipoFila>(b =>
        {
            b.Property(x => x.ValoresJson).HasColumnType(jsonColumnType).IsRequired();
            b.HasIndex(x => new { x.TenantId, x.EquipoId, x.BloqueId, x.Orden });
            b.HasOne(x => x.Equipo).WithMany().HasForeignKey(x => x.EquipoId).OnDelete(DeleteBehavior.Cascade);
            // Restrict: SQL Server no admite dos rutas de cascada (equipo y bloque) sobre la misma tabla.
            b.HasOne(x => x.Bloque).WithMany().HasForeignKey(x => x.BloqueId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<MttoIntervencion>(b =>
        {
            b.Property(x => x.Titulo).HasMaxLength(200).IsRequired();
            b.Property(x => x.Descripcion).HasMaxLength(2000);
            b.Property(x => x.TecnicoNombre).HasMaxLength(150);
            b.Property(x => x.TaskNumber).HasMaxLength(20);
            b.Property(x => x.Tipo).HasConversion<string>().HasMaxLength(20);
            b.Property(x => x.Costo).HasPrecision(18, 2);
            b.Property(x => x.Horas).HasPrecision(10, 2);
            b.HasIndex(x => new { x.TenantId, x.EquipoId, x.Fecha });
            b.HasOne(x => x.Equipo).WithMany().HasForeignKey(x => x.EquipoId).OnDelete(DeleteBehavior.Cascade);
        });
        // ADR-0225 ola 2: programaciones -> actividades del concepto de mantenimientos (flujo + tablero).
        modelBuilder.Entity<MttoAjustes>(b =>
        {
            b.HasIndex(x => x.TenantId).IsUnique();
        });
        modelBuilder.Entity<MttoProgramacion>(b =>
        {
            b.Property(x => x.Nombre).HasMaxLength(150).IsRequired();
            b.Property(x => x.Tipo).HasConversion<string>().HasMaxLength(20);
            b.Property(x => x.Unidad).HasConversion<string>().HasMaxLength(20);
            b.Property(x => x.Modo).HasConversion<string>().HasMaxLength(30);
            b.Property(x => x.UltimoError).HasMaxLength(600);
            b.Property(x => x.Version).IsConcurrencyToken();
            b.HasIndex(x => new { x.TenantId, x.EquipoId });
            b.HasIndex(x => new { x.Activa, x.DisparoFecha });
            b.HasOne(x => x.Equipo).WithMany().HasForeignKey(x => x.EquipoId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<MttoActividad>(b =>
        {
            b.Property(x => x.Titulo).HasMaxLength(250).IsRequired();
            b.Property(x => x.TaskNumber).HasMaxLength(20);
            b.Property(x => x.Tipo).HasConversion<string>().HasMaxLength(20);
            b.Property(x => x.Origen).HasConversion<string>().HasMaxLength(20);
            b.HasIndex(x => new { x.TenantId, x.EquipoId, x.Fecha });
            // Idempotencia: una ventana (programacion, fecha) genera UNA actividad.
            b.HasIndex(x => new { x.TenantId, x.ProgramacionId, x.Fecha }).IsUnique()
                .HasFilter(isNpgsql ? "programacion_id IS NOT NULL" : "[programacion_id] IS NOT NULL");
            b.HasIndex(x => x.TaskItemId);
            // Barrido de cierres: actividades con tarea aun no pasadas a la hoja de vida.
            b.HasIndex(x => new { x.TenantId, x.CerradaEn });
            b.HasOne(x => x.Equipo).WithMany().HasForeignKey(x => x.EquipoId).OnDelete(DeleteBehavior.Cascade);
        });
        // ADR-0225 G3: bitacora de custodia (recibir / recoger / entregar).
        modelBuilder.Entity<MttoMovimiento>(b =>
        {
            b.Property(x => x.Tipo).HasConversion<string>().HasMaxLength(30);
            b.Property(x => x.Desde).HasConversion<string>().HasMaxLength(30);
            b.Property(x => x.Hacia).HasConversion<string>().HasMaxLength(30);
            b.Property(x => x.Persona).HasMaxLength(150);
            b.Property(x => x.Observacion).HasMaxLength(1000);
            b.Property(x => x.TaskNumber).HasMaxLength(20);
            b.Property(x => x.RegistradoPor).HasMaxLength(150);
            b.HasIndex(x => new { x.TenantId, x.EquipoId, x.Fecha });
            b.HasOne(x => x.Equipo).WithMany().HasForeignKey(x => x.EquipoId).OnDelete(DeleteBehavior.Cascade);
        });

        // ADR-0264: Precios de Transferencia. Las filas de detalle viven con su ano (Cascade); el usuario no se arrastra.
        modelBuilder.Entity<PtMiembro>(b =>
        {
            b.Property(x => x.Rol).HasConversion<string>().HasMaxLength(20);
            b.HasIndex(x => new { x.TenantId, x.TenantUserId }).IsUnique();
            b.HasOne(x => x.TenantUser).WithMany().HasForeignKey(x => x.TenantUserId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<PtParametroAnio>(b =>
        {
            b.Property(x => x.Estado).HasConversion<string>().HasMaxLength(20);
            b.Property(x => x.Uvt).HasPrecision(18, 2);
            b.Property(x => x.UvtSancion).HasPrecision(18, 2);
            b.Property(x => x.UvtAnterior).HasPrecision(18, 2);
            b.Property(x => x.TopePatrimonio).HasPrecision(18, 2);
            b.Property(x => x.TopeIngresos).HasPrecision(18, 2);
            b.Property(x => x.TopeTipoOperacion).HasPrecision(18, 2);
            b.Property(x => x.TopeJnc).HasPrecision(18, 2);
            b.Property(x => x.TopeCbc).HasPrecision(18, 2);
            b.Property(x => x.SancionMinima).HasPrecision(18, 2);
            b.Property(x => x.Cert118Siempre).HasColumnName("cert118_siempre");
            b.Property(x => x.Relacion118).HasPrecision(9, 2);
            b.Property(x => x.ToleranciaEeff).HasPrecision(9, 2);
            b.Property(x => x.ToleranciaSuma).HasPrecision(9, 2);
            b.Property(x => x.TasaAlerta).HasPrecision(9, 2);
            b.Property(x => x.TiposArchivo).HasMaxLength(200);
            b.Property(x => x.FormulariosFijos).HasMaxLength(40);
            b.Property(x => x.CodigosPais).HasMaxLength(4000);
            b.Property(x => x.Version1125).HasMaxLength(80).IsRequired();
            b.Property(x => x.ReduccionSancion).HasPrecision(9, 2);
            b.Property(x => x.UmbralTopeMenor).HasPrecision(18, 2);
            b.Property(x => x.Recordatorios).HasMaxLength(60).IsRequired();
            b.Property(x => x.AprobadoPor).HasMaxLength(200);
            b.Property(x => x.Version).IsConcurrencyToken();
            b.HasIndex(x => new { x.TenantId, x.AnioGravable }).IsUnique();
        });
        modelBuilder.Entity<PtParametroFuente>(b =>
        {
            b.Property(x => x.Bloque).HasConversion<string>().HasMaxLength(20);
            b.Property(x => x.Fuente).HasMaxLength(300).IsRequired();
            b.HasIndex(x => new { x.ParametroAnioId, x.Bloque }).IsUnique();
            b.HasOne(x => x.ParametroAnio).WithMany(p => p.Fuentes).HasForeignKey(x => x.ParametroAnioId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<PtParametroFestivo>(b =>
        {
            b.HasIndex(x => new { x.ParametroAnioId, x.Fecha }).IsUnique();
            b.HasOne(x => x.ParametroAnio).WithMany(p => p.Festivos).HasForeignKey(x => x.ParametroAnioId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<PtParametroJnc>(b =>
        {
            b.Property(x => x.Nombre).HasMaxLength(120).IsRequired();
            b.HasIndex(x => new { x.ParametroAnioId, x.Nombre }).IsUnique();
            b.HasOne(x => x.ParametroAnio).WithMany(p => p.Jurisdicciones).HasForeignKey(x => x.ParametroAnioId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<PtParametroTarifa>(b =>
        {
            b.Property(x => x.Clave).HasMaxLength(30).IsRequired();
            b.Property(x => x.Valor).HasPrecision(18, 6);
            b.HasIndex(x => new { x.ParametroAnioId, x.Clave }).IsUnique();
            b.HasOne(x => x.ParametroAnio).WithMany(p => p.Tarifas).HasForeignKey(x => x.ParametroAnioId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<PtParametroCambio>(b =>
        {
            b.Property(x => x.UserNombre).HasMaxLength(200).IsRequired();
            b.Property(x => x.Texto).HasMaxLength(700).IsRequired();
            b.HasIndex(x => new { x.ParametroAnioId, x.Fecha });
            b.HasOne(x => x.ParametroAnio).WithMany().HasForeignKey(x => x.ParametroAnioId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<PtParametroReapertura>(b =>
        {
            b.Property(x => x.Estado).HasConversion<string>().HasMaxLength(20);
            b.Property(x => x.Motivo).HasMaxLength(500).IsRequired();
            b.Property(x => x.FuenteCambio).HasMaxLength(300);
            b.Property(x => x.PedidaPor).HasMaxLength(200).IsRequired();
            b.Property(x => x.AutorizadaPor).HasMaxLength(200);
            b.HasIndex(x => new { x.ParametroAnioId, x.Estado });
            b.HasOne(x => x.ParametroAnio).WithMany().HasForeignKey(x => x.ParametroAnioId).OnDelete(DeleteBehavior.Cascade);
        });

        // ADR-0266: modulo de la firma. El detalle vive con su encargo (Cascade); personas, terceros y vinculados no se arrastran.
        modelBuilder.Entity<PtCliente>(b =>
        {
            b.Property(x => x.Nit).HasMaxLength(10).IsRequired();
            b.Property(x => x.Actividad).HasMaxLength(200);
            b.Property(x => x.AdminNombre).HasMaxLength(200);
            b.Property(x => x.AdminCorreo).HasMaxLength(200);
            b.HasIndex(x => new { x.TenantId, x.Nit }).IsUnique();
            b.HasIndex(x => new { x.TenantId, x.TerceroId }).IsUnique();
            b.HasOne(x => x.Tercero).WithMany().HasForeignKey(x => x.TerceroId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<PtEncargo>(b =>
        {
            b.Property(x => x.MotivoVersion).HasMaxLength(500);
            b.Property(x => x.CerradoPor).HasMaxLength(200);
            b.Property(x => x.LateralPor).HasMaxLength(200);
            b.Property(x => x.LateralMotivo).HasMaxLength(500);
            b.Property(x => x.Cert118Siempre).HasColumnName("cert118_siempre");
            b.Property(x => x.Relacion118).HasPrecision(9, 2);
            b.Property(x => x.MatrizConfirmadaPor).HasMaxLength(200);
            b.Property(x => x.DocumentoHuella).HasMaxLength(64);
            b.Property(x => x.DocumentoVerificadoPor).HasMaxLength(200);
            b.Property(x => x.MaestroHuella).HasMaxLength(64);
            b.Property(x => x.MaestroVerificadoPor).HasMaxLength(200);
            b.Property(x => x.MatrizDirecta).HasMaxLength(200);
            b.Property(x => x.CbcEntidad).HasMaxLength(200);
            b.Property(x => x.CbcPais).HasMaxLength(60);
            b.Property(x => x.CbcTaxId).HasMaxLength(40);
            b.Property(x => x.CbcMoneda).HasMaxLength(10);
            b.Property(x => x.Derivado).HasConversion<string>().HasMaxLength(15);
            b.Property(x => x.SoloObligacion).HasConversion<string>().HasMaxLength(5);
            b.Property(x => x.Situacion).HasConversion<string>().HasMaxLength(20);
            b.HasIndex(x => x.OrigenId);
            b.Property(x => x.Codigo).HasMaxLength(20).IsRequired();
            b.Property(x => x.Estado).HasConversion<string>().HasMaxLength(30);
            b.Property(x => x.RolCbc).HasConversion<string>().HasMaxLength(30);
            b.Property(x => x.Patrimonio).HasPrecision(20, 2);
            b.Property(x => x.Ingresos).HasPrecision(20, 2);
            b.Property(x => x.IngresosConsolidados).HasPrecision(20, 2);
            b.Property(x => x.Matriz).HasMaxLength(200);
            b.Property(x => x.TiposDocumentados).HasMaxLength(200).IsRequired();
            b.Property(x => x.ActivadoPor).HasMaxLength(200);
            b.Property(x => x.Version).IsConcurrencyToken();
            b.HasIndex(x => new { x.TenantId, x.Codigo }).IsUnique();
            b.HasIndex(x => new { x.TenantId, x.ClienteId, x.AnioGravable, x.NumeroCorreccion }).IsUnique();
            b.HasOne(x => x.Cliente).WithMany().HasForeignKey(x => x.ClienteId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne(x => x.Gerente).WithMany().HasForeignKey(x => x.GerenteId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne(x => x.Socio).WithMany().HasForeignKey(x => x.SocioId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne(x => x.Documentador).WithMany().HasForeignKey(x => x.DocumentadorId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne(x => x.Calidad).WithMany().HasForeignKey(x => x.CalidadId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<PtEncargoObligacion>(b =>
        {
            b.Ignore(x => x.Aplica);
            b.Property(x => x.Obligacion).HasConversion<string>().HasMaxLength(10);
            b.Property(x => x.Estado).HasConversion<string>().HasMaxLength(20);
            b.Property(x => x.Regla).HasMaxLength(60).IsRequired();
            b.Property(x => x.Motivo).HasMaxLength(500).IsRequired();
            b.Property(x => x.Cifra).HasMaxLength(2000).IsRequired();
            b.Property(x => x.Fuente).HasMaxLength(200).IsRequired();
            b.Property(x => x.NaMotivo).HasMaxLength(500);
            b.Property(x => x.NaPedidaPor).HasMaxLength(200);
            b.Property(x => x.NaAprobadaPor).HasMaxLength(200);
            b.HasIndex(x => new { x.EncargoId, x.Obligacion }).IsUnique();
            b.HasOne(x => x.Encargo).WithMany(e => e.Obligaciones).HasForeignKey(x => x.EncargoId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<PtEncargoVinculado>(b =>
        {
            b.Property(x => x.Nombre).HasMaxLength(200).IsRequired();
            b.Property(x => x.Pais).HasMaxLength(120).IsRequired();
            b.Property(x => x.TaxId).HasMaxLength(60);
            b.Property(x => x.SinIdMotivo).HasMaxLength(400);
            b.Property(x => x.SinIdPor).HasMaxLength(200);
            b.Property(x => x.Persona).HasConversion<string>().HasMaxLength(10);
            b.Property(x => x.PrimerApellido).HasMaxLength(60);
            b.Property(x => x.SegundoApellido).HasMaxLength(60);
            b.Property(x => x.PrimerNombre).HasMaxLength(60);
            b.Property(x => x.OtrosNombres).HasMaxLength(60);
            b.Property(x => x.Ciudad).HasMaxLength(120);
            b.HasIndex(x => new { x.EncargoId, x.Orden });
            b.HasOne(x => x.Encargo).WithMany(e => e.Vinculados).HasForeignKey(x => x.EncargoId).OnDelete(DeleteBehavior.Cascade);
            b.HasOne<PtEncargoVinculado>().WithMany().HasForeignKey(x => x.UnidoAId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<PtVinculadoDireccion>(b =>
        {
            b.Property(x => x.Direccion).HasMaxLength(300).IsRequired();
            b.Property(x => x.Fuente).HasMaxLength(120).IsRequired();
            b.HasOne(x => x.Vinculado).WithMany(v => v.Direcciones).HasForeignKey(x => x.VinculadoId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<PtEncargoOperacion>(b =>
        {
            b.Property(x => x.Tipo).HasMaxLength(2).IsRequired();
            b.Property(x => x.Monto).HasPrecision(20, 2);
            b.Property(x => x.Principal).HasPrecision(20, 2);
            b.Property(x => x.Tasa).HasPrecision(9, 4);
            b.Property(x => x.Saldo).HasPrecision(20, 2);
            b.Property(x => x.Origen).HasConversion<string>().HasMaxLength(10);
            b.Property(x => x.Metodo).HasMaxLength(10);
            b.Property(x => x.Pli).HasMaxLength(10);
            b.HasIndex(x => new { x.EncargoId, x.Orden });
            b.HasOne(x => x.Encargo).WithMany(e => e.Operaciones).HasForeignKey(x => x.EncargoId).OnDelete(DeleteBehavior.Cascade);
            b.HasOne(x => x.Vinculado).WithMany().HasForeignKey(x => x.VinculadoId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<PtEncargoProgramacion>(b =>
        {
            b.Property(x => x.Obligacion).HasConversion<string>().HasMaxLength(10);
            b.Property(x => x.TaskNumber).HasMaxLength(20);
            b.Property(x => x.OmitidaPor).HasMaxLength(200);
            b.Property(x => x.MotivoOmision).HasMaxLength(500);
            b.HasIndex(x => x.TaskItemId);
            b.HasIndex(x => new { x.EncargoId, x.Obligacion }).IsUnique();
            b.HasOne(x => x.Encargo).WithMany(e => e.Programaciones).HasForeignKey(x => x.EncargoId).OnDelete(DeleteBehavior.Cascade);
            b.HasOne(x => x.Responsable).WithMany().HasForeignKey(x => x.ResponsableId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<PtEncargoBitacora>(b =>
        {
            b.Property(x => x.UserNombre).HasMaxLength(200).IsRequired();
            b.Property(x => x.Rol).HasConversion<string>().HasMaxLength(20);
            b.Property(x => x.Texto).HasMaxLength(1000).IsRequired();
            b.HasIndex(x => new { x.EncargoId, x.Fecha });
            b.HasOne(x => x.Encargo).WithMany().HasForeignKey(x => x.EncargoId).OnDelete(DeleteBehavior.Cascade);
        });

        // ADR-0268: activacion, disparos y avisos. La tarea se referencia sin FK, como en Mantenimientos: puede borrarse.
        modelBuilder.Entity<PtEncargoAviso>(b =>
        {
            b.Property(x => x.Tipo).HasConversion<string>().HasMaxLength(20);
            b.Property(x => x.TaskNumber).HasMaxLength(20);
            b.HasIndex(x => new { x.EncargoId, x.Tipo, x.Referencia, x.Dias }).IsUnique();
            b.HasOne(x => x.Encargo).WithMany().HasForeignKey(x => x.EncargoId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<PtEncargoLimite>(b =>
        {
            b.Property(x => x.Motivo).HasMaxLength(500).IsRequired();
            b.Property(x => x.UserNombre).HasMaxLength(200).IsRequired();
            b.HasIndex(x => new { x.EncargoId, x.Fecha });
            b.HasOne(x => x.Encargo).WithMany().HasForeignKey(x => x.EncargoId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<PtSuplencia>(b =>
        {
            b.Property(x => x.Motivo).HasMaxLength(300).IsRequired();
            b.Property(x => x.RegistradaPor).HasMaxLength(200).IsRequired();
            b.Property(x => x.RevocadaPor).HasMaxLength(200);
            b.HasIndex(x => new { x.TenantId, x.DeId, x.Desde });
            b.HasOne(x => x.De).WithMany().HasForeignKey(x => x.DeId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne(x => x.Suplente).WithMany().HasForeignKey(x => x.SuplenteId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<PtConcepto>(b =>
        {
            b.Property(x => x.Clave).HasMaxLength(10).IsRequired();
            b.HasIndex(x => new { x.TenantId, x.Clave }).IsUnique();
            b.HasOne(x => x.Subcategoria).WithMany().HasForeignKey(x => x.SubcategoriaId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<PtCargo>(b =>
        {
            b.Property(x => x.Rol).HasConversion<string>().HasMaxLength(20);
            b.HasIndex(x => new { x.TenantId, x.Rol }).IsUnique();
            b.HasOne(x => x.OrgUnit).WithMany().HasForeignKey(x => x.OrgUnitId).OnDelete(DeleteBehavior.Restrict);
        });

        // ADR-0269: captura del cliente. Todo vive con su encargo (Cascade); personas y clientes no se arrastran.
        modelBuilder.Entity<PtAcceso>(b =>
        {
            b.Property(x => x.Rol).HasConversion<string>().HasMaxLength(20);
            b.HasIndex(x => new { x.TenantUserId, x.ClienteId }).IsUnique();
            b.HasOne(x => x.Cliente).WithMany().HasForeignKey(x => x.ClienteId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne(x => x.TenantUser).WithMany().HasForeignKey(x => x.TenantUserId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<PtAccesoFormulario>(b =>
        {
            b.Property(x => x.Formulario).HasConversion<string>().HasMaxLength(5);
            b.HasIndex(x => new { x.AccesoId, x.EncargoId, x.Formulario }).IsUnique();
            b.HasOne(x => x.Acceso).WithMany(a => a.Formularios).HasForeignKey(x => x.AccesoId).OnDelete(DeleteBehavior.Cascade);
            b.HasOne(x => x.Encargo).WithMany().HasForeignKey(x => x.EncargoId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<PtInvitacion>(b =>
        {
            b.Property(x => x.Nombre).HasMaxLength(200).IsRequired();
            b.Property(x => x.Correo).HasMaxLength(200).IsRequired();
            b.Property(x => x.Rol).HasConversion<string>().HasMaxLength(20);
            b.Property(x => x.Formularios).HasMaxLength(60).IsRequired();
            b.Property(x => x.InvitadaPor).HasMaxLength(200).IsRequired();
            b.HasIndex(x => new { x.EncargoId, x.Correo }).IsUnique();
            b.HasOne(x => x.Cliente).WithMany().HasForeignKey(x => x.ClienteId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne(x => x.Encargo).WithMany().HasForeignKey(x => x.EncargoId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<PtCorreo>(b =>
        {
            b.Property(x => x.Para).HasMaxLength(200).IsRequired();
            b.Property(x => x.Nombre).HasMaxLength(200).IsRequired();
            b.Property(x => x.Asunto).HasMaxLength(200).IsRequired();
            b.Property(x => x.Texto).HasMaxLength(1000).IsRequired();
            b.Property(x => x.Ruta).HasMaxLength(200).IsRequired();
            b.Property(x => x.Estado).HasConversion<string>().HasMaxLength(20);
            b.Property(x => x.Error).HasMaxLength(500);
            b.HasIndex(x => new { x.TenantId, x.Estado, x.Fecha });
            b.HasOne(x => x.Encargo).WithMany().HasForeignKey(x => x.EncargoId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<PtFormulario>(b =>
        {
            b.Property(x => x.Clave).HasConversion<string>().HasMaxLength(5);
            b.Property(x => x.Estado).HasConversion<string>().HasMaxLength(20);
            b.Property(x => x.MotivoNoAplica).HasMaxLength(500);
            b.Property(x => x.DatosJson).HasColumnType(jsonColumnType).IsRequired();
            b.Property(x => x.EnviadoPor).HasMaxLength(200);
            b.Property(x => x.AceptadoPor).HasMaxLength(200);
            b.Property(x => x.UltimaDevolucion).HasMaxLength(1000);
            b.Property(x => x.CamposAbiertos).HasMaxLength(1000);
            b.Property(x => x.CamposCambiados).HasMaxLength(1000);
            b.Property(x => x.PedidoPor).HasMaxLength(200);
            b.Property(x => x.PedidoMotivo).HasMaxLength(500);
            b.Property(x => x.PedidoRespuesta).HasMaxLength(500);
            b.Property(x => x.Version).IsConcurrencyToken();
            b.HasIndex(x => new { x.EncargoId, x.Clave }).IsUnique();
            b.HasOne(x => x.Encargo).WithMany().HasForeignKey(x => x.EncargoId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<PtFormularioVersion>(b =>
        {
            b.Property(x => x.Motivo).HasConversion<string>().HasMaxLength(20);
            b.Property(x => x.DatosJson).HasColumnType(jsonColumnType).IsRequired();
            b.Property(x => x.BrechasJson).HasColumnType(jsonColumnType).IsRequired();
            b.Property(x => x.Nota).HasMaxLength(1000);
            b.Property(x => x.UserNombre).HasMaxLength(200).IsRequired();
            b.HasIndex(x => new { x.FormularioId, x.Numero }).IsUnique();
            b.HasOne(x => x.Formulario).WithMany().HasForeignKey(x => x.FormularioId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<PtFormularioObservacion>(b =>
        {
            b.Property(x => x.Campo).HasMaxLength(60).IsRequired();
            b.Property(x => x.Estado).HasConversion<string>().HasMaxLength(20);
            b.Property(x => x.Texto).HasMaxLength(1000).IsRequired();
            b.Property(x => x.Por).HasMaxLength(200).IsRequired();
            b.Property(x => x.HuellaValor).HasMaxLength(64).IsRequired();
            b.Property(x => x.Respuesta).HasMaxLength(1000);
            b.Property(x => x.RespondidaPor).HasMaxLength(200);
            b.Property(x => x.CerradaPor).HasMaxLength(200);
            b.HasIndex(x => new { x.FormularioId, x.Campo });
            b.HasOne(x => x.Formulario).WithMany().HasForeignKey(x => x.FormularioId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<PtBrecha>(b =>
        {
            b.Property(x => x.Campo).HasMaxLength(60).IsRequired();
            b.Property(x => x.Estado).HasConversion<string>().HasMaxLength(20);
            b.Property(x => x.Motivo).HasMaxLength(500).IsRequired();
            b.Property(x => x.Por).HasMaxLength(200).IsRequired();
            b.Property(x => x.DecididaPor).HasMaxLength(200);
            b.Property(x => x.MotivoDecision).HasMaxLength(500);
            b.HasIndex(x => new { x.FormularioId, x.Campo });
            b.HasOne(x => x.Formulario).WithMany().HasForeignKey(x => x.FormularioId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<PtArchivo>(b =>
        {
            b.Property(x => x.Formulario).HasConversion<string>().HasMaxLength(5);
            b.Property(x => x.Campo).HasMaxLength(60);
            b.Property(x => x.Nombre).HasMaxLength(260).IsRequired();
            b.Property(x => x.Sha256).HasMaxLength(64).IsRequired();
            b.Property(x => x.PorNombre).HasMaxLength(200).IsRequired();
            b.Property(x => x.Alertas).HasMaxLength(2000);
            b.Property(x => x.AvisoCliente).HasMaxLength(500);
            b.HasIndex(x => new { x.EncargoId, x.Numero, x.VersionArchivo }).IsUnique();
            b.HasOne(x => x.Encargo).WithMany().HasForeignKey(x => x.EncargoId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<PtCompuertaEvento>(b =>
        {
            b.Property(x => x.Compuerta).HasConversion<string>().HasMaxLength(5);
            b.Property(x => x.Accion).HasConversion<string>().HasMaxLength(25);
            b.Property(x => x.Nota).HasMaxLength(1000);
            b.Property(x => x.UserNombre).HasMaxLength(200).IsRequired();
            b.HasIndex(x => new { x.EncargoId, x.Compuerta, x.Orden }).IsUnique();
            b.HasOne(x => x.Encargo).WithMany().HasForeignKey(x => x.EncargoId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<PtEncargoCifra>(b =>
        {
            b.Property(x => x.Clave).HasConversion<string>().HasMaxLength(20);
            b.Property(x => x.Estado).HasConversion<string>().HasMaxLength(15);
            b.Property(x => x.Valor).HasPrecision(20, 2);
            b.Property(x => x.ValorLeido).HasPrecision(20, 2);
            b.Property(x => x.FuenteLeida).HasMaxLength(300);
            b.Property(x => x.Fuente).HasMaxLength(300).IsRequired();
            b.Property(x => x.ValidadaPor).HasMaxLength(200);
            b.HasIndex(x => new { x.EncargoId, x.Clave }).IsUnique();
            b.HasOne(x => x.Encargo).WithMany().HasForeignKey(x => x.EncargoId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<PtPaquete1125>(b =>
        {
            b.ToTable("pt_paquetes_1125");
            b.Property(x => x.Estado).HasConversion<string>().HasMaxLength(15);
            b.Property(x => x.Huella).HasMaxLength(64).IsRequired();
            foreach (var total in new[] { nameof(PtPaquete1125.TotalIngresos), nameof(PtPaquete1125.TotalEgresos), nameof(PtPaquete1125.TotalOtras), nameof(PtPaquete1125.TotalInformacion), nameof(PtPaquete1125.SaldoRecibidos), nameof(PtPaquete1125.SaldoOtorgados) })
            {
                b.Property(total).HasPrecision(20, 2);
            }
            b.Property(x => x.TablaJson).HasColumnType(jsonColumnType).IsRequired();
            b.Property(x => x.NombreXml).HasMaxLength(120).IsRequired();
            b.Property(x => x.GeneradoPor).HasMaxLength(200).IsRequired();
            b.Property(x => x.MotivoDesactualizado).HasMaxLength(500);
            b.HasIndex(x => new { x.EncargoId, x.Numero }).IsUnique();
            b.HasOne(x => x.Encargo).WithMany().HasForeignKey(x => x.EncargoId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<PtAnalisis>(b =>
        {
            b.ToTable("pt_analisis");
            b.Property(x => x.RevisionIa).HasMaxLength(8000);
            b.Property(x => x.RevisionIaSobre).HasMaxLength(60);
            b.Property(x => x.RevisionIaPor).HasMaxLength(200);
            b.Property(x => x.Tipo).HasMaxLength(2).IsRequired();
            b.Property(x => x.Metodo).HasMaxLength(5);
            b.Property(x => x.Pli).HasMaxLength(10);
            foreach (var texto in new[] { nameof(PtAnalisis.CriterioHechos), nameof(PtAnalisis.CriterioInformacion), nameof(PtAnalisis.CriterioComparabilidad), nameof(PtAnalisis.CriterioAjustes) }) { b.Property(texto).HasMaxLength(4000); }
            b.Property(x => x.DescartesJson).HasColumnType(jsonColumnType).IsRequired();
            b.Property(x => x.MetodoPor).HasMaxLength(200);
            foreach (var cifra in new[] { nameof(PtAnalisis.Ingresos), nameof(PtAnalisis.Costos), nameof(PtAnalisis.CostoVentas), nameof(PtAnalisis.Activos), nameof(PtAnalisis.AjusteMonto) }) { b.Property(cifra).HasPrecision(20, 2); }
            b.Property(x => x.Indicador).HasPrecision(20, 4);
            b.Property(x => x.IndicadorAjustado).HasPrecision(20, 4);
            foreach (var texto in new[] { nameof(PtAnalisis.FuenteCifras), nameof(PtAnalisis.IndicadorSoporte), nameof(PtAnalisis.AjustesSoporte), nameof(PtAnalisis.PlurianualMotivo), nameof(PtAnalisis.PoliticaPrecio), nameof(PtAnalisis.FormulaPrecio), nameof(PtAnalisis.MotivoSinPc), nameof(PtAnalisis.Garantia), nameof(PtAnalisis.Solvencia), nameof(PtAnalisis.ConfirmadoSoporte) }) { b.Property(texto).HasMaxLength(1000); }
            b.Property(x => x.TiposAjuste).HasMaxLength(20);
            b.Property(x => x.Calificacion).HasMaxLength(20);
            b.Property(x => x.FuentePrecio).HasConversion<string>().HasMaxLength(25);
            b.Property(x => x.ConfirmadoHuella).HasMaxLength(64);
            b.Property(x => x.ConfirmadoPor).HasMaxLength(200);
            b.HasIndex(x => new { x.EncargoId, x.Tipo, x.OperacionId });
            b.HasOne(x => x.Encargo).WithMany().HasForeignKey(x => x.EncargoId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<PtComparable>(b =>
        {
            b.Property(x => x.Nombre).HasMaxLength(200).IsRequired();
            b.Property(x => x.Valor).HasPrecision(20, 4);
            b.Property(x => x.Anios).HasMaxLength(300);
            b.Property(x => x.Fuente).HasMaxLength(300);
            b.Property(x => x.Estado).HasConversion<string>().HasMaxLength(15);
            b.HasIndex(x => new { x.AnalisisId, x.Orden });
            b.HasOne(x => x.Analisis).WithMany(x => x.Comparables).HasForeignKey(x => x.AnalisisId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<PtComparableCambio>(b =>
        {
            b.Property(x => x.Estado).HasConversion<string>().HasMaxLength(15);
            b.Property(x => x.Motivo).HasMaxLength(500).IsRequired();
            b.Property(x => x.Por).HasMaxLength(200).IsRequired();
            b.HasOne(x => x.Comparable).WithMany(x => x.Cambios).HasForeignKey(x => x.ComparableId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<PtConsultaExterna>(b =>
        {
            b.Property(x => x.Fuente).HasMaxLength(200).IsRequired();
            b.Property(x => x.Motivo).HasMaxLength(500).IsRequired();
            b.Property(x => x.Estado).HasConversion<string>().HasMaxLength(15);
            b.Property(x => x.PedidaPor).HasMaxLength(200).IsRequired();
            b.Property(x => x.DecididaPor).HasMaxLength(200);
            b.Property(x => x.MotivoDecision).HasMaxLength(500);
            b.HasIndex(x => new { x.EncargoId, x.Numero }).IsUnique();
            b.HasOne(x => x.Encargo).WithMany().HasForeignKey(x => x.EncargoId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<PtSoporteJnc>(b =>
        {
            foreach (var texto in new[] { nameof(PtSoporteJnc.Funciones), nameof(PtSoporteJnc.Activos), nameof(PtSoporteJnc.Riesgos), nameof(PtSoporteJnc.Costos) }) { b.Property(texto).HasMaxLength(2000); }
            b.HasIndex(x => new { x.EncargoId, x.VinculadoId }).IsUnique();
            b.HasOne(x => x.Encargo).WithMany().HasForeignKey(x => x.EncargoId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<PtBibliotecaVersion>(b =>
        {
            b.Property(x => x.Estado).HasConversion<string>().HasMaxLength(15);
            b.Property(x => x.Cambio).HasMaxLength(500).IsRequired();
            b.Property(x => x.SeccionesJson).HasColumnType(jsonColumnType).IsRequired();
            b.Property(x => x.PreparadaPor).HasMaxLength(200).IsRequired();
            b.Property(x => x.DecididaPor).HasMaxLength(200);
            b.Property(x => x.Nota).HasMaxLength(500);
            b.HasIndex(x => new { x.TenantId, x.Numero }).IsUnique();
        });
        modelBuilder.Entity<PtDocumentoSeccion>(b =>
        {
            b.Property(x => x.Codigo).HasMaxLength(10).IsRequired();
            b.Property(x => x.Estado).HasConversion<string>().HasMaxLength(15);
            b.Property(x => x.Texto).IsRequired();
            b.Property(x => x.DatosJson).HasColumnType(jsonColumnType).IsRequired();
            b.Property(x => x.Por).HasMaxLength(200).IsRequired();
            b.Property(x => x.Numero).IsConcurrencyToken();
            b.HasIndex(x => new { x.EncargoId, x.Codigo }).IsUnique();
            b.HasOne(x => x.Encargo).WithMany().HasForeignKey(x => x.EncargoId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<PtDocumentoTexto>(b =>
        {
            b.Property(x => x.Estado).HasConversion<string>().HasMaxLength(15);
            b.Property(x => x.Texto).IsRequired();
            b.Property(x => x.Accion).HasMaxLength(200).IsRequired();
            b.Property(x => x.Por).HasMaxLength(200).IsRequired();
            b.HasIndex(x => new { x.SeccionId, x.Numero }).IsUnique();
            b.HasOne(x => x.Seccion).WithMany().HasForeignKey(x => x.SeccionId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<PtHallazgo>(b =>
        {
            b.Property(x => x.Severidad).HasConversion<string>().HasMaxLength(5);
            b.Property(x => x.Tipo).HasConversion<string>().HasMaxLength(20);
            b.Property(x => x.Estado).HasConversion<string>().HasMaxLength(15);
            b.Property(x => x.Ubicacion).HasMaxLength(200).IsRequired();
            b.Property(x => x.Dice).HasMaxLength(2000).IsRequired();
            b.Property(x => x.Evidencia).HasMaxLength(2000);
            b.Property(x => x.Efecto).HasMaxLength(2000);
            b.Property(x => x.Correccion).HasMaxLength(2000);
            b.Property(x => x.Resolucion).HasMaxLength(2000);
            b.Property(x => x.Falta).HasMaxLength(2000);
            b.Property(x => x.Por).HasMaxLength(200).IsRequired();
            b.Property(x => x.ResueltoPor).HasMaxLength(200);
            b.HasIndex(x => new { x.EncargoId, x.Estado });
            b.HasOne(x => x.Encargo).WithMany().HasForeignKey(x => x.EncargoId).OnDelete(DeleteBehavior.Cascade);
            b.HasOne(x => x.Archivo).WithMany().HasForeignKey(x => x.ArchivoId).OnDelete(DeleteBehavior.NoAction);
        });
        modelBuilder.Entity<PtRevisionCalidad>(b =>
        {
            b.Property(x => x.Huella).HasMaxLength(64).IsRequired();
            b.Property(x => x.HallazgosJson).HasColumnType(jsonColumnType).IsRequired();
            b.Property(x => x.Conclusion).HasMaxLength(2000).IsRequired();
            b.Property(x => x.Por).HasMaxLength(200).IsRequired();
            b.HasIndex(x => new { x.EncargoId, x.Ronda }).IsUnique();
            b.HasOne(x => x.Encargo).WithMany().HasForeignKey(x => x.EncargoId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<PtPublicacion>(b =>
        {
            b.Property(x => x.Motivo).HasMaxLength(500);
            b.Property(x => x.HuellaJson).HasColumnType(jsonColumnType).IsRequired();
            b.Property(x => x.AprobadaPor).HasMaxLength(200).IsRequired();
            b.Property(x => x.PublicadaPor).HasMaxLength(200).IsRequired();
            b.Property(x => x.AjusteVistoPor).HasMaxLength(200);
            b.Property(x => x.Ajuste).HasPrecision(20, 2);
            b.HasIndex(x => new { x.EncargoId, x.Numero }).IsUnique();
            b.HasOne(x => x.Encargo).WithMany().HasForeignKey(x => x.EncargoId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<PtEntregable>(b =>
        {
            b.Property(x => x.Tipo).HasConversion<string>().HasMaxLength(15);
            b.Property(x => x.Nombre).HasMaxLength(200).IsRequired();
            b.Property(x => x.Sha256).HasMaxLength(64).IsRequired();
            b.HasIndex(x => new { x.PublicacionId, x.Tipo }).IsUnique();
            b.HasOne(x => x.Publicacion).WithMany(p => p.Entregables).HasForeignKey(x => x.PublicacionId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<PtDescarga>(b =>
        {
            b.Property(x => x.Nombre).HasMaxLength(200).IsRequired();
            b.Property(x => x.Ip).HasMaxLength(64);
            b.HasIndex(x => x.EntregableId);
            b.HasOne(x => x.Entregable).WithMany().HasForeignKey(x => x.EntregableId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<PtPropuestaMejora>(b =>
        {
            b.Property(x => x.Tipo).HasConversion<string>().HasMaxLength(20);
            b.Property(x => x.Estado).HasConversion<string>().HasMaxLength(15);
            b.Property(x => x.Seccion).HasMaxLength(10).IsRequired();
            b.Property(x => x.Texto).HasMaxLength(500).IsRequired();
            b.Property(x => x.PropuestaPor).HasMaxLength(200).IsRequired();
            b.HasIndex(x => new { x.TenantId, x.Tipo });
        });
        modelBuilder.Entity<PtEnlaceAprobacion>(b =>
        {
            b.Property(x => x.Para).HasMaxLength(200).IsRequired();
            b.Property(x => x.CreadoPor).HasMaxLength(200).IsRequired();
            b.Property(x => x.Resultado).HasMaxLength(20);
            b.HasIndex(x => x.EncargoId);
            b.HasOne(x => x.Encargo).WithMany().HasForeignKey(x => x.EncargoId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<PtRespuestaDian>(b =>
        {
            b.Property(x => x.NombreXml).HasMaxLength(200).IsRequired();
            b.Property(x => x.ErroresJson).IsRequired();
            b.Property(x => x.Por).HasMaxLength(200).IsRequired();
            b.HasIndex(x => new { x.EncargoId, x.Orden }).IsUnique();
            b.HasOne(x => x.Encargo).WithMany().HasForeignKey(x => x.EncargoId).OnDelete(DeleteBehavior.Cascade);
            b.HasOne(x => x.Archivo).WithMany().HasForeignKey(x => x.ArchivoId).OnDelete(DeleteBehavior.NoAction);
        });
        modelBuilder.Entity<PtAcuse>(b =>
        {
            b.Property(x => x.Obligacion).HasConversion<string>().HasMaxLength(5);
            b.Property(x => x.Formulario).HasMaxLength(10).IsRequired();
            b.Property(x => x.Numero).HasMaxLength(30);
            b.Property(x => x.Por).HasMaxLength(200).IsRequired();
            b.HasIndex(x => new { x.EncargoId, x.Obligacion, x.Orden }).IsUnique();
            b.HasOne(x => x.Encargo).WithMany().HasForeignKey(x => x.EncargoId).OnDelete(DeleteBehavior.Cascade);
            b.HasOne(x => x.Archivo).WithMany().HasForeignKey(x => x.ArchivoId).OnDelete(DeleteBehavior.NoAction);
        });
        modelBuilder.Entity<PtCbcJurisdiccion>(b =>
        {
            b.Property(x => x.Pais).HasMaxLength(60).IsRequired();
            foreach (var p in b.Metadata.GetProperties().Where(p => p.ClrType == typeof(decimal?)).Select(p => p.Name).ToList()) { b.Property(p).HasPrecision(24, 2); }
            b.HasIndex(x => new { x.EncargoId, x.Pais }).IsUnique();
            b.HasOne(x => x.Encargo).WithMany().HasForeignKey(x => x.EncargoId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<PtCbcEntidad>(b =>
        {
            b.Property(x => x.Pais).HasMaxLength(60).IsRequired();
            b.Property(x => x.Nombre).HasMaxLength(200).IsRequired();
            b.Property(x => x.TaxId).HasMaxLength(40);
            b.Property(x => x.Actividades).HasMaxLength(40).IsRequired();
            b.HasIndex(x => x.EncargoId);
            b.HasOne(x => x.Encargo).WithMany().HasForeignKey(x => x.EncargoId).OnDelete(DeleteBehavior.Cascade);
        });

        // ADR-0263: Conciliacion bancaria. Los Id nacen en la aplicacion y el motor trabaja sobre el agregado cargado:
        // con ValueGeneratedNever, lo que agrega a una coleccion se guarda como fila nueva. Una conciliacion se anula, no se borra.
        modelBuilder.Entity<CbanCuenta>(b =>
        {
            b.Property(x => x.Banco).HasMaxLength(120).IsRequired();
            b.Property(x => x.Numero).HasMaxLength(40).IsRequired();
            b.Property(x => x.Tipo).HasConversion<string>().HasMaxLength(20);
            b.Property(x => x.CuentaContable).HasMaxLength(20).IsRequired();
            b.Property(x => x.CentroCosto).HasMaxLength(40);
            b.Property(x => x.Nit).HasMaxLength(30);
            b.HasIndex(x => new { x.TenantId, x.CuentaContable });
        });
        modelBuilder.Entity<CbanPlantilla>(b =>
        {
            b.Property(x => x.Nombre).HasMaxLength(120).IsRequired();
            b.Property(x => x.SeparadorDecimal).HasMaxLength(1).IsRequired();
            b.Property(x => x.ColumnasJson).HasColumnType(jsonColumnType);
            b.HasIndex(x => new { x.TenantId, x.Nombre }).IsUnique();
        });
        modelBuilder.Entity<CbanClase>(b =>
        {
            b.Property(x => x.Codigo).HasMaxLength(40).IsRequired();
            b.Property(x => x.Nombre).HasMaxLength(80).IsRequired();
            b.Property(x => x.Tipo).HasConversion<string>().HasMaxLength(20);
            b.Property(x => x.CuentaContable).HasMaxLength(20);
            b.Property(x => x.NombreCuenta).HasMaxLength(120);
            b.HasIndex(x => new { x.TenantId, x.Codigo }).IsUnique();
        });
        modelBuilder.Entity<CbanRegla>(b =>
        {
            b.Property(x => x.Codigo).HasMaxLength(30).IsRequired();
            b.Property(x => x.Tolerancia).HasPrecision(18, 2);
            b.Property(x => x.Limite).HasPrecision(9, 2);
            b.HasIndex(x => new { x.TenantId, x.Codigo }).IsUnique();
        });
        modelBuilder.Entity<CbanAjustes>(b =>
        {
            b.Property(x => x.CuentaGmfNoDeducible).HasMaxLength(20).IsRequired();
            b.Property(x => x.CuentasJson).HasColumnType(jsonColumnType);
            b.HasIndex(x => x.TenantId).IsUnique();
        });
        modelBuilder.Entity<CbanCampo>(b =>
        {
            b.Property(x => x.FieldKey).HasMaxLength(60).IsRequired();
            b.Property(x => x.Label).HasMaxLength(120).IsRequired();
            b.Property(x => x.Type).HasMaxLength(20).IsRequired();
            b.Property(x => x.OptionsJson).HasColumnType(jsonColumnType);
            b.HasIndex(x => new { x.TenantId, x.FieldKey }).IsUnique();
        });
        modelBuilder.Entity<CbanConciliacion>(b =>
        {
            b.Property(x => x.Codigo).HasMaxLength(20).IsRequired();
            b.Property(x => x.Estado).HasConversion<string>().HasMaxLength(20);
            b.Property(x => x.EstadoAntesDeSuspender).HasConversion<string>().HasMaxLength(20);
            foreach (var saldo in new[] { "SaldoInicialBanco", "SaldoInicialLibros", "SaldoFinalBanco", "SaldoFinalLibros", "SaldoLibrosAjustado", "SaldoLibrosPesos" })
            {
                b.Property<decimal?>(saldo).HasPrecision(18, 2);
            }
            b.Property(x => x.ManosJson).HasColumnType(jsonColumnType);
            b.Property(x => x.Motivo).HasMaxLength(1000);
            b.Property(x => x.EnPausaPor).HasMaxLength(20);
            b.Property(x => x.Version).IsConcurrencyToken();
            b.HasIndex(x => new { x.TenantId, x.Codigo }).IsUnique();
            b.HasIndex(x => new { x.TenantId, x.CuentaId, x.Periodo });
            b.HasOne(x => x.Cuenta).WithMany().HasForeignKey(x => x.CuentaId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<CbanRenglon>(b =>
        {
            b.Property(x => x.Id).ValueGeneratedNever();
            b.Property(x => x.Estado).HasConversion<string>().HasMaxLength(20);
            b.Property(x => x.Metodo).HasConversion<string>().HasMaxLength(20);
            b.Property(x => x.Regla).HasMaxLength(80);
            b.Property(x => x.ClaseCodigo).HasMaxLength(40);
            b.Property(x => x.Tercero).HasMaxLength(200);
            b.Property(x => x.Nit).HasMaxLength(30);
            b.Property(x => x.Observacion).HasMaxLength(1000);
            b.Property(x => x.PartesJson).HasColumnType(jsonColumnType);
            b.Property(x => x.CamposJson).HasColumnType(jsonColumnType);
            b.Property(x => x.MarcaColor).HasMaxLength(20);
            b.Property(x => x.Decision).HasMaxLength(20);
            b.HasIndex(x => new { x.TenantId, x.ConciliacionId, x.Numero });
            b.HasIndex(x => new { x.TenantId, x.ClaseCodigo });
            b.HasOne(x => x.Conciliacion).WithMany(c => c.Renglones).HasForeignKey(x => x.ConciliacionId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<CbanMovimiento>(b =>
        {
            b.Property(x => x.Id).ValueGeneratedNever();
            b.Property(x => x.Lado).HasConversion<string>().HasMaxLength(10);
            b.Property(x => x.Descripcion).HasMaxLength(500).IsRequired();
            b.Property(x => x.Referencia).HasMaxLength(100);
            b.Property(x => x.TipoComprobante).HasMaxLength(20);
            b.Property(x => x.Comprobante).HasMaxLength(60);
            b.Property(x => x.Tercero).HasMaxLength(200);
            b.Property(x => x.Nit).HasMaxLength(30);
            b.Property(x => x.Valor).HasPrecision(18, 2);
            b.HasIndex(x => new { x.TenantId, x.ConciliacionId });
            b.HasOne<CbanConciliacion>().WithMany(c => c.Movimientos).HasForeignKey(x => x.ConciliacionId).OnDelete(DeleteBehavior.Cascade);
            b.HasOne(x => x.Renglon).WithMany(r => r.Movimientos).HasForeignKey(x => x.RenglonId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<CbanArchivo>(b =>
        {
            b.Property(x => x.Id).ValueGeneratedNever();
            b.Property(x => x.Lado).HasConversion<string>().HasMaxLength(10);
            b.Property(x => x.Nombre).HasMaxLength(260).IsRequired();
            b.Property(x => x.Huella).HasMaxLength(64).IsRequired();
            b.HasIndex(x => new { x.TenantId, x.ConciliacionId, x.Huella }).IsUnique();
            b.HasOne<CbanConciliacion>().WithMany(c => c.Archivos).HasForeignKey(x => x.ConciliacionId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<CbanComprobante>(b =>
        {
            b.Property(x => x.Id).ValueGeneratedNever();
            b.Property(x => x.Codigo).HasMaxLength(20).IsRequired();
            b.Property(x => x.Concepto).HasMaxLength(120).IsRequired();
            b.Property(x => x.Estado).HasConversion<string>().HasMaxLength(20);
            b.Property(x => x.Motivo).HasMaxLength(1000);
            b.Property(x => x.NumeroErp).HasMaxLength(60);
            b.HasIndex(x => new { x.TenantId, x.Codigo }).IsUnique();
            b.HasOne<CbanConciliacion>().WithMany(c => c.Comprobantes).HasForeignKey(x => x.ConciliacionId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<CbanComprobanteLinea>(b =>
        {
            b.Property(x => x.Id).ValueGeneratedNever();
            b.Property(x => x.CuentaContable).HasMaxLength(20).IsRequired();
            b.Property(x => x.NombreCuenta).HasMaxLength(160).IsRequired();
            b.Property(x => x.Tercero).HasMaxLength(200);
            b.Property(x => x.Nit).HasMaxLength(30);
            b.Property(x => x.Debito).HasPrecision(18, 2);
            b.Property(x => x.Credito).HasPrecision(18, 2);
            b.HasIndex(x => new { x.TenantId, x.ComprobanteId });
            b.HasOne<CbanComprobante>().WithMany(c => c.Lineas).HasForeignKey(x => x.ComprobanteId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<CbanTasa>(b =>
        {
            b.Property(x => x.Id).ValueGeneratedNever();
            b.Property(x => x.Valor).HasPrecision(18, 6);
            b.HasIndex(x => new { x.TenantId, x.ConciliacionId, x.Fecha }).IsUnique();
            b.HasOne<CbanConciliacion>().WithMany(c => c.Tasas).HasForeignKey(x => x.ConciliacionId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<CbanTarea>(b =>
        {
            b.Property(x => x.TaskNumber).HasMaxLength(40);
            b.HasIndex(x => new { x.TenantId, x.ConciliacionId });
            b.HasOne<CbanConciliacion>().WithMany().HasForeignKey(x => x.ConciliacionId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<CbanBitacora>(b =>
        {
            b.Property(x => x.Id).ValueGeneratedNever();
            b.Property(x => x.Texto).HasMaxLength(600).IsRequired();
            b.Property(x => x.Motivo).HasMaxLength(1000);
            b.HasIndex(x => new { x.TenantId, x.ConciliacionId, x.Fecha });
            b.HasOne<CbanConciliacion>().WithMany(c => c.Bitacora).HasForeignKey(x => x.ConciliacionId).OnDelete(DeleteBehavior.Cascade);
        });

        // ADR-0232: Historico de gran volumen (Pronosticos). El registro no tiene FK a la carga (sobrevive a ella) y
        // solo se escribe en bloque (IHistoricoStore). Todo vive y muere con su tabla (Cascade).
        modelBuilder.Entity<HistoricoContenedor>(b =>
        {
            b.Property(x => x.ColumnasJson).HasColumnType(jsonColumnType).IsRequired();
            b.HasIndex(x => x.ContainerId).IsUnique();
            b.HasIndex(x => x.TenantId);
            b.HasOne(x => x.Container).WithMany().HasForeignKey(x => x.ContainerId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<HistoricoRegistro>(b =>
        {
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).ValueGeneratedOnAdd();
            b.Property(x => x.Clave).HasMaxLength(16).IsRequired();
            b.Property(x => x.Documento).HasMaxLength(200).IsRequired();
            b.Property(x => x.Articulo).HasMaxLength(120).IsRequired();
            b.Property(x => x.Bodega).HasMaxLength(80);
            b.Property(x => x.Cliente).HasMaxLength(160);
            b.Property(x => x.Proveedor).HasMaxLength(160);
            b.Property(x => x.Cantidad).HasPrecision(18, 4);
            b.Property(x => x.Precio).HasPrecision(18, 4);
            b.Property(x => x.Costo).HasPrecision(18, 4);
            // El contenedor ya es de un solo tenant: va primero y asi el mismo indice sirve a la FK.
            b.HasIndex(x => new { x.Clave, x.ContainerId }).IsUnique();
            b.HasIndex(x => new { x.ContainerId, x.Articulo, x.Fecha });
            b.HasIndex(x => new { x.ContainerId, x.Fecha });
            b.HasOne<DataContainer>().WithMany().HasForeignKey(x => x.ContainerId).OnDelete(DeleteBehavior.Cascade);
        });
        // Carga masiva de contactos (ADR-0247): las filas viven y mueren con su carga.
        modelBuilder.Entity<ContactBulkImport>(b =>
        {
            b.Property(x => x.Estado).HasConversion<string>().HasMaxLength(20);
            b.Property(x => x.Archivo).HasMaxLength(260);
            b.Property(x => x.ColumnasJson).HasColumnType(jsonColumnType);
            b.Property(x => x.FijosJson).HasColumnType(jsonColumnType);
            b.Property(x => x.ResumenJson).HasColumnType(jsonColumnType);
            b.Property(x => x.Detalle).HasMaxLength(1000);
            b.HasIndex(x => new { x.TenantId, x.CreatedAt });
            b.HasIndex(x => x.Estado);
        });
        modelBuilder.Entity<ContactBulkImportRow>(b =>
        {
            b.Property(x => x.Accion).HasConversion<string>().HasMaxLength(20);
            b.Property(x => x.Nombre).HasMaxLength(200);
            b.Property(x => x.Mensaje).HasMaxLength(1000);
            b.Property(x => x.Aviso).HasMaxLength(1000);
            b.Property(x => x.DatosJson).HasColumnType(jsonColumnType).IsRequired();
            b.Property(x => x.AntesJson).HasColumnType(jsonColumnType);
            b.Property(x => x.DespuesJson).HasColumnType(jsonColumnType);
            b.HasIndex(x => new { x.CargaId, x.Fila }).IsUnique();
            b.HasIndex(x => new { x.TenantId, x.TerceroId });
            b.HasOne(x => x.Carga).WithMany().HasForeignKey(x => x.CargaId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<HistoricoCarga>(b =>
        {
            b.Property(x => x.Origen).HasConversion<string>().HasMaxLength(20);
            b.Property(x => x.Estado).HasConversion<string>().HasMaxLength(20);
            b.Property(x => x.Nombre).HasMaxLength(260).IsRequired();
            b.Property(x => x.Ruta).HasMaxLength(500);
            b.Property(x => x.Equipo).HasMaxLength(120);
            b.Property(x => x.MapeoJson).HasColumnType(jsonColumnType);
            b.Property(x => x.RevisionJson).HasColumnType(jsonColumnType);
            b.Property(x => x.Detalle).HasMaxLength(1000);
            b.HasIndex(x => new { x.TenantId, x.ContainerId, x.CreatedAt });
            b.HasIndex(x => new { x.Estado, x.Equipo });
            b.HasOne(x => x.Container).WithMany().HasForeignKey(x => x.ContainerId).OnDelete(DeleteBehavior.Cascade);
        });
        // Resumenes (ADR-0233): los escribe solo IHistoricoStore.ResumirAsync, en bloque. Clave natural: no llevan Id.
        modelBuilder.Entity<HistoricoDia>(b =>
        {
            b.HasKey(x => new { x.ContainerId, x.Fecha });
            b.Property(x => x.Cantidad).HasPrecision(28, 4);
            b.Property(x => x.Valor).HasPrecision(28, 4);
            b.HasOne<DataContainer>().WithMany().HasForeignKey(x => x.ContainerId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<HistoricoMes>(b =>
        {
            b.HasKey(x => new { x.ContainerId, x.Articulo, x.Mes, x.Bodega });
            b.Property(x => x.Articulo).HasMaxLength(120);
            b.Property(x => x.Bodega).HasMaxLength(80);
            b.Property(x => x.Cantidad).HasPrecision(28, 4);
            b.Property(x => x.Valor).HasPrecision(28, 4);
            b.HasOne<DataContainer>().WithMany().HasForeignKey(x => x.ContainerId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<HistoricoArticulo>(b =>
        {
            b.HasKey(x => new { x.ContainerId, x.Articulo });
            b.Property(x => x.Articulo).HasMaxLength(120);
            b.Property(x => x.Cantidad).HasPrecision(28, 4);
            b.Property(x => x.Valor).HasPrecision(28, 4);
            b.HasOne<DataContainer>().WithMany().HasForeignKey(x => x.ContainerId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<HistoricoMesCero>(b =>
        {
            b.Property(x => x.Articulo).HasMaxLength(120).IsRequired();
            b.Property(x => x.Sugerido).HasPrecision(28, 4);
            b.Property(x => x.Estado).HasConversion<string>().HasMaxLength(20);
            b.HasIndex(x => new { x.ContainerId, x.Articulo, x.Mes }).IsUnique();
            b.HasIndex(x => x.TenantId);
            b.HasOne(x => x.Container).WithMany().HasForeignKey(x => x.ContainerId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<CarteraContenedor>(b =>
        {
            b.Property(x => x.ColumnasJson).HasColumnType(jsonColumnType).IsRequired();
            b.HasIndex(x => x.ContainerId).IsUnique();
            b.HasIndex(x => x.TenantId);
            b.HasOne(x => x.Container).WithMany().HasForeignKey(x => x.ContainerId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ExistenciaContenedor>(b =>
        {
            b.Property(x => x.ColumnasJson).HasColumnType(jsonColumnType).IsRequired();
            b.HasIndex(x => x.ContainerId).IsUnique();
            b.HasIndex(x => x.TenantId);
            b.HasOne(x => x.Container).WithMany().HasForeignKey(x => x.ContainerId).OnDelete(DeleteBehavior.Cascade);
        });
        // ADR-0234: Pronosticos. La corrida y sus resultados viven y mueren con su modelo (Cascade). Sin FK a las tablas de
        // datos a proposito: si borran la tabla, el modelo y lo que ya calculo se quedan.
        modelBuilder.Entity<PronosticoModelo>(b =>
        {
            b.Property(x => x.Nombre).HasMaxLength(120).IsRequired();
            b.Property(x => x.Tipo).HasConversion<string>().HasMaxLength(20);
            b.Property(x => x.Metodos).HasMaxLength(300).IsRequired();
            b.Property(x => x.CamposJson).HasColumnType(jsonColumnType).IsRequired();
            b.Property(x => x.OpcionesJson).HasColumnType(jsonColumnType).IsRequired();
            b.Property(x => x.Cron).HasMaxLength(120);
            b.HasIndex(x => x.TenantId);
            b.HasIndex(x => x.ProximaAt);
        });
        modelBuilder.Entity<PronosticoCorrida>(b =>
        {
            b.Property(x => x.Origen).HasConversion<string>().HasMaxLength(20);
            b.Property(x => x.Estado).HasConversion<string>().HasMaxLength(20);
            b.Property(x => x.Detalle).HasMaxLength(1000);
            b.Property(x => x.ResumenJson).HasColumnType(jsonColumnType);
            b.Property(x => x.BitacoraJson).HasColumnType(jsonColumnType);
            b.Property(x => x.AvanceJson).HasColumnType(jsonColumnType);
            b.HasIndex(x => new { x.TenantId, x.Numero }).IsUnique();
            b.HasIndex(x => new { x.ModeloId, x.CreatedAt });
            b.HasIndex(x => x.Estado);
            b.HasOne<PronosticoModelo>().WithMany().HasForeignKey(x => x.ModeloId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<PronosticoResultado>(b =>
        {
            b.HasKey(x => new { x.CorridaId, x.Articulo });
            b.Property(x => x.Articulo).HasMaxLength(120);
            b.Property(x => x.Estado).HasConversion<string>().HasMaxLength(20);
            b.Property(x => x.Metodo).HasMaxLength(20);
            b.Property(x => x.Mezcla).HasMaxLength(80);
            b.Property(x => x.SerieJson).HasColumnType(jsonColumnType).IsRequired();
            b.Property(x => x.PronosticoJson).HasColumnType(jsonColumnType).IsRequired();
            b.Property(x => x.MetodosJson).HasColumnType(jsonColumnType).IsRequired();
            b.Property(x => x.Ultimos12).HasPrecision(28, 4);
            b.Property(x => x.Proximos12).HasPrecision(28, 4);
            b.Property(x => x.ProximoMes).HasPrecision(28, 4);
            b.Property(x => x.Aviso).HasMaxLength(500);
            b.Property(x => x.CiegasJson).HasColumnType(jsonColumnType);
            b.Property(x => x.Valor12).HasPrecision(28, 4);
            b.Property(x => x.Costo).HasPrecision(18, 4);
            b.Property(x => x.Proveedor).HasMaxLength(160);
            b.HasOne<PronosticoCorrida>().WithMany().HasForeignKey(x => x.CorridaId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<PronosticoCampoValor>(b =>
        {
            b.HasKey(x => new { x.ModeloId, x.Articulo, x.Campo });
            b.Property(x => x.Articulo).HasMaxLength(120);
            b.Property(x => x.Campo).HasMaxLength(80);
            b.Property(x => x.Valor).HasMaxLength(500).IsRequired();
            b.HasOne<PronosticoModelo>().WithMany().HasForeignKey(x => x.ModeloId).OnDelete(DeleteBehavior.Cascade);
        });
        // ADR-0235: el metodo que alguien dejo fijo en un articulo.
        modelBuilder.Entity<PronosticoEleccion>(b =>
        {
            b.HasKey(x => new { x.ModeloId, x.Articulo });
            b.Property(x => x.Articulo).HasMaxLength(120);
            b.Property(x => x.Metodo).HasMaxLength(20).IsRequired();
            b.HasOne<PronosticoModelo>().WithMany().HasForeignKey(x => x.ModeloId).OnDelete(DeleteBehavior.Cascade);
        });
        // ADR-0236: lo que una persona corrige de un articulo, y las compras que aprobo.
        modelBuilder.Entity<PronosticoArticulo>(b =>
        {
            b.HasKey(x => new { x.ModeloId, x.Articulo });
            b.Property(x => x.Articulo).HasMaxLength(120);
            b.Property(x => x.Importancia).HasMaxLength(1);
            b.Property(x => x.Costo).HasPrecision(18, 4);
            b.Property(x => x.Proveedor).HasMaxLength(160);
            b.Property(x => x.Meta).HasPrecision(18, 4);
            b.Property(x => x.Empaque).HasPrecision(18, 4);
            b.Property(x => x.Minimo).HasPrecision(18, 4);
            b.HasOne<PronosticoModelo>().WithMany().HasForeignKey(x => x.ModeloId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<PronosticoEnvio>(b =>
        {
            b.Property(x => x.Articulo).HasMaxLength(120).IsRequired();
            b.Property(x => x.Sugerida).HasPrecision(18, 4);
            b.Property(x => x.Cantidad).HasPrecision(18, 4);
            b.HasIndex(x => new { x.ModeloId, x.Articulo });
            b.HasIndex(x => x.TenantId);
            b.HasOne<PronosticoModelo>().WithMany().HasForeignKey(x => x.ModeloId).OnDelete(DeleteBehavior.Cascade);
        });
        // ADR-0217: Marketing - Estudio de contenido. Pieza = agregado (borrado logico + Version); sus medios
        // y publicaciones viven con ella (Cascade). El medio de biblioteca no se borra fisicamente (Restrict).
        modelBuilder.Entity<MarketingCampaign>(b =>
        {
            b.Property(x => x.Nombre).HasMaxLength(150).IsRequired();
            b.Property(x => x.Objetivo).HasMaxLength(1000);
            b.Property(x => x.Color).HasMaxLength(9);
            b.HasIndex(x => new { x.TenantId, x.Nombre });
        });
        modelBuilder.Entity<MarketingAsset>(b =>
        {
            b.Property(x => x.Kind).HasConversion<string>().HasMaxLength(20);
            b.Property(x => x.FileName).HasMaxLength(255).IsRequired();
            b.Property(x => x.MimeType).HasMaxLength(120);
            b.Property(x => x.Descripcion).HasMaxLength(500);
            b.Property(x => x.Etiquetas).HasMaxLength(300);
            b.Property(x => x.CreatedByName).HasMaxLength(150);
            b.HasIndex(x => new { x.TenantId, x.CampaignId });
            b.HasIndex(x => x.StoredFileId);
        });
        modelBuilder.Entity<MarketingPost>(b =>
        {
            b.Property(x => x.Titulo).HasMaxLength(200).IsRequired();
            b.Property(x => x.Texto).HasMaxLength(4000);
            b.Property(x => x.Hashtags).HasMaxLength(500);
            b.Property(x => x.Enlace).HasMaxLength(500);
            b.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            b.Property(x => x.ResponsableNombre).HasMaxLength(150);
            b.Property(x => x.ColorFondo).HasMaxLength(9);
            b.Property(x => x.CreatedByName).HasMaxLength(150);
            b.Property(x => x.Version).IsConcurrencyToken();
            b.HasIndex(x => new { x.TenantId, x.Status });
            b.HasIndex(x => new { x.TenantId, x.CampaignId });
        });
        modelBuilder.Entity<MarketingPostAsset>(b =>
        {
            b.HasIndex(x => new { x.PostId, x.Orden });
            b.HasOne(x => x.Post).WithMany(p => p.Medios).HasForeignKey(x => x.PostId).OnDelete(DeleteBehavior.Cascade);
            b.HasOne(x => x.Asset).WithMany().HasForeignKey(x => x.AssetId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<MarketingPublication>(b =>
        {
            b.Property(x => x.Channel).HasConversion<string>().HasMaxLength(20);
            b.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            b.Property(x => x.TextoCanal).HasMaxLength(4000);
            b.Property(x => x.Formato).HasConversion<string>().HasMaxLength(20);
            b.Property(x => x.Permalink).HasMaxLength(500);
            b.Property(x => x.OpcionesCanal).HasMaxLength(2000);
            b.Property(x => x.ExternalIds).HasMaxLength(1000);
            b.Property(x => x.Error).HasMaxLength(1000);
            b.Property(x => x.CreatedByName).HasMaxLength(150);
            b.Property(x => x.Version).IsConcurrencyToken();
            b.HasIndex(x => new { x.Status, x.ScheduledAtUtc });
            b.HasIndex(x => new { x.TenantId, x.PostId });
            b.HasOne(x => x.Post).WithMany().HasForeignKey(x => x.PostId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<MarketingPostEvent>(b =>
        {
            b.Property(x => x.Tipo).HasMaxLength(40).IsRequired();
            b.Property(x => x.Detalle).HasMaxLength(1000);
            b.Property(x => x.ActorNombre).HasMaxLength(150);
            b.HasIndex(x => new { x.TenantId, x.PostId });
        });
        modelBuilder.Entity<MarketingPublicationView>(b =>
        {
            b.Property(x => x.ExternalMessageId).HasMaxLength(100).IsRequired();
            b.Property(x => x.ViewerJid).HasMaxLength(100).IsRequired();
            b.Property(x => x.ViewerPhone).HasMaxLength(20);
            // Una persona cuenta una vez por publicacion aunque vea varias partes del estado.
            b.HasIndex(x => new { x.PublicationId, x.ViewerJid }).IsUnique();
            b.HasIndex(x => new { x.TenantId, x.PublicationId });
            b.HasOne<MarketingPublication>().WithMany().HasForeignKey(x => x.PublicationId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<MarketingPublicationStats>(b =>
        {
            b.Property(x => x.Error).HasMaxLength(500);
            b.HasIndex(x => x.PublicationId).IsUnique();
            b.HasOne<MarketingPublication>().WithMany().HasForeignKey(x => x.PublicationId).OnDelete(DeleteBehavior.Cascade);
        });
        // ADR-0227: pagina de Meta conectada (secretos cifrados, texto largo) y app de Meta de la plataforma.
        modelBuilder.Entity<MarketingMetaConnection>(b =>
        {
            b.Property(x => x.PageId).HasMaxLength(64).IsRequired();
            b.Property(x => x.PageName).HasMaxLength(200).IsRequired();
            b.Property(x => x.IgUserId).HasMaxLength(64);
            b.Property(x => x.IgUsername).HasMaxLength(120);
            b.Property(x => x.Mode).HasConversion<string>().HasMaxLength(20);
            b.Property(x => x.OwnAppId).HasMaxLength(64);
            b.Property(x => x.Scopes).HasMaxLength(1000);
            b.Property(x => x.PausedReason).HasMaxLength(1000);
            b.Property(x => x.CreatedByName).HasMaxLength(150);
            b.Property(x => x.Version).IsConcurrencyToken();
            b.HasIndex(x => new { x.TenantId, x.PageId });
        });
        modelBuilder.Entity<MetaAppConfig>(b =>
        {
            b.Property(x => x.AppId).HasMaxLength(64);
            b.Property(x => x.LoginConfigId).HasMaxLength(64);
            b.Property(x => x.GraphVersion).HasMaxLength(10).IsRequired();
        });
        // ADR-0229: cuenta de TikTok conectada (tokens cifrados) y app de TikTok de la plataforma.
        modelBuilder.Entity<MarketingTikTokConnection>(b =>
        {
            b.Property(x => x.OpenId).HasMaxLength(100).IsRequired();
            b.Property(x => x.Username).HasMaxLength(120);
            b.Property(x => x.DisplayName).HasMaxLength(200).IsRequired();
            b.Property(x => x.AvatarUrl).HasMaxLength(1000);
            b.Property(x => x.Scopes).HasMaxLength(500);
            b.Property(x => x.PausedReason).HasMaxLength(1000);
            b.Property(x => x.CreatedByName).HasMaxLength(150);
            b.Property(x => x.Version).IsConcurrencyToken();
            b.HasIndex(x => new { x.TenantId, x.OpenId });
        });
        modelBuilder.Entity<TikTokAppConfig>(b =>
        {
            b.Property(x => x.ClientKey).HasMaxLength(100);
            // ADR-0255: prefijo /mk/ verificado en TikTok API for Business y su archivo de firma (publicos).
            b.Property(x => x.PropiedadUrl).HasMaxLength(500);
            b.Property(x => x.PropiedadArchivo).HasMaxLength(120);
            b.Property(x => x.PropiedadFirma).HasMaxLength(1000);
        });
        // ADR-0265: publicidad pagada en Meta. Montos en decimal(18,2) en la moneda de la cuenta.
        modelBuilder.Entity<MarketingAdAccount>(b =>
        {
            b.Property(x => x.AdAccountId).HasMaxLength(64).IsRequired();
            b.Property(x => x.Nombre).HasMaxLength(200).IsRequired();
            b.Property(x => x.Moneda).HasMaxLength(3).IsRequired();
            b.Property(x => x.ZonaHoraria).HasMaxLength(64);
            b.Property(x => x.Mode).HasConversion<string>().HasMaxLength(20);
            b.Property(x => x.OwnAppId).HasMaxLength(64);
            b.Property(x => x.Scopes).HasMaxLength(1000);
            b.Property(x => x.TopeDiarioMax).HasPrecision(18, 2);
            b.Property(x => x.TopeMensual).HasPrecision(18, 2);
            b.Property(x => x.PausedReason).HasMaxLength(1000);
            b.Property(x => x.CreatedByName).HasMaxLength(150);
            b.Property(x => x.Version).IsConcurrencyToken();
            b.HasIndex(x => new { x.TenantId, x.AdAccountId });
        });
        modelBuilder.Entity<MarketingAdCampaign>(b =>
        {
            b.Property(x => x.Nombre).HasMaxLength(200).IsRequired();
            b.Property(x => x.Objetivo).HasConversion<string>().HasMaxLength(20);
            b.Property(x => x.PresupuestoTipo).HasConversion<string>().HasMaxLength(20);
            b.Property(x => x.Presupuesto).HasPrecision(18, 2);
            b.Property(x => x.Moneda).HasMaxLength(3).IsRequired();
            b.Property(x => x.Publico).HasMaxLength(4000).IsRequired();
            b.Property(x => x.Estado).HasConversion<string>().HasMaxLength(30);
            b.Property(x => x.ExternalCampaignId).HasMaxLength(64);
            b.Property(x => x.ExternalAdSetId).HasMaxLength(64);
            b.Property(x => x.ExternalCreativeId).HasMaxLength(64);
            b.Property(x => x.ExternalAdId).HasMaxLength(64);
            b.Property(x => x.WhatsAppNumero).HasMaxLength(20);
            b.Property(x => x.MensajeBienvenida).HasMaxLength(300);
            b.Property(x => x.EstadoMeta).HasMaxLength(40);
            b.Property(x => x.MotivoRechazo).HasMaxLength(1000);
            b.Property(x => x.AprobadaPorNombre).HasMaxLength(150);
            b.Property(x => x.Error).HasMaxLength(1000);
            b.Property(x => x.CreatedByName).HasMaxLength(150);
            b.Property(x => x.Version).IsConcurrencyToken();
            b.HasIndex(x => new { x.TenantId, x.Estado });
            b.HasIndex(x => new { x.TenantId, x.PublicationId });
            b.HasIndex(x => new { x.TenantId, x.AdAccountRefId });
        });
        modelBuilder.Entity<MarketingAdStats>(b =>
        {
            b.Property(x => x.Gasto).HasPrecision(18, 2);
            b.Property(x => x.GastoMes).HasPrecision(18, 2);
            b.Property(x => x.CostoPorResultado).HasPrecision(18, 4);
            b.Property(x => x.Error).HasMaxLength(500);
            b.HasIndex(x => x.AdCampaignId).IsUnique();
        });
        // ADR-0273: publicos guardados (perfiles de Meta) para reusar al promocionar.
        modelBuilder.Entity<MarketingAdAudience>(b =>
        {
            b.Property(x => x.Nombre).HasMaxLength(150).IsRequired();
            b.Property(x => x.Descripcion).HasMaxLength(1000);
            b.Property(x => x.Publico).HasMaxLength(4000).IsRequired();
            b.Property(x => x.CreatedByName).HasMaxLength(150);
            b.Property(x => x.Version).IsConcurrencyToken();
            b.HasIndex(x => new { x.TenantId, x.Nombre });
        });

        modelBuilder.Entity<ImportProcess>(b =>
        {
            b.Property(x => x.Name).HasMaxLength(150).IsRequired();
            b.Property(x => x.CronExpression).HasMaxLength(120);
            // Modo de reconciliacion (Append/Replace/Upsert). Se persiste como string (legible en la BD
            // y estable ante reordenamientos del enum). Default DB = Replace: las filas historicas, que
            // corrian con el disparo fijo en Replace, conservan ese comportamiento. ValueGeneratedNever
            // fuerza a EF a mandar SIEMPRE el valor en el INSERT, de modo que un Append explicito (que
            // coincide con el default CLR del enum) NO se sustituya por el default de la columna.
            b.Property(x => x.Mode)
                .HasConversion<string>()
                .HasMaxLength(16)
                .HasDefaultValue(ImportRunMode.Replace)
                .ValueGeneratedNever()
                .IsRequired();
            // Columna clave del Upsert (nombre de columna del contenedor destino).
            b.Property(x => x.KeyColumn).HasMaxLength(150);
            // ADR-0171: secuencia de tramos de una programacion de flujo (JSON corto, ~250 chars).
            b.Property(x => x.SequenceJson).HasMaxLength(2000);
            b.Property(x => x.TriggerJson).HasMaxLength(2000);
            // ADR-0199: paso de clasificacion con IA post-importacion (JSON corto).
            b.Property(x => x.ClassifyStepJson).HasMaxLength(4000);
            // Proceso cuelga del contenedor (modelo): borrar el modelo borra sus procesos.
            b.HasOne(x => x.Model).WithMany()
                .HasForeignKey(x => x.ModelId).OnDelete(DeleteBehavior.Cascade);
            // ContainerId deprecado (diseno anterior): SetNull. DAL-dual: Container y Connector son
            // alcanzables por cascada desde el mismo Model, asi que su SetNull forma rutas multiples en
            // SQL Server (error 1785) -> Restrict alli. En PG se conserva el SetNull.
            b.HasOne(x => x.Container).WithMany()
                .HasForeignKey(x => x.ContainerId)
                .OnDelete(isNpgsql ? DeleteBehavior.SetNull : DeleteBehavior.Restrict);
            b.HasOne(x => x.Connector).WithMany()
                .HasForeignKey(x => x.ConnectorId)
                .OnDelete(isNpgsql ? DeleteBehavior.SetNull : DeleteBehavior.Restrict);
            // Client no es alcanzado por cascada desde Model: su SetNull es ruta unica (valido en ambos).
            b.HasOne(x => x.Client).WithMany()
                .HasForeignKey(x => x.ClientId).OnDelete(DeleteBehavior.SetNull);
            b.Property(x => x.DisabledReason).HasMaxLength(300);
            b.Property(x => x.NotifyJson).HasMaxLength(4000);
            b.HasIndex(x => new { x.TenantId, x.ModelId });
            // Un proceso puede programar un FLUJO de extraccion (Ola 5): el servicio del flujo busca
            // "su" proceso por aqui. FlowId es referencia suave (sin FK) a ScrapeFlow.
            b.HasIndex(x => new { x.TenantId, x.FlowId });
            // El barrido del worker filtra por aqui en CADA pasada (cada minuto, cross-tenant).
            b.HasIndex(x => x.NextRunAt);
            // El worker tambien busca "quien esta esperando a su agente" en cada pasada.
            b.HasIndex(x => x.PendingSince);
        });

        modelBuilder.Entity<ImportRun>(b =>
        {
            b.Property(x => x.CorrelationId).HasMaxLength(40);
            b.Property(x => x.Detail).HasMaxLength(600);
            // Restrict: la bitacora sobrevive al proceso (igual que ScheduledJobRun con su Job).
            b.HasOne(x => x.Process).WithMany()
                .HasForeignKey(x => x.ProcessId).OnDelete(DeleteBehavior.Restrict);
            // Doble proposito, a proposito:
            //  - IDEMPOTENCIA: dos workers en la misma ventana -> el segundo choca al guardar y se
            //    descarta (misma defensa que ScheduledJobRun, y la razon de que FiredAt sea la
            //    ventana y no "ahora").
            //  - Sirve igual para el listado "ultimas ejecuciones de esta programacion".
            b.HasIndex(x => new { x.TenantId, x.ProcessId, x.FiredAt }).IsUnique();
            // Cierre de la corrida cuando el agente responde: se busca POR correlationId.
            b.HasIndex(x => new { x.TenantId, x.CorrelationId });
        });

        modelBuilder.Entity<WhatsAppTemplate>(b =>
        {
            b.Property(x => x.Name).HasMaxLength(512).IsRequired();
            b.Property(x => x.Language).HasMaxLength(12).IsRequired();
            b.Property(x => x.HeaderText).HasMaxLength(60);
            b.Property(x => x.BodyText).HasColumnType(longTextColumnType).IsRequired();
            b.Property(x => x.FooterText).HasMaxLength(60);
            // Variables de ejemplo: jsonb en PostgreSQL, nvarchar(max) en SQL Server (DAL dual).
            b.Property(x => x.VariablesJson).HasColumnType(jsonColumnType).IsRequired();
            // Botones importados de Meta (opcional): jsonb en PostgreSQL, nvarchar(max) en SQL Server.
            b.Property(x => x.ButtonsJson).HasColumnType(jsonColumnType);
            b.Property(x => x.WabaId).HasMaxLength(120);
            b.Property(x => x.ProviderTemplateId).HasMaxLength(200);
            b.Property(x => x.RejectionReason).HasMaxLength(1000);
            // NO ACTION hacia la linea: borrar/archivar una linea no arrastra plantillas por
            // cascada (Restrict = NO ACTION en ambos motores; evita rutas multiples en SQL Server).
            b.HasOne(x => x.WhatsAppLine).WithMany()
                .HasForeignKey(x => x.WhatsAppLineId).OnDelete(DeleteBehavior.Restrict);
            // Unica por tenant en (Name, Language): la misma plantilla en otro idioma coexiste.
            b.HasIndex(x => new { x.TenantId, x.Name, x.Language }).IsUnique();
            b.HasIndex(x => new { x.TenantId, x.IsActive });
            b.HasIndex(x => new { x.TenantId, x.WhatsAppLineId });
        });

        // Menu configurable por perfil (Ola 1): vistas del menu por tenant + arbol de nodos.
        modelBuilder.Entity<MenuView>(b =>
        {
            b.Property(x => x.Name).HasMaxLength(150).IsRequired();
            b.Property(x => x.Description).HasMaxLength(600);
            // Nombre unico por tenant.
            b.HasIndex(x => new { x.TenantId, x.Name }).IsUnique();
            b.HasIndex(x => new { x.TenantId, x.IsDefault });
        });

        modelBuilder.Entity<MenuNode>(b =>
        {
            b.Property(x => x.Name).HasMaxLength(200).IsRequired();
            b.Property(x => x.IconKey).HasMaxLength(60);
            b.Property(x => x.LegacyCode).HasMaxLength(20);
            b.Property(x => x.Route).HasMaxLength(300);
            b.Property(x => x.Description).HasMaxLength(600);
            b.Property(x => x.HelpText).HasColumnType(longTextColumnType);
            // La vista y sus nodos viven y mueren juntos.
            b.HasOne(x => x.MenuView).WithMany()
                .HasForeignKey(x => x.MenuViewId).OnDelete(DeleteBehavior.Cascade);
            // Self-ref NO ACTION: evita rutas de cascada multiples en SQL Server (borrado de la
            // rama se maneja por la app, no por cascada del padre).
            b.HasOne(x => x.Parent).WithMany()
                .HasForeignKey(x => x.ParentId).OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(x => new { x.TenantId, x.MenuViewId });
            b.HasIndex(x => new { x.MenuViewId, x.ParentId, x.SortOrder });
        });

        // Roles de permisos dinamicos (Ola B1, ADR-0032): rol por tenant + filas de permiso por modulo.
        modelBuilder.Entity<Rol>(b =>
        {
            b.Property(x => x.Name).HasMaxLength(150).IsRequired();
            b.Property(x => x.Description).HasMaxLength(600);
            // Nombre unico por tenant.
            b.HasIndex(x => new { x.TenantId, x.Name }).IsUnique();
            b.HasIndex(x => new { x.TenantId, x.IsActive });
        });

        modelBuilder.Entity<RolPermiso>(b =>
        {
            b.Property(x => x.ModuleKey).HasMaxLength(300).IsRequired();
            // El permiso vive y muere con su rol.
            b.HasOne(x => x.Rol).WithMany()
                .HasForeignKey(x => x.RolId).OnDelete(DeleteBehavior.Cascade);
            // Una fila por (rol, modulo).
            b.HasIndex(x => new { x.RolId, x.ModuleKey }).IsUnique();
            b.HasIndex(x => new { x.TenantId, x.RolId });
        });
    }

    private void ApplyTenantQueryFilters(ModelBuilder modelBuilder)
    {
        var applyMethod = typeof(EcorexDbContext)
            .GetMethod(nameof(ApplyTenantFilter), BindingFlags.NonPublic | BindingFlags.Instance)!;
        var applySoftDelete = typeof(EcorexDbContext)
            .GetMethod(nameof(ApplyTenantSoftDeleteFilter), BindingFlags.NonPublic | BindingFlags.Instance)!;

        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            if (!typeof(ITenantScoped).IsAssignableFrom(entityType.ClrType)) { continue; }
            // Entidades con soft-delete: el filtro global excluye ademas las marcadas (IsDeleted).
            var method = typeof(ISoftDeletable).IsAssignableFrom(entityType.ClrType) ? applySoftDelete : applyMethod;
            method.MakeGenericMethod(entityType.ClrType).Invoke(this, [modelBuilder]);
        }
    }

    private void ApplyTenantFilter<TEntity>(ModelBuilder modelBuilder)
        where TEntity : class, ITenantScoped
    {
        // Fail-closed: si no hay tenant activo, TenantId del contexto es null y no devuelve filas.
        modelBuilder.Entity<TEntity>().HasQueryFilter(e => e.TenantId == _tenantContext.TenantId);
    }

    private void ApplyTenantSoftDeleteFilter<TEntity>(ModelBuilder modelBuilder)
        where TEntity : class, ITenantScoped, ISoftDeletable
    {
        // Tenant (fail-closed) + excluye las soft-borradas. Para verlas/restaurarlas: IgnoreQueryFilters.
        modelBuilder.Entity<TEntity>().HasQueryFilter(e => e.TenantId == _tenantContext.TenantId && !e.IsDeleted);
    }
}
