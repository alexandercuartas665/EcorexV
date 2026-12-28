# ADR-0200: Cerebros como modulo propio (categorias, vinculo N:M con maquetas, siembra del Super Admin)

Fecha: 2026-11-22
Estado: Aceptada (olas 1-3 en produccion: v0.16.374 y v0.16.378/379; ola 4 construida en la rama)
Version: ola 1 = v0.16.374; olas 2 y 3 = v0.16.378 (desplegadas con v0.16.379); ola 4 la asigna el dev principal
Relacionado: ADR-0183 (cerebro digital de la maqueta), ADR-0182 (MCP de maquetas), ADR-0062 (plantillas globales
+ activacion por tenant), ADR-0013 (concurrencia optimista portable)

## Contexto

El cerebro digital (ADR-0183) nacio "uno por proyecto de maqueta" y funciono bien (VISAL: 308 notas importadas de
Obsidian). El usuario quiere usar los cerebros para MAS cosas: bases de conocimiento, procesos, clientes, sin que
existan maquetas. Pidio (2026-11-22):

- Separar los cerebros del modulo de maquetas: un modulo "Cerebros" con las tarjetas de TODOS los cerebros.
- Seguir viendolos en las maquetas: desde una maqueta se vinculan uno o varios cerebros, como tarjetas que se abren
  en un modal grande.
- Categorias para los cerebros.
- El Super Admin siembra cerebros a los tenants; los sembrados pueden quedar bloqueados (solo el Super Admin los
  administra).

Decisiones del usuario sobre la propuesta (todas las recomendadas):

1. Todos en el tenant ven todos los cerebros; solo Owner/Admin crea, edita, archiva y vincula.
2. Un cerebro sembrado bloqueado es SOLO LECTURA total, con "Duplicar como propio".
3. Los bloqueados se sincronizan cuando el Super Admin publica una version nueva; los libres nunca.
4. Categorias: lista administrable por el tenant + categorias sembradas por el Super Admin.

## Decision

Se construye en 4 olas, cada una con su version:

| Ola | Alcance |
|---|---|
| 1 | Cerebro como agregado propio, categorias, migracion de datos y modulo Cerebros (galeria + pagina) |
| 2 | Vinculo desde la maqueta: tarjetas de cerebros vinculados, modal grande y "Vincular cerebro" |
| 3 | Plantillas del Super Admin: siembra a todos / por plan / tenants elegidos, bloqueo y sincronizacion |
| 4 | MCP por cerebro (`listar_cerebros`, parametro `cerebro`), sin romper `proyecto` |

### Ola 1 (esta entrega)

1. **Modelo** (migracion dual `AddBrainsModule`, PostgreSQL + SQL Server):
   - `Brain : TenantEntity, ISoftDeletable, IVersioned`: `Slug` (40, unico por tenant entre los activos, indice
     filtrado), `Name` (150), `Description` (600), `CategoryId?`, `CreatedByName`.
   - `BrainCategory : TenantEntity, ISoftDeletable`: `Name` (80, unico por tenant entre las activas), `Color`
     (#RRGGBB), `SortOrder`.
   - `MockupProjectBrain : TenantEntity` (fila de enlace N:M): `MockupProjectId`, `BrainId`, `SortOrder`. El de menor
     orden (entre los cerebros activos) es el PRINCIPAL de la maqueta. Desvincular borra la fila (no es un agregado).
   - `MockupNote` y `MockupNoteLink` cambian `MockupProjectId` por `BrainId` (se renombra la columna; la FK pasa de
     `mockup_projects` a `brains`). Los nombres de clase/tabla de las notas se conservan para no tocar mas codigo.
2. **Migracion de datos** (en la misma migracion, SQL por proveedor): cada maqueta que ya tenia notas recibe
   "Cerebro de {nombre}" con el **MISMO Id que el proyecto**, en la categoria "Maquetas" (una por tenant) y vinculado
   como principal. Las notas ya apuntan a ese Id al renombrar la columna, y los adjuntos del gestor de archivos usan
   el Id como llave del duenio (`Ref1`), asi que **no se mueve ningun binario**. Maqueta archivada -> cerebro
   archivado. Maqueta sin notas -> sin cerebro (se crea desde su pestana).
3. **Servicios**: `IMockupBrainService` (notas, grafo, adjuntos, vault, papelera) resuelve por **slug del cerebro**.
   `IBrainService` nuevo: galeria (con notas y maquetas vinculadas), crear/editar (concurrencia optimista)/archivar,
   categorias (archivar una deja sus cerebros sin categoria, en la misma transaccion), principal de una maqueta,
   crear el cerebro de una maqueta, vincular/desvincular. Todo auditado (`cerebro.*`).
4. **UI**: menu "Cerebros" debajo de "Maquetas" (backfill idempotente `EnsureCerebrosMenuItemAsync`).
   `/cerebros` = galeria de tarjetas con chips por categoria, busqueda, alta/edicion y administracion de categorias.
   `/cerebros/{slug}` = el mismo editor del cerebro (componente `MaquetaCerebro`) a pantalla completa; un
   `[[pantalla.html]]` abre esa pantalla en la maqueta principal vinculada. La pestana Cerebro de la maqueta abre su
   cerebro PRINCIPAL (con enlace "abrir en Cerebros"); si no tiene, Owner/Admin lo crea con un clic.
5. **MCP (compatibilidad)**: las herramientas de notas siguen recibiendo `proyecto`; se resuelve al cerebro principal
   de esa maqueta (o, si no hay maqueta con ese slug, a un cerebro con ese slug). Sin cerebro vinculado, el error lo
   explica.

### Ola 2 (vinculo desde la maqueta)

1. La pestana del editor pasa a llamarse **"Cerebros (N)"** y muestra TARJETAS de los cerebros vinculados (activos),
   el principal primero con su marca. Cada tarjeta abre el cerebro completo (mismo componente `MaquetaCerebro`) en un
   **modal grande** (96% de la pantalla), con enlace "Abrir en Cerebros". Cerrar el modal pregunta si hay una nota sin
   guardar (`CanCloseAsync`).
2. Owner/Admin: **"Vincular cerebro"** abre un selector con los cerebros del tenant no vinculados (busqueda) y permite
   "Crear y vincular" uno nuevo; en cada tarjeta, **"Hacer principal"** y **"Desvincular"** (con confirmacion; el
   cerebro sigue en el modulo). Sin cerebros: "Crear el cerebro de esta maqueta" o "Vincular uno existente".
3. "Nota de esta pantalla" abre el cerebro PRINCIPAL en el modal con la nota de la pantalla (`InitialPageFile`);
   `?tab=cerebro&nota=X` abre esa nota en el principal; un `[[pantalla.html]]` cierra el modal y lleva a la pantalla.
4. Servicio: `ListForMockupAsync` (vinculados con notas, principal primero) y `SetPrimaryAsync` (el elegido queda con
   orden 0 y el resto conserva su orden relativo, en una sola transaccion; auditado `cerebro.principal`).

### Ola 3 (cerebros plantilla del Super Admin)

1. **Modelo** (migracion dual `AddBrainTemplates`, sin datos):
   - `BrainTemplate : BaseEntity` (PLATAFORMA, sin tenant): nombre, descripcion, categoria (nombre + color con que llega
     al tenant), `IsLocked`, destinos (`TargetMode` all | plans | tenants + `TargetIdsJson`), `PublishedVersion`,
     `PublishedAt`, `IsArchived`. `BrainTemplateNote` (titulo unico por plantilla, cuerpo markdown; cascada).
   - `Brain` suma `SourceTemplateId` (sin FK: la plantilla vive fuera del tenant), `IsLocked` y `TemplateVersion`.
2. **Super Admin** (`/cerebros-plantilla`, policy PlatformOperator, menu de plataforma): crear/editar/archivar
   plantillas, notas (editor e importar vault de Obsidian), destinos (todas las empresas activas, las de ciertos
   planes con suscripcion vigente, o elegidas) y **Publicar**: sube la version y muestra el resultado por empresa
   (sembrado, sincronizado, omitido, error). Todo auditado (`cerebro.plantilla.*`).
3. **Siembra por tenant**: `BrainTemplatePublisher` aplica la plantilla con `IBrainService.ApplyTemplateAsync` DENTRO
   del contexto de cada empresa (`AmbientTenantContext` + scope propio): el filtro global sigue activo, cada empresa es
   su propia transaccion (cerebro, notas, enlaces y auditoria con el usuario de plataforma) y un fallo no detiene a las
   demas. Crea el cerebro (categoria por nombre, la crea si falta) o, si existe y esta BLOQUEADO, lo sincroniza: nombre,
   categoria y notas por titulo (crea, actualiza, archiva las que ya no estan) recalculando enlaces. Una copia LIBRE
   (o archivada por el tenant) se omite: nunca se pisa.
4. **Candado**: con `IsLocked` el tenant (incluso Owner/Admin) no puede crear/editar/archivar/restaurar notas, importar
   ni subir/borrar adjuntos (`MockupBrainService`), ni editar/archivar el cerebro (`BrainService`); si puede verlo,
   vincularlo a maquetas, exportarlo y chatear. La UI muestra "Cerebro de la plataforma" / "Solo lectura" y oculta las
   acciones de escritura (`MaquetaCerebro.ReadOnly`), tambien en el modal de la maqueta.
5. **Duplicar como propio** (`DuplicateAsync`, Owner/Admin): copia editable del cerebro (notas activas y enlaces; los
   adjuntos NO se copian), sin plantilla ni candado, en la misma categoria.
6. **Limitacion**: la siembra no lleva adjuntos (imagenes/PDF) ni se dispara sola al crear una empresa nueva; el Super
   Admin vuelve a publicar.

### Ola 4 (MCP por cerebro)

1. Nueva herramienta de solo lectura **`listar_cerebros`** (filtro opcional `texto`): slug, nombre, descripcion,
   categoria, notas, `solo_lectura`, `sembrado_por_plataforma` y maquetas vinculadas (con `principal`).
2. Las 8 herramientas de notas (`listar_notas`, `buscar_notas`, `ver_nota`, `crear_nota`, `editar_nota`,
   `grafo_cerebro`, `listar_adjuntos`, `ver_adjunto`) aceptan **`cerebro`** (slug) con prioridad sobre `proyecto`, que
   sigue funcionando (cerebro principal de la maqueta; un slug de cerebro tambien sirve). Sin ninguno: si la empresa
   tiene un solo cerebro se usa ese; si hay una sola maqueta, su principal; si no, el error pide `cerebro`.
3. Las respuestas devuelven `cerebro` (slug) y los enlaces apuntan a `/cerebros/{slug}` (antes a la maqueta).
4. Los cerebros de solo lectura se leen por MCP; escribir devuelve el error del candado (el servidor ya lo exigia).
5. Instrucciones del servidor MCP y prompts de "Chatear con Claude" hablan de `cerebro={slug}`. Sin migracion.

## Consecuencias

- Un cerebro vive solo o vinculado a varias maquetas; las notas ya no dependen del proyecto.
- Las maquetas nuevas no traen cerebro automatico: se crea o (ola 2) se vincula uno existente.
- El `Down` de la migracion solo es fiel mientras los cerebros sean los migrados (Id = proyecto); con cerebros
  nuevos con notas, volver atras falla en la FK (aceptado: no se planea revertir en prod).
- RLS: igual que las tablas del cerebro de ADR-0183, la defensa es el filtro global por tenant + soft-delete.
- Prueba: `BrainsModuleTests` (dual) baja la migracion, siembra una maqueta con notas y enlaces en el esquema viejo y
  la vuelve a subir; ademas catalogo, vinculos y aislamiento entre tenants.

## Adenda 2026-12-07 (v0.16.450): carpetas en los cerebros

**Problema.** El cerebro no tenia carpetas: al importar un vault de Obsidian la ruta de cada `.md` solo quedaba como
dato informativo (`ImportedFrom`), la lista era plana y ordenada por ultima edicion (todo "se desparramaba"), los
adjuntos con el mismo nombre en carpetas distintas se omitian y la exportacion salia en una sola carpeta.

**Decision.**
- `MockupNote.Folder` (ruta estilo Obsidian "A/B", null = raiz) + tabla `brain_folders` (una fila por carpeta y por
  cada ancestro; unica por `(tenant, cerebro, path_key)` en minusculas). Las carpetas vacias no se pierden.
- El titulo sigue unico en todo el cerebro: los `[[enlaces]]` y el grafo se resuelven por titulo, no por ruta (igual
  que Obsidian). La carpeta es solo organizacion.
- Adjuntos: la carpeta va en `StoredFile.Ref2` = Id de la carpeta (estable al renombrar/mover; cabe en los 60 de
  Ref2 y entra en el indice unico del gestor de archivos). `![[nombre]]` repetido resuelve: ruta escrita -> carpeta
  de la nota -> raiz.
- Importar conserva carpetas (quita la carpeta raiz del ZIP si todo esta dentro de una) y las entradas de directorio
  (carpetas vacias). Sin "sobrescribir", una nota existente SIN carpeta solo se ubica en la del vault (contenido
  intacto): asi se recuperan las carpetas de los cerebros importados antes. Exportar sale con las mismas carpetas.
- Mover nota, renombrar/mover carpeta (con subcarpetas, notas activas y archivadas, en una transaccion) y borrar
  carpeta SOLO vacia (sin notas activas ni adjuntos). La fila de carpeta es metadato, no agregado: se borra fisica,
  vacia y auditada (`maqueta.carpeta.*`, `maqueta.nota.mover`).
- UI: arbol plegable con arrastrar y soltar (notas y carpetas), selector "Carpeta" en la nota, vista "Recientes".
  MCP de maquetas: `listar_carpetas`, `mover_nota`, `mover_carpeta`, `carpeta` en `crear_nota`/`editar_nota`/`listar_notas`.
- Migracion `AddBrainFolders` dual, solo aditiva. Mover una nota sube su Version (concurrencia optimista): la UI
  adopta la version nueva si solo cambio la carpeta, para no dar falsos conflictos al guardar.
- Prueba: `BrainFolderTests` (reglas puras, vault y exportacion ida y vuelta) y `MockupBrainTests.Carpetas_*` (dual,
  incluye aislamiento entre tenants).

## Actualizacion 2026-12-28: carpetas en las plantillas y en lo importado antes

Los cerebros sembrados por la plataforma se veian con todas las notas sueltas: la plantilla no guardaba la carpeta.

- `BrainTemplateNote.Folder` (migracion dual `AddBrainTemplateNoteFolder`, solo agrega una columna): importar un vault la
  llena, la siembra crea las carpetas en el cerebro de la empresa y, si esta bloqueado, quita las que ya no usa ninguna
  nota. "Notas" de la plantilla muestra el arbol y deja editar la carpeta.
- Las plantillas existentes no tienen de donde deducir la carpeta: hay que REIMPORTAR su vault y volver a publicar.
- Cerebros propios importados antes de v0.16.450: las notas conservan la ruta en `ImportedFrom`. Si el cerebro no usa
  carpetas, el arbol ofrece "Organizar en carpetas", que las ubica en una transaccion auditada
  (`maqueta.carpeta.organizar`). No es automatico: si ya hay carpetas, una nota en la raiz es decision del usuario.
