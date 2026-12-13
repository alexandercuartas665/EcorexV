# ADR-0227 - Publicar en Facebook e Instagram desde el Estudio de contenido

- Estado: Aceptado (2026-12-07). Olas 1 (conexion), 2 (Facebook) y 3 (Instagram) implementadas en `feat/marketing-meta`, sin deploy.
- Contexto previo: ADR-0217 (Estudio de contenido, cola de publicacion por canal), ADR-0219 (vistas de estados).

## Contexto

El Estudio de contenido publica solo estados de WhatsApp. El usuario quiere que cada empresa (tenant) conecte su
pagina de Facebook y su Instagram profesional, y que ECOREX publique desde la misma cola, con los controles del
encargo de possodigital: ritmo humano, pausa ante bloqueos y revision humana de promesas de salud.

Hechos de Meta verificados en la documentacion de la Graph API v27.0 (2026-12-07):

- Facebook: `/{page}/feed`, `/{page}/photos` (max 4 MB, `published=false` para foto oculta), varias fotos con
  `attached_media`, `/{page}/videos`, historias `photo_stories` y `video_stories` (3 fases), `permalink_url`.
- Instagram: contenedor `/{ig}/media` y luego `/{ig}/media_publish`; solo JPEG (8 MB); carrusel hasta 20; Reels
  con sondeo de `status_code`; historias; tope ~50 publicaciones por API en 24 h (`content_publishing_limit`).
- `appsecret_proof` = HMAC-SHA256(clave = app secret, mensaje = token) en hexadecimal.
- Con la app en modo Desarrollo solo conectan las personas con rol en la app; clientes externos requieren App
  Review y verificacion del negocio.

## Decision

1. **Dos formas de conectar**, ambas por empresa:
   - Boton "Conectar con Facebook" con la app de Meta de la plataforma (Facebook Login for Business). La app
     (App ID, App Secret cifrado, config_id, version) la configura el Super Admin en `/meta-app` (`MetaAppConfig`,
     singleton global, auditado).
   - Token pegado a mano (Usuario del sistema, token de usuario o de pagina, opcionalmente con App ID/Secret de
     una app propia del cliente). Funciona sin App Review.
2. **Tokens cifrados por empresa** (`MarketingMetaConnection`, ISecretProtector). Se guarda el token DE LA PAGINA
   cuando Meta lo devuelve. Ningun DTO ni URL lleva tokens: tras el OAuth las paginas candidatas quedan en memoria
   10 min bajo un nonce ligado a tenant + usuario; el `state` va firmado (DataProtection, 10 min) y el nonce
   tambien en cookie HttpOnly.
3. **Diagnostico** (pagina, debug_token, permisos, Instagram y su cupo) y **prueba oculta** (foto
   `published=false` que se borra enseguida) sin publicar nada visible.
4. **Ritmo humano configurable por pagina** (`MetaPacing`, reglas puras): tope diario por red (3 muro / 5
   historias), separacion minima entre publicaciones de la pagina (45 min) con variacion al azar (0-10 min) y
   franja horaria en la zona del tenant (07:00-21:00). La cola reprograma, no falla.
5. **Pausa por conexion**: manual o automatica ante errores bloqueantes de Meta (368, 190, 102, 10, 200-299), con
   aviso in-app a los Owner/Admin del tenant. Reconectar despausa. Desconectar es soft-delete y borra el token.
6. **Errores** (`MetaErrorPolicy`): transitorios (1, 2, 4, 17, 32, 341, 613, 9007, 80001, red/5xx) se reintentan a los
   2 y 4 minutos y fallan al tercer intento; 506 (duplicado) falla sin reintento; el resto falla solo esa publicacion.
7. **Revision humana de promesas de salud** (apagable por pagina, `MarketingRules.DetectarPromesasSalud`): la
   publicacion nace en `RequiereRevision`, la cola no la toma hasta "Aprobar"; "Descartar" la cancela.
8. **Publicadores**: `FacebookPagePublisher` (feed, foto, varias fotos con attached_media, video por file_url,
   historias de foto y de video en 3 fases) e `InstagramPublisher` (imagen, carrusel, video/Reel con sondeo de
   `status_code`, historias, cupo de 24 h). Ambos guardan el permalink y admiten **simulacro** (arman las llamadas
   sin enviarlas). El token solo viaja a hosts https de Meta.

## Consecuencias

- Migracion dual `AddMarketingMetaChannels` (solo ADD): tablas `marketing_meta_connections` y `meta_app_configs`;
  columnas `meta_connection_id`, `formato`, `permalink` en `marketing_publications`.
- Cliente `IMetaGraphClient` (typed HttpClient que no lanza; traza opcional `ECOREX_META_TRACE=1` con redaccion).
- Pendiente fuera del codigo: App Review + verificacion del negocio para que clientes externos usen el boton.
- Riesgos: Meta no garantiza la vigencia del token de pagina obtenido por OAuth (se guarda el vencimiento de
  debug_token y se muestra); videos grandes por `file_url` pueden requerir subida reanudable mas adelante;
  Instagram rechaza PNG (se avisa; la conversion automatica queda para despues).

## Ampliacion 2026-12-10: cifras de lo publicado

- **Que**: vistas, personas alcanzadas, me gusta, comentarios, compartidos y guardados de cada publicacion de Facebook e
  Instagram (`MarketingInsightsService`, tabla `marketing_publication_stats`, migracion dual `AddMarketingPublicationStats`).
  Son totales: Meta no dice quien vio (a diferencia de los estados de WhatsApp, ADR-0219).
- **Cuando**: el worker de marketing cada 5 minutos, segun la edad de la publicacion (2 dias: cada 30 min; una semana: cada
  6 h; hasta un mes: diario) y el boton "Actualizar" de Publicaciones (no repite lo consultado hace menos de un minuto).
- **Metricas** (Graph API v27): Instagram `views,reach,shares,saved` + `like_count,comments_count`; Facebook
  `post_media_view,post_total_media_view_unique` + reactions/comments/shares. `post_impressions*` ya no existe.
- **Permisos nuevos**: `instagram_manage_insights`, `read_insights` y `pages_read_user_content`. Sin ellos se publica igual y la
  pantalla dice cual falta. Un error de cifras NUNCA pausa la pagina.
- **Limites de Meta**: hasta 48 h de demora; Facebook solo da vistas a paginas con 100 o mas me gusta; las historias de
  Instagram dan cifras 24 horas y con 5 espectadores o mas. Las historias de Facebook y TikTok no se consultan.
