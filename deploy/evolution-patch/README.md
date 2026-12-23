# Parche ECOREX para Evolution API: vistas de estados de WhatsApp (ADR-0219)

## Para que

El Estudio de contenido (ADR-0217) publica estados de WhatsApp desde una linea Evolution. Para mostrar
**cuantas personas vieron cada estado y quienes**, ECOREX necesita que Evolution le avise cada vista.

Evolution 2.3.7 (y 2.3.8 / 2.4.0-rc2) **no lo hace**:

- En `messages.update` descarta todo lo de `status@broadcast`.
- En `message-receipt.update` (por donde Baileys entrega las vistas, con `receipt.userJid`) solo marca
  leidos los mensajes entrantes. No emite webhook.

El parche agrega unas lineas en `message-receipt.update`. Cuando llega un acuse de lectura o
reproduccion de un estado (`status@broadcast`), emite el webhook `MESSAGES_UPDATE` con este cuerpo:

```json
{
  "keyId": "<id del estado>",
  "remoteJid": "status@broadcast",
  "fromMe": true,
  "participant": "<jid de quien lo vio>",
  "status": "READ | PLAYED",
  "readTimestamp": 1764763200,
  "statusView": true,
  "instanceId": "..."
}
```

Descarta los acuses cuyo lector es la propia cuenta: son las vistas que el telefono hace de estados
ajenos, que WhatsApp sincroniza al dispositivo vinculado (en la prueba fueron 115 por sesion) y no son
vistas de nuestras publicaciones.

No cambia nada mas: el comportamiento de serie se conserva. El cambio esta en `ecorex-status-views.patch`
(Evolution es Apache-2.0).

## Construir la imagen

Se hace en el host de evo2 (o en cualquier maquina con git y docker):

```sh
cd deploy/evolution-patch
sh build.sh                     # -> evolution-api:2.3.8-ecorex
```

`build.sh` hace cuatro cosas:

1. Clona el tag oficial.
2. Verifica que el parche aplique (`git apply --check`).
3. Aplica el parche.
4. Construye la imagen con el Dockerfile oficial de Evolution.

Antes, confirma la version que corre hoy evo2 (`docker ps` / `GET /` de la API). El parche esta hecho
sobre **2.3.8** (validado en local el 2026-12-06: la vista llego al webhook a los 8 s). La imagen
parcheada sobre 2.3.7 dejo la linea BITCODE sin recibir en vivo (incidente 2026-12-05/06): no usarla.
Con otro tag, `git apply --check` falla si el codigo cambio; en ese caso hay que
reubicar el bloque a mano.

## Desplegar en evo2

1. Respaldo: anota la imagen actual (`docker inspect <contenedor> --format '{{.Config.Image}}'`).
2. En el `docker-compose` de evo2, cambia solo la `image:` por `evolution-api:2.3.8-ecorex`. No toques
   variables de entorno, volumenes, base de datos ni Redis: las sesiones de WhatsApp se conservan.
3. `docker compose up -d` y revisa `docker logs` (debe arrancar igual que antes, mismas instancias
   conectadas).

Rollback: volver a poner la imagen anterior y `docker compose up -d`.

## Activarlo en ECOREX (despues del deploy de ECOREX con ADR-0219)

1. No hay que hacer nada en las lineas. Antes de publicar cada estado, el Estudio de contenido re-suscribe
   esa linea a `MESSAGES_UPSERT` + `MESSAGES_UPDATE`. Las lineas que se conecten despues tambien quedan
   suscritas. Si quieres suscribirlas todas de una vez, pulsa **Guardar webhook** en **Lineas de WhatsApp**
   (por empresa).
2. Publica un estado desde el Estudio de contenido. A medida que tus contactos lo abren, la columna
   **Vistas** de Publicaciones sube; el ojo muestra quienes lo vieron.

Limitaciones propias de WhatsApp:

- Quien desactivo las confirmaciones de lectura no aparece (WhatsApp no envia el visto). Fue la causa
  del 0 en las primeras pruebas: el celular que miraba los estados las tenia apagadas.
- La instancia necesita `readStatus=true` (ajustes de la instancia). Con `readStatus=false` Baileys descarta
  TODO el trafico de `status@broadcast` (shouldIgnoreJid), vistos incluidos, antes de llegar al parche. No hace
  que la linea marque como vistos los estados de sus contactos. Confirmado en prod el 2026-12-22.
- Muchos lectores llegan con un id privado (`@lid`) sin telefono. El parche agrega `participantPn` cuando
  Baileys conoce la pareja lid<->telefono (la aprende al enviar el estado, consulta usync de dispositivos).
  ECOREX guarda ese telefono y busca el nombre en las conversaciones y en el Directorio. Si no hay pareja
  se muestra "Contacto privado", salvo que ya exista una conversacion con ese jid.
