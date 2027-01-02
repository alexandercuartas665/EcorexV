using Ecorex.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Ecorex.Application.Common;

/// <summary>
/// Abstraccion del DbContext para los casos de uso de Application, sin acoplar a la
/// implementacion concreta de Infrastructure. Expone solo los conjuntos que la capa necesita.
/// </summary>
public interface IApplicationDbContext
{
    DbSet<PlatformUser> PlatformUsers { get; }
    DbSet<TenantUser> TenantUsers { get; }
    DbSet<Tenant> Tenants { get; }
    DbSet<TenantConfiguration> TenantConfigurations { get; }
    DbSet<TenantEvolutionConfig> TenantEvolutionConfigs { get; }
    DbSet<WhatsAppLine> WhatsAppLines { get; }
    DbSet<PipelineStage> PipelineStages { get; }
    DbSet<PipelineFieldDefinition> PipelineFieldDefinitions { get; }
    DbSet<BusinessUnit> BusinessUnits { get; }
    DbSet<Lead> Leads { get; }
    DbSet<LeadActivity> LeadActivities { get; }
    DbSet<LeadNote> LeadNotes { get; }
    DbSet<LeadFile> LeadFiles { get; }
    DbSet<ContactImportBatch> ContactImportBatches { get; }
    DbSet<FollowUpTask> FollowUpTasks { get; }
    DbSet<Conversation> Conversations { get; }
    DbSet<Message> Messages { get; }
    DbSet<TenantBlockedNumber> TenantBlockedNumbers { get; }
    DbSet<MessageTemplate> MessageTemplates { get; }
    DbSet<QuoteTemplate> QuoteTemplates { get; }
    DbSet<FormBuilderSnapshot> FormBuilderSnapshots { get; }
    DbSet<FormBuilderConversation> FormBuilderConversations { get; }
    DbSet<FormBuilderMessage> FormBuilderMessages { get; }
    DbSet<EmailTemplate> EmailTemplates { get; }

    // Agente editor de plantillas (ADR-0175). Miembros con implementacion por defecto para no obligar a los
    // dobles de prueba (FakeAppDb) a declararlos; EcorexDbContext los implementa con sus DbSet reales.
    DbSet<EmailUnsubscribe> EmailUnsubscribes => throw new NotSupportedException();
    DbSet<TemplateSnapshot> TemplateSnapshots => throw new NotSupportedException();
    // Marca de correo (ADR-0177), mismo patron de implementacion por defecto.
    DbSet<EmailBrand> EmailBrands => throw new NotSupportedException();
    // Maquetas en la nube (ADR-0179), mismo patron de implementacion por defecto.
    DbSet<MockupProject> MockupProjects => throw new NotSupportedException();
    DbSet<MockupVersion> MockupVersions => throw new NotSupportedException();
    DbSet<MockupShareLink> MockupShareLinks => throw new NotSupportedException();
    DbSet<MockupSuggestion> MockupSuggestions => throw new NotSupportedException();
    // Cerebro digital de la maqueta (ADR-0183).
    DbSet<MockupNote> MockupNotes => throw new NotSupportedException();
    DbSet<MockupNoteLink> MockupNoteLinks => throw new NotSupportedException();
    DbSet<BrainFolder> BrainFolders => throw new NotSupportedException();
    DbSet<Brain> Brains => throw new NotSupportedException();
    DbSet<BrainCategory> BrainCategories => throw new NotSupportedException();
    DbSet<MockupProjectBrain> MockupProjectBrains => throw new NotSupportedException();
    // ADR-0202: modulo de Formacion (cursos, modulos, lecciones, asignaciones y avance).
    DbSet<Curso> Cursos => throw new NotSupportedException();
    DbSet<CursoModulo> CursoModulos => throw new NotSupportedException();
    DbSet<CursoLeccion> CursoLecciones => throw new NotSupportedException();
    DbSet<CursoAsignacion> CursoAsignaciones => throw new NotSupportedException();
    DbSet<CursoProgreso> CursoProgresos => throw new NotSupportedException();
    DbSet<CursoLeccionVista> CursoLeccionVistas => throw new NotSupportedException();
    // ADR-0225: modulo de Mantenimientos (equipos, estructuras configurables e historial).
    DbSet<MttoTipoEquipo> MttoTiposEquipo => throw new NotSupportedException();
    DbSet<MttoBloque> MttoBloques => throw new NotSupportedException();
    DbSet<MttoTipoSeccion> MttoTipoSecciones => throw new NotSupportedException();
    DbSet<MttoCampo> MttoCampos => throw new NotSupportedException();
    DbSet<MttoEquipo> MttoEquipos => throw new NotSupportedException();
    DbSet<MttoEquipoValor> MttoEquipoValores => throw new NotSupportedException();
    DbSet<MttoEquipoFila> MttoEquipoFilas => throw new NotSupportedException();
    DbSet<MttoIntervencion> MttoIntervenciones => throw new NotSupportedException();
    DbSet<MttoAjustes> MttoAjustes => throw new NotSupportedException();
    DbSet<MttoProgramacion> MttoProgramaciones => throw new NotSupportedException();
    DbSet<MttoActividad> MttoActividades => throw new NotSupportedException();
    DbSet<MttoMovimiento> MttoMovimientos => throw new NotSupportedException();
    // ADR-0264: Precios de Transferencia, parametros del regimen por ano gravable.
    DbSet<PtMiembro> PtMiembros => throw new NotSupportedException();
    DbSet<PtParametroAnio> PtParametrosAnio => throw new NotSupportedException();
    DbSet<PtParametroFuente> PtParametroFuentes => throw new NotSupportedException();
    DbSet<PtParametroFestivo> PtParametroFestivos => throw new NotSupportedException();
    DbSet<PtParametroJnc> PtParametroJurisdicciones => throw new NotSupportedException();
    DbSet<PtParametroTarifa> PtParametroTarifas => throw new NotSupportedException();
    DbSet<PtParametroCambio> PtParametroCambios => throw new NotSupportedException();
    DbSet<PtParametroReapertura> PtParametroReaperturas => throw new NotSupportedException();
    DbSet<PtCliente> PtClientes => throw new NotSupportedException();
    DbSet<PtEncargo> PtEncargos => throw new NotSupportedException();
    DbSet<PtEncargoObligacion> PtEncargoObligaciones => throw new NotSupportedException();
    DbSet<PtEncargoVinculado> PtEncargoVinculados => throw new NotSupportedException();
    DbSet<PtVinculadoDireccion> PtVinculadoDirecciones => throw new NotSupportedException();
    DbSet<PtEncargoOperacion> PtEncargoOperaciones => throw new NotSupportedException();
    DbSet<PtEncargoProgramacion> PtEncargoProgramaciones => throw new NotSupportedException();
    DbSet<PtEncargoBitacora> PtEncargoBitacora => throw new NotSupportedException();
    DbSet<PtEncargoAviso> PtEncargoAvisos => throw new NotSupportedException();
    DbSet<PtEncargoLimite> PtEncargoLimites => throw new NotSupportedException();
    DbSet<PtSuplencia> PtSuplencias => throw new NotSupportedException();
    DbSet<PtConcepto> PtConceptos => throw new NotSupportedException();
    DbSet<PtCargo> PtCargos => throw new NotSupportedException();
    DbSet<PtAcceso> PtAccesos => throw new NotSupportedException();
    DbSet<PtAccesoFormulario> PtAccesoFormularios => throw new NotSupportedException();
    DbSet<PtInvitacion> PtInvitaciones => throw new NotSupportedException();
    DbSet<PtCorreo> PtCorreos => throw new NotSupportedException();
    DbSet<PtFormulario> PtFormularios => throw new NotSupportedException();
    DbSet<PtFormularioVersion> PtFormularioVersiones => throw new NotSupportedException();
    DbSet<PtFormularioObservacion> PtFormularioObservaciones => throw new NotSupportedException();
    DbSet<PtBrecha> PtBrechas => throw new NotSupportedException();
    DbSet<PtArchivo> PtArchivos => throw new NotSupportedException();
    DbSet<PtCompuertaEvento> PtCompuertaEventos => throw new NotSupportedException();
    DbSet<PtEncargoCifra> PtEncargoCifras => throw new NotSupportedException();
    DbSet<PtPaquete1125> PtPaquetes1125 => throw new NotSupportedException();
    DbSet<PtAnalisis> PtAnalisisEconomicos => throw new NotSupportedException();
    DbSet<PtComparable> PtComparables => throw new NotSupportedException();
    DbSet<PtComparableCambio> PtComparableCambios => throw new NotSupportedException();
    DbSet<PtConsultaExterna> PtConsultasExternas => throw new NotSupportedException();
    DbSet<PtSoporteJnc> PtSoportesJnc => throw new NotSupportedException();
    DbSet<PtBibliotecaVersion> PtBibliotecaVersiones => throw new NotSupportedException();
    DbSet<PtDocumentoSeccion> PtDocumentoSecciones => throw new NotSupportedException();
    DbSet<PtDocumentoTexto> PtDocumentoTextos => throw new NotSupportedException();
    DbSet<PtHallazgo> PtHallazgos => throw new NotSupportedException();
    DbSet<PtRevisionCalidad> PtRevisionesCalidad => throw new NotSupportedException();
    DbSet<PtPublicacion> PtPublicaciones => throw new NotSupportedException();
    DbSet<PtEntregable> PtEntregables => throw new NotSupportedException();
    DbSet<PtDescarga> PtDescargas => throw new NotSupportedException();
    DbSet<PtRespuestaDian> PtRespuestasDian => throw new NotSupportedException();
    DbSet<PtPropuestaMejora> PtPropuestasMejora => throw new NotSupportedException();
    DbSet<PtEnlaceAprobacion> PtEnlacesAprobacion => throw new NotSupportedException();
    DbSet<PtAcuse> PtAcuses => throw new NotSupportedException();
    DbSet<PtCbcJurisdiccion> PtCbcJurisdicciones => throw new NotSupportedException();
    DbSet<PtCbcEntidad> PtCbcEntidades => throw new NotSupportedException();

    // ADR-0263: Conciliacion bancaria.
    DbSet<CbanCuenta> CbanCuentas => throw new NotSupportedException();
    DbSet<CbanPlantilla> CbanPlantillas => throw new NotSupportedException();
    DbSet<CbanClase> CbanClases => throw new NotSupportedException();
    DbSet<CbanRegla> CbanReglas => throw new NotSupportedException();
    DbSet<CbanAjustes> CbanAjustes => throw new NotSupportedException();
    DbSet<CbanCampo> CbanCampos => throw new NotSupportedException();
    DbSet<CbanConciliacion> CbanConciliaciones => throw new NotSupportedException();
    DbSet<CbanMovimiento> CbanMovimientos => throw new NotSupportedException();
    DbSet<CbanRenglon> CbanRenglones => throw new NotSupportedException();
    DbSet<CbanArchivo> CbanArchivos => throw new NotSupportedException();
    DbSet<CbanComprobante> CbanComprobantes => throw new NotSupportedException();
    DbSet<CbanComprobanteLinea> CbanComprobanteLineas => throw new NotSupportedException();
    DbSet<CbanTasa> CbanTasas => throw new NotSupportedException();
    DbSet<CbanBitacora> CbanBitacoras => throw new NotSupportedException();
    DbSet<CbanTarea> CbanTareas => throw new NotSupportedException();

    // ADR-0247: carga masiva de contactos.
    DbSet<ContactBulkImport> ContactBulkImports => throw new NotSupportedException();
    DbSet<ContactBulkImportRow> ContactBulkImportRows => throw new NotSupportedException();

    // ADR-0232: Historico de gran volumen del Contenedor (Pronosticos).
    DbSet<HistoricoContenedor> HistoricoContenedores => throw new NotSupportedException();
    DbSet<HistoricoRegistro> HistoricoRegistros => throw new NotSupportedException();
    DbSet<HistoricoCarga> HistoricoCargas => throw new NotSupportedException();
    DbSet<HistoricoDia> HistoricoDias => throw new NotSupportedException();
    DbSet<HistoricoMes> HistoricoMeses => throw new NotSupportedException();
    DbSet<HistoricoArticulo> HistoricoArticulos => throw new NotSupportedException();
    DbSet<HistoricoMesCero> HistoricoMesesCero => throw new NotSupportedException();
    DbSet<ExistenciaContenedor> ExistenciaContenedores => throw new NotSupportedException();
    // ADR-0242: Cartera (cuando pagaria cada cliente).
    DbSet<CarteraContenedor> CarteraContenedores => throw new NotSupportedException();
    // ADR-0234: Pronosticos.
    DbSet<PronosticoModelo> PronosticoModelos => throw new NotSupportedException();
    DbSet<PronosticoCorrida> PronosticoCorridas => throw new NotSupportedException();
    DbSet<PronosticoResultado> PronosticoResultados => throw new NotSupportedException();
    DbSet<PronosticoCampoValor> PronosticoCampoValores => throw new NotSupportedException();
    DbSet<PronosticoEleccion> PronosticoElecciones => throw new NotSupportedException();
    DbSet<PronosticoArticulo> PronosticoArticulos => throw new NotSupportedException();
    DbSet<PronosticoEnvio> PronosticoEnvios => throw new NotSupportedException();
    DbSet<CursoPregunta> CursoPreguntas => throw new NotSupportedException();
    DbSet<CursoIntento> CursoIntentos => throw new NotSupportedException();
    // ADR-0217: modulo Marketing - Estudio de contenido.
    DbSet<MarketingCampaign> MarketingCampaigns => throw new NotSupportedException();
    DbSet<MarketingAsset> MarketingAssets => throw new NotSupportedException();
    DbSet<MarketingPost> MarketingPosts => throw new NotSupportedException();
    DbSet<MarketingPostAsset> MarketingPostAssets => throw new NotSupportedException();
    DbSet<MarketingPublication> MarketingPublications => throw new NotSupportedException();
    DbSet<MarketingPostEvent> MarketingPostEvents => throw new NotSupportedException();
    DbSet<MarketingPublicationView> MarketingPublicationViews => throw new NotSupportedException();
    DbSet<MarketingPublicationStats> MarketingPublicationStats => throw new NotSupportedException();
    // ADR-0227: paginas de Meta (Facebook + Instagram) conectadas por la empresa y app de Meta de la plataforma.
    DbSet<MarketingMetaConnection> MarketingMetaConnections => throw new NotSupportedException();
    DbSet<MetaAppConfig> MetaAppConfigs => throw new NotSupportedException();
    DbSet<MarketingTikTokConnection> MarketingTikTokConnections => throw new NotSupportedException();
    DbSet<TikTokAppConfig> TikTokAppConfigs => throw new NotSupportedException();
    // ADR-0265: publicidad pagada en Meta (cuentas publicitarias, promociones y sus cifras).
    DbSet<MarketingAdAccount> MarketingAdAccounts => throw new NotSupportedException();
    DbSet<MarketingAdCampaign> MarketingAdCampaigns => throw new NotSupportedException();
    DbSet<MarketingAdStats> MarketingAdStats => throw new NotSupportedException();
    // ADR-0273: publicos guardados para promocionar.
    DbSet<MarketingAdAudience> MarketingAdAudiences => throw new NotSupportedException();
    DbSet<BrainTemplate> BrainTemplates => throw new NotSupportedException();
    DbSet<BrainTemplateNote> BrainTemplateNotes => throw new NotSupportedException();
    DbSet<PlatformApiToken> PlatformApiTokens => throw new NotSupportedException();
    DbSet<TemplateAsset> TemplateAssets { get; }
    DbSet<AiAgent> AiAgents { get; }
    DbSet<AiAgentResource> AiAgentResources { get; }
    DbSet<AiAgentPrompt> AiAgentPrompts { get; }
    DbSet<AiAgentCacheField> AiAgentCacheFields { get; }
    DbSet<AiAgentCacheValue> AiAgentCacheValues { get; }
    DbSet<AiAgentLineBinding> AiAgentLineBindings { get; }
    DbSet<AiAgentRunLog> AiAgentRunLogs { get; }
    DbSet<AiUsageLog> AiUsageLogs { get; }
    DbSet<AutomationRule> AutomationRules { get; }
    DbSet<TaskBoard> TaskBoards { get; }
    DbSet<TaskBoardColumn> TaskBoardColumns { get; }
    DbSet<TaskCard> TaskCards { get; }
    DbSet<TaskCardAssignment> TaskCardAssignments { get; }
    DbSet<TaskCardTag> TaskCardTags { get; }
    DbSet<TaskCardTagAssignment> TaskCardTagAssignments { get; }
    DbSet<TaskCardChecklistItem> TaskCardChecklistItems { get; }
    DbSet<TaskCardActivity> TaskCardActivities { get; }
    DbSet<TaskCardAttachment> TaskCardAttachments { get; }
    DbSet<ActivityType> ActivityTypes { get; }
    DbSet<Project> Projects { get; }
    DbSet<ProjectMember> ProjectMembers { get; }
    DbSet<ProjectMilestone> ProjectMilestones { get; }
    DbSet<ProjectBudgetItem> ProjectBudgetItems { get; }
    DbSet<ProjectDofa> ProjectDofas { get; }
    DbSet<TaskItem> TaskItems { get; }
    DbSet<TaskItemTag> TaskItemTags { get; }
    DbSet<TaskItemTagAssignment> TaskItemTagAssignments { get; }
    /// <summary>Etiquetas permitidas por columna de tablero (restriccion; columna vacia = todas).</summary>
    DbSet<TaskBoardColumnTag> TaskBoardColumnTags { get; }
    DbSet<TaskWorkLog> TaskWorkLogs { get; }
    DbSet<TaskItemActivity> TaskItemActivities { get; }
    DbSet<Notification> Notifications { get; }
    DbSet<TaskItemAttachment> TaskItemAttachments { get; }
    DbSet<TaskItemChecklistItem> TaskItemChecklistItems { get; }
    DbSet<TaskItemAssignment> TaskItemAssignments { get; }
    /// <summary>Campos personalizados de la tarea, agrupados por tablero (ADR-0065).</summary>
    DbSet<TaskFieldDefinition> TaskFieldDefinitions { get; }
    DbSet<TenantSequence> TenantSequences { get; }
    DbSet<WorkflowDefinition> WorkflowDefinitions { get; }
    DbSet<WorkflowNode> WorkflowNodes { get; }
    DbSet<WorkflowEdge> WorkflowEdges { get; }
    DbSet<WorkflowDecisionToken> WorkflowDecisionTokens { get; }
    DbSet<WorkflowInstance> WorkflowInstances { get; }
    DbSet<WorkflowStepHistory> WorkflowStepHistories { get; }
    DbSet<FormDefinition> FormDefinitions { get; }
    DbSet<FormContainer> FormContainers { get; }
    DbSet<FormQuestion> FormQuestions { get; }
    DbSet<FormResponse> FormResponses { get; }
    DbSet<FormResponseAudit> FormResponseAudits { get; }
    DbSet<FormFlowLink> FormFlowLinks { get; }
    DbSet<FormToken> FormTokens { get; }
    DbSet<FormSignatureToken> FormSignatureTokens { get; }
    DbSet<FormRecordLink> FormRecordLinks { get; }

    // Politica de confidencialidad por tenant + link permanente /pc/{token} (ADR-0160).
    DbSet<ConfidentialityPolicy> ConfidentialityPolicies { get; }
    DbSet<ConfidentialityPolicyAcceptance> ConfidentialityPolicyAcceptances { get; }
    DbSet<WorkflowNodeForm> WorkflowNodeForms { get; }
    DbSet<WorkflowNodeAgent> WorkflowNodeAgents { get; }
    /// <summary>Notas colaborativas del equipo por nodo de una instancia (ADR-0071).</summary>
    DbSet<WorkflowNodeNote> WorkflowNodeNotes { get; }

    // Motor de programaciones (000889 "Programar actividad"): cabecera + reglas + canales + bitacora.
    DbSet<ScheduledJob> ScheduledJobs { get; }
    DbSet<ScheduledJobRule> ScheduledJobRules { get; }
    DbSet<ScheduledJobChannel> ScheduledJobChannels { get; }
    DbSet<ScheduledJobRun> ScheduledJobRuns { get; }
    // Motor de Reportes y BI (ADR-0051): definiciones guardadas (dashboards/imprimibles).
    DbSet<ReportDefinition> ReportDefinitions { get; }
    // Gobernanza por rol: que reportes ve cada rol dinamico del tenant.
    DbSet<ReportDefinitionRole> ReportDefinitionRoles { get; }
    // Plantillas de reportes reutilizables entre tenants (ADR-0062): catalogo GLOBAL de plataforma.
    DbSet<ReportTemplate> ReportTemplates { get; }
    // Conector de datos externos gobernado (ADR-0064): catalogo GLOBAL de plataforma (fuentes +
    // consultas curadas) y concesiones por tenant. El secreto (cadena) va cifrado en la fuente.
    DbSet<ExternalDataSource> ExternalDataSources { get; }
    DbSet<ExternalDataSet> ExternalDataSets { get; }
    DbSet<ExternalDataSourceGrant> ExternalDataSourceGrants { get; }
    DbSet<RuleDocument> RuleDocuments { get; }
    DbSet<Rule> Rules { get; }
    DbSet<RuleExecutionLog> RuleExecutionLogs { get; }
    DbSet<FormFieldRule> FormFieldRules { get; }
    DbSet<FormSubmitRule> FormSubmitRules { get; }
    DbSet<WorkflowNodeRule> WorkflowNodeRules { get; }
    DbSet<OrgUnit> OrgUnits { get; }
    DbSet<OrgUnitMember> OrgUnitMembers { get; }
    // Etiquetas de tarjetas de flujos/formularios (ADR-0097 Fase A).
    DbSet<CardTag> CardTags { get; }
    DbSet<FlowTag> FlowTags { get; }
    DbSet<FormTag> FormTags { get; }
    DbSet<WorkflowNodePolicy> WorkflowNodePolicies { get; }
    DbSet<TenantOperatingDay> TenantOperatingDays { get; }
    DbSet<ModuleDefinition> ModuleDefinitions { get; }
    DbSet<TenantModule> TenantModules { get; }
    DbSet<SaasPlan> SaasPlans { get; }
    // Marketplace de plantillas (ADR-0097 Ola B2): de PLATAFORMA (sin TenantId; lo leen todos, lo escribe PlatformAdmin).
    DbSet<MarketplaceItem> MarketplaceItems { get; }
    DbSet<SaasPlanLimit> SaasPlanLimits { get; }
    DbSet<TenantSubscription> TenantSubscriptions { get; }
    DbSet<TenantPayment> TenantPayments { get; }
    DbSet<WompiMasterConfig> WompiMasterConfigs { get; }
    DbSet<WompiWebhookEvent> WompiWebhookEvents { get; }
    DbSet<EvolutionMasterConfig> EvolutionMasterConfigs { get; }
    DbSet<AiProviderConfig> AiProviderConfigs { get; }
    DbSet<PlatformBranding> PlatformBrandings { get; }
    DbSet<EmailConfig> EmailConfigs { get; }
    DbSet<TenantEmailConfig> TenantEmailConfigs { get; }
    DbSet<TenantTelegramConfig> TenantTelegramConfigs { get; }
    DbSet<StorageConfig> StorageConfigs { get; }
    DbSet<GoogleAuthConfig> GoogleAuthConfigs { get; }
    DbSet<TenantApiConfig> TenantApiConfigs { get; }
    DbSet<PasswordResetToken> PasswordResetTokens { get; }
    DbSet<AccountActivationCode> AccountActivationCodes { get; }
    DbSet<SuperAdminAuditLog> SuperAdminAuditLogs { get; }
    DbSet<ScrapeSource> ScrapeSources { get; }
    DbSet<ScrapeRun> ScrapeRuns { get; }

    // Inventarios (grupo Sistema - Inventarios): catalogos normalizados + items con stock por bodega.
    DbSet<ActivityPriority> ActivityPriorities { get; }
    DbSet<ActivityState> ActivityStates { get; }
    DbSet<ProjectType> ProjectTypes { get; }
    DbSet<Warehouse> Warehouses { get; }
    DbSet<Brand> Brands { get; }
    DbSet<ItemGroup> ItemGroups { get; }
    DbSet<ItemSubgroup> ItemSubgroups { get; }
    DbSet<ItemType> ItemTypes { get; }
    DbSet<Item> Items { get; }
    DbSet<ItemImage> ItemImages { get; }
    DbSet<ItemStock> ItemStocks { get; }
    // Campos configurables del item POR tipo (000066): definiciones que gobiernan la ficha.
    DbSet<ItemFieldDefinition> ItemFieldDefinitions { get; }

    // Configuracion de la entidad (000615): agencias/areas/sucursales del tenant + campos dinamicos.
    DbSet<Entidad> Entidades { get; }
    DbSet<EntidadFieldDefinition> EntidadFieldDefinitions { get; }

    // Contenedor de datos: un DataModel (contenedor) agrupa VARIAS tablas (DataContainer) con
    // relaciones internas + config de importacion (conectores multi-tipo, destino, cliente, proceso).
    DbSet<DataModel> DataModels { get; }
    DbSet<DataDestination> DataDestinations { get; }
    DbSet<DataContainer> DataContainers { get; }
    DbSet<DataContainerColumn> DataContainerColumns { get; }
    DbSet<DataContainerRow> DataContainerRows { get; }
    DbSet<DataContainerCell> DataContainerCells { get; }
    DbSet<DataContainerLink> DataContainerLinks { get; }
    DbSet<DataModelRelation> DataModelRelations { get; }
    DbSet<DataModelRelationLink> DataModelRelationLinks { get; }
    DbSet<DataConnector> DataConnectors { get; }
    DbSet<DataClient> DataClients { get; }
    DbSet<ImportProcess> ImportProcesses { get; }
    /// <summary>Bitacora de corridas de importacion (manual y programada).</summary>
    DbSet<ImportRun> ImportRuns { get; }

    // Gestor Documental (portado del modulo 2.15 del hermano PROPIA). Dos mitades independientes:
    // "Archivo central" (categoria -> carpeta -> documento con versiones inmutables) y
    // "Expedientes" (Tabla de Retencion Documental: serie -> subserie -> tipologias/campos).
    DbSet<DocumentoCategoria> DocumentoCategorias { get; }
    DbSet<DocumentoCarpeta> DocumentoCarpetas { get; }
    DbSet<Documento> Documentos { get; }
    DbSet<DocumentoVersion> DocumentoVersiones { get; }
    DbSet<DocumentoEtiquetaCatalogo> DocumentoEtiquetaCatalogos { get; }
    DbSet<DocumentoEtiqueta> DocumentoEtiquetas { get; }
    DbSet<DocumentoDestacadoPersonal> DocumentoDestacadosPersonales { get; }
    /// <summary>Bitacora del documento. APPEND-ONLY: se inserta, nunca se actualiza ni se borra.</summary>
    DbSet<DocumentoAuditoria> DocumentoAuditorias { get; }
    /// <summary>Vistas y descargas. Append-only; alimenta las estadisticas de uso.</summary>
    DbSet<DocumentoConsumo> DocumentoConsumos { get; }
    DbSet<SerieDocumental> SeriesDocumentales { get; }
    DbSet<SubserieDocumental> SubseriesDocumentales { get; }
    DbSet<SubserieTipologia> SubserieTipologias { get; }
    DbSet<SubserieCampo> SubserieCampos { get; }
    DbSet<Expediente> Expedientes { get; }
    DbSet<ExpedienteTipologia> ExpedienteTipologias { get; }
    DbSet<ExpedienteCampo> ExpedienteCampos { get; }

    // Flujos de extraccion por navegador (modulo 000730, capitulo "Extraccion de Datos").
    DbSet<ScrapeFlow> ScrapeFlows { get; }
    DbSet<ContactSearchDefinition> ContactSearchDefinitions { get; }
    DbSet<ContactSearchRun> ContactSearchRuns { get; }
    DbSet<ScrapeStep> ScrapeSteps { get; }
    DbSet<ScrapeVariable> ScrapeVariables { get; }
    /// <summary>Bitacora de corridas de un flujo de extraccion (runtime, Ola 3).</summary>
    DbSet<ScrapeFlowRun> ScrapeFlowRuns { get; }

    // Agentes colmena (ADR-0045): bitacora transversal de actividad -1 registro resumen por orden que el
    // servidor despacha a un agente y ve completar (navegador/gateway/archivos).
    DbSet<AgentActivityLog> AgentActivityLogs { get; }

    // Plantillas HSM de WhatsApp (ADR-0029): mensajes plantilla con ciclo de aprobacion.
    DbSet<WhatsAppTemplate> WhatsAppTemplates { get; }

    // Menu configurable por perfil (Ola 1): vistas del menu por tenant y sus nodos (arbol).
    DbSet<MenuView> MenuViews { get; }
    DbSet<MenuNode> MenuNodes { get; }

    // Roles de permisos dinamicos (Ola B1, ADR-0032): matriz Modulo x Accion por tenant.
    DbSet<Rol> Roles { get; }
    DbSet<RolPermiso> RolPermisos { get; }

    // Catalogo GLOBAL de ciudades / municipios (no tenant-scoped): alimenta el selector de ciudad.
    DbSet<Ciudad> Ciudades { get; }

    // API REST de configuracion (FASE 1): tokens Bearer por-tenant (solo se guarda el hash SHA-256).
    DbSet<TenantApiToken> TenantApiTokens { get; }

    // ADR-0176: vinculo tarea <-> registro de un sistema externo (idempotencia de integraciones, ej. maqueta).
    DbSet<ExternalTaskLink> ExternalTaskLinks { get; }

    // Directorio General (modulo 000232): terceros (empresas / personas) con perfiles de
    // negocio, contactos embebidos y fichas dinamicas (jsonb).
    DbSet<Tercero> Terceros { get; }
    DbSet<Asesor> Asesores { get; }
    DbSet<TerceroContacto> TerceroContactos { get; }
    DbSet<TerceroFieldDefinition> TerceroFieldDefinitions { get; }
    DbSet<TerceroFichaDefinition> TerceroFichaDefinitions { get; }
    DbSet<TerceroFormLink> TerceroFormLinks { get; }
    DbSet<TerceroNota> TerceroNotas { get; }
    // 2do motor de contactos (Directorio Modular, Capa 8): las DbSet viven por ahora solo en el contexto
    // concreto (EcorexDbContext) para el modelo/migracion; se exponen en esta interfaz en la capa
    // Application, junto con la actualizacion de los fakes de test que la implementan.

    // Gestor de Clientes (modulo 000740): bolsa (kanban de terceros por estado), oportunidades,
    // citas/agenda, filtros dinamicos guardados y prospectos scrapeados (demo).
    DbSet<BolsaColumna> BolsaColumnas { get; }
    DbSet<Oportunidad> Oportunidades { get; }
    DbSet<OportunidadEstado> OportunidadEstados { get; }
    DbSet<Cita> Citas { get; }
    DbSet<TerceroFiltro> TerceroFiltros { get; }
    DbSet<ProspectoScrapeado> ProspectosScrapeados { get; }

    // Buzon OTP para leer tokens por correo (modulo Extraccion de datos).
    DbSet<OtpMailboxConfig> OtpMailboxConfigs { get; }

    // Conciliacion DIAN de compras (Automatizaciones): CCD + renglones + 3 fuentes dummy (Fase 1).
    DbSet<ConciliacionDianDocumento> ConciliacionDianDocumentos { get; }
    DbSet<ConciliacionDianRenglon> ConciliacionDianRenglones { get; }
    DbSet<ConciliacionDianBotDummy> ConciliacionDianBotDummies { get; }
    DbSet<ConciliacionDianNewtonDummy> ConciliacionDianNewtonDummies { get; }
    DbSet<ConciliacionDianErpRefDummy> ConciliacionDianErpRefDummies { get; }

    // Reglas CONFIGURABLES del conciliador (VLOOKUP sobre contenedores + condiciones), por tenant, en orden.
    DbSet<ConciliacionRule> ConciliacionRules { get; }

    // Campos DINAMICOS de la tabla de conciliacion (definicion por tenant + valores por renglon, EAV).
    DbSet<ConciliacionFieldDefinition> ConciliacionFieldDefinitions { get; }
    DbSet<ConciliacionFieldValue> ConciliacionFieldValues { get; }

    // Historial de asignaciones del renglon (append-only): veces direccionado + quienes/cuando + rechazos.
    DbSet<ConciliacionDianAsignacion> ConciliacionDianAsignaciones { get; }

    // Preferencias de vista de tablas por usuario (orden/ocultas/anchos/sorts/grupos/fijas). Presentacion.
    DbSet<UserTablePreference> UserTablePreferences { get; }

    // Filtros guardados y COMPARTIDOS por el tenant para una grilla/modulo (constructor AND/OR anidado).
    DbSet<SavedFilter> SavedFilters { get; }

    // Registro UNIFICADO de archivos en almacenamiento (Azure Blob/disco), transversal a todos los modulos.
    DbSet<StoredFile> StoredFiles { get; }

    // Requerimientos y Compras (Capa 10): origenes + matriz de proveedores + necesidades + division en hijos.
    DbSet<RequerimientoOrigen> RequerimientoOrigenes { get; }
    DbSet<RequerimientoProveedorRegla> RequerimientoProveedorReglas { get; }
    DbSet<RequerimientoCompra> RequerimientosCompra { get; }
    DbSet<RequerimientoCompraHijo> RequerimientoCompraHijos { get; }
    // Ofertas/cotizaciones de proveedor para el comparador de compras (Ola 13).
    DbSet<RequerimientoCotizacion> RequerimientoCotizaciones { get; }
    // Campos DINAMICOS del modulo (definicion por tenant + valores por dueno padre/hijo, EAV) (Ola 12).
    DbSet<RequerimientoFieldDefinition> RequerimientoFieldDefinitions { get; }
    DbSet<RequerimientoFieldValue> RequerimientoFieldValues { get; }
    // Solicitudes de Cotizacion (RFQ) gobernadas por flujo: una por proveedor con N lineas (Ola A cotizacion).
    DbSet<RequerimientoRfq> RequerimientoRfqs { get; }
    DbSet<RequerimientoRfqLinea> RequerimientoRfqLineas { get; }
    DbSet<RequerimientoRfqToken> RequerimientoRfqTokens { get; }

    // Disenador de acciones por filtro de contactos (ADR-0056): workflow 1:1 con TerceroFiltro,
    // sus pasos secuenciales y las ventanas de horario por paso. El motor de ejecucion es Fase 2.
    DbSet<ContactWorkflow> ContactWorkflows { get; }
    DbSet<ContactWorkflowStep> ContactWorkflowSteps { get; }
    DbSet<ContactWorkflowSchedule> ContactWorkflowSchedules { get; }
    // Bitacora de ejecucion del motor de acciones (ADR-0056, Fase 2): un registro por
    // (paso, ventana, contacto) disparado. Clave de idempotencia/dedupe.
    DbSet<ContactWorkflowRun> ContactWorkflowRuns { get; }

    // Voz IA (Retell/Telnyx, ADR-0056): config por tenant cifrada, llamadas persistidas, y el mapa
    // idempotente prompt-compuesto -> agente Retell (el prompt de ECOREX reemplaza el del agente).
    DbSet<RetellVoiceLine> RetellVoiceLines { get; }
    DbSet<VoiceCall> VoiceCalls { get; }
    DbSet<RetellAgentMap> RetellAgentMaps { get; }

    // Conceptos de actividades (modulo 000270): catalogo de dos niveles Categoria ->
    // Subcategoria (concepto) con flags RQ07, vinculos opcionales (flujo/formulario/tablero)
    // y relaciones M:N (cargos/terceros) en tablas hijas.
    DbSet<ActividadCategoria> ActividadCategorias { get; }
    DbSet<ActividadSubcategoria> ActividadSubcategorias { get; }
    DbSet<ActividadSubcategoriaCargo> ActividadSubcategoriaCargos { get; }
    DbSet<ActividadSubcategoriaTercero> ActividadSubcategoriaTerceros { get; }
    DbSet<ActividadSubcategoriaNotificacion> ActividadSubcategoriaNotificaciones { get; }
    DbSet<ActividadSubcategoriaSede> ActividadSubcategoriaSedes { get; }
    DbSet<ActividadSubcategoriaPlantillaGrupo> ActividadSubcategoriaPlantillaGrupos { get; }

    /// <summary>Plantillas de documento (HTML con tokens) agrupadas por categoria: catalogo de
    /// configuracion que alimenta el editor de documentos de una tarea (Gestor Documental).</summary>
    DbSet<DocumentTemplateGroup> DocumentTemplateGroups { get; }
    DbSet<DocumentTemplate> DocumentTemplates { get; }

    /// <summary>Conceptos de actividad del CRM (000125): catalogo propio del gestor de contactos.</summary>
    DbSet<ConceptoActividad> ConceptosActividad { get; }

    /// <summary>Modulo de Analisis (ADR-0158): libros -> hojas -> widgets + enlaces publicos.</summary>
    DbSet<AnalisisLibro> AnalisisLibros { get; }
    DbSet<AnalisisHoja> AnalisisHojas { get; }
    DbSet<AnalisisWidget> AnalisisWidgets { get; }
    DbSet<AnalisisLibroToken> AnalisisLibroTokens { get; }

    /// <summary>Modulo de Agendas (ADR-0165): tipos de recurso, recursos agendables, agendas base (plantillas)
    /// con sus franjas, agendas propias del recurso por vigencia y novedades que las cierran.</summary>
    DbSet<AgendaTipoRecurso> AgendaTiposRecurso { get; }
    DbSet<AgendaRecurso> AgendaRecursos { get; }
    DbSet<AgendaPlantilla> AgendaPlantillas { get; }
    DbSet<AgendaPlantillaFranja> AgendaPlantillaFranjas { get; }
    DbSet<AgendaRecursoVigencia> AgendaRecursoVigencias { get; }
    DbSet<AgendaRecursoFranja> AgendaRecursoFranjas { get; }
    DbSet<AgendaNovedad> AgendaNovedades { get; }
    /// <summary>Agendas olas 3 y 4 (ADR-0165): servicios agendables con sus requisitos y turnos tomados.</summary>
    DbSet<AgendaServicio> AgendaServicios { get; }
    DbSet<AgendaServicioRequisito> AgendaServicioRequisitos { get; }
    DbSet<AgendaTurno> AgendaTurnos { get; }
    DbSet<AgendaTurnoRecurso> AgendaTurnoRecursos { get; }
    /// <summary>Recordatorios de turnos (ADR-0167): reglas del tenant y envios procesados.</summary>
    DbSet<AgendaRecordatorioRegla> AgendaRecordatorioReglas { get; }
    DbSet<AgendaRecordatorioEnvio> AgendaRecordatorioEnvios { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Abre una transaccion explicita para casos de uso multi-paso (ej. emitir consecutivo +
    /// insertar TaskItem de forma atomica). Los casos simples siguen usando SaveChangesAsync solo.
    /// </summary>
    Task<IDbContextTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Indica si ya hay una transaccion abierta sobre la conexion. Permite que un caso de
    /// uso anidado (ej. WorkflowEngine.StartInstanceAsync dentro de TaskItemService.CreateAsync)
    /// se una a la transaccion del llamador en vez de intentar abrir otra.
    /// </summary>
    bool HasActiveTransaction { get; }
}
