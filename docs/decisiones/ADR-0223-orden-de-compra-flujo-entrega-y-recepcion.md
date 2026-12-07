# ADR-0223: Orden de compra al proveedor por flujo (PDF + enlace) y recepcion por linea con reposicion

**Estado:** Aceptado
**Fecha:** 2026-12-06
**Decisores:** usuario (producto), ECOREX.compras (rama feat/compras-familia-grupo)

## Contexto

"Generar orden de compra" (pestana Orden de compra del planificador, ADR-0222) creaba una actividad por
proveedor con el detalle en la descripcion, sin documento formal ni seguimiento de la entrega. El usuario pide
que todo lo ordenado entre a un FLUJO de proceso con un tablero nuevo (pendiente por recibir, validar recibo,
recibo aceptado, recibo con novedades), y que al proveedor le llegue de nuevo un WhatsApp y un correo
solicitando los productos. Decisiones del usuario: PDF + enlace; recepcion POR LINEA; ante novedad "avisar y
esperar reposicion"; PDF adjunto al correo; y el envio lo hace EL PASO DEL FLUJO (reglas de aviso del nodo,
configurables), no codigo fijo.

## Decision

- **OC formal**: consecutivo propio por tenant (`OC-0001`, prefijo configurable) y dos formularios SEMBRADOS
  anclados a la tarea: la OC (encabezado + grilla de lineas con totales, IVA, descuento y fletes; fuente del
  PDF con la plantilla de impresion elegida) y el borrador de RECEPCION (una fila por linea con su clave
  oculta). El mapeo vive en la configuracion de Requerimientos (`requerimientos.oc`, `OcFormMapDto`); campos
  inexistentes se ignoran, nada esta quemado. Sin migracion.
- **Entrega por el flujo**: el nodo "Pendiente por recibir" lleva reglas de aviso WhatsApp y Correo. El correo
  gano "Adjuntar PDF del formulario" (`AdjuntarPdfFormDefId` + plantilla) igual que WhatsApp
  (`IEmailSender`/`INotificationChannelSender` con adjuntos; si el PDF falla se envia sin el y se registra).
- **HOLD de avisos** (`IWorkflowEngine.HoldNotifications/ReleaseHeldNotificationsAsync`, anidable): la OC
  retiene los avisos de llegada hasta sembrar los formularios, para que el PRIMER paso ya adjunte el PDF.
- **Portal del proveedor** `/orden/{token}` (anonimo, token de 30 dias, tabla `requerimiento_rfq_tokens`
  reusada): ver la orden, descargar el PDF y CONFIRMAR con fecha estimada + observacion (queda en la bitacora).
  Token `{oc.enlace}` en los avisos; sin URL publica el enlace sale vacio y la plantilla NO se envia (candado
  existente de variables vacias).
- **Recepcion por linea**: verbo `REGISTRAR_RECEPCION_OC` (al enviar el formulario de recepcion y como regla
  autonoma del nodo "Recibo aceptado"). Empata filas por clave; linea COMPLETA (recibido >= pedido y sin
  novedad; un "Faltante" se da por resuelto con la cantidad completa) -> CERRADO en Requerimientos, y el padre
  se cierra cuando todas sus divisiones lo estan. Resumen por linea en la bitacora, sin repetirlo si no cambio.
- **Reposicion acumulada**: cada respuesta de recepcion de la tarea (`T00147`, `T00147-2`, ...) es una
  ENTREGA; se suman cantidades y la novedad vigente es la de la entrega mas reciente. Al enviar una recepcion
  con pendientes se siembra el borrador de la siguiente entrega SOLO con lo que falta, para anotar unicamente
  lo que llega.
- **Token numerico formateado** `{form.<campo>_fmt}` (es-CO, 607.860) para campos Number/Currency; el valor
  crudo `{form.<campo>}` no cambia (lo usan expresiones).

- **OC en tramite** (v2, pedido del usuario): lo ya generado SALE de la pestana "Orden de compra" (solo queda lo
  pendiente de generar) y se sigue en la vista "OC en tramite": una fila por OC con su consecutivo, el NUMERO DE
  ACTIVIDAD (enlace a la tarea) y la ETAPA = columna actual de la tarjeta en su tablero (la mueve el flujo), mas
  el avance de recepcion (lineas CERRADAS / total; Ejecutado = solo gestionada, no cuenta como recibida). Esta en
  la ventana Planificar (OC de esas necesidades) y como vista general en Requerimientos (todo el tenant). No se
  crea otro tablero: el de RECEPCION DE COMPRAS ya es el tablero de las OC. Solo lectura, sin migracion
  (`GetOrdenesEnTramiteAsync`, componente `OcEnTramitePanel`).

## Opciones consideradas

| Opcion | Pros | Contras |
|--------|------|---------|
| Envio desde codigo al generar la OC | Simple | Fijo; el usuario lo quiere en el paso del flujo |
| **Avisos del nodo + HOLD** (elegida) | Configurable por tenant, reusa el motor de avisos | Requiere retener avisos hasta sembrar |
| Nodo interno extra que siembra | Sin tocar el motor | Paso artificial visible en el flujo |
| Recepcion por OC completa | Menos UI | El usuario pidio por linea |

## Consecuencias

- La configuracion del tenant (formularios OC-COMPRA / REC-COMPRA, plantilla PDF, tablero RECEPCION DE
  COMPRAS, flujo FLW-OC y subcategoria "Orden de compra" como `requerimientos.compra_default`) se crea por
  script con respaldo + dry-run en produccion. El proceso de compra por ORIGEN tiene prioridad sobre el
  default: los origenes deben apuntar a "Orden de compra" o la OC no entra al flujo.
- El nodo fin "Compra recibida" debe tener columna destino ("Recibo aceptado"): el paso autonomo que se
  autocompleta no mueve la tarjeta (el motor solo la mueve en pasos que esperan a un humano).
- Al reabrir la recepcion fuera del paso no aparece el campo Decision; la ruta se elige en el menu del nodo.
- Validado local (5265) de punta a punta con PROVEEDOR PRUEBA (OC-0001 / T00147): WhatsApp con PDF, enlace,
  confirmacion, camino con novedad (aviso + regreso) y camino aceptado (lineas cerradas, flujo completado).
