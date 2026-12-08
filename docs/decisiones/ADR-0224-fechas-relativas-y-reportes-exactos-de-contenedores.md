# ADR-0224: Fechas relativas y reportes exactos sobre contenedores

**Estado:** Aceptado
**Fecha:** 2026-12-07 (v0.16.451)
**Relacionados:** ADR-0158 (libros de analisis), ADR-0194 (contenedores de datos), ADR-0206 (agrupar por periodo), ADR-0203 (conector API)

## Contexto

Caso SECOP II (tenant BITCODE): el contenedor "SECOP II - Procesos" tiene mas de 62.761 filas y crece unas 2.000
por dia desde un conector API a datos.gov.co. El libro "SECOP - Panorama general" necesitaba:

1. distinguir procesos ACTIVOS (Publicado y fecha de recepcion >= hoy) de los vencidos sin editar la fecha cada dia;
2. cifras sobre TODAS las filas.

Ninguna de las dos era posible:

- El conector API solo admitia fechas fijas en el endpoint (`$where=fecha >= '2026-12-04'`).
- `ContainerReportReader` materializaba como mucho 50.000 filas (`q.Take(50_000)`). Solo los filtros
  Equals/Contains de texto iban a la BD. Los demas (en, distinto, rangos de numero y fecha) se aplicaban en memoria
  DESPUES del recorte, y los agregados (KPI, barras, donas) se calculaban sobre ese recorte: totales incompletos.
- El operador "en" sobre texto en memoria comparaba solo el primer valor.

## Decision

### 1. Fechas relativas `hoy`, `hoy-N`, `hoy+N`

Un resolvedor puro (`Application/Common/FechaRelativa`) calcula "hoy" con la zona horaria del tenant (regla 9)
y el reloj inyectado (`TimeProvider`).

- **Conector API:** los tokens `{hoy}`, `{hoy-3}`, `{hoy+1}` del endpoint y de los headers estaticos se resuelven en
  CADA corrida.
  - El valor (yyyy-MM-dd) va codificado con `Uri.EscapeDataString`.
  - Tambien se aceptan los tokens ya escapados (`%7Bhoy-3%7D`).
  - Un token fuera de rango (mas de 36.500 dias) corta la corrida con un error claro.
  - Lo que no es token no se toca.
- **Filtros de reporte** sobre campos fecha: el valor puede ser `hoy`, `hoy-N` u `hoy+N`. `ReportDataSource` lo
  resuelve justo antes de consultar, asi sirve igual para libros, MCP y visor.
  - Contenedores, formularios y externas reciben el dia.
  - Las nativas (marcas de tiempo) reciben limites de dia completo en la zona del tenant: "> hoy" = desde manana
    00:00, "<= hoy" = antes de manana 00:00, "= hoy" = [hoy 00:00, manana 00:00).
- **Hojas:** `HojaFiltros` gana `DesdeRel` y `HastaRel`, que mandan sobre la fecha fija de su extremo.
  - El runner los resuelve al entrar.
  - `DentroDe(fijos, hoy)` resuelve ambos lados antes de acotar, asi un piso relativo del enlace publico sigue
    acotando.
- **UI:** el selector de fecha (barra de la hoja y filtros del widget) ofrece Fecha / Hoy / Ayer / Hace N dias /
  En N dias. Los filtros de fecha del widget ganan "despues de", "antes de" y "es el dia".

### 2. Contenedores: todo en la BD

**Filtros.** Todos los operadores son EXISTS sobre la celda (fila, columna), parametrizados
(`ContainerFilterTranslator`):

| Tipo | Como compara |
|------|--------------|
| Texto | Sin distinguir mayusculas. |
| Numero | `ecorex_try_numeric(valor)`. |
| Fecha | `ecorex_date_key(valor)`: texto yyyy-MM-dd, que ordena como la fecha; comparacion por dia. |
| Booleano | true/1/si/yes y false/0/no. |

- "Distinto" es la negacion de "igual", asi que incluye las filas sin valor.
- Un valor de filtro ilegible deja la consulta vacia; no ignora el filtro.
- Nuevos operadores `IsNull` / `IsNotNull` ("esta vacio" / "tiene valor"). Se admiten en contenedores, formularios y
  cruces en memoria; las fuentes nativas y externas los rechazan con un mensaje claro.

**Agregados.** El GROUP BY se hace en el servidor.

- Una consulta cuenta las filas por grupo, mediante LEFT JOIN a la celda de agrupacion.
- Otra consulta por cada campo medido calcula suma, cantidad, minimo y maximo. El promedio se obtiene como
  suma / cantidad, en .NET.
- Las consultas se unen por la clave del grupo: primero exacta y, si falla, sin distinguir mayusculas ni espacios
  finales, porque la intercalacion CI de SQL Server puede devolver otra grafia del mismo grupo.
- El total sin dimension (KPI) es una sola fila.
- **Por periodo:** agrupa por DIA en la BD y junta los dias en semana, mes, trimestre o anio en memoria. Las columnas
  y el orden son los de `ReportPeriodGrouping`.
- El runner manda los KPI sin dimension de contenedores a este total; antes los leia como listado con tope.

**Tope.** `MaterializeCap` (50.000) aplica SOLO a los listados (modo tabular).

- El orden del listado tambien va a la BD, antes del tope.
- Numero y fecha ordenan por su valor convertido.
- Desempate estable por Id.

**Funciones de BD.** Las crea la migracion `AddContainerValueFunctions` en ambos motores:

- PostgreSQL: funciones SQL `IMMUTABLE PARALLEL SAFE`.
- SQL Server: escalares `WITH SCHEMABINDING`, con `TRY_CONVERT`.

Se mapean con `HasDbFunction` (`EcorexDbContext.ConfigureDbFunctions`), asi EF las traduce: cero SQL crudo en el
codigo. El filtro global por tenant sigue aplicando, porque las filas y las celdas se leen por los DbSet filtrados.
Lo mal formado devuelve NULL: queda fuera del filtro y no suma, nunca rompe la consulta. El cuerpo C# replica la
regla (`ContainerValueFunctions`).

## Opciones consideradas

- **Columnas tipadas persistidas** (`ValueNumber`, `ValueDate` en `DataContainerCell`) llenadas al escribir, mas un
  backfill. Seria lo mas rapido e indexable, pero exige tocar TODAS las rutas de escritura (importador, editor, MCP,
  agentes, derivadas, Excel) y un backfill de cientos de miles de celdas en produccion. Aplazado: se puede agregar
  despues sin cambiar el contrato del lector.
- **Traduccion EF personalizada** (`HasTranslation`) en vez de funciones de BD: CASE + regex es especifico de cada
  proveedor (Npgsql `~` frente a LIKE con clases de SQL Server) y mas fragil que una funcion creada por migracion.
- **Subir el tope**: no arregla nada, solo mueve el limite, y cuesta memoria.

## Consecuencias

- **Lo que mejora:**
  - Los KPI, donas y barras de contenedores cuadran con el conteo real de la tabla.
  - Los widgets con `>= hoy` cambian solos al dia siguiente.
  - La consulta trae a .NET solo grupos o la pagina del listado, no 50.000 filas.
- **Cambios de semantica:**
  - Las fechas de contenedor comparan por DIA: "> 2026-12-07" ya no incluye el 07 a las 15:00.
  - Los numeros solo aceptan formato invariante: "1,500" ya no se lee como 1500 en los agregados.
  - El orden por defecto de un agrupado es la clave del grupo (antes, el orden de aparicion). Los widgets ya
    ordenan por valor.
  - La suma de un grupo sin valores numericos sigue siendo nula.
- **Migracion:** solo crea dos funciones, no toca datos. Hay que aplicarla antes de usar la version, con el respaldo
  previo de siempre.
- **Pruebas:**
  - Unitarias: resolvedor, zona, codificacion, token invalido; filtros relativos nativos, de contenedor y de
    formulario; hoja relativa y `DentroDe`; contrato de las funciones.
  - Integracion dual (`ContainerReportExactTests`, PG y SQL Server):
    - con el tope bajado a 5, los agregados cuentan las 10 filas;
    - todos los operadores, con valores mal formados;
    - paridad BD frente a memoria;
    - mes por periodo;
    - `>= hoy` con reloj fijo y zona de Bogota cambia al dia siguiente;
    - KPI del runner con hoja relativa;
    - aislamiento cross-tenant.
