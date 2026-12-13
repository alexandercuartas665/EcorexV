---
tipo: receta
tema: formularios
---

# FO15 - Receta secciones editables en el celular

Volver a [[00 - LEEME PRIMERO]].

En el tablero movil, un formulario ya ENVIADO, uno que viene de la tarea origen o el de un paso ya cerrado se ve en
modo lectura. A veces el
equipo de campo necesita completar una parte despues: la hora de llegada, las fotos, la firma del cliente. Para eso
se marca esa seccion como **editable en la vista movil**.

## Como se marca

```json
{"name":"update_container","arguments":{"container_id":"<id de get_form>","name":"Cierre en sitio","editable_on_mobile":true}}
```

- Lo que tenga adentro la seccion (filas, columnas, subsecciones) tambien queda editable.
- El resto del formulario sigue cerrado en el celular. El servidor rechaza cambios fuera de esas secciones aunque
  alguien los intente.
- Se puede mandar al crear la seccion (`add_container`) o despues. `update_container` solo cambia lo que envias.
- Para quitarlo: `editable_on_mobile:false`.
- Respeta el acceso por cargo de la seccion y no aplica a tareas cerradas. El registro sigue Enviado: el celular
  guarda con "Guardar cambios" y queda constancia de quien cambio que.

## Cuando usarlo

| Caso | Seccion editable |
|---|---|
| Visita tecnica enviada desde oficina; el tecnico llena el cierre en sitio | "Cierre en sitio" (fotos, firma, hora) |
| Pedido que llega de la tarea origen; el despachador anota la entrega | "Entrega" (fecha, quien recibe) |

No lo uses para dejar editable TODO el formulario: para eso esta `registro_editable`
([[FO11 - Referencia de herramientas de reglas y opciones]]).

## Verifica

`get_form` muestra `editableOnMobile` en cada contenedor (`containers`). Pide al usuario que abra la tarea en el tablero movil:
solo los campos de esas secciones deben dejarse cambiar.
