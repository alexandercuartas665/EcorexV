# Modulo Mantenimientos - Casos de uso (ADR-0225)

Banco de pruebas del modulo ANTES del manual HTML. Cada caso se corre en la app
(preview `mantenimientos-5293`, BD copia `ecorex_mtto`, tenant BITCODE) y se marca:
**PASA** / **PARCIAL** / **FALLA** (con la brecha y como cerrarla).

Actores: **Admin** (configura), **Coordinador** (recibe y reparte), **Tecnico**
(diagnostica y repara), **Recepcion** (recibe y entrega equipos), **Cliente** (dueno
de equipos de terceros).

Regla de cableado: el flujo y los formularios se CONFIGURAN con las herramientas que
ya existen (editor de flujos / disenador de formularios / MCP). No se programa motor.

---

## A. Alta y ficha del equipo

| CU | Caso | Actor | Equipo | Resultado esperado |
|----|------|-------|--------|--------------------|
| 01 | Crear un tipo de equipo con secciones de biblioteca y una tabla dinamica | Admin | - | El tipo aparece en el asistente con sus secciones y su ilustracion |
| 02 | Registrar un equipo PROPIO con el asistente (tipo, datos, responsable, ubicacion) | Admin | Propio | Queda con codigo EQ-NNNN, estado Operativo, sale en la grilla como "Propio" |
| 03 | Registrar un equipo de CLIENTE (buscar el tercero en el Directorio) | Recepcion | Cliente | Queda ligado al cliente; la grilla lo agrupa por cliente |
| 04 | Editar la ficha tecnica y llenar una tabla dinamica (repuestos / componentes) | Tecnico | Ambos | Valores y filas persisten; las formulas se recalculan |
| 05 | Duplicar un equipo (lote de equipos iguales) | Admin | Propio | Nuevo codigo, copia campos, tablas e ilustracion; historial vacio |
| 06 | Elegir la animacion y el color de un equipo distinto al de su tipo | Admin | Ambos | La hoja de vida y la grilla muestran la animacion elegida; "Usar la del tipo" la restablece |
| 07 | Buscar, filtrar y agrupar (propios vs clientes, por tipo, por estado) y exportar | Coordinador | Ambos | Filtros combinables; el total y los KPIs cuadran con la lista |

## B. Recepcion de equipos (el equipo llega o se recoge)

| CU | Caso | Actor | Equipo | Resultado esperado |
|----|------|-------|--------|--------------------|
| 08 | Recibir en el taller un equipo de cliente YA registrado (lo trae el cliente) | Recepcion | Cliente | Acta de recepcion (fecha/hora, quien entrega, estado fisico, accesorios, fotos); el equipo queda "En taller" y nace la actividad al coordinador |
| 09 | Recibir un equipo de cliente que NO existe todavia | Recepcion | Cliente | Se registra en la misma recepcion y queda "En taller" con su acta |
| 10 | Programar la RECOGIDA de un equipo en la sede del cliente | Coordinador | Cliente | Actividad "Recoger equipo" asignada; al recogerlo se llena el acta y el equipo pasa a "En taller" |

## C. Flujo del coordinador y reparacion

| CU | Caso | Actor | Equipo | Resultado esperado |
|----|------|-------|--------|--------------------|
| 11 | Reportar una falla de un equipo propio desde su hoja de vida | Tecnico | Propio | Correctivo en el historial, equipo En observacion, actividad en el tablero MANTENIMIENTOS en el paso del coordinador |
| 12 | El coordinador asigna el tecnico desde el flujo | Coordinador | Ambos | Paso "Asignar tecnico" con formulario; el tecnico elegido queda encargado del paso siguiente |
| 13 | El tecnico diagnostica y llena el formulario de diagnostico | Tecnico | Ambos | Formulario obligatorio al llegar al paso (hallazgos, requiere repuestos, costo estimado) |
| 14 | Compuerta: equipo de cliente que requiere aprobacion de la cotizacion | Coordinador | Cliente | El flujo decide "Aprobada / Rechazada"; rechazada va a entrega sin reparar |
| 15 | El tecnico repara y llena el informe tecnico (trabajo, repuestos, horas, costo) | Tecnico | Ambos | Formulario de cierre obligatorio para terminar el paso |
| 16 | La reparacion vuelve a la hoja de vida | Sistema | Ambos | Al cerrar la actividad: intervencion con costo/horas/tecnico y el equipo Operativo |

## D. Entrega

| CU | Caso | Actor | Equipo | Resultado esperado |
|----|------|-------|--------|--------------------|
| 17 | Entregar al cliente el equipo reparado | Recepcion | Cliente | Acta de entrega (quien recibe, fecha, observaciones); el equipo sale del taller |
| 18 | Equipo NO reparable: fuera de servicio y devolucion | Coordinador | Cliente | Estado Fuera de servicio, motivo en el historial, acta de devolucion |

## E. Programacion

| CU | Caso | Actor | Equipo | Resultado esperado |
|----|------|-------|--------|--------------------|
| 19 | Preventivo recurrente de un equipo propio (cada N meses) al responsable del equipo | Admin | Propio | La programacion genera la actividad en su fecha con el flujo y el formulario |
| 20 | Preventivo de varios equipos de un cliente (contrato) repartido por el coordinador | Coordinador | Cliente | Una actividad por equipo, sin asignar, en el paso del coordinador |
| 21 | "Lanzar ahora" una programacion y ver la actividad en el tablero y en la hoja de vida | Coordinador | Ambos | La pestana Programaciones muestra la tarea, su columna, estado y encargado |
| 25 | Dejar lista la programacion la primera vez: kit de taller, concepto y aviso de codigos | Admin | Ambos | Concepto elegido y codigos en verde; las programaciones ya crean actividades |
| 26 | Ver el plan del mes en el planeador (programado, vencido, en curso, cerrado) y la agenda | Coordinador | Ambos | Una vista con todas las fechas; clic abre la hoja de vida |
| 27 | Pausar, reactivar, editar (cambio de tecnico) y eliminar una programacion | Coordinador | Ambos | La programacion cambia; lo ya creado sigue en el tablero |
| 28 | Atender un preventivo vencido o con error (falta el concepto) | Coordinador / Admin | Ambos | Se ve el motivo, se corrige y "Lanzar ahora" crea la actividad con su fecha |

## F. Ciclo de vida y consulta

| CU | Caso | Actor | Equipo | Resultado esperado |
|----|------|-------|--------|--------------------|
| 22 | Dar de baja un equipo (soft-delete) | Admin | Ambos | Desaparece de la grilla; sus tareas e historial se conservan |
| 23 | Abrir la hoja de vida desde la tarea del tablero y desde el QR | Tecnico | Ambos | El enlace /mantenimientos?equipo=... abre la ficha correcta |
| 24 | Consultar y registrar desde el celular | Tecnico | Ambos | Hoja de vida y modales usables a 375 px |

---

## Matriz de resultados

Se llena al correr los casos (ver `RESULTADOS-CASOS.md`).
