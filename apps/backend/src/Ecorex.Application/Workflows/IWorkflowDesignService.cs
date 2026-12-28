using Ecorex.Domain.Enums;

namespace Ecorex.Application.Workflows;

/// <summary>
/// Servicio de DISENO de flujos para el editor canvas propio del prototipo (ADR-0022).
/// Complementa a IWorkflowEngine (que importa/publica/ejecuta): aqui viven el indice con
/// metricas reales y las mutaciones del grafo nodo a nodo. REGLAS CLAVE:
/// - El grafo solo se edita en definiciones NO publicadas (borradores). Para editar una
///   publicada, EnsureDraftAsync crea (o reutiliza) la version borrador siguiente por el
///   camino de versionado del motor (ImportBpmnAsync = max+1 no publicada) y copia lo que
///   no viaja en el XML (Category, RestartNodeId, AllowsAssignment, vinculos de
///   formularios y reglas por BpmnElementId).
/// - Cada mutacion del grafo REGENERA el BpmnXml completo (process + bpmndi con las
///   coordenadas del canvas, via BpmnXmlWriter) para conservar la portabilidad bpmn.io
///   del ADR-0014.
/// - Los vinculos (formulario/reglas por nodo) NO forman parte del XML y se permiten
///   tambien sobre definiciones publicadas (igual que hace el modulo de reglas).
/// </summary>
public interface IWorkflowDesignService
{
    // ---- Indice ----

    /// <summary>KPIs y tarjetas del indice /flujos (metricas reales, ver FlowCardDto).</summary>
    Task<FlowIndexDto> ListForIndexAsync(CancellationToken cancellationToken = default);

    /// <summary>Canvas completo (nodos con coordenadas + aristas + vinculos) o null.</summary>
    Task<FlowCanvasDto?> GetCanvasAsync(Guid definitionId, CancellationToken cancellationToken = default);

    /// <summary>Definicion de flujo asociada a un formulario via la subcategoria de actividad que lo usa
    /// (actividad_subcategorias.form_definition_id -> workflow_definition_id), o null si ninguna lo enlaza.
    /// Sirve para preseleccionar el flujo en asistentes que configuran nodos sin un nodo ya guardado.</summary>
    Task<Guid?> GetFlowDefinitionForFormAsync(Guid formDefinitionId, CancellationToken cancellationToken = default);

    /// <summary>XML BPMN 2.0 crudo de la definicion (para hidratar bpmn-js), o null.</summary>
    Task<string?> GetBpmnXmlAsync(Guid definitionId, CancellationToken cancellationToken = default);

    /// <summary>"Nuevo flujo": crea un borrador minimo startEvent -> endEvent.</summary>
    Task<WorkflowResult<FlowCanvasDto>> CreateDraftAsync(string name, string? category, CancellationToken cancellationToken = default);

    /// <summary>
    /// Devuelve la definicion tal cual si es borrador; si esta publicada, devuelve (o
    /// crea, reusando el versionado del motor) la version borrador siguiente.
    /// </summary>
    Task<WorkflowResult<FlowCanvasDto>> EnsureDraftAsync(Guid definitionId, CancellationToken cancellationToken = default);

    // ---- Guardado desde bpmn-js (ADR-0034: el editor produce el XML completo) ----

    /// <summary>
    /// Guarda el grafo dibujado en bpmn-js: re-sincroniza workflow_node/edge y el layout
    /// (bpmndi) IN PLACE sobre la definicion borrador, a partir del XML del modeler. Si la
    /// definicion esta publicada, primero deriva/reusa la version borrador (EnsureDraft) y
    /// devuelve su Id en el resultado. La parametrizacion por nodo (formularios, reglas,
    /// AllowsAssignment, RestartNodeId) NO viaja en el XML: se CONSERVA emparejando por
    /// BpmnElementId (los nodos que desaparecen del XML pierden sus vinculos). Reemplaza al
    /// camino de mutacion nodo-a-nodo del canvas propio (ADR-0022).
    /// </summary>
    Task<WorkflowResult<FlowCanvasDto>> SaveBpmnAsync(Guid definitionId, string bpmnXml, CancellationToken cancellationToken = default);

    // ---- Mutaciones del grafo (solo borradores; regeneran el BpmnXml) ----

    /// <summary>Agrega un nodo en (x, y). Genera BpmnElementId unico. Un solo startEvent por definicion.</summary>
    Task<WorkflowResult<FlowCanvasNodeDto>> AddNodeAsync(Guid definitionId, WorkflowNodeType nodeType, int x, int y, CancellationToken cancellationToken = default);

    Task<WorkflowResult<bool>> MoveNodeAsync(Guid nodeId, int x, int y, CancellationToken cancellationToken = default);

    Task<WorkflowResult<bool>> RenameNodeAsync(Guid nodeId, string? name, CancellationToken cancellationToken = default);

    /// <summary>Conecta dos nodos de la misma definicion (rechaza duplicados y self-loops).</summary>
    Task<WorkflowResult<FlowCanvasEdgeDto>> ConnectAsync(Guid sourceNodeId, Guid targetNodeId, CancellationToken cancellationToken = default);

    /// <summary>Borra el nodo con sus aristas y vinculos. NUNCA el startEvent (es unico).</summary>
    Task<WorkflowResult<bool>> DeleteNodeAsync(Guid nodeId, CancellationToken cancellationToken = default);

    Task<WorkflowResult<bool>> DeleteEdgeAsync(Guid edgeId, CancellationToken cancellationToken = default);

    /// <summary>Elimina un FLUJO completo (todas las versiones de su ProcessCode) por soft-delete
    /// (IsArchived=true, sale del indice). Falla si hay instancias en marcha (hay que detenerlas antes).</summary>
    Task<WorkflowResult<bool>> DeleteDefinitionAsync(Guid definitionId, CancellationToken cancellationToken = default);

    /// <summary>Instancias EN MARCHA (Running) del flujo (todas las versiones del ProcessCode) que impiden
    /// eliminarlo, con la tarea que las ejecuta. Para listarlas en el modal de borrado y cancelarlas una a una.</summary>
    Task<WorkflowResult<IReadOnlyList<FlowRunningInstanceDto>>> ListRunningInstancesAsync(Guid definitionId, CancellationToken cancellationToken = default);

    /// <summary>Cancela UNA instancia en marcha (Status -> Cancelled). Solo actua si sigue Running (idempotente).
    /// Al quedar 0 instancias en marcha, el flujo ya se puede eliminar. No borra la tarea ni su historial. El modulo
    /// dueno de la tarea puede impedirlo (ADR-0267); <paramref name="actorUserId"/> es el PlatformUser que cancela.</summary>
    Task<WorkflowResult<bool>> CancelInstanceAsync(Guid instanceId, Guid? actorUserId, CancellationToken cancellationToken = default);

    /// <summary>Reanuda una instancia CANCELADA (p.ej. al archivar la tarea, ADR-0150) desde el punto en que
    /// quedo: los pasos que estaban vigentes al cancelarse vuelven a Pending + IsCurrent y la instancia a Running.
    /// Exige que la tarea no este archivada ni cerrada. Si el flujo permite reasignar (ADR-0220), los pasos pasan
    /// al encargado actual de la tarea. Deja constancia en la bitacora. Devuelve cuantos pasos se reanudaron.</summary>
    Task<WorkflowResult<int>> ResumeInstanceAsync(Guid instanceId, Guid? actorUserId, string? actorName, CancellationToken cancellationToken = default);

    /// <summary>Condicion de la arista (formato del motor: "approval == 'Approved'"; vacio = rama default).</summary>
    Task<WorkflowResult<bool>> SetEdgeConditionAsync(Guid edgeId, string? conditionExpression, CancellationToken cancellationToken = default);

    /// <summary>NOMBRE de la arista (ADR-0211): en una compuerta es la OPCION que ve quien decide y el valor que se
    /// evalua contra las condiciones ("approval == 'Nombre'"). Solo borradores; regenera el XML (viaja como name del
    /// sequenceFlow). Vacio = sin nombre. Max 120.</summary>
    Task<WorkflowResult<bool>> SetEdgeNameAsync(Guid edgeId, string? name, CancellationToken cancellationToken = default);

    /// <summary>Configuracion basica del nodo: AllowsAssignment + reinicio (reusa SetRestartTargetAsync del motor).</summary>
    Task<WorkflowResult<bool>> SetNodeConfigAsync(Guid nodeId, bool allowsAssignment, Guid? restartNodeId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Apariencia del nodo en el graficador: color de paleta (violet/blue/green/amber/rose/slate o null)
    /// y nota post-it. Son metadatos del nodo (no viajan en el XML BPMN); no regenera el XML.
    /// </summary>
    Task<WorkflowResult<bool>> SetNodeAppearanceAsync(Guid nodeId, string? color, string? note, CancellationToken cancellationToken = default);

    /// <summary>
    /// Posicion del post-it de la nota RELATIVA a la esquina superior izquierda del nodo (px de diagrama).
    /// El usuario la arrastra en el lienzo y aqui se persiste. Metadato del editor (no viaja en el XML);
    /// editable tambien sobre una definicion publicada. null/null = vuelve a la posicion por defecto.
    /// </summary>
    Task<WorkflowResult<bool>> SetNodeNotePositionAsync(Guid nodeId, int? offsetX, int? offsetY, CancellationToken cancellationToken = default);

    /// <summary>
    /// Reglas de notificacion del nodo (ADR-0100): JSON con las reglas (canal/destinatario/mensaje/enlace)
    /// que se disparan al LLEGAR el paso. Metadato del nodo (no viaja en el XML), editable sobre publicada.
    /// notifyJson null/vacio = sin avisos. Devuelve NotFound si el nodo no existe.
    /// </summary>
    Task<WorkflowResult<bool>> SetNodeNotifyAsync(Guid nodeId, string? notifyJson, CancellationToken cancellationToken = default);

    /// <summary>Fija el PLAZO (SLA) del paso (Fase 2 - plazos de flujo): JSON {days,hours,minutes,dayMode}
    /// (ver StepSla). Metadato del nodo, editable sobre publicada. slaJson null/vacio = sin plazo. NotFound si
    /// el nodo no existe.</summary>
    Task<WorkflowResult<bool>> SetNodeSlaAsync(Guid nodeId, string? slaJson, CancellationToken cancellationToken = default);

    /// <summary>Fija el "tiempo para arrancar" del paso (Plazos v2 - ADR-0119): JSON {days,hours,minutes,dayMode}
    /// (mismo shape que el plazo). Metadato del nodo, editable sobre publicada. null/vacio = Inmediato. NotFound
    /// si el nodo no existe.</summary>
    Task<WorkflowResult<bool>> SetNodeStartDelayAsync(Guid nodeId, string? startDelayJson, CancellationToken cancellationToken = default);

    /// <summary>Fija la CADENCIA de seguimiento por plazos del nodo (lista de esperas entre recordatorios del
    /// agente): JSON array de {days,hours,minutes} (ver StepSlaList). Metadato del nodo, editable sobre publicada.
    /// null/vacio = sin cadencia. NotFound si el nodo no existe.</summary>
    Task<WorkflowResult<bool>> SetNodeAgentFollowUpAsync(Guid nodeId, string? agentFollowUpJson, CancellationToken cancellationToken = default);

    /// <summary>Fija el TOPE de preguntas/recordatorios por WhatsApp por actividad del nodo (antes de pasar a una
    /// persona). null o &lt;=0 = valor por defecto del codigo. Metadato del nodo, editable sobre publicada.</summary>
    Task<WorkflowResult<bool>> SetNodeAgentMaxAsksAsync(Guid nodeId, int? maxAsks, CancellationToken cancellationToken = default);

    /// <summary>Fija el TRASPASO POR SALIDA de una compuerta con agente: mapa JSON { BpmnElementId destino -> nota
    /// para SARA } que el flujo deja al enrutar cada salida. null/vacio = sin traspaso. Metadato del nodo, editable
    /// sobre publicada. NotFound si el nodo no existe.</summary>
    Task<WorkflowResult<bool>> SetNodeAgentRouteHandoffAsync(Guid nodeId, string? handoffJson, CancellationToken cancellationToken = default);

    /// <summary>Fija el tablero + columna destino del nodo (enlace flujo &lt;-&gt; tableros); la actividad salta
    /// alli al activarse el paso. boardId null = no mueve; columnId null = primera columna del tablero.</summary>
    Task<WorkflowResult<bool>> SetNodeBoardTargetAsync(Guid nodeId, Guid? boardId, Guid? columnId, CancellationToken cancellationToken = default);

    /// <summary>Fija (o limpia, con null) el CONCEPTO DE CIERRE (ADR-0123) que el flujo estampa al llevar la
    /// actividad a la columna de cierre del nodo. Debe ser uno de los conceptos del tablero destino.</summary>
    Task<WorkflowResult<bool>> SetNodeCloseReasonAsync(Guid nodeId, string? closeReason, CancellationToken cancellationToken = default);

    /// <summary>Fija (o quita, con null) el flujo destino al que "salta" el nodo (handoff a otro proceso).
    /// Referencia suelta, se muestra en el panel del nodo (no se dibuja en el lienzo).</summary>
    Task<WorkflowResult<bool>> SetNodeJumpAsync(Guid nodeId, Guid? jumpToDefinitionId, CancellationToken cancellationToken = default);

    /// <summary>Fija el ORIGEN DEL ASIGNADO del nodo (Policy/InheritStart/InheritPrevious/FormField). Para
    /// FormField, <paramref name="formFieldCode"/> es el campo cuyo valor define el usuario; en los demas
    /// modos se ignora/limpia.</summary>
    Task<WorkflowResult<bool>> SetNodeAssigneeAsync(Guid nodeId, WorkflowAssigneeSource source, string? formFieldCode, CancellationToken cancellationToken = default);

    // ---- Propiedades y ciclo de vida de la definicion ----

    Task<WorkflowResult<bool>> UpdateDefinitionPropsAsync(Guid definitionId, string name, string? category, string? description, CancellationToken cancellationToken = default);

    /// <summary>Pausa una publicada: StartInstanceAsync del motor rechaza instancias nuevas.</summary>
    Task<WorkflowResult<bool>> PauseAsync(Guid definitionId, CancellationToken cancellationToken = default);

    Task<WorkflowResult<bool>> ResumeAsync(Guid definitionId, CancellationToken cancellationToken = default);

    /// <summary>Opcion "Permitir reasignar el flujo" (ADR-0220). Se fija en TODAS las versiones del ProcessCode
    /// (incluida la publicada y los borradores) para que alcance a las instancias en marcha de versiones viejas.</summary>
    Task<WorkflowResult<bool>> SetAllowTaskReassignmentAsync(Guid definitionId, bool allow, CancellationToken cancellationToken = default);

    /// <summary>Opcion "Reabrir el formulario al reiniciar" (ADR-0246). Se fija en TODAS las versiones del
    /// ProcessCode, igual que la de reasignar.</summary>
    Task<WorkflowResult<bool>> SetReopenFormsOnRestartAsync(Guid definitionId, bool reopen, CancellationToken cancellationToken = default);

    // ---- Importar BPMN (XML del modeler / archivo .bpmn) ----

    /// <summary>
    /// Importa un XML BPMN 2.0 (el que produce bpmn-js o un archivo .bpmn) y crea una
    /// definicion nueva en Borrador (version max+1 si el ProcessCode ya existe, via motor).
    /// Deriva ProcessCode y nombre del XML si no vienen. Reemplaza a ImportJsonAsync (ADR-0034).
    /// </summary>
    Task<WorkflowResult<FlowCanvasDto>> ImportBpmnAsync(string bpmnXml, CancellationToken cancellationToken = default);

    // ---- Exportar / importar JSON (formato del prototipo, DEPRECADO por ADR-0034) ----

    /// <summary>
    /// JSON del prototipo: props + nodos (con layout) + conexiones. Null si no existe.
    /// DEPRECADO (ADR-0034): el editor exporta XML BPMN; se conserva por compatibilidad.
    /// </summary>
    Task<string?> ExportJsonAsync(Guid definitionId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Importa el JSON del prototipo: genera el XML BPMN (writer) y crea una definicion
    /// nueva en Borrador (version max+1 si el codigo ya existe, via motor).
    /// DEPRECADO (ADR-0034): el editor importa/exporta XML BPMN via ImportBpmnAsync.
    /// </summary>
    Task<WorkflowResult<FlowCanvasDto>> ImportJsonAsync(string json, CancellationToken cancellationToken = default);

    // ---- Vinculos por nodo (formulario y reglas; permitidos tambien en publicadas) ----

    /// <summary>Catalogo de reglas del tenant (documentos no archivados) para el acordeon Reglas.</summary>
    Task<IReadOnlyList<FlowRuleCatalogItemDto>> ListRuleCatalogAsync(CancellationToken cancellationToken = default);

    /// <summary>AGREGA un formulario ACTIVO al nodo (WorkflowNodeForm: un nodo admite VARIOS; idempotente
    /// por {NodeId, DefinitionId}). El paso no se completa hasta enviar TODOS.</summary>
    Task<WorkflowResult<bool>> SetNodeFormAsync(Guid nodeId, Guid formDefinitionId, CancellationToken cancellationToken = default);

    /// <summary>Quita UN formulario del nodo (por su DefinitionId).</summary>
    Task<WorkflowResult<bool>> RemoveNodeFormAsync(Guid nodeId, Guid formDefinitionId, CancellationToken cancellationToken = default);

    /// <summary>Marca (o desmarca) un formulario del nodo como OBLIGATORIO para cerrar/decidir (ADR-0077):
    /// si required=true, el paso no se puede cerrar (ni elegir ruta en una compuerta) hasta ENVIAR ese
    /// formulario.</summary>
    Task<WorkflowResult<bool>> SetNodeFormRequiredAsync(Guid nodeId, Guid formDefinitionId, bool required, CancellationToken cancellationToken = default);

    /// <summary>Obligatorio POR SALIDA (compuertas, ADR-0077 v2): fija las salidas (BpmnElementId del nodo destino)
    /// donde el formulario es obligatorio. Vacio = no obligatorio en ninguna; con elementos = obligatorio solo en
    /// esas. El enforcement de la compuerta exige el form solo si la salida elegida esta en la lista.</summary>
    Task<WorkflowResult<bool>> SetNodeFormRequiredRoutesAsync(Guid nodeId, Guid formDefinitionId, IReadOnlyList<string>? requiredRouteKeys, CancellationToken cancellationToken = default);

    /// <summary>Marca si el formulario del nodo se CREA automaticamente al llegar al paso (true, por defecto)
    /// o no (false: queda para agregarlo a mano). Hermana de <see cref="SetNodeFormRequiredAsync"/>.</summary>
    Task<WorkflowResult<bool>> SetNodeFormAutoCreateAsync(Guid nodeId, Guid formDefinitionId, bool autoCreate, CancellationToken cancellationToken = default);

    Task<WorkflowResult<FlowNodeRuleDto>> AddNodeRuleAsync(Guid nodeId, Guid ruleId, CancellationToken cancellationToken = default);

    Task<WorkflowResult<bool>> RemoveNodeRuleAsync(Guid linkId, CancellationToken cancellationToken = default);

    Task<WorkflowResult<bool>> SetNodeRuleAutonomousAsync(Guid linkId, bool isAutonomous, CancellationToken cancellationToken = default);

    // ---- Agente de IA por nodo (ola 1: modelo y asignacion; la ejecucion es la ola 2) ----

    /// <summary>Agentes de IA del tenant para el selector del editor (activos primero).</summary>
    Task<IReadOnlyList<FlowAgentCatalogItemDto>> ListAgentCatalogAsync(CancellationToken cancellationToken = default);

    /// <summary>Agente asignado al nodo, o null si el nodo lo atiende solo gente.</summary>
    Task<FlowNodeAgentDto?> GetNodeAgentAsync(Guid nodeId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Asigna (o REEMPLAZA, upsert por el indice unico) el agente de IA del nodo. El agente
    /// debe existir en el tenant activo: el filtro global lo garantiza (uno de otro tenant se
    /// ve como inexistente -> NotFound).
    /// </summary>
    Task<WorkflowResult<FlowNodeAgentDto>> SetNodeAgentAsync(
        Guid nodeId, Guid aiAgentId, WorkflowAgentAutonomy autonomy, CancellationToken cancellationToken = default);

    /// <summary>Quita el agente del nodo (el paso vuelve a ser 100% humano).</summary>
    Task<WorkflowResult<bool>> RemoveNodeAgentAsync(Guid nodeId, CancellationToken cancellationToken = default);

    /// <summary>Clientes COLMENA del tenant para el selector de 'buscar_web' del editor (ADR-0091).</summary>
    Task<IReadOnlyList<FlowColmenaClientDto>> ListColmenaClientsAsync(CancellationToken cancellationToken = default);

    /// <summary>Lineas WhatsApp del tenant para el selector de 'preguntar_whatsapp' del editor (ADR-0092).</summary>
    Task<IReadOnlyList<FlowWhatsAppLineDto>> ListWhatsAppLinesAsync(CancellationToken cancellationToken = default);

    /// <summary>Ola 2 (ADR-0190): lineas de voz del tenant para el selector de linea por nodo del editor.</summary>
    Task<IReadOnlyList<FlowVoiceLineDto>> ListVoiceLinesAsync(CancellationToken cancellationToken = default);

    /// <summary>ADR-0091/0092/0093: fija los RECURSOS del agente del nodo para conseguir datos y potenciarlo:
    /// cliente Colmena (+ perfil) para 'buscar_web', agente de voz para 'llamar_telefono', linea WhatsApp
    /// (+ plantilla) para 'preguntar_whatsapp', instrucciones por paso (prompt extra) y permiso de correo
    /// ('enviar_correo'). null/false en un recurso = lo deshabilita. Requiere que el nodo ya tenga agente.</summary>
    Task<WorkflowResult<FlowNodeAgentDto>> SetNodeAgentResourcesAsync(
        Guid nodeId, FlowNodeAgentResourcesInput input, CancellationToken cancellationToken = default);
}
