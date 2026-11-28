---
tipo: receta
tema: marketing
---

# MK07 - Receta plantilla WhatsApp de cero a aprobada

Volver a [[00 - LEEME PRIMERO]].

## 1. Contexto

```json
{"name":"contexto_plantillas_whatsapp","arguments":{}}
```

Lineas (cual `somete_a_meta`), variables que el motor llena solo, imagenes de la galeria y reglas de Meta.

## 2. Redacta y verifica el borrador

Reglas que mas rechazos evitan: nombre snake_case en minusculas; pocas variables y bastante texto fijo; el cuerpo
no empieza ni termina con una variable; encabezado y pie sin variables; cada variable con un ejemplo realista;
Utility para avisos, Marketing para promociones.

```json
{"name":"verificar_plantilla_whatsapp","arguments":{"nombre":"recordatorio_propuesta","categoria":"Marketing","cuerpo":"Hola {{cliente}}, te escribimos para recordarte la propuesta de mantenimiento que enviamos a {{empresa}}. Si quieres revisarla con un asesor responde este mensaje.","pie":"Equipo comercial","variables":[{"token":"cliente","ejemplo":"Ana"},{"token":"empresa","ejemplo":"Clinica del Norte"}],"botones":[{"tipo":"respuesta_rapida","texto":"Quiero una llamada"}]}}
```

## 3. Guarda el borrador

```json
{"name":"crear_plantilla_whatsapp","arguments":{"nombre":"recordatorio_propuesta","categoria":"Marketing","cuerpo":"Hola {{cliente}}, te escribimos para recordarte la propuesta de mantenimiento que enviamos a {{empresa}}. Si quieres revisarla con un asesor responde este mensaje.","pie":"Equipo comercial","variables":[{"token":"cliente","ejemplo":"Ana"},{"token":"empresa","ejemplo":"Clinica del Norte"}],"botones":[{"tipo":"respuesta_rapida","texto":"Quiero una llamada"}],"linea":"COMERCIAL"}}
```

Con imagen: sube la imagen a la galeria (pantalla Plantillas WhatsApp) y pasa su `imagen_url` de
`contexto_plantillas_whatsapp`.

## 4. Someter a Meta (pide aprobacion)

Muestrale al usuario la plantilla (`ver_plantilla_whatsapp`): en una linea YCloud someter la CREA en la cuenta real de
WhatsApp de la empresa.

```json
{"name":"someter_plantilla_whatsapp","arguments":{"plantilla":"recordatorio_propuesta","confirmar":true}}
{"name":"estado_meta_plantilla_whatsapp","arguments":{"plantilla":"recordatorio_propuesta"}}
```

Meta suele responder en minutos u horas; el sistema revisa solo cada 10 minutos. Si sale Rejected, lee
`motivo_rechazo`, corrige con `editar_plantilla_whatsapp` y vuelve a someter. Una aprobada NO se edita: crea otra.

## 5. Probarla (opcional)

```json
{"name":"prueba_plantilla_whatsapp","arguments":{"plantilla":"recordatorio_propuesta","telefono":"3001234567","valores":["Ana","Clinica del Norte"],"confirmar":true}}
```

El telefono lo da el usuario (es un mensaje real). Ya existen plantillas en la WABA que no estan en ECOREX:
`importar_plantillas_whatsapp` con la linea.
