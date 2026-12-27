# ADR-0266: Precios de Transferencia, clientes y encargos de la firma

**Estado:** Propuesto (en rama; pendiente de revision, integracion y deploy con OK del usuario)
**Fecha:** 2026-12-27
**Relacionado:** ADR-0264 (parametros del ano gravable), ADR-0138 (scope propio por operacion), ADR-0013 (concurrencia)

## Contexto

Con los parametros del ano aprobados, la firma necesita registrar a sus clientes, abrir un encargo por cliente y ano
gravable, y saber que obligaciones tiene, por que y cuando vencen.

## Decision

1. **El cliente es un tercero del Directorio.** `PtCliente` solo guarda lo propio del modulo (NIT sin DV, actividad, quien
   administrara el portal). Si el NIT ya esta en el Directorio se usa ese registro; si no, se crea por el alta normal.
2. **Un encargo por cliente, ano y numero de correccion**, unico en base de datos. Nace en Borrador.
3. **El calculo es una funcion pura** (`PtSujecion`) que usan el asistente y el servicio. `PtRecalculo` lo aplica al
   encargo: obligaciones, vencimientos, programaciones y textos de lo que cambio, siempre en el mismo guardado.
4. **Cada obligacion guarda regla, cifra, motivo y fuente** (RN-PT-16), y separa lo que exige la ley de lo contratado. Lo
   exigido no se puede quitar; lo contratado sin exigencia queda como alerta (RN-PT-17).
5. **Con el ano en Borrador no se cambian cifras** (RN-PT-01). Al volver a aprobarlo se recalculan los encargos abiertos en
   la misma transaccion; lo entregado no se mueve. El impacto previo de la reapertura usa el mismo calculo.
6. **Las programaciones no guardan fecha**: se deriva del vencimiento menos los dias, asi no se pueden desfasar.
7. **Vinculados y operaciones con borrado logico.** Al unir dos vinculados con el mismo Tax ID las operaciones pasan al que
   queda y el otro se conserva con la referencia. Nunca se propone unir por nombre.
8. **Concurrencia**: todo cambio del encargo o de su detalle sube su version y anota la bitacora, que solo se agrega.
9. **Ayudas solo de desarrollo**: `ECOREX_PT_FECHA` simula la fecha del modulo y `ECOREX_PT_EJEMPLOS=<TenantId>` carga los
   encargos ficticios de la maqueta, solo en la Empresa de demostracion. Se compilan solo en Debug y ademas exigen
   Development: el binario Release no las contiene, asi que ninguna configuracion las prende en produccion.
10. **Una tarea y un flujo por obligacion**, y las programaciones viven en el modulo, no en "Programar actividad" (000889).
11. **Lo entregado conserva el calculo de su cierre, y se avisa si ya no coincide.** Si los parametros del ano cambian
    despues, la ficha dice que seria distinto hoy (obligacion, presenta o notifica, vencimiento) sin tocar lo guardado.
12. **Los tipos 61 a 63 salen en la tabla de sujecion** como "Se declara, no se documenta" y no cuentan para ningun tope.

## Por validar con la firma

El usuario decidio seguir la maqueta mientras la firma confirma estas dos diferencias con el requerimiento:

- **Tope de quien declara solo por jurisdicciones no cooperantes.** Requerimiento: solo 10.000 UVT. Maqueta: tambien 45.000.
- **Tipos 61 a 63 con una jurisdiccion no cooperante.** Requerimiento: obligan a declarar. Maqueta: no entran al calculo.

Los topes salen de los parametros del ano y cada regla se decide en un solo punto de `PtSujecion`.

## Consecuencias

- Ocho tablas nuevas `pt_*` (migracion dual `AddPreciosTransferenciaEncargos`), solo aditiva.
- Activar el encargo, disparar flujos y crear tareas llega en la entrega siguiente. Una correccion ya cabe en el modelo, pero
  no tiene pantalla.
- La ficha no muestra todavia formularios, analisis, documento, sanciones ni semaforo.
