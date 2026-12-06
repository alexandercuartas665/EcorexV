# ADR-0222: Modulo de Mantenimientos (equipos, hoja de vida y estructuras configurables)

- Estado: Aceptado (ola 1)
- Fecha: 2026-12-05
- Modulo: Mantenimientos (nuevo) + Directorio General (clientes) + motor de campos dinamicos
- Relacionados: maqueta `deploy/maquetas/mantenimientos` (aprobada por el usuario el 2026-12-05), ADR-0033 (permisos
  por modulo), motor de tabla de Conciliacion (UserTablePreference, filtros guardados), campos a medida de
  Requerimientos/Conciliacion (EAV)

## Contexto

El usuario quiere administrar el mantenimiento de los equipos propios del tenant y de los equipos de sus clientes:
una grilla tan potente como la de Requerimientos/Conciliacion (agrupar por cliente o por cualquier campo, ordenar,
filtros guardados y rapidos, exportar a Excel) y una hoja de vida por equipo (ficha tecnica, tablas e historial).
Cada tipo de equipo (motores, compresores, aires...) tiene caracteristicas distintas que el tenant configura sin
codigo, y muchas se repiten entre tipos (placa electrica, datos de compra, ubicacion), por lo que deben poder
ASOCIARSE en vez de copiarse. La programacion (una fecha que lanza un flujo de proceso y deja la actividad en un
tablero, con tecnico fijo o asignado por un coordinador) queda para la ola 2.

## Decision

### Modelo (migracion dual `AddMantenimientosModule`)

- `MttoTipoEquipo`: el tipo/estructura (nombre, ilustracion animada, tono, frecuencia sugerida, marcas y modelos
  en JSON). Borrado logico.
- `MttoBloque`: TODA seccion es un bloque, de campos o de tabla. Su `Ambito` dice de quien es:
  `Propio` (de un solo tipo), `Biblioteca` (compartido: se asocia a varios tipos y un cambio se ve en todos) o
  `Grilla` (un unico bloque por tenant con los campos que aplican a todos los equipos). Borrado logico.
- `MttoTipoSeccion`: las secciones de un tipo, en orden (tipo -> bloque). Asociar un bloque de la biblioteca es
  agregar una fila; quitarla no borra el bloque.
- `MttoCampo`: campo de un bloque (en un bloque de tabla son sus columnas). Tipos del motor de Conciliacion:
  Texto, Numero, Fecha, Si/No, Lista, Lista multiple, URL, Calculado (formula con `{clave}`), Solo lectura y Usuario.
  Banderas: obligatorio, ofrecer como filtro, mostrar como columna en la grilla. Clave unica por bloque.
- `MttoEquipo`: codigo consecutivo `EQ-0001` por tenant, cliente (Tercero del Directorio; null = equipo propio),
  sede/ubicacion, marca/modelo/serial, estado, criticidad, responsable, fecha de instalacion. Borrado logico y
  concurrencia optimista (`IVersioned`).
- `MttoEquipoValor`: valores EAV (equipo, campo) como texto.
- `MttoEquipoFila`: filas de las secciones de tabla, con sus celdas en JSON (jsonb / nvarchar(max)).
- `MttoIntervencion`: historial (preventivo, correctivo, inspeccion, instalacion, mejora) con tecnico, costo,
  horas y numero de tarea opcional. Borrado logico.

### Reglas

- Todo es tenant-scoped (filtro global). El cliente se valida contra el Directorio del mismo tenant.
- "Desvincular" un bloque de la biblioteca en un tipo crea una copia `Propio` y, en la MISMA transaccion, remapea
  los valores y filas de los equipos de ese tipo a los campos nuevos (por clave). Nada se pierde.
- Eliminar un tipo con equipos activos no se permite; eliminar un bloque de la biblioteca en uso tampoco.
- Las fechas son `DateOnly` (dia en la zona del tenant); los sellos de auditoria siguen en UTC.

### Pantallas

- `/mantenimientos`: grilla de equipos (KPIs, filtros con grupos Y/O, filtros guardados y rapidos, agrupar hasta
  3 niveles, orden multiple, columnas movibles/ocultas/fijas con preferencias por usuario, Excel, vista tarjetas),
  asistente "Nuevo equipo" (cliente -> tipo -> ficha) y hoja de vida en modal con la ilustracion animada del tipo.
- `/mantenimientos-config`: estructuras por tipo, biblioteca de bloques y campos de la grilla.
- Menu: seccion "Mantenimientos" con ambos items (backfill idempotente). Permisos por la ruta (`Perm:mantenimientos:*`).

## Consecuencias

- Agregar una caracteristica a un bloque de la biblioteca la propaga a todos los tipos que lo usan.
- Las ilustraciones animadas son SVG con CSS (sin dependencias), las mismas de la maqueta.
- Ola 2: programaciones (fecha/recurrencia -> flujo de proceso -> tablero -> tecnico fijo o coordinador), planeador,
  documentos del equipo y hoja de vida en PDF.
