# ADR-0267 - Guarda de avance de tareas para los modulos

- Fecha: 2026-12-27
- Estado: aceptado
- Pedido por: modulo Precios de Transferencia (condiciones C1 y C2), via su coordinacion

## Contexto

Un modulo necesita que una tarea suya no avance sin cumplir una condicion propia (por ejemplo, que el socio que aprueba
no sea quien documento) y que devolverla exija un motivo. No habia donde engancharlo: `IWorkflowRuleHook` corre al activar
un nodo y no puede impedir nada, y las validaciones de la bandeja no cubren los formularios, los agentes, los enlaces de
cliente ni el lector movil, que llaman directo al motor.

## Decision

- `ITaskAdvanceGuard.CheckAsync(TaskAdvanceRequest)` responde `Allow`, `Deny(mensaje)` o `RequireReason(mensaje)`. El
  modulo registra su guarda en DI y no toca el nucleo. Puede haber varios: un `Deny` gana siempre.
- `ITaskAdvanceGate` consulta a todos. **Sin guardas registrados no hace consultas y todo sigue igual** (es el caso hoy).
- Se pregunta despues de las validaciones propias y antes de modificar nada, en:
  - motor: cerrar paso, elegir salida de compuerta, rechazar, reabrir y reiniciar;
  - bandeja: antes de enviar los borradores del paso (luego el motor vuelve a preguntar);
  - tablero: mover a otra columna, sacar del tablero y pasar a otro tablero (tambien por cada subtarea que viaja);
  - tarea: pasar a Hecha o Cerrada por estado, y archivar;
  - flujo: cancelar la instancia desde la pantalla Flujos (`CancelFlow`, agregado el 2026-12-28).
- `RequireReason` se da por cumplido si la solicitud trae motivo. Tablero, detalle y tablero movil lo piden y reintentan
  la misma accion; queda en el paso del flujo o en la bitacora. Por MCP y por el lector movil llega como mensaje de error.
- Si un guarda lanza una excepcion, el avance se bloquea con un mensaje generico y el detalle queda en el log.
- Los guardas reciben siempre el usuario de la empresa (`TenantUserId`); null = nadie identificado (enlace o agente).
- La consulta corre en el mismo DbContext y la misma transaccion de quien llama: si el modulo cancela lo suyo y guarda
  antes de cerrar la tarea, su guarda ya lo ve. No hay una marca de "lo inicio el modulo": seria un permiso para saltarla.

## Lo que no cubre

- Pasos que una regla autocompleta y compuertas automaticas: se resuelven en la cascada del motor, sin preguntar.
- El archivado automatico de tareas terminadas, y borrar una columna del tablero (mueve todas sus tarjetas).
- Restaurar una tarea o reanudar un flujo cancelado: devuelven la tarea a donde estaba, no la adelantan.
- Enviar el ultimo formulario de un paso lo cierra: si el guarda niega, se revierte el envio completo. Conviene poner la
  condicion en la compuerta siguiente y no en ese paso.

## Consecuencias

- Sin migracion. El parametro del constructor es opcional para no romper las pruebas que arman los servicios a mano; una
  prueba comprueba que los cinco servicios lo reciben.
- El guarda corre en las tareas de todas las empresas: debe ser una sola consulta por indice y responder `Allow` si la
  tarea no es suya o no conoce la accion.
