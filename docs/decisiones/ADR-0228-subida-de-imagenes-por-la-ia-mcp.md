# ADR-0228: Subida de imagenes y videos por la IA (enlace de subida + copiar a la galeria)

- Estado: Aceptado
- Fecha: 2026-12-08
- Modulo: MCP de tableros (ADR-0159) + Galeria de plantillas (ADR-0177) + Estudio de contenido (ADR-0217)
- Relacionados: ADR-0214 (MCP de marketing / plantillas), ADR-0204 y ADR-0211 (guia del MCP como cerebro),
  ADR-0175 (token con proposito propio de Data Protection), ADR-0158 D7 (tope por IP de enlaces publicos),
  regla 1 (multi-tenant), regla 6 (secretos)

## Contexto

Las IA conectadas por MCP ya editan plantillas de correo, plantillas de WhatsApp y piezas del Estudio de contenido,
pero se quedaban sin salida cuando hacia falta una imagen nueva:

- El protocolo MCP solo transporta JSON; no hay forma estandar de mandar un archivo del cliente al servidor.
- Una IA de chat (Claude.ai, ChatGPT) solo VE la foto que el usuario le pega: no tiene los bytes para reenviarlos, y
  su entorno de codigo, cuando existe, normalmente no tiene salida a internet.
- Mandar base64 dentro del JSON no sirve: 1 MB son ~1,4 millones de caracteres en el contexto y el modelo los copia mal.
- Hoy el Estudio solo subia por URL https publica y las plantillas solo elegian de la galeria existente (si estaba
  vacia, el sistema le decia a la IA que le pidiera al usuario subirla en la pantalla).

## Decision

1. **Enlace de subida** (`solicitar_subida`): la IA pide un enlace temporal a un DESTINO (`galeria_plantillas` o
   `biblioteca_estudio`). El mismo token sirve para dos caminos:
   - la PERSONA abre `/subir/{token}` (pagina Blazor anonima, celular o computador) y elige o toma la foto;
   - un AGENTE con codigo e internet hace `PUT /api/subir/{token}` (binario; nombre en `?nombre=` o `X-File-Name`) o
     `POST` multipart, sin que los bytes pasen por el modelo.
   `estado_subida(enlace_id)` devuelve lo subido (id, URL publica de la galeria, dimensiones) para seguir.
2. **Token sin fila en BD**: el ticket (id, tenant, usuario, destino, campana, descripcion, tope de archivos,
   vencimiento) va cifrado con Data Protection y proposito propio `Ecorex.UploadTicket.v1` (no descifra ningun otro
   token). Vence (30 min por defecto, max 120) y acepta pocos archivos (5 por defecto, max 10). Las subidas quedan
   marcadas en el gestor de archivos con `Ref2 = subida:{id}`, que sirve para contar el tope y para el estado. Asi no
   hay migracion ni tabla nueva; a cambio el enlace no se puede revocar antes de vencer (por eso es corto y acotado).
3. **Aislamiento**: descifrar el token es la UNICA operacion sin tenant; la pagina y el endpoint fijan el tenant del
   ticket con `AmbientTenantContext.Begin` (y un scope DI propio en el endpoint) y el filtro global aisla lo demas. El
   servicio rechaza el token si el tenant activo no es el del ticket. La subida queda a nombre del usuario que pidio el
   enlace y se audita (`medios.enlace.subir`, reason `enlace-subida`).
4. **Mismas validaciones que la pantalla**: la galeria valida PNG/JPG/GIF por su firma y 3 MB; la biblioteca, imagenes
   (20 MB) y videos (500 MB) por contenido/extension. `ITemplateGalleryService.UploadAsync` e
   `IMarketingService.SubirMedioAsync` reciben un `fileRef2` opcional (cambio compatible).
5. **`copiar_a_galeria`**: guarda en el destino un archivo que YA existe sin pasar los bytes por la IA: `url` (https,
   descargador blindado anti-SSRF del Estudio), `adjunto_tarea` (con la visibilidad de la tarea; incluye soportes que
   llegaron por WhatsApp), `mensaje_whatsapp` (permiso de conversaciones), `medio_estudio` e `imagen_galeria` (puente
   entre la biblioteca y la galeria). Solo lee rutas internas conocidas (`/archivo/{id}`, `/i/{id}`, `/uploads/...` sin
   `..`) y siempre por el gestor de archivos tenant-scoped.
6. **Permisos**: el destino exige Crear en `plantillas-correo` o `plantillas-whatsapp` (galeria) o en `marketing`
   (biblioteca); copiar exige ademas Ver el origen. `estado_subida` filtra lo que el usuario no puede ver.
7. **Tope por IP**: `/subir` y `/api/subir` entran al limitador global (30 por minuto por IP, particion propia).
8. **Descubrible por la IA**: instrucciones del servidor MCP, descripciones de `estudio_subir_medio` y de los
   contextos de plantillas (`subir_imagenes`), y notas del cerebro: R12 (guia general) y MK12 (marketing).

## Consecuencias

- Las IA de chat resuelven con un clic del usuario; los agentes con codigo suben solos; lo que ya esta en ECOREX se
  copia sin intervencion.
- No hay migracion. El enlace no se revoca antes de vencer: mitigado con vencimiento corto, tope de archivos, destino
  unico y tope por IP.
- El proxy delante del servidor debe permitir cuerpos grandes en `/api/subir` si se quieren subir videos grandes por
  el API (la pagina usa el circuito de Blazor).
- Pendiente opcional (fase 2): `generar_imagen` con el AI Gateway (crear imagenes en el servidor), con AiUsageLog y
  cupos del plan.
