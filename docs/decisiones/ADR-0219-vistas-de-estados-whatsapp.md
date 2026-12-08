# ADR-0219 - Vistas de los estados de WhatsApp (cuantos y quienes)

- Estado: Aceptado (2026-12-03)
- Contexto previo: ADR-0217 (Estudio de contenido: publica estados de WhatsApp por Evolution).

## Contexto

El usuario quiere saber cuantas personas ven cada estado que publica desde el Estudio de contenido, y
quienes son. WhatsApp informa al autor cada vista mediante un acuse (`receipt`) sobre `status@broadcast`,
con el participante que lo vio. Baileys lo expone en el evento `message-receipt.update` (`receipt.userJid`).

Revisamos el codigo de Evolution 2.3.7, 2.3.8 y 2.4.0-rc2:

- En `messages.update`, Evolution descarta explicitamente `status@broadcast`.
- En `message-receipt.update`, solo marca como leidos los mensajes entrantes. No emite webhook.

Ni `findStatusMessage` ni `findMessages` traen las vistas. Con Evolution de serie, el conteo es imposible
(siempre daria 0). Meta Cloud, YCloud y Gupshup no publican estados.

## Decision

1. **Parche propio de Evolution**, en `deploy/evolution-patch/` (lo despliega el usuario en evo2).
   - Va en `message-receipt.update`. Si el acuse es de `status@broadcast` y trae lectura o reproduccion,
     emite `MESSAGES_UPDATE` con `keyId`, `remoteJid=status@broadcast`, `participant=receipt.userJid`,
     `status=READ|PLAYED`, `readTimestamp` y `statusView=true`.
   - No cambia nada mas. Se construye desde el tag oficial con `git apply` y el Dockerfile oficial.
2. **Suscripcion**: `SetWebhookAsync` pide `MESSAGES_UPSERT` + `MESSAGES_UPDATE`.
   - Antes de publicar la primera parte de un estado, el publicador re-aplica el webhook a esa linea
     (`EnsureEvolutionWebhookAsync`, best-effort). No hay paso manual por linea.
3. **Webhook** `/webhooks/evolution`.
   - Los `messages.update` se atienden antes del parser de entrantes.
   - Si es una vista de estado valida (`EvolutionWebhookParser.ParseStatusView`), se registra dentro del
     tenant de la instancia (`ecorex_{tenant}_{linea}`).
   - Los demas acuses (entregado/leido de chats, volumen alto) se ignoran sin log en Information.
4. **Modelo**: `MarketingPublicationView`, tenant-scoped y append-only.
   - Campos: `PublicationId`, `ExternalMessageId`, `ViewerJid`, `ViewerPhone` (null si es `@lid`) y
     `VistoAtUtc`.
   - Indice unico `(PublicationId, ViewerJid)`: quien ve varias partes de un estado cuenta una vez. Una
     carrera entre dos partes se resuelve con el indice y el `DbUpdateException` se trata como duplicado.
   - FK a la publicacion con cascada. Las publicaciones no se borran: se cancelan.
   - Migracion dual `AddMarketingStatusViews`: solo crea la tabla.
5. **Emparejamiento**: el id del acuse se busca en `ExternalIds` de las publicaciones `WhatsAppEstado` de esa
   linea con actividad en los ultimos 3 dias.
   - Prefiltro `LIKE` parametrizado y verificacion exacta en memoria.
   - Un id de otra linea, de otro tenant, parcial o viejo no cuenta.
6. **UI** (Publicaciones y editor de la pieza):
   - Nueva columna **Vistas** con el contador.
   - El ojo abre la lista: contacto, telefono y hora.
   - El nombre se toma de las conversaciones de la empresa, por jid exacto (cubre `@lid`) o por telefono.
   - `MarketingPublicationDto.Vistas` (parametro opcional al final, compatible).

## Consecuencias

- Requiere desplegar la imagen parcheada de Evolution en evo2. Sin ella todo sigue igual y las vistas
  quedan en 0.
- Mas trafico de webhook: cada acuse de chats normales tambien llega. ECOREX lo descarta temprano, tras
  validar el token.
- Limites de WhatsApp:
  - Quien desactivo las confirmaciones de lectura no aparece.
  - Muchos contactos llegan como `@lid` (sin telefono). Se muestran como "Contacto privado", salvo que
    haya una conversacion con ese jid.
- Al actualizar Evolution de version, hay que re-aplicar el parche. `build.sh` falla con
  `git apply --check` si el codigo cambio.
- Pruebas:
  - Unitarias del parser (formato del parche, key anidada, ignorados) y de normalizacion de jid/telefono.
  - Unitaria: el publicador suscribe la linea antes de la primera parte y no al reanudar.
  - Integracion dual: registra, deduplica, resuelve nombre, rechaza id ajeno/parcial/otra linea/viejo y
    aisla por tenant.

## Adenda 2026-12-05 (v0.16.446): audiencia del estado armada en ECOREX

Diagnostico en evo2 (linea BITCODE): el telefono principal no veia sus propios estados publicados por Evolution y
no llegaba ningun acuse de vista. Hallazgos:
- Evolution 2.3.7 con allContacts=true toma TODOS los contactos con nombre (incluye 146 grupos @g.us, difusiones
  @broadcast y bots @bot) y los envia en lotes de 10 en paralelo ignorando errores.
- La sesion Signal entre el telefono principal y la instancia esta degradada (el LID propio es el remitente con mas
  fallos "Bad MAC / No matching sessions"); el arreglo de fondo es reconectar la instancia (QR), operativo, con OK.

Decision: ECOREX arma la lista (WhatsAppStatusAudience): numero propio PRIMERO (cae en el primer lote, el unico que
Evolution envia sincrono) + contactos persona (@s.whatsapp.net / @lid, sin sufijo de dispositivo). Se envia
statusJidList con allContacts=false; si no se pueden leer los contactos se vuelve a allContacts=true. Aplica al
publicador de marketing y a la tool MCP publicar_estado (en dirigido tambien se antepone el numero propio).
