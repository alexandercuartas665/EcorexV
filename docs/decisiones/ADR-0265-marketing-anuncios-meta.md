# ADR-0265 - Publicidad pagada en Meta desde el Estudio de contenido ("Promocionar")

- Estado: Aceptado (2026-12-26). Implementado en `feat/marketing-anuncios-meta`, sin deploy. Lleva migracion dual
  `AddMarketingAds` (solo agrega tablas).
- Contexto previo: ADR-0217 (Estudio de contenido), ADR-0227 (paginas de Facebook + Instagram por empresa),
  ADR-0214 (MCP de marketing).

## Contexto

El Estudio de contenido ya publica gratis en Facebook, Instagram, TikTok y estados de WhatsApp, y trae vistas y
reacciones. El usuario pidio poder **pagar para promocionar** lo publicado sin salir de ECOREX. Se decidio empezar por
Meta (Facebook + Instagram); despues vienen los formularios de clientes potenciales hacia el Directorio, clic a
WhatsApp y TikTok (Spark Ads).

Hechos de la Marketing API de Meta (documentacion v27.0, verificados 2026-12-26):

- Flujo: `POST act_{id}/campaigns` -> `act_{id}/adsets` -> `act_{id}/adcreatives` -> `act_{id}/ads`. Objetivos ODAX
  (`OUTCOME_AWARENESS`, `OUTCOME_ENGAGEMENT`, `OUTCOME_TRAFFIC`...). `special_ad_categories` es obligatorio (`[]`).
- Presupuesto (`daily_budget` / `lifetime_budget`) en unidades menores de la moneda de la cuenta; las monedas sin
  centavos (COP, CLP, JPY...) van tal cual.
- Creativo de un post existente: Facebook `object_story_id` = `{page}_{post}`; Instagram `source_instagram_media_id`
  + `instagram_user_id` (+ `object_id` de la pagina). **El de Instagram no esta probado con una cuenta real.**
- Estado del anuncio: `effective_status` (PENDING_REVIEW, ACTIVE, DISAPPROVED, PAUSED, CAMPAIGN_PAUSED,
  PENDING_BILLING_INFO, WITH_ISSUES...) y `ad_review_feedback` (motivo de rechazo). Cifras: `{campaign}/insights`.
- Permisos: `ads_management`, `ads_read`, `pages_manage_ads`. Con "Limited access" (por defecto) solo funciona si
  quien conecta es admin de la app y de la cuenta publicitaria; para clientes externos hace falta App Review y
  "Full access". Error 270 = la app no tiene acceso a la Marketing API.

## Decision

1. **Cuenta publicitaria por empresa** (`MarketingAdAccount`): se conecta con el mismo boton de Facebook (pidiendo
   ademas los permisos de anuncios; la pantalla de eleccion lista paginas y cuentas publicitarias) o con un token
   manual (recomendado: Usuario del sistema, no vence). El token se guarda cifrado; nunca llega a la UI ni a logs.
   Diagnostico: estado de la cuenta, moneda y minimo diario, medio de pago, vencimiento y permisos del token, y una
   lectura real de campanas para confirmar acceso a la Marketing API.
2. **Controles de gasto de la empresa** por cuenta: maximo por dia en una promocion y maximo del mes. Si el gasto del
   mes (cifras de Meta) llega al tope, el worker pausa la cuenta en ECOREX, pausa en Meta las promociones activas y
   avisa a los administradores. Lo mismo si Meta deshabilita la cuenta o un error bloqueante (token, permisos).
   Sin medio de pago es solo **aviso** (la API no siempre expone el medio de pago del negocio).
3. **Promocion = todo en pausa primero.** "Promocionar" valida (publicacion de FB/IG publicada, no historia; trafico
   solo si hay enlace; fechas; minimo de Meta; topes; publico), permite **Simular** (muestra las 4 llamadas sin
   token) y crea campana, conjunto, creativo y anuncio con `status=PAUSED`, guardando cada id apenas llega: si falla a
   mitad, el reintento sigue desde ahi. Queda "Por aprobar".
4. **Aprobar y activar** es una accion aparte, con resumen del gasto maximo y casilla "Entiendo que Meta cobrara",
   auditada (`meta-ad.approve`). Activa anuncio -> conjunto -> campana (la campana al final: es el interruptor que
   empieza a gastar). Reanudar exige lo mismo.
   **Permiso**: no hay acciones de modulo personalizadas, asi que aprobar/reanudar exige `marketing:Delete` (el
   permiso mas alto del Estudio); crear, pausar y finalizar exigen `marketing:Edit`.
5. **Finalizar** = pausa + archivar en Meta (nunca se borra). **Descartar** solo antes de activar (soft-delete y
   archivado de lo creado en Meta).
6. **Sincronizacion** cada 30 min en `MarketingPublishWorker` (bloque de cifras): estado efectivo, motivo de rechazo,
   cifras totales y del mes (`MarketingAdStats`), revision de la cuenta y del tope. Boton "Actualizar" en la pestana.
7. ECOREX **no maneja dinero**: Meta cobra a la cuenta publicitaria de la empresa.

## Consecuencias

- UI: pestana nueva **Anuncios** (tarjetas con gasto, alcance, clics, resultados, costo por resultado y barra de gasto),
  boton **Promocionar** en Publicaciones, y tarjetas de cuenta publicitaria en Conexiones ("Conectar red" ->
  "Cuenta publicitaria de Meta" / "con token").
- Para usarlo en produccion el usuario debe agregar los permisos de anuncios a la app de Meta (y al `config_id` si se
  usa Facebook Login for Business). Para clientes externos: App Review + Full access.
- Las pruebas E2E crean todo en pausa. Activar una campana real (gasta dinero) requiere el OK explicito del usuario
  y un monto acordado.
- Pendiente: probar el creativo de Instagram con una cuenta real; clientes potenciales (`leads_retrieval`), clic a
  WhatsApp y TikTok Spark Ads quedan para ADRs siguientes.
