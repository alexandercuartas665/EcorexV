# ADR-0221: Cola post-commit del motor de flujos y cotizacion automatica a la matriz

**Estado:** Aceptado
**Fecha:** 2026-12-04
**Decisores:** usuario (producto), ECOREX.compras (rama feat/rfq-envio-proveedor), ECOREX.desarrollo (integracion)

## Contexto

Capa 10 (Compras): al aprobar una requisicion, la regla `GENERAR_REQUERIMIENTOS_DESDE_TABLA` crea las
necesidades de compra. Pedir la cotizacion a los proveedores de la matriz seguia siendo manual
("Cotizar a la matriz"). Se quiere que ocurra sola, en el nodo siguiente del flujo.

Hay dos obstaculos tecnicos:

1. Una regla autonoma de nodo corre DENTRO de la transaccion del avance del flujo. Crear una RFQ significa
   crear tareas (cada una con su propio flujo y sus transacciones). Ademas, el aviso al proveedor con
   `{rfq.enlace}` debe ver la RFQ ya guardada. Hacerlo dentro de la transaccion abierta no sirve.
2. El aviso de llegada al primer paso de una tarea nueva corre en otro scope. Si corre antes del commit de
   `TaskItemService.CreateAsync`, no ve la tarea (sin `{tarea.*}`, sin contacto, sin `{rfq.enlace}`).
   - v0.16.433 lo resolvio difiriendo los avisos hasta el commit (`BeginDeferNotifications`).
   - El hotfix v0.16.435 lo apago por el fallo de "Crear tarea" en Autorizacion de compras DIAN (SOLDARCO).
   - v0.16.436 corrigio la causa real: el DbContext del circuito quedaba envenenado por un SaveChanges
     fallido (`DbContextHigieneExtensions`, ligado en contexto efimero, anti-duplicado con lectura fresca).
   - SOLDARCO no tiene `notify_json` en ningun flujo publicado, asi que alli el diferido era un no-op.

## Decision

1. **Cola post-commit del motor** (`IWorkflowPostCommitQueue` / `WorkflowPostCommitQueue`, Scoped).
   - Una regla encola trabajo con `Enqueue(label, action)`.
   - El motor la drena (`DrainPostCommitAsync`) solo cuando ya NO hay transaccion activa: al final del
     avance si no difiere, o en `FlushDeferredNotificationsAsync` tras el commit del llamador.
   - Drena en orden, best-effort: un fallo se registra y no detiene el resto. Tiene guarda de reentrada.
   - Usa `CancellationToken.None`: lo encolado ya esta confirmado y no debe morir si la pagina se cierra.
   - Tolera `ObjectDisposedException` si el circuito ya se desecho.
   - `DiscardDeferredNotifications` NO vacia la cola. Cada accion re-lee sus datos tras el commit: si la
     operacion se revirtio, no encuentra nada y no hace nada.
2. **Verbo `COTIZAR_SEGUN_MATRIZ`** (`Rules/Verbs/CotizarSegunMatrizVerb.cs`, parametro `autoComplete`).
   - Toma las necesidades de la actividad origen (`RequerimientoCompra.SourceTaskItemId`).
   - Crea UNA RFQ por proveedor de la matriz, con todas sus lineas (`CotizarSegunMatrizLoteAsync`).
   - Omite, con aviso, al proveedor que ya tiene una RFQ abierta o una oferta vigente del producto.
   - Con transaccion activa, encola el trabajo. La accion abre un scope NUEVO (`IServiceScopeFactory`, con
     su propio DbContext) y re-lee las necesidades. Sin transaccion (disparo manual), corre en el acto.
3. **Vigencia de la oferta** (`RfqVigencia`, funcion pura).
   - Gana la fecha "vigente hasta" que declara el proveedor.
   - Si no la hay, cuentan los dias de vigencia de la matriz desde la fecha de cotizacion (o de captura).
   - Sin fecha ni dias, no hay ventana y siempre se vuelve a cotizar.
   - El dia de vencimiento cuenta completo. Aplica tambien a "Cotizar a la matriz" manual.
4. **Diferido de avisos reactivado** en `TaskItemService.CreateAsync` (`BeginDeferNotifications`).

## Opciones consideradas

- **Crear las RFQ dentro de la transaccion del avance.** Descartada: anida transacciones de otras tareas y
  el aviso no ve la RFQ.
- **Worker en segundo plano (outbox en BD).** Mas robusto ante caidas del proceso, pero requiere tabla,
  migracion y latencia de sondeo. Queda como evolucion si la cola en memoria pierde trabajo en la practica.
- **Cola en memoria por scope (elegida).** Sin migracion, inmediata y del mismo tenant. Si el proceso cae
  entre el commit y el drenado, se pierde ese envio: la RFQ puede pedirse a mano con "Cotizar a la matriz".

## Consecuencias

- Sin migracion. Sin cambios de UI.
- **Riesgo aceptado del diferido:** toca la creacion de TODA tarea con flujo.
  - Los avisos del primer paso ahora corren despues del commit, en un scope propio, y ven la tarea.
  - Antes corrian sin verla, asi que en flujos con `notify_json` en el primer nodo cambia el resultado
    (para bien: tokens y contacto llenos).
  - El aviso solo AGREGA filas (mensaje, conversacion, bitacora, enlaces), mas `LastMessageAt` de la
    conversacion. No toca filas que el circuito tenga rastreadas.
- Para que AGRO cotice solo hace falta CONFIGURAR la regla autonoma `COTIZAR_SEGUN_MATRIZ` en el nodo
  posterior a `GENERAR_REQUERIMIENTOS_DESDE_TABLA` del flujo de requisicion. Sin esa regla, nada cambia
  salvo el diferido.
- Pendiente fuera de esta decision: el portal `/cotizar/{token}` debe avisar al proveedor si se pierde la
  conexion (en la prueba local una respuesta se perdio por un corte del tunel).

## Adenda 2026-12-15: modo prueba

`COTIZAR_SEGUN_MATRIZ` acepta `proveedorPrueba` (Guid de un proveedor del Directorio, lista en el editor).

- Con valor, cada necesidad que la matriz resuelve se cotiza SOLO a ese proveedor, con el proceso de la regla.
- Si el valor no es valido (texto, inexistente o sin perfil Proveedor), la regla falla y no se cotiza a nadie.
  Nunca cae al envio real. Si es autonoma, el paso queda pendiente cuando el valor no es un Guid.
- Dentro del avance del flujo el envio corre tras el commit: un proveedor inexistente se detecta ahi y no crea RFQ.
- Orden obligatorio: primero desplegar, despues configurar. Una version anterior ignora el parametro.
