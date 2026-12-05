# ADR-0222: Grupo de familia en la matriz de proveedores y cascada por fila en las listas de la grilla

**Estado:** Aceptado
**Fecha:** 2026-12-04
**Decisores:** usuario (producto), ECOREX.compras (rama feat/compras-familia-grupo)

## Contexto

La matriz de proveedores (Capa 10) resuelve por la Familia de la necesidad (dimension 5, campo propio
`familia`, v0.16.431). El usuario pide un nivel mas: el GRUPO dentro de la familia (TORNILLERIA > Tuercas),
operando con las dos condiciones, y que afecte tambien el contenedor de articulos y el formulario de
requisicion como busqueda en cascada: Familia -> Grupo -> Articulo. Requisito explicito: el dato es ABIERTO,
el usuario puede dejar la familia o el grupo vacios y escribir un articulo que no esta en la base.

Hallazgos:

1. Ya existe una dimension "Grupo" (3), pero es el grupo del CATALOGO DE INVENTARIO (Guid); las necesidades
   de la requisicion no tienen item. Mismo caso que Familia: hace falta una dimension aparte por nombre.
2. Las reglas de la matriz ya admiten varias condiciones (AND) y la mas especifica gana
   (`MejorRegla`: mas condiciones primero, luego Prioridad).
3. En la grilla, el autocompletar ya sustituye tokens `{columna}` de la fila (`FormGridFilterTokens`), y un
   token vacio no filtra (`DataContainerLookupSource.GridFilters` ignora valores vacios). Pero el modo LISTA
   cargaba el catalogo una sola vez por columna con el filtro sin resolver: no habia lista en cascada por fila.

## Decision

- **Dimension nueva `GrupoFamilia = 6`** ("Grupo de familia"), tomada del campo propio `grupo` (ambito
  Padre) de la necesidad; valor = NOMBRE. La de inventario se rotula "Grupo (inventario)". Sin migracion
  (el enum se guarda como int). `RequerimientoFamilia.AgregarDimensiones` centraliza la lectura de ambos
  campos; un valor vacio no aporta condicion.
- **Operar con las dos condiciones** = una regla con Familia + Grupo de familia (AND). Gana sobre la regla de
  solo Familia por ser mas especifica; una necesidad sin grupo, o con un grupo sin regla propia, cae a la de
  la Familia. Aplica a Sugerir, Cotizar a la matriz y la cotizacion automatica (todas usan NeedDimValuesAsync).
- **Editor de reglas**: para Familia y Grupo de familia el valor es un campo con sugerencias (datalist) que
  acepta escribir un valor nuevo; las sugerencias salen de las opciones del campo propio, los valores ya
  cargados en necesidades y los usados en reglas.
- **Motor de formularios (generico)**: en la grilla, una columna lookup en modo LISTA resuelve los tokens
  `{columna}` de SU fila y cachea el catalogo por filtro resuelto (cada familia carga una vez). Al cambiar el
  valor de una columna se limpian en la misma fila las columnas en modo LISTA cuyo filtro la referencia
  (recursivo); las de AUTOCOMPLETAR no se tocan, porque pueden tener texto libre ya escrito.
- **Configuracion (no codigo)**: contenedor "Articulos de compra" con tabla `Grupos [Familia, Grupo]` y
  columna `Grupo` en `Articulos`; en REQMAT la columna `grupo` (lista, filtro `Familia={familia}`) y la
  descripcion con filtro `Familia={familia}, Grupo={grupo}`; campo propio `grupo` y mapeo `dyn:grupo`.

## Opciones consideradas

- **Reusar la dimension Grupo de inventario**: descartada; es un Guid del catalogo y las necesidades de la
  requisicion no tienen item (mismo motivo que llevo a crear Familia aparte).
- **Grupo como autocompletar (solo configuracion)**: funcionaba sin codigo, pero el usuario eligio lista
  desplegable; el cambio del modo lista es generico y sirve a cualquier cascada en grillas.
- **Limpiar grupo y articulo al cambiar la familia**: descartada por el usuario; el articulo puede ser texto
  libre y se perderia. Solo se limpia el grupo.

## Consecuencias

- Cualquier grilla puede tener listas en cascada por fila sin codigo (antes solo autocompletar).
- El orden de la lista lo da la fuente (contenedor: lo mas reciente primero); la carga de datos escalona
  `created_at` para que salga A-Z.
- Las sugerencias del editor viven en las opciones del campo propio `grupo` (tipo Texto). Si alguien edita
  ese campo en la UI como Texto, las opciones se pierden (solo afecta las sugerencias, no las reglas).
- Pendiente: los grupos de AGRO se propusieron por palabras clave (60 grupos, 456 articulos) y el usuario
  los revisa en Excel antes de cargarlos a prod.

## Ampliacion (2026-12-04): tercer nivel Subgrupo y editor de regla en cascada

El usuario reporto que el editor de la regla no dejaba armar la cascada: una regla puede ser por Familia,
Grupo, Subgrupo o cualquier combinacion, y cada regla debe poder editarse asi. Decisiones del usuario:
niveles **Familia > Grupo > Subgrupo** y editor de **cascada fija**.

- **Dimension `SubgrupoFamilia = 7`** ("Subgrupo de familia"), campo propio `subgrupo`; la de inventario se
  rotula "Subgrupo (inventario)". `RequerimientoFamilia.Niveles` lista los 3 niveles (dimension + clave del
  campo); `EsNivel`/`CampoDe` reemplazan los chequeos sueltos.
- **Editor de regla (Matriz de proveedores)**: arriba, siempre, la cascada Familia -> Grupo -> Subgrupo, cada
  uno opcional y con sugerencias filtradas por el nivel anterior (si el padre no tiene hijos conocidos se
  muestran todos: dato abierto). Cambiar un nivel limpia el hijo solo si ya no le pertenece. Abajo, las
  condiciones extra del catalogo de inventario (marca, referencia...). La regla exige al menos una condicion.
  Cualquier combinacion es valida (p. ej. solo Grupo); gana la mas especifica.
- **Catalogo de la jerarquia**: nueva config del modulo `requerimientos.jerarquia_contenedores` (pestana
  General, "Jerarquia de compras"): tablas del Contenedor con columna Familia (y opcionalmente Grupo,
  Subgrupo). `ListJerarquiaAsync` arma los nodos (Familia, Grupo, Subgrupo) de esas tablas mas las
  combinaciones ya usadas en reglas.
- **Configuracion AGRO**: tabla `Subgrupos [Familia, Grupo, Subgrupo]`, columna `Subgrupo` en Articulos,
  columna `subgrupo` en la grilla de REQMAT (lista, filtro Familia+Grupo), descripcion filtrada tambien por
  Subgrupo, campo propio `subgrupo` y mapeo `dyn:subgrupo`. AGRO aun no tiene subgrupos definidos: la tabla
  queda vacia en prod hasta que el usuario los defina (local tiene 3 de ejemplo en TORNILLERIA > Tuercas).

## Ampliacion (2026-12-05): mover proveedor entre reglas, Orden de compra global y fletes

Pedido del usuario tras revisar en local: (1) poder pasar un proveedor a otra regla sin eliminarlo; (2) en el
planificador, la Orden de compra debe mostrar todos los productos de los proveedores en planificacion; (3) la
Orden de compra debe mostrar el costo de los fletes si el proveedor lo indico. Ademas el formulario REQMAT
queda solo con Familia y Grupo (la columna Subgrupo se quito de la grilla; el nivel sigue disponible en la
matriz y en el contenedor).

- **Mover proveedor** (Matriz de proveedores): boton "Mover" por fila. La MISMA fila-regla toma las condiciones
  de la regla destino (SaveReglaAsync con su Id) y conserva proceso de cotizacion/compra, prioridad, vigencia,
  activo y la marca de aprendida. La lista de destinos bloquea las reglas que ya tienen ese proveedor. Sin
  cambios de servicio ni migracion.
- **Orden de compra "Todo lo planificado (todos los proveedores)"**: la vista global ya no se limita a los
  proveedores del articulo abierto; muestra todo lo que esta en planificacion con proveedor y SIN orden emitida
  (TaskItemId nulo, ni Ejecutado ni Cerrado) de todos los proveedores. Los chips de proveedor filtran.
- **Fletes en la Orden de compra**: el flete vive en la oferta (requerimientos.cotizacion_fletes) y la division
  no guarda de que oferta salio, asi que `OcFletes.Asignar` lo resuelve por producto + proveedor: primero la
  oferta con el MISMO precio de la linea (la mas reciente), si no la mas reciente de ese proveedor. Por unidad =
  monto x cantidad; global = se reparte por cantidad entre las lineas que resolvieron a esa oferta (dividir en
  fechas no duplica el flete; el ultimo absorbe el redondeo). La pestana muestra columna Flete, subtotal de
  fletes por proveedor y el total general (con IVA y fletes), igual que el comparador (ComprasFiscal: el flete
  no se grava). La tarea de la orden emitida (GestionarOrdenCompraAsync) suma el flete por linea y agrega
  "Fletes" al resumen para que diga lo mismo que la pestana.
- Riesgo conocido: si una oferta con flete global se reparte entre lineas de planificadores distintos, cada
  vista reparte solo entre las lineas que ve. Caso raro; se acepta.
