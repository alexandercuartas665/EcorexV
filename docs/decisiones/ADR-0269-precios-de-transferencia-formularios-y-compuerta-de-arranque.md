# ADR-0269: Precios de Transferencia, formularios del cliente, revision y compuerta de arranque

**Estado:** Propuesto (en rama; pendiente de revision, integracion y deploy con OK del usuario)
**Fecha:** 2026-12-28
**Relacionado:** ADR-0267 (guarda de avance), ADR-0268 (activacion y flujos)

## Contexto

El cliente entrega sus datos en siete formularios (F1 a F6 y la matriz). La firma los revisa campo a campo y el socio aprueba
el arranque (C-ARR). Hasta ahora esos pasos los cerraba el gerente a mano y nada impedia avanzar sin insumos.

## Restriccion de apertura

**El portal no se abre a clientes reales sin P1.** Una persona del cliente es hoy un usuario de la empresa: el servicio de PT
solo le entrega sus encargos, pero el resto de la consola no la aisla. Mientras P1 no exista, se usa solo en local y con
usuarios ficticios de la Empresa de demostracion, que entran por `/dev/login` y no tienen clave.

## Decision

1. **Las definiciones viven en el constructor** (FORX-201 a FORX-207) y el portal toma de alli el nombre y la ayuda de cada
   campo. **El llenado y la revision son de PT**: observaciones por campo, brechas, devolucion parcial y versiones no existen
   en el motor de formularios. Agregar campos o cambiar calculos y validaciones es codigo de PT.
2. **El acceso es por cliente** (`pt_accesos`): administrador, colaborador, lector y externo con vencimiento. Colaborador y
   externo diligencian lo asignado; el externo no ve lo demas. Se comprueba en el servicio en cada operacion.
3. **El formulario tiene version.** Cada cambio la sube; un cambio con version vieja se rechaza sin pisar nada. Cada envio y
   cada reapertura guardan una copia completa.
4. **Devolver con observaciones abre solo esos campos**, los que dependen de ellos, los ya cambiados y los que impiden enviar.
5. **Una brecha la propone el cliente y la decide la firma**, solo en los adjuntos que la admiten.
6. **C-ARR es una lista de decisiones que no se edita** (`pt_compuerta_eventos`). Vale la ultima. Revertir devuelve los flujos;
   reabrir un formulario aceptado pide aprobar de nuevo, pero no mueve las tareas.
7. **Los flujos siguen al estado guardado.** `PtFlujos` cierra "Insumos" y "C-ARR" en la misma transaccion que la decision. Una
   tarea que nace con los insumos aprobados avanza sola.
8. **El guarda solo lee** y usa la misma lectura que la ficha (`PtInsumos`). Con el flujo en marcha la tarjeta no se arrastra ni
   la tarea se archiva. Con el encargo u obligacion cancelados solo se permite cerrar. Para cancelar desde el modulo: marcar,
   guardar y cerrar las tareas en una transaccion; el guarda ve ese estado sin confirmar.
9. **Los intentos bloqueados van a la bitacora por una cola en memoria**, porque el guarda corre dentro de la operacion que
   niega. Si el servicio se cae en ese instante se pierde la linea, no el bloqueo.
10. **Adjuntos por flujo, sin cargarse en memoria.** Tope `PreciosTransferencia:MaxArchivoMb` (250 por defecto), SHA-256
    calculado al subir, y tipo tomado de la extension: un HTML se descarga, no se abre como pagina.
11. **Las descargas del modulo salen de `/pt-portal/archivo/{id}`**, con el id de `pt_archivos`. En cada una se comprueba la
    sesion, el acceso al encargo y, si aplica, al formulario; la firma necesita un rol en el modulo. Sin permiso responde 404.
    Nada enlaza a `/archivo/{id}`, que entrega cualquier archivo de la empresa a quien conozca su id.
12. **Rutas del cliente**: `/pt-portal`, `/pt-portal/archivo/{id}` y `/pt-portal/plantilla/{encargoId}` (bloque B). Guardar y
    adjuntar van por el circuito de Blazor. Todo lo demas se le negara al usuario externo (P1).
13. **Cancelar el flujo de una tarea** solo se permite si el encargo fue cancelado o la obligacion ya no aplica.

## Pendiente o provisional

- No sale ningun correo al cliente: los avisos son notificaciones dentro del sistema.
- El F5 no esta definido en el requerimiento: se muestra como PROPUESTA.
- La plantilla Excel de la matriz y el expediente llegan en el bloque B; las pantallas completas del cliente, en el C.
