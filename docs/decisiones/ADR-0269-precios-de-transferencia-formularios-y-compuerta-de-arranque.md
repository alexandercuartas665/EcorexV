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
12. **Rutas del cliente**: `/pt-portal`, `/pt-portal/archivo/{id}` y `/pt-portal/plantilla/{encargoId}`. Guardar y
    adjuntar van por el circuito de Blazor. Todo lo demas se le negara al usuario externo (P1).
13. **Cancelar el flujo de una tarea** solo se permite si el encargo fue cancelado o la obligacion ya no aplica.
14. **La matriz se carga solo con su plantilla** (`PtMatrizExcel`, 10 hojas). Primero se muestra lo que trae y en que difiere del
    encargo, sin guardar nada. Al confirmar se vuelve a leer y, en una transaccion, el archivo queda en el expediente, sus filas
    reemplazan las operaciones, se recalculan las obligaciones y se avisa al gerente. Se conservan el metodo y el indicador que
    puso la firma. Los vinculados que el archivo no trae no se borran. La plantilla lleva el codigo del encargo: la de otro se
    rechaza. Al encargo pasan las hojas 01, 02, 05 y 10; las demas quedan como soporte.
15. **Al aceptar la matriz mandan el patrimonio y los ingresos del cliente**, con rastro de lo que habia estimado la firma. La
    sujecion queda en firme con el F1 y la matriz aceptados.
16. **Los avisos de la matriz no bloquean** (V1, V2 con tolerancia del 1 %, V3 y reglas del 1125) y solo cruzan lo que el cliente
    ya envio.
17. **Los Excel se revisan al cargar** (`PtAnexoExcel`, RN-PT-44): macros, vinculos externos, hojas ocultas, #REF! y nombres de
    otros clientes. Lee el paquete con topes, sin abrir el libro. El cliente recibe un aviso generico; el detalle solo lo ve la firma.
18. **Un archivo se mueve solo entre encargos del mismo cliente o de clientes con la misma matriz controlante** (texto del campo
    del encargo, sin tildes ni signos). Lo hacen el gerente y el socio. El destino recibe una copia del registro con la misma
    huella, y el mismo RI-nn si esta libre; el origen queda como Movido y el campo que respondia queda vacio. Si el formulario
    esta aceptado, primero se reabre.

## Pendiente o provisional

- No sale ningun correo al cliente: los avisos son notificaciones dentro del sistema.
- El F5 no esta definido en el requerimiento: se muestra como PROPUESTA.
- Las pantallas completas del cliente llegan en el bloque C.
- No hay antivirus: la maqueta lo muestra como simulado y el sistema no tiene uno.
- El aviso generico de RN-PT-44 deja una pista: quien suba un libro con el nombre de otra empresa puede deducir, si sale el aviso,
  que es cliente de la firma. Por decidir si al cliente se le avisa solo de macros, vinculos y hojas ocultas.
