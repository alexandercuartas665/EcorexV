---
tipo: referencia
tema: marketing
generado: gen_referencia_codigo.py (no editar a mano)
---

# MK11 - Referencia de herramientas de marketing

Volver a [[00 - LEEME PRIMERO]]. Generada del codigo del servidor. 39 herramientas del MCP de tableros.

Marcas: (lectura) no cambia nada; (confirmar) quita, borra o reemplaza algo: confirma con el usuario.

## Filtros de contactos (segmentos)

### `campos_filtro_contactos` (lectura)

Catalogo para armar los criterios de un filtro de contactos: campos fijos, campos de ficha (f:clave), operadores, valores de perfil/estado/naturaleza y como se encadenan los conectores. Usala antes de crear o editar un filtro.

Sin parametros.

### `listar_filtros_contactos` (lectura)

Lista los filtros guardados del Cargador de contactos: id, nombre, conteo en vivo (terceros + prospectos), crecimiento %, criterios y si tienen motor de acciones (y si esta encendido).

Sin parametros.

### `probar_filtro_contactos` (lectura)

Vista previa SIN enviar nada, de un filtro guardado ('filtro') o de criterios sueltos ('criterios'). Devuelve conteo (lo que muestra el gestor), alcance_motor (SOLO terceros activos: a ellos envia el motor; los prospectos no reciben), cuantos tienen correo, correo dado de baja y telefono valido, y una muestra.

| Parametro | Tipo | Obligatorio | Nota |
|---|---|---|---|
| `filtro` | string |  | id o nombre exacto del filtro guardado (listar_filtros_contactos) |
| `criterios` | lista de objetos |  | Lista PLANA de criterios encadenados de izquierda a derecha sin parentesis (el conector del primero se ignora). Ver campos_filtro_contactos. |
| `criterios[].campo` | string | si | campo fijo (ciudad, sector, cargo, perfil...) o de ficha f:clave |
| `criterios[].operador` | string | si | = != LIKE NOT LIKE IN NOT IN EMPTY NOT EMPTY > < |
| `criterios[].valor` | string |  | IN / NOT IN: valores separados por coma; EMPTY / NOT EMPTY sin valor |
| `criterios[].conector` | string (Y / O) |  | como se une con el criterio ANTERIOR (defecto Y) |
| `muestra` | integer |  | contactos de ejemplo (defecto 10) |

### `crear_filtro_contactos`

Crea un filtro (segmento) en el Cargador de contactos. Los campos y operadores se VALIDAN (un campo mal escrito se rechaza, no se ignora). Devuelve el filtro con su conteo y alcance del motor.

| Parametro | Tipo | Obligatorio | Nota |
|---|---|---|---|
| `nombre` | string | si |  |
| `descripcion` | string |  |  |
| `criterios` | lista de objetos | si | Lista PLANA de criterios encadenados de izquierda a derecha sin parentesis (el conector del primero se ignora). Ver campos_filtro_contactos. |
| `criterios[].campo` | string | si | campo fijo (ciudad, sector, cargo, perfil...) o de ficha f:clave |
| `criterios[].operador` | string | si | = != LIKE NOT LIKE IN NOT IN EMPTY NOT EMPTY > < |
| `criterios[].valor` | string |  | IN / NOT IN: valores separados por coma; EMPTY / NOT EMPTY sin valor |
| `criterios[].conector` | string (Y / O) |  | como se une con el criterio ANTERIOR (defecto Y) |

### `editar_filtro_contactos`

Edita un filtro: lo que no envies se conserva; 'criterios' REEMPLAZA la lista completa. Si el filtro tiene el motor ENCENDIDO, cambiar criterios cambia a quien le llegan los envios: exige confirmar=true.

| Parametro | Tipo | Obligatorio | Nota |
|---|---|---|---|
| `filtro` | string | si | id o nombre exacto del filtro guardado (listar_filtros_contactos) |
| `nombre` | string |  |  |
| `descripcion` | string |  |  |
| `criterios` | lista de objetos |  | Lista PLANA de criterios encadenados de izquierda a derecha sin parentesis (el conector del primero se ignora). Ver campos_filtro_contactos. |
| `criterios[].campo` | string | si | campo fijo (ciudad, sector, cargo, perfil...) o de ficha f:clave |
| `criterios[].operador` | string | si | = != LIKE NOT LIKE IN NOT IN EMPTY NOT EMPTY > < |
| `criterios[].valor` | string |  | IN / NOT IN: valores separados por coma; EMPTY / NOT EMPTY sin valor |
| `criterios[].conector` | string (Y / O) |  | como se une con el criterio ANTERIOR (defecto Y) |
| `confirmar` | boolean |  | solo si el motor del filtro esta ENCENDIDO: true cuando el usuario aprobo que el cambio aplique ya a envios reales |

### `eliminar_filtro_contactos` (confirmar)

Elimina un filtro. Si tiene motor de acciones se borra con el (pasos e historial): en ese caso exige confirmar=true.

| Parametro | Tipo | Obligatorio | Nota |
|---|---|---|---|
| `filtro` | string | si | id o nombre exacto del filtro guardado (listar_filtros_contactos) |
| `confirmar` | boolean |  | obligatorio true si el filtro tiene motor de acciones |

## Motor de acciones: ver y revisar

### `ver_acciones_filtro` (lectura)

Muestra el motor de acciones del filtro: nombre, si esta encendido, pasos en orden (tipo, etiqueta, plantilla, remitente, linea, texto, variables) y sus ventanas con ids. Si no tiene, lo dice.

| Parametro | Tipo | Obligatorio | Nota |
|---|---|---|---|
| `filtro` | string | si | id o nombre exacto del filtro guardado (listar_filtros_contactos) |

### `opciones_acciones_filtro` (lectura)

Lo necesario para preparar pasos: plantillas de correo activas, lineas WhatsApp (proveedor y estado; YCloud/Cloud exigen plantilla APROBADA), plantillas WhatsApp con estado, linea y variables, y los campos del contacto para mapear variables.

Sin parametros.

### `revisar_acciones_filtro` (lectura)

Revision previa SIN enviar: por paso, a cuantos llegaria y que lo bloquea (plantilla inactiva o no aprobada, verificacion fallida, linea desconectada, variable sin mapear, ventanas vencidas o invalidas) mas advertencias. 'listo_para_encender' = sin bloqueos. Hazla siempre antes de encender.

| Parametro | Tipo | Obligatorio | Nota |
|---|---|---|---|
| `filtro` | string | si | id o nombre exacto del filtro guardado (listar_filtros_contactos) |

### `ultimas_ejecuciones_filtro` (lectura)

Ultimas ejecuciones del motor del filtro (hora del tenant): contacto, paso, canal, estado (Sent/Failed/Skipped/Pending), intentos, error y entrega del correo (abierto, clic, rebote).

| Parametro | Tipo | Obligatorio | Nota |
|---|---|---|---|
| `filtro` | string | si | id o nombre exacto del filtro guardado (listar_filtros_contactos) |
| `cantidad` | integer |  | defecto 30 |

## Motor de acciones: preparar pasos

### `agregar_paso_correo`

Agrega un paso de CORREO al final del motor del filtro (si no tiene motor, lo crea APAGADO). Envia la plantilla a cada contacto del alcance con correo, sin repetir por dia, solo dentro de la ventana (defecto lunes a viernes 09:00-18:00, 50 por pasada) y omite bajas. Devuelve 'paso_id'.

| Parametro | Tipo | Obligatorio | Nota |
|---|---|---|---|
| `filtro` | string | si | id o nombre exacto del filtro guardado (listar_filtros_contactos) |
| `plantilla` | string | si | id o nombre de una plantilla de correo ACTIVA |
| `etiqueta` | string |  |  |
| `remitente_nombre` | string |  | nombre visible del remitente (opcional) |
| `remitente_correo` | string |  | From si es del dominio del servidor de correo; si no, va como Reply-To |
| `responder_a` | string |  | correo al que llegan las respuestas |
| `ventana` | object |  |  |
| `confirmar` | boolean |  | solo si el motor del filtro esta ENCENDIDO: true cuando el usuario aprobo que el cambio aplique ya a envios reales |

### `agregar_paso_whatsapp`

Agrega un paso de WHATSAPP al final del motor del filtro (si no tiene motor, lo crea APAGADO). En lineas YCloud/Cloud exige una plantilla de ESA linea (Meta solo acepta plantillas aprobadas fuera de 24 h); en Evolution usa 'texto' libre. Envia a los contactos con telefono valido. Devuelve 'paso_id'.

| Parametro | Tipo | Obligatorio | Nota |
|---|---|---|---|
| `filtro` | string | si | id o nombre exacto del filtro guardado (listar_filtros_contactos) |
| `linea` | string |  | id, nombre o telefono de la linea (defecto la primera conectada) |
| `plantilla` | string |  | id o nombre de la plantilla WhatsApp (obligatoria en YCloud/Cloud) |
| `texto` | string |  | solo Evolution: mensaje con {nombre} {empresa} {cargo} {ciudad} {correo} |
| `etiqueta` | string |  |  |
| `variables` | object |  | token de la plantilla -> campo del contacto (nombre, empresa, cargo, ciudad, correo, telefono) o texto fijo 'txt:...'. Los tokens con esos nombres se llenan solos. |
| `ventana` | object |  |  |
| `confirmar` | boolean |  | solo si el motor del filtro esta ENCENDIDO: true cuando el usuario aprobo que el cambio aplique ya a envios reales |

### `editar_paso_accion`

Edita un paso de correo o WhatsApp: solo cambia lo que envies (la 'plantilla' de un paso de correo se aplica a todas sus ventanas). Conserva el historial y el no-repetir del dia.

| Parametro | Tipo | Obligatorio | Nota |
|---|---|---|---|
| `paso` | string | si | id del paso (ver_acciones_filtro) |
| `etiqueta` | string |  |  |
| `plantilla` | string |  | correo: plantilla de correo; whatsapp: plantilla WhatsApp |
| `remitente_nombre` | string |  |  |
| `remitente_correo` | string |  |  |
| `responder_a` | string |  |  |
| `linea` | string |  |  |
| `texto` | string |  |  |
| `variables` | object |  | token de la plantilla -> campo del contacto (nombre, empresa, cargo, ciudad, correo, telefono) o texto fijo 'txt:...'. Los tokens con esos nombres se llenan solos. |
| `confirmar` | boolean |  | solo si el motor del filtro esta ENCENDIDO: true cuando el usuario aprobo que el cambio aplique ya a envios reales |

### `ventanas_paso_accion`

REEMPLAZA las ventanas de horario de un paso. Pasa 'ventana_id' en las que quieras conservar (mantienen su historial); las que no esten se borran.

| Parametro | Tipo | Obligatorio | Nota |
|---|---|---|---|
| `paso` | string | si | id del paso (ver_acciones_filtro) |
| `ventanas` | lista de objetos | si |  |
| `ventanas[].ventana_id` | string |  | solo en ventanas_paso_accion: id de una ventana existente para conservar su historial |
| `ventanas[].desde` | string |  | fecha de inicio yyyy-MM-dd (opcional) |
| `ventanas[].hasta` | string |  | fecha de fin yyyy-MM-dd (opcional) |
| `ventanas[].hora_inicio` | string |  | HH:mm en la zona del tenant (defecto 09:00) |
| `ventanas[].hora_fin` | string |  | HH:mm (defecto 18:00) |
| `ventanas[].dias` | lista de integer |  | 1=lunes ... 7=domingo (defecto lunes a viernes) |
| `ventanas[].repetir_cada_min` | integer |  | opcional: cada cuantos minutos vuelve a pasar dentro de la ventana |
| `ventanas[].paquete` | integer |  | maximo de contactos por pasada (defecto 50) |
| `confirmar` | boolean |  | solo si el motor del filtro esta ENCENDIDO: true cuando el usuario aprobo que el cambio aplique ya a envios reales |

### `ordenar_pasos_accion`

Cambia el orden de los pasos del motor del filtro. 'pasos' = TODOS los ids de paso en el orden nuevo.

| Parametro | Tipo | Obligatorio | Nota |
|---|---|---|---|
| `filtro` | string | si | id o nombre exacto del filtro guardado (listar_filtros_contactos) |
| `pasos` | lista de string | si | todos los ids de paso en el orden nuevo |
| `confirmar` | boolean |  | solo si el motor del filtro esta ENCENDIDO: true cuando el usuario aprobo que el cambio aplique ya a envios reales |

### `quitar_paso_accion` (confirmar)

Quita un paso del motor de acciones (su historial de ejecuciones se borra con el).

| Parametro | Tipo | Obligatorio | Nota |
|---|---|---|---|
| `paso` | string | si | id del paso (ver_acciones_filtro) |

## Motor de acciones: encender y apagar

### `encender_acciones_filtro` (confirmar)

Enciende el motor del filtro: desde ese momento envia correos/WhatsApp REALES dentro de las ventanas. Exige confirmar=true (pregunta antes al usuario) y una revision previa sin bloqueos; si hay bloqueos NO enciende y los lista.

| Parametro | Tipo | Obligatorio | Nota |
|---|---|---|---|
| `filtro` | string | si | id o nombre exacto del filtro guardado (listar_filtros_contactos) |
| `confirmar` | boolean | si | true SOLO despues de que el usuario aprobo encender |

### `apagar_acciones_filtro`

Apaga el motor del filtro: deja de enviar y conserva pasos, ventanas e historial.

| Parametro | Tipo | Obligatorio | Nota |
|---|---|---|---|
| `filtro` | string | si | id o nombre exacto del filtro guardado (listar_filtros_contactos) |

## Plantillas de correo

### `listar_plantillas_correo` (lectura)

Lista las plantillas de correo: id, nombre, asunto, activa, estilo y cuantos pasos de motor la usan.

| Parametro | Tipo | Obligatorio | Nota |
|---|---|---|---|
| `incluir_inactivas` | boolean |  | defecto false |

### `ver_plantilla_correo` (lectura)

Lee una plantilla de correo completa (asunto y HTML).

| Parametro | Tipo | Obligatorio | Nota |
|---|---|---|---|
| `plantilla` | string | si | id o nombre de la plantilla de correo (listar_plantillas_correo) |

### `recursos_plantilla_correo` (lectura)

Lo necesario para redactar un correo: variables ({nombre} {empresa} {cargo} {ciudad} {correo} {vendedor} {telefono} {sector} {firma} {enlace_baja}), la marca de la empresa (logo, colores, pie), las imagenes de la galeria y los estilos de diseno.

Sin parametros.

### `verificar_plantilla_correo` (lectura)

Verifica una plantilla guardada ('plantilla') o un borrador (asunto + cuerpo_html): errores (bloquean, p.ej. falta {enlace_baja}) y advertencias de entregabilidad.

| Parametro | Tipo | Obligatorio | Nota |
|---|---|---|---|
| `plantilla` | string |  | id o nombre de la plantilla de correo (listar_plantillas_correo) |
| `asunto` | string |  | asunto con variables {nombre} {empresa}... |
| `preheader` | string |  | texto corto que el buzon muestra junto al asunto (opcional) |
| `cuerpo_html` | string |  | HTML del correo; DEBE llevar {enlace_baja} |
| `estilo` | string |  | clave de estilo de diseno (recursos_plantilla_correo) |

### `vista_previa_plantilla_correo` (lectura)

Renderiza una plantilla guardada o un borrador con datos de ejemplo (asunto y HTML finales) sin enviar nada.

| Parametro | Tipo | Obligatorio | Nota |
|---|---|---|---|
| `plantilla` | string |  | id o nombre de la plantilla de correo (listar_plantillas_correo) |
| `asunto` | string |  | asunto con variables {nombre} {empresa}... |
| `preheader` | string |  | texto corto que el buzon muestra junto al asunto (opcional) |
| `cuerpo_html` | string |  | HTML del correo; DEBE llevar {enlace_baja} |
| `estilo` | string |  | clave de estilo de diseno (recursos_plantilla_correo) |

### `crear_plantilla_correo`

Crea una plantilla de correo ACTIVA. Se verifica antes: si tiene errores (p.ej. sin {enlace_baja}) NO se guarda y se explican. Devuelve 'template_id'.

| Parametro | Tipo | Obligatorio | Nota |
|---|---|---|---|
| `nombre` | string | si |  |
| `asunto` | string | si | asunto con variables {nombre} {empresa}... |
| `preheader` | string |  | texto corto que el buzon muestra junto al asunto (opcional) |
| `cuerpo_html` | string | si | HTML del correo; DEBE llevar {enlace_baja} |
| `estilo` | string |  | clave de estilo de diseno (recursos_plantilla_correo) |

### `editar_plantilla_correo`

Edita una plantilla de correo: lo que no envies se conserva. 'activa' la activa/desactiva. Si la usa un motor ENCENDIDO, el cambio llega a envios reales: exige confirmar=true. Se verifica antes de guardar.

| Parametro | Tipo | Obligatorio | Nota |
|---|---|---|---|
| `plantilla` | string | si | id o nombre de la plantilla de correo (listar_plantillas_correo) |
| `nombre` | string |  |  |
| `activa` | boolean |  |  |
| `asunto` | string |  | asunto con variables {nombre} {empresa}... |
| `preheader` | string |  | texto corto que el buzon muestra junto al asunto (opcional) |
| `cuerpo_html` | string |  | HTML del correo; DEBE llevar {enlace_baja} |
| `estilo` | string |  | clave de estilo de diseno (recursos_plantilla_correo) |
| `confirmar` | boolean |  | solo si el motor del filtro esta ENCENDIDO: true cuando el usuario aprobo que el cambio aplique ya a envios reales |

### `prueba_plantilla_correo` (confirmar)

Envia la plantilla con datos de ejemplo SOLO al correo de tu propio usuario (asunto con [PRUEBA]). Exige confirmar=true.

| Parametro | Tipo | Obligatorio | Nota |
|---|---|---|---|
| `plantilla` | string | si | id o nombre de la plantilla de correo (listar_plantillas_correo) |
| `confirmar` | boolean | si | true para enviar la prueba |

### `archivar_plantilla_correo` (confirmar)

Archiva (desactiva y oculta) una plantilla de correo. Si algun motor de acciones la usa, sus pasos dejaran de enviar: en ese caso exige confirmar=true.

| Parametro | Tipo | Obligatorio | Nota |
|---|---|---|---|
| `plantilla` | string | si | id o nombre de la plantilla de correo (listar_plantillas_correo) |
| `confirmar` | boolean |  |  |

## Plantillas WhatsApp

### `listar_plantillas_whatsapp` (lectura)

Lista las plantillas WhatsApp (HSM): id, nombre, idioma, categoria, estado (Draft/Submitted/Approved/Rejected...), linea, motivo de rechazo y variables.

| Parametro | Tipo | Obligatorio | Nota |
|---|---|---|---|
| `incluir_archivadas` | boolean |  | defecto false |

### `ver_plantilla_whatsapp` (lectura)

Lee una plantilla WhatsApp completa (cuerpo, variables, botones, encabezado, estado, si es editable) con su verificacion contra las reglas de Meta y vista previa.

| Parametro | Tipo | Obligatorio | Nota |
|---|---|---|---|
| `plantilla` | string | si | id o nombre de la plantilla WhatsApp (listar_plantillas_whatsapp); si hay varios idiomas usa el id |

### `contexto_plantillas_whatsapp` (lectura)

Lineas WhatsApp (proveedor, estado, si someten a Meta), variables que el motor llena solo, imagenes de la galeria y reglas clave de Meta. Usala antes de crear una plantilla.

Sin parametros.

### `verificar_plantilla_whatsapp` (lectura)

Verifica contra las reglas de Meta una plantilla guardada ('plantilla') o un borrador (nombre, categoria, cuerpo, variables...). Devuelve errores, advertencias y vista previa.

| Parametro | Tipo | Obligatorio | Nota |
|---|---|---|---|
| `plantilla` | string |  | id o nombre de la plantilla WhatsApp (listar_plantillas_whatsapp); si hay varios idiomas usa el id |
| `nombre` | string |  |  |
| `idioma` | string |  | es, es_CO, en_US... (defecto es) |
| `categoria` | string (Utility / Marketing) |  |  |
| `encabezado` | string |  | encabezado de TEXTO opcional (max 60, sin variables) |
| `cuerpo` | string |  | cuerpo con variables {{nombre_variable}} (max 1024) |
| `pie` | string |  | pie opcional (max 60, sin variables) |
| `imagen_url` | string |  | encabezado de IMAGEN: URL https JPG/PNG de la galeria (contexto_plantillas_whatsapp); cadena vacia la quita |
| `botones` | lista de objetos |  | max 10; omitelo para conservar los actuales; lista vacia los quita |
| `botones[].tipo` | string (respuesta_rapida / sitio_web / llamar) | si |  |
| `botones[].texto` | string | si | max 25, sin variables |
| `botones[].url` | string |  | solo sitio_web: https fija |
| `botones[].telefono` | string |  | solo llamar: +57... |
| `variables` | lista de objetos |  | cada {{variable}} del cuerpo con un ejemplo realista (Meta lo exige) |
| `variables[].token` | string | si |  |
| `variables[].ejemplo` | string | si |  |
| `linea` | string |  | id o nombre de la linea; obligatorio si hay varias |

### `crear_plantilla_whatsapp`

Guarda un BORRADOR de plantilla WhatsApp (no la envia a Meta). 'nombre' en snake_case minusculas. Devuelve 'template_id' y la verificacion. Para que Meta la revise: someter_plantilla_whatsapp.

| Parametro | Tipo | Obligatorio | Nota |
|---|---|---|---|
| `nombre` | string | si | nombre tecnico snake_case en minusculas |
| `idioma` | string |  | es, es_CO, en_US... (defecto es) |
| `categoria` | string (Utility / Marketing) | si |  |
| `encabezado` | string |  | encabezado de TEXTO opcional (max 60, sin variables) |
| `cuerpo` | string | si | cuerpo con variables {{nombre_variable}} (max 1024) |
| `pie` | string |  | pie opcional (max 60, sin variables) |
| `imagen_url` | string |  | encabezado de IMAGEN: URL https JPG/PNG de la galeria (contexto_plantillas_whatsapp); cadena vacia la quita |
| `botones` | lista de objetos |  | max 10; omitelo para conservar los actuales; lista vacia los quita |
| `botones[].tipo` | string (respuesta_rapida / sitio_web / llamar) | si |  |
| `botones[].texto` | string | si | max 25, sin variables |
| `botones[].url` | string |  | solo sitio_web: https fija |
| `botones[].telefono` | string |  | solo llamar: +57... |
| `variables` | lista de objetos | si | cada {{variable}} del cuerpo con un ejemplo realista (Meta lo exige) |
| `variables[].token` | string | si |  |
| `variables[].ejemplo` | string | si |  |
| `linea` | string |  | id o nombre de la linea; obligatorio si hay varias |

### `editar_plantilla_whatsapp`

Edita un borrador (o una rechazada) de plantilla WhatsApp: lo que no envies se conserva. Las aprobadas o en revision no se editan (crea otra).

| Parametro | Tipo | Obligatorio | Nota |
|---|---|---|---|
| `plantilla` | string | si | id o nombre de la plantilla WhatsApp (listar_plantillas_whatsapp); si hay varios idiomas usa el id |
| `nombre` | string |  |  |
| `idioma` | string |  | es, es_CO, en_US... (defecto es) |
| `categoria` | string (Utility / Marketing) |  |  |
| `encabezado` | string |  | encabezado de TEXTO opcional (max 60, sin variables) |
| `cuerpo` | string |  | cuerpo con variables {{nombre_variable}} (max 1024) |
| `pie` | string |  | pie opcional (max 60, sin variables) |
| `imagen_url` | string |  | encabezado de IMAGEN: URL https JPG/PNG de la galeria (contexto_plantillas_whatsapp); cadena vacia la quita |
| `botones` | lista de objetos |  | max 10; omitelo para conservar los actuales; lista vacia los quita |
| `botones[].tipo` | string (respuesta_rapida / sitio_web / llamar) | si |  |
| `botones[].texto` | string | si | max 25, sin variables |
| `botones[].url` | string |  | solo sitio_web: https fija |
| `botones[].telefono` | string |  | solo llamar: +57... |
| `variables` | lista de objetos |  | cada {{variable}} del cuerpo con un ejemplo realista (Meta lo exige) |
| `variables[].token` | string | si |  |
| `variables[].ejemplo` | string | si |  |
| `linea` | string |  | id o nombre de la linea; obligatorio si hay varias |

### `someter_plantilla_whatsapp` (confirmar)

Somete la plantilla a revision de Meta (en lineas YCloud la CREA en la WABA real de la empresa; irreversible). Se niega si la verificacion tiene errores. Exige confirmar=true.

| Parametro | Tipo | Obligatorio | Nota |
|---|---|---|---|
| `plantilla` | string | si | id o nombre de la plantilla WhatsApp (listar_plantillas_whatsapp); si hay varios idiomas usa el id |
| `confirmar` | boolean | si | true SOLO despues de que el usuario aprobo someterla |

### `estado_meta_plantilla_whatsapp`

Consulta YA el estado de aprobacion en Meta (el sistema lo revisa solo cada 10 minutos) y lo actualiza.

| Parametro | Tipo | Obligatorio | Nota |
|---|---|---|---|
| `plantilla` | string | si | id o nombre de la plantilla WhatsApp (listar_plantillas_whatsapp); si hay varios idiomas usa el id |

### `importar_plantillas_whatsapp`

Importa (o actualiza) las plantillas que ya existen en la WABA de una linea YCloud.

| Parametro | Tipo | Obligatorio | Nota |
|---|---|---|---|
| `linea` | string | si | id o nombre de la linea YCloud |

### `prueba_plantilla_whatsapp` (confirmar)

Envia la plantilla (debe estar APROBADA en YCloud) a UN telefono de prueba. Mensaje real: exige confirmar=true.

| Parametro | Tipo | Obligatorio | Nota |
|---|---|---|---|
| `plantilla` | string | si | id o nombre de la plantilla WhatsApp (listar_plantillas_whatsapp); si hay varios idiomas usa el id |
| `telefono` | string | si | telefono destino (10 digitos o +57...) |
| `valores` | lista de string |  | valor de cada variable en orden (defecto: los ejemplos) |
| `confirmar` | boolean | si |  |

### `restaurar_plantilla_whatsapp`

Restaura una plantilla WhatsApp archivada.

| Parametro | Tipo | Obligatorio | Nota |
|---|---|---|---|
| `plantilla` | string | si | id o nombre de la plantilla WhatsApp (listar_plantillas_whatsapp); si hay varios idiomas usa el id |

### `archivar_plantilla_whatsapp` (confirmar)

Archiva una plantilla WhatsApp (deja de ofrecerse y los pasos que la usan dejan de enviar). Si algun motor la usa, exige confirmar=true.

| Parametro | Tipo | Obligatorio | Nota |
|---|---|---|---|
| `plantilla` | string | si | id o nombre de la plantilla WhatsApp (listar_plantillas_whatsapp); si hay varios idiomas usa el id |
| `confirmar` | boolean |  |  |

