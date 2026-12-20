# ADR-0253: Ocultar el boton "Listo" del formulario dentro de una tarea

**Estado:** Aceptado
**Fecha:** 2026-12-18
**Decisores:** usuario (producto), ECOREX.desarrollo

## Contexto

Al llenar un formulario dentro de una tarea, la ventana muestra el boton "Listo" al pie. Esto pasa tanto al
crear la tarea (asistente) como en su detalle. "Listo" guarda el borrador y cierra la ventana.

En algunos formularios ese boton sobra o confunde: son los que se cierran con su propio boton, Enviar o un boton
de accion. Hasta ahora no habia forma de quitarlo.

## Decision

- Nueva opcion en Propiedades > General: "Ocultar el boton Listo al llenar dentro de una tarea".
- Se guarda como `hideDoneButton` en el theme_json de la definicion, igual que "Registro editable"
  (`keepEditable`), sin migracion. `FormThemeJson.WithFlag` la escribe o la quita sin tocar la apariencia.
- El renderizador avisa a su host con `OnHideDoneButton` al cargar la definicion. TaskDetailModal y TaskWizard
  ocultan entonces el pie con "Listo".
- La X de la ventana sigue cerrando y guardando el borrador, asi que nunca queda una ventana sin salida.

## Consecuencias

- Es configurable por formulario, sin codigo. Los formularios existentes no cambian (default false).
