# ADR-0232: Historicos de gran volumen (Pronosticos, ola 1)

- Estado: Aceptado (ola 1)
- Fecha: 2026-12-10
- Modulo: Pronosticos (nuevo) + Contenedor de datos
- Relacionados: ADR-0127/0130 (tablas derivadas), ADR-0194 (MCP de contenedores), ADR-0226 (aviso al terminar una
  importacion), maqueta `docs/pronosticos/maqueta`, plan por olas (vault, Capa 11)

## Contexto

Los pronosticos necesitan varios anios de ventas: millones de registros. El Contenedor de datos guarda cada celda como
una fila (EAV); una venta de 8 columnas son 9 filas. Ademas habia cortes silenciosos: la importacion por agente paraba
en 100.000 filas y las tablas derivadas en 200.000 sin decirlo.

## Decision

1. **Un tipo mas de Contenedor: Historico** (`data_containers.tipo`). Su contenido vive en `historico_registros`, una fila
   tipada por venta. Sus columnas cumplen un PAPEL (fecha, documento, articulo, cantidad...), guardado por Id: la columna
   se puede renombrar y el motor la sigue encontrando.
2. **Identidad por documento**: huella (SHA-256 recortado a 16 bytes) de "factura y linea". Indice unico
   `(clave, container_id)`. Cargar lo mismo dos veces no duplica; lo que cambio se corrige.
3. **Escritura en bloque por proveedor** (`IHistoricoStore`): COPY + ON CONFLICT en PostgreSQL, SqlBulkCopy + UPDATE/INSERT
   en SQL Server. Es el unico lugar con SQL crudo, siempre con parametros.
4. **La carga se revisa antes de guardar**: se lee el archivo entero, se dice cuanto trae, que no se entiende y si cabe.
   Solo entra cuando una persona confirma. Despues va por partes de 50.000 lineas; el avance se escribe en la misma
   transaccion que la parte, asi que se retoma exactamente donde iba.
5. **Lo que no se entiende se rechaza con su motivo**, no se adivina: "12.5" con coma decimal no se lee como 125.
6. **Corregir un periodo** reemplaza solo esas fechas. Como borra lo que el archivo no trae, exige que todas las lineas se
   entiendan y avisa cuantos registros se perderian.
7. **Los conectores y programaciones que ya existen alimentan un Historico** sin cambios (`HistoricoIngestSession`). En un
   Historico nunca se vacia: se agrega o se corrige.
8. Las vias de edicion por fila (pantalla, MCP, agentes) lo rechazan con un mensaje claro.

## Detalles que no son obvios

- **El indice unico empieza por `clave`, no por `container_id`.** Con `container_id` primero, en una tabla nueva y sin
  estadisticas PostgreSQL podia buscar por `(container_id, fecha)` y leer todo el contenedor por cada fila: una carga
  de 120.000 lineas tardaba 10 minutos en vez de segundos. Los choques se cuentan dentro del mismo INSERT.
- El archivo subido vive en el disco del servidor que lo recibio: solo ese equipo lo procesa. Si el servidor se reemplaza a
  mitad, la carga queda "Se detuvo" y hay que volver a subirla; lo que ya entro no se duplica.
- El tope (12 millones por Historico) es una REGLA DE EJEMPLO (E9), pendiente de que el usuario fije la definitiva.
- No hay aprobador definido para "pedir mas espacio", asi que ese boton de la maqueta no se construyo.

## Consecuencias

- Migracion dual aditiva `AddHistoricoGranVolumen` (una columna y tres tablas).
- `HistoricoCargaWorker` en SuperAdmin; se apaga con `ECOREX_DISABLE_WORKERS` y se enciende solo con
  `ECOREX_ENABLE_HISTORICOS_WORKER=true`.
- Pendiente para la ola 2: resumenes por dia, semana y mes, y la calidad de los datos.
