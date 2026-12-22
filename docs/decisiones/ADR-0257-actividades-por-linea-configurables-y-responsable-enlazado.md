# ADR-0257: Actividades por linea con campos configurables y responsable enlazado

**Status:** Accepted (pendiente de integracion y deploy con OK del usuario)
**Date:** 2026-12-22
**Deciders:** Alexander Cuartas (usuario), ECOREX.formularios_sol (encargo), ECOREX.desarrollo
**Amplia:** ADR-0216

## Context

La columna `"type":"activities"` (ADR-0216) abre un mini formulario fijo: objetivo, fecha y una asignacion de
**texto libre**. SOLDARCO pide que la actividad sea configurable desde el disenador, como los formularios hijos
de las pildoras de gestion, y como minimo que la asignacion sea una **lista de usuarios** que guarde el usuario
enlazado, para poder reportar y avisar mas adelante.

## Decision

El mini formulario pasa a tener **campos configurables en la propia columna** y sigue guardando en la celda.

### Campos: clave `fields` de la columna

```json
{"id":"actividad","label":"Actividades","type":"activities","assigneeFrom":"asesor",
 "fields":[{"id":"objetivo","label":"Objetivo","type":"textarea","required":true},
           {"id":"fecha","label":"Fecha de realizacion","type":"date","required":true},
           {"id":"asignacion","label":"Asignacion","type":"user","required":true},
           {"id":"prioridad","label":"Prioridad","type":"select","options":[{"id":"alta","label":"Alta"}]}]}
```

- Tipos: `text`, `textarea`, `date`, `number`, `select` y `user` (usuarios de la empresa).
- **Sin `fields`** se usan los de fabrica: objetivo y fecha obligatorios y **asignacion como lista de usuarios**.
  La columna que ya esta en produccion recibe la lista sin tocar su configuracion.
- `objetivo`, `fecha` y `asignacion` conservan su clave en la celda y no cambian de naturaleza, porque de ellos
  leen la impresion y los reportes. Se les puede cambiar la etiqueta, la obligatoriedad y el orden, o quitarlos.
- El catalogo de actividades (`options`) se edita ahora desde el disenador, con su texto de ayuda.

### Persistencia

```json
{"id":"reunion","n":9,"label":"Reunion presencial","objetivo":"...","fecha":"2026-12-05",
 "asignacion":"Ana Perez","ts":"...","asignacionId":"<TenantUser.Id>",
 "campos":{"prioridad":{"v":"alta","t":"Alta","l":"Prioridad"}}}
```

- `asignacionId` es el enlace; `asignacion` queda como foto del nombre. Sin migracion de base de datos.
- `campos` guarda valor (`v`), texto legible (`t`) y etiqueta (`l`) de los campos propios. Quitar un campo en el
  disenador no borra lo registrado.

### Responsable por defecto y datos anteriores

- `assigneeFrom` acepta un campo con el **id** del usuario (lista "Usuarios del sistema") o con su **nombre** o
  correo. Se enlaza solo si coincide con un unico usuario, sin distinguir tildes ni mayusculas.
- Un nombre que no corresponde a un usuario, o que esta repetido, se muestra "(sin enlazar)" para que la persona
  elija. No se adivina ni se borra.
- Las actividades viejas se leen igual. Al abrir una y actualizarla, su nombre queda enlazado si es reconocible.
- **Enlace publico:** sin un usuario de la empresa en sesion no se carga la lista, para no exponer los nombres
  del personal. La asignacion se captura como texto.

## Options Considered

| Dimension | Campos en la columna (elegida) | Formulario hijo por actividad (`form_record_links`) |
|---|---|---|
| Configurable sin codigo | Si: campos y catalogo | Si: todo el motor de formularios |
| Datos existentes | Se leen igual | Hay que migrar las celdas a registros |
| Tercer nivel de modal | Es el mini formulario actual | Un formulario completo dentro de otro ya modal |
| Guardado | Con la fila, en una operacion | Registros sueltos si no se guarda el padre |
| Reglas, calculos, adjuntos | No | Si |

El formulario hijo solo se justifica si la actividad necesita reglas, calculos o adjuntos. La clave `fields` no lo
impide: mas adelante la columna podria apuntar a una definicion sin cambiar lo guardado.

## Consequences

- Avisar al responsable y reportar por usuario queda posible, pero no hace parte de este cambio.
- El nombre guardado es una foto: si el usuario cambia de nombre, los registros viejos muestran el anterior.
