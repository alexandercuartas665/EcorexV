# ADR-0232: Secciones editables en la vista movil

**Estado:** Aceptado
**Fecha:** 2026-12-11
**Decide:** usuario (dueno del producto), via preguntas en chat

## Contexto

El tablero movil abre los formularios de la tarea con la regla de escritorio: los borradores se editan y los
enviados, los heredados de la tarea origen y los de una tarea cerrada solo se consultan. En la operacion (por
ejemplo, el avance de una orden de trabajo) el operario necesita completar datos desde el celular en
formularios que ya se enviaron o que vienen de la tarea origen, sin reabrir todo el formulario.

## Decision

- Nueva opcion por seccion en el disenador: **"Editable en la vista movil"** (`FormContainer.EditableOnMobile`,
  migracion dual `FormContainerEditableOnMobile`). Aplica a la seccion y a todo lo que tenga dentro.
- En el tablero movil, un formulario que abre en consulta (enviado, heredado o paso del proceso ya cerrado) y
  tiene secciones marcadas habilita SOLO esas secciones; el resto sigue en consulta. No aplica si la tarea esta
  cerrada.
- Se guarda con **"Guardar cambios"** por `IFormResponseService.SaveMobileSectionsAsync`: el servidor toma lo
  guardado y reemplaza solo los campos de las secciones marcadas (ignora el resto aunque llegue). No envia ni
  reabre: un formulario Enviado **sigue Enviado**; no corre la regla de cierre; recalcula tablas y campos
  calculados como cualquier guardado. Cada guardado queda en la auditoria del formulario
  (`FormResponseAudit`, nota "edicion desde el tablero movil (secciones editables)").
- Los heredados de la tarea origen tambien se editan: el cambio queda en el formulario de la tarea origen.
- Se respeta el acceso por Dependencia/Cargo de la seccion (ADR-0082), con el mismo candado de la UI.
- La regla de que campos son editables vive en un solo lugar (`FormMobileSections`), compartida por el renderer
  y el servidor.

Junto con esto, la ficha del lector movil muestra **quien cargo cada tarea de origen y cuando** (usuario creador
y fecha en la zona horaria del tenant).

## Opciones consideradas

- **Reabrir el formulario a borrador al editar desde el movil**: obliga a reenviarlo completo y deja el flujo
  ligado en un estado raro. Descartada.
- **Solo en borradores**: no resuelve el caso (los formularios a completar ya estan enviados). Descartada.
- **Ignorar el cargo de la seccion en el movil**: abriria secciones restringidas a cualquiera. Descartada.

## Consecuencias

- Un formulario enviado puede cambiar despues del envio en las secciones marcadas; la auditoria registra cada
  cambio. Quien disena el formulario decide que secciones lo permiten.
- El candado por cargo sigue siendo de la UI (como en ADR-0082); el servidor limita a las secciones marcadas.
- Las reglas por cambio de campo no se disparan en este modo (el formulario esta en consulta); los botones de
  regla siguen como estaban.
