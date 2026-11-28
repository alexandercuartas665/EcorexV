---
tipo: receta
tema: marketing
---

# MK09 - Receta cambiar una campana en marcha

Volver a [[00 - LEEME PRIMERO]]. Base: [[MK03 - Seguridad y confirmaciones]].

## Opcion A: pausar, cambiar y reanudar (la mas segura)

```json
{"name":"apagar_acciones_filtro","arguments":{"filtro":"Gerentes salud Bogota-Medellin"}}
{"name":"ver_acciones_filtro","arguments":{"filtro":"Gerentes salud Bogota-Medellin"}}
{"name":"editar_paso_accion","arguments":{"paso":"<paso_id>","plantilla":"Propuesta salud diciembre v2"}}
{"name":"ventanas_paso_accion","arguments":{"paso":"<paso_id>","ventanas":[{"ventana_id":"<ventana_id>","hora_inicio":"14:00","hora_fin":"17:00","dias":[2,4],"paquete":40}]}}
{"name":"revisar_acciones_filtro","arguments":{"filtro":"Gerentes salud Bogota-Medellin"}}
{"name":"encender_acciones_filtro","arguments":{"filtro":"Gerentes salud Bogota-Medellin","confirmar":true}}
```

- `editar_paso_accion` solo cambia lo que mandas y conserva el historial (no reenvia a quien ya recibio hoy).
- `ventanas_paso_accion` REEMPLAZA las ventanas: pasa `ventana_id` en las que quieres conservar (mantienen su
  historial); las que no mandes se borran.
- Reanudar con `encender_acciones_filtro` vuelve a pasar la revision previa.

## Opcion B: cambiar en caliente

Con el motor encendido, el mismo cambio exige `confirmar=true` porque aplica de inmediato a envios reales. Usalo
solo si el usuario lo aprueba sabiendo eso.

## Quitar un paso

```json
{"name":"quitar_paso_accion","arguments":{"paso":"<paso_id>"}}
```

Se borra con su historial de ejecuciones. Si solo quieres que deje de enviar por un tiempo, ponle una ventana con
`hasta` en el pasado o apaga el motor.
