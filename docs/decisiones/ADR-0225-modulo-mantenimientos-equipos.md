# ADR-0225: Modulo de Mantenimientos (equipos, hoja de vida y estructuras configurables)

- Estado: Aceptado (ola 1)
- Fecha: 2026-12-05
- Modulo: Mantenimientos (nuevo) + Directorio General (clientes) + motor de campos dinamicos
- Relacionados: maqueta `deploy/maquetas/mantenimientos` (aprobada por el usuario el 2026-12-05), ADR-0033 (permisos
  por modulo), motor de tabla de Conciliacion (UserTablePreference, filtros guardados), campos a medida de
  Requerimientos/Conciliacion (EAV)

## Contexto

El usuario quiere administrar el mantenimiento de los equipos propios del tenant y de los equipos de sus clientes:
una grilla tan potente como la de Requerimientos/Conciliacion (agrupar por cliente o por cualquier campo, ordenar,
filtros guardados y rapidos, exportar a Excel) y una hoja de vida por equipo (ficha tecnica, tablas e historial).
Cada tipo de equipo (motores, compresores, aires...) tiene caracteristicas distintas que el tenant configura sin
codigo, y muchas se repiten entre tipos (placa electrica, datos de compra, ubicacion), por lo que deben poder
ASOCIARSE en vez de copiarse. La programacion (una fecha que lanza un flujo de proceso y deja la actividad en un
tablero, con tecnico fijo o asignado por un coordinador) queda para la ola 2.

## Decision

### Modelo (migracion dual `AddMantenimientosModule`)

- `MttoTipoEquipo`: el tipo/estructura (nombre, ilustracion animada, tono, frecuencia sugerida, marcas y modelos
  en JSON). Borrado logico.
- `MttoBloque`: TODA seccion es un bloque, de campos o de tabla. Su `Ambito` dice de quien es:
  `Propio` (de un solo tipo), `Biblioteca` (compartido: se asocia a varios tipos y un cambio se ve en todos) o
  `Grilla` (un unico bloque por tenant con los campos que aplican a todos los equipos). Borrado logico.
- `MttoTipoSeccion`: las secciones de un tipo, en orden (tipo -> bloque). Asociar un bloque de la biblioteca es
  agregar una fila; quitarla no borra el bloque.
- `MttoCampo`: campo de un bloque (en un bloque de tabla son sus columnas). Tipos del motor de Conciliacion:
  Texto, Numero, Fecha, Si/No, Lista, Lista multiple, URL, Calculado (formula con `{clave}`), Solo lectura y Usuario.
  Banderas: obligatorio, ofrecer como filtro, mostrar como columna en la grilla. Clave unica por bloque.
- `MttoEquipo`: codigo consecutivo `EQ-0001` por tenant, cliente (Tercero del Directorio; null = equipo propio),
  sede/ubicacion, marca/modelo/serial, estado, criticidad, responsable, fecha de instalacion. Borrado logico y
  concurrencia optimista (`IVersioned`).
- `MttoEquipoValor`: valores EAV (equipo, campo) como texto.
- `MttoEquipoFila`: filas de las secciones de tabla, con sus celdas en JSON (jsonb / nvarchar(max)).
- `MttoIntervencion`: historial (preventivo, correctivo, inspeccion, instalacion, mejora) con tecnico, costo,
  horas y numero de tarea opcional. Borrado logico.

### Reglas

- Todo es tenant-scoped (filtro global). El cliente se valida contra el Directorio del mismo tenant.
- "Desvincular" un bloque de la biblioteca en un tipo crea una copia `Propio` y, en la MISMA transaccion, remapea
  los valores y filas de los equipos de ese tipo a los campos nuevos (por clave). Nada se pierde.
- Eliminar un tipo con equipos activos no se permite; eliminar un bloque de la biblioteca en uso tampoco.
- Las fechas son `DateOnly` (dia en la zona del tenant); los sellos de auditoria siguen en UTC.

### Pantallas

- `/mantenimientos`: grilla de equipos (KPIs, filtros con grupos Y/O, filtros guardados y rapidos, agrupar hasta
  3 niveles, orden multiple, columnas movibles/ocultas/fijas con preferencias por usuario, Excel, vista tarjetas),
  asistente "Nuevo equipo" (cliente -> tipo -> ficha) y hoja de vida en modal con la ilustracion animada del tipo.
- `/mantenimientos-config`: estructuras por tipo, biblioteca de bloques y campos de la grilla.
- Menu: seccion "Mantenimientos" con ambos items (backfill idempotente). Permisos por la ruta (`Perm:mantenimientos:*`).

## Consecuencias

- Agregar una caracteristica a un bloque de la biblioteca la propaga a todos los tipos que lo usan.
- Las ilustraciones animadas son SVG con CSS (sin dependencias), las mismas de la maqueta.
- Ola 2 (programaciones): ver abajo. Pendiente para despues: planeador (calendario), documentos del equipo, hoja de
  vida en PDF y cerrar el ciclo (actividad terminada -> intervencion en el historial).

## Ola 2 - Programacion de mantenimientos (2026-12-06, migracion dual `AddMantenimientosProgramacion`)

Decision del usuario: la programacion de un mantenimiento NO elige su propio flujo ni su tablero; **cae a la
herramienta de flujos de trabajo y TODOS los mantenimientos llegan a un mismo tablero**. Por eso:

- `MttoAjustes` (una fila por tenant) guarda el **concepto de mantenimientos** (subcategoria de actividad). El
  concepto ya define el flujo de proceso (`WorkflowDefinitionId`), el tablero y la columna inicial, el formulario y
  los avisos: se reutiliza el puente Concepto->Tarea de `ITaskItemService.CreateAsync` (igual que el Motor de
  programaciones 000889) y no se duplica nada. Se elige en Configuracion > Programacion.
- `MttoProgramacion`: de UN equipo; una vez o cada N dias/semanas/meses; proxima fecha, dias de anticipacion
  (`DisparoFecha` = proxima - anticipacion, guardada para que el barrido sea una comparacion simple en ambos
  motores); responsable: el coordinador asigna en el tablero, tecnico fijo o el responsable de cada equipo.
  Borrado logico y concurrencia optimista. Se pueden programar varios equipos a la vez (una fila por equipo).
- `MttoActividad`: puente equipo <-> tarea (origen programacion, falla o manual). Indice unico filtrado
  (tenant, programacion, fecha): una ventana genera UNA tarea aunque el worker pase dos veces. La ventana se
  reserva antes de crear la tarea y se libera si la tarea falla (no hay transaccion envolvente porque
  `TaskItemService` maneja la suya con el arranque del flujo).
- Worker `MttoProgramacionWorker` (en SuperAdmin, cada 5 min, se apaga con `ECOREX_DISABLE_WORKERS`): barrido de
  plataforma solo con ids de tenant; cada tenant se procesa con su contexto y SU "hoy" (zona del tenant). Si el
  worker estuvo detenido varias ventanas se crea una sola actividad (la ultima vencida), no una avalancha.
- La tarea nace con titulo "Tipo - EQ-0001 Nombre - programacion", descripcion con los datos del equipo y el enlace
  a la hoja de vida, cliente (`TerceroId`), inicio/vencimiento en la fecha programada y prioridad alta si el equipo
  es critico o es una falla.
- "Reportar falla" en la hoja de vida crea tambien la actividad (correctivo) en el mismo tablero.
- Pantallas: pestana "Programacion" en la hoja de vida (recorrido fecha -> flujo -> tablero -> responsable,
  programaciones con pausar / lanzar ahora / editar / eliminar, y actividades creadas con su columna y estado
  vivos), boton "Programar mantenimiento" en la grilla (varios equipos) y columna "Proximo mantenimiento".

### Animacion propia por equipo (2026-12-06)

- La ilustracion animada y su tono se heredan del TIPO, pero cada equipo puede fijar los suyos
  (`MttoEquipo.Ilustracion` / `Tono`, null = los del tipo). Se eligen desde la hoja de vida (boton "Animacion")
  y se ven en la ficha, la grilla, las tarjetas y el modal de programar.
- Galeria de 15 ilustraciones SVG + CSS sin librerias (`MttoSvg`), entre ellas motorreductor, motor de
  combustion, paneles solares, molino de viento, maquina de soldar, corte laser y supercomputadora. Las claves
  validas viven en `MttoCampos.Ilustraciones`; agregar una nueva = dibujarla en `MttoSvg` + su clave + su nombre.
- Galeria ampliada a 25 (torno CNC, taladro, impresora 3D, banda transportadora, brazo robotico, grua torre,
  caldera, transformador, ascensor, tractor). Animaciones genericas reutilizables en CSS: `mv`, `rot`, `slide`,
  `reel`, `grow`, `flame`, `zap`; todas respetan el estado del equipo (lento / detenido).

## Cierre del ciclo y trazabilidad (2026-12-07, migracion dual `AddMttoActividadCerradaEn`)

Salen de los casos de uso (`docs/mantenimientos/RESULTADOS-CASOS.md`).

- **Solicitante = cliente**: la actividad creada por el modulo copia del tercero del equipo nombre, correo,
  telefono y NIT a `RequesterName/Email/Phone/Document` de la tarea. Asi `{tareas.cliente}`, `{tareas.contacto}`
  y el Resumen de la tarea lo muestran. El correo solo se usa si un nodo tiene el aviso al contacto activado.
- **Cierre -> hoja de vida**: cuando la tarea de una `MttoActividad` queda Hecha o Cerrada, `SincronizarCierresAsync`
  lee los formularios ENVIADOS de la tarea (los del flujo y los anclados por numero; el mas reciente gana) por
  codigo de campo: `mt_trabajo`, `mt_horas`, `mt_costo`, `mt_tecnico`, `mt_estado_final`, `mt_ent_resultado`
  (`MttoCampos.Cierre`). Completa la intervencion ligada por numero de tarea o la crea (preventivos) y deja el
  equipo en el estado final; un resultado de entrega con "baja" manda sobre el estado final. Se aplica una sola
  vez (`MttoActividad.CerradaEn`). Corre en el worker de programaciones (tenants con cierres pendientes) y al
  abrir el modulo o la hoja de vida, para que no dependa del worker. Un choque de concurrencia descarta y lo
  retoma la siguiente pasada.
  Decision: los codigos son una CONVENCION fija (no un mapeo configurable) mientras haya un solo flujo de
  mantenimiento por tenant; si aparecen flujos con otros codigos se agrega el mapeo en Configuracion.
- **Trazabilidad**: la lista de actividades de la hoja de vida muestra el paso vigente del flujo y su encargado.


## Custodia: recibir, recoger y entregar (G3, 2026-12-07, migracion dual `AddMttoCustodia`)

Decisiones tomadas con el usuario (preguntas de diseno de G3):

- **Custodia del equipo** (`MttoEquipo.Custodia`: En sitio / Por recoger / En taller / Listo para entregar, mas
  `CustodiaDesde`). Aplica a equipos propios y de clientes. Es distinta del estado operativo (`Estado`).
- **Bitacora inmutable** `MttoMovimiento` (fecha, tipo, desde -> hacia, persona, observacion, numero de tarea,
  acta y quien lo registro): Recepcion, Recogida programada, Recogida, Recogida cancelada, Listo para entregar y
  Entrega. Nunca se edita salvo para anclar el acta que se llena despues.
- **Actas = formularios por codigo**: `MTTO-REC` (recepcion) y `MTTO-ENT` (entrega), `MttoCampos.Actas`. Quien
  entrega / recibe y la observacion (estado fisico con su etiqueta, accesorios) se leen por codigo de campo. El
  **comprobante** es la impresion del acta con las firmas (`/formularios/imprimir/{respuesta}`), PDF desde el
  navegador; no se agrega un motor de plantillas.
- **Recibir siempre crea la actividad** de reparacion (concepto de mantenimientos -> flujo del coordinador) con su
  intervencion ligada por numero, y deja el equipo En taller. Boton en la cabecera del modulo (busca el equipo o
  lo da de alta con el asistente y sigue con la recepcion) y en la hoja de vida. El acta se llena en el mismo
  modal (formulario embebido) o despues desde la pestana Custodia.
- **Recogida = tarea aparte** "Recoger equipo" con su PROPIO concepto (`MttoAjustes.RecogidaSubcategoriaId`,
  Configuracion > Programacion > Concepto de recogida) y su flujo corto (un paso con `MTTO-REC` obligatorio).
  El equipo queda Por recoger. Al cerrar esa tarea, `SincronizarCierresAsync`: con acta de recepcion -> En taller
  y nace la actividad de reparacion (fuera de la transaccion, porque crear la tarea abre la suya); sin acta ->
  Recogida cancelada y vuelve a En sitio. Una recogida no es una intervencion.
- **Entrega**: con el acta `MTTO-ENT` enviada el equipo vuelve a En sitio (y "baja" en el resultado lo deja Fuera de
  servicio). Si la reparacion se cierra y el flujo ya trae el acta de entrega, la salida se registra sola; si no,
  queda Listo para entregar y se entrega desde la hoja de vida.
- El toggle "hay que recoger el equipo" de `MTTO-ASIG` NO dispara la recogida: se programa con el boton (decision
  de no leer un campo de otro formulario para crear tareas).
- Grilla: columna, KPI ("En taller", "Por recoger") y filtro rapido de custodia; chip en tarjetas y en la ficha.

## Anexo 2026-12-08 - mejoras de la revision de documentacion

- **Kit de taller** (`IMttoKitService`, recurso embebido `Kit/mtto-taller.json`): instala de una vez los
  formularios, conceptos y flujos del taller; idempotente (lo que ya existe por codigo no se duplica).
- **Aviso de codigos**: Configuracion > Programacion avisa los codigos de campo de cierre que faltan en los
  formularios (`RevisarCodigosAsync`), para que el cierre automatico no falle en silencio.
- **Importar equipos desde Excel**: plantilla por tipo (columnas fijas + campos editables del tipo, hoja Listas con
  validacion e Instrucciones). Primero valida fila por fila (cliente por NIT o nombre exacto, responsable por correo
  o nombre, serial repetido); al aplicar crea SOLO las filas validas en una transaccion. Tope 2000 filas.
- **Plantilla de 13 tipos** de equipo para el asistente de configuracion.
- **Hoja de vida en PDF**: `/mantenimientos/hoja-de-vida/{id}`, pagina imprimible (EmptyLayout + window.print), con
  datos, secciones, historial, custodia completa, programaciones y documentos. Sin motor de plantillas.
- **Documentos del equipo**: se guardan en el Gestor Documental (`OrigenDocumento.Equipo`, categoria
  "Equipos (Mantenimientos)"), con versiones y borrado logico. Sin migracion (el enum se guarda como entero).
- **Planeador de preventivos**: `/mantenimientos-planeador`, mes calendario con las fechas proyectadas de las
  programaciones activas (vencido / programado) y las actividades ya creadas (en curso / cerrado). Rango maximo
  400 dias, 500 ocurrencias por programacion.
- **Custodia**: la ficha muestra los ultimos 100 movimientos y el total, con "Ver todos" a pedido.
