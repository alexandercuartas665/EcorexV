# ADR-0250: El chequeo de formato del CI revisa solo los archivos cambiados

**Estado:** Aceptado
**Fecha:** 2026-12-18
**Decisores:** usuario, ECOREX.desarrollo
**Modifica:** ADR-0018 (CI / gates de merge), job `formato` de `.github/workflows/pr-check.yml`

## Contexto

El job `formato` corria `dotnet format Ecorex.sln --verify-no-changes` sobre la solucion entera. Con el
crecimiento del codigo tardaba entre 12 y 30 minutos y, desde la v0.16.505 (diciembre 2026), fallaba de forma
intermitente sin errores reales: se pasaba del timeout de 30 min o GitHub apagaba el runner a mitad ("The runner
has received a shutdown signal"). Cada version necesitaba 2-3 reintentos manuales y retrasaba los despliegues.

## Decision

- El gate sigue siendo BLOQUEANTE, pero revisa solo los `.cs`/`.razor` que cambian frente a la base:
  en un PR, el merge-base con `pull_request.base.sha`; en un push, el merge-base con `github.event.before`.
- Revision COMPLETA (como antes) si cambian las reglas o los proyectos (`.editorconfig`,
  `Directory.Build.props/targets`, `global.json`, `*.csproj`, `*.sln`) o si no se puede calcular la base
  (primer push de una rama, `before` en ceros o fuera de la historia).
- Sin `.cs`/`.razor` cambiados el paso termina en verde sin correr la herramienta.
- `fetch-depth: 0` en el checkout de ese job y timeout de 45 min para la revision completa.

## Por que es seguro

El arbol quedo limpio el 2026-07-03 y desde entonces todo cambio pasa por este gate: si cada cambio llega
formateado, el arbol sigue formateado. Un archivo que no cambia no puede romper el formato (las reglas solo
cambian con los archivos que disparan la revision completa).

## Opciones consideradas

- **Subir el timeout**: no evita que el runner se apague y alarga la espera.
- **Solo `dotnet format whitespace`**: mas rapido, pero deja de revisar estilo y analizadores.
- **Solo archivos cambiados (elegida)**: mismo nivel de exigencia, unos minutos en vez de 12-30.

## Verificacion

Script probado en local con un `dotnet` simulado (push normal, push sin base, PR, base inexistente, sin
cambios de codigo) y con `dotnet format` real: pasa en limpio y falla (exit 2) con un error WHITESPACE
introducido a proposito.

## Adenda 2026-12-22: las migraciones se revisan solo en espacios

- **Problema:** en la v0.16.516 el job `formato` se corto a los 45 min en las dos corridas y solo paso en `main` al
  repetirlo (15 min). La v0.16.514, que tambien traia migracion, habia tardado 11 min; las que no traen, 2-3 min.
- **Causa:** incluir una migracion (28 lineas) hace que las reglas de estilo y los analizadores carguen todo su
  proyecto, con 683 `*.Designer.cs` (unos 470 MB) entre PostgreSQL y SQL Server. Medido en local con las 2
  migraciones: espacios 30 s; estilo y analizadores no terminaron en 4 min. Los otros 10 archivos: 183 s.
- **Decision (usuario):** los `.cs` de `Migrations/` pasan solo por `dotnet format whitespace`; el resto sigue con
  la revision completa. Los dos pasos bloquean.
- **Que se pierde:** estilo y analizadores en las migraciones, que genera la herramienta de EF.
- **Limite conocido:** cambiar otro archivo de esos dos proyectos (por ejemplo `EcorexDbContext.cs`) sigue
  cargando el proyecto entero y puede tardar.

## Adenda 2026-12-28: todo Infrastructure se revisa solo en espacios

- **Problema:** se cumplio el limite conocido. La v0.16.537 cambio `EcorexDbContext.cs` y el job se corto a los 45 min;
  en la otra corrida se apago el runner. Casi toda version con migracion cambia ese archivo.
- **Decision (usuario):** los `.cs` de `Ecorex.Infrastructure` y `Ecorex.Infrastructure.SqlServer` pasan solo por
  `dotnet format whitespace`; el resto sigue con la revision completa. Los dos pasos bloquean.
- **Que se pierde:** estilo y analizadores de `dotnet format` en esos dos proyectos (43 archivos sin contar
  migraciones). La compilacion los sigue cubriendo con sus propias advertencias.
