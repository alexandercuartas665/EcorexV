# ADR-0256: Ritmo de una accion del motor por filtro: tope por dia y no repetir a los mismos contactos

**Estado:** Aceptado (pendiente de integracion y deploy con OK del usuario)
**Fecha:** 2026-12-22
**Decisores:** usuario (dueno del producto), dev principal

## Contexto

El motor de acciones por filtro (ADR-0056, ADR-0170) programa correos, WhatsApp, llamadas, etc. sobre el segmento
de un filtro de contactos dentro de ventanas de horario. El usuario pregunto que pasa si la bolsa del filtro es mas
grande que lo que quiere enviar por dia (por ejemplo 500 correos diarios sobre 8.000 contactos) y como evitar que,
al volver a caer la programacion otro dia, la accion le escriba a los mismos 500 de la ejecucion anterior.

Revisando el dispatcher (`ContactWorkflowDispatcher`):

1. "Tam. paquete" (`PackageSize`) topa cada PASADA del worker, no el dia. Sin "Repetir cada" el worker manda otro
   paquete en cada vuelta (cada minuto) y agota el filtro el mismo dia.
2. La memoria de "a quien ya se le envio" es la fila (paso, ventana, contacto, DIA): al dia siguiente todo el
   segmento vuelve a estar disponible y el motor empieza de nuevo por los mismos.
3. El segmento salia en el orden de la BD (sin ORDER BY): ni siquiera los "primeros 500" eran estables.

## Decision

Cada ACCION (paso, `ContactWorkflowStep`) tiene un ritmo propio, guardado en tres columnas nuevas:

- `DailyCap` (**tope por dia**): maximo de contactos que la accion alcanza en el dia local del tenant, sumando todas
  sus ventanas. Cuentan enviados y fallidos (se intento entregar); los **saltados** (sin correo, sin telefono, lista
  negra, sin plantilla) **no gastan cupo**. Cada pasada toma `min(paquete, lo que queda del dia)`. Null = sin tope.
  Se eligio por accion (no por ventana ni por cuenta de envio) a pedido del usuario: dos ventanas el mismo dia no
  duplican el tope.
- `RepeatMode` (**al mismo contacto**), texto:
  - `Daily` (**cada dia**, defecto y comportamiento historico): el no-repetir dura el dia. Lo ya programado no cambia.
  - `Once` (**una sola vez, goteo**): la memoria es el historial COMPLETO del paso (todas sus ventanas, todos los
    dias). Cada pasada sigue con los que nunca la recibieron hasta cubrir el filtro; despues se detiene. Los
    contactos que entren al filtro despues se suman solos.
  - `AfterDays` + `RepeatAfterDays` (**de nuevo despues de N dias, rotacion**): como el goteo, y cuando un contacto
    cumple N dias desde su ultimo envio vuelve a ser elegible; primero los que nunca recibieron, luego los mas
    antiguos.
- La memoria es de la **accion**, no de la ventana: editar o reemplazar ventanas no la reinicia.
- Orden en cada pasada (regla pura `ContactWorkflowPacingRules.PlanNext`): 1) fallidos que aun pueden reintentarse
  (`ContactWorkflowRetryPolicy`, misma fila), 2) nunca alcanzados en el orden del segmento, 3) en rotacion los que
  cumplieron la espera, 4) saltados por revisar, al final para que no frenen a los nuevos. Un fallido que agoto sus
  3 intentos cuenta como intentado: en goteo no reaparece otro dia.
- El segmento sale en **orden estable** (por Id) en todos los modos.
- Una fila nueva por contacto en el goteo/rotacion; si ya hay una de esa ventana HOY (por ejemplo de antes de cambiar
  el modo), no se inserta otra (el indice unico de dedupe sigue intacto). La Llamada IA conserva su "volver a llamar
  si no contesto" sobre la ultima fila del contacto.
- "Completar datos" (ADR-0230) no usa este ritmo: ya busca una sola vez por empresa con su propio paquete.

Superficies:

- Disenador (`ContactWorkflowDesigner`): bloque **RITMO DE ENVIO** por accion (tope por dia, "Al mismo contacto" con
  las tres opciones, dias si es rotacion), una frase que explica lo que va a pasar (en ambar si se combina "cada dia"
  con tope, porque vuelve a los mismos) y el avance: "Hoy: X de tope - Alcanzados en total / en la vuelta / hoy".
- Servicio: `ContactWorkflowPacing` en el guardado (null = conservar el ritmo actual del paso, asi los llamadores
  que no lo conocen, como la MCP al cambiar ventanas, no lo borran) y `GetProgressAsync`.
- MCP de marketing: `editar_paso_accion` acepta `tope_por_dia` (0 = sin tope), `repeticion`
  (`cada_dia` | `una_vez` | `cada_n_dias`) y `repetir_cada_dias`; `ver_acciones_filtro` devuelve `ritmo` por paso.
  De paso se corrigio que la MCP perdia la config de un paso "Completar datos" al guardar otros cambios.

Migracion dual `AddContactWorkflowPacing` (solo ADD: `daily_cap`, `repeat_mode` default `Daily`,
`repeat_after_days`).

## Consecuencias

- 500 por dia sobre 8.000 contactos en "una sola vez" tarda 16 dias y nadie recibe dos veces.
- "Cada dia" con tope sigue volviendo a los mismos: la pantalla lo advierte. No se cambio el defecto para no
  alterar campanas ya programadas.
- Dos instancias del worker sobre dos ventanas distintas de la misma accion en el mismo minuto podrian, en el
  goteo, escribirle dos veces a un contacto (el indice unico es por ventana). En prod corre un solo contenedor;
  se acepta.
- Cada pasada del goteo lee el historial completo del paso (columnas minimas); con decenas de miles de filas sigue
  siendo barato, pero si crece mucho se puede resumir por contacto.
- El tope protege la reputacion del remitente pero no el limite global del proveedor entre varias acciones: un tope
  por cuenta de envio (todas las acciones) queda como mejora futura.
