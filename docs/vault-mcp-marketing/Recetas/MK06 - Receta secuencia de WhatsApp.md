---
tipo: receta
tema: marketing
---

# MK06 - Receta secuencia de WhatsApp

Volver a [[00 - LEEME PRIMERO]]. Base: [[MK02 - Canales y requisitos de envio]].

Caso: al mismo segmento, un correo el lunes y un WhatsApp de recordatorio el jueves.

## 1. Que linea y que plantilla

```json
{"name":"opciones_acciones_filtro","arguments":{}}
```

Mira `lineas_whatsapp`: si la linea `exige_plantilla_aprobada` (YCloud/Cloud) necesitas una plantilla Approved de
ESA linea (si no la hay: [[MK07 - Receta plantilla WhatsApp de cero a aprobada]]). Si es Evolution, el paso lleva
`texto` libre.

## 2. Paso de WhatsApp con plantilla (linea YCloud)

```json
{"name":"agregar_paso_whatsapp","arguments":{"filtro":"Gerentes salud Bogota-Medellin","linea":"COMERCIAL","plantilla":"recordatorio_propuesta","etiqueta":"Recordatorio jueves","variables":{"cliente":"nombre","empresa":"empresa","asesor":"txt:Laura de Ventas"},"ventana":{"hora_inicio":"09:00","hora_fin":"12:00","dias":[4],"paquete":30}}}
```

- Los tokens `nombre`/`cliente`, `empresa`, `cargo`, `ciudad`, `correo`, `telefono` se mapean solos; los demas,
  con `variables` (campo o `txt:...`). Una variable sin mapear BLOQUEA el encendido.
- Si un contacto no tiene el dato de una variable, ese contacto se omite.

## 2b. Variante linea Evolution (texto libre)

```json
{"name":"agregar_paso_whatsapp","arguments":{"filtro":"Gerentes salud Bogota-Medellin","linea":"Linea Evolution","texto":"Hola {nombre}, te escribimos de la empresa por la propuesta que te enviamos al correo. Quedamos atentos.","ventana":{"dias":[4]}}}
```

## 3. Orden, revision y encendido

```json
{"name":"ver_acciones_filtro","arguments":{"filtro":"Gerentes salud Bogota-Medellin"}}
{"name":"revisar_acciones_filtro","arguments":{"filtro":"Gerentes salud Bogota-Medellin"}}
```

Cada paso corre en SUS ventanas; el orden solo ordena la lista (`ordenar_pasos_accion` con todos los ids). Con la
aprobacion del usuario, `encender_acciones_filtro` con `confirmar=true`. Si el motor ya estaba encendido, agregar el
paso tambien exige `confirmar=true`.
