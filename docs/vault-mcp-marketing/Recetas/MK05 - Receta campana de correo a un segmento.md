---
tipo: receta
tema: marketing
---

# MK05 - Receta campana de correo a un segmento

Volver a [[00 - LEEME PRIMERO]]. Base: [[MK02 - Canales y requisitos de envio]] y [[MK03 - Seguridad y confirmaciones]].

Caso: enviar una propuesta comercial a "Gerentes salud Bogota-Medellin" de lunes a jueves en la manana, 30 por
pasada.

## 1. El segmento

Si no existe: [[MK04 - Receta crear y probar un segmento]].

## 2. La plantilla

```json
{"name":"recursos_plantilla_correo","arguments":{}}
```

Te da las variables, la marca (logo, colores, pie), las imagenes de la galeria y los estilos. Redacta el HTML con
tablas y estilos en linea; incluye `{enlace_baja}` (obligatorio) y, si aplica, `{firma}` del vendedor.

```json
{"name":"verificar_plantilla_correo","arguments":{"asunto":"{nombre}, una propuesta para {empresa}","cuerpo_html":"<table width=\"600\"><tr><td><p>Hola {nombre},</p><p>Te escribo de parte de {vendedor}...</p>{firma}<p><a href=\"{enlace_baja}\">No quiero recibir mas correos</a></p></td></tr></table>"}}
{"name":"crear_plantilla_correo","arguments":{"nombre":"Propuesta salud diciembre","asunto":"{nombre}, una propuesta para {empresa}","preheader":"Ahorro en mantenimiento para tu sede","cuerpo_html":"<table width=\"600\"><tr><td><p>Hola {nombre},</p><p>Te escribo de parte de {vendedor}...</p>{firma}<p><a href=\"{enlace_baja}\">No quiero recibir mas correos</a></p></td></tr></table>","estilo":"corporativo"}}
{"name":"vista_previa_plantilla_correo","arguments":{"plantilla":"Propuesta salud diciembre"}}
```

Muestrale al usuario la vista previa. Si quiere verla en su buzon:

```json
{"name":"prueba_plantilla_correo","arguments":{"plantilla":"Propuesta salud diciembre","confirmar":true}}
```

(llega SOLO al correo de su usuario, con "[PRUEBA]" en el asunto; pidele permiso antes).

## 3. El paso de correo (nace APAGADO)

```json
{"name":"agregar_paso_correo","arguments":{"filtro":"Gerentes salud Bogota-Medellin","plantilla":"Propuesta salud diciembre","etiqueta":"Propuesta inicial","remitente_nombre":"Laura - Ventas","responder_a":"laura@empresa.test","ventana":{"desde":"2026-12-01","hasta":"2026-12-19","hora_inicio":"08:30","hora_fin":"11:30","dias":[1,2,3,4],"paquete":30}}}
```

## 4. Revision previa y aprobacion

```json
{"name":"revisar_acciones_filtro","arguments":{"filtro":"Gerentes salud Bogota-Medellin"}}
```

Si `listo_para_encender` es false, corrige cada bloqueo. Luego resume al usuario: a cuantos (`alcanzables`), el
asunto y la vista previa, las fechas, dias, horas y paquete. Solo con su "si":

```json
{"name":"encender_acciones_filtro","arguments":{"filtro":"Gerentes salud Bogota-Medellin","confirmar":true}}
```

## 5. Seguimiento

[[MK08 - Receta seguir y medir una campana]].
