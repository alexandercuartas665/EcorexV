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
