# ADR-0213: Token y API de plataforma (publicar cerebros plantilla y subir maquetas sin la consola)

**Estado:** Aceptado
**Fecha:** 2026-11-28
**Decisores:** Alexander Cuartas (usuario, operador de plataforma), ECOREX.mcp

## Contexto

Los cerebros plantilla (ADR-0200 ola 3; la guia `guia_ecorex` y los cerebros por tema de ADR-0204/0211) solo se
actualizan desde la consola Super Admin: `/cerebros-plantilla` -> Notas -> importar el ZIP del vault -> Publicar ->
Confirmar. Las maquetas de una empresa (ADR-0179/0182) solo se suben con un token PERSONAL de esa empresa
(`integ:maqueta`). Para que una IA o un script mantenga la guia al dia habia que abrir el navegador con la sesion del
operador de plataforma y "clickear" la consola, y para subir una maqueta a otra empresa habia que pedir un token en
cada empresa.

La unica llave scripteable hasta hoy es de **tenant** (`TenantApiToken`: config API ADR-0058, MCP personal ADR-0159,
maqueta ADR-0176). Una llave de tenant nunca puede sembrar en todas las empresas: eso es una accion de **plataforma**
(regla inviolable: PlatformAdmin es el unico acceso cross-tenant, auditado).

## Decision

1. **Entidad nueva `PlatformApiToken`** (metadato de plataforma, NO `TenantEntity`, sin filtro global): dueno
   `PlatformUserId`, `Name`, `TokenHash` (SHA-256 hex, UNICO), `Scope`, `CreatedAt`, `LastUsedAt`, `RevokedAt`.
   Un solo alcance en v1: **`platform:publish`** (una sola llave para entregar; habilita cerebros y maquetas). Se
   reusa `ApiTokenHasher` (prefijo `ecx_`, 32 bytes aleatorios). Migracion dual (PG + SQL Server).
2. **`IPlatformApiTokenService`** (espejo de `PersonalAccessTokenService`): emitir (solo un PlatformUser ACTIVO con
   `PlatformRole`; valor en claro UNA vez; tope de 10 activos por operador), listar (metadatos, nunca el valor),
   revocar (idempotente) y resolver. Resolver exige token activo + alcance + que el dueno SIGA siendo operador activo
   (misma regla que la policy `PlatformOperator` = claim `platform_role`): si pierde el rol o se suspende, su token deja
   de servir sin revocarlo. Emitir y revocar se auditan (`platform.token.issue` / `platform.token.revoke`).
3. **API `/api/platform`** (Minimal API en el SuperAdmin, `PlatformPublishEndpoints`), Bearer de plataforma:
   - `GET  /cerebros-plantilla` (id, nombre, slug, version, notas, tema de guia MCP).
   - `POST /cerebros-plantilla/{plantilla}/importar` (ZIP del vault) -> `IBrainTemplateService.ImportVaultAsync`.
   - `POST /cerebros-plantilla/{plantilla}/publicar` -> `BrainTemplatePublisher.PublishAsync` (reporte por empresa).
   - `GET  /empresas` (las que reciben siembra: Trial, Active, PendingPayment, PastDue).
   - `POST /empresas/{empresa}/maquetas` (ZIP + slug/nombre/descripcion/notas): crea el proyecto si no existe y sube
     la version (`IMockupService`) DENTRO de `AmbientTenantContext.Begin(empresa, operador)`.
   `{plantilla}` = id o slug del nombre; `{empresa}` = id, nombre o slug del nombre (ambiguo -> 409).
4. **Aislamiento**: la API NO agrega ninguna escritura cross-tenant cruda. Los cerebros se siembran como ya lo hace la
   pagina (cada empresa en su contexto y su transaccion). La maqueta se escribe con el filtro global fijado a la
   empresa destino. Un token de tenant nunca se acepta en `/api/platform` ni un token de plataforma en las APIs de
   tenant (tablas distintas).
5. **Auditoria**: el servicio de cerebros y el de maquetas ya auditan a nombre del operador (actor = dueno del token).
   Ademas cada llamada exitosa deja `platform.api.cerebro.importar|publicar` / `platform.api.maqueta.subir` con el
   **id del token** usado (para saber que llave hizo que).
6. **UX**: pagina **"Tokens de plataforma"** (`/tokens-plataforma`, policy `PlatformOperator`) en el menu de la consola
   de gobierno junto a "Cerebros plantilla": generar (muestra el valor una vez + ejemplos para copiar), listar (dueno,
   creado, ultimo uso, estado) y revocar.
7. **vault-tools**: `docs/mcp/vault-tools/publicar_cerebro.py --tema <general|flujos|formularios>` lee
   `ECOREX_PLATFORM_URL` + `ECOREX_PLATFORM_TOKEN` del entorno (nunca de archivos), importa + publica e imprime el
   reporte. El flujo de actualizar un cerebro queda `validar_vault.py -> empaquetar_vault.py -> publicar_cerebro.py`.

## Alternativas descartadas

- **Meterlo en el MCP de tableros (token personal de tenant)**: rompe la separacion tenant/plataforma; una llave de
  BITCODE estaria sembrando en todas las empresas.
- **Reusar la cookie MFA del Super Admin en un script**: fragil y saca una sesion interactiva de la consola.
- **Alcances separados (`platform:cerebros` / `platform:maquetas`) desde ya**: mas privilegio minimo pero mas friccion
  para el uso real (una IA que mantiene la guia y sube maquetas). Se puede partir despues sin migracion (es una cadena).
- **"Maqueta plantilla" que siembre a todas las empresas**: descartado por el usuario para v1; la API sube a UNA
  empresa elegida.

## Consecuencias

- Actualizar un cerebro ya no exige abrir la consola; la IA que mantiene los vaults lo hace con un comando.
- Una llave de plataforma es poderosa (siembra en todas las empresas): se muestra una sola vez, se guarda solo el hash,
  muere si el dueno deja de ser operador, tiene tope de activas y cada uso queda auditado con el token. Debe vivir solo
  en variables de entorno o en un gestor de secretos.
- Pendiente (no v1): limite de tasa por token, expiracion opcional, alcances granulares, y un script de maquetas por
  CLI (el endpoint ya existe; con `curl` basta).

## Addendum (2026-11-29): crear cerebro plantilla desde cero por API

La v1 solo listaba / importaba / publicaba sobre plantillas que ya existian: crear una nueva aun exigia abrir el Super
Admin. Se agrega `POST /api/platform/cerebros-plantilla` (JSON: `nombre` obligatorio + `descripcion`, `bloqueado`
[por defecto true], `destino` [`all`|`plans`|`tenants`, por defecto `all`], `destinos`, `guiaMcp`, `tema`). Es un
envoltorio delgado de lo que ya hace la consola: `IBrainTemplateService.SaveAsync(null, ...)` para crear y, si
`guiaMcp`, `SetMcpGuideAsync(id, true, tema)` (una guia por tema; marcar otra del mismo tema desmarca la anterior).
Guardia anti-duplicado por slug del nombre: si ya existe, responde 409 con el id para usar `/importar` y `/publicar`
sobre el. Auditado como `platform.api.cerebro.crear`. **Sin migracion** (reusa entidad y servicio). El script
`publicar_cerebro.py --crear --nombre` crea la plantilla del tema si falta y enseguida importa y publica, en un comando.
Maquetas ya creaba desde cero (el endpoint de subir crea el proyecto si el slug no existe), asi que no cambia.
