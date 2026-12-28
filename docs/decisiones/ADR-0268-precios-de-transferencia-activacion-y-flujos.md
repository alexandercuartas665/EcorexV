# ADR-0268: Precios de Transferencia, activacion del encargo, flujos y avisos con fecha

**Estado:** Propuesto (en rama; pendiente de revision, integracion y deploy con OK del usuario)
**Fecha:** 2026-12-27
**Relacionado:** ADR-0266 (encargos), ADR-0225 (instalador y programaciones de mantenimientos), ADR-0267 (guarda de avance)

## Contexto

Un encargo se trabaja con los flujos, tareas y tableros que ECOREX ya tiene. Falta activarlo, crear la tarea de cada
obligacion el dia que toca y avisar los vencimientos sin repetir ni perder nada.

## Decision

1. **El modulo configura, no duplica.** Un instalador crea en la empresa, todo o nada, un tablero, cuatro cargos, un flujo
   publicado y un concepto por obligacion, y el concepto de RUT e IFE. Son filas normales: se editan en sus pantallas. PT
   solo recuerda cuales son (`pt_conceptos`, `pt_cargos`). Los cargos siguen a los roles del modulo.
2. **Ninguna columna del tablero es de cierre.** Arrastrar una tarjeta a una columna de cierre cancela el flujo. La tarea
   termina cuando termina su flujo; la tarjeta la mueve cada paso.
3. **Las compuertas C-ARR, C-AM y C-EMI las decide una persona.** "Devuelto" abre un ciclo nuevo en el paso indicado.
4. **Una programacion crea a lo sumo una tarea.** Se reserva con una actualizacion condicional, se crea la tarea por el alta
   normal y se enlaza. Si el proceso se corta entre crear y enlazar, el siguiente encuentra la tarea por concepto y titulo y
   enlaza esa. Una reserva abandonada vence a los diez minutos.
5. **Lo atrasado se dice.** Si el proceso no corrio el dia debido, la tarea sale marcada como tardia con su fecha. Si el
   encargo ya paso la recoleccion, no sale sola: queda "Por revisar" y el gerente la omite con motivo o la dispara.
6. **Los avisos tienen llave unica** (encargo, tipo, fecha de referencia, dias). Si cambia el vencimiento, vuelven a salir.
7. **Las tareas abiertas siguen el vencimiento** de su obligacion cuando cambian cifras o se aprueban parametros.
8. **Fecha limite de insumos**: plazo del ano en dias habiles, sin pasar de 40 dias antes del vencimiento (reserva de
   elaboracion que usa la maqueta). Cambiarla exige motivo y queda en `pt_encargo_limites`.
9. **El vencimiento es hora legal de Colombia**, no la zona de la empresa: lo fija la norma colombiana.
10. **El proceso corre cada quince minutos** en SuperAdmin, por empresa, y se apaga con `ECOREX_DISABLE_WORKERS`.

## Provisional

- Los pasos del cliente los cierra el gerente hasta que exista el portal.
- El aviso al cliente se anota en la bitacora y no se envia por correo.
- El estado del encargo llega solo hasta "En recoleccion"; los demas dependen de las compuertas (entrega 4), igual que
  impedir que se arrastre la tarjeta.
- La copia de la biblioteca de normas al activar (RN-PT-04) llega con la biblioteca.
- Los 40 dias de elaboracion son una constante de la maqueta, por validar con la firma.

## Consecuencias

- Cuatro tablas nuevas y columnas anulables en `pt_encargos` y `pt_encargo_programaciones` (migracion dual
  `AddPtActivacion`), solo aditiva.
- El dia habil inicial admite hasta 12 (antes 9): el caso NV-E02 usa 12.
