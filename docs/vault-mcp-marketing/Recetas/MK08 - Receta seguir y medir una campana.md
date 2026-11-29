---
tipo: receta
tema: marketing
---

# MK08 - Receta seguir y medir una campana

Volver a [[00 - LEEME PRIMERO]].

```json
{"name":"ultimas_ejecuciones_filtro","arguments":{"filtro":"Gerentes salud Bogota-Medellin","cantidad":100}}
```

`resumen` cuenta por estado y cada ejecucion trae contacto, paso, canal, estado, intentos, error y, en correo con
SendGrid, la entrega (`Delivered`, `Opened`, `Clicked`, `Bounced`...) con la hora de apertura y de clic.

## Como leerlo

| Estado | Significa | Que hacer |
|---|---|---|
| Sent | salio | nada; mira entrega/apertura en correo |
| Failed | el proveedor lo rechazo | lee `error`; se reintenta 3 veces cada 15 min |
| Skipped | no se intento: falta algo | lee `error` (sin correo, telefono invalido, baja, variable vacia, plantilla no aprobada) |
| Pending | en curso | espera |

## Reporte para el usuario

1. Cuantos enviados, fallidos y omitidos (del `resumen`).
2. Los motivos de omision/fallo agrupados (p.ej. "12 sin telefono valido", "3 se dieron de baja").
3. En correo: aperturas y clics.
4. Que se puede corregir: completar datos en el Directorio, mapear una variable, aprobar la plantilla.

Para la foto del segmento hoy (por si crecio): `probar_filtro_contactos` con el filtro.
