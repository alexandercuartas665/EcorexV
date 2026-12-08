namespace Ecorex.Application.Workflows;

/// <summary>
/// Motor de flujos BPMN del tenant activo (FASE 4, ola 1: port del AdmWorkflow legacy).
/// Importa XML BPMN 2.0 estandar (guardado tal cual, portabilidad bpmn.io), publica
/// versiones, arranca instancias (opcionalmente ligadas a un TaskItem) y avanza casos
/// con la semantica heredada: tope de 50 iteraciones, historial append-only, ciclos por
/// RestartNodeId (CycleIndex+1) y hook de reglas autonomas (IWorkflowRuleHook).
/// Todo transaccional y con resultados tipados (patron TaskCoreResults); cero SQL crudo.
/// </summary>
public interface IWorkflowEngine
{
    /// <summary>Difiere los avisos de LLEGADA a pasos (ADR-0100) hasta <see cref="FlushDeferredNotificationsAsync"/>.
    /// Lo usa quien arranca el flujo DENTRO de su propia transaccion (crear una tarea): el aviso corre en un scope
    /// nuevo y, si saliera antes del commit, no veria la tarea (sin {tarea.*}, sin contacto). Implementacion por
    /// defecto vacia para no romper dobles de prueba.</summary>
    void BeginDeferNotifications() { }

    /// <summary>Envia los avisos diferidos (llamar DESPUES del commit) y vuelve al modo inmediato.</summary>
    Task FlushDeferredNotificationsAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

    /// <summary>Descarta los avisos diferidos (la operacion se revirtio) y vuelve al modo inmediato.</summary>
    void DiscardDeferredNotifications() { }

    /// <summary>RETIENE los avisos de llegada (y el trabajo post-commit) aun despues de que un llamador interno haga
    /// su Flush, hasta <see cref="ReleaseHeldNotificationsAsync"/>. Lo usa quien crea la tarea y DESPUES completa
    /// datos que el aviso del primer paso necesita: p.ej. Gestionar compra crea la tarea de la Orden de compra y
    /// luego siembra su formulario, cuyo PDF adjunta el aviso al proveedor. Anidable (contador).</summary>
    void HoldNotifications() { }

    /// <summary>Libera una retencion de <see cref="HoldNotifications"/>; al llegar a cero envia lo pendiente.</summary>
    Task ReleaseHeldNotificationsAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

    /// <summary>
    /// Importa un XML BPMN 2.0 y materializa definicion + nodos + aristas. Valida
    /// exactamente 1 startEvent, al menos 1 endEvent, ids unicos y aristas coherentes.
    /// Si el ProcessCode ya existe, crea una version nueva (max+1) NO publicada.
    /// </summary>
    Task<WorkflowResult<WorkflowDefinitionDto>> ImportBpmnAsync(ImportBpmnRequest request, CancellationToken cancellationToken = default);

    /// <summary>Publica la definicion; despublica cualquier otra version del mismo ProcessCode.</summary>
    Task<WorkflowResult<WorkflowDefinitionDto>> PublishAsync(Guid definitionId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Configura el destino de reinicio de un nodo (ID_REINICIO legacy). Los reinicios no
    /// forman parte del XML BPMN estandar, por eso se configuran tras importar.
    /// </summary>
    Task<WorkflowResult<bool>> SetRestartTargetAsync(Guid nodeId, Guid? restartNodeId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Arranca una instancia: crea el caso Running con el paso del startEvent (ciclo 0) y
    /// avanza automaticamente (los startEvent se completan solos), dejando current el/los
    /// siguientes. Si taskItemId viene, enlaza TaskItem.WorkflowInstanceId, pasa la tarea
    /// a Active respetando TaskItemStateMachine y registra la actividad "inicio flujo X".
    /// Detecta si el llamador ya abrio una transaccion y se une a ella.
    /// </summary>
    Task<WorkflowResult<WorkflowInstanceDto>> StartInstanceAsync(
        Guid definitionId, Guid? taskItemId = null, Guid? actorUserId = null, string actorName = "Sistema",
        CancellationToken cancellationToken = default);

    /// <summary>Pasos IsCurrent de la instancia con los datos de su nodo.</summary>
    Task<IReadOnlyList<WorkflowStepDto>> GetCurrentStepsAsync(Guid instanceId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Completa un paso current y Pending (con resultado/comentario de aprobacion para
    /// compuertas) y ejecuta el avance en cascada. StuckDetected si se alcanza el tope de 50.
    /// </summary>
    /// <param name="executedByAiAgentId">
    /// Agente de IA que cerro el paso (agentes en nodos, ola 2). Se registra JUNTO al usuario, no
    /// en su lugar: la traza debe distinguir un cierre humano de uno hecho por una maquina.
    /// </param>
    Task<WorkflowResult<WorkflowInstanceDto>> CompleteStepAsync(
        Guid instanceId, Guid stepId, Guid? executedByTenantUserId,
        string? approvalResult = null, string? approvalComment = null,
        Guid? executedByAiAgentId = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Rechaza un paso current y REACTIVA el paso anterior creando una fila nueva Pending
    /// del nodo previo (historial append-only: el paso rechazado se conserva).
    /// </summary>
    Task<WorkflowResult<WorkflowInstanceDto>> RejectStepAsync(
        Guid instanceId, Guid stepId, Guid? tenantUserId, string reason,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Completa una COMPUERTA ATENDIDA (ADR-0068) siguiendo la RAMA elegida por el humano, identificada por
    /// su nodo destino (ADR-0072). A diferencia de una compuerta automatica (que enruta por
    /// ConditionExpression), aqui la persona ELIGE el destino, asi que la rama se sigue por
    /// <paramref name="targetNodeId"/> aunque el edge no tenga nombre ni condicion. El destino debe ser una
    /// salida directa de la compuerta.
    /// </summary>
    Task<WorkflowResult<WorkflowInstanceDto>> ChooseGatewayRouteAsync(
        Guid instanceId, Guid stepId, Guid targetNodeId, Guid? tenantUserId, string? note = null,
        // Agente de IA que eligio la ruta (ADR-0090 ola B). Se registra JUNTO al usuario, no en su lugar:
        // una ruta elegida por un agente autonomo deja usuario null y agente con valor.
        Guid? executedByAiAgentId = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// REABRE un paso Task ya cerrado (ADR-0070): lo vuelve a Pending+IsCurrent y DESHACE los
    /// pasos que habia activado aguas abajo (los deja Skipped). Solo procede si ningun paso
    /// posterior fue cerrado por un humano (Task/EndEvent Completed) ni rechazado y la instancia
    /// sigue Running. Es el "deshacer" del cierre; la autorizacion la valida la bandeja.
    /// </summary>
    Task<WorkflowResult<WorkflowInstanceDto>> ReopenStepAsync(
        Guid instanceId, Guid stepId, Guid? tenantUserId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// REINICIA la instancia: cierra TODOS los pasos vigentes (Skipped; historial append-only) y abre un
    /// ciclo nuevo (CycleIndex+1, IsCycleStart, tope 50) en el nodo de reinicio -- por defecto el StartEvent
    /// del flujo, o el nodo cuyo <paramref name="restartNodeBpmnId"/> se indique. Si llega
    /// <paramref name="assigneeValue"/> (id o correo de un usuario del tenant), el/los paso(s) humano(s)
    /// resultante(s) y el asignado de la TAREA quedan en ese usuario; deja constancia en la bitacora.
    /// Pensado para un boton del formulario ("Rechazar"/"Redireccionar") que, cuando el ciclo arranco mal,
    /// lo reinicia reasignado a quien corresponde.
    /// </summary>
    Task<WorkflowResult<WorkflowInstanceDto>> RestartInstanceAsync(
        Guid instanceId, string? restartNodeBpmnId, string? assigneeValue,
        Guid? executedByTenantUserId, string? note,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// RE-RESUELVE el encargado del paso VIGENTE desde el campo del formulario (WorkflowAssigneeSource.FormField
    /// del nodo) y reasigna SOLO ese paso al nuevo usuario, SIN avanzar el flujo ni tocar el dueno de la TAREA.
    /// Pensado para que el encargado de una COMPUERTA ATENDIDA (p. ej. "Autorizar Compra", encargado tomado de
    /// text_ca893) DELEGUE la decision a otra persona: cambia ese campo y pulsa "Redireccionar"; la compuerta
    /// sigue vigente, ahora en manos del delegado. Usa el MISMO resolver que asigna el paso al activarse, asi la
    /// delegacion cae exactamente en quien caeria una activacion fresca. Solo aplica si el nodo toma el encargado
    /// de un campo del formulario; si no, devuelve Invalid.
    /// </summary>
    Task<WorkflowResult<WorkflowInstanceDto>> ReassignCurrentStepFromFormAsync(
        Guid instanceId, Guid stepId, Guid? actorUserId,
        CancellationToken cancellationToken = default);
}
