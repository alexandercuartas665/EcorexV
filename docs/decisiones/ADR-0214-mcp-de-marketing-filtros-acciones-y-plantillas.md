# ADR-0214: MCP de marketing (filtros, motor de acciones y plantillas) y cerebro `marketing`

**Estado:** Aceptado
**Fecha:** 2026-11-28
**Decisores:** Alexander Cuartas (usuario), ECOREX.mcp

## Contexto

El MCP de tableros (ADR-0159) ya opera contactos del Directorio, flujos, formularios, contenedores, drones, agentes y
reportes, pero NO el marketing: los FILTROS del Cargador de contactos (000740, segmentos guardados sobre Terceros), su
MOTOR DE ACCIONES (ADR-0056/0170: pasos de correo y WhatsApp por ventanas de horario, sin repetir por dia) ni las
PLANTILLAS de correo (ADR-0175/0177) y de WhatsApp (ADR-0029/0102/0184/0186). El usuario quiere que una IA arme y
opere campanas por conversacion, con un cerebro guia propio.

Lo que encontramos al revisar el codigo y que el MCP debe cubrir:

- No habia vista previa del segmento ni simulacion del motor: solo se veia lo que paso despues de encender.
- El conteo del filtro (terceros + prospectos sin promover) NO es a quien envia el motor (solo terceros no inactivos).
- Un criterio con un campo mal escrito se IGNORABA en silencio (el filtro "traia a todos").
- Guardar filtros y plantillas de correo no auditaba.
- El motor envia correos y WhatsApp REALES: preparar es inocuo, encender no.

## Decision

1. **39 herramientas nuevas** en el MCP de tableros (token personal, como el resto), en dos parciales:
   `TableroMcpToolset.Marketing.cs` (filtros 6 + motor 12) y `TableroMcpToolset.MarketingPlantillas.cs` (correo 9 +
   WhatsApp 12). Permisos por modulo de la matriz de roles: `cargador-contactos`, `plantillas-correo`,
   `plantillas-whatsapp` (View/Create/Edit/Delete). Total del MCP: 234 -> 273.
2. **Capa delgada sobre los servicios reales**, sin duplicar logica:
   - Filtros: `IGestorContactosService` (+ metodo nuevo `PreviewFiltroAsync`: conteo del gestor, `alcance_motor`, con
     correo, con telefono E.164, muestra; mismo universo y mismo evaluador que el motor).
   - Motor: `IContactWorkflowService.SaveAsync` (upsert que conserva ids de paso y ventana, historial y dedupe). El MCP
     edita granular (agregar paso, editar paso, reemplazar ventanas, ordenar, quitar) reconstruyendo el request desde el
     DTO actual.
   - Plantillas: los toolsets del agente de plantillas (ADR-0175, `ITemplateAgentToolset`) para leer, verificar,
     guardar, someter a Meta, consultar estado y probar correo; `IEmailTemplateService` / `IWhatsAppTemplateService`
     para listar, archivar, importar de YCloud y probar WhatsApp.
3. **Criterios VALIDADOS** en el MCP: campo fijo conocido o de ficha existente (`f:clave`), operador soportado, valor
   cuando el operador lo pide, conector Y/O. Un campo desconocido se rechaza.
4. **Revision previa** (`revisar_acciones_filtro`, sin enviar): por paso, alcanzables y BLOQUEOS (plantilla
   inactiva/inexistente o que no pasa la verificacion, linea desconectada, plantilla WhatsApp no aprobada o de otra
   linea, encabezado de media sin archivo, variable sin mapear, sin ventanas, todas vencidas, horas iguales) mas
   advertencias (bajas, nadie alcanzable, pasos de otros tipos no revisados).
5. **Guardas (decision del usuario)**:
   - Todo nace APAGADO. `encender_acciones_filtro` exige `confirmar=true` Y revision sin bloqueos; queda auditado.
   - Con el motor ENCENDIDO, todo cambio que altere a quien o que se envia (criterios, agregar/editar paso, ventanas,
     orden; editar una plantilla de correo que usa un motor encendido) exige `confirmar=true`. Asi no se puede saltar
     la confirmacion del encendido editando un motor ya prendido.
   - `someter_plantilla_whatsapp` (crea la plantilla en la WABA real) y las pruebas (`prueba_plantilla_correo` solo al
     correo del propio usuario; `prueba_plantilla_whatsapp` a un telefono) exigen `confirmar=true`.
   - Archivar una plantilla en uso y eliminar un filtro con motor exigen `confirmar=true`.
   - Una plantilla de correo que no pasa la verificacion (p.ej. sin `{enlace_baja}`) NO se guarda por el MCP.
6. **Pasos soportados en v1: correo y WhatsApp.** Llamada IA, conectar y redes se ven (`ver_acciones_filtro`) pero se
   configuran en la pantalla; el MCP solo les cambia la etiqueta.
7. **Auditoria** `mcp.marketing.*` (filtros, plantillas, pruebas, encender/apagar) con el actor del token, ademas de la
   que ya escriben los servicios (motor y someter).
8. **Cerebro `marketing`** (`docs/vault-mcp-marketing/`, 12 notas: modelo mental, canales, seguridad, trampas, 6 recetas
   y la referencia MK11 generada del codigo con `gen_referencia_codigo.py --tema marketing`). `marketing` se suma a los
   temas sugeridos de `guia_ecorex` y la guia general lo enlaza. Se publica como plantilla de cerebro marcada "Guia
   MCP" con tema `marketing` (por la consola o por la API de plataforma de ADR-0213).

## Alternativas descartadas

- **Reimplementar en el MCP la logica de plantillas**: se habria desalineado del agente de plantillas (verificador,
  preheader, envio de prueba con firma y enlace de baja de prueba). Se reusa el toolset.
- **Permitir encender sin confirmacion** o **solo preparar** (el usuario eligio encender con confirmacion y revision).
- **Subir la logica de revision al servicio del motor**: valida pero ampliaba el alcance; queda en el MCP (es lo que la
  IA necesita para pedir aprobacion). Puede moverse a un servicio si la pantalla tambien la quiere.

## Consecuencias

- Una IA puede segmentar, redactar, preparar, revisar, encender y seguir una campana sin abrir la pantalla, pero no puede
  enviar nada sin la aprobacion explicita del usuario.
- La revision evalua las fechas de las ventanas en UTC (puede diferir un dia de la zona del tenant cerca de medianoche)
  y no prueba el servidor de correo ni el saldo de WhatsApp: se ve en `ultimas_ejecuciones_filtro`.
- Pendiente (no v1): pasos de llamada IA por MCP, una "corrida de prueba" del motor sobre un contacto, y la revision
  previa como servicio compartido con la pantalla.
