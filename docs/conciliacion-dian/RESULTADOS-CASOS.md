# Conciliacion DIAN - Resultados de los casos de uso (corrida 1, 2026-12-08)

Entorno: servidor local propio (puerto 5297, rama `docs/manual-conciliacion-dian` desde origin/main v0.16.459),
BD copia anonimizada `ecorex_concdian`, motores apagados (`ECOREX_DISABLE_WORKERS=true`). Casos en
`CASOS-DE-USO.md`.

## 1. Preparacion de la copia (solo en `ecorex_concdian`, nunca en produccion)

- **Anonimizacion**: proveedores, NIT, razones sociales, personas y correos reemplazados por valores ficticios
  (empresa = "EMPRESA DEMO", correos `@empresa.test`); el mapeo real -> ficticio vive fuera del repo.
- **Datos de demostracion de diciembre 2026**: documento CCD-0007 con 41 facturas ficticias, sus PDF generados
  (almacenamiento local, el blob de produccion desactivado en la copia) y la tabla `COMPRA_REFERENCIAS` del
  Contenedor con una factura duplicada a proposito (caso de "Inconsistencia!").
- **Canales de salida neutralizados**: lineas de WhatsApp en modo emulador, correo y voz deshabilitados, para
  que crear tareas o devolver asignaciones no avise a nadie real.
- **Configuracion de ejemplo**: reglas de IA con personas ficticias, programacion "Diaria" creada y
  deshabilitada, fuente de datos en la columna N. factura SISTEMA.
- **Eventos RADIAN e integracion contable**: solo "Simular". Los dialogos de envio real ("Enviar de verdad
  (irreversible)" y "Enviar N documento(s)") se abrieron y se **cancelaron**.

## 2. Recorridos ejecutados

| Recorrido | Resultado |
|-----------|-----------|
| H1 lunes de cuentas por pagar | Documento del mes -> Importar del bot (41) -> simular -> aplicar: 29 Conciliados |
| H2 factura sin OC | Autorizacion con visor -> tarea T00090 (flujo PROCESO COMPRAS) -> formulario -> cerrar Validacion -> Aprobar Compra -> 5 datos direccionados a la fila (OC, aprobado tarea/por/fecha) -> tarea terminada |
| H3 inconsistencia | "Inconsistencia!" -> lista del Contenedor OC004107 -> Aprobada -> 11 / 30. La simulacion de reaplicar muestra que la regla pisaria la correccion (E3) |
| H4 fila Solo NEWTON | Filtro de presencia -> chip NEWTON sin selector -> el bot trae la factura -> promovida, con selector |
| H5 IA | 2 reglas por proveedor -> propuestas -> 2 tareas creadas solo de las marcadas |
| H6 cierre | Simular eventos: 12 eventos en 4 facturas, nada radicado; integracion: 31 facturas, cancelado |
| H7 configuracion | Robot, variables, buzon, paso Leer token, programaciones, Ingesta NEWTON, Contenedor, reglas, salidas, campos, integracion |
| CU-30 devolucion | Rechazar sin redireccion -> Confirmar -> "Documento devuelto al conciliador"; historial con Asignado y Devuelto |

## 3. Matriz

| CU | Caso | Resultado | Nota |
|----|------|-----------|------|
| 01 | Robot: variables del dron | PASA | El NIT del representante es una variable del dron |
| 02 | Buzon del enlace DIAN + paso Leer token | PASA | Graph API; secreto nunca visible |
| 03 | Corrida diaria y barrido semanal | PASA | Plantillas + asistente; con motores apagados no disparan |
| 04 | Conectar NEWTON | **PARCIAL** | Variables secretas + paso Ingesta NEWTON; sin boton de prueba (E1) |
| 05 | Tablas del ERP al Contenedor | PASA | Modelo, Excel y datos; la regla estandar no lee el Contenedor (E2) |
| 06 | Reglas de busqueda y condicion, orden | PASA | |
| 07 | Salidas de tarea | PASA | Concepto + flujo + formulario + Direccionar compra |
| 08 | Reglas de IA por proveedor | PASA | |
| 09 | Integracion contable (config) | PASA | Opcional (MOD-009) |
| 10 | Importar del bot + Historial | PASA | Progreso en vivo y bitacora por paso |
| 11 | Procesar descargas | PASA | Sin duplicar por CUFE |
| 12 | Ingesta NEWTON y fila fantasma | PASA | La promocion no se anuncia (E6) |
| 13 | Periodo y conteo por estado | PASA | |
| 14 | Filtros Y/O guardados para la empresa | PASA | |
| 15 | Agrupar, columnas, exportar | PASA | |
| 16 | Marcar fila con color y observacion | PASA | |
| 17 | Ver el PDF | PASA | |
| 18 | Simular reglas | PASA | Nada se escribe hasta "Aplicar de verdad" |
| 19 | Aplicar reglas | PASA | |
| 20 | Varias coincidencias | PASA | "Inconsistencia!" |
| 21 | Correccion y aprobacion manual | **PARCIAL** | Sin candado visible; reaplicar pisa el N. sistema manual (E3) |
| 22 | Asignar y crear tarea | PASA | Badge con el numero en la fila |
| 23 | Una tarea por factura / fantasma sin tarea | PASA | Selector bloqueado tras crear; fantasma sin selector |
| 24 | IA propone, la persona confirma | PASA | |
| 25 | Autorizar sin OC con visor | PASA | "Solo mis documentos" activo por defecto |
| 26 | Resolver y Direccionar compra | PASA | Si el flujo sigue en Validacion hay que cerrar ese paso antes de Aprobar |
| 27 | Simular eventos RADIAN | **PARCIAL** | Solo totales y exige marcar filas (E4) |
| 28 | Simular integracion contable | **PARCIAL** | Solo conteos, sin resultado por renglon (E5) |
| 29 | Columnas a medida (Campos) | PASA | Fuente "Lista del Contenedor" en N. sistema |
| 30 | Devolver asignacion e historial | PASA | |

**Total: 26 PASA, 4 PARCIAL, 0 FALLA.**

## 4. Brechas (E#) y decision del usuario (2026-12-08)

Todas pasan al dev principal como pendiente de codigo; el manual las muestra como limite conocido mientras tanto.

| E# | CU | Brecha | Decision |
|----|----|--------|----------|
| E1 | 04 | NEWTON no tiene boton "Probar conexion"; el token vive en una variable secreta del dron y solo se comprueba corriendo el paso | Dev principal |
| E2 | 05 | La regla estandar "Cruce ERP" lee una tabla interna de ejemplo y no el Contenedor; con un ERP real hay que usar una regla de Busqueda | Dev principal |
| E3 | 21 | La aprobacion manual no muestra candado y "Aplicar reglas" pisa el N. sistema escrito a mano con "Inconsistencia!" (solo la regla Auto-aprobar respeta `aprobada_manual`) | Dev principal |
| E4 | 27 | "Simular eventos" da solo totales (sin detalle por factura y evento) y exige marcar filas | Dev principal |
| E5 | 28 | La simulacion de la integracion contable da solo conteos, sin resultado por renglon | Dev principal |
| E6 | 12 | Al reimportar, una fila Solo NEWTON promovida no se anuncia: el mensaje dice "Sin facturas nuevas del bot" | Dev principal |
| E7 | - | No hay indicadores ni tablero de conciliacion (MOD-010) | Dev principal (requiere desarrollo) |

Observaciones de configuracion (no del producto): en la copia, algunas listas del formulario de compras
(area, unidad) estaban vacias; es configuracion del tenant, no codigo.

## 5. Corrida real del robot

Pendiente al cierre de esta corrida: el usuario aprobo correr el dron real contra la DIAN desde la copia
local (colmena apuntada a local y luego devuelta a produccion). Ver la seccion 6 cuando se ejecute.
