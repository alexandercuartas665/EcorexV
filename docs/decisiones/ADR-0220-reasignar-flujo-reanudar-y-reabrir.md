# ADR-0220: Permitir reasignar el flujo, reanudar flujos cancelados y reabrir siempre

**Estado:** Aceptado
**Fecha:** 2026-12-04
**Decisores:** usuario (producto), ECOREX.desarrollo

## Contexto

Tres problemas reportados en AGROMETALICAS (prod):

1. **Formulario en Borrador sin salida (T01154).** Un formulario de PASO se envio, el flujo avanzo y luego se
   reabrio: quedo en Borrador pero sus FormFlowLink siguieron `Completed`. La tarjeta decide por el estado del
   vinculo (`Completed` -> solo "Ver", solo lectura) y "Reabrir" solo aparecia en formularios Finalizados:
   no se podia ni editar ni reabrir. Ademas el reabrir no dejaba auditoria.
2. **Reasignar la tarea no traslada el flujo.** Al cambiar el encargado solo se movia el paso actual (y se
   bloqueaba si el nodo tenia cargo y el nuevo encargado no lo ocupa). Los pasos siguientes con
   `AssigneeSource = InheritStart` seguian resolviendo al INICIADOR de la instancia (`StartedByTenantUserId`),
   asi que el caso volvia al usuario anterior.
3. **Flujo cancelado al archivar (T00780).** Archivar la tarea cancela su flujo (ADR-0150). Si la tarea se
   restaura, el flujo queda muerto: no hay paso vigente que reasignar ni forma de continuar.

## Decision

1. **Reabrir en todos los casos.** La tarjeta muestra "Reabrir" en formularios Finalizados y tambien en un
   Borrador de paso cuyo vinculo ya esta `Completed`. Reabrir abre el editor en modo Fill y no toca el flujo
   (volver a enviar solo guarda: los links ya no estan Pending). `ReopenResponseAsync` audita la accion nueva
   `FormResponseAuditAction.Reopen` (snapshot + actor).
2. **Opcion de flujo "Permitir reasignar el flujo"** (`WorkflowDefinition.AllowTaskReassignment`, apagada por
   defecto, se fija en todas las versiones del ProcessCode). Con la opcion activa, `TaskItemService.AssignAsync`
   usa `WorkflowReassignment.ApplyAsync`: todos los pasos humanos vigentes pasan al nuevo encargado sin
   validacion de cargo y la instancia toma al nuevo encargado como responsable (`StartedByTenantUserId`), asi
   los pasos `InheritStart` siguientes le llegan a el. Nodos por cargo o por campo de formulario siguen su
   configuracion. Sin la opcion, comportamiento historico. Se configura en "Propiedades del flujo".
3. **Reanudar flujo cancelado** (`IWorkflowDesignService.ResumeInstanceAsync`). En la tarea restaurada, el
   diagrama muestra el aviso "Este flujo esta cancelado" con el boton "Reanudar flujo": los pasos que estaban
   vigentes al cancelar (Skipped con `CompletedAt` = momento de la cancelacion, +-5 s) vuelven a Pending +
   IsCurrent y la instancia a Running. Rechaza tarea archivada/cerrada u otro flujo en marcha. Si el flujo
   permite reasignar, los pasos pasan al encargado actual de la tarea. Un paso de agente conserva su marca de
   intento: no se relanza solo (no reenvia mensajes al cliente).

## Consecuencias

- Migracion aditiva dual `AddWorkflowAllowTaskReassignment` (columna bool, default false).
- Cambiar `StartedByTenantUserId` cambia a quien heredan los pasos InheritStart; hoy no tiene otros usos.
- El paquete JSON de flujos (ADR-0097) aun no exporta la opcion: al importar queda apagada.
