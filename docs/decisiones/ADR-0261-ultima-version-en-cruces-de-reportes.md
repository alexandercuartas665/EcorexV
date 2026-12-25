# ADR-0261: Ultima version al cruzar reportes con formularios versionados

**Estado:** Aceptado
**Fecha:** 2026-12-25
**Decisores:** usuario (producto), ECOREX.desarrollo
**Corrige:** ADR-0068 (KeyTransform + Reduce) y el cruce de los libros de Analisis (ADR-0158)

## Contexto

Una tarea puede tener varias versiones de su cotizacion: "T00016-1", "T00016-4". El cruce quitaba repetidas por la
referencia COMPLETA, asi que sobrevivian todas, y al recortar el sufijo (beforeDash) ganaba la primera que devolviera la
BD, sin orden definido. En produccion el panel sumaba montos de versiones viejas. Los libros de Analisis tenian una copia del mismo codigo.

## Decision

- Con KeyTransform se agrupa por la clave YA transformada y queda una fila por clave. Paneles y libros usan la misma
  funcion, `PanelDataEngine.ReduceLookup`.
- "Ultima version" = la CREADA de ultima (`CreatedAt`). Fecha de transaccion y de envio solo desempatan, o suplen si la
  fuente no trae `CreatedAt`.
- **Empate** (v0.16.529): al copiar una tarea, todas las versiones de su formulario quedan con la misma fecha de creacion.
  Entonces gana el mayor numero de version ("-10" sobre "-2" sobre sin sufijo).
- `Keep = first` conserva la primera fila que llega. Sin KeyTransform nada cambia.
- `FormResponseReportReader` entrega las respuestas en orden de creacion y, si se supera el tope de 50.000, conserva las mas
  nuevas.

## Alternativas (medidas en un tablero real: 769 tareas, 67 con varias versiones)

- **Fecha de transaccion o de envio**: cambian al volver a guardar. En 8 tareas ganaba una version anterior.
- **Mayor sufijo**: hay referencias sin sufijo creadas despues de la "-1"; difiere en 7 tareas.
- **Version marcada como principal (`IsActive`)**: es opcional y 23 de las 67 no la tienen. Las tarjetas del tablero si la
  prefieren (y luego la enviada mas reciente), asi que tarjeta y panel pueden diferir: hoy en 4 tareas.

## Consecuencias

- Los montos de los paneles y libros con cruce por beforeDash cambian al desplegar: es la correccion.
- Una version nueva en borrador o en cero cuenta desde que se crea.
- Sin migracion y sin cambio de spec.
