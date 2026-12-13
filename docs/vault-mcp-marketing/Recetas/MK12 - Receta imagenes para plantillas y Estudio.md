---
tipo: receta
tema: marketing
---

# MK12 - Receta imagenes para plantillas y Estudio

Volver a [[00 - LEEME PRIMERO]].

Para poner una imagen en una plantilla de correo, en el encabezado de una plantilla de WhatsApp o en una pieza del
Estudio de contenido. **Por MCP no viajan archivos** y una foto que el usuario te pega en el chat solo la VES (no
tienes el archivo): nunca la pidas en base64.

## 1. Mira lo que ya hay

- Galeria de plantillas: `recursos_plantilla_correo` / `contexto_plantillas_whatsapp` (campo `imagenes`).
- Biblioteca del Estudio: `estudio_biblioteca`.

Si la imagen ya esta ahi, usala y listo.

## 2. Si no esta, traela

| La imagen esta... | Herramienta |
|---|---|
| En el equipo del usuario o pegada en el chat | `solicitar_subida` y luego `estado_subida` |
| Dentro de ECOREX (adjunto de tarea, foto de WhatsApp, Estudio, galeria) | `copiar_a_galeria` |
| En una URL https publica | `copiar_a_galeria` con `origen: url` |

Enlace de subida para la galeria de plantillas:

```json
{"name": "solicitar_subida", "arguments": {"destino": "galeria_plantillas", "descripcion": "Banner de la promocion"}}
```

- IA de chat: entrega el `enlace` al usuario; el sube la foto desde el celular o el computador y te avisa.
- Agente con codigo e internet: `curl -X PUT --data-binary @banner.png -H "X-File-Name: banner.png" "<api_url>"`.

Luego:

```json
{"name": "estado_subida", "arguments": {"enlace_id": "<enlace_id de solicitar_subida>"}}
```

Puente entre la biblioteca del Estudio y la galeria de plantillas:

```json
{"name": "copiar_a_galeria", "arguments": {"destino": "galeria_plantillas", "origen": "medio_estudio", "id": "<id de estudio_biblioteca>"}}
```

## 3. Usala

| Donde | Que pasar |
|---|---|
| Plantilla WhatsApp (encabezado de imagen) | la `url` de la galeria en `imagen_url` de `crear_plantilla_whatsapp` / `editar_plantilla_whatsapp` |
| Plantilla de correo | la `url` de la galeria dentro del HTML (`<img src=...>`) |
| Pieza del Estudio | el `id` del medio en `medios` de `estudio_guardar_pieza` |

## Caso completo: fotos del usuario a una pieza del Estudio

```json
{"name": "solicitar_subida", "arguments": {"destino": "biblioteca_estudio", "descripcion": "Fotos del lanzamiento", "max_archivos": 5}}
```

El usuario abre el `enlace`, sube y te avisa. Entonces:

```json
{"name": "estado_subida", "arguments": {"enlace_id": "<enlace_id>"}}
{"name": "estudio_guardar_pieza", "arguments": {"titulo": "Lanzamiento", "texto": "Ya llego.", "medios": ["<id 1>", "<id 2>"], "estado_inicial": "listo"}}
```

Si el archivo ya esta en una URL https publica, va directo:

```json
{"name": "estudio_subir_medio", "arguments": {"url": "https://ejemplo.com/video.mp4"}}
```

Sigue con [[MK14 - Receta publicar en redes sociales]]. **Formato segun la red:** JPG sirve en todas; PNG no sirve en
Instagram ni TikTok; para video, MP4 sirve en todas (hasta 64 MB si va a un estado de WhatsApp).

## Trampas

- Galeria de plantillas: solo PNG, JPG o GIF hasta 3 MB (lo ideal para correo es menos de 300 KB). WEBP y SVG no se
  ven en Gmail/Outlook y se rechazan aunque cambies la extension.
- Videos solo en la biblioteca del Estudio (hasta 500 MB).
- El enlace vence (30 minutos por defecto) y tiene tope de archivos: si vencio, pide otro.

La receta completa, con todos los origenes, esta en la guia general: nota "R12 - Subir imagenes y videos"
(`guia_ecorex` sin `tema`).
