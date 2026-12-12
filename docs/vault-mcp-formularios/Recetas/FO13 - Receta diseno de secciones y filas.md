---
tipo: receta
tema: formularios
---

# FO13 - Receta diseno de secciones y filas

Volver a [[00 - LEEME PRIMERO]]. Para UN control (campo, texto, boton) ve a [[FO12 - Receta diseno visual de un campo]]
y [[FO14 - Receta diseno de textos, divisores y botones]].

## Las capas del aspecto

El aspecto de un formulario se arma en capas; la de abajo manda sobre la de arriba:

| Capa | Que cambia | Herramienta |
|---|---|---|
| 1. Tema | Color de marca de TODO el formulario, encabezado grande, rotulo, opciones en tarjetas | `set_theme` (guia general, T09) |
| 2. Seccion o fila | Espaciado, caja y titulo de un contenedor | `diseno_seccion` (esta nota) |
| 3. Control | Etiqueta, caja, valor y margenes de un campo, texto o boton | `diseno_campo` |
| 4. CSS propio | Lo que no cubren las otras capas | `set_custom_css` (ultimo recurso) |

Empieza siempre por el tema: con un solo `color` el formulario entero toma la marca. Baja a secciones y controles solo
para lo que el usuario pide distinto. Lo que no toques sigue el tema.

## Disenar una seccion

```json
{"name":"diseno_seccion","arguments":{"formulario":"COT-VENTA","seccion":"Datos del cliente","estilo":{"bg":"#f1f8e9","borderColor":"#2e7d32","borderWidth":1,"radius":12,"padding":20,"gap":12}}}
{"name":"diseno_seccion","arguments":{"formulario":"COT-VENTA","seccion":"Datos del cliente","estilo":{"titleSize":18,"titleColor":"#2e7d32","titleAlign":"center","titlePlain":true}}}
```

| Parte | Claves | Valores |
|---|---|---|
| Espaciado | `marginTop`, `marginBottom`, `marginLeft`, `marginRight`, `padding`, `gap` | margenes 0-120, relleno 0-80, separacion 0-60 px |
| Caja | `bg`, `borderColor`, `borderWidth`, `radius`, `noShadow` | color `#hex`; grosor 0-8, redondeo 0-40 px |
| Titulo | `titleSize`, `titleColor`, `titleAlign`, `titlePlain`, `hideTitle` | tamano 8-48 px; `titleAlign` left, center o right |

- **Relleno** (`padding`) es el espacio entre el borde y lo de adentro; **separacion** (`gap`), entre los elementos de
  adentro.
- `titlePlain=true` deja el titulo tal cual se escribio (sin pasarlo a mayusculas). `hideTitle=true` lo oculta.
- **Filas y columnas** (`Row`, `Col`) no pintan titulo ni sombra: alli `title*` y `noShadow` no hacen nada.
- `seccion` acepta el id o el nombre (de `get_form`). Si hay dos con el mismo nombre, usa el id.
- Solo cambia las claves que envias. `quitar` devuelve claves al tema; `limpiar=true` lo devuelve todo.
- Lo invalido se descarta (un color que no es `#hex`) y las medidas fuera de rango se acotan: revisa el `estilo` de
  la respuesta, es lo que quedo guardado.
- En el celular las secciones no usan margenes laterales (no hay ancho).

```json
{"name":"diseno_seccion","arguments":{"formulario":"COT-VENTA","seccion":"Datos del cliente","quitar":["bg"]}}
{"name":"diseno_seccion","arguments":{"formulario":"COT-VENTA","seccion":"Datos del cliente","limpiar":true}}
```

`update_container` tambien recibe `style_json`, pero REEMPLAZA el diseno completo. Para retocar usa `diseno_seccion`,
que mezcla.

## Ocupar el ancho libre

En una fila, dos secciones de ancho 6 y 6 (o 4 y 8). Si una se oculta por una condicion, la otra deja un hueco. Con
`ancho_libre=true` la que queda crece y ocupa la fila entera:

```json
{"name":"diseno_seccion","arguments":{"formulario":"COT-VENTA","seccion":"Datos del cliente","ancho_libre":true}}
```

Tambien se manda como `fill_free_width` en `add_container` y `update_container`.

## Ocultar, fijar y pestanas

En `add_container` y `update_container` (solo cambia lo que envias):

| Argumento | Que hace |
|---|---|
| `is_hidden` | Oculta el contenedor y todo lo de adentro (el ojo del disenador) |
| `is_locked` | Lo fija: no se puede reordenar en el disenador (el candado) |
| `tabs_json` | Solo `container_type` Tabs: nombres de las pestanas `["Datos","Detalle"]`, o `{"tabs":["Datos","Detalle"],"presentation":"wizard"}` para un asistente paso a paso |

Las secciones van dentro de las pestanas con `parent_id` (o `move_container`), en el mismo orden que los nombres.
Para ocultar SEGUN una respuesta usa `visible_when_json` ([[FO05 - Receta campos condicionales y obligatorios]]),
no `is_hidden`.

## Verifica

`get_form` trae en cada contenedor (`containers`) su `styleJson`, `fillFreeWidth`, `isHidden`, `isLocked` y `tabsJson`. Pide al usuario que lo
mire en la vista previa del disenador: el diseno se ve igual al llenar y en el enlace publico `/f/`.
