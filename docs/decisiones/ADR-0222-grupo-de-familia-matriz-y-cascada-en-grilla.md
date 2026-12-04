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
