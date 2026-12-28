# ADR-0216: Actividades por linea de un GridDetail y puntaje en vivo (BANT)

**Status:** Accepted
**Date:** 2026-11-30
**Deciders:** Alexander Cuartas (usuario), ECOREX.formularios_sol (encargo), ECOREX.desarrollo

## Context

El formulario CONTACTO CLIENTE de SOLDARCO (FRM-CONTACTO) abre 6 modales hijos desde la columna
`gestion` del grid `personas` (ADR-0085). Dos de ellos, Oportunidad (OPP) y Leads (FRM-CRM-LEAD), debian
alcanzar la maqueta aprobada (`contacto_cliente.html`) en dos puntos que no se podian resolver con
configuracion:

1. **Actividades por linea.** Cada linea del grid `detalle` tiene un desplegable con 11 actividades
   fijas. Elegir una abre un mini formulario (segundo nivel, sobre el modal de gestion) con objetivo
   (obligatorio), fecha de realizacion (obligatoria) y asignacion, precargada con el asesor comercial
   del formulario padre. Al guardar, la actividad sale del desplegable y queda listada debajo, con ojo
   (ver o editar) y equis (retirar, y vuelve al desplegable). Cada actividad se asigna una sola vez por
   linea. Hasta ahora la columna `actividad` era una celda de texto plano.
2. **Badge BANT en vivo.** Los 4 criterios BANT ya son Radio de 3 niveles, cuyo `desc` lleva el puntaje
   ("25 puntos" / "15 puntos" / "0 puntos"). La suma (0 a 100) da la franja: Lead Caliente desde 80,
   Lead Tibio desde 50 y Lead Frio por debajo. La franja debe verse en vivo mientras se marcan los radios
   y persistirse en el campo existente `estado_lead`.

## Decision

Ambas piezas se implementan **genericas y por configuracion**. El codigo no conoce SOLDARCO.

### 1. Nuevo tipo de columna de grid `"type":"activities"`

```json
{"id":"actividad","label":"Actividades","type":"activities","width":260,"assigneeFrom":"asesor"}
```

- **Persistencia.** La celda de la columna guarda un **arreglo JSON** dentro de la fila del grid, igual
  que una columna `multicheck` guarda un arreglo de ids. Las demas columnas de la fila no cambian y un grid
  sin esta columna no se ve afectado.
  ```json
  [{"id":"reunion","n":9,"label":"Reunion presencial","objetivo":"...","fecha":"2026-12-05",
    "asignacion":"Ana Perez","ts":"2026-12-01T02:06:53Z"}]
  ```
  Significado de cada clave:
  - `id`: id estable de la opcion del catalogo.
  - `n`: numero de la actividad en el catalogo.
  - `label`: foto del nombre al asignarla, para que la impresion siga legible si el catalogo cambia.
  - `ts`: momento de la asignacion, en UTC.

  Una celda vacia se guarda como `null`, de modo que `required` exige al menos una actividad.
- **Catalogo.** Si la columna no trae `options`, usa las 11 actividades del plan comercial
  (`FormGridActivities.DefaultCatalog`). Con `options` (`[{id,label,desc}]`) se reemplaza: el `desc` es la
  ayuda que se muestra en el mini formulario.
- **Asignacion por defecto.** `assigneeFrom` nombra un campo. Se busca primero en el propio formulario y,
  si el grid vive en un modal de gestion, en el formulario padre (nuevo parametro `ParentValues` del
  renderer hijo). Sin `assigneeFrom` se usa el usuario en sesion.
- **Logica pura** en `FormGridActivities`: Parse/Serialize, Upsert/Remove (una sola vez por id), Available,
  Summary y Validate.
- **Impresion y Excel** muestran el resumen legible: "9. Reunion presencial (2026-12-05, Ana)". La
  importacion de Excel, la plantilla de importacion y el llenado por agente de IA excluyen la columna.
- **Disenador.** El tipo "Actividades por linea" y el campo "Precargar la asignacion desde" quedan
  disponibles. El guardado de columnas re-emite `type` para activities y date (antes, re-guardar desde el
  disenador perdia el tipo date).
- **UI.** Desplegable con las actividades disponibles, chips verdes `.dfr-act-item` con ojo y equis, y
  mini formulario `.dfr-act-overlay` con z-index 1300 (el modal de gestion usa 1200). Los tokens visuales
  salen de la maqueta.

### 2. Puntaje en vivo en un Heading: `{"score":{...}}`

El OptionsJson de un **Heading** (que no usaba OptionsJson) puede declarar:

```json
{"score":{"fields":["bant_budget","bant_authority","bant_need","bant_timing"],"target":"estado_lead",
  "bands":[{"min":80,"label":"Lead Caliente","tone":"hot"},{"min":50,"label":"Lead Tibio","tone":"warm"},
           {"min":0,"label":"Lead Frio","tone":"cold"}]}}
```

- **Puntos.** Se toman, en este orden, del mapa opcional `points` (`{"campo":{"opcion":25}}`), del primer
  entero del `desc` de la opcion ("25 puntos"), y si no hay ninguno, 0. El maximo sale de las opciones,
  o de `max` si se declara.
- **Renderer.** Junto al titulo del Heading pinta el contador "x / 4" y el badge con la franja, por
  ejemplo "Lead Caliente - 90/100" con icono por tono, o "Faltan N criterio(s)" / "Sin calificar". Con
  cada cambio escribe la franja en `target`, y el numero en `scoreField` si se configuro. Si falta algun
  criterio, el destino queda vacio.
- **Servidor.** `FormResponseService` recalcula el puntaje en **cada guardado** (borrador y envio). Es la
  fuente de verdad. Se ejecuta **despues** del escalon de estados (`StatusLadderJson`): si ambos apuntan al
  mismo campo, gana el puntaje, que es la config mas especifica. Hoy FRM-CRM-LEAD tiene en prod un escalon
  viejo sobre `estado_lead`, con condiciones de Toggle "true", que al enviar escribiria "Inicial".
- **Descarte** (opcional, 2026-12-28). Dentro de `score`:
  `"discard":{"field":"estado_contacto","anyOf":["No responde","Fuera de alcance"],"label":"Lead descartado","tone":"cold"}`.
  Con una de esas opciones marcada, el resultado es "Lead descartado" con 0 criterios y 0 puntos, sin mirar la suma. Las
  respuestas de los criterios no se borran: al desmarcarla vuelve el puntaje. Sin la clave, o incompleta, no hay descarte.
- **Logica pura** en `FormScoreBadge`.

## Options Considered

### Columna `activities` vs. subformulario / tabla aparte por linea

| Dimension | Celda JSON (elegida) | Registro hijo por actividad |
|---|---|---|
| Complejidad | Baja: reusa el guardado de la fila | Alta: entidades, enlaces y borrados |
| Migracion | Ninguna | Tablas nuevas, dual |
| Reportes | Leer el JSON de la celda | SQL directo |

Los volumenes son pocos (11 actividades como maximo por linea) y la maqueta las trata como parte de la
linea. Si mas adelante se necesita reportar "actividades vencidas" entre registros, se agrega un lector
en Reporting sin cambiar el almacenamiento.

### Puntaje: codigo para FRM-CRM-LEAD vs. config generica

Un `if` por codigo de formulario violaria la regla de "sin codigo por cliente". La config en el Heading
reutiliza el `desc` que formularios_sol ya cargo en prod y sirve para cualquier otra calificacion por
puntos (encuestas, scoring de riesgo).

## Consequences

- Activar en prod requiere **config** (SQL de formularios_sol tras el deploy):
  - `type: activities` en la columna `actividad` de OPP y FRM-CRM-LEAD.
  - `{"score":...}` en el Heading `sec_bant` de FRM-CRM-LEAD.
- Las celdas `actividad` que tengan texto plano viejo se siguen mostrando en impresion y Excel. En el
  renderer se ven vacias, y al asignar la primera actividad de esa linea el texto se reemplaza.
- No se toca el header del modal de gestion ni `KeepEditable` (en pausa por decision del usuario el
  2026-11-30).

## Action Items

1. [x] Codigo, pruebas unitarias (`FormGridActivitiesTests`, `FormScoreBadgeTests`) y de integracion
   (`ScoreHeading_IsRecomputedOnServer_AndWinsOverLadder_ActivitiesRoundTrip`).
2. [ ] Deploy con OK del usuario.
3. [ ] formularios_sol aplica la config en prod y valida en CONTACTO CLIENTE.
