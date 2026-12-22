namespace Ecorex.Application.Forms;

/// <summary>
/// Regla de AUTO-MARCADO de una columna de grilla en la conversion de formularios (gridDerive): en cada fila del
/// grid destino, si <see cref="When"/> se cumple sobre el valor de la columna <see cref="From"/>, se pone
/// <see cref="Set"/> en la columna <see cref="Target"/>; si no, <see cref="Target"/> queda vacio. El resto de la
/// fila no se toca. Operadores <see cref="When"/>: "&gt;N" (numerico mayor que N, ej. "&gt;0"), "=&lt;valor&gt;"
/// (igualdad exacta trim + case-insensitive, ej. "=SI") y "notempty" (no vacio y distinto de "0"/"false"); extensible.
/// </summary>
public sealed record GridDeriveRule(string Target, string From, string When, string Set);

/// <summary>
/// Ciclo de vida de las respuestas de formularios dinamicos (ADR-0015): borrador con
/// autosave, envio con VALIDACION SERVIDOR completa por tipo (errores por fieldCode) y,
/// si la respuesta esta vinculada a un paso de flujo (FormFlowLink Pending), completa el
/// paso via IWorkflowEngine.CompleteStepAsync en la misma transaccion logica.
/// </summary>
public interface IFormResponseService
{
    /// <summary>
    /// Borrador para (definicion, referencia): si existe uno Draft lo devuelve; si no, lo
    /// crea. Con reference null SIEMPRE crea un borrador nuevo (respuesta anonima suelta).
    /// La definicion debe estar Active.
    /// </summary>
    Task<FormResult<FormResponseDto>> GetOrCreateDraftAsync(Guid definitionId, string? reference, CancellationToken cancellationToken = default);

    Task<FormResponseDto?> GetAsync(Guid responseId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Ancla una respuesta YA ENVIADA a una referencia (el numero de la tarea) cuando esa tarea aun
    /// no existia al diligenciarla. Lo usa el arranque FORM-FIRST (Ola B1): el usuario llena el
    /// formulario, el servidor lo valida y SOLO entonces nace la actividad; recien ahi hay numero
    /// que anclar. Idempotente y no destructivo: si la respuesta ya tiene referencia, no la pisa.
    /// </summary>
    Task<FormResult<FormResponseDto>> SetReferenceAsync(Guid responseId, string reference, CancellationToken cancellationToken = default);

    /// <summary>
    /// Guarda el documento de datos. Con submit=false (autosave) solo persiste; con
    /// submit=true valida TODO por tipo (required, min/max length, pattern, rango numerico,
    /// opcion valida, fecha valida) y devuelve ValidationFailed con errores por fieldCode
    /// si algo falla. Al enviar con FormFlowLink Pending: marca el link Completed y
    /// completa el paso del workflow (misma transaccion; rollback total si el motor falla).
    /// <paramref name="approvalResult"/> (opcional) es la DECISION capturada junto al formulario
    /// cuando el nodo tiene una compuerta adelante: se propaga a CompleteStep para que el motor
    /// resuelva el gateway (ADR-0037). Si el nodo no tiene compuerta adelante, se ignora.
    /// </summary>
    Task<FormResult<FormResponseDto>> SaveAsync(
        Guid responseId, IReadOnlyDictionary<string, FormFieldValue> data, bool submit,
        Guid? submittedByTenantUserId = null, string? approvalResult = null,
        IReadOnlyCollection<string>? hiddenFieldCodes = null,
        // Agente de IA que diligencio/envio el formulario (ADR-0090 ola C). Se hila hasta CompleteStepAsync
        // como AUTOR MAQUINA junto al humano (submittedByTenantUserId puede ser null en un envio autonomo).
        Guid? executedByAiAgentId = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Guardado del tablero movil sobre las secciones "Editables en la vista movil" (FormContainer.EditableOnMobile):
    /// toma lo guardado y reemplaza SOLO los campos de esas secciones con <paramref name="data"/>. No envia ni reabre:
    /// una respuesta Enviada sigue Enviada. Queda en la auditoria del formulario. Error si no hay secciones editables.
    /// </summary>
    Task<FormResult<FormResponseDto>> SaveMobileSectionsAsync(
        Guid responseId, IReadOnlyDictionary<string, FormFieldValue> data, Guid? actorTenantUserId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Formularios exigidos por los pasos current del flujo de una tarea: para cada paso
    /// cuyo nodo tenga WorkflowNodeForm, asegura (idempotente) el borrador de respuesta
    /// con Reference = numero de la tarea y su FormFlowLink, y los devuelve para la UI.
    /// </summary>
    Task<IReadOnlyList<TaskStepFormDto>> GetTaskStepFormsAsync(Guid taskItemId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Formulario del concepto (ActividadSubcategoria.FormDefinitionId) de la tarea + sus cotizaciones
    /// (todas las respuestas ancladas al numero de la tarea, como tarjetas). NO crea ninguna: la primera
    /// la crea el wizard y las demas se agregan con CreateTaskConceptFormAsync. Null si la tarea no tiene
    /// subcategoria, la subcategoria no define formulario, o el formulario no esta Active.
    /// </summary>
    Task<TaskConceptFormsDto?> GetTaskConceptFormsAsync(Guid taskItemId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Formularios de la tarea agrupados por GENERO (una definicion = un genero), para presentarlos y
    /// gestionarlos todos igual que los del concepto: el genero del concepto (si hay) + los generos del FLUJO
    /// (definiciones de WorkflowNodeForm de cualquier nodo; las de inicio siempre, las demas si tienen
    /// respuestas) + un catch-all de cualquier definicion con respuestas ancladas (p.ej. Orden de Trabajo
    /// derivada). Cada genero trae sus respuestas ("{numero}"/"{numero}-{n}") con un activo, EXCLUYENDO la
    /// respuesta del paso ACTUAL (esa se ve en "Formularios del proceso"). Vacio si la tarea no tiene generos.
    /// </summary>
    Task<IReadOnlyList<TaskConceptFormsDto>> GetTaskFormGenerosAsync(Guid taskItemId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Formularios del PRIMER PASO del flujo (evento de inicio) de una subcategoria, para que el wizard los
    /// ofrezca AL CREAR la actividad cuando el concepto no define formulario propio (ADR-0069). Vacio si la
    /// subcategoria no tiene flujo publicado, el inicio no tiene formularios, o estos no estan Active.
    /// </summary>
    Task<IReadOnlyList<CreationFlowFormDto>> GetSubcategoriaCreationFlowFormsAsync(Guid subcategoriaId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Crea una NUEVA cotizacion (respuesta en borrador) del formulario del concepto para la tarea,
    /// anclada a su numero. Para el boton "Agregar cotizacion". Error si la tarea no tiene formulario de
    /// concepto o esta Cerrada (Closed).
    /// </summary>
    Task<FormResult<TaskConceptFormItemDto>> CreateTaskConceptFormAsync(Guid taskItemId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Crea una NUEVA respuesta (borrador) de un GENERO cualquiera (definitionId) para la tarea, anclada a su
    /// numero ("{numero}-{n}"). Generaliza CreateTaskConceptFormAsync al boton "+ Agregar" de cualquier genero
    /// (concepto o flujo). Error si la tarea no existe/esta Cerrada o la definicion no esta Active.
    /// </summary>
    Task<FormResult<TaskConceptFormItemDto>> CreateTaskFormAsync(Guid taskItemId, Guid definitionId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Duplica una respuesta (formulario) de la tarea: copia su Data en una nueva en borrador, con el
    /// siguiente numero heredado ("{numero tarea}-{n}"). Para el boton "Copiar" de la tarjeta. Error si la
    /// tarea esta Cerrada o el formulario no esta anclado a una tarea.
    /// </summary>
    Task<FormResult<TaskConceptFormItemDto>> DuplicateResponseAsync(Guid responseId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Salto de flujo (ADR-0076 v2): copia un formulario de la TAREA PADRE a esta tarea hija como borrador
    /// EDITABLE anclado al numero de la hija ("{numero hija}-{n}"), con todo su Data. Los heredados del padre son
    /// solo consulta y no cuentan para el obligatorio de los pasos de la hija: esta copia si. Error si la tarea no
    /// existe/esta Cerrada, no tiene padre, o el formulario no esta anclado al numero del padre.
    /// </summary>
    Task<FormResult<TaskConceptFormItemDto>> CopyParentFormToTaskAsync(Guid responseId, Guid taskItemId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Marca cual respuesta de la tarea es la ACTIVA por defecto (exclusivo por tarea: desmarca las
    /// demas del mismo conjunto de la tarea). Con una sola respuesta no hace falta: ya es la activa.
    /// </summary>
    Task<FormResult<bool>> SetActiveTaskFormAsync(Guid responseId, CancellationToken cancellationToken = default);

    /// <summary>
    /// TRANSFORMACION (ADR-0078): crea un registro NUEVO de <paramref name="targetDefinitionId"/> a partir de
    /// <paramref name="sourceResponseId"/>, copiando los campos por field_code que el destino conozca (con el
    /// mapeo explicito {origen: destino} para los que cambian de nombre) y heredando el ANCLAJE a la tarea del
    /// origen (misma tarea, ordinal nuevo) o sin anclaje si el origen es suelto. Devuelve el id del nuevo
    /// registro (borrador). Lo usa el verbo CONVERTIR_A_FORMULARIO (p.ej. Cotizacion -> Orden de Trabajo).
    ///
    /// <paramref name="contextDefaults"/> (opcional, configurable en la regla): valores por defecto/transformacion
    /// { campoDestino: token } que RELLENAN campos del destino SIN origen (solo si quedan vacios). Un token que
    /// empieza por '@' se resuelve desde el contexto (p.ej. '@usuario.nombre' = nombre del usuario que ejecuta,
    /// '@usuario.email', '@fecha.hoy', '@fecha.hora'); cualquier otro valor se toma como constante literal.
    /// <paramref name="actorTenantUserId"/> es el TenantUser que dispara la conversion (para resolver '@usuario.*').
    /// </summary>
    /// <param name="gridMapping">Opcional. Remapeo de COLUMNAS por grilla (GridDetail) cuando los ids difieren
    /// entre origen y destino: { gridFieldCode: { colOrigen: colDestino } }. Cada fila del destino queda SOLO
    /// con las columnas mapeadas; las no mapeadas se omiten. Sin entrada para la grilla -> se copia tal cual.</param>
    /// <param name="gridDerive">Opcional (ADITIVO, corre DESPUES de la copia verbatim/gridMapping): por grilla,
    /// AUTO-MARCA columnas por fila segun una condicion sobre OTRA columna de la MISMA fila. No toca el resto de
    /// la fila. Forma: { gridFieldCode: [ { target, from, when, set } ] }. Por cada regla y fila del destino, si
    /// <c>when</c> se cumple sobre <c>row[from]</c> entonces <c>row[target] = set</c>; si no, target queda vacio.</param>
    /// <param name="seedGrid">Opcional (ADITIVO): SIEMBRA filas NUEVAS en grillas del destino a partir de campos
    /// ESCALARES del origen. Forma: { gridFieldCode: [ { colDestino: valor } ] }. El valor admite tokens
    /// <c>{campoOrigen}</c> (valor del campo del origen, tambien dentro de un texto), los tokens de contexto de
    /// <paramref name="contextDefaults"/> ('@usuario.nombre', '@fecha.hoy', ...) o una constante. Una fila cuyos
    /// tokens {campo} quedan TODOS vacios no se crea. Si la grilla ya viene copiada del origen con filas, las
    /// sembradas se AGREGAN; si no, se aplican solo si la grilla del destino esta vacia (refrescar no duplica).</param>
    Task<FormResult<Guid>> CreateDerivedFormAsync(
        Guid sourceResponseId, Guid targetDefinitionId,
        IReadOnlyDictionary<string, string>? fieldMapping,
        IReadOnlyDictionary<string, string>? contextDefaults = null,
        Guid? actorTenantUserId = null,
        IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>>? gridMapping = null,
        IReadOnlyDictionary<string, IReadOnlyList<GridDeriveRule>>? gridDerive = null,
        IReadOnlyDictionary<string, IReadOnlyList<IReadOnlyDictionary<string, string>>>? seedGrid = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Formularios DERIVADOS anclados a la tarea (ADR-0078): respuestas cuyo Reference es el numero de la
    /// tarea (o "{numero}-{n}") pero cuya definicion NO es la del concepto -- p.ej. una Orden de Trabajo
    /// creada por transformacion desde una cotizacion. Para mostrarlas como tarjetas extra en la pestana
    /// Formularios de la tarea. Excluye la definicion del concepto (esas ya salen por GetTaskConceptFormsAsync).
    /// </summary>
    Task<IReadOnlyList<TaskRelatedFormDto>> GetTaskRelatedFormsAsync(Guid taskItemId, CancellationToken cancellationToken = default);

    /// <summary>
    /// El registro DERIVADO de una respuesta (ADR-0078): si <paramref name="sourceResponseId"/> ya fue
    /// convertida (verbo CONVERTIR_A_FORMULARIO), devuelve el destino (Orden de Trabajo) con su numero; null si
    /// no. La UI lo usa para marcar la origen como "convertida" y para reabrir el derivado (idempotente).
    /// </summary>
    Task<DerivedFormRefDto?> GetDerivedRecordAsync(Guid sourceResponseId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Formularios relevantes para un tablero (ADR-0065): el del concepto de sus tareas + los de los
    /// pasos de su flujo. Para el selector "Elijo un formulario" del configurador de columnas.
    /// </summary>
    Task<IReadOnlyList<BoardFormDto>> GetBoardFormsAsync(Guid boardId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Para cada tarea del tablero y cada definicion pedida, el Data del formulario EFECTIVO
    /// (activo si es del concepto; si es de paso, la respuesta Submitted/mas reciente anclada a la
    /// tarea). Solo lectura, para pintar campos de formulario como columnas de la vista Lista.
    /// </summary>
    Task<IReadOnlyList<TaskFormDataDto>> GetBoardTaskFormValuesAsync(Guid boardId, IReadOnlyList<Guid> definitionIds, CancellationToken cancellationToken = default);

    /// <summary>
    /// Campos GridDetail de los formularios del tablero (ADR-0065), con sus columnas, para elegir UNO
    /// como fuente del DETALLE expandible de la vista Lista (p.ej. los items de una cotizacion).
    /// </summary>
    Task<IReadOnlyList<BoardGridSourceDto>> GetBoardGridSourcesAsync(Guid boardId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Filas del GridDetail <paramref name="gridFieldCode"/> (del formulario EFECTIVO de cada tarea) para
    /// cada tarea del tablero. Solo lectura, para pintar el detalle expandible (los items) en la Lista.
    /// </summary>
    Task<IReadOnlyList<TaskGridRowsDto>> GetBoardTaskGridRowsAsync(Guid boardId, Guid formDefId, string gridFieldCode, CancellationToken cancellationToken = default);

    /// <summary>
    /// Reabre una respuesta Finalizada (Submitted -> Draft) para volver a editarla ("Reabrir"). Guard:
    /// la tarea asociada no puede estar Cerrada (Closed). Sin efecto si ya es borrador.
    /// </summary>
    Task<FormResult<FormResponseDto>> ReopenResponseAsync(Guid responseId, Guid? actorTenantUserId = null, CancellationToken cancellationToken = default);

    /// <summary>Anula un registro transaccional confirmado (ola F3): Voided + motivo + auditoria; no libera el numero.</summary>
    Task<FormResult<FormResponseDto>> VoidAsync(Guid responseId, string reason, Guid? byTenantUserId = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// BORRA de verdad un registro (a diferencia de <see cref="VoidAsync"/>, que solo lo anula).
    /// Uso: quitar registros de prueba o cargados por error. Limpia en una transaccion los enlaces
    /// que lo referencian (maestro-detalle y notas de tercero) y libera su numero; los vinculos de
    /// flujo caen por cascada de BD. Irreversible: la UI debe confirmar.
    /// </summary>
    /// <summary>SOFT-DELETE (integridad): marca la respuesta como borrada (nunca DELETE fisico), audita quien/cuando
    /// con snapshot del jsonb previo. RECHAZA borrar una respuesta ya ENVIADA (Submitted). deletedByTenantUserId =
    /// quien la borra (para la auditoria).</summary>
    Task<FormResult<bool>> DeleteRecordAsync(Guid responseId, Guid? deletedByTenantUserId = null, CancellationToken cancellationToken = default);

    /// <summary>Audita un SNAPSHOT del jsonb al generar/enviar el PDF de la respuesta (accion PdfSnapshot). Asi,
    /// incluso si luego se pierde la fila, queda el estado que se envio al cliente. Best-effort (no lanza).</summary>
    Task RecordPdfSnapshotAsync(Guid responseId, string? note = null, CancellationToken cancellationToken = default);

    /// <summary>Registros (respuestas enviadas) de una definicion, para la bandeja del formulario-modulo (ola F4).</summary>
    Task<IReadOnlyList<FormRecordListItemDto>> ListRecordsAsync(Guid definitionId, CancellationToken cancellationToken = default);

    /// <summary>Exporta los registros de la bandeja a Excel (.xlsx) con las columnas configuradas (ola F4). Null si no es modulo.</summary>
    Task<byte[]?> ExportRecordsXlsxAsync(Guid definitionId, CancellationToken cancellationToken = default);

    // ---- Maestro-detalle (ola F5, doc 01 D7) ----

    /// <summary>Registros hijos enlazados a un campo Subform del padre.</summary>
    Task<IReadOnlyList<FormRecordListItemDto>> ListChildrenAsync(Guid parentResponseId, string parentFieldCode, CancellationToken cancellationToken = default);

    /// <summary>Crea un registro hijo (borrador) de la definicion dada y lo enlaza al padre. Devuelve el id del hijo.</summary>
    Task<FormResult<Guid>> AddChildAsync(Guid parentResponseId, string parentFieldCode, Guid childDefinitionId, CancellationToken cancellationToken = default);

    /// <summary>Quita el enlace de un hijo (el registro hijo se conserva, se desengancha del padre).</summary>
    Task<FormResult<bool>> UnlinkChildAsync(Guid parentResponseId, string parentFieldCode, Guid childResponseId, CancellationToken cancellationToken = default);

    // ---- Gestion por FILA del GridDetail (ADR-0085): el hijo cuelga de UNA fila/persona del padre ----

    /// <summary>Crea un registro-hijo (una gestion) ligado a la FILA parentRowId del campo GridDetail del
    /// padre. Igual que AddChildAsync pero el enlace guarda ParentRowId. El padre debe existir (estar guardado).</summary>
    Task<FormResult<Guid>> AddRowChildAsync(Guid parentResponseId, string parentFieldCode, string parentRowId, Guid childDefinitionId, CancellationToken cancellationToken = default);

    /// <summary>Gestiones (hijos) de una FILA concreta del grid del padre.</summary>
    Task<IReadOnlyList<FormRecordListItemDto>> ListRowChildrenAsync(Guid parentResponseId, string parentFieldCode, string parentRowId, CancellationToken cancellationToken = default);

    /// <summary>Id del hijo YA EXISTENTE de una definicion concreta ligado a la FILA (una gestion por tipo por
    /// fila): permite REABRIR el registro guardado en vez de crear uno nuevo al reclicar la pildora. Null si
    /// aun no hay ninguno; si hubiera varios, devuelve el primero por orden.</summary>
    Task<Guid?> FindRowChildAsync(Guid parentResponseId, string parentFieldCode, string parentRowId, Guid childDefinitionId, CancellationToken cancellationToken = default);

    /// <summary>Conteo de gestiones por fila y por definicion-hija: rowId -> (childDefinitionId -> conteo).
    /// Para pintar los badges de las pildoras sin N consultas.</summary>
    Task<IReadOnlyDictionary<string, IReadOnlyDictionary<Guid, int>>> CountRowChildrenAsync(Guid parentResponseId, string parentFieldCode, CancellationToken cancellationToken = default);

    /// <summary>
    /// Abre el registro hijo de una ACTIVIDAD de linea (ADR-0258). A diferencia de la gestion, una fila tiene VARIOS
    /// hijos de la misma definicion, asi que se busca por <paramref name="recordId"/> y solo vale si cuelga de ESA
    /// fila. NO escribe en la base: si no existe devuelve en <see cref="RowRecordDto.Draft"/> los datos iniciales
    /// (<paramref name="prefill"/>) para <see cref="CreateRowRecordAsync"/>. Sin definicion hija o sin prefill = NotFound.
    /// </summary>
    Task<FormResult<RowRecordDto>> OpenRowRecordAsync(
        Guid parentResponseId, string parentFieldCode, string? parentRowId, Guid? recordId, Guid? childDefinitionId,
        IReadOnlyDictionary<string, FormGridActivityValue>? prefill, CancellationToken cancellationToken = default);

    /// <summary>
    /// Crea el registro hijo de una actividad y su vinculo con la fila, en una sola escritura y solo si los campos
    /// validan (ADR-0258). Aqui, y solo aqui, corren las reglas al enviar.
    /// </summary>
    Task<FormResult<FormResponseDto>> CreateRowRecordAsync(
        Guid parentResponseId, string parentFieldCode, string parentRowId, Guid recordId, Guid childDefinitionId,
        IReadOnlyDictionary<string, FormFieldValue> data, Guid? actorTenantUserId = null,
        IReadOnlyCollection<string>? hiddenFieldCodes = null, CancellationToken cancellationToken = default);

    /// <summary>Guarda la edicion de un registro hijo de fila VALIDANDO sus campos (ADR-0258). Sigue editable (no se
    /// envia ni se bloquea) y no vuelve a correr las reglas al enviar.</summary>
    Task<FormResult<FormResponseDto>> SaveRowRecordAsync(
        Guid responseId, IReadOnlyDictionary<string, FormFieldValue> data, Guid? actorTenantUserId = null,
        IReadOnlyCollection<string>? hiddenFieldCodes = null, CancellationToken cancellationToken = default);

    /// <summary>Retira (soft-delete auditado) un registro hijo de ESA fila: una fila duplicada trae el id del registro de
    /// la original y no puede retirarlo. False = no aplico.</summary>
    Task<FormResult<bool>> RetireRowRecordAsync(
        Guid parentResponseId, string parentFieldCode, string? parentRowId, Guid recordId,
        Guid? actorTenantUserId = null, CancellationToken cancellationToken = default);

    /// <summary>Resuelve el Id de una definicion ACTIVA por su codigo (tenant-scoped). Para las pildoras de
    /// gestion, que referencian la def-detalle por codigo (FRM-CRM-COT...). Null si no existe/activa.</summary>
    Task<Guid?> ResolveDefinitionIdByCodeAsync(string code, CancellationToken cancellationToken = default);

    /// <summary>
    /// Prellena (idempotente) el BORRADOR del formulario <paramref name="definitionCode"/> (activo, del tenant) anclado
    /// a <paramref name="reference"/> (p.ej. el numero de la tarea) con <paramref name="values"/>: solo los campos que
    /// existen en el destino (mismo codigo, o el de <paramref name="mapping"/> { campoOrigen: campoDestino }), con el
    /// valor crudo. Si ya hay respuesta para (formulario, referencia) no la toca, salvo un borrador vacio que llena.
    /// NotFound si el formulario no existe o no esta activo (el llamador decide si eso es un error).
    /// </summary>
    Task<FormResult<PrefillDraftOutcome>> PrefillDraftAsync(
        string definitionCode, string reference, IReadOnlyDictionary<string, string?> values,
        IReadOnlyDictionary<string, string>? mapping = null, Guid? actorTenantUserId = null,
        CancellationToken cancellationToken = default);
}
