# ADR-0229 - Publicar en TikTok desde el Estudio de contenido

- Estado: Aceptado (2026-12-08). Implementado en `feat/marketing-tiktok`, sin deploy.
- Contexto previo: ADR-0217 (Estudio de contenido, cola por canal), ADR-0227 (Facebook e Instagram: conexion por
  empresa, ritmo humano, pausa, revision de salud).

## Contexto

Despues de Facebook e Instagram, el usuario quiere que cada empresa conecte su cuenta de TikTok y que ECOREX suba
publicaciones desde la misma cola, con los mismos controles.

Hechos de TikTok verificados en developers.tiktok.com (2026-12-08):

- Login Kit (Web): `https://www.tiktok.com/v2/auth/authorize/` con `client_key`, `scope`, `redirect_uri` (https,
  registrada), `state`, `response_type=code`. Sin PKCE en web. Canje y renovacion en
  `POST https://open.tiktokapis.com/v2/oauth/token/` (form). Token de acceso de **2 h**; refresh token de **180
  dias** que **rota** en cada renovacion.
- Permisos: `user.info.basic`, `video.publish` (publicacion directa), `video.upload` (borradores).
- Content Posting API v2: `creator_info/query` (obligatorio antes de publicar: nombre, privacidades permitidas,
  interacciones apagadas, duracion maxima), `video/init` (directo) o `inbox/video/init` (borrador) con
  `FILE_UPLOAD` (trozos de 5-64 MB, ultimo hasta 128 MB; menos de 64 MB va en uno) o `PULL_FROM_URL` (exige
  verificar dominio o prefijo de URL); fotos por `content/init` (`media_type=PHOTO`, solo `PULL_FROM_URL`, 1-35
  JPEG/WebP de hasta 20 MB); estado por `status/fetch` (`PUBLISH_COMPLETE`, `SEND_TO_USER_INBOX`, `FAILED` +
  `fail_reason`).
- App sin auditar: solo `SELF_ONLY`, cuentas privadas, maximo 5 cuentas que publican por dia. Tope por creador de
  ~15 publicaciones diarias por API. La auditoria exige una pantalla con: nombre del creador, privacidad elegida
  por el usuario **sin valor por defecto**, interacciones apagadas por defecto, divulgacion comercial (marca
  propia / contenido de marca, este ultimo no puede ser privado) y el texto de aceptacion de la Confirmacion de uso
  de musica.

## Decision

1. **Solo boton OAuth** ("Conectar con TikTok") con la app de TikTok de la plataforma (`TikTokAppConfig`: Client
   Key, Client Secret cifrado, marca de auditada, habilitado; singleton global en `/tiktok-app`, auditado). No hay
   token manual: el token vence en 2 h y renovarlo requiere el Client Secret, asi que pegarlo no serviria.
2. **Cuenta por empresa** (`MarketingTikTokConnection`, una por open_id): tokens de acceso y refresh **cifrados**
   (ISecretProtector); reconectar actualiza la fila y despausa. `ResolverAsync` renueva el acceso si le quedan
   menos de 5 min y guarda el refresh nuevo de inmediato (concurrencia optimista: si otro proceso renovo, usa el
   suyo). Desconectar revoca en TikTok (mejor esfuerzo), borra los tokens y hace soft-delete.
3. **Mismos controles que Meta**: ritmo humano por cuenta (`MetaPacing` reutilizado: tope diario 3, 45 min de
   separacion con variacion, franja 07:00-21:00 en la zona del tenant), pausa manual o automatica ante errores
   bloqueantes con aviso a Owner/Admin, reintento con espera creciente ante transitorios (max 3), revision humana
   de promesas de salud. Clasificacion en `TikTokErrorPolicy` (codigos de texto de TikTok).
4. **Opciones por publicacion** (`TikTokOpciones`, JSON en `MarketingPublication.OpcionesCanal`): privacidad,
   comentarios, duo, stitch, divulgacion comercial (marca propia / contenido de marca), contenido generado con IA y
   modo **directo** o **borrador** (la pieza llega a la bandeja del creador y la publica el desde la app). La
   pantalla de publicar cumple las reglas de la auditoria y consulta `creator_info` en vivo al mostrarse.
5. **Publicador** (`TikTokPublisher`): `creator_info` antes de cada publicacion (cuenta habilitada, privacidad aun
   permitida, interacciones apagadas por la cuenta se envian apagadas). Video por **FILE_UPLOAD**: ECOREX sube los
   bytes por trozos, sin depender de que TikTok descargue de nuestro dominio. Fotos por **PULL_FROM_URL** desde la
   ruta publica `/mk/` (hay que verificar ese prefijo en la app de TikTok). Sondeo de estado cada 10 s hasta ~4
   min; si TikTok sigue procesando se da por enviada con nota (no se repite para no duplicar). Enlace publico
   aproximado `https://www.tiktok.com/@usuario/video|photo/{id}` cuando TikTok entrega el id (TikTok no documenta
   como armarlo). Simulacro: anota las llamadas sin tokens y no sube nada.
6. **Migracion dual** `AddMarketingTikTok` (solo ADD): tablas `marketing_tik_tok_connections` y
   `tik_tok_app_configs`; columnas `tik_tok_connection_id` y `opciones_canal` en `marketing_publications`.

## Consecuencias

- Mientras la app no este auditada por TikTok, las publicaciones directas salen privadas ("Solo yo") y la cuenta
  debe estar en modo privado; el modo borrador si sirve para publicar en publico (lo termina el creador). La
  auditoria se pide en el portal de TikTok for Developers y es un tramite fuera del codigo.
- El Client Secret y los tokens nunca salen de la capa de aplicacion ni aparecen en logs (traza opcional
  `ECOREX_TIKTOK_TRACE=1` con tokens redactados).
- El ritmo de TikTok usa un solo tope diario (TikTok no tiene historias por API).
- Pendiente para una fase posterior: webhooks de TikTok (`post.publish.*`) para confirmar publicaciones lentas,
  lectura de `share_url` (scope `video.list`) para el enlace oficial, y portada elegida del video.
