# ADR-0258: la actividad por linea puede ser un formulario hijo completo

- Estado: aceptada (2026-12-22). Extiende ADR-0257 y ADR-0085.

## Contexto

ADR-0257 dejo configurables los campos del mini formulario de una actividad, pero dentro de la celda: sin reglas,
sin calculos y sin adjuntos. El usuario pidio que cada actividad sea un formulario dinamico de verdad. Las pildoras
de gestion (ADR-0085) ya cuelgan registros de una fila con `form_record_links`, pero suponen UN registro por fila y
definicion, y sus hijos se guardan siempre como borrador: no validan obligatorios ni corren las reglas al enviar.

## Decision

1. La columna `activities` acepta `"def":"<CODIGO>"`. Con esa clave, elegir una actividad abre ese formulario
   publicado como registro hijo de la fila. Sin ella, sigue el mini formulario de ADR-0257.
2. La celda guarda el id del registro (`reg`), porque una fila tiene varios hijos de la misma definicion. El id solo
   vale si el registro cuelga de esa misma fila: una copia del formulario o una linea duplicada no abre ni borra los del original,
   y al abrir la actividad recibe su propio registro.
3. `objetivo`, `fecha` y `asignacion` de la celda son una foto de los campos del hijo con ese codigo. Chips,
   impresion y Excel no cambian. Si el hijo no tiene alguno de esos campos, la celda conserva lo que habia.
4. Guardar valida los campos como un envio, pero el registro sigue en borrador y se puede editar siempre
   (`SaveRowRecordAsync`). Las reglas al enviar corren SOLO en el primer guardado (decision del usuario), que se
   reconoce por `SubmittedAt`. No hizo falta migracion.
5. El hijo de una actividad no se autoguarda: cerrar sin guardar no cambia nada. Cancelar una actividad nueva retira
   su registro vacio; quitar la actividad o borrar la linea retira el suyo (soft-delete auditado), y solo despues de
   haber guardado la linea.
6. Una actividad registrada antes de esta decision se convierte al abrirla y guardarla: el hijo nace con sus datos.

## Consecuencias

- Los campos extra del hijo (resultado, estado, adjuntos) viven en su registro: no salen en el resumen de la linea.
- La foto de la celda se actualiza al guardar desde la linea. Si el registro se edita desde otra pantalla, la linea
  muestra lo anterior hasta que se vuelva a guardar desde ella.
- El enlace publico sigue con el mini formulario y muestra en solo lectura las actividades que ya tienen registro.
- Si el navegador se cierra con una actividad nueva abierta, queda un borrador vacio sin enlazar en la celda.

## Alternativas descartadas

- Ampliar los campos dentro de la celda con reglas y adjuntos: seria un segundo motor de formularios.
- Reusar la pildora tal cual: un solo registro por fila y definicion, sin validacion.
