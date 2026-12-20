# ADR-0251: Tarjeta o grafico que ignora el filtro de fecha (IgnoreDateRange)

**Estado:** Aceptado
**Fecha:** 2026-12-18
**Decisores:** usuario (producto), ECOREX.desarrollo
**Extiende:** ADR-0210 (DateField por tile) y ADR-0249 (DenWhen)

## Contexto

El filtro de fecha del panel "Pipeline comercial - monto por estado" (AGRO) esta atado a la fecha de CREACION
y se aplica a todo el panel. Algunas tarjetas miden un ESTADO VIGENTE, no un evento con fecha: "Monto en
seguimiento" debe mostrar todo lo que esta en Seguimiento HOY. Con un rango puesto solo sumaba lo creado en el
rango y el valor bajaba. DateField (ADR-0210) cambia el campo de fecha, pero no permite quitarla.

## Decision

- `IgnoreDateRange` (bool, false por defecto) en `PanelKpi` y en `PanelWidget`.
- Conjunto base del tile, por precedencia (`PanelDataEngine.BaseSet`):
  1. `IgnoreDateRange` = conjunto con todos los demas filtros (dropdowns + Where fijo) y SIN ningun daterange;
  2. si no, `DateField` con rangos activos = rangos reevaluados contra ese campo (ADR-0210);
  3. si no, el conjunto filtrado del panel.
- When, DenWhen (percentOfTotal) y la agregacion se aplican igual sobre ese conjunto.
- El validador RECHAZA `IgnoreDateRange` junto con `DateField` en el mismo tile (se contradicen).

## Consecuencias

- Tarjetas de "valor presente" como dato, sin codigo. Paneles existentes no cambian.
- Sin cambio de esquema: el spec es JSON.
