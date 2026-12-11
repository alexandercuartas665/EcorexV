---
tipo: referencia
tema: marketing
generado: gen_referencia_codigo.py (no editar a mano)
---

# MK17 - Referencia de herramientas del Estudio

Volver a [[00 - LEEME PRIMERO]]. Generada del codigo del servidor. 26 herramientas del MCP de tableros.

Marcas: (lectura) no cambia nada; (confirmar) quita, borra o reemplaza algo: confirma con el usuario.

## Descubrir

### `estudio_opciones` (lectura)

Lo necesario para preparar y programar: canales y si estan listos (con sus cuentas), lineas de WhatsApp, usuarios (responsables), zona horaria, estados de pieza y limites de medios por red.

Sin parametros.

### `estudio_conexiones` (lectura)

Cuentas conectadas para publicar (paginas de Facebook con su Instagram, TikTok y lineas de WhatsApp): id, si esta PAUSADA y por que, ritmo (tope diario, separacion, horario). 'diagnostico'=true revisa en vivo permisos y token de cada una y las privacidades que permite TikTok (mas lento).

| Parametro | Tipo | Obligatorio | Nota |
|---|---|---|---|
| `diagnostico` | boolean |  |  |

### `estudio_tablero` (lectura)

Tablero del Estudio de contenido: piezas por estado (Idea, En desarrollo, Listo, Programado, Publicado). Devuelve id, titulo, estado, version, campana, responsable, medios y proxima publicacion. Usala primero.

| Parametro | Tipo | Obligatorio | Nota |
|---|---|---|---|
| `campana` | string |  | id de la campana (estudio_campanas); vacio = sin campana |
| `buscar` | string |  | filtra por titulo, texto o hashtags |
| `incluir_archivadas` | boolean |  |  |

### `estudio_pieza` (lectura)

Detalle de una pieza: texto, hashtags, enlace, color de fondo, medios en orden, cola de publicaciones y bitacora. Trae 'version' (necesaria para editar o mover sin chocar con otro cambio).

| Parametro | Tipo | Obligatorio | Nota |
|---|---|---|---|
| `pieza` | string | si | id de la pieza (estudio_tablero / estudio_pieza) |

### `estudio_campanas` (lectura)

Lista las campanas (id, nombre, objetivo, color, fechas, numero de piezas).

Sin parametros.

## Subir y organizar medios

### `estudio_biblioteca` (lectura)

Medios de la biblioteca: imagenes y videos con id, tipo, archivo, dimensiones, descripcion, etiquetas, campana y cuantas piezas los usan. 'tipo' = imagen o video; 'campana' filtra por campana.

| Parametro | Tipo | Obligatorio | Nota |
|---|---|---|---|
| `buscar` | string |  |  |
| `tipo` | string (imagen / video) |  |  |
| `campana` | string |  | id de la campana (estudio_campanas); vacio = sin campana |

### `solicitar_subida`

Crea un ENLACE TEMPORAL para subir imagenes o videos, porque por MCP no se pueden enviar archivos. Usala cuando el usuario quiera usar una imagen que tiene en su equipo o que te pego en el chat (tu solo la ves; no tienes el archivo). Devuelve 'enlace' (dalo al usuario: lo abre, toca y elige o toma la foto) y 'api_url' (si TU ejecutas codigo con internet, sube tu mismo: curl -X PUT --data-binary @foto.png -H "X-File-Name: foto.png" <api_url>). Despues llama estado_subida con el 'enlace_id' para obtener el id y la URL de lo subido. Vence en 'minutos' (30 por defecto, max 120) y acepta 'max_archivos' (5 por defecto, max 10). Si la imagen ya esta en ECOREX o en una URL publica usa copiar_a_galeria en su lugar.

| Parametro | Tipo | Obligatorio | Nota |
|---|---|---|---|
| `destino` | string (galeria_plantillas / biblioteca_estudio) | si | galeria_plantillas = imagenes de las plantillas de correo y WhatsApp (URL publica, PNG/JPG/GIF hasta 3 MB); biblioteca_estudio = medios del Estudio de contenido (imagenes hasta 20 MB y videos hasta 500 MB) |
| `descripcion` | string |  | texto alternativo / descripcion que tendran los archivos |
| `campana` | string |  | solo biblioteca_estudio: id de la campana (estudio_campanas) |
| `max_archivos` | integer |  |  |
| `minutos` | integer |  |  |

### `estado_subida` (lectura)

Lista lo que se subio con un enlace de solicitar_subida: id, nombre, tipo, ancho x alto y, en la galeria de plantillas, la URL publica (usala como imagen_url de una plantilla WhatsApp o en el HTML de un correo). En la biblioteca del Estudio usa el id en estudio_guardar_pieza (medios). Si aun no hay archivos, el usuario no ha subido: espera a que te diga que termino y vuelve a consultar.

| Parametro | Tipo | Obligatorio | Nota |
|---|---|---|---|
| `enlace_id` | string | si | 'enlace_id' que devolvio solicitar_subida |

### `copiar_a_galeria`

Guarda en la galeria de plantillas o en la biblioteca del Estudio un archivo que YA existe, sin pasar los bytes por ti. 'origen': url (https publica), adjunto_tarea ('tarea' = numero + 'adjunto' = nombre o url de ver_tarea; incluye fotos y soportes que llegaron por WhatsApp a la tarea), mensaje_whatsapp ('id' del mensaje), medio_estudio ('id' de estudio_biblioteca) o imagen_galeria ('url' de la imagen tal como la lista recursos_plantilla_correo / contexto_plantillas_whatsapp, o su 'id' de estado_subida). Sirve tambien de puente entre la galeria y la biblioteca. Se valida el contenido real (formato y tamano del destino).

| Parametro | Tipo | Obligatorio | Nota |
|---|---|---|---|
| `destino` | string (galeria_plantillas / biblioteca_estudio) | si | galeria_plantillas = imagenes de las plantillas de correo y WhatsApp (URL publica, PNG/JPG/GIF hasta 3 MB); biblioteca_estudio = medios del Estudio de contenido (imagenes hasta 20 MB y videos hasta 500 MB) |
| `origen` | string (url / adjunto_tarea / mensaje_whatsapp / medio_estudio / imagen_galeria) | si |  |
| `url` | string |  | origen url: https publica; origen imagen_galeria: url de la imagen en la galeria |
| `tarea` | string |  | origen adjunto_tarea: numero (ej. T00123) |
| `adjunto` | string |  | origen adjunto_tarea: nombre o url del adjunto (ver_tarea) |
| `id` | string |  | origen mensaje_whatsapp / medio_estudio / imagen_galeria: id |
| `descripcion` | string |  |  |
| `campana` | string |  | solo biblioteca_estudio: id de la campana |

### `estudio_subir_medio`

Sube un medio a la biblioteca DESCARGANDO una URL https publica (imagen JPG/PNG/GIF/WEBP hasta 20 MB, o video MP4/M4V/MOV/WEBM hasta 500 MB). El server valida el contenido real; nada de binarios ni rutas locales. 'campana' (opcional) lo asocia a una campana. Devuelve el medio con su id para usarlo en una pieza. Si el archivo NO esta en una URL publica usa solicitar_subida (lo sube el usuario) o copiar_a_galeria (ya esta en ECOREX).

| Parametro | Tipo | Obligatorio | Nota |
|---|---|---|---|
| `url` | string | si | URL https publica del archivo |
| `campana` | string |  | id de la campana (estudio_campanas); vacio = sin campana |

### `estudio_actualizar_medio`

Actualiza descripcion, etiquetas o campana de un medio. Lo que no envies se conserva.

| Parametro | Tipo | Obligatorio | Nota |
|---|---|---|---|
| `medio` | string | si | id del medio (estudio_biblioteca) |
| `descripcion` | string |  |  |
| `etiquetas` | string |  | separadas por coma |
| `campana` | string |  | id de la campana (estudio_campanas); vacio = sin campana |

### `estudio_eliminar_medio` (confirmar)

Elimina un medio (borrado logico). No se puede si esta en una pieza PROGRAMADA (cancela su publicacion o quita el medio primero); las piezas publicadas conservan su historia.

| Parametro | Tipo | Obligatorio | Nota |
|---|---|---|---|
| `medio` | string | si | id del medio |

## Piezas y campanas

### `estudio_guardar_pieza`

Crea (sin 'pieza') o edita (con 'pieza') una pieza. Al editar, lo que no envies se conserva; 'medios' REEMPLAZA la lista (ids de la biblioteca, en orden, max 10). 'estado_inicial' (idea/en_desarrollo/listo) solo al crear. 'color_fondo' (#RRGGBB) es para estados de solo texto. Envia 'version' al editar.

| Parametro | Tipo | Obligatorio | Nota |
|---|---|---|---|
| `pieza` | string |  | id de la pieza (estudio_tablero / estudio_pieza) |
| `version` | integer |  | version actual de la pieza (de estudio_pieza/estudio_tablero); si la omites se usa la vigente |
| `titulo` | string |  |  |
| `texto` | string |  |  |
| `hashtags` | string |  | 'marca, oferta' -> #marca #oferta |
| `enlace` | string |  |  |
| `campana` | string |  | id de la campana (estudio_campanas); vacio = sin campana |
| `responsable` | string |  | id de usuario (estudio_opciones) |
| `fecha_objetivo` | string |  | yyyy-MM-dd |
| `color_fondo` | string |  | #RRGGBB |
| `medios` | lista de string |  | ids de medios en orden (max 10) |
| `estado_inicial` | string (idea / en_desarrollo / listo) |  |  |

### `estudio_mover_pieza`

Mueve una pieza entre etapas MANUALES: idea, en_desarrollo, listo o archivado. Programado y Publicado los pone el sistema (usa estudio_programar o estudio_marcar_publicada). Envia 'version' (si la omites se usa la vigente).

| Parametro | Tipo | Obligatorio | Nota |
|---|---|---|---|
| `pieza` | string | si | id de la pieza (estudio_tablero / estudio_pieza) |
| `destino` | string (idea / en_desarrollo / listo / archivado) | si |  |
| `version` | integer |  | version actual de la pieza (de estudio_pieza/estudio_tablero); si la omites se usa la vigente |

### `estudio_marcar_publicada`

Marca como Publicada una pieza en Listo o Programado (para lo que ya publicaste a mano en otra red). Si estaba Programada, cancela sus publicaciones pendientes.

| Parametro | Tipo | Obligatorio | Nota |
|---|---|---|---|
| `pieza` | string | si | id de la pieza (estudio_tablero / estudio_pieza) |
| `nota` | string |  |  |

### `estudio_eliminar_pieza` (confirmar)

Elimina una pieza (borrado logico) y cancela sus publicaciones pendientes. No se puede mientras se esta publicando.

| Parametro | Tipo | Obligatorio | Nota |
|---|---|---|---|
| `pieza` | string | si | id de la pieza (estudio_tablero / estudio_pieza) |

### `estudio_guardar_campana`

Crea (sin 'campana') o edita (con 'campana') una campana. 'nombre' es obligatorio al crear. 'color' en hex (#RRGGBB). Las fechas en yyyy-MM-dd.

| Parametro | Tipo | Obligatorio | Nota |
|---|---|---|---|
| `campana` | string |  | id para EDITAR; vacio para crear |
| `nombre` | string |  |  |
| `objetivo` | string |  |  |
| `color` | string |  | #RRGGBB |
| `fecha_inicio` | string |  | yyyy-MM-dd |
| `fecha_fin` | string |  | yyyy-MM-dd |

### `estudio_eliminar_campana` (confirmar)

Elimina una campana (borrado logico). Sus piezas y medios quedan SIN campana (no se borran).

| Parametro | Tipo | Obligatorio | Nota |
|---|---|---|---|
| `campana` | string | si | id de la campana |

## Publicar

### `estudio_simular` (lectura)

Ensayo SIN publicar en facebook, instagram o tiktok: valida medios, texto, cuenta y formato y muestra las llamadas que se harian. Usala antes de estudio_programar. No sirve para estados de WhatsApp.

| Parametro | Tipo | Obligatorio | Nota |
|---|---|---|---|
| `pieza` | string | si | id de la pieza (estudio_tablero / estudio_pieza) |
| `canal` | string (whatsapp_estado / facebook / instagram / tiktok) | si | red donde sale |
| `cuenta` | string |  | cuenta conectada que publica (id o nombre de estudio_conexiones): pagina de Facebook, @instagram o @tiktok. Si solo hay una, se usa esa |
| `formato` | string (publicacion / historia / reel) |  | solo Facebook (publicacion o historia) e Instagram (publicacion, historia o reel). Varias imagenes en publicacion = carrusel. Por defecto publicacion |
| `texto_canal` | string |  | texto propio para este canal |
| `tiktok` | object |  | obligatorio si canal=tiktok. TikTok exige que el USUARIO elija la privacidad: preguntasela |

### `estudio_programar` (confirmar)

Publica o programa una pieza en Listo (o ya publicada, para otra red) en UN canal: whatsapp_estado, facebook, instagram o tiktok. Repite la llamada por cada red. PUBLICA HACIA AFUERA: exige confirmar=true despues de que el usuario apruebe texto, medios, red, cuenta y hora; sin confirmar responde lo que haria. 'cuando' (yyyy-MM-dd HH:mm, zona del tenant); vacio = ya (el ritmo de la cuenta puede correrla). whatsapp_estado pide 'linea'; las demas 'cuenta' (si hay varias); tiktok pide 'tiktok'. Ensaya antes con estudio_simular.

| Parametro | Tipo | Obligatorio | Nota |
|---|---|---|---|
| `pieza` | string | si | id de la pieza (estudio_tablero / estudio_pieza) |
| `canal` | string (whatsapp_estado / facebook / instagram / tiktok) | si | red donde sale |
| `cuenta` | string |  | cuenta conectada que publica (id o nombre de estudio_conexiones): pagina de Facebook, @instagram o @tiktok. Si solo hay una, se usa esa |
| `formato` | string (publicacion / historia / reel) |  | solo Facebook (publicacion o historia) e Instagram (publicacion, historia o reel). Varias imagenes en publicacion = carrusel. Por defecto publicacion |
| `linea` | string |  | solo whatsapp_estado: id de la linea Evolution (estudio_conexiones) |
| `cuando` | string |  | yyyy-MM-dd HH:mm en la zona del tenant; vacio = ahora |
| `texto_canal` | string |  | texto propio para este canal (si no, usa el de la pieza); los hashtags y el enlace de la pieza se agregan al final |
| `tiktok` | object |  | obligatorio si canal=tiktok. TikTok exige que el USUARIO elija la privacidad: preguntasela |
| `confirmar` | boolean |  | true SOLO despues de que el usuario aprobo publicar |

### `estudio_publicaciones` (lectura)

Cola de publicaciones de todas las redes (programadas, publicando, publicadas, fallidas, canceladas, por revisar) con pieza, canal, cuenta, formato, fecha programada (UTC), error, enlace y cifras. 'desde'/'hasta' (yyyy-MM-dd, zona del tenant) acotan por fecha programada. Para analizar resultados usa estudio_resultados.

| Parametro | Tipo | Obligatorio | Nota |
|---|---|---|---|
| `desde` | string |  | yyyy-MM-dd |
| `hasta` | string |  | yyyy-MM-dd |

### `estudio_cancelar_publicacion`

Cancela una publicacion Programada o Fallida (no una que ya se esta publicando o que ya salio).

| Parametro | Tipo | Obligatorio | Nota |
|---|---|---|---|
| `publicacion` | string | si | id de la publicacion (estudio_publicaciones / estudio_pieza) |

### `estudio_reintentar_publicacion`

Reintenta una publicacion Fallida; continua desde la parte que ya habia publicado sin repetir.

| Parametro | Tipo | Obligatorio | Nota |
|---|---|---|---|
| `publicacion` | string | si | id de la publicacion fallida |

### `estudio_aprobar_revision` (confirmar)

Aprueba una publicacion en 'Requiere revision' (el texto promete resultados de salud) y la devuelve a la cola. Exige confirmar=true: la decision es del usuario, no tuya.

| Parametro | Tipo | Obligatorio | Nota |
|---|---|---|---|
| `publicacion` | string | si | id de la publicacion |
| `confirmar` | boolean |  |  |

## Resultados

### `estudio_resultados` (lectura)

RESULTADOS de lo publicado: totales por red y, por publicacion, vistas, alcance, me gusta, comentarios (cantidad), compartidos, guardados y enlace, de mayor a menor vistas. Ultimos 30 dias si no das fechas. 'actualizar'=true pide cifras frescas a Meta ahora. Filtra por canal, pieza o campana.

| Parametro | Tipo | Obligatorio | Nota |
|---|---|---|---|
| `desde` | string |  | yyyy-MM-dd |
| `hasta` | string |  | yyyy-MM-dd |
| `canal` | string (whatsapp_estado / facebook / instagram / tiktok) |  |  |
| `pieza` | string |  | id de la pieza |
| `campana` | string |  | id de la campana (estudio_campanas); vacio = sin campana |
| `actualizar` | boolean |  |  |

### `estudio_vistas` (lectura)

Quien vio un ESTADO DE WHATSAPP (nombre, telefono y hora). Facebook, Instagram y TikTok no lo revelan.

| Parametro | Tipo | Obligatorio | Nota |
|---|---|---|---|
| `publicacion` | string | si | id de la publicacion |

