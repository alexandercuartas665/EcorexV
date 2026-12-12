---
tipo: receta
tema: formularios
---

# FO14 - Receta diseno de textos, divisores y botones

Volver a [[00 - LEEME PRIMERO]]. Antes: [[FO12 - Receta diseno visual de un campo]] (como funciona `diseno_campo`).

`diseno_campo` sirve para TODO elemento del formulario, no solo campos de entrada. Pero cada tipo usa solo algunas
claves; las demas se guardan y no se ven. Usa esta tabla para no enviar claves que no aplican.

| Elemento (`control_type`) | Claves que se ven |
|---|---|
| Campo de entrada (Text, Number, Select, Date...) | Etiqueta: `labelSize`, `labelBold`, `labelItalic`, `labelColor`, `hideLabel`. Caja: `boxBg`, `borderColor`, `borderWidth`, `radius`, `height`, `align`. Valor: `valueSize`, `valueBold`, `valueColor`. Bloque: margenes y `blockBg` |
| Titulo (Heading) y parrafo (Paragraph) | Texto: `labelSize`, `labelBold`, `labelItalic`, `labelColor`, `align`. Bloque: margenes y `blockBg` |
| Texto fijo (Literal) | Lo del titulo, mas caja: `boxBg`, `borderColor`, `borderWidth`, `radius` |
| Divisor (Divider) | Linea: `borderColor` y `borderWidth` (1-8 px). Margenes (sin `blockBg`) |
| Boton (Button, ActionButton) | Boton: `boxBg`, `borderColor`, `borderWidth`, `radius`, `height`, `align` (posicion), `fullWidth`. Letra: `valueSize`, `valueColor`. Bloque: margenes y `blockBg` |

Margenes del bloque: `marginTop`, `marginBottom`, `marginLeft`, `marginRight` (0-120 px).

## Ejemplos

Titulo de seccion grande, centrado y en color de marca:

```json
{"name":"diseno_campo","arguments":{"formulario":"COT-VENTA","campo":"titulo_condiciones","estilo":{"labelSize":22,"labelBold":true,"labelColor":"#1f6feb","align":"center","marginTop":24}}}
```

Nota destacada (texto fijo en caja):

```json
{"name":"diseno_campo","arguments":{"formulario":"COT-VENTA","campo":"nota_validez","estilo":{"boxBg":"#fff8e1","borderColor":"#f9a825","borderWidth":1,"radius":8,"labelItalic":true}}}
```

Divisor delgado y gris con aire arriba y abajo:

```json
{"name":"diseno_campo","arguments":{"formulario":"COT-VENTA","campo":"divisor_1","estilo":{"borderColor":"#cfd8dc","borderWidth":1,"marginTop":16,"marginBottom":16}}}
```

Boton principal a todo el ancho:

```json
{"name":"diseno_campo","arguments":{"formulario":"COT-VENTA","campo":"btn_enviar_cotizacion","estilo":{"fullWidth":true,"height":48,"boxBg":"#2e7d32","valueColor":"#ffffff","valueSize":16,"radius":10}}}
```

Boton pequeno a la derecha: `{"align":"right","height":32}`.

## Recuerda

- Que hace un boton (imprimir, cerrar el paso, ejecutar una regla) es otra cosa: [[FO06 - Receta botones que ejecutan acciones]].
- `fullWidth` solo cambia los botones.
- Usa los `campo` de `get_form`: textos, divisores y botones tambien tienen `field_code`.
