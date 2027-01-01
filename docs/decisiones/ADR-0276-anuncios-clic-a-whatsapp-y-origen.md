# ADR-0276 - Anuncios "Clic a WhatsApp" en Meta y origen de la conversacion

- Estado: Aceptado (2026-12-30). Implementado en `feat/marketing-anuncios-whatsapp`, sin deploy. Lleva migracion dual
  `AddMarketingAdWhatsApp` (solo agrega columnas e indice; nada se borra ni se reescribe).
- Contexto previo: ADR-0265 (publicidad pagada en Meta), ADR-0273 (publico por perfil).

## Contexto

Las promociones de ECOREX tenian tres objetivos: Alcance, Interaccion y Visitas al enlace. Quien veia el anuncio y
queria escribir lo hacia por comentario o mensaje directo de Instagram/Facebook: no llegaba a WhatsApp ni a ECOREX. El
usuario pidio que el anuncio pueda llevar el boton "Enviar mensaje" que abre un chat de WhatsApp con la linea de la
empresa, y que ECOREX marque esas conversaciones con el anuncio por el que llegaron.

Aclaracion del usuario: es OPCIONAL. Las promociones de hoy siguen igual; "campana ligada a un numero" es una opcion mas.

Hechos de la Marketing API (documentacion click-to-whatsapp, v27.0, leida 2026-12-30):

- Campana `objective=OUTCOME_ENGAGEMENT`. Conjunto `destination_type=WHATSAPP`, `optimization_goal=CONVERSATIONS`,
  `billing_event=IMPRESSIONS`, `promoted_object={"page_id", "whatsapp_phone_number"}` (no se puede cambiar despues).
- Creativo con publicacion existente de Instagram: `source_instagram_media_id` + `instagram_user_id` + `object_id` +
  `call_to_action={"type":"WHATSAPP_MESSAGE","value":{"link":"https://api.whatsapp.com/send","app_destination":"WHATSAPP"}}`.
  Con publicacion existente de Facebook (`object_story_id`) el boton no esta documentado.
- Mensaje de bienvenida: `page_welcome_message` (objeto VISUAL_EDITOR con `autofill_message`).
- Resultado en /insights: accion `onsite_conversion.messaging_conversation_started_7d`.
- Requisito: el numero de WhatsApp debe estar vinculado a la pagina de Facebook (Configuracion de la pagina > WhatsApp).

## Decision

1. **Objetivo nuevo `MensajesWhatsApp = 4`**, opcional en el mismo selector. Alcance sigue por defecto y los objetivos
   1-3 se arman exactamente igual (prueba dedicada).
2. **Linea de la empresa**: al elegirlo se escoge una `WhatsAppLine` del tenant con numero (filtro global; una linea de
   otra empresa "no existe"). La promocion guarda `WhatsAppLineId`, `WhatsAppNumero` (copia, solo digitos) y
   `MensajeBienvenida` (opcional, max 300). Sin linea o con numero invalido no se crea.
3. **Armado**: conjunto con destino WHATSAPP y numero en `promoted_object`; creativo con el boton WHATSAPP_MESSAGE en
   Instagram y en Facebook. Si Meta no acepta el boton sobre una publicacion de Facebook, se vera al "Crear en pausa"
   (no gasta) y se decide ahi; no se inventa un camino no documentado.
4. **Error de numero no vinculado** se traduce: "vinculalo en Configuracion de la pagina > WhatsApp".
5. **Origen de la conversacion**: el parser de Evolution lee `contextInfo.externalAdReply` (id del anuncio en
   `sourceId`, titulo) en `data`, `data.message` o el contextInfo de cada tipo de mensaje; solo cuenta como anuncio si
   trae id, `sourceType=ad` o `conversionSource` de ads (una vista previa de enlace no). `Conversation` guarda
   `OrigenAnuncioId/Titulo/AtUtc` la PRIMERA vez; despues no se pisa.
6. **Conteo**: la tarjeta de la promocion muestra "N conversaciones llegaron a ECOREX por este anuncio" cruzando
   `Conversation.OrigenAnuncioId == MarketingAdCampaign.ExternalAdId` (consulta con filtro de tenant). La bandeja de
   Conversaciones muestra la etiqueta "Anuncio".

## Consecuencias

- Migracion `AddMarketingAdWhatsApp` (PG y SQL Server): 3 columnas en `marketing_ad_campaigns`, 3 en `conversations`
  e indice `(tenant_id, origen_anuncio_id)`.
- La forma exacta del payload de anuncio en Evolution/Baileys no se ha visto con un mensaje real: el parser es
  tolerante y se confirma con el primer mensaje que llegue desde un anuncio.
- Solo las lineas por Evolution marcan origen por ahora (YCloud/Meta Cloud traen `referral` en su propio webhook;
  queda para cuando se usen con anuncios).
- Activar y gastar sigue requiriendo aprobacion y topes (ADR-0265). Crear en pausa y Simular no gastan.

## Adenda 2026-12-30 (v0.16.553 en prod): conteo en todas las lineas que lo permiten

En produccion el conteo no funcionaba en ninguna linea: las de Evolution no tenian `PhoneNumber` (no aparecian para
elegir) y las de YCloud/Cloud no leian el anuncio. Se completa, sin migracion:

1. **YCloud y Meta Cloud** leen `referral` (`WhatsAppReferral.Leer`): Meta en `messages[].referral`
   (guia "Welcome Message Sequences", seccion Webhook) y YCloud en `whatsappInboundMessage.referral` (ejemplo
   "Inbound Text message triggered by click to WhatsApp Ads"). Campos en snake_case: `source_id`, `source_type`
   ("ad" o "post"), `headline`, `body`, `source_url`, `ctwa_clid`. Solo `source_type=ad` marca origen; un dato raro
   se ignora y el mensaje entra igual. Supuestos: las dos fuentes son ejemplos, no un esquema formal; se toma
   `source_id` como id del anuncio (Meta lo rotula ADID; el ejemplo de YCloud dice "MEDIA-ID") y se confirma con el
   primer mensaje real.
2. **Evolution guarda su numero** desde el `ownerJid` de la instancia (`/instance/fetchInstances`, el mismo que ya
   usan los estados): al "Actualizar estado" de la linea y al abrir Lineas o Promocionar
   (`CompletarNumerosEvolutionAsync`), solo lineas conectadas sin numero; nunca se pisa uno guardado; un `@lid` no
   es telefono y se ignora.
3. **CuentaConversaciones** = `MetaAdsRules.LeeOrigenDeAnuncio`: Evolution, YCloud y Cloud. Gupshup sigue en false.
4. **Efecto revisado del numero de Evolution**: el resto de usos de `PhoneNumber` son etiquetas (se vera el numero en
   vez del nombre en algunos selectores) y busqueda de linea por telefono. El unico que cambia comportamiento son las
   programaciones por WhatsApp: el telefono del encargado es el de su linea asignada, y un encargado con linea QR
   asignada que antes fallaba con "no tiene numero" ahora recibe el recordatorio. Para no mandarlo desde esa misma
   linea a si misma (el proveedor lo acepta y nunca llega), `WhatsAppChannelSender` elige otra linea conectada y, si
   no hay, falla con un motivo claro.
