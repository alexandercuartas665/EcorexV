# ADR-0217: Marketing - Estudio de contenido (biblioteca, piezas, campanas y publicacion programada)

**Status:** Accepted
**Date:** 2026-12-01
**Deciders:** Alexander Cuartas (usuario), ECOREX.call_center

## Context

El usuario pidio un modulo para tener "todo lo de marketing": los posts y las imagenes/videos que sube,
saber que material esta en desarrollo y cual esta listo, y programar cuando se publica cada pieza en redes
sociales y en estados de WhatsApp. No existia nada parecido: la galeria de plantillas (ADR-0177) solo guarda
imagenes para correos y el motor de acciones por filtro envia mensajes 1:1, no publicaciones.

Decisiones del usuario (2026-12-01):
- Redes: a la larga todas (estados de WhatsApp, Facebook + Instagram, LinkedIn, TikTok). Primero: el modulo
  base + estados de WhatsApp.
- Estados de WhatsApp desde una linea **Evolution** existente (Meta Cloud, YCloud y Gupshup NO permiten publicar
  estados; solo la API no oficial de WhatsApp Web que expone Evolution).
- Estados de la pieza SIN etapa de revision: Idea -> En desarrollo -> Listo -> Programado -> Publicado
  (+ Archivado).

## Decision

1. **Menu** Negocio > "Estudio de contenido" (ruta `marketing`, permisos `Perm:marketing:*`), debajo de
   "Cargador de contactos" (backfill idempotente `EnsureMarketingMenuItemAsync`). Una pantalla con pestanas:
   Piezas (tablero con arrastrar y soltar), Biblioteca, Calendario (mes, zona del tenant), Campanas y
   Publicaciones (cola).
2. **Modelo** (migracion dual `AddMarketingEstudio`, solo tablas nuevas):
   - `MarketingCampaign` (nombre, objetivo, color, fechas) - borrado logico.
   - `MarketingAsset` (imagen/video sobre `StoredFile`, modulo `marketing`; dimensiones, etiquetas, campana) -
     borrado logico; el binario se conserva para no romper lo ya publicado.
   - `MarketingPost` (titulo, texto, hashtags, enlace, estado, campana, responsable, fecha objetivo, color de
     fondo para estado de solo texto) - borrado logico + `Version` (concurrencia optimista, regla 8).
   - `MarketingPostAsset` (medios en orden; carrusel).
   - `MarketingPublication` (pieza x canal x fecha UTC; estado Programada/Publicando/Publicada/Fallida/Cancelada,
     intentos, `PartesPublicadas`, ids externos, error) - `Version`.
   - `MarketingPostEvent` (bitacora append-only de la pieza).
3. **Reglas** (`MarketingRules`, puras): movimientos manuales solo entre Idea/En desarrollo/Listo/Archivado;
   Programado y Publicado los pone el sistema (o "Marcar como publicada" para lo publicado a mano en otra red);
   solo una pieza en **Listo** se programa. El estado de la pieza se deriva de su cola: algo pendiente o
   fallido = Programado (con bandera roja), todo salio = Publicado, todo cancelado = vuelve a Listo.
4. **Publicacion por canal** con estrategia `IMarketingChannelPublisher` (una implementacion por red). La cola
   (`MarketingPublishService` + `MarketingPublishWorker`, cada minuto, barrido de plataforma solo de ids y trabajo
   con `AmbientTenantContext`):
   - toma la publicacion (Programada -> Publicando) con concurrencia optimista antes de llamar al canal;
   - avanza parte por parte; al reintentar continua desde `PartesPublicadas` sin repetir lo ya publicado;
   - una publicacion colgada en Publicando > 15 min pasa a Fallida y NO se reintenta sola (evita estados
     duplicados: el usuario revisa el canal y decide).
5. **Estados de WhatsApp** (`WhatsAppStatusPublisher`): mismo payload probado de la tool MCP `publicar_estado`
   (`POST /message/sendStatus/{instance}`, para todos los contactos) via `IWhatsAppConnectorService.EvolutionCallAsync`
   (no toca la logica compartida de lineas). Texto solo = estado de texto con color de fondo; con medios, cada
   imagen (JPG/PNG) o video (MP4) sale como estado aparte en orden y el texto va como pie del primero. Evolution
   DESCARGA el medio por URL (un data: URI no adjunta el medio), asi que cada medio se expone por la ruta
   publica anonima `/mk/{archivo}` (solo modulo `marketing`, llave Guid no adivinable, rangos HTTP) con
   `ECOREX_PUBLIC_BASE_URL`, que debe ser https publica.
6. **Medios**: imagenes validadas por contenido (PNG/JPEG/GIF/WEBP, hasta 20 MB, dimensiones leidas); videos por
   stream sin cargarlos en memoria (MP4/M4V/MOV/WEBM, hasta 500 MB). Dentro de la app se ven por
   `/marketing/medio/{archivo}` (sesion + permiso Ver, rangos). `IFileStorageService` gana
   `OpenReadPublicAsync` (lectura publica por stream acotada a un modulo).
7. **Worker en desarrollo**: corre con los demas workers; con `ECOREX_DISABLE_WORKERS=true` se habilita SOLO
   este con `ECOREX_ENABLE_MARKETING_WORKER=true`.

## Consequences

- Facebook, Instagram, LinkedIn y TikTok se agregan como nuevos `IMarketingChannelPublisher` + conexion de
  cuenta (OAuth, token cifrado) sin tocar la cola ni el tablero; hoy aparecen como "proximamente". Cada uno exige
  una app aprobada por la plataforma (revision de Meta, socios de LinkedIn, auditoria de TikTok).
- El estado de WhatsApp usa la API no oficial (Evolution/Baileys): se recomienda un numero dedicado; WhatsApp
  puede restringir numeros que publican masivamente.
- En local (base `http://localhost`) un estado con medios falla con un error claro; el de solo texto si saldria:
  las pruebas reales se hacen con OK del usuario sobre una linea suya.
- Sin RLS por tabla nueva (igual que los modulos recientes): el aislamiento va por el filtro global; prueba de
  aislamiento en `MarketingModuleTests` (matriz dual).

## Addendum: MCP del Estudio de contenido (2026-12-01)

Se expone el modulo por el servidor MCP personal de tableros (ADR-0159), como un grupo de herramientas nuevo
(`estudio_*`, partial `TableroMcpToolset.MarketingEstudio.cs`), para que una IA o un script operen el Estudio sin
abrir la pantalla. Es una capa DELGADA sobre `IMarketingService` (no reimplementa reglas): tablero, detalle,
biblioteca, campanas, cola de publicaciones y opciones (lectura); campanas, medios y piezas (escritura);
programar/cancelar/reintentar publicaciones.

Decisiones:
- **Alcance por tenant**: el token del MCP es de tenant (ADR-0159); todo corre bajo el filtro global de
  `IMarketingService`. Nunca cruza empresas. Permiso del modulo `"marketing"` (View/Create/Edit/Delete), gateado
  por tool igual que el MCP de marketing de ADR-0214.
- **Subir medios SOLO por URL https** (`estudio_subir_medio`): por JSON-RPC no viajan binarios. El server descarga
  la URL con un fetcher blindado anti-SSRF (`McpMediaFetcher`, reusa `WhatsAppMcpToolset.IsPrivateAddress`: sin
  redirecciones, bloquea loopback/redes privadas/link-local/DNS rebinding) y entrega el stream a `SubirMedioAsync`,
  que aplica el tope de tamano y valida el contenido real. Nunca rutas locales ni base64.
- **Programar es accion hacia afuera**: un estado de WhatsApp lo ven todos los contactos de la linea, asi que
  `estudio_programar` EXIGE `confirmar=true` (como encender el motor de acciones en ADR-0214). Hoy solo el canal
  `whatsapp_estado` (linea Evolution); el resto responde "proximamente" (lo valida el servicio).
- **Auditoria**: toda escritura se audita (`mcp.estudio.*`) como el usuario del token.
- **Guia**: `guia_ecorex` es un cerebro de plataforma (contenido publicado, ADR-0204), no temas en codigo; la
  orientacion del flujo (Idea -> ... -> Listo -> programar -> Publicado) va en las descripciones de las tools y en
  la salida de `estudio_opciones`. Mas adelante se puede publicar un cerebro "estudio" por la API de plataforma
  (ADR-0213) para enriquecer la guia, sin tocar codigo.
- **Pruebas**: `McpTablerosTests.Estudio.cs` (matriz dual) cubre el flujo campana/pieza/programar/cancelar, el
  guard de confirmacion, el rechazo de subida no-https, el aislamiento entre tenants y el gateo de permiso.

## Addendum 2: el MCP publica en todas las redes y lee resultados (2026-12-11)

El MCP del Estudio se habia quedado en estados de WhatsApp: no podia publicar en Facebook, Instagram (ADR-0227) ni TikTok
(ADR-0229), aunque la pantalla si. Se iguala con la pantalla, siempre como capa delgada (`TableroMcpToolset.MarketingRedes.cs`):

- **`estudio_programar`** recibe `cuenta`, `formato` (publicacion, historia, reel) y `tiktok` (privacidad y demas). La cuenta
  se da por id o nombre; si hay una sola se resuelve sola. **`canal` pasa a ser obligatorio**: antes, omitirlo publicaba en
  WhatsApp. Sin `confirmar=true` responde que se publicaria, donde y cuando, sin hacerlo.
- **TikTok**: la privacidad la elige el usuario (no hay valor por defecto) y se contrasta en vivo con la cuenta
  (`creator_info`) antes de programar, como hace la pantalla.
- **Herramientas nuevas**: `estudio_conexiones` (cuentas, pausa, ritmo y diagnostico opcional), `estudio_simular` (ensayo sin
  publicar), `estudio_resultados` (cifras por red y por publicacion), `estudio_vistas` (quien vio un estado de WhatsApp) y
  `estudio_aprobar_revision` (promesas de salud; exige `confirmar=true`, la decision es de una persona).
- **Fuera del MCP a proposito**: conectar cuentas, tokens, ritmo y reanudar una pausada. Ninguna salida lleva tokens.
- **Guia**: el cerebro `marketing` gana las notas MK13 a MK17 (como funciona, publicar, resultados, trampas, referencia).
