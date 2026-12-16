# ADR-0247 - Carga masiva de contactos: la IA pide un enlace y los datos van directo a la API

- Estado: aceptada
- Fecha: 2026-12-16
- Relacionadas: ADR-0159 (MCP de tableros), ADR-0228 (enlace de subida de archivos), ADR-0231 (valores por defecto del Directorio)

## Contexto

El MCP del Directorio crea y edita contactos de uno en uno. Con cientos o miles, la IA hace una llamada por contacto: es
lento, caro y se queda sin contexto a mitad. El protocolo MCP no transporta archivos, asi que ampliar `crear_contacto` a una
lista solo corre el limite: los datos seguirian pasando por el modelo.

## Decision

1. **Los datos no pasan por el modelo.** `preparar_carga_contactos` crea la carga y devuelve dos enlaces con el mismo token:
   `/subir-contactos/{token}` (la persona sube su archivo) y `/api/contactos/carga/{token}` (PUT/POST, para agentes con codigo).
   Token de Data Protection con proposito propio; sube hasta 2 horas y despues solo lee, hasta 24 horas.
2. **Subir solo simula.** Se lee el archivo (Excel, CSV o JSON; 20.000 filas), se decide cada fila contra el Directorio y se
   guarda la decision en `contact_bulk_import_rows`. Nada toca los contactos hasta `confirmar_carga_contactos`, que corre con el
   token personal y los permisos del usuario. El enlace por si solo nunca puede escribir en el Directorio.
3. **Nunca se adivina.** Documento, luego telefono o correo, luego nombre exacto. Dos posibles, o un telefono que es de alguien
   con otro nombre, dejan la fila en "revisar". Un valor que no se entiende es error de esa fila, no de la carga.
4. **Por defecto solo se llenan vacios.** `modo=reemplazar` es explicito. Una celda vacia nunca borra y un perfil solo se suma.
5. **Guardado en segundo plano por tandas de 100**, primero empresas y despues personas. Los contactos y la marca de la fila
   entran en el mismo guardado, por eso un corte a mitad se retoma sin duplicar. Se vuelve a decidir al guardar: entre simular y
   confirmar el Directorio pudo cambiar. Una carga a la vez por empresa.
6. **Se puede deshacer** durante 30 dias: cada fila guarda el antes y el despues. Los creados quedan inactivos (soft-delete);
   lo que alguien cambio despues, o ya tiene tareas u oportunidades, se conserva, y tambien la empresa que aun tiene contactos activos.
7. **Misma logica al simular y al guardar** (`ContactBulkEditor`): la simulacion no puede prometer otra cosa.

## Consecuencias

- Migracion dual `AddContactBulkImport`: dos tablas nuevas, nada existente cambia.
- Auditoria: una entrada por carga con las cuentas (`contactos.carga.guardar` / `.deshacer`); el detalle esta en las filas.
- Los contactos nuevos pueden entrar en filtros con el motor de acciones encendido. La carga no envia nada, pero la simulacion
  nombra esos filtros para que se decida antes de confirmar.
- El detalle de las filas (datos personales) se borra a los 7 dias si no se confirma y a los 30 si termino.
- El worker `ContactBulkImportWorker` respeta ECOREX_DISABLE_WORKERS y se puede encender solo con
  ECOREX_ENABLE_CARGA_CONTACTOS_WORKER=true.

## Ajuste tras v0.16.500 (2026-12-16)

1. **Se confirma una simulacion, no una carga.** El enlace acepta otro archivo mientras la carga espera confirmacion, asi que
   alguien podia cambiarlo entre la revision y el guardado. `estado_carga_contactos` devuelve `huella` (sale de `SubidaAt`, que
   ahora siempre avanza) y `confirmar_carga_contactos` la exige; la misma hora va en el `WHERE` que encola, de modo que un archivo
   que entra justo en medio tampoco se cuela. El error no da la huella nueva. Sin migracion.
2. **Tope del Excel ya descomprimido: 40 MB**, contado al descomprimir (no se usa solo el tamano que declara el ZIP), ademas de los
   8 MB del archivo. Medido con ClosedXML: un libro de 41 MB de celdas minimas subio el proceso 1 GB; uno normal de 20.000 x 20
   abre en 18 MB y usa unos 200 MB. Se lee uno a la vez.

## Descartado

- Una herramienta que reciba la lista de contactos: los datos seguirian pasando por el modelo.
- Guardar al subir: un archivo con las columnas corridas danaria miles de contactos sin que nadie lo viera antes.
