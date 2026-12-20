# ADR-0255 - TikTok con la API para negocios (cuentas de empresa)

- Estado: Aceptado (2026-12-17). Implementado en `feat/marketing-tiktok-business`, sin deploy.
- Contexto previo: ADR-0229 (TikTok con Login Kit + Content Posting API de developers.tiktok.com).

## Contexto

Para configurar TikTok en produccion, el usuario ya tenia una app **aprobada** en TikTok API for Business
(business-api.tiktok.com, "LEAD_MANAGER"). Esa app ya tiene los permisos de cuenta que hacen falta (`video.publish`,
`video.upload`, `user.info.basic`, `user.info.username`) y la usan otros sistemas de BITCODE. Crear una app nueva en
developers.tiktok.com obligaba a esperar la auditoria de TikTok (mientras tanto solo se publica en privado o en
borradores).

La app de negocios no sirve tal cual con ADR-0229: el boton de autorizacion es el mismo
(`https://www.tiktok.com/v2/auth/authorize` con `client_key` = App ID), pero el canje y la publicacion van a otro
servidor con otro formato.

Hechos verificados en la documentacion de TikTok API for Business v1.3 (2026-12-17):

- Canje: `POST /open_api/v1.3/tt_user/oauth2/token/` (JSON: `client_id`, `client_secret`,
  `grant_type=authorization_code`, `auth_code`, `redirect_uri`). Responde `data.access_token` (24 h),
  `data.refresh_token` (1 ano), `data.open_id`, `data.scope`. Renovacion `tt_user/oauth2/refresh_token/` y
  revocacion `tt_user/oauth2/revoke/`.
- Las respuestas son `{"code":0,"message":"OK","data":{...}}`; un error trae `code` distinto de 0 (con HTTP 200).
  Codigos: 40001 sin permiso, 40100/40016/40132/40133 demasiadas llamadas, 40102/40104/40105/40106 acceso
  vencido/vacio/invalido, 40103/40107 renovacion vencida/invalida, 5xxxx error del sistema.
- El token va en el encabezado `Access-Token`. `business_id` = `open_id`.
- `GET /business/get/` (perfil: display_name, profile_image, username), `GET /business/video/settings/` (los mismos
  campos que creator_info: privacidades, interacciones apagadas, duracion maxima).
- `POST /business/video/publish/` (`business_id`, `video_url`, `post_info` con caption, is_brand_organic,
  is_branded_content, disable_comment/duet/stitch, is_ai_generated, upload_to_draft). **No recibe privacidad**:
  el video sale publico salvo como borrador. Tope: 15 videos por dia por cuenta.
- `POST /business/photo/publish/` (`photo_images` 1-35 JPG/WebP, `post_info` con privacy_level obligatorio,
  title, caption, is_draft...).
- Ambos devuelven `share_id`; `GET /business/publish/status/?business_id&publish_id` da `PROCESSING_DOWNLOAD`,
  `PUBLISH_COMPLETE` (+ `post_ids`, hasta 3 min despues), `SEND_TO_USER_INBOX` o `FAILED` (+ `reason`).
- Videos y fotos solo desde **URL verificadas**. Prefijo: `POST /business/property/add/` (App ID + Secret,
  `property_type=2`, `url`) devuelve `file_name` y `signature`; se sirve un archivo con ese nombre y ese contenido
  bajo el prefijo y `POST /business/property/verify/` confirma (`property_status=1`).

## Decision

1. La app de la plataforma (`TikTokAppConfig`) tiene un interruptor **"Es una app de TikTok API for Business"**
   (`ApiNegocios`). Con el, el mismo boton "Conectar con TikTok" pide los permisos de negocios y el servicio de
   conexiones canjea, renueva, lee el perfil, consulta la cuenta y revoca contra business-api.tiktok.com. Sin el,
   todo sigue igual que ADR-0229. Un solo modo a la vez: al cambiar de app las empresas reconectan.
2. El publicador tiene un camino propio para negocios: video y fotos por la URL publica `/mk/` (no hay subida por
   trozos), privacidad solo en fotos, borradores con `upload_to_draft`/`is_draft`, sondeo de `publish/status`.
   Un video con privacidad distinta de "Todos" se rechaza antes de llamar a TikTok (la pantalla y el MCP lo
   explican) para no publicar en publico algo que el usuario quiso privado.
3. **Verificacion del dominio desde ECOREX**: el Super Admin pulsa "Verificar el prefijo /mk/"; ECOREX registra el
   prefijo con la API, guarda `file_name` y `signature` en `TikTokAppConfig` (no son secretos: TikTok los lee
   publicamente), los sirve en `GET /mk/{file_name}` (solo un nombre `.txt` simple, el registrado) y pide la
   verificacion. No hace falta tocar el DNS.
4. Errores numericos en `TikTokErrorPolicy`: acceso/permiso/app bloqueada = Bloqueante (pausa la cuenta);
   limite de llamadas y 5xxxx = Transitorio; el resto = Contenido.
5. El cliente HTTP admite el host `business-api.tiktok.com` ademas de `*.tiktokapis.com` (el token no sale a otro
   host) y la traza redacta tambien `secret`.

## Consecuencias

- Migracion `AddTikTokBusinessApi` (solo agrega columnas a `tik_tok_app_configs`: `api_negocios`,
  `propiedad_url`, `propiedad_archivo`, `propiedad_firma`, `propiedad_verificada`). Nada cambia para la app de
  developers ya configurada.
- La cuenta que se conecta debe ser de empresa en TikTok. En negocios no hay "app auditada": la pantalla no muestra
  ese aviso.
- Pendiente verificar en vivo con la cuenta real: el formato exacto del archivo de firma y que `business/get`
  devuelva `username` (si no, el enlace a la publicacion no se arma y la publicacion igual sale).

## Adenda 2026-12-20: cifras de lo publicado (vistas, me gusta, comentarios)

Verificado en vivo: app configurada, prefijo `/mk/` verificado y cuenta conectada en BITCODE. Faltaban las cifras:
la cola publicaba pero ECOREX no mostraba las vistas.

- El boton pide tambien el permiso `video.list` (la app LEAD_MANAGER ya lo tiene activo en "TikTok accounts").
  Las cuentas conectadas antes deben **reconectarse** para darlo; el Diagnostico avisa si falta.
- `MarketingInsightsService` (el mismo worker y boton "Actualizar" de Meta) consulta tambien TikTok:
  `GET /business/video/list/` con `fields` (item_id, create_time, video_views, likes, comments, shares, favorites,
  reach) y `filters.video_ids`. Developers: `POST /v2/video/query/` (solo si la cuenta tiene `video.list`).
- TikTok no siempre da el id de la publicacion al publicar (solo el id de envio). Se pide a `publish/status` y, en
  negocios, si aun no esta, se busca entre las ultimas 20 publicaciones de la cuenta la que salio con menos de 30
  minutos de diferencia (sin repetir ids de otras publicaciones). Lo hallado se guarda en `ExternalIds` y en el
  enlace.
- TikTok entrega estas cifras con **24 a 48 horas de retraso** (TikTok Studio las muestra antes) y solo de
  publicaciones publicas; la tabla lo explica debajo de la cifra.
- Sin migracion: se reusa `marketing_publication_stats` (Favoritos de TikTok van en la columna de guardados).
