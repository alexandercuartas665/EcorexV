# ADR-0269: Precios de Transferencia, formularios del cliente, revision y compuerta de arranque

**Estado:** Propuesto (en rama; pendiente de revision, integracion y deploy con OK del usuario)
**Fecha:** 2026-12-28
**Relacionado:** ADR-0267 (guarda de avance), ADR-0268 (activacion y flujos)

## Contexto

El cliente entrega sus datos en siete formularios (F1 a F6 y la matriz). La firma los revisa campo a campo y el socio aprueba
el arranque (C-ARR). Hasta ahora esos pasos los cerraba el gerente a mano y nada impedia avanzar sin insumos.

## Restriccion de apertura

El aislamiento del usuario externo (P1) ya existe: ADR-0270. El modulo registra su portal con esa pieza y el servicio de PT le
cierra todo a un usuario externo que no tenga un acceso vigente, aunque tenga un rol de la firma.

**El portal sigue sin abrirse a clientes reales** hasta que la invitacion y el codigo de ingreso (P2) esten listos y la firma
lo apruebe. Mientras tanto se usa solo en local, con usuarios ficticios de la Empresa de demostracion que entran por
`/dev/login` y no tienen clave.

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
    otros clientes. Lee el paquete con topes, sin abrir el libro. Al cliente solo se le avisa de macros, vinculos y hojas ocultas.
    La alerta por nombres de otras empresas la ve unicamente la firma (decision del usuario, 2026-12-28).
18. **Un archivo se mueve solo entre encargos del mismo cliente o de clientes con la misma matriz controlante** (texto del campo
    del encargo, sin tildes ni signos). Lo hacen el gerente y el socio. El destino recibe una copia del registro con la misma
    huella, y el mismo RI-nn si esta libre; el origen queda como Movido y el campo que respondia queda vacio. Si el formulario
    esta aceptado, primero se reabre.
19. **La tarea lleva un enlace a los formularios del encargo**, no una copia (decision del usuario). Es el boton fijo del modulo de tareas
    (`ExternalTaskLink`, 2026-12-30; antes era un comentario):
    `/pt-encargos?id=..&t=formularios&f=..`. La tarea de RUT e IFE abre el resumen. Las tareas anteriores conservan su comentario.
20. **Saber que un formulario existe no es poder abrirlo.** El colaborador ve cerrados los que llena otra persona: ni respuestas,
    ni archivos, ni observaciones. El externo ni los ve. Pedir un archivo ajeno responde 404 y el intento, con persona e IP, queda
    en la bitacora del encargo dueno.
21. **Quien entra a los datos del cliente lo decide su administrador** (RN-PT-98): invita por encargo y secciones, y al externo le
    pone fecha. La firma ve la lista y recibe el aviso. Solo puede revocar o transferir al administrador, nunca dejar al cliente sin
    uno. La invitacion (`pt_invitaciones`) no crea cuenta ni da acceso: eso llega con P2.
22. **Los avisos al cliente son una notificacion y un correo en bandeja** (`pt_correos`), escritos en la transaccion del cambio. El
    portal muestra solo los suyos; no usa la campana. El correo no lleva cifras, motivos ni observaciones (RN-PT-96).
23. **El envio esta apagado por defecto** (`PreciosTransferencia:EnviarCorreos`). Con `PreciosTransferencia:CorreoPrueba` todo va a
    esa direccion; fuera de produccion, sin esa direccion no sale nada. Cada correo sale una vez y lo que tenga mas de 24 horas no sale. Si el proceso se corta durante un envio, ese
    correo queda en Enviando y no se repite.
24. **El calendario del cliente muestra fechas de ley y la solicitud de informacion.** La fecha limite de insumos va en su encargo y
    en el calendario de la firma, no en el del cliente.
25. **La firma solo ve lo que el cliente envia** (decision del usuario, 2026-12-29). De un borrador conoce el avance y la fecha del
    ultimo cambio; en una correccion, la ultima version enviada. Lo aplica el servicio al cargar los insumos. La bitacora no lleva
    contenido hasta el envio, y un archivo que se cambio antes de enviar no llega a la firma.
26. **La plantilla de la matriz pasa al encargo al enviar la MAT**, no al confirmar la carga: antes de enviarla es un borrador.
27. **El F2 se completa riesgo por riesgo.** Los 40 se califican o se marcan "No"; con alguno sin responder no se envia.
28. **El formato 1125 es calculo puro** (`Pt1125`, `Pt1125Archivo`): registros, totales, reglas y XML salen de la matriz y no se editan.
    El paquete (`pt_paquetes_1125`) es una foto con su huella; si la huella de hoy es otra, queda desactualizado. No se borra ninguno.
29. **La hoja de datos no duplica el patrimonio ni los ingresos**: esas dos cifras siguen en el encargo y `pt_encargo_cifras` guarda su
    fuente y quien las valido. Costos y egresos con vinculados viven solo ahi.
30. **El XML que llega de afuera se lee sin DTD ni recursos externos**, con tope de 10 MB, y no se guarda.
31. **Las respuestas que faltan no se suponen**: sin las casillas 66, 87 y 88 no hay paquete. La 87 la responde el F1 aceptado.
32. **Hay un analisis por tipo que se documenta y uno por prestamo** (`pt_analisis`). Lo guardado son los datos y las decisiones de una
    persona; el rango, el indicador, el ajuste propuesto y las faltas se calculan al leer (`PtAnalisisReglas`), nunca se guardan.
33. **El metodo del F-C3 es el de todas las filas del tipo en la matriz.** Desde que se guarda, la matriz deja de editarlo.
34. **El sistema propone el ajuste y una persona lo confirma.** La confirmacion guarda la huella del resultado: si cambia un comparable o
    una cifra, el analisis queda desactualizado y el XML no lleva ajuste hasta confirmar otra vez.
35. **Un prestamo fuera de rango no calcula ajuste**: exige un sustento escrito. Sin formula (parte analizada del exterior, PU u otro
    indicador), el ajuste y su explicacion los escribe una persona.
36. **Un comparable no se borra**: se rechaza o se restaura con motivo y queda su historial (RN-PT-109).
37. **La biblioteca metodologica se versiona entera** (`pt_biblioteca_versiones`). La version 1 vive en el codigo (`PtBiblioteca.Base`) y no
    tiene fila. Metodologia prepara una version a la vez y el socio la aprueba o la devuelve con motivo. El encargo fija su version al
    activarse (RN-PT-04); uno activado antes de esta entrega usa la 1. Ninguna version puede dejar sin cubrir el contenido minimo (RN-PT-90).
38. **El borrador del informe local sale de la plantilla, sin inteligencia artificial**, y la pantalla lo dice. Lo que el sistema no sabe queda
    como marca de validacion, que solo se cierra con un dato y su soporte del expediente (RN-PT-82).
39. **"Desactualizada" no se guarda.** Cada seccion guarda los datos con que se escribio y al leer se comparan con los de hoy, asi que
    ningun modulo tiene que avisar al documento. "Candidato" sale igual: huella del texto verificado y cero faltas al leer.
40. **Cada seccion tiene su propia concurrencia** (`numero`): dos personas trabajan secciones distintas a la vez y, en la misma, la segunda ve
    los dos textos antes de guardar. Cada texto y cada decision quedan en `pt_documento_textos`.
41. **El Word se arma con Open XML al pedirlo y no se guarda.** Hasta la emision lleva la marca de agua BORRADOR (RN-PT-89).
42. **C-EMI guarda la huella de lo aprobado**, separada en partes con nombre (matriz, analisis, informe, paquete, arranque...). La aprobacion vale
    mientras la huella sea la misma y no aparezca ninguna falta: cada cambio lo revisa y, si hace falta, la revoca y regresa las tareas a la
    compuerta. Ademas se compara al leer y al publicar, asi que un cambio por otra via tampoco se publica (RN-PT-105).
43. **La revision de calidad es otra huella** (contenido revisado y estado de los hallazgos). Si algo cambia, la ronda queda sin efecto y hace
    falta otra. La exigen el informe local y toda version nueva (RN-PT-106).
44. **Segregacion por lo que cada quien hizo, no solo por su rol** (RN-PT-93): no revisa ni aprueba el documentador asignado ni quien escribio
    una seccion vigente. Decide C-EMI el socio del encargo o su suplente vigente.
45. **Al publicar se guardan los archivos y su SHA-256.** Lo publicado no se vuelve a generar: una correccion es otra version, con motivo y con un
    cambio de contenido, y la anterior sigue disponible como reemplazada.
46. **Cada descarga usa un enlace de la persona, de 15 minutos**, y queda anotada antes de entregar el archivo (RN-PT-97). El acceso se comprueba
    al crear el enlace y al usarlo. Las consultas del cliente se anotan sin subir la version del encargo.
47. **El acuse lo carga la empresa**: la firma no presenta ni registra acuses. No hay lector de PDF, asi que la persona copia NIT, ano, numero y
    fecha, y el sistema los compara con la obligacion. La notificacion del pais por pais que va en el Formulario 120 queda con su acuse.
48. **Las tareas siguen a la ficha.** Con C-EMI aprobada se cierran los pasos de elaboracion pendientes y la tarea queda en Presentar; el acuse
    completa ese paso. El guarda impide aprobar C-EMI o completar Presentar desde el tablero.
49. **El archivo es automatico** a los dias que diga el ano, dentro del proceso diario. Nada se borra al vencer los anos de conservacion: solo se
    muestra la fecha.
50. **C-AM guarda su propio historial, como C-ARR.** Exige el F6 aceptado, matriz ultima, matriz directa y soporte. Cambiar la propiedad del
    grupo o reabrir el F6 la deja sin efecto y regresa la tarea del informe maestro a la compuerta (RN-PT-33).
51. **El informe maestro usa las mismas tablas y pantallas que el informe local.** Sus cinco secciones llevan el prefijo `IM-`, tienen su propia
    verificacion y su plantilla esta en el codigo, no en la biblioteca: la estructura la fija el decreto. "No aplica" sin motivo no se aprueba.
52. **Pais por pais:** si presenta otra entidad del grupo, solo se piden los datos de la notificacion; si presenta el cliente, las dos tablas por
    jurisdiccion. Se publica en Excel; no se genera el XML de la OCDE.
53. **Una obligacion exigida deja de trabajarse solo con dos personas** (RN-PT-108): la pide el gerente con motivo y soporte y la decide el socio.
    El calculo no cambia: la decision se guarda aparte y se puede revertir. Su tarea se cierra; al revertir sale una nueva.
54. **Corregir y responder un requerimiento abren otro encargo** (RN-PT-107), enlazado al original y con una sola obligacion. Se copian las filas y
    se comparten los archivos guardados. Conserva C-ARR porque los insumos son los mismos; el texto se vuelve a aprobar y siempre pasa por
    calidad y C-EMI. El original solo cambia el estado de la obligacion, a Corregida, cuando la correccion tiene acuse.
55. **Un requerimiento sin responder congela el original**: sin versiones nuevas, sin acuses y sin correccion voluntaria. Los intentos quedan en
    la bitacora. Se responde con constancia, no con un formulario, y no genera otro paquete 1125.
56. **Una correccion o un requerimiento abiertos por error los cancela el socio**, con motivo y solo si no se publico nada.
57. **La sancion es una calculadora, no un dato del encargo.** Usa las tarifas y la UVT de sancion del ano, muestra cada paso y el tope que la limito,
    y dice que no es una liquidacion oficial. No incluye alivios temporales.

58. **Sin los ingresos consolidados no se concluye que el grupo este bajo el umbral**: la cifra dice "sin dato". Con el dato y por debajo, el
    integrante notifica igual, salvo que la opcion del ano diga lo contrario. La opcion se fija al activar, como las demas de sujecion.
59. **El informe maestro toma la matriz ultima de C-AM, una sola fuente.** Si el F6 del cliente dice otro pais, C-AM lo muestra y el texto queda
    con una marca por validar.
60. **Devolver la emision no obliga a cambiar algo antes de aprobarla**, salvo que la opcion del ano lo pida. Entonces hace falta un cambio de
    contenido o una ronda nueva de calidad: al devolver se guarda con que contenido y ronda se hizo.

### Adenda: funciones con IA (E10)

61. **La IA entra por la ruta gobernada de la plataforma**: agente activo de la empresa, proveedor habilitado, cupo del plan y registro de consumo
    (`pt-redactar`, `pt-metodo`, `pt-eeff`). No hay cliente propio. Las tres funciones nacen apagadas y se encienden por ano.
62. **La IA reescribe el borrador de la plantilla**, no escribe desde cero: asi parte de los datos del encargo. El resultado es "Borrador de IA" y vale
    la misma regla de siempre: no cuenta hasta que una persona lo acepta y se aprueba (RN-PT-84). Una cifra que no este en los datos queda marcada.
63. **Los nombres no salen, salvo que el ano diga otra cosa.** Nombre y NIT del cliente, la matriz y los vinculados se cambian por marcadores y se
    reponen al recibir. Un marcador desconocido o sin reponer es una falla y no se guarda nada. Otros nombres escritos en texto libre salen como estan,
    y un archivo se envia completo.
64. **Lo escrito por el cliente viaja como dato**, dentro de un sobre, y las instrucciones van aparte (RN-PT-83). Si parece una orden, se anota.
65. **La revision del metodo es una consulta guardada** que no toca la eleccion (RN-PT-60). **Las cifras leidas de un archivo van todas a "lectura por
    validar"** sin importar la confianza (RN-PT-45); el valor en uso no cambia.
66. **La llamada va fuera del guardado**: si falla o los datos cambiaron mientras tanto, nada queda a medias y la falla se anota en la bitacora.

### Adenda: pulso, suspension y cancelacion (E11, parte 1)

67. **Suspendido y cancelado guardan el estado previo** y vuelven a el. No son una etapa: el avance y la barra de estados usan el previo.
68. **Nada sale en rafaga al volver.** Lo que debio dispararse mientras el encargo estuvo quieto pasa a "por revisar" y una persona decide uno por uno.
    El vencimiento legal no se detiene: si algo vencio, reanudar exige una decision escrita con la exposicion estimada.
69. **Una tarea cerrada no se reabre al deshacer.** Su programacion se libera, queda por revisar y crea una tarea nueva; la bitacora nombra la vieja.
70. **Primero se guarda la cancelacion y luego se cierran las tareas**, cada una por su servicio. Si una falla, el encargo ya esta cancelado y el mensaje
    dice cual quedo abierta: es preferible a un encargo vivo con tareas cerradas.

### Adenda: respuestas de la DIAN, archivos sueltos e importacion (E11, parte 2)

71. **Los errores de la DIAN los copia el cliente.** El formato del archivo de respuesta no esta confirmado; leerlo solo daria datos inventados.
72. **Un rechazo no cambia la declaracion.** Se limpia al publicar un XML nuevo o al cargar el acuse. Mientras quede un error por corregir o atender
    no se genera el paquete: reenviar el mismo XML daria el mismo rechazo.
73. **Un archivo suelto no sirve de insumo del informe local.** Nadie lo ha aceptado; si hace falta, la firma pide que entre por un formulario.
74. **Importar nunca borra.** Una fila que falta en el archivo puede ser un olvido. La vista previa se calcula de nuevo al guardar.

### Adenda: traduccion, XML ilustrativo, mejora continua y enlace (E11, parte 3)

75. **El enlace de aprobacion no reemplaza el ingreso.** Solo dice que encargo abrir: la pagina exige sesion, compara la persona y usa las mismas reglas
    de C-EMI. A otra persona no le muestra nada del encargo y el intento queda en la bitacora. La decision y el cierre del enlace van en una transaccion.
76. **El segundo paso es una confirmacion en pantalla y asi se llama.** `IPtSegundoPaso` es el punto donde entraran las llaves de acceso del nucleo.
77. **El XML del pais por pais es ilustrativo**, lo dice el archivo por dentro y en su nombre, y nace apagado: no se ha comparado con el esquema oficial.
78. **Una propuesta de mejora se suma al protocolo, no lo reemplaza**, y sigue el camino normal de la biblioteca: metodologia prepara y el socio aprueba.
79. **La suma de los costos la hace el sistema, no la IA.** El modelo entrega renglones; asi la cifra se puede seguir hasta el documento.

## Pendiente o provisional

- No sale ningun correo al cliente hasta activar el envio. El correo de invitacion y el ingreso son de P2.
- El F5 no esta definido en el requerimiento: se muestra como PROPUESTA.
- Por validar con la firma: anos para corregir, meses para responder un requerimiento, reduccion por subsanar, umbral del tope menor, que UVT
  se usa en la sancion (por defecto, la del ano siguiente al gravable) y si notifica el pais por pais quien no llega al umbral;
  y si una emision devuelta exige un cambio antes de aprobarla. Son parametros del ano.
- No hay antivirus: la maqueta lo muestra como simulado y el sistema no tiene uno.
