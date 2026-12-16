# ADR-0246: Reabrir el formulario al reiniciar un flujo

**Estado:** Aceptado
**Fecha:** 2026-12-15
**Decisores:** usuario (producto), ECOREX.compras

## Contexto

Cuando una compuerta rechaza y el flujo reinicia en un paso anterior (requisicion de materiales de AGRO), el
formulario de ese paso sigue Enviado y su vinculo Completed. Se puede corregir, pero con tres pasos que nadie
adivina: "Reabrir" en la pestana Formularios, enviarlo de nuevo y "Cerrar actividad" (ADR-0220: reabrir a mano no
toca el flujo).

## Decision

Opcion por flujo "Reabrir el formulario al reiniciar" (`WorkflowDefinition.ReopenFormsOnRestart`), en Propiedades
del flujo. Apagada por defecto y fijada en todas las versiones del ProcessCode, como la de reasignar.

Con la opcion activa, al abrir un ciclo nuevo en un paso que queda pendiente, el motor:

- pasa a Borrador las respuestas enviadas de ese paso en la instancia, con sus datos;
- devuelve su vinculo a Pending, asi enviar el formulario (o cerrar la actividad) vuelve a avanzar el flujo;
- audita `Reopen` con la copia de lo que estaba enviado.

Todo va en la transaccion del reinicio.

## Alcance

- Solo el paso donde REINICIA el ciclo (nodo con `RestartNodeId` o reinicio pedido por una regla). Los pasos
  posteriores que reutilizan el mismo formulario lo siguen viendo en solo lectura.
- Una flecha que vuelve directo a un paso, sin nodo de reinicio, no abre ciclo y no reabre nada.
- Solo formularios que el paso sigue teniendo configurados.

## Opciones consideradas

- **Reabrir siempre.** Descartada: cambia el comportamiento de flujos de otras empresas que hoy conservan el
  formulario original como evidencia.
- **Crear una respuesta nueva en cada ciclo.** Descartada: obliga a diligenciar todo otra vez y choca con el
  anclaje por numero de tarea.

## Consecuencias

- Migracion aditiva dual `AddWorkflowReopenFormsOnRestart` (bool, default false).
- El paquete JSON de flujos (ADR-0097) no exporta la opcion: al importar queda apagada.
