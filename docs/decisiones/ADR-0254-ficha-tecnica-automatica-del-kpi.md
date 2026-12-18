# ADR-0254: Ficha tecnica automatica del KPI (de donde sale el dato)

**Estado:** Aceptado
**Fecha:** 2026-12-18
**Decisores:** usuario (producto), ECOREX.desarrollo (pedido de la sesion de reportes)
**Relacion:** DateField (ADR-0210), DenWhen (ADR-0249), IgnoreDateRange (ADR-0251)

## Contexto

Los KPI de un panel (PanelSpec) pueden tener filtro propio (When), base propia del porcentaje (DenWhen) y su
propia fecha (DateField, IgnoreDateRange). Quien mira el panel no ve nada de eso.

Ejemplo: no se sabe que "Cierres ganados" cuenta por fecha de entrada a la etapa y no por fecha de creacion.
El usuario pidio ver la procedencia del dato al pasar el cursor.

## Decision

- **Ficha 100% automatica**, derivada del spec. No hay texto libre del autor; lo decidio el usuario.
  `PanelHelpText.ForKpi` (puro) arma las lineas:
  - **Mide:** suma, conteo, promedio, conteo distinto o porcentaje.
  - **Filtro:** When legible, o "sin filtro propio".
  - **Base (100%):** solo en percentOfTotal; DenWhen legible, o "todo el panel".
  - **Fecha:** IgnoreDateRange = "valor presente"; si no, DateField; si no, el campo del daterange del panel.
    Es la misma precedencia que `BaseSet`.
  - **Ambito:** el Where fijo del panel, si existe.
- **Etiquetas del catalogo de la fuente** (DisplayName), no nombres internos. Los operadores salen en texto
  (=, distinto de, contiene, >, >=, <, <=, en los ultimos N dias) y true/false como Si/No.
- **UI:** icono (i) junto a la etiqueta del KPI y globo propio `.rpt-tip`, que se abre con hover o foco de
  teclado. `aria-label` lleva la ficha completa como alternativa accesible.
- Sin cambios de catalogo, validador ni base de datos. Los widgets quedan fuera por ahora.

## Consecuencias

- Todo panel queda autodocumentado, sin trabajo del autor.
- Si cambia el spec, la ficha cambia sola.
