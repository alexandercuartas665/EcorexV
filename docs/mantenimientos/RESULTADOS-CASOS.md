# Modulo Mantenimientos - Resultados de los casos de uso (corrida 1, 2026-12-07)

Entorno: app `mantenimientos-5293`, BD copia `ecorex_mtto`, tenant BITCODE, usuario
acuartas (coordinador y tecnico a la vez para no notificar a nadie desde la copia).
Casos en `CASOS-DE-USO.md`.

## 1. Cableado hecho (solo configuracion, sin codigo)

Con el MCP de tableros de la propia app (token personal temporal, revocado al final):

- **5 formularios** activos: `MTTO-ASIG` (asignacion del coordinador: tecnico, prioridad,
  fecha, "hay que recoger el equipo", instrucciones), `MTTO-DIAG` (hallazgos, causa,
  reparable / no reparable, tabla de repuestos con subtotal calculado, mano de obra,
  fotos), `MTTO-INF` (trabajo, horas, costo, estado final, pruebas OK, fotos, firma),
  `MTTO-REC` (acta de recepcion) y `MTTO-ENT` (acta de entrega).
- **FLW-MTTO v2** publicado (el concepto CAT-MT-01 paso solo a la v2):
  Inicio -> **Asignar tecnico** (cargo del coordinador, MTTO-ASIG obligatorio, MTTO-REC
  opcional) -> **Diagnosticar** (encargado = campo `mt_tecnico`, MTTO-DIAG obligatorio) ->
  **Se repara?** (compuerta con decision del coordinador) -> [Reparar] **Reparar**
  (encargado = `mt_tecnico`, MTTO-INF obligatorio) -> **Entregar y cerrar** (coordinador,
  MTTO-ENT obligatorio) -> Fin. [No reparable] salta directo a Entregar y cerrar.
- **Columnas por paso** en el tablero MANTENIMIENTOS: Asignar = Por programar;
  Diagnosticar / Reparar / Entregar = En ejecucion; Fin = Terminado.
- Coordinador de prueba = cargo DIRECTOR de DESARROLLO (solo acuartas). En produccion
  hay que crear el cargo "COORDINADOR DE MANTENIMIENTO" y ponerlo en los 3 nodos.

Todo esto vive SOLO en `ecorex_mtto`; para produccion se exporta el flujo (paquete de
flujo) y los formularios (export_form) o se re-cablea con el mismo guion.

## 2. Recorridos ejecutados

| Recorrido | Equipo | Resultado |
|-----------|--------|-----------|
| R1 falla de cliente, ruta Reparar | EQ-0007 Torno CNC 1 (Metalmecanica Andina) | T00049: los 5 pasos y los 4 formularios llegaron en orden y el flujo termino. Fallos: el tecnico no quedo asignado en Diagnosticar (E1), la tarjeta no se movio de columna (aun no estaba cableado) y nada volvio a la hoja de vida (G2) |
| R2 falla propia, ruta No reparable | EQ-0004 Ascensor | T00050: la asignacion por campo funciono (se espero el autoguardado), la tarjeta paso Por programar -> En ejecucion -> **Terminado**; No reparable salto Reparar. El equipo siguio "En observacion" pese al acta "Dado de baja" (G2) |
| R3 programacion "Lanzar ahora" | EQ-0001 Motor bomba | T00051 creada con flujo v2 en "Asignar tecnico" del coordinador; la proxima fecha avanzo al 13 feb 2027 |

## 3. Matriz

| CU | Caso | Resultado | Nota |
|----|------|-----------|------|
| 01 | Tipo de equipo con secciones y tabla | PASA | Verificado en las olas 1 y 2 (tests de integracion + navegador) |
| 02 | Equipo propio con asistente | PASA | Ola 1 |
| 03 | Equipo de cliente | PASA | Ola 1; la grilla agrupa por cliente |
| 04 | Ficha tecnica y tablas dinamicas | PASA | Ola 1 |
| 05 | Duplicar | PASA | Copia tambien la animacion |
| 06 | Animacion por equipo | PASA | 25 ilustraciones |
| 07 | Filtros, agrupar, exportar | PASA | Motor de tabla + Exportar Excel |
| 08 | Recibir en el taller equipo de cliente existente | **FALLA** | Solo existe el formulario MTTO-REC (se agrega a mano en la tarea). El modulo no sabe que el equipo esta en el taller: sin estado/ubicacion, sin boton "Recibir", sin lista de equipos en taller (G3) |
| 09 | Recibir equipo que no existe | **FALLA** | Hay que ir antes al asistente; no hay recepcion con alta en un paso (G3) |
| 10 | Programar recogida en sede del cliente | **FALLA** | El toggle "hay que recoger" de MTTO-ASIG no dispara nada (G3) |
| 11 | Reportar falla propia | PASA | Correctivo en el historial, equipo En observacion, actividad en Asignar tecnico |
| 12 | Coordinador asigna tecnico | **PARCIAL** | Cableado correcto; falla el motor si no hubo autoguardado despues de elegir el tecnico (E1) |
| 13 | Diagnostico con formulario | PASA | Obligatorio al llegar; subtotal de repuestos calculado |
| 14 | Compuerta / aprobacion | **PARCIAL** | La ruta funciona en ambas ramas, pero se decide dos veces (E2). Falta la aprobacion del CLIENTE para equipos de terceros (se puede cablear: nodo + pagina de decision /d/{token}) |
| 15 | Informe tecnico | PASA | Obligatorio para cerrar Reparar |
| 16 | La reparacion vuelve a la hoja de vida | **FALLA** | Intervencion sin horas/costo/tecnico; estado del equipo no cambia (G2) |
| 17 | Entrega al cliente | **PARCIAL** | Acta MTTO-ENT ok; el modulo no registra la salida del taller (G3) |
| 18 | No reparable / baja | **PARCIAL** | La ruta salta Reparar; el estado no pasa a Fuera de servicio (G2) |
| 19 | Preventivo recurrente propio | PASA | Ola 2 |
| 20 | Preventivo de varios equipos de un cliente | PASA | El modal programa varios equipos a la vez |
| 21 | Lanzar ahora | PASA | T00051 en el flujo v2 |
| 22 | Baja (soft-delete) | PASA | Ola 1 |
| 23 | Hoja de vida desde la tarea / QR | **PARCIAL** | QR ok; en la tarea el enlace es texto plano y la lista de actividades de la hoja de vida dice "Sin asignar" aunque el paso lo tiene alguien (G4) |
| 24 | Celular | PASA | Arreglo responsive (988f7b03) |

**Total: 14 PASA, 6 PARCIAL, 4 FALLA.**

## 4. Brechas y como cerrarlas

### Del modulo (codigo nuestro, ADR-0225)

- **G1 - La tarea no lleva al cliente como solicitante** (pequena). El modulo liga el
  tercero (`TerceroId`) pero no llena `RequesterName/Email/Phone/Document`, que es lo que
  leen `{tareas.cliente}` / `{tareas.contacto}` y el Resumen de la tarea ("Contacto -").
  Arreglo: pasar los datos del tercero al crear la actividad.
- **G2 - Retorno a la hoja de vida al cerrar** (mediana). Al terminar el flujo, leer las
  respuestas de la tarea por codigo de campo (`mt_trabajo`, `mt_horas`, `mt_costo`,
  `mt_estado_final`, `mt_ent_resultado`, encargado de Reparar) y completar la intervencion
  ligada (o crearla para preventivos) y cambiar el estado del equipo. Mapeo configurable en
  Configuracion > Programacion, con estos codigos por defecto.
- **G3 - Recepcion, recogida y entrega de equipos** (grande, requiere tu visto bueno de
  diseno). Propuesta:
  - nuevo dato "Ubicacion de custodia" (En sitio / Por recoger / En taller / Listo para
    entregar) con bitacora de movimientos (quien, cuando, acta);
  - boton **Recibir equipo** en la cabecera del modulo y en la hoja de vida (busca el equipo
    o lo da de alta en el mismo paso), que guarda el acta de recepcion, deja el equipo "En
    taller" y crea la actividad al coordinador;
  - **Entregar** cuando esta en taller (acta de entrega, vuelve a "En sitio");
  - **Programar recogida** (actividad "Recoger equipo"; al recogerlo pasa a "En taller");
  - KPI y filtro "En taller".
- **G4 - Trazabilidad visible** (pequena). En la hoja de vida mostrar el paso actual del
  flujo y quien lo tiene; enlace clicable a la tarea y desde la tarea a la hoja de vida.

### Del nucleo (fuera del modulo; afectan a otros flujos)

- **E1 - Encargado "desde campo de formulario" lee la BD antes de guardar el envio**
  (IMPORTANTE). En `FormResponseService` el motor completa el paso antes de
  `SaveChanges`, y `ResolveAssigneeFromFormAsync` consulta sin seguimiento: si el
  autoguardado no corrio despues de elegir el usuario (elegir de una lista no lo dispara),
  el paso queda sin encargado. Es latente tambien en Compras DIAN ("Aprobador del gasto").
  Arreglo: guardar la respuesta antes de completar el paso dentro de la misma transaccion.
- **E2 - Doble decision en compuertas con decision humana**: el formulario del paso previo
  pide "Decision" y el motor la ignora. Opciones: no pedirla cuando la compuerta es
  atendida, o (cableado) volver la compuerta automatica para que decida el tecnico.
- **E3** `{ahora}` no prellena campos Fecha y hora (`{hoy}` si funciona en Fecha).
- **E4** La bitacora dice "Usuario eligio la ruta" sin el nombre de quien decidio.
- **E5** MCP: `apply_form_spec` exige opciones fijas a una lista con origen Usuarios del
  sistema; la ayuda dice "ancho relativo" para columnas de grilla pero son pixeles.
- **E6** La ventana de la tarea no se refresca si el paso avanza por otro canal (MCP).

## 5. Siguiente paso propuesto

1. G1 + G2 + G4 en el modulo (no cambian el diseno).
2. E1 en el nucleo (con prueba de integracion) por ser un error real que tambien toca
   Compras DIAN en produccion.
3. Disenar G3 contigo (maqueta) antes de codear.
4. Repetir la corrida completa; cuando no queden FALLA, pasar al manual HTML.

## 6. Corrida 2 (2026-12-07, tras G1 + G2 + G4 + E1)

Mismo entorno (5293, `ecorex_mtto`). Codigo en la rama, sin deploy.

| Arreglo | Que se hizo | Verificado en la app |
|---------|-------------|----------------------|
| **E1** (nucleo) | `FormResponseService` guarda el envio (y marca los vinculos Completed) ANTES de que el motor complete el paso, en la misma transaccion | T00051: se eligio el tecnico de la lista y se envio sin autoguardado (borrador sin `mt_tecnico`); "Diagnosticar" quedo con el tecnico. Prueba de integracion nueva que falla sin el arreglo y pasa con el |
| **G1** | La actividad lleva el cliente del equipo como solicitante (nombre, correo, telefono, NIT) | T00052 (falla de EQ-0007): solicitante Metalmecanica Andina SAS con sus datos |
| **G2** | `SincronizarCierresAsync`: al quedar la tarea Hecha/Cerrada, completa (o crea, en preventivos) la intervencion con `mt_trabajo`, `mt_horas`, `mt_costo`, `mt_tecnico` y deja el equipo segun `mt_estado_final` / `mt_ent_resultado` ("baja" -> Fuera de servicio). Una sola vez por actividad (`mtto_actividades.cerrada_en`, migracion dual `AddMttoActividadCerradaEn`). Corre en el worker de programaciones y al abrir el modulo o la hoja de vida | Al abrir el modulo se pasaron T00049 (EQ-0007: 5 h, $1.210.000, tecnico, "Trabajo realizado: ...", Operativo) y T00050 (EQ-0004: Fuera de servicio) |
| **G4** | Pestana Programacion: columna "Paso actual" con su encargado, "Asignado" cae al encargado del paso, marca "en la hoja de vida" cuando el cierre ya paso | EQ-0001: T00051 "Asignar tecnico - ALEXANDER CUARTAS" |
| Enlace a la tarea | `/actividades?task=` tumbaba la pagina ("a second operation was started on this context"): el detalle se abria mientras el indice de tableros aun cargaba con el DbContext del circuito. El indice avisa `OnReady` y solo entonces se abre el detalle | El enlace de la hoja de vida abre T00051 |

### Matriz actualizada

| CU | Antes | Ahora | Nota |
|----|-------|-------|------|
| 12 | PARCIAL | **PASA** | E1 |
| 16 | FALLA | **PASA** | G2 |
| 18 | PARCIAL | **PASA** | G2 (Fuera de servicio + motivo en el historial); la salida del taller va con G3 |
| 23 | PARCIAL | **PASA** | G4 + enlace arreglado; desde la tarea la hoja de vida es la URL de la descripcion |
| 08, 09, 10 | FALLA | FALLA | G3 (recepcion / recogida), pendiente de diseno |
| 14, 17 | PARCIAL | PARCIAL | E2 (doble decision) y G3 (salida del taller) |

**Total corrida 2: 19 PASA, 2 PARCIAL, 3 FALLA** (la corrida 1 eran 15 / 5 / 4; el
resumen de la seccion 3 contaba mal: 14 / 6 / 4).

Lo que queda para no tener FALLA: **G3** (recepcion, recogida y entrega con ubicacion de
custodia), que necesita el visto bueno de diseno. Despues, el manual HTML.

## 7. Corrida 3 (2026-12-07, tras G3: custodia, recepcion, recogida y entrega)

Decisiones de diseno de G3 tomadas con el usuario (ADR-0225, seccion Custodia): acta = formulario
`MTTO-REC` por codigo; recibir SIEMPRE crea la actividad al coordinador; la recogida es una tarea
APARTE "Recoger equipo" con su propio concepto y flujo; aplica a equipos propios y de clientes;
comprobante = impresion del acta con firma (PDF desde el navegador).

### Cableado nuevo en `ecorex_mtto` (solo configuracion)

- Concepto **MANTENIMIENTO / Recoger equipo** (CAT-MT-02) con el flujo **FLW-RECOG** "RECOGIDA DE
  EQUIPOS": Inicio -> **Recoger equipo** (cargo del coordinador, `MTTO-REC` obligatorio, creado al
  llegar; columna Por programar) -> Fin (Terminado). Elegido en Configuracion > Programacion >
  Concepto de recogida. Creado por SQL sobre la copia (el MCP no crea conceptos).
- Leccion de cableado: el flujo origen clonado tenia Inicio -> Fin en PARALELO a la tarea; la tarjeta
  salto a Terminado al nacer. Se corrigio a lineal (aristas + BPMN). Para produccion, crear el flujo
  con el disenador / MCP, no clonar.

### Recorridos

| CU | Recorrido | Resultado |
|----|-----------|-----------|
| 08 | "Recibir equipo" en la cabecera -> EQ-0008 Cortadora laser (Metalmecanica Andina) -> motivo -> acta MTTO-REC embebida con firma | **PASA**. T00053 en Por programar con el cliente como solicitante; custodia En taller; movimiento con quien entrega, "Estado: Con golpes, Accesorios: ..." y Comprobante (impresion con la firma) |
| 09 | "Recibir equipo" -> "Es un equipo nuevo" -> asistente (Clinica Santa Ines, Aires acondicionados) -> recepcion -> "Llenar el acta despues" -> pestana Custodia -> "Llenar acta" | **PASA**. EQ-0015 creado y recibido en un solo recorrido (T00056); el acta diferida quedo anclada al movimiento con su comprobante |
| 10 | Hoja de vida de EQ-0010 Caldera (Hotel Mirador) -> "Programar recogida" -> T00054 "Recoger equipo" (paso del coordinador) -> en la tarea se diligencia MTTO-REC con firma -> flujo completado | **PASA**. Por recoger -> (al abrir la hoja de vida) "Recogido en sitio": En taller, con quien entrego y comprobante, registrado por "Flujo de la tarea"; nacio la reparacion T00055 en el concepto de mantenimientos |
| 17 | Hoja de vida de EQ-0008 -> "Entregar" -> acta MTTO-ENT con firma | **PASA**. En taller -> En sitio, quien recibe, observaciones y comprobante |

Ajustes de codigo salidos del recorrido: el movimiento decia "Registro: Sistema" (el contexto trae el
id de plataforma y se buscaba por id de tenant) -> se resuelve por ambos; las opciones de lista del
acta se guardaban como id (`con_golpes`) -> la observacion muestra la etiqueta ("Con golpes").

Cubierto por prueba de integracion (no en la app): recogida cerrada SIN acta -> "Recogida
cancelada" y vuelve a En sitio; reparacion cerrada sin acta de entrega -> Listo para entregar;
aislamiento entre tenants.

### Matriz final

| CU | Corrida 2 | Corrida 3 |
|----|-----------|-----------|
| 08 | FALLA | **PASA** |
| 09 | FALLA | **PASA** |
| 10 | FALLA | **PASA** |
| 17 | PARCIAL | **PASA** |
| 14 | PARCIAL | PARCIAL (E2, nucleo: doble decision en compuertas; la aprobacion del cliente se cablea) |

**Total corrida 3: 23 PASA, 1 PARCIAL, 0 FALLA.** Sin FALLA: se puede pasar al manual HTML.

Menores vistos (nucleo, no bloquean): **E7** la impresion del acta muestra la fecha y hora en ISO
(`2026-12-07T09:40:00`); el toggle "hay que recoger" de MTTO-ASIG queda informativo (la recogida se
programa con el boton).

Manual HTML (2026-12-07): `docs/mantenimientos/manual/index.html`, con los 24 casos sobre pantallas reales de esta corrida.

## 8. Corrida 4 (2026-12-07): 8 historias de usuario de punta a punta para el simulador

Las historias de `manual/simulador.html` se corrieron completas en la app (preview 5293, BD copia
`ecorex_mtto`, datos demo) y de esa corrida salen sus 93 capturas.

| Historia | Recorrido | Resultado |
|----------|-----------|-----------|
| H1 | Equipo de cliente muy danado, diagnostico con repuestos, compuerta "Reparar", informe y entrega con acta | PASA |
| H2 | Equipo propio "No reparable": compuerta, acta "Dado de baja", Fuera de servicio y borrado logico | PASA tras E9 |
| H3 | Recogida en la sede del cliente: tarea aparte, acta firmada en sitio, En taller y actividad de reparacion | PASA |
| H4 | Equipo nuevo sin registrar: alta en la misma recepcion, acta despues desde Custodia, comprobante | PASA |
| H5 | Preventivo recurrente cada 3 meses de un equipo propio: lanzar ahora, informe, historial | PASA |
| H6 | Contrato de 2 equipos de un cliente desde la grilla: una programacion por equipo, una actividad por equipo | PASA |
| H7 | Celular 375 px: QR -> hoja de vida -> reportar falla -> historial y tarjeta en el tablero | PASA |
| H8 | Tipo nuevo (color, icono, marcas, seccion con campos, bloque de biblioteca) y su primer equipo | PASA |

Hallazgos:

- **E9 - Compuerta con dos salidas sin condicion siempre tomaba la primera** (CORREGIDO, nucleo).
  En FLW-MTTO "Se repara?" tiene las salidas "Reparar" y "No reparable" sin condicion; al elegir
  "No reparable" el motor iba a "Reparar". `WorkflowConditionEvaluator.SelectGatewayEdge`: primero
  la condicion que se cumple; si ninguna, entre las salidas sin condicion la que se llama como la
  decision elegida (nombre de la salida o, si no tiene, del nodo destino); si no, la primera, como
  antes. Pruebas unitarias nuevas (`SelectGatewayEdge_*`). Afecta a cualquier flujo con compuertas
  de salidas nombradas sin condicion.
- **E8 - Envio de formulario y conexion "idle in transaction"** (en observacion): en una corrida
  anterior un envio dejo una conexion abierta en transaccion y el siguiente quedo esperando. En esta
  corrida se reviso `pg_stat_activity` antes de cada envio y no se repitio.
- **E10 - La ventana de la tarea no se refresca tras enviar un formulario o decidir la compuerta**
  (menor, nucleo; pariente de E6): el paso avanza en la BD pero la tarjeta "Flujo" sigue mostrando el
  paso anterior hasta recargar. Pudo influir que el panel del navegador estaba oculto; verificar con
  la ventana visible antes de abrir una correccion.
- **Configuracion de tipos**: cada cambio se guarda solo y, si se hacen dos cambios muy seguidos, el
  segundo se descarta mientras el primero guarda (candado "ocupado"); con ritmo humano no se nota.

## 9. Corrida 5 (2026-12-14): programaciones para un usuario novato y sus novedades

Se corrieron en la app (preview 5293, BD copia `ecorex_mtto`; tenant BITCODE y un tenant sin configurar para el
caso "desde cero") los casos nuevos de programacion y de ahi salen las capturas p01-p26 del manual y las historias
H9, H10 y H11 del simulador. El nombre real del boton es "Lanzar ahora" (antes el manual decia "Generar ahora").

| CU | Caso | Resultado | Evidencia |
|----|------|-----------|-----------|
| 19 | Preventivo recurrente al responsable del equipo (empresa nueva) | PASA (tras E15) | Tenant sin nada: kit, equipo EQ-0001, cada 3 meses; T00090 nace para el coordinador con el tecnico sugerido y, al cerrar Asignar tecnico, Diagnosticar queda a nombre del tecnico |
| 21 | Lanzar ahora | PASA | T00067 creada al lanzar una programacion vencida |
| 25 | Primera configuracion: kit, concepto, codigos | PASA | Kit instalado en un clic; aviso de codigos amarillo al quitar `mt_horas` y verde al devolverlo |
| 26 | Planeador del mes y agenda | PASA | Programado / vencido / en curso / cerrado; la pausa saca la fecha del planeador |
| 27 | Pausar, reactivar, editar, eliminar | PASA | Cambio de tecnico; pausa y reactivacion conservan la fecha; eliminar deja la actividad ya creada |
| 28 | Preventivo vencido o con error | PASA | Sin concepto: vencido en rojo y motivo escrito en la programacion; con concepto: Lanzar ahora la crea con la fecha original |

Hallazgos (E11-E13 corregidos el mismo dia con OK del usuario; el manual ya describe el comportamiento nuevo):

- **E11 - Eliminar una programacion no pedia confirmacion** (CORREGIDO): la papelera ahora pregunta "Eliminar esta
  programacion?" y recuerda que pausar es la alternativa; si falla, ya no muestra el aviso de "eliminada".
- **E12 - Un equipo Fuera de servicio seguia generando preventivos** (CORREGIDO): el barrido y el planeador ignoran
  sus programaciones mientras este Fuera de servicio y la hoja de vida lo avisa; al volver a operar siguen solas.
  "Lanzar ahora" sigue disponible a proposito.
- **E13 - Editar una programacion pausada la reactivaba** (CORREGIDO): editar conserva activa/pausada. Excepcion: una
  "una vez" ya generada que recibe otra fecha se vuelve a programar.
- **E14 - Texto "Faltan 1 codigo"** en el aviso de codigos (deberia ser singular).
- **E15 - Tecnico fijo o responsable sin el cargo del primer paso: la actividad no se creaba** (CORREGIDO, opcion
  elegida por el usuario: "coordinador con sugerido"). Con el flujo del kit, "Asignar tecnico" es del cargo
  COORDINADOR DE MANTENIMIENTO y el tecnico no lo ocupa: "Lanzar ahora" respondia "El encargado debe ocupar el cargo
  que el flujo asigna al primer paso" y el barrido tampoco la creaba. Ahora la actividad nace para el coordinador,
  la descripcion dice "Tecnico sugerido: ..." y el formulario del paso trae al tecnico ya elegido (borrador
  prellenado). Se detecto al armar la simulacion H9 en una empresa nueva.
