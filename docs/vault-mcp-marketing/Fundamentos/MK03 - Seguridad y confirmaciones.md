---
tipo: fundamento
tema: marketing
---

# MK03 - Seguridad y confirmaciones

Volver a [[00 - LEEME PRIMERO]].

El motor le escribe a CLIENTES REALES de la empresa. Un error (segmento equivocado, plantilla con un dato mal, horario
de madrugada) no se puede deshacer: el correo o el WhatsApp ya salio. Por eso el MCP tiene guardas.

## Que exige `confirmar=true`

| Accion | Por que |
|---|---|
| `encender_acciones_filtro` | empieza a enviar. Ademas exige una revision previa SIN bloqueos. |
| Cualquier cambio a un motor ENCENDIDO (`agregar_paso_*`, `editar_paso_accion`, `ventanas_paso_accion`, `ordenar_pasos_accion`) | el cambio aplica ya a envios reales |
| `editar_filtro_contactos` con `criterios` cuando su motor esta ENCENDIDO | cambia a quien le llega |
| `editar_plantilla_correo` de una plantilla que usa un motor ENCENDIDO | cambia lo que se esta enviando |
| `archivar_plantilla_correo` / `archivar_plantilla_whatsapp` en uso | los pasos que la usan dejan de enviar |
| `eliminar_filtro_contactos` con motor | se borra con el (pasos e historial) |
| `someter_plantilla_whatsapp` | en YCloud CREA la plantilla en la cuenta real de WhatsApp de la empresa |
| `prueba_plantilla_whatsapp` | manda un WhatsApp real |
| `prueba_plantilla_correo` | manda un correo real (solo al correo de tu usuario) |
| `estudio_programar` | publica en una red social: lo ve todo el mundo |
| `estudio_aprobar_revision` | publica un texto que promete resultados de salud: lo decide una persona |

## La regla

`confirmar=true` significa "el usuario lo vio y lo aprobo en ESTA conversacion". Nunca lo pongas por tu cuenta para
seguir adelante. Antes de pedirlo, muestrale:

- a cuantos contactos llega (`alcance_motor` y `alcanzables` por paso de la revision),
- el mensaje final (`vista_previa_plantilla_correo` / `ver_plantilla_whatsapp`),
- las ventanas (dias y horas) y el tamano de paquete,
- los bloqueos y advertencias de `revisar_acciones_filtro`.

## Lo que NO necesita confirmar

Crear filtros, crear plantillas en borrador, preparar pasos en un motor APAGADO, apagar un motor, leer y revisar.
Todo nace APAGADO: prepara con libertad y pide aprobacion solo para encender.

## Para parar ya

```json
{"name":"apagar_acciones_filtro","arguments":{"filtro":"Gerentes Bogota"}}
```

Apagar no borra nada: conserva pasos, ventanas e historial, y al volver a encender no repite lo ya enviado ese dia.
