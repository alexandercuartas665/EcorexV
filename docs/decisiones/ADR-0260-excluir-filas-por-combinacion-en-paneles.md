# ADR-0260: Excluir filas por combinacion de condiciones en paneles (WhenNot)

**Estado:** Aceptado
**Fecha:** 2026-12-25
**Decisores:** usuario (producto), ECOREX.desarrollo
**Extiende:** ADR-0210 (When y DateField por tile), ADR-0249 (DenWhen), ADR-0251 (IgnoreDateRange), ADR-0254 (ficha)

## Contexto

El tablero oculta las tareas archivadas y la fuente `native:taskitem` las trae todas. En el panel "Pipeline comercial -
monto por estado" (AGRO) las archivadas a mano en Seguimiento no deben contar, pero las archivadas de Cierre si. Where
y When son AND de condiciones, asi que NOT(Etapa = Seguimiento Y Archivada = Si) no se podia expresar.

## Decision

- `WhenNot` (lista de condiciones, vacia por defecto) en `PanelKpi` y en `PanelWidget`.
- Quita del conjunto base del tile las filas que cumplen TODAS sus condiciones. Orden: conjunto base (fecha segun
  ADR-0251 y ADR-0210), menos WhenNot, y despues When.
- En percentOfTotal recorta el conjunto base antes de separar numerador y denominador (con o sin DenWhen).
- Aplica igual a todos los tipos de widget (`PanelDataEngine.WidgetRows`).
- El validador usa las mismas reglas que When. La ficha del KPI agrega "Excluye: ...".

## Alternativas

- Un operador "o" dentro de When: mas general, pero cambia el formato de todas las condiciones.
- Varias exclusiones (lista de listas): no hay un caso que lo pida; se puede agregar despues.

## Consecuencias

- Es configuracion del panel, sin codigo por cliente. Los paneles existentes no cambian (WhenNot vacio).
- Solo admite UNA combinacion por tile. Sin cambio de esquema: el spec es JSON.
- Los widgets no tienen ficha (ADR-0254 cubre solo KPI): la exclusion de una grafica conviene decirla en su titulo.
