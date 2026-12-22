# Historias de novedades - Modulo Precios de Transferencia (Capa 12)

> PAQUETE PREPARADO; 48 DE 48 YA SIMULADAS EN LA MAQUETA Y LLEVADAS AL MANUAL CON SUS CAPTURAS
> (`manual/index.html#novedades`, 962 pasos capturados en el simulador).
> correos *.test). Cifras legales con su fuente y [Verificar con asesor]. Reglas nuevas marcadas [PROPUESTA].

## Por que existe este paquete

Las 60 simulaciones del manual prueban el camino feliz y los bloqueos de validacion: el usuario hace lo que el
sistema pide, en el orden previsto, y cuando se equivoca el sistema lo detiene. Eso deja por fuera lo que rompe
los sistemas en produccion: **las novedades**. Un cliente que no paga, un encargo que se cancela a mitad, un
formulario aceptado que hay que reabrir, una version publicada con un error, un archivo malo, una declaracion
que la DIAN rechaza, un trabajador que se va con tareas abiertas, un parametro del ano que estaba mal.

Un sistema construido solo para ir hacia adelante no sabe devolverse. Estas historias obligan a que el modulo
sepa **suspender, cancelar, reabrir, revertir, corregir y reintentar** sin perder datos ni trazabilidad.

Ya se simularon 48 de las 48: cada una es un caso NV-xx del simulador de la maqueta y cumple junto
con los 60 casos anteriores. Para las que falten, este documento deja listo lo necesario: los ambientes de arranque, el kit de datos malos y, por historia, los pasos y el resultado esperado.

## Principios que el software debe cumplir (aplican a todas las historias)

| # | Principio | Que significa en la practica |
|---|---|---|
| P1 | Todo estado tiene salida | Cada estado del encargo, formulario, compuerta, entregable y obligacion tiene al menos una salida lateral o hacia atras (Suspendido, Cancelado, Reabierto, Reemplazado, Corregida). |
| P2 | Nada se borra | Cancelar, revertir o reemplazar crea un registro nuevo (contra-asiento). Lo anterior queda consultable con su fecha, autor y motivo (regla inviolable 5: soft-delete). |
| P3 | Motivo obligatorio | Toda marcha atras pide motivo escrito y queda en la bitacora del encargo. |
| P4 | Efecto en cascada visible antes de confirmar | Antes de revertir, el sistema lista que se va a afectar (nodos, paquete DI, tareas, flujos, portal) y pide confirmar. Despues marca lo afectado como Desactualizado. |
| P5 | Lo presentado no se toca | Lo que ya se presento ante la DIAN o se publico al cliente es inmutable; se corrige con una version o un encargo de correccion enlazado. |
| P6 | Compensar, no dejar huerfanos | Si el encargo se suspende o cancela, sus flujos programados, tareas, invitaciones y avisos se pausan, cierran o revocan en la misma transaccion (regla inviolable 4). |
| P7 | Idempotencia | Repetir una accion (doble clic, reintento del worker, flujo disparado dos veces) produce un solo efecto. |
| P8 | Lo legal sigue corriendo | Suspender o cancelar el encargo no detiene los vencimientos legales del cliente: el sistema sigue mostrando la exposicion y avisa. |
| P9 | Quien puede devolverse | Cada marcha atras tiene un rol autorizado (segregacion): el que aprobo no siempre es el que revierte. |
| P10 | Reanudar sin rafaga | Al reanudar o al volver el worker, lo vencido no se dispara todo de golpe: se ofrece uno por uno (disparar ahora u omitir). |

## Transiciones nuevas que se proponen [PROPUESTA]

Los estados del Anexo B (nota 10, seccion 7) ya traen Suspendido, Cancelado y Corregida, pero la maqueta nunca los usa.

| Objeto | Desde | Hacia | Quien | Regla |
|---|---|---|---|---|
| Encargo | cualquier estado antes de Entregado | Suspendido | Socio | RN-PT-100 |
| Encargo | Suspendido | estado previo exacto | Socio | RN-PT-101 |
| Encargo | cualquier estado antes de Entregado | Cancelado | Socio (motivo + confirmacion) | RN-PT-102 |
| Encargo | Cancelado (menos de 30 dias) | estado previo | Socio | RN-PT-103 |
| Formulario | Aceptado | Devuelto (reabierto) | Gerente, con motivo | RN-PT-104 |
| Compuerta | Aprobada | Pendiente (revertida) | Socio | RN-PT-105 |
| Entregable | Publicado | Reemplazado (nace v+1) | Gerente + C-EMI nueva | RN-PT-106 |
| Obligacion | Presentada | Corregida (encargo de correccion enlazado) | Socio | RN-PT-107 |
| Obligacion | Pendiente | No aplica (con soporte) y de vuelta | Gerente + socio | RN-PT-108 |
| Comparable | Rechazado | Aceptado (restaurado) | Documentador | RN-PT-109 |
| Tarea del tablero | columna N | columna N-1 | Gerente, con motivo; el flujo sale por Devuelto | RN-PT-110 |
| Parametros del ano | Aprobado | En revision (con lista de impacto) | Metodologia + socio | RN-PT-111 |

## Ambientes de arranque

Cada historia arranca de uno de estos ambientes. Para simularlas, cada ambiente se vuelve un modo de
`X.reset(usuario, modo)` en `maqueta/js/sim.js`, que hoy solo restaura el estado base.

| Ambiente | Nombre | Estado que carga |
|---|---|---|
| AMB-0 | Base | El estado actual de la maqueta: parametros AG 2025 aprobados y AG 2026 en borrador; encargos de la cartera demo. |
| AMB-1 | En recoleccion | EMPRESA DEMO AG 2025 Activo. F1 Enviado, F2 Devuelto con observacion abierta, F3 en diligenciamiento, F4 No iniciado. Programaciones DI, IL, IM y CbC activas. Tareas creadas en PRY-0071. |
| AMB-2 | Arranque aprobado | Todo AMB-1 aceptado, C-ARR Aprobada por la socia. Matriz cargada y validada (V1 a V3 sin errores A). Paquete 1125 generado. |
| AMB-3 | En elaboracion | AMB-2 mas comparables aceptados, rango calculado y ajuste a la mediana, C-EXT Aprobada, nodos 3.10 y 4 En edicion, un borrador IA aceptado. |
| AMB-4 | Emitido | AMB-3 mas hallazgos cerrados, C-EMI Aprobada, version v1 del IL Publicada (inmutable) y visible en el portal del cliente. |
| AMB-5 | Presentado | AMB-4 mas XML 1125 EXITOSO, F120 presentado y acuses cargados. Obligaciones DI e IL en Presentada. |
| AMB-6 | Cartera en temporada | Seis encargos AG 2025 en etapas distintas (uno por ambiente AMB-1 a AMB-5 y uno en Borrador) para probar efectos masivos. |

Usuarios: los mismos de la maqueta (T-SOC socia, T-GER gerente, T-DOC documentador, T-QA calidad, T-MET metodologia,
C-ADM administrador del cliente, C-COL colaboradora del cliente). Fecha simulada base: 15/07/2026, salvo que la historia diga otra.

## Kit de datos malos (KDM)

Archivos y valores de prueba que hay que preparar una vez. Todos ficticios.

| Codigo | Que es | Para probar |
|---|---|---|
| KDM-01 | Matriz Excel con las columnas en otro orden y una columna obligatoria faltante (Tax ID) | Importador que no carga a ciegas |
| KDM-02 | Matriz Excel en formato numerico de EE. UU. (1,234,567.89) | Lectura de separadores |
| KDM-03 | PDF de EEFF protegido con clave | Archivo que no se puede leer |
| KDM-04 | Archivo de prueba antivirus EICAR (cadena estandar inofensiva) | Cuarentena |
| KDM-05 | Archivo de 0 bytes con nombre de contrato | Archivo vacio |
| KDM-06 | El mismo EEFF subido dos veces (misma huella SHA-256) | Duplicados |
| KDM-07 | EEFF del ano 2024 cargado como AG 2025 | Periodo equivocado |
| KDM-08 | Matriz con valores en USD marcada como COP (ingresos 1.000 veces menores que los EEFF) | Moneda equivocada |
| KDM-09 | Vinculado repetido: VINCULADA EJEMPLO LLC y VINCULADA EJEMPLO L.L.C. con el mismo Tax ID; un NIT con DV errado | Duplicados y DV |
| KDM-10 | Matriz cuyos ingresos con vinculados superan en 12 % el total de ingresos de los EEFF | Cuadre con EEFF |
| KDM-11 | Operacion fechada 15/02/2026 en un encargo AG 2025, y una con valor negativo | Fechas y signos |
| KDM-12 | Respuesta simulada de la DIAN al XML 1125: RECHAZADO con 3 errores por casilla | Rechazo externo |
| KDM-13 | Acuse de otro NIT y otro ano cargado como acuse del F120 | Acuse equivocado |
| KDM-14 | Plantilla F2 de la version anterior (sin la columna de tasa) | Plantillas viejas |

## Como leer cada historia

- **Historia:** quien, que quiere y para que.
- **Novedad:** lo que sale mal o cambia.
- **Ambiente:** de donde arranca.
- **Pasos:** lo que hara el cursor simulado.
- **Esperado:** lo que el software debe hacer. Es el criterio de aceptacion.
- **Hoy:** que cubre la maqueta actual. "No" significa que falta construir la pantalla o la transicion antes de simular.

---

## A. Cancelaciones, suspensiones y cobro

### NV-A01 - El cliente no paga: la socia suspende el encargo
- **Historia:** Como socia (T-SOC) quiero suspender un encargo por falta de pago para no seguir trabajando sin perder lo hecho.
- **Novedad:** el cliente tiene la factura vencida a 60 dias.
- **Ambiente:** AMB-2.
- **Pasos:** abrir el encargo; pulsar Suspender; intentar sin motivo (bloqueado); escribir "Cartera vencida 60 dias"; confirmar; entrar como C-ADM y ver el portal; correr el worker con fecha 01/08/2026.
- **Esperado:** el encargo queda Suspendido con motivo, fecha y autor. Las programaciones quedan Pausadas y el worker no dispara nada. Las tareas de PRY-0071 llevan la etiqueta "Suspendido" y no se pueden avanzar. El portal muestra "Encargo suspendido, comuniquese con la firma" sin borrar nada. El vencimiento legal sigue visible con su semaforo (P8). Todo queda en la bitacora.
- **Reglas:** RN-PT-100, P3, P6, P8. **Hoy:** SIMULADA, caso NV-A01 de la maqueta (cumple).

### NV-A02 - El cliente paga y el encargo se reanuda
- **Historia:** Como socia quiero reanudar el encargo donde iba para no rehacer trabajo.
- **Novedad:** el cliente paga cinco meses despues: durante la suspension vencieron obligaciones legales y una programacion.
- **Ambiente:** el final de NV-A01, con la fecha movida al 20/08/2026.
- **Pasos:** pulsar Reanudar; ver las obligaciones ya vencidas con sus dias de retraso y su exposicion; intentar reanudar sin escribir la decision (bloqueado); escribir la decision y reanudar; decidir una por una las programaciones vencidas (omitir pide motivo).
- **Esperado:** antes de reanudar, el sistema muestra lo que vencio con el encargo suspendido (P8) y exige la decision escrita de la socia. El encargo vuelve a la etapa exacta en que estaba (Insumos del cliente). Las programaciones vencidas no se disparan solas: se ofrecen una por una (P10) y no se duplican tareas. En la cabecera queda el aviso de las obligaciones que se presentaran extemporaneas, con la exposicion estimada [Verificar con asesor].
- **Reglas:** RN-PT-101, P7, P8, P10. **Hoy:** SIMULADA, caso NV-A02 de la maqueta (cumple).

### NV-A03 - El cliente cancela la orden a mitad del trabajo
- **Historia:** Como socia quiero cancelar un encargo que el cliente ya no quiere para cerrar todo lo pendiente y cobrar lo ejecutado.
- **Novedad:** el cliente cancela con el analisis economico a medias.
- **Ambiente:** AMB-3.
- **Pasos:** pulsar Cancelar encargo; ver la lista de impacto; confirmar con motivo; revisar tablero, programador, portal y expediente.
- **Esperado:** antes de confirmar, el sistema muestra lo que se afectara: programaciones, tareas abiertas y las invitaciones del portal que solo daban acceso a este encargo (P4). Despues, el encargo queda Cancelado. Las tareas se cierran como "Cancelada", no se borran. Los flujos se detienen y se revocan solo las invitaciones de este encargo: las de otros encargos del mismo cliente se conservan. Los archivos se conservan por el termino de conservacion (nota 06) y no se purgan. El avance por etapa queda como dato para facturar lo ejecutado. Desde el portal, el cliente solo puede descargar lo que ya le habian entregado.
- **Reglas:** RN-PT-102, P2, P4, P6. **Hoy:** SIMULADA, caso NV-A03 de la maqueta (cumple).

### NV-A04 - Se cancela el encargo equivocado y se deshace
- **Historia:** Como socia quiero deshacer una cancelacion hecha por error para no recrear el encargo.
- **Novedad:** se cancelo EMPRESA DEMO en lugar de COMERCIAL EJEMPLO.
- **Ambiente:** el final de NV-A03.
- **Pasos:** abrir el encargo cancelado; pulsar Deshacer cancelacion; ver lo que se restaura; confirmar.
- **Esperado:** vuelve al estado previo. Las tareas se reabren y las programaciones quedan Pausadas para revisarlas una por una (P10). Las invitaciones revocadas no reviven solas: se reenvian si se pide. Despues de 30 dias ya no se puede deshacer: solo se clona en un encargo nuevo.
- **Reglas:** RN-PT-103. **Hoy:** SIMULADA, caso NV-A04 de la maqueta (cumple).

### NV-A05 - Se cancela una sola obligacion
- **Historia:** Como gerente quiero marcar el informe maestro como No aplica cuando el cliente deja de estar obligado, sin tocar la DI ni el IL.
- **Novedad:** el cliente informa a mitad de temporada que al cierre del ano ya no pertenecia a un grupo multinacional. (Si el maestro lo prepara la casa matriz la obligacion NO desaparece: se cumple adjuntando el informe del grupo, caso IM05.)
- **Ambiente:** AMB-3.
- **Pasos:** el cliente carga el certificado desde su portal (entra al expediente con su RI); el gerente marca IM como No aplica; intentarlo sin soporte (bloqueado); elegir el certificado del expediente y escribir el motivo; la socia aprueba; luego revertir a Pendiente, que pide motivo.
- **Esperado:** con el soporte del expediente, el IM pasa a No aplica y la programacion FLW-PT-IM se cancela; la DI y el IL no cambian. Revertir exige motivo (P3); al revertir, todo vuelve y la programacion queda pausada para revisar (P10).
- **Reglas:** RN-PT-108, RN-PT-14, P3. **Hoy:** SIMULADA, caso NV-A05 de la maqueta (cumple).

### NV-A06 - El cliente se va a otra firma despues de la emision
- **Historia:** Como socia quiero entregar el expediente y cerrar el acceso de un cliente que se retira.
- **Novedad:** el cliente cambia de firma para el ano siguiente.
- **Ambiente:** AMB-4.
- **Pasos:** pulsar Cerrar encargo; generar el paquete de entrega del expediente; definir la fecha de fin de acceso al portal.
- **Esperado:** el paquete lleva los entregables publicados, los acuses y la bitacora de descargas. El acceso del cliente vence en la fecha fijada. Los papeles de trabajo internos no se entregan. El encargo queda Cerrado y no se puede reabrir; se puede consultar.
- **Reglas:** P2, P5. **Hoy:** SIMULADA, caso NV-A06 de la maqueta (cumple).

## B. Marcha atras y reapertura

### NV-B01 - El cliente necesita corregir un formulario ya aceptado
- **Historia:** Como administradora del cliente (C-ADM) quiero corregir el F2 aceptado porque el contrato de prestamo cambio.
- **Novedad:** la tasa real del prestamo era 7,2 % y no 6,8 %.
- **Ambiente:** AMB-3.
- **Pasos:** C-ADM pide reabrir el F2 con motivo; el gerente ve la lista de impacto y reabre; C-ADM corrige y envia; el gerente acepta.
- **Esperado:** el F2 vuelve a Devuelto. Pasan a Desactualizado la matriz (fila del prestamo), el rango del prestamo, los nodos 3.x que lo usan y el paquete DI. C-ARR queda "Requiere re-aprobacion" porque el cambio toca un insumo esencial. La version vieja del F2 queda consultable. Al aceptar, todo lo Desactualizado se recalcula y queda listo para revisar.
- **Reglas:** RN-PT-104, P4. **Hoy:** SIMULADA, caso NV-B01 de la maqueta (cumple).

### NV-B02 - La socia aprueba una compuerta por error
- **Historia:** Como socia quiero revertir la aprobacion de C-ARR que di por error, sin borrar el registro.
- **Novedad:** aprobo C-ARR del encargo equivocado.
- **Ambiente:** AMB-2.
- **Pasos:** abrir la compuerta; pulsar Revertir; escribir el motivo; ver el tablero.
- **Esperado:** la compuerta vuelve a Pendiente con un registro de reversa; la aprobacion original no se borra (P2). Las tareas que avanzaron por esa compuerta vuelven a su columna anterior, y el flujo BPMN registra la salida por Devuelto. Si alguien ya trabajo en la etapa siguiente, ese trabajo se conserva y queda marcado.
- **Reglas:** RN-PT-105, RN-PT-110, P9. **Hoy:** SIMULADA, caso NV-B02 de la maqueta (cumple).

### NV-B03 - Aparece un hallazgo despues de C-EMI aprobada
- **Historia:** Como revisora de calidad (T-QA) quiero registrar un hallazgo A encontrado despues de aprobada la emision.
- **Novedad:** calidad encuentra un error de calculo antes de publicar.
- **Ambiente:** AMB-3 con C-EMI Aprobada, sin publicar.
- **Pasos:** registrar el hallazgo A con su RI-nn; intentar publicar como gerente.
- **Esperado:** C-EMI vuelve sola a Pendiente con el motivo "hallazgo A abierto despues de la aprobacion" y el semaforo pasa a rojo. Publicar queda bloqueado. Se avisa a la socia.
- **Reglas:** RN-PT-105, G02 extendido. **Hoy:** SIMULADA, caso NV-B03 de la maqueta (cumple).

### NV-B04 - La version publicada tiene un error
- **Historia:** Como gerente quiero corregir un informe ya publicado al cliente sin alterar lo que el cliente descargo.
- **Novedad:** el cliente detecta un error de digitacion en el IL v1 publicado.
- **Ambiente:** AMB-4.
- **Pasos:** pulsar "Nueva version" y escribir el motivo; intentar aprobar la v2 sin cambios (bloqueado); el documentador corrige la seccion, la aprueba y verifica el documento; calidad revisa la correccion; la socia aprueba C-EMI de nuevo; el gerente publica la v2; entrar como C-ADM.
- **Esperado:** la v1 no se puede editar (P5). La v2 nace con su motivo y no se aprueba si es igual a la v1: exige una correccion, la revision de calidad de esa correccion y otra vez C-EMI. El portal muestra la v2 como vigente y la v1 como Reemplazada, aun descargable. La bitacora conserva quien descargo la v1. Al cliente se le avisa sin cifras.
- **Reglas:** RN-PT-106, P5. **Hoy:** SIMULADA, caso NV-B04 de la maqueta (cumple).

### NV-B05 - Ya presentado, se descubre un error en la declaracion informativa
- **Historia:** Como socia quiero corregir una DI ya presentada para reducir la sancion.
- **Novedad:** se omitio una operacion con un vinculado.
- **Ambiente:** AMB-5.
- **Pasos:** en la obligacion DI pulsar Corregir; ver el encargo de correccion creado y enlazado; el documentador agrega la operacion omitida y ve la sancion calculada; genera el XML con concepto 2 (reemplazo); la socia aprueba C-EMI; el gerente publica; el cliente presenta y carga el acuse.
- **Esperado:** el encargo original queda intacto (P5). Se crea un encargo de correccion enlazado (nota 10) que responde solo por la DI. La sancion se calcula sobre el valor de la operacion omitida, reducida al 50 % por corregir antes del pliego o requerimiento (ET 260-11 B3, B4 y B6 [Verificar con asesor]). La correccion pasa por C-EMI y publicacion como cualquier emision. La obligacion original pasa a Corregida solo cuando el cliente carga el acuse de la correccion: la firma no registra la presentacion. El plazo maximo para corregir es el termino del art. 588, hoy 3 anos [Verificar].
- **Reglas:** RN-PT-107. **Hoy:** SIMULADA, caso NV-B05 de la maqueta (cumple).

### NV-B06 - Correccion del informe local despues de presentado, y el limite
- **Historia:** Como socia quiero saber cuanto cuesta corregir el IL y cuando ya no se puede.
- **Novedad:** hay que cambiar el metodo de una operacion.
- **Ambiente:** AMB-5; segunda variante con "liquidacion oficial notificada".
- **Pasos:** pulsar Corregir IL; ver el calculo de la sancion; repetir en la variante.
- **Esperado:** la sancion es del 1 % de las operaciones corregidas con tope de 5.000 UVT, o del 4 % con tope de 20.000 UVT si ya hubo requerimiento o pliego (ET 260-11 A7 [Verificar con asesor]). En la variante, el sistema bloquea: despues de la liquidacion oficial no se puede corregir.
- **Reglas:** RN-PT-107. **Hoy:** SIMULADA, caso NV-B06 de la maqueta (cumple).

### NV-B07 - Se rechaza un comparable y luego se restaura
- **Historia:** Como documentador quiero restaurar un comparable que rechace por error.
- **Novedad:** el motivo del rechazo era equivocado.
- **Ambiente:** AMB-3.
- **Pasos:** rechazar un comparable con motivo; ver el nuevo rango; restaurarlo con otro motivo.
- **Esperado:** el rango vuelve al valor original. Los dos movimientos quedan en el historial del comparable, y los nodos que usan el rango pasan a Desactualizado y luego vuelven a quedar listos para revisar.
- **Reglas:** RN-PT-109. **Hoy:** SIMULADA, caso NV-B07 de la maqueta (cumple).

### NV-B08 - Mover una tarjeta hacia atras en el tablero
- **Historia:** Como gerente quiero devolver una tarea a la etapa anterior cuando el trabajo no sirve.
- **Novedad:** el borrador del 3.10 se hizo con el rango viejo.
- **Ambiente:** AMB-3.
- **Pasos:** arrastrar la tarjeta a la columna anterior; intentar sin motivo (bloqueado); escribir el motivo.
- **Esperado:** la tarjeta retrocede y el flujo sale por Devuelto. La tarea muestra el motivo y el responsable recibe el aviso. Un C-ADM no puede retroceder tarjetas.
- **Reglas:** RN-PT-110. **Hoy:** SIMULADA, caso NV-B08 de la maqueta (cumple).

## C. Datos y archivos malos

### NV-C01 - Matriz con las columnas en otro orden
- **Historia:** Como documentador quiero importar la matriz aunque el cliente cambio el orden de las columnas.
- **Novedad:** archivo KDM-01.
- **Ambiente:** AMB-1.
- **Pasos:** importar KDM-01; ver el mapeo propuesto por encabezado; ver el rechazo por la columna Tax ID faltante.
- **Esperado:** el importador reconoce las columnas por su encabezado y propone un mapeo, sin cargar a ciegas. Si falta una columna obligatoria, rechaza el archivo completo con la lista de lo que falta. No queda ninguna fila a medio cargar (transaccion).
- **Reglas:** P6. **Hoy:** SIMULADA, caso NV-C01 de la maqueta (cumple).

### NV-C02 - Formato numerico de otro pais
- **Historia:** Como documentador quiero que los montos con separadores de EE. UU. se lean bien.
- **Novedad:** archivo KDM-02.
- **Ambiente:** AMB-1.
- **Pasos:** importar KDM-02; ver la vista previa de 5 filas interpretadas; confirmar el formato.
- **Esperado:** el sistema detecta que el formato es ambiguo y muestra como leyo cada valor antes de confirmar. Nunca convierte en silencio 1,234,567.89 en 1.234 ni en 1.234.567.890.
- **Reglas:** RN-PT-51 extendida. **Hoy:** SIMULADA, caso NV-C02 de la maqueta (cumple).

### NV-C03 - Archivo vacio, protegido o con virus
- **Historia:** Como administradora del cliente quiero saber por que mi archivo no entro.
- **Novedad:** archivos KDM-03, KDM-04 y KDM-05.
- **Ambiente:** AMB-1.
- **Pasos:** el cliente carga cada archivo desde su portal (Archivos para la firma); el gerente abre el encargo y ve los avisos.
- **Esperado:** los tres quedan En cuarentena o rechazados con un motivo claro ("archivo vacio", "protegido con clave", "fallo el analisis de seguridad"). La solicitud no pasa a Cargado y el archivo no entra al expediente. El cliente ve el motivo en su lista y a la firma le llega el mismo aviso con el nombre de quien cargo. La firma no sube archivos del cliente.
- **Reglas:** C09 extendido. **Hoy:** SIMULADA, caso NV-C03 de la maqueta (cumple).

### NV-C04 - El mismo archivo dos veces y una version nueva
- **Historia:** Como administradora del cliente quiero subir una version corregida de los EEFF sin duplicar.
- **Novedad:** archivo KDM-06, y despues una version distinta del mismo documento.
- **Ambiente:** AMB-1.
- **Pasos:** el cliente sube KDM-06 dos veces desde su portal; luego sube la version corregida.
- **Esperado:** la segunda subida identica se detecta por la huella SHA-256 y no se duplica. La version nueva deja la anterior en Reemplazado, aun consultable, y lo que dependia de los EEFF pasa a Desactualizado.
- **Reglas:** P2, P4. **Hoy:** SIMULADA, caso NV-C04 de la maqueta (cumple).

### NV-C05 - EEFF de otro ano
- **Historia:** Como gerente quiero que el sistema me alerte si los EEFF no son del ano gravable.
- **Novedad:** archivo KDM-07.
- **Ambiente:** AMB-1.
- **Pasos:** el cliente carga KDM-07 desde su portal; el gerente abre el aviso e intenta aceptarlo sin observacion (bloqueado); lo acepta con observacion firmada.
- **Esperado:** al cargar se lee el periodo del documento; si no coincide con AG 2025 queda con alerta. El cliente ve que la firma decide; la firma no puede Aceptar sin una observacion firmada.
- **Reglas:** [PROPUESTA]. **Hoy:** SIMULADA, caso NV-C05 de la maqueta (cumple).

### NV-C06 - Montos en otra moneda
- **Historia:** Como documentador quiero detectar una matriz en dolares marcada como pesos.
- **Novedad:** archivo KDM-08.
- **Ambiente:** AMB-2.
- **Pasos:** importar KDM-08; ver la alerta de orden de magnitud; intentar convertir sin tasa (bloqueado); escribir la tasa, su fecha y su fuente; convertir.
- **Esperado:** el sistema compara contra los ingresos de los EEFF y alerta cuando la diferencia es de orden x1.000. No trae una tasa propia: quien importa escribe la tasa, su fuente y su fecha, y la conversion queda trazada en cada fila con esos datos y con su nombre. El criterio de conversion (tasa de cada operacion, promedio o de cierre) esta por definir con la firma [Verificar con asesor].
- **Reglas:** RN-PT-51 extendida. **Hoy:** SIMULADA, caso NV-C06 de la maqueta (cumple).

### NV-C07 - La matriz no cuadra con los EEFF
- **Historia:** Como documentador quiero saber si las operaciones con vinculados son coherentes con los EEFF.
- **Novedad:** archivo KDM-10.
- **Ambiente:** AMB-2.
- **Pasos:** importar KDM-10; ver la diferencia; intentar pasar C-AM.
- **Esperado:** la carga se permite, pero queda una observacion con la diferencia (12 % contra una tolerancia parametrizable, propuesta del 1 %). Mientras la observacion no se cierre con explicacion, C-AM no se aprueba.
- **Reglas:** [PROPUESTA]. **Hoy:** SIMULADA, caso NV-C07 de la maqueta (cumple).

### NV-C08 - Vinculado duplicado y DV errado
- **Historia:** Como gerente quiero unir dos vinculados que son el mismo.
- **Novedad:** datos KDM-09.
- **Ambiente:** AMB-1.
- **Pasos:** ver la alerta de posible duplicado por el Tax ID; unirlos; corregir el DV.
- **Esperado:** el sistema propone unir por Tax ID o NIT, nunca por nombre. Al unir, las operaciones de los dos quedan en uno y el cambio queda trazado. El DV se calcula y el DV errado no se acepta.
- **Reglas:** A01 extendido. **Hoy:** SIMULADA, caso NV-C08 de la maqueta (cumple).

### NV-C09 - Operacion fuera del ano y monto negativo
- **Historia:** Como documentador quiero que la matriz no acepte operaciones fuera del periodo.
- **Novedad:** datos KDM-11.
- **Ambiente:** AMB-2.
- **Pasos:** importar; ver los errores con la celda exacta.
- **Esperado:** la fecha fuera del AG 2025 y el valor negativo aparecen como error A en la celda exacta, como en D03.
- **Reglas:** RN-PT-31. **Hoy:** SIMULADA, caso NV-C09 de la maqueta (cumple).

### NV-C10 - Plantilla vieja
- **Historia:** Como administradora del cliente quiero saber que use una plantilla desactualizada.
- **Novedad:** archivo KDM-14.
- **Ambiente:** AMB-1.
- **Pasos:** el cliente carga KDM-14 desde su portal.
- **Esperado:** el sistema detecta la version de la plantilla, rechaza con el enlace a la vigente y no lee nada parcialmente.
- **Reglas:** C08 extendido. **Hoy:** SIMULADA, caso NV-C10 de la maqueta (cumple).

### NV-C11 - Datos de otra empresa del grupo
- **Historia:** Como gerente quiero mover un insumo cargado en la entidad equivocada del grupo sin pedirlo de nuevo.
- **Novedad:** el cliente subio desde su portal un insumo de la filial en el encargo de la matriz.
- **Ambiente:** AMB-6.
- **Pasos:** marcar el insumo como "de otra entidad"; moverlo al encargo correcto.
- **Esperado:** el insumo pasa al otro encargo con su RI-nn y su huella; el encargo de origen lo muestra como Movido, no como borrado. Solo se puede mover entre entidades del mismo cliente.
- **Reglas:** P2, regla inviolable 1. **Hoy:** SIMULADA, caso NV-C11 de la maqueta (cumple).

## D. Mal uso del procedimiento y de los usuarios

### NV-D01 - Doble clic en Enviar y en Aprobar
- **Historia:** Como cualquier usuario quiero que un doble clic no envie ni apruebe dos veces.
- **Novedad:** clic repetido o red lenta.
- **Ambiente:** AMB-1.
- **Pasos:** doble clic en Enviar F3; doble clic en Aprobar C-ARR.
- **Esperado:** una sola accion, una sola entrada en la bitacora y un solo aviso. El boton se deshabilita mientras procesa.
- **Reglas:** P7. **Hoy:** SIMULADA, caso NV-D01 de la maqueta (cumple).

### NV-D02 - Dos personas editan lo mismo a la vez
- **Historia:** Como documentador quiero no pisar el trabajo de un companero.
- **Novedad:** dos documentadores abren el nodo 3.10 al mismo tiempo.
- **Ambiente:** AMB-3.
- **Pasos:** A y B abren el nodo; A guarda; B intenta guardar.
- **Esperado:** B recibe un aviso de conflicto con la opcion de comparar; nada se pisa (concurrencia optimista, regla inviolable 8).
- **Reglas:** P2. **Hoy:** SIMULADA, caso NV-D02 de la maqueta (cumple).

### NV-D03 - El documentador se va con tareas abiertas
- **Historia:** Como gerente quiero reasignar todo lo de un documentador que sale de la firma.
- **Novedad:** retiro de un T-DOC con 7 tareas y 2 borradores.
- **Ambiente:** AMB-6.
- **Pasos:** desactivar al usuario; ver su carga; reasignar en bloque.
- **Esperado:** no se puede desactivar sin antes reasignar o confirmar. Sus borradores pasan al nuevo responsable con el historial, y el usuario pierde el acceso de inmediato.
- **Reglas:** P6. **Hoy:** SIMULADA, caso NV-D03 de la maqueta (cumple).

### NV-D04 - Cambia la administradora del cliente
- **Historia:** Como gerente quiero pasar el rol C-ADM a otra persona cuando la actual renuncia.
- **Novedad:** la C-ADM se retira de la empresa cliente.
- **Ambiente:** AMB-1.
- **Pasos:** invitar a la nueva C-ADM; transferir el rol; revocar a la saliente.
- **Esperado:** las invitaciones que hizo la saliente quedan vigentes (son de la empresa), pero se registra quien las hizo. La saliente pierde el acceso. Lo que envio queda a su nombre en la bitacora. Nunca hay un cliente sin C-ADM.
- **Reglas:** H05 extendido. **Hoy:** SIMULADA, caso NV-D04 de la maqueta (cumple).

### NV-D05 - Saltarse el orden
- **Historia:** Como firma quiero que el cliente no pueda adelantarse a pasos que aun no tocan.
- **Novedad:** el cliente carga un acuse antes de que la firma emita, y el gerente intenta presentar sin C-EMI.
- **Ambiente:** AMB-3.
- **Pasos:** C-ADM intenta cargar el acuse del F120; T-GER intenta marcar la DI como presentada.
- **Esperado:** las dos acciones se bloquean con un mensaje que dice que falta y quien lo tiene.
- **Reglas:** RN-PT-96, P9. **Hoy:** SIMULADA, caso NV-D05 de la maqueta (cumple).

### NV-D06 - Aprobar el propio trabajo
- **Historia:** Como firma quiero que nadie revise ni apruebe lo que el mismo hizo.
- **Novedad:** el documentador tiene tambien rol de calidad.
- **Ambiente:** AMB-3.
- **Pasos:** el documentador intenta cerrar un hallazgo sobre su propio nodo.
- **Esperado:** se bloquea por segregacion. El hallazgo sigue Abierto y queda registrado el intento.
- **Reglas:** P9, G08 extendido. **Hoy:** SIMULADA, caso NV-D06 de la maqueta (cumple).

### NV-D07 - La sesion expira mientras se diligencia
- **Historia:** Como administrador del cliente quiero no perder un F3 largo si se vence la sesion.
- **Novedad:** la sesion vence a los 15 minutos de inactividad (requisito de seguridad) a mitad del F3; el usuario vuelve a los 40 minutos.
- **Ambiente:** AMB-1.
- **Pasos:** llenar media pagina; simular la expiracion; volver a entrar.
- **Esperado:** el autoguardado (requisito de los formularios) conserva lo escrito y al volver se recupera. Nunca se envia un formulario incompleto.
- **Reglas:** requisitos de sesion y de autoguardado de la nota de seguridad. **Hoy:** SIMULADA, caso NV-D07 de la maqueta (cumple).

### NV-D08 - Responder sin corregir
- **Historia:** Como gerente quiero que una observacion no se cierre solo porque el cliente respondio.
- **Novedad:** el cliente responde "ya esta" pero el dato sigue igual.
- **Ambiente:** AMB-1.
- **Pasos:** C-ADM responde la observacion del F2 sin cambiar la tasa; el gerente revisa.
- **Esperado:** la observacion queda Respondida, no Cerrada. El sistema marca que el campo no cambio y el gerente puede reabrirla.
- **Reglas:** C07 extendido. **Hoy:** SIMULADA, caso NV-D08 de la maqueta (cumple).

## E. Cambios de contexto

### NV-E01 - Los parametros del ano estaban mal y hay que reabrirlos
- **Historia:** Como responsable de metodologia quiero corregir una UVT mal digitada en un ano ya aprobado, sabiendo a quien afecta.
- **Novedad:** se aprobo una UVT 2025 errada.
- **Ambiente:** AMB-6.
- **Pasos:** pedir la reapertura; ver la lista de impacto (6 encargos, cuales cambian de obligacion); la socia aprueba la reapertura; corregir; aprobar.
- **Esperado:** la lista de impacto aparece antes de confirmar (P4). Las obligaciones se recalculan: se marcan los encargos que ganan o pierden una obligacion. Los encargos Presentados no se tocan y solo reciben una alerta (P5). Todo queda trazado.
- **Reglas:** RN-PT-111, A03 extendido. **Hoy:** SIMULADA, caso NV-E01 de la maqueta (cumple).

### NV-E02 - Cambia un plazo por decreto a mitad de temporada
- **Historia:** Como metodologia quiero mover los vencimientos cuando el Gobierno cambia el calendario.
- **Novedad:** un decreto [ficticio para la prueba] corre una semana el vencimiento de la DI.
- **Ambiente:** AMB-6.
- **Pasos:** cargar el nuevo calendario con su fuente; aprobar; ver la cartera.
- **Esperado:** los vencimientos se mueven y las programaciones se recalculan. Las tareas ya creadas cambian de fecha, no se duplican, y se avisa a los gerentes.
- **Reglas:** RN-PT-111. **Hoy:** SIMULADA, caso NV-E02 de la maqueta (cumple).

### NV-E03 - El cliente deja de estar obligado
- **Historia:** Como gerente quiero ajustar el encargo cuando el cliente ya no supera el umbral.
- **Novedad:** con los EEFF corregidos, el patrimonio queda por debajo del tope.
- **Ambiente:** AMB-2.
- **Pasos:** el cliente carga los EEFF corregidos desde su portal (archivo, cifras y motivo); el gerente los revisa y acepta; ver el recalculo; la socia confirma las obligaciones que pasan a No aplica.
- **Esperado:** los EEFF corregidos llegan como archivo del cliente, con su RI en el expediente: la firma no teclea las cifras. Las obligaciones afectadas pasan a No aplica con ese soporte (RN-PT-108). El trabajo hecho se conserva. La socia decide entre cerrar o reducir el alcance. Una operacion JNC sigue obligando aunque no se supere el umbral (B01).
- **Reglas:** RN-PT-108. **Hoy:** SIMULADA, caso NV-E03 de la maqueta (cumple).

### NV-E04 - Aparece tarde un vinculado no informado
- **Historia:** Como gerente quiero incorporar una operacion que el cliente olvido, despues del arranque.
- **Novedad:** se descubre un prestamo con una vinculada en una jurisdiccion no cooperante.
- **Ambiente:** AMB-3.
- **Pasos:** agregar el vinculado y la operacion; ver la cascada.
- **Esperado:** la matriz, el rango, los nodos y el paquete DI pasan a Desactualizado, y C-ARR queda "Requiere re-aprobacion". Si la operacion crea una obligacion nueva (JNC), esta aparece con su programacion.
- **Reglas:** P4. **Hoy:** SIMULADA, caso NV-E04 de la maqueta (cumple).

### NV-E05 - El cliente cambia de razon social
- **Historia:** Como gerente quiero actualizar el nombre del cliente sin alterar lo ya emitido.
- **Novedad:** fusion: EMPRESA DEMO S.A.S. pasa a llamarse EMPRESA DEMO HOLDING S.A.S. con el mismo NIT.
- **Ambiente:** AMB-4.
- **Pasos:** cambiar la razon social; ver los entregables publicados; abrir una version nueva; calidad revisa el cambio; la socia aprueba; el gerente publica.
- **Esperado:** lo publicado conserva el nombre de su fecha y la version nueva usa el nombre nuevo, despues de la revision de calidad y de C-EMI. El historial muestra el cambio. Si cambia el NIT, se trata como cliente nuevo enlazado.
- **Reglas:** P5. **Hoy:** SIMULADA, caso NV-E05 de la maqueta (cumple).

### NV-E06 - Un festivo nuevo mueve un vencimiento
- **Historia:** Como metodologia quiero agregar un dia no habil decretado tarde.
- **Novedad:** se declara dia civico a mitad de septiembre [ficticio para la prueba].
- **Ambiente:** AMB-6.
- **Pasos:** agregar el festivo en los parametros (reapertura RN-PT-111); ver los vencimientos.
- **Esperado:** los vencimientos que contaban ese dia se corren un dia habil y la holgura se recalcula.
- **Reglas:** A09, RN-PT-111. **Hoy:** SIMULADA, caso NV-E06 de la maqueta (cumple).

## F. DIAN y terceros

### NV-F01 - La DIAN rechaza el XML 1125
- **Historia:** Como cliente quiero que la firma me entregue un XML corregido cuando la DIAN rechaza el que envie.
- **Novedad:** respuesta KDM-12.
- **Ambiente:** AMB-4.
- **Pasos:** el cliente carga la respuesta RECHAZADO desde su portal; ve los errores por casilla; el gerente abre una version nueva; el documentador corrige las celdas marcadas, genera de nuevo el paquete y verifica el documento; calidad revisa; la socia aprueba; el gerente publica la v2; el cliente envia el XML nuevo y carga la respuesta EXITOSO.
- **Esperado:** la respuesta la carga quien envia el XML, el cliente; la firma no envia ni registra respuestas. La obligacion no pasa a Presentada. Los errores se muestran por casilla y marcan la celda de la matriz; mientras el dato no cambie, el paquete no se genera. El XML corregido sale en una version nueva, revisada por calidad y aprobada por la socia. Se cuentan los intentos y cada uno queda con su respuesta y con quien la cargo. Si se acerca el vencimiento, el semaforo pasa a rojo. Tras el EXITOSO la DI sigue Pendiente hasta el acuse del Formulario 120.
- **Reglas:** D04 extendido, RN-PT-81, RN-PT-106. **Hoy:** SIMULADA, caso NV-F01 de la maqueta (cumple).

### NV-F02 - La firma electronica del cliente esta vencida
- **Historia:** Como gerente quiero enterarme a tiempo de que el cliente no podra firmar.
- **Novedad:** la IFE del representante vence 2 dias antes del plazo.
- **Ambiente:** AMB-4, con la fecha 3 dias habiles antes del vencimiento.
- **Pasos:** correr el worker; ver la tarea del cliente "Verificar RUT e IFE"; no marcarla; avanzar un dia.
- **Esperado:** la tarea se crea 3 dias habiles antes (nota 06, linea de tiempo). Si no se marca, escala a la socia y la exposicion se muestra en la cartera.
- **Reglas:** P8. **Hoy:** SIMULADA, caso NV-F02 de la maqueta (cumple).

### NV-F03 - Acuse que no corresponde
- **Historia:** Como gerente quiero que el sistema rechace un acuse de otro NIT u otro ano.
- **Novedad:** archivo KDM-13.
- **Ambiente:** AMB-4.
- **Pasos:** C-ADM carga KDM-13 como acuse del F120.
- **Esperado:** el NIT, el ano y el formulario del acuse se comparan con la obligacion; si no coinciden, se rechaza con el motivo. La obligacion no cambia de estado.
- **Reglas:** H08 extendido. **Hoy:** SIMULADA, caso NV-F03 de la maqueta (cumple).

### NV-F04 - Llega un requerimiento de la DIAN despues de presentado
- **Historia:** Como socia quiero atender un requerimiento con el expediente congelado.
- **Novedad:** requerimiento ordinario sobre el IL.
- **Ambiente:** AMB-5.
- **Pasos:** registrar el requerimiento con su fecha; ver el encargo de atencion enlazado; intentar editar el IL.
- **Esperado:** se crea un encargo de atencion con plazo y tareas. El expediente original queda bloqueado contra cambios. La correccion, si aplica, usa la tarifa posterior al requerimiento (NV-B06).
- **Reglas:** RN-PT-107. **Hoy:** SIMULADA, caso NV-F04 de la maqueta (cumple).

## G. Fallas del sistema

### NV-G01 - El worker estuvo caido tres dias
- **Historia:** Como gerente quiero que al volver el worker no se creen tareas en rafaga ni duplicadas.
- **Novedad:** el worker no corrio del 10 al 13 de agosto.
- **Ambiente:** AMB-6.
- **Pasos:** correr el worker con la fecha del 13/08/2026.
- **Esperado:** cada programacion vencida se dispara una sola vez, marcada "disparo tardio" con la fecha que le tocaba. Lo que ya no tiene sentido (la etapa ya paso) se ofrece para omitir (P10).
- **Reglas:** P7, P10. **Hoy:** SIMULADA, caso NV-G01 de la maqueta (cumple).

### NV-G02 - Un flujo se dispara dos veces
- **Historia:** Como gerente quiero una sola tarea aunque el flujo se reintente.
- **Novedad:** un reintento automatico tras un error de red.
- **Ambiente:** AMB-1.
- **Pasos:** disparar FLW-PT-IL; repetir el disparo con la misma llave.
- **Esperado:** sale una sola tarea en PRY-0071; la llave de idempotencia es encargo + obligacion + programacion.
- **Reglas:** P7. **Hoy:** SIMULADA, caso NV-G02 de la maqueta (cumple).

### NV-G03 - Alguien archiva la tarea que creo el flujo
- **Historia:** Como gerente quiero que el flujo no quede huerfano si archivan su tarea.
- **Novedad:** un usuario archiva la tarjeta del IL en el tablero.
- **Ambiente:** AMB-2.
- **Pasos:** archivar la tarjeta; abrir el encargo; restaurarla.
- **Esperado:** el encargo muestra la alerta "tarea del flujo archivada". Restaurar devuelve la tarjeta con su historial. Nunca se borra fisicamente.
- **Reglas:** P2. **Hoy:** SIMULADA, caso NV-G03 de la maqueta (cumple).

### NV-G04 - La IA no responde o inventa una cifra
- **Historia:** Como documentador quiero que un borrador fallido no ensucie el documento.
- **Novedad:** se agota el tiempo del proveedor de IA y, en un segundo intento, el borrador trae una cifra sin fuente.
- **Ambiente:** AMB-3.
- **Pasos:** pedir el borrador IA; ver el error; reintentar; ver la cifra marcada.
- **Esperado:** el error no deja el nodo en un estado intermedio. La cifra sin fuente queda marcada y bloquea Aceptar hasta que se resuelva (G05). El intento queda registrado en AiUsageLog.
- **Reglas:** G05 extendido. **Hoy:** SIMULADA, caso NV-G04 de la maqueta (cumple).

### NV-G05 - Una subida grande falla a la mitad
- **Historia:** Como administradora del cliente quiero reanudar la subida de 60 MB sin empezar de cero.
- **Novedad:** se cae la conexion en el 50 %.
- **Ambiente:** AMB-1.
- **Pasos:** el cliente sube el archivo desde su portal; se simula el corte; reanuda.
- **Esperado:** la solicitud no pasa a Cargado con un archivo incompleto. La subida se reanuda y la huella se verifica al final.
- **Reglas:** C09 extendido. **Hoy:** SIMULADA, caso NV-G05 de la maqueta (cumple).

---

## Resumen

| Grupo | Historias | Hoy en la maqueta |
|---|---|---|
| A. Cancelaciones, suspensiones y cobro | 6 | 6 simuladas (grupo completo) |
| B. Marcha atras y reapertura | 8 | 8 simuladas (grupo completo) |
| C. Datos y archivos malos | 11 | 11 simuladas (grupo completo) |
| D. Mal uso del procedimiento y de los usuarios | 8 | 8 simuladas (grupo completo) |
| E. Cambios de contexto | 6 | 6 simuladas (grupo completo) |
| F. DIAN y terceros | 4 | 4 simuladas (grupo completo) |
| G. Fallas del sistema | 5 | 5 simuladas (grupo completo) |
| **Total** | **48** | **48 simuladas, 0 parciales** |

Prioridad sugerida para simular: A y B primero (son las que rompen un sistema hecho solo para ir hacia adelante),
despues C y F, y al final D, E y G.

## Como convertirlas en simulaciones (siguiente sesion)

1. Agregar a `X.reset(usuario, modo)` de `maqueta/js/sim.js` los modos AMB-1 a AMB-6 de este documento.
2. Agregar a la maqueta las transiciones de la tabla [PROPUESTA] (botones Suspender, Reanudar, Cancelar, Revertir,
   Nueva version, Corregir) con motivo obligatorio y lista de impacto.
3. Escribir cada historia como `caso({ id: 'NV-A01', g: 'Novedades', t: ..., actor: ..., d: ..., esperado: ..., pasos: [...], check: function () {...} })`.
   El `check` debe probar tanto el estado nuevo como que nada se borro (P2) y que los flujos y tareas quedaron
   compensados (P6).
4. Correr con `runCasos(true)` y llevar los resultados al manual, con capturas, como los 60 casos actuales.
   HECHO el 2026-12-12: seccion Novedades del manual y casos cNV-* del simulador.
