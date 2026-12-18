# ADR-0252: CREAR_TAREA arma titulo y descripcion legibles

**Estado:** Aceptado
**Fecha:** 2026-12-18
**Decisores:** usuario (producto, "legible y ordenada, sin IA"), ECOREX.desarrollo

## Contexto

El verbo CREAR_TAREA sustituia los tokens {campo} con el valor CRUDO del formulario. En SOLDARCO (FRM-LEAD y
FRM-LEAD-WEB) la descripcion de la tarea salia con:

- el JSON de la ubicacion (`{"Pais":"Colombia",...}`);
- el id de la opcion en lugar de su etiqueta (`partes_repuestos`);
- frases colgando cuando un campo venia vacio (`Necesidad: .`).

Las tareas que crea el agente de IA en el mismo tablero se leen bien, y el usuario quiere lo mismo sin IA.

## Decision

- **Valores legibles** (`FormValueText`, puro), en el titulo y en la descripcion:
  - Geografia -> "Ciudad, Departamento, Pais", omitiendo las partes vacias. Aplica aunque no se conozca el tipo,
    si el valor es un objeto de ubicacion.
  - Select y Radio -> la etiqueta de la opcion. MultiCheck -> las etiquetas separadas por coma.
  - "otro" -> el texto del campo `{campo}_otro` si viene lleno.
  - Id desconocido -> el texto tal cual. Toggle -> Si/No.
- El tipo y las opciones salen de la definicion del formulario origen. El motor de reglas ahora pasa
  `RuleContext.FormDefinitionId` al enviar, en las reglas de campo/boton y en las reglas de nodo. Sin
  definicion, se usa el id de la respuesta. Si no hay ninguno, solo se aplica lo que no depende del tipo.
- **`descriptionTemplate`**: una frase (cortada por punto o salto de linea) cuyos tokens quedaron TODOS vacios
  se omite.
- **Nuevo parametro opcional `descriptionFields`**: lista ordenada `[{field, label}]` (o `["campo"]`). Arma una
  linea "Etiqueta: valor" por campo con valor y salta los vacios. Sin label usa la etiqueta del campo. Si se
  pasa, reemplaza a la plantilla.
- El contacto (telefono, correo) se incluye listandolo en `descriptionFields` o en la plantilla. Los campos de
  solicitante de la tarea siguen igual.

## Consecuencias

- La descripcion es determinista y legible, sin costo de IA.
- Las reglas existentes solo cambian en esto: ya no muestran JSON ni ids, y no dejan frases vacias.
- Sin migracion.
