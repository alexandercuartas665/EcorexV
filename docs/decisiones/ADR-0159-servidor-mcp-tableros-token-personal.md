# ADR-0159: Servidor MCP de tableros para IAs externas, con token PERSONAL por usuario

**Status:** Accepted (Fase 1)
**Date:** 2026-11-08
**Deciders:** Alexander Cuartas (dev principal)

## Contexto

El usuario quiere que una IA externa (Claude, Gemini, ChatGPT...) opere el modulo de tareas:
consultar tableros, crear/comentar/mover tareas y avanzar los pasos de los flujos (BPMN).

Ya existia un adaptador MCP (`POST /api/mgmt/agent/mcp`, ADR-0057), pero NO sirve para usuarios finales:

- Se abre con `ECOREX_MGMT_API_KEY`: clave de PLATAFORMA, cross-tenant, sin identidad de usuario
  (actua como `Guid.Empty`; la auditoria registra QUE, no QUIEN).
- La visibilidad de tableros/tareas (ADR-0117 tableros restringidos, ADR-0136 alcance por usuario,
  ADR-0038 pasos ruteados) depende del usuario actual: sin usuario, la IA veria todo.
- Expone TODOS los toolsets del agente interno (incluido el autor de formularios), y las herramientas de
  tareas (`TasksToolset`) estan atadas a una conversacion de WhatsApp (adjuntos, cliente, reenvio de PDF).
- Protocolo 2024-11-05.

Ademas, al revisar `TenantApiToken` (ADR-0058) se encontro que el Bearer de `/api/config` aceptaba
CUALQUIER token activo sin mirar su `Scope`: reutilizar la tabla para tokens de usuario habria abierto la
API de configuracion (alcance admin) a cualquier usuario.

## Decision

1. **Token PERSONAL** sobre `TenantApiToken` (sin tabla nueva): columna `TenantUserId` (nullable) +
   `Scope = "mcp:tableros"`. Lo emite/revoca cada usuario para si mismo en `/conectar-ia` (enlace
   "Conectar IA" en la barra superior). Solo se guarda el hash SHA-256; el valor se muestra una vez.
   Tope de 10 activos por usuario. Emision/revocacion auditadas (`mcp.token.*`).
   - `IPersonalAccessTokenService.ResolveAsync` exige: token activo + alcance pedido + con dueno +
     usuario `Active` + tenant no suspendido/bloqueado/cerrado. Es la unica lectura cross-tenant (por hash).
2. **Separacion estricta de alcances**: `/api/config` solo acepta tokens `Scope == "admin"` y SIN dueno;
   su emision fuerza `admin` y su listado/revocacion ignoran los personales. El MCP solo acepta
   `mcp:tableros` personales.
3. **Endpoint nuevo `POST /api/mcp/tableros`** (`McpTablerosEndpoints`): MCP Streamable HTTP 2025-06-18
   (negocia 2025-03-26 / 2024-11-05), respuesta JSON directa, sin sesiones; GET/DELETE -> 405;
   notificaciones -> 202; sin token -> 401 + `WWW-Authenticate: Bearer`. Publica `instructions` y
   `annotations.readOnlyHint` por herramienta.
4. **`TableroMcpToolset`** (Application/Mcp), capa DELGADA sobre `IActivityBoardService`,
   `ITaskItemService` e `IWorkflowInboxService`. NO se registra como `IAgentToolset` (no entra al catalogo
   de agentes internos ni al MCP de `/api/mgmt`). 15 herramientas:
   - Lectura: `listar_tableros`, `ver_tablero`, `buscar_tareas`, `ver_tarea`, `mis_pasos_pendientes`,
     `listar_conceptos`, `listar_usuarios`.
   - Escritura: `crear_tarea` (por concepto -> arranca su flujo), `mover_tarea`, `comentar`,
     `asignar_tarea`, `checklist`, `registrar_tiempo`, `tomar_paso`, `completar_paso`.
5. **Actua COMO el usuario**: `actorUserId` = PlatformUser del token; bitacora "Nombre (via IA)";
   auditoria `mcp.tableros.{tool}` (actor humano) en cada escritura exitosa.
6. **Visibilidad = la del tablero**: Owner/Admin todo; si no, lo suyo (encargado, asignado M:N o paso de
   flujo ruteado) o tareas de un tablero visible cuyo alcance no lo limita. Sin acceso se responde igual
   que "no existe".
7. **Regla de flujo**: una tarea con flujo `Running` NO se mueve de columna a mano (`mover_tarea` se
   niega y sugiere `completar_paso`). `completar_paso` reusa el motor: compuerta atendida por destino
   (ADR-0072), opciones de aprobacion, y el formulario obligatorio (ADR-0077) lo sigue exigiendo el motor.
   Pasos atendidos por un agente interno no se cierran desde el MCP.

## Consecuencias

- Clientes compatibles HOY (Bearer en header): Claude Code, Gemini CLI, Gemini aplicacion/Code Assist y Codex
  (estos dos ultimos via `mcp-remote`), Claude Desktop (via `mcp-remote`). La pagina `/conectar-ia` entrega los
  snippets listos. La variante `mcp-remote` para Gemini es el respaldo cuando la forma `httpUrl` del CLI falla.
- claude.ai web y ChatGPT (conectores remotos) exigen OAuth 2.1 -> **Fase 2** (no incluido).
- Migracion aditiva dual (PG + SQL Server): `AddPersonalMcpTokens` (columna nullable + indice).
- Pruebas: `McpTablerosTests` (matriz dual) cubre resolucion/revocacion/alcance/usuario inactivo,
  aislamiento de tablero restringido entre usuarios, y la regla de flujo (no mover, tomar y completar).

## Addendum 2026-11-09 (pruebas E2E en BITCODE local)

- Directorio: nuevas tools `buscar_contacto`, `crear_contacto` (reusa la deduplicacion de DirectorioToolset) y
  `vincular_contacto` (ITaskItemService.SetContactTerceroAsync). Total 18 herramientas.
- `crear_tarea` en tenants que clasifican SOLO por concepto (sin tipos de actividad activos): sin 'concepto'
  usa el unico concepto ligado al tablero; si no hay uno claro, devuelve la lista para elegir.
- BUG del motor corregido: `StartInstanceAsync` guardaba como iniciador el id de PLATAFORMA (lo que pasan
  UI/tablero/MCP); un paso "hereda al iniciador" quedaba sin encargado. Ahora se normaliza a TenantUser.

## Addendum 2026-11-09 (b): gestion de contactos del Directorio

- Las tools del Directorio pasan a un archivo parcial propio (`TableroMcpToolset.Directorio.cs`). Nuevas:
  `ver_contacto`, `editar_contacto`, `nota_contacto`, `vincular_persona_empresa`, `contacto_interno`,
  `tareas_del_contacto`, `listar_campos_contacto`, `inactivar_contacto`, `reactivar_contacto`; `buscar_contacto`
  gana filtros (tipo, ciudad, sector, estado) y busca por digitos del telefono. Total 27 herramientas.
- Capa delgada sobre ITerceroService / ITerceroVinculoService / ITerceroFieldService. Sin migraciones.
- Permisos: cada tool del Directorio respeta la matriz de roles del usuario (View/Edit/Delete del modulo
  `directorio-general` y los sub-permisos crear-empresa / crear-cliente / crear-sospechoso), igual que la pantalla.
  Esto tambien cierra un hueco: `crear_contacto` no miraba los sub-permisos.
- No duplicar: `editar_contacto` rechaza un NIT o telefono (ultimos 10 digitos) que ya sea de otro contacto activo;
  `contacto_interno` liga la persona existente (misma cedula, email o telefono) en vez de crearla.
- Rastro: cada cambio deja nota en la ficha a nombre de "Usuario (via IA)" y la auditoria `mcp.tableros.*` guarda
  antes/despues (`McpToolResult.AuditBefore/AuditAfter`).
- Baja logica: `inactivar_contacto` exige motivo, pone Estado=Inactivo (nunca DELETE) y se anuncia con
  `destructiveHint=true` para que el cliente pida confirmacion; `reactivar_contacto` la revierte.
- Ligar persona -> empresa es visible en AMBOS directorios: si la persona no tiene empresa queda como contacto
  principal (EmpresaId, lo unico que muestra el Clasico); si ya tiene otra, vinculo M:N (Modular).
- Campos repetidos en varias fichas (ej. base.direccion / fiscal.direccion): se aceptan como `ficha.clave` y la
  ambiguedad se responde con las opciones; `listar_campos_contacto` devuelve `clave_completa`.
- Fuera de alcance: fusionar duplicados, importar contactos desde Excel por la IA.

## Addendum 2026-11-12 - Autoria de flujos y formularios por la IA (v0.16.304)

- La IA ahora CREA flujos y formularios nuevos desde el MCP (no solo opera tableros/tareas). 13 herramientas de
  flujo nativas + el toolset de formularios existente puenteado. (Correccion de la revision 2026-11-12: el texto
  original decia "40 en total"; eran 40 NATIVAS + 46 puenteadas. Tras la revision: ver addendum siguiente.)
- Flujos (`TableroMcpToolset.Flujos.cs`, capa delgada sobre IWorkflowDesignService + IWorkflowEngine):
  `listar_flujos`, `ver_flujo`, `crear_flujo`, `agregar_nodo`, `renombrar_nodo`, `conectar_nodos`,
  `condicion_ruta`, `asignar_encargado_nodo`, `poner_formulario_a_nodo`, `eliminar_nodo` (destructiveHint),
  `importar_bpmn`, `publicar_flujo`, `enganchar_flujo_a_concepto`. Los ids de nodo/arista se devuelven en cada
  paso para encadenar. `enganchar_flujo_a_concepto` fija `actividad_subcategorias.workflow_definition_id` (unica
  escritura directa, guardada: valida la definicion y avisa si no esta publicada).
- Formularios: se PUENTEA el `IFormAuthoringToolset` (ADR-0067) tal cual (`TableroMcpToolset.Formularios.cs`),
  que antes solo salia por el MCP de administracion (/api/mgmt, llave de admin, actor "Sistema"). Ahora esas
  mismas herramientas (`create_form`, `apply_form_spec`, `add_container`, `add_question`, `activate`...) corren
  COMO el usuario del token. Conservan sus nombres nativos. El error estructurado (`ok:false`) se mapea a error MCP.
- Permisos: la autoria respeta la matriz de roles del usuario sobre los modulos `flujos` y `formularios`
  (View para leer; Create para crear flujo/importar; Edit para disenar; Delete para `eliminar_nodo`). Owner/Admin
  y usuarios sin rol = sin restriccion, igual que la pantalla (Flujos.Ver, Formularios.Disenar = View+Edit).
- Auditoria: toda escritura (no readonly) se registra en `mcp.tableros.*` con el usuario como actor.
- Pruebas duales (PG + SQL Server): construir un flujo completo (crear -> nodo -> conectar -> encargado por campo
  -> formulario obligatorio -> publicar -> enganchar a concepto) y el gate de permisos flujos/formularios + el
  mapeo del puente (corre como el usuario, ok:false -> error).

## Addendum 2026-11-12 (c) - Revision de seguridad y suficiencia (v0.16.304, misma rama)

Revision completa contra el codigo y en vivo (inventario en `docs/mcp/INVENTARIO-MCP.md`). Correcciones:

- SEGURIDAD: el puente exponia las 46 herramientas de `IFormAuthoringToolset`, incluida `list_tenants`, que lee
  TODOS los tenants con `IgnoreQueryFilters` -> cualquier usuario (y los sin rol son "sin restriccion") podia
  enumerar los tenants de la plataforma con su token personal. Ahora el puente usa una LISTA PERMITIDA (40):
  quedan fuera `list_tenants` (cross-tenant), `list_menu_views`/`list_menu_nodes`/`set_module` (menu del tenant,
  otro permiso) y `create_data_container`/`add_container_rows` (escritura en Contenedor de datos, otro permiso).
  Una herramienta nueva del toolset no se expone sola. Nunca se integro ni desplego la version insegura.
- FLUJOS ROTOS POR IA: `crear_flujo` nace con inicio->fin conectados y no habia como quitar una conexion; como el
  motor sigue TODAS las salidas de un nodo que no es compuerta, insertar un paso dejaba una rama paralela al fin.
  Nuevo: `agregar_nodo` con `desde_nodo_id`/`hasta_nodo_id` INSERTA y quita la conexion directa (conserva su
  condicion) y `eliminar_conexion`.
- ENCARGADO POR POLITICA SIN SALIDA: `origen=politica` no tenia como asignar cargos. Nuevo `asignar_cargo_nodo`
  (IWorkflowNodePolicyService; responde las opciones validas si el cargo no existe). `ver_flujo` muestra cargos.
- EDITAR UN FLUJO PUBLICADO: nuevo `nueva_version_flujo` (EnsureDraftAsync; copia formularios, reglas y cargos); al
  publicar, el motor re-apunta los conceptos a la version nueva.
- REVISION DEL GRAFO: `ver_flujo` devuelve `avisos` (rama paralela involuntaria, nodo sin entrada/salida, compuerta
  con <2 salidas, paso por politica sin cargo, sin pasos de tarea) y `publicar_flujo` se niega con avisos salvo
  `forzar=true` (visto bueno del usuario). Validado sobre flujos reales: 0 falsos positivos.
- Conjuntos `ReadOnlyTools`/`DestructiveTools` siempre dentro de lo expuesto. Total: 15 nucleo + 12 directorio +
  16 flujos + 40 formularios = 83 herramientas.
- Pruebas: `McpTablerosTests` dual 20/20 (nuevas: puente seguro e integridad del catalogo). En vivo: 83 tools,
  0 problemas de catalogo, `list_tenants` -> desconocida.

## Fuera de alcance (siguientes fases)

- OAuth 2.1 (Authorization Server + metadata `/.well-known/oauth-protected-resource`) para ChatGPT/claude.ai.
- Llenar formularios de paso (runtime) desde la IA (hoy el motor lo exige y el usuario lo diligencia en la app;
  la AUTORIA de formularios ya la cubre este addendum).
- Rate limiting por token y permisos finos por herramienta (p.ej. token de solo lectura).
- Que un Owner/Admin vea y revoque los tokens personales de otros usuarios.

## Adenda 2026-12-06 (v0.16.449): Conectar IA reorganizado

- **Nueva conexion en modal.** /conectar-ia muestra solo "Mis conectores" (filtro Todos/Activos/Revocados) y un
  resumen de capacidades; "+ Nueva conexion" abre un modal (tipo IA de tableros o Maquetas, nombre, token una sola
  vez y configuraciones por cliente). El MCP de WhatsApp se sigue creando por linea en /lineas.
- **Eliminar conectores revocados.** `TenantApiToken` pasa a `ISoftDeletable` (migracion aditiva dual
  `AddTenantApiTokenSoftDelete`: is_deleted, deleted_at, deleted_by_tenant_user_id). Solo se elimina un token YA
  revocado y propio (`DeleteRevokedAsync`, `DeleteAllRevokedAsync`), con auditoria `mcp.token.delete`; un token
  activo primero se revoca, para que eliminar nunca corte una conexion por sorpresa. La resolucion del Bearer
  (MCP y API de configuracion) exige ademas `!IsDeleted`.
- **Ayuda general en modal.** "Ayuda y capacidades" (pestanas Que puede hacer / Como conectar / Chatea con tus
  maquetas / Seguridad) reemplaza la guia suelta de maquetas. La lista de capacidades sale del catalogo VIVO de
  los tres servidores (`GetSpecs`, ReadOnlyTools, DestructiveTools) agrupado por area con `McpHelpCatalog`
  (ejemplos de prompts por area, marcas "solo lee" / "confirma"); lo que no encaje cae en "Otras herramientas",
  asi la ayuda no se desactualiza al agregar herramientas. `?guia=maquetas` abre la ayuda en la pestana de maquetas.
