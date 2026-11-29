# ADR-0215: Proveedor de WhatsApp Gupshup (self-serve y partner)

**Status:** Accepted
**Date:** 2026-11-29
**Deciders:** Alexander Cuartas (usuario), ECOREX.desarrollo

## Context

Las lineas de WhatsApp soportaban Evolution (QR), Cloud (Meta directo), Emulator y YCloud (BSP).
El usuario pidio poder agregar telefonos via la API de **Gupshup** con las mismas capacidades que
YCloud: conectar/validar, enviar texto, media y plantillas HSM, recibir mensajes (con media), estados
de entrega con motivo de falla y plantillas (importar, sincronizar estado, someter a Meta).

Gupshup tiene dos familias de API con capacidades distintas:

| | Self-serve (api.gupshup.io) | Partner (partner.gupshup.io) |
|---|---|---|
| Credencial | API key de la app (header `apikey`) + App ID + nombre de app | Token de app (`sk_...`) o Universal Token (se acuna token de app) |
| Envio sesion | `POST /wa/api/v1/msg` (form) | `POST /partner/app/{appId}/v3/message` (JSON formato Meta) |
| Envio plantilla | `POST /wa/api/v1/template/msg` (por UUID de Gupshup) | v3 por nombre + idioma (formato Meta) |
| Listar plantillas | `GET /wa/app/{appId}/template` | `GET /partner/app/{appId}/templates` |
| Crear plantilla | solo en el panel de Gupshup | `POST /partner/app/{appId}/templates` |
| Webhook | se pega a mano en el panel | `POST /partner/app/{appId}/subscription` |
| Probar conexion | listar plantillas (pageSize=1) | saldo `GET /partner/app/{appId}/wallet/balance` |

Decision del usuario: **soportar ambos modos** (la linea elige el modo).

## Decision

1. Nuevo valor `WhatsAppProvider.Gupshup` (se guarda como string, sin migrar datos) y columnas propias
   en `whats_app_lines` (patron YCloud): `gupshup_mode`, `gupshup_app_id`, `gupshup_app_name`,
   `gupshup_source_phone`, `gupshup_api_key_encrypted`, `gupshup_webhook_token_encrypted`. Migracion
   dual `AddGupshupProvider` (PG + SQL Server), solo ADD COLUMN. Secretos cifrados con `ISecretProtector`.
2. Cliente `IGupshupApiClient` (Application) / `GupshupApiClient` (Infrastructure) que recibe las
   credenciales ya descifradas y cambia de endpoint segun el modo. El armado de payloads es puro
   (`GupshupPayloads`) para poder testearlo. Errores en el resultado, sin throw. Traza opcional
   `ECOREX_GUPSHUP_TRACE=1` con el secreto redactado.
3. **Webhook por linea**: `POST /webhooks/gupshup/{lineId}?token=...`. Gupshup no firma con HMAC, asi
   que cada linea tiene un secreto aleatorio que viaja en la URL y se compara en tiempo constante.
   La URL por linea resuelve la linea sin ambiguedad. En modo partner se registra sola al conectar;
   en self-serve la pantalla de Lineas la muestra para pegarla en el panel de Gupshup.
4. El webhook (formato v2 de Gupshup) cubre: mensajes entrantes (texto, media, botones, ubicacion),
   estados de entrega (`message-event`: sent/delivered/read/failed con `code: reason`, correlacionando
   por `gsId` y luego `id`) y estados de plantilla (`template-event`). Como Gupshup no tiene consulta
   de mensaje por id, el motivo de falla se guarda al recibir el evento (paridad con ADR-0135/0139).
5. Las reglas "linea Meta" (ventana de 24h, exige plantilla aprobada) se centralizan en
   `WhatsAppProviderRules` y ahora incluyen Gupshup (antes `is YCloud or Cloud` repetido).
6. Plantillas: `ImportFromYCloudAsync` pasa a `ImportFromProviderAsync` (YCloud o Gupshup); el
   worker de sincronizacion incluye Gupshup. Someter: partner crea la plantilla por API; self-serve
   responde que se cree en el panel de Gupshup y luego se importe.

## Consequences

- Un tenant puede operar numeros de Gupshup igual que de YCloud (flujos, agentes, notificaciones,
  marketing), sin cambios en los consumidores que ya pasan por `IWhatsAppConnectorService`.
- No soportado en este corte: reacciones en self-serve, envio de ubicacion (igual que YCloud) y
  botones URL dinamicos en el envio de plantilla self-serve (no documentado por Gupshup).
- Riesgos a validar con credenciales reales: la doc de Gupshup se contradice en el header del
  partner (`Authorization` vs `token`) y en el cuerpo de v3 (JSON vs form); v3 exige "Callback
  Billing" habilitado. El listado de plantillas del partner se depreca el 2026-12-14 por uno paginado.
