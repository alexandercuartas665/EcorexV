---
tipo: receta
modulo: medios
referencia: "[[T10 - Imagenes y videos]]"
---

# R12 - Subir imagenes y videos (plantillas y Estudio de contenido)

Volver a [[00 - LEEME PRIMERO]]. Referencia: [[T10 - Imagenes y videos]].

Caso tipico: el usuario quiere una imagen en una plantilla de correo, en el encabezado de una plantilla de WhatsApp o
en una pieza del Estudio de contenido (estados de WhatsApp, redes).

## Lo primero que debes saber

- **Por MCP NO viajan archivos.** No hay herramienta que reciba bytes y no debes pedir la imagen en base64.
- **Si el usuario te pega una foto en el chat, tu solo la VES**: no tienes el archivo para reenviarlo.
- Hay dos destinos, cada uno con sus formatos:

| Destino | Para que | Formatos |
|---|---|---|
| `galeria_plantillas` | Imagenes de plantillas de correo y WhatsApp (URL publica) | PNG, JPG o GIF hasta 3 MB |
| `biblioteca_estudio` | Medios del Estudio de contenido (piezas, estados) | Imagenes hasta 20 MB; videos MP4/M4V/MOV/WEBM hasta 500 MB |

## Elige el camino segun DONDE esta la imagen

| La imagen esta... | Camino |
|---|---|
| En el equipo del usuario o pegada en el chat | Camino A: enlace de subida |
| Ya dentro de ECOREX (adjunto de una tarea, foto que llego por WhatsApp, Estudio, galeria) | Camino B: `copiar_a_galeria` |
| En una URL https publica | Camino B con `origen: url` |

## Camino A - Enlace de subida

1. Pide el enlace:

```json
{"name": "solicitar_subida", "arguments": {"destino": "galeria_plantillas", "descripcion": "Logo de la empresa"}}
```

2. La respuesta trae `enlace_id`, `enlace` y `api_url` (vence en 30 minutos; acepta hasta 5 archivos por defecto).
   - **IA de chat**: dale el `enlace` al usuario. Lo abre en el celular o el computador, toca, elige el archivo (o toma
     la foto) y te avisa que termino.
   - **Agente que ejecuta codigo con internet**: sube tu mismo, sin pasar los bytes por el modelo:
     `curl -X PUT --data-binary @logo.png -H "X-File-Name: logo.png" "<api_url>"`
     (o `POST` multipart/form-data con uno o varios archivos). La respuesta JSON trae `subidos`.
3. Recoge lo subido:

```json
{"name": "estado_subida", "arguments": {"enlace_id": "<enlace_id de solicitar_subida>"}}
```

Si `total` es 0, el usuario aun no ha subido: espera a que te diga que termino y vuelve a consultar.

## Camino B - Copiar lo que ya existe

Desde un adjunto de tarea (nombre o url tal como lo muestra `ver_tarea`):

```json
{"name": "copiar_a_galeria", "arguments": {"destino": "galeria_plantillas", "origen": "adjunto_tarea", "tarea": "T00123", "adjunto": "logo.png"}}
```

Desde una URL publica:

```json
{"name": "copiar_a_galeria", "arguments": {"destino": "biblioteca_estudio", "origen": "url", "url": "https://ejemplo.com/banner.jpg"}}
```

Otros origenes: `mensaje_whatsapp` (`id` del mensaje), `medio_estudio` (`id` de `estudio_biblioteca`) e
`imagen_galeria` (`url` de la imagen en la galeria, o su `id`). Asi tambien pasas una imagen de la biblioteca del Estudio a la galeria de
plantillas o al reves.

## Usar el archivo

| Destino | Que usar | Donde |
|---|---|---|
| Galeria | `url` (publica, `/i/...`) | `imagen_url` de una plantilla WhatsApp o el HTML de una plantilla de correo |
| Biblioteca | `id` | `medios` de `estudio_guardar_pieza` |

## Trampas

- La galeria valida el **contenido real**: un WEBP o un SVG renombrado a `.png` se rechaza (no se ven en Gmail/Outlook).
- El enlace es de **un solo proposito**: solo sube a ese destino, vence solo y tiene tope de archivos. No lo publiques.
- Permisos: galeria = plantillas de correo o de WhatsApp; biblioteca = marketing. Copiar exige ademas poder ver el origen.
- Un video solo va a la biblioteca del Estudio; la galeria de plantillas es solo de imagenes.
