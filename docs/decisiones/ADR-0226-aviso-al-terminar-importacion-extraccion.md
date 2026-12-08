# ADR-0226: Aviso al terminar una importacion o extraccion (y enlace publico del libro por WhatsApp)

- Estado: Aceptado
- Fecha: 2026-12-07
- Modulo: Contenedor de datos (programaciones de importacion) + Extraccion de datos (drones) + Libros de indicadores
- Relacionados: ADR-0194 (MCP contenedores / programaciones), ADR-0168 (paso Notificar del dron), ADR-0158 D7
  (enlace publico /a/{token}), ADR-0171 (secuencia de tramos), ADR-0199 (paso de clasificacion), regla 6 (secretos),
  regla 9 (zona del tenant)

## Contexto

Las programaciones corren sin nadie mirando. El usuario quiere enterarse cuando terminan (o cuando fallan) y, en el
caso tipico, mandar a un grupo de WhatsApp el enlace publico del libro de indicadores que esos datos alimentan
("ya se cargaron las ventas de hoy: <enlace>"). Hoy solo existe el paso Notificar del dron, que exige una TAREA en el
contexto (lo deja "Crear actividad") y no sirve para un aviso de fin de corrida. Ademas el token del enlace publico
solo se guarda hasheado, asi que un aviso automatico no podia ponerlo.

## Decision

1. **"Avisar al terminar" por programacion** (`ImportProcess.NotifyJson`, `ImportNotifyConfig`): activo, cuando
   (siempre / solo ok / solo si hay cambios = insertadas + actualizadas > 0 / solo si fallo), canal (grupo de
   WhatsApp en texto libre, plantilla aprobada de WhatsApp a usuarios y numeros, correo a usuarios y correos,
   Telegram), mensaje y asunto con tokens `{corrida.resultado}`, `{corrida.insertadas}`, `{corrida.actualizadas}`,
   `{corrida.eliminadas}`, `{corrida.total}`, `{corrida.inicio}`, `{corrida.fin}`, `{corrida.detalle}`,
   `{proceso.nombre}`, `{contenedor.nombre}`, `{libro.nombre}`, `{libro.enlace}` y `{hoy}` / `{hoy-N}`. Fechas en la
   zona del tenant. Un token desconocido queda vacio (mismo criterio que los avisos de nodo).
2. **Disparo**: `ImportRunLog.CloseAsync/FailAsync` (cualquier disparo de la programacion) y
   `ScrapeFlowRunLog.CloseAsync/FailAsync` solo para corridas PROGRAMADAS del flujo. La fila resumen de una secuencia
   de tramos (correlationId `seq...`) avisa a las programaciones CON secuencia y suma los tramos programados desde su
   inicio; una corrida simple avisa a las programaciones SIN secuencia; un tramo con la secuencia en curso no avisa.
   Los registros por paso (Trigger=Manual) nunca avisan.
3. **Best-effort e idempotente**: el servicio `IImportProcessNotifyService` nunca lanza (salvo cancelacion), no cambia
   el resultado de la corrida y anota el resultado del envio en su detalle ("Aviso: ..." / "Aviso fallido: ...",
   recortado a 600). Un aviso por corrida: la corrida se reclama con `UPDATE ... SET notified_at = now WHERE id = @id
   AND notified_at IS NULL` (columnas nuevas `import_runs.notified_at` y `scrape_flow_runs.notified_at`); el que no
   reclama no envia. Si la condicion no se cumple no se marca nada.
4. **`{libro.enlace}`**: al generar o rotar el enlace publico, `AnalisisCompartirService` guarda tambien el token
   CIFRADO con DataProtection (`analisis_libro_tokens.token_protected`, regla 6; el hash sigue siendo lo unico que
   resuelve `/a/{token}`). El aviso toma el token vigente (no revocado ni vencido) del libro elegido, lo descifra y
   arma la URL absoluta. Enlaces generados antes de este ADR no tienen el cifrado: la UI lo advierte y pide rotarlo.
5. **Paso Notificar "aviso libre"** (`ScrapeNotificar.Config.AvisoLibre`): sin tarea en el contexto, con las variables
   del dron y tokens de la corrida en curso (`{flujo.nombre}`, `{corrida.inicio}`, conteos sumados de los pasos ya
   registrados, `{hoy}`). Destinos: usuarios elegidos, numeros sueltos, grupo o Telegram. El comportamiento con tarea
   (y SoloSiNueva) no cambia.
6. **UI**: boton "Al terminar" en cada programacion del Contenedor de datos y de la Extraccion de datos (modal
   compartido `ImportNotifyModal`) con "Enviar prueba" (datos de ejemplo, no toca corridas) y "Quitar aviso".
7. **Visor /a/{token} en celular**: componente `PublicLinkMeta` en el `<head>` estatico pone `<title>` y `og:*` con el
   nombre del libro (el visor no prerenderiza, asi que WhatsApp no veia nada); CSS movil con pestanas y tablas con
   scroll tactil.

## Opciones consideradas

- **Paso Notificar al final del dron** (ya existia): exige tarea y no cubre las importaciones del Contenedor ni el
  fallo de la corrida. Se extiende con "aviso libre" pero no reemplaza al aviso por programacion.
- **Aviso por un worker que barre corridas cerradas**: mas desacoplado, pero agrega latencia y otra pieza que vigilar;
  el cierre ya es el punto exacto y el reclamo atomico da la idempotencia sin worker.
- **Guardar el token del libro en claro**: descartado (regla 6, repo publico, enlaces que exponen datos del tenant).

## Consecuencias

- Una programacion puede avisar a un grupo con el enlace del libro sin que nadie edite el mensaje cada dia.
- El cierre de la corrida espera el envio (segundos); un canal caido no la bloquea mas que el timeout del canal.
- Si dos programaciones simples apuntan al mismo flujo, ambas avisan por cada corrida programada del flujo (la
  corrida del flujo no guarda que programacion la disparo). Aceptado: es un caso raro y el aviso dice el proceso.
- Migracion dual `AddImportProcessNotify` (solo ADD COLUMN, nullable).

## Addendum 2026-12-08 - MCP del aviso y del enlace publico (ECOREX.mcp, rama feat/mcp-terminar-tarea)

El MCP personal de tableros (ADR-0159) expone el aviso y el enlace como capa delgada sobre los mismos servicios:

- `ver_aviso_importacion` (lectura): config del aviso de una programacion + lineas de WhatsApp + libros (con/sin
  enlace vigente) + tokens disponibles.
- `guardar_aviso_importacion`: crea/edita (solo cambia lo enviado) o `quitar`. Valida con `ImportNotifyRules.Validar`.
- `probar_aviso_importacion`: `SendTestAsync` con la config guardada.
- `enlace_publico_libro`: `estado` / `generar` (rota el anterior; la URL se devuelve UNA vez) / `revocar`.

Decisiones: todo lo que sale HACIA AFUERA exige `confirmar=true` (dejar un aviso ACTIVO, probarlo, generar o
revocar un enlace); un aviso inactivo se puede guardar sin confirmar. Permisos: contenedor de datos View (ver) /
Edit (guardar, probar); el enlace solo lo genera/revoca un administrador (lo valida `AnalisisCompartirService`).
Escrituras auditadas (`mcp.contenedor.aviso.*`, `mcp.analisis.enlace.*`). Alcance por token de tenant. Test dual
`McpTablerosTests.AvisoImportacion`.
