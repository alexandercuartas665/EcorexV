# ADR-0243: Ciudades principales por pais en el catalogo global (GeoNames)

**Estado:** Aceptado
**Fecha:** 2026-12-12
**Decisores:** usuario (via ECOREX.formularios_sol / SOLDARCO), ECOREX.desarrollo

## Contexto

El campo de formulario Geografia (v0.16.482-484) permite elegir el pais. Para Colombia la ciudad sale del
catalogo DANE (departamento -> municipio); para el resto de paises la ciudad era texto libre. SOLDARCO pidio que
el formulario de leads web (FRM-LEAD-WEB) tambien sugiera ciudades de otros paises.

El catalogo global `Ciudad` (no tenant-scoped) solo tenia Colombia y no tenia columna de pais. Lo consumen ademas
el Directorio (autocompletar de ciudad, departamento y municipio del Tercero), que asume Colombia.

## Decision

1. `Ciudad` gana la columna `Pais` (texto, max 80, default "Colombia"; indice (Pais, Nombre)). Migracion dual
   `CiudadPaisMundo` (PG + SQL Server); las filas existentes quedan como Colombia.
2. Fuente: **GeoNames `cities15000`** (https://www.geonames.org), licencia **CC BY 4.0** (atribucion en este ADR,
   en el encabezado del CSV y en `CiudadesMundoSeedData`). Se filtra a los paises de `GeoPaises.Todos` (sin Colombia
   ni "Otro"): **hasta 300 ciudades por pais**, las mas pobladas y siempre la capital (feature code PPLC). Decision
   del usuario: ciudades principales, no exhaustivo; la que falte se escribe a mano.
   Nombre = `asciiname` de GeoNames (convencion ASCII), por eso algunas capitales salen en su forma internacional
   ("Mexico City", "Panama City").
3. El resultado (~4.500 filas) vive en `Ecorex.Infrastructure/Persistence/Seed/ciudades-mundo.csv` como recurso
   embebido (`Pais;Nombre`). `DatabaseSeeder.EnsureCiudadesAsync` lo siembra idempotente por (Pais, Nombre)
   al arrancar, junto con los municipios DANE (clave (Departamento, Municipio) sin cambios). Las filas de otros
   paises no llevan departamento.
4. `ICiudadCatalogService.ListCiudadesPorPaisAsync(pais, term, take)` (contexto efimero, ADR-0138) alimenta el
   datalist del campo Geografia fuera de Colombia. Los metodos que usa el Directorio (`ListAsync`, `SearchAsync`,
   `ListDepartamentosAsync`, `ListMunicipiosAsync`) se restringen a Colombia: el Directorio no cambia.

## Opciones consideradas

- **Sin catalogo (texto libre)**: cero costo, pero sin sugerencias (lo que habia).
- **API externa en vivo (GeoNames/Google Places)**: cobertura total, pero dependencia de red, cuotas y clave por
  cada tecleo en un formulario publico. Descartada.
- **cities15000 completo** (~12-15 mil filas de esos paises): mas cobertura, mas peso; el usuario eligio el tope de 300.

## Consecuencias

- El campo Geografia sugiere ciudades de los 26 paises y sigue aceptando texto libre; el payload no cambia.
- Ampliar la cobertura = regenerar el CSV (script en la bitacora de la sesion) y re-sembrar: solo agrega faltantes.
- Si un pais nuevo entra a `GeoPaises.Todos`, hay que agregarlo al CSV para que tenga sugerencias.
