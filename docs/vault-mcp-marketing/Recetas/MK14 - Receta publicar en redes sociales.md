---
tipo: receta
tema: marketing
---

# MK14 - Receta publicar en redes sociales

Volver a [[00 - LEEME PRIMERO]]. Antes: [[MK13 - Estudio de contenido, como funciona]].

> Publicar es PUBLICO y lo ve todo el mundo. Nunca pases `confirmar: true` sin que el usuario haya visto y aprobado
> el texto, los medios, la red, la cuenta y la hora.

## Los 6 pasos

### 1. Mira con que cuentas cuentas

```json
{"name": "estudio_conexiones", "arguments": {}}
```

Si la cuenta esta `pausada` o no existe, dilo: se arregla en Marketing, pestana Conexiones, no por el MCP.

### 2. Consigue los medios

Si ya estan en la biblioteca, usa su id (`estudio_biblioteca`). Si no, subelos con
[[MK12 - Receta imagenes para plantillas y Estudio]]. Para Instagram pide JPG desde el principio.

### 3. Crea la pieza en Listo

```json
{"name": "estudio_guardar_pieza", "arguments": {"titulo": "Lanzamiento diciembre", "texto": "Ya llego nuestra nueva linea.", "hashtags": "novedad, diciembre", "enlace": "https://ejemplo.com/linea", "medios": ["<id del medio 1>", "<id del medio 2>"], "estado_inicial": "listo"}}
```

El orden de `medios` es el orden del carrusel. Al publicar, el texto sale asi: texto + hashtags + enlace.

### 4. Ensaya sin publicar

```json
{"name": "estudio_simular", "arguments": {"pieza": "<id de la pieza>", "canal": "instagram", "formato": "publicacion"}}
```

Dice si la red aceptaria la pieza y por que no. No publica nada. (Para `whatsapp_estado` no hay simulacro.)

### 5. Muestra y pide aprobacion

Llama `estudio_programar` SIN `confirmar`: responde exactamente que se publicaria, donde y cuando, sin hacerlo.
Muestraselo al usuario.

### 6. Publica

Una llamada por cada red. Sin `cuando` sale ya (en cerca de un minuto); con `cuando` queda programada en la hora de la
empresa.

## Ejemplos por red

**Estado de WhatsApp** (pide la linea; sale de `estudio_conexiones`):

```json
{"name": "estudio_programar", "arguments": {"pieza": "<id>", "canal": "whatsapp_estado", "linea": "<id de la linea>", "cuando": "2026-12-15 08:00", "confirmar": true}}
```

**Facebook, publicacion en el muro** (si hay varias paginas, pasa `cuenta`: id o nombre):

```json
{"name": "estudio_programar", "arguments": {"pieza": "<id>", "canal": "facebook", "cuenta": "Mi Pagina", "confirmar": true}}
```

**Instagram, carrusel** (pieza con 2 o mas JPG) y con un texto propio para esa red:

```json
{"name": "estudio_programar", "arguments": {"pieza": "<id>", "canal": "instagram", "cuenta": "@mimarca", "formato": "publicacion", "texto_canal": "Desliza para ver todo.", "confirmar": true}}
```

**Instagram, reel** (pieza con UN video MP4 o MOV):

```json
{"name": "estudio_programar", "arguments": {"pieza": "<id>", "canal": "instagram", "formato": "reel", "confirmar": true}}
```

**Historia** (Facebook o Instagram; una historia por cada medio):

```json
{"name": "estudio_programar", "arguments": {"pieza": "<id>", "canal": "facebook", "formato": "historia", "confirmar": true}}
```

**TikTok, publicacion directa.** TikTok EXIGE que el usuario elija quien la ve. Preguntale; no elijas por el. Las
opciones que permite la cuenta salen de `estudio_conexiones` con `diagnostico: true`:

```json
{"name": "estudio_programar", "arguments": {"pieza": "<id>", "canal": "tiktok", "tiktok": {"privacidad": "todos", "permitir_comentarios": true}, "confirmar": true}}
```

**TikTok, como borrador** (llega a la app del usuario y el la termina; lo mas seguro si la app no esta auditada):

```json
{"name": "estudio_programar", "arguments": {"pieza": "<id>", "canal": "tiktok", "tiktok": {"borrador": true}, "confirmar": true}}
```

Si es contenido comercial agrega dentro de `tiktok`: `divulgar: true` y `marca_propia` (tu negocio) o
`contenido_de_marca` (colaboracion pagada). Si el video se hizo con IA: `contenido_ia: true`.

## La misma pieza en varias redes

No la copies: programala una vez por red. Aunque ya este Publicada en una, se puede sacar en otra.

Error comun: una pieza con PNG sirve en Facebook y WhatsApp pero Instagram y TikTok la rechazan. Con JPG sirve en todas.

## Despues de publicar

```json
{"name": "estudio_publicaciones", "arguments": {"desde": "2026-12-01"}}
```

| Quiero | Herramienta |
|---|---|
| Ver si ya salio y su enlace | `estudio_publicaciones` (campos `estado`, `enlace`, `error`) |
| Cancelar algo que no ha salido | `estudio_cancelar_publicacion` |
| Reintentar algo fallido | `estudio_reintentar_publicacion` (no repite lo que ya salio) |
| Cambiar la hora | cancelar y volver a programar |
| Aprobar lo que quedo en revision | `estudio_aprobar_revision`, con `confirmar: true` y el visto bueno del usuario |
| Borrar algo YA publicado | no se puede desde ECOREX: se borra en la red |

Resultados: [[MK15 - Receta leer resultados de las publicaciones]].
