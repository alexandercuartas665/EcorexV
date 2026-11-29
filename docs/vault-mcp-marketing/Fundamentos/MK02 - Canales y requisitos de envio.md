---
tipo: fundamento
tema: marketing
---

# MK02 - Canales y requisitos de envio

Volver a [[00 - LEEME PRIMERO]]. La revision previa (`revisar_acciones_filtro`) comprueba casi todo esto por ti.

## Correo

Para que un paso de correo le llegue a un contacto:

- El contacto tiene **correo** y **no se dio de baja** (enlace de baja, rebote o queja de spam lo suprimen solo).
- La ventana tiene una **plantilla de correo ACTIVA** que pasa la verificacion. La verificacion exige
  `{enlace_baja}`: sin el, la plantilla NO se guarda por el MCP.
- El tenant tiene servidor de correo propio o usa el global de la plataforma. La revision NO prueba el servidor: usa
  `prueba_plantilla_correo` (llega solo a TU correo) antes de encender.
- **Remitente** (opcional, por paso): `remitente_nombre` es el nombre visible; `remitente_correo` va como From SOLO si
  es del dominio del servidor de correo, si no va como Reply-To; `responder_a` es a donde llegan las respuestas.

```json
{"name":"recursos_plantilla_correo","arguments":{}}
{"name":"vista_previa_plantilla_correo","arguments":{"plantilla":"Propuesta noviembre"}}
```

## WhatsApp

Depende del proveedor de la linea (`opciones_acciones_filtro` lo muestra):

| Proveedor | Que envia el paso | Requisito |
|---|---|---|
| YCloud / Cloud (API oficial de Meta) | una **plantilla aprobada** | la plantilla es de ESA linea, esta Approved, cada variable mapeada |
| Evolution | **texto libre** con `{nombre}` `{empresa}` `{cargo}` `{ciudad}` `{correo}` | linea conectada |

- El contacto necesita **telefono valido**: se convierte a formato internacional con el pais por defecto 57 (un numero
  de 10 digitos se vuelve +57...). Sin telefono o invalido = Skipped.
- **Variables de la plantilla**: cada `{{token}}` se llena con un campo del contacto (`nombre`, `empresa`, `cargo`,
  `ciudad`, `correo`, `telefono`) o un texto fijo `txt:...`. Los tokens llamados `nombre`/`cliente`, `empresa`,
  `cargo`, `ciudad`, `correo`, `telefono` se llenan solos. Si para un contacto la variable queda vacia (p.ej. no tiene
  empresa) ese contacto se OMITE: Meta rechaza parametros vacios.
- Encabezado de imagen/documento/video: la plantilla debe tener el archivo guardado (Meta lo pide en cada envio).
- Fuera de la ventana de 24 h de conversacion Meta SOLO acepta plantillas aprobadas: por eso en YCloud/Cloud no hay
  texto libre.

```json
{"name":"agregar_paso_whatsapp","arguments":{"filtro":"Gerentes Bogota","linea":"COMERCIAL","plantilla":"invitacion_feria","variables":{"cliente":"nombre","empresa":"empresa","fecha":"txt:15 de diciembre"}}}
```

## A quien le llega

Solo a los **terceros no inactivos** del segmento (`alcance_motor`). Los prospectos scrapeados sin promover cuentan
en el gestor pero no reciben. `probar_filtro_contactos` muestra ambos numeros.
