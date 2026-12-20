# ADR-0249: Denominador propio por KPI (DenWhen) en percentOfTotal

**Estado:** Aceptado
**Fecha:** 2026-12-18
**Decisores:** usuario (producto), ECOREX.desarrollo
**Extiende:** ADR-0089 (percentOfTotal) y ADR-0210 (DateField por tile)

## Contexto

En "Pipeline comercial - monto por estado" (AGRO) el cliente pidio dos tarjetas: "% ganadas (cantidad)" y
"% ganadas (pesos)", ambas SOBRE LOS CIERRES (Etapa=Cierre, incluidos los cierres viejos "Cerrado").
`percentOfTotal` (ADR-0089) ya calcula numerador/denominador*100, pero el denominador estaba fijo al conjunto
filtrado completo del panel: con When=[Etapa=Cierre, CloseReason=GANADO] daba ganadas / todas las cotizaciones
(conversion global), no ganadas / cierres.

## Decision

`PanelKpi.DenWhen` (lista de condiciones, AND), solo para `percentOfTotal`:

- Numerador = filas del conjunto base del KPI que cumplen `When` (igual que antes).
- Denominador = filas del MISMO conjunto base que cumplen `DenWhen`. Vacio = el conjunto base completo
  (comportamiento previo, sin cambio para paneles existentes).
- El conjunto base es el del KPI segun ADR-0210: con `DateField`, ambos lados salen del rango reevaluado contra
  ese campo; asi "% ganadas" con DateField=ColumnEnteredAt es ganadas/cierres DENTRO del rango de cierre.
- El calculo vive en `PanelDataEngine.KpiValue` (puro, probado); el renderer solo le pasa el conjunto base.
- El validador exige que los campos y operadores de `DenWhen` existan y rechaza `DenWhen` en un KPI que no sea
  percentOfTotal (evita una tarjeta que parece filtrada y no lo esta).

## Opciones consideradas

- **Denominador = otro KPI por etiqueta**: mas flexible, pero acopla tarjetas entre si y complica el validador.
- **DenWhen (elegida)**: mismo lenguaje que `When`, sin dependencias entre tarjetas, compatible con DateField.

## Consecuencias

- Los porcentajes "sobre una etapa" se configuran como dato, sin codigo.
- Paneles existentes no cambian (DenWhen vacio).
- Sin cambio de esquema: el spec es JSON.
