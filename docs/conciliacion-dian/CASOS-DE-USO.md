# Conciliacion DIAN - Casos de uso (PROC-CONCDIAN-001)

Banco de pruebas del producto ECOREX Conciliacion DIAN ANTES del manual HTML. Cada caso se corre en la
app (servidor local propio en el puerto 5297, BD copia anonimizada `ecorex_concdian`, workers apagados) y se
marca **PASA** / **PARCIAL** / **FALLA** (con la brecha y como cerrarla). Resultados en `RESULTADOS-CASOS.md`.

Lista validada contra origin/main v0.16.459 (la ficha comercial se escribio sobre v0.16.358). Frente a la
ficha del documentador se reescribieron 6 casos para que digan lo que hay hoy (01, 04, 05, 10, 21, 27) y se
agregaron 2 (29 y 30). Indicadores de conciliacion (MOD-010) no existen: nota "requiere desarrollo", sin caso.

Paginas del producto: `/extraccion-datos` (robot y programaciones), `/extraccion-buzones` (buzon del enlace de
acceso), `/conciliacion-dian` (parrilla del periodo), `/autorizacion-compras-dian` (facturas sin OC) y
`/contenedor-datos` (tablas del ERP).

Actores: **Administrador** (configura), **Robot** (sistema: descarga y procesa), **Cuentas por pagar**
(trabaja la parrilla del mes), **Compras** (autoriza facturas sin OC y direcciona la compra), **Gerencia**
(consulta). Perfil para el filtro del manual y las etiquetas del simulador: **Configuracion** / **Operacion**.

Reglas de la corrida: datos ficticios (ninguna captura con datos reales de la empresa ni de sus proveedores,
ni tokens o claves visibles); eventos RADIAN e integracion contable SOLO en simulacion (nunca "Enviar a
Newton" ni "Enviar de verdad"); nada en produccion.

---

## A. Configuracion (una vez por empresa)

| CU | Caso | Actor | Resultado esperado |
|----|------|-------|--------------------|
| 01 | Configurar el robot de descarga: variables del dron (NIT de la empresa, NIT del representante legal como variable, carpeta de descarga del agente, ventana de dias) | Administrador | El flujo del robot queda listo para correr |
| 02 | Configurar el buzon donde llega el enlace de acceso de la DIAN y ligarlo al paso "Leer token DIAN" | Administrador | El paso tiene buzon valido y "Probar lectura" |
| 03 | Programar la corrida diaria y el barrido semanal (asistente de tarea programada) | Administrador | Programaciones visibles con su proxima ejecucion |
| 04 | Conectar el proveedor tecnologico (NEWTON): URL y token como variables secretas del dron + paso "Ingesta NEWTON" con sus opciones | Administrador | Token guardado sin mostrarse; paso configurado. No hay boton para probar la conexion (E1) |
| 05 | Cargar las tablas del ERP al Contenedor de datos (modelo, importar Excel, datos) | Administrador | Tabla disponible para las reglas de busqueda. La regla estandar "Cruce ERP" no lee el Contenedor (E2) |
| 06 | Definir y ordenar las reglas de cruce (busqueda y condicion) | Administrador | Las 3 reglas estandar y las propias quedan en orden |
| 07 | Definir las salidas de tarea (concepto + flujo + formulario + acciones) | Administrador | Cada salida crea su tipo de tarea |
| 08 | Definir reglas de IA por proveedor (instruccion + usuario + salida) | Administrador | Reglas listas para "Analizar con IA" |
| 09 | Configurar la integracion contable (parametros de la API, documentos a enviar, probar conexion) | Administrador | Integracion lista para simular (opcional, MOD-009) |

## B. Descarga y lectura

| CU | Caso | Actor | Resultado esperado |
|----|------|-------|--------------------|
| 10 | "Importar del bot" en la parrilla con progreso en vivo + Historial de corridas del robot | Cuentas por pagar | Resumen de lo importado; bitacora por paso con estado ok / aviso / error |
| 11 | Procesar descargas: leer XML, archivar PDF/XML por CUFE e importar al periodo | Robot | Facturas nuevas en el documento del mes, sin duplicar |
| 12 | Ingesta NEWTON: marca de plataforma, eventos reflejados y filas "Solo NEWTON" (fantasma) que luego se promueven | Robot | Chip NEWTON en las fantasma; al llegar de la DIAN la fila se promueve |

## C. Parrilla del periodo

| CU | Caso | Actor | Resultado esperado |
|----|------|-------|--------------------|
| 13 | Abrir el periodo y leer el conteo por estado | Cuentas por pagar | Por conciliar / Conciliados cuadran con la lista |
| 14 | Filtrar (rapido y constructor Y/O) y guardar el filtro para la empresa | Cuentas por pagar | Filtro guardado disponible para todos |
| 15 | Ordenar, agrupar, subtotales, mover u ocultar columnas y exportar | Gerencia | Vista personal recordada; export con la vista |
| 16 | Marcar una fila con color y observacion | Cuentas por pagar | Color en toda la fila; observacion en el tooltip |
| 17 | Ver el PDF de la factura (clip de documentos) | Cuentas por pagar | Visor con el documento |

## D. Cruce contra el ERP

| CU | Caso | Actor | Resultado esperado |
|----|------|-------|--------------------|
| 18 | Simular las reglas (cuantas encuentra, aprueba y cambia; antes / despues) | Cuentas por pagar | Nada se escribe hasta aplicar |
| 19 | Aplicar las reglas | Cuentas por pagar | N. sistema escrito; las que cuadran quedan Conciliado |
| 20 | Varias coincidencias en el ERP | Cuentas por pagar | N. sistema = "Inconsistencia!" |
| 21 | Correccion y aprobacion manual (lista del Contenedor + Aprobada) | Cuentas por pagar | La fila queda Conciliado. Sin candado visible; reaplicar reglas pisa el N. sistema manual (E3) |

## E. Tareas y autorizacion

| CU | Caso | Actor | Resultado esperado |
|----|------|-------|--------------------|
| 22 | Asignar usuario y crear la tarea por salida | Cuentas por pagar | Tarea con flujo, formulario prellenado y PDF; badge con el numero en la fila |
| 23 | Una sola tarea por factura y fila fantasma sin tarea | Cuentas por pagar | No se duplica; la fantasma no genera tarea |
| 24 | La IA propone salida y usuario; la persona confirma las marcadas | Cuentas por pagar | Solo se crean las confirmadas |
| 25 | Autorizar facturas sin OC valida (pantalla de autorizacion con visor) | Compras | La factura pasa a tarea de autorizacion |
| 26 | Resolver la tarea y "Direccionar compra" | Compras | OC / N. sistema / aprobado vuelven a la fila |

## F. Cierre del periodo

| CU | Caso | Actor | Resultado esperado |
|----|------|-------|--------------------|
| 27 | Simular eventos RADIAN de las filas marcadas | Cuentas por pagar | Totales de eventos y facturas, sin enviar. Sin detalle por factura (E4) |
| 28 | Simular la integracion contable (sin enviar) | Cuentas por pagar | Conteo de lo que se enviaria. Sin resultado por renglon (E5) |

## G. Agregados al validar contra main

| CU | Caso | Actor | Resultado esperado |
|----|------|-------|--------------------|
| 29 | Columnas a medida (Campos): campos del sistema con fuente de datos y campos propios | Administrador | Columnas nuevas en la parrilla; N. sistema editable con lista del Contenedor |
| 30 | Devolver una asignacion al conciliador e historial de asignaciones | Compras | La factura vuelve a la parrilla sin asignar; el historial muestra Asignado y Devuelto |

## Nota: indicadores (MOD-010)

No hay indicadores ni tablero de conciliacion en main. Va en el manual como "requiere desarrollo" (E7).

---

## Historias del simulador

| Historia | Caso | Perfil |
|---|---|---|
| H1 | El lunes de cuentas por pagar: llegan las facturas, se simulan y aplican las reglas, casi todo queda Conciliado | Operacion |
| H2 | Factura sin orden de compra: pasa a Compras, que la autoriza y direcciona la compra; el dato vuelve a la fila | Operacion |
| H3 | Inconsistencia en el ERP: dos coincidencias, correccion manual y aprobacion | Operacion |
| H4 | Factura que esta en NEWTON y la DIAN aun no entrega: fila fantasma que luego se promueve | Operacion |
| H5 | La IA propone a quien enviar las facturas de varios proveedores y el analista confirma | Operacion |
| H6 | Cierre del mes: simulacion de eventos RADIAN e integracion contable | Operacion |
| H7 | Empresa nueva: el administrador configura robot, buzon, programaciones, tablas, reglas y salidas | Configuracion |
