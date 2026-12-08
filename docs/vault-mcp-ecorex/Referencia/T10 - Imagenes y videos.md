---
tipo: referencia
servidor: ecorex-tableros
modulo: medios
herramientas: 3
fuente: catalogo vivo tools/list (generado)
---

# MCP Tableros - Imagenes y videos

Servidor: `/api/mcp/tableros` - ver [[01 - Conectar los MCP]]. Volver a [[00 - LEEME PRIMERO]].

## Para que sirve

Entrada de imagenes y videos para las plantillas de correo/WhatsApp y el Estudio de contenido. Por MCP NO viajan
archivos y una foto pegada en el chat solo la ves (no tienes los bytes): nunca pidas base64.

- `solicitar_subida` da un enlace temporal: el usuario sube en la pagina o, si ejecutas codigo con internet, haces
  PUT a `api_url`. Luego `estado_subida` devuelve el id y la URL publica de lo subido.
- `copiar_a_galeria` trae lo que ya esta en ECOREX (adjunto de tarea, foto de WhatsApp, Estudio, galeria) o en una
  URL https, y sirve de puente entre la galeria de plantillas y la biblioteca del Estudio.

Recetas: [[R12 - Subir imagenes y videos]]

## Herramientas (3)

- **Lectura:** `estado_subida`
- **Escritura:** `solicitar_subida`, `copiar_a_galeria`
- **Destructivas:** _ninguna_

### `solicitar_subida`

**Tipo:** Escritura

> Crea un ENLACE TEMPORAL para subir imagenes o videos, porque por MCP no se pueden enviar archivos. Usala cuando el usuario quiera usar una imagen que tiene en su equipo o que te pego en el chat (tu solo la ves; no tienes el archivo). Devuelve 'enlace' (dalo al usuario: lo abre, toca y elige o toma la foto) y 'api_url' (si TU ejecutas codigo con internet, sube tu mismo: curl -X PUT --data-binary @foto.png -H "X-File-Name: foto.png" <api_url>). Despues llama estado_subida con el 'enlace_id' para obtener el id y la URL de lo subido. Vence en 'minutos' (30 por defecto, max 120) y acepta 'max_archivos' (5 por defecto, max 10). Si la imagen ya esta en ECOREX o en una URL publica usa copiar_a_galeria en su lugar.

| Parametro | Tipo | Oblig. | Detalle |
|---|---|---|---|
| `destino` | string (galeria_plantillas / biblioteca_estudio) | SI | galeria_plantillas = imagenes de las plantillas de correo y WhatsApp (URL publica, PNG/JPG/GIF hasta 3 MB); biblioteca_estudio = medios del Estudio de contenido (imagenes hasta 20 MB y videos hasta 500 MB) |
| `descripcion` | string |  | texto alternativo / descripcion que tendran los archivos |
| `campana` | string |  | solo biblioteca_estudio: id de la campana (estudio_campanas) |
| `max_archivos` | integer >=1 <=10 |  |  |
| `minutos` | integer >=5 <=120 |  |  |

Llamada minima (solo obligatorios):

```json
{
  "name": "solicitar_subida",
  "arguments": {
    "destino": "galeria_plantillas"
  }
}
```

### `estado_subida`

**Tipo:** Lectura

> Lista lo que se subio con un enlace de solicitar_subida: id, nombre, tipo, ancho x alto y, en la galeria de plantillas, la URL publica (usala como imagen_url de una plantilla WhatsApp o en el HTML de un correo). En la biblioteca del Estudio usa el id en estudio_guardar_pieza (medios). Si aun no hay archivos, el usuario no ha subido: espera a que te diga que termino y vuelve a consultar.

| Parametro | Tipo | Oblig. | Detalle |
|---|---|---|---|
| `enlace_id` | string | SI | 'enlace_id' que devolvio solicitar_subida |

Llamada minima (solo obligatorios):

```json
{
  "name": "estado_subida",
  "arguments": {
    "enlace_id": "<enlace_id>"
  }
}
```

### `copiar_a_galeria`

**Tipo:** Escritura

> Guarda en la galeria de plantillas o en la biblioteca del Estudio un archivo que YA existe, sin pasar los bytes por ti. 'origen': url (https publica), adjunto_tarea ('tarea' = numero + 'adjunto' = nombre o url de ver_tarea; incluye fotos y soportes que llegaron por WhatsApp a la tarea), mensaje_whatsapp ('id' del mensaje), medio_estudio ('id' de estudio_biblioteca) o imagen_galeria ('url' de la imagen tal como la lista recursos_plantilla_correo / contexto_plantillas_whatsapp, o su 'id' de estado_subida). Sirve tambien de puente entre la galeria y la biblioteca. Se valida el contenido real (formato y tamano del destino).

| Parametro | Tipo | Oblig. | Detalle |
|---|---|---|---|
| `destino` | string (galeria_plantillas / biblioteca_estudio) | SI | galeria_plantillas = imagenes de las plantillas de correo y WhatsApp (URL publica, PNG/JPG/GIF hasta 3 MB); biblioteca_estudio = medios del Estudio de contenido (imagenes hasta 20 MB y videos hasta 500 MB) |
| `origen` | string (url / adjunto_tarea / mensaje_whatsapp / medio_estudio / imagen_galeria) | SI |  |
| `url` | string |  | origen url: https publica; origen imagen_galeria: url de la imagen en la galeria |
| `tarea` | string |  | origen adjunto_tarea: numero (ej. T00123) |
| `adjunto` | string |  | origen adjunto_tarea: nombre o url del adjunto (ver_tarea) |
| `id` | string |  | origen mensaje_whatsapp / medio_estudio / imagen_galeria: id |
| `descripcion` | string |  |  |
| `campana` | string |  | solo biblioteca_estudio: id de la campana |

Llamada minima (solo obligatorios):

```json
{
  "name": "copiar_a_galeria",
  "arguments": {
    "destino": "galeria_plantillas",
    "origen": "url"
  }
}
```
