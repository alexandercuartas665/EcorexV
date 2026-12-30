/* Generado: el "por que" de cada simulacion (objetivo q, regla r, que hace el sistema s) y de sus pasos clave (p, por numero de paso).
   Lo leen el simulador en vivo de la maqueta, el simulador paso a paso del manual y el generador del manual. */
window.PORQUE = {
 "A01": {
  "p": {
   "1": "Se abre un asistente por pasos porque cada dato alimenta el siguiente calculo: identificacion, vinculados, cifras, operaciones, sujecion y programacion; asi nada se concluye sin su insumo.",
   "10": "El patrimonio se compara con 100.000 UVT porque ese es el primer tope de la via por tama\u00f1o (RN-PT-10); 6.000 millones lo superan y la DI queda activada.",
   "11": "Los ingresos se convierten a UVT con el valor del a\u00f1o gravable declarado y no con la UVT de hoy (RN-PT-03); el tope de ingresos es 61.000 UVT.",
   "12": "Se piden las operaciones porque el informe local se decide por tipo de operacion y monto acumulado (RN-PT-11), no por el tama\u00f1o de la empresa.",
   "13": "Agregar la operacion crea una fila con tipo y vinculado porque el tope del informe local se mide por tipo sumando todos los vinculados (RN-PT-11).",
   "14": "El monto de 2.500 millones supera 45.000 UVT, por eso ese tipo de operacion queda marcado para documentarse en el informe local (RN-PT-11).",
   "15": "Cada obligacion muestra la regla y la cifra que la activo porque RN-PT-16 exige trazabilidad: quien revise debe ver por que se concluyo DI, IL, IM o CbC.",
   "16": "La programacion propone dias antes y responsables por obligacion porque cada flujo debe dispararse a tiempo frente al vencimiento por ultimo digito del NIT (RN-PT-20, RN-PT-24).",
   "17": "El encargo nace en Borrador y pide al socio activarlo porque la activacion ancla la biblioteca y dispara los flujos (RN-PT-04); crear y activar son decisiones separadas.",
   "2": "La razon social se pide primero porque identifica a la entidad analizada, que debe ser la misma obligada, declarante y titular de los estados financieros (RN-PT-34).",
   "3": "El sistema calcula el DV solo porque aplica el algoritmo modulo 11 de la DIAN al NIT escrito (RN-PT-30); asi evita que un digito mal copiado llegue al expediente.",
   "4": "Se bloquea el avance porque el DV digitado no coincide con el del modulo 11 de la DIAN (RN-PT-30): un NIT mal identificado invalidaria la declaracion y el vencimiento.",
   "5": "El asistente deja seguir porque el DV ya cumple el modulo 11; la regla RN-PT-30 bloquea, no solo avisa, y solo se levanta con el dato correcto.",
   "6": "Aparece la fila del vinculado porque la sujecion depende de con quien se opera: vinculados del exterior, zona franca o JNC activan la declaracion (RN-PT-10).",
   "7": "El nombre del vinculado se guarda porque la DI y el informe local lo identifican por operacion; sin el no hay matriz ni casillas 54 a 63 del formato 1125.",
   "8": "Se pide el Tax ID porque todo vinculado del exterior debe llevar su identificacion fiscal (RN-PT-31) o la declaracion de que no la tiene; sin el, la matriz no se podria enviar mas adelante.",
   "9": "El asistente pasa a cifras porque la via por tama\u00f1o necesita patrimonio bruto e ingresos brutos del a\u00f1o para compararlos con los topes del art. 260-9 (RN-PT-10)."
  },
  "q": "Dejar registrado un cliente nuevo con su NIT validado, sus vinculados, cifras y operaciones, para que el sistema calcule las obligaciones y programe los flujos del encargo.",
  "r": "RN-PT-30 (DV con modulo 11 de la DIAN), RN-PT-10, 11, 14 y 15 (sujecion DI, IL, IM y CbC segun topes en UVT del art. 260-9 y DUR 1.2.2.1.2) y RN-PT-03 (UVT del a\u00f1o gravable).",
  "s": "El asistente valida el DV, convierte las cifras a UVT del a\u00f1o gravable y las compara con los topes para concluir las obligaciones con su fuente; propone la programacion por obligacion y deja el encargo en Borrador hasta que el socio lo active."
 },
 "A02": {
  "p": {
   "1": "El asistente se abre normal porque la validacion del a\u00f1o gravable se hace cuando el calculo la necesita, no antes; asi el gerente puede preparar los datos del cliente.",
   "2": "Se elige un cliente existente porque la regla que se prueba no depende del cliente sino del a\u00f1o gravable del encargo.",
   "3": "Al cambiar a 2026 la pantalla se\u00f1ala que ese a\u00f1o esta en borrador porque sus parametros aun no tienen la aprobacion del socio (RN-PT-01).",
   "4": "El paso de vinculados sigue disponible porque capturar vinculados no usa parametros del a\u00f1o; el bloqueo aplica solo donde empiezan los calculos.",
   "5": "Se puede agregar el vinculado porque sus datos (nombre, pais, Tax ID) no dependen de UVT ni de topes; solo la lista JNC los afectaria y aun no se evalua.",
   "6": "El Tax ID se registra igual porque RN-PT-31 es una regla de identificacion del vinculado, independiente del estado de los parametros del a\u00f1o.",
   "7": "El paso 3 muestra el bloqueo porque alli se convierten cifras a UVT y se comparan con topes; con parametros en borrador el sistema no calcula nada (RN-PT-01).",
   "8": "No avanza porque RN-PT-01 es una regla que bloquea, no una alerta: hasta que la socia apruebe el AG 2026 no hay sujecion ni programacion posibles."
  },
  "q": "Mostrar que no se puede crear un encargo de un a\u00f1o gravable cuyos parametros siguen en borrador, aunque el cliente y los vinculados ya esten listos.",
  "r": "RN-PT-01: no se activa ni se calcula un encargo si UVT, topes, plazos, festivos, lista JNC y tarifas del a\u00f1o gravable no estan aprobados por el socio.",
  "s": "El asistente deja capturar cliente y vinculados, pero al llegar al paso de cifras detiene el avance con el aviso RN-PT-01, porque convertir a UVT o comparar con topes en borrador daria una sujecion no confiable."
 },
 "A03": {
  "p": {
   "1": "Se abre Parametros del a\u00f1o porque alli viven UVT, topes, plazos, festivos, JNC y tarifas que RN-PT-01 exige aprobados antes de cualquier encargo.",
   "2": "El cambio queda guardado con su anotacion porque RN-PT-02 pide fuente y fecha de consulta por parametro; editar es tarea de metodologia.",
   "3": "Se bloquea porque la aprobacion esta reservada al socio (T-SOC): la firma separa quien prepara de quien aprueba para que un error no pase sin revision independiente.",
   "4": "El cambio de usuario se registra en pantalla porque la bitacora debe decir quien aprobo; el sistema evalua los permisos con el usuario actual.",
   "5": "La aprobacion pasa porque el usuario es T-SOC y cada bloque tiene fecha de consulta (RN-PT-02); desde ahi RN-PT-01 deja crear encargos del AG 2026."
  },
  "q": "Preparar la UVT del AG 2026 desde metodologia y comprobar que la aprobacion de los parametros la da unicamente el socio de la firma.",
  "r": "RN-PT-01 y RN-PT-02 (parametros aprobados, cada uno con fuente y fecha de consulta) y la segregacion de funciones de la firma: quien prepara no aprueba.",
  "s": "Permite a metodologia editar y anotar cada parametro, pero el boton Aprobar verifica el rol y rechaza a T-MET con el motivo; al entrar la socia aprueba y el a\u00f1o pasa a Aprobado, habilitando el calculo de obligaciones."
 },
 "A04": {
  "p": {
   "1": "En modo firma la grilla muestra todos los clientes porque la firma administra varios encargos y necesita la vista de cartera completa.",
   "2": "Al elegir autogestion el sistema cambia el alcance porque la empresa es su propio tenant: solo sus entidades, sin cartera de terceros.",
   "3": "Las entidades del grupo aparecen porque la autogestion cubre matriz y subsidiarias propias; cada una tiene su sujecion y su encargo.",
   "4": "Al volver, la grilla muestra 5 encargos porque incluye el a\u00f1o anterior y la correccion de la propia empresa mas dos entidades del grupo; nada de otros clientes."
  },
  "q": "Ver como la misma herramienta sirve a una empresa que gestiona sus propios precios de transferencia, mostrando solo las entidades de su grupo.",
  "r": "Regla de la maqueta (modo Mi empresa, caso CU-13) y el aislamiento por tenant de ECOREX: cada organizacion ve unicamente sus propios datos.",
  "s": "Al cambiar el tipo de empresa a autogestion el sistema filtra la grilla a los encargos de la propia entidad, su a\u00f1o anterior, su correccion y las entidades del grupo, y oculta la cartera de clientes porque ya no hay firma intermediaria."
 },
 "A05": {
  "p": {
   "1": "El menu lista filtros guardados porque la socia repite la misma consulta cada semana; guardarla evita rearmar las condiciones cada vez.",
   "2": "Quedan dos encargos porque el filtro usa condicion O: basta que el semaforo sea rojo o amarillo (RN-PT-92) para que la fila permanezca.",
   "3": "Se abre Agrupar porque la etapa del encargo es la segunda lectura natural de la cartera despues del color del semaforo.",
   "4": "Agregar agrupacion crea un nivel porque el motor de tabla permite varios niveles anidados; el primero sera la etapa.",
   "5": "Las filas se reunen por etapa porque asi la socia ve en que fase del proceso se concentran los encargos en riesgo.",
   "6": "El clic derecho abre el menu de la fila porque marcar con color es una accion de la grilla, no un cambio del encargo.",
   "7": "La fila queda roja porque la marca es una preferencia visual del usuario; no cambia el semaforo calculado por los hallazgos (RN-PT-92).",
   "8": "El grupo muestra conteo y subtotales porque la agrupacion resume cada etapa; la fila marcada conserva su color al reagrupar."
  },
  "q": "Encontrar rapido los encargos en riesgo de la cartera: filtrar por color, agrupar por etapa, marcar una fila y leer los subtotales del grupo.",
  "r": "Practica de la firma para el seguimiento de cartera (CU-14) y el motor de tabla de ECOREX con filtros guardados, agrupacion con subtotales y marcas por usuario.",
  "s": "Aplica el filtro guardado como condicion O (rojo o amarillo), agrupa las filas restantes por etapa con conteo y subtotales, y guarda la marca de color de la fila como preferencia del usuario sin alterar el semaforo del encargo."
 },
 "A06": {
  "p": {
   "1": "La ficha abre en Borrador porque el gerente crea y el socio activa; mientras tanto no corren flujos ni se avisa al cliente.",
   "2": "El arbol es provisional porque RN-PT-04 ancla la version de la biblioteca solo al activar; si metodologia publica otra version antes, el encargo tomara la nueva.",
   "3": "Los insumos se listan por seccion porque RN-PT-85 impide redactar un nodo sin su formulario fuente aceptado; el gerente sabe desde el inicio que pedir al cliente."
  },
  "q": "Comprobar que el encargo recien creado queda en Borrador, sin flujos ni tarjetas, pero ya con el arbol del documento y los insumos que pedira.",
  "r": "RN-PT-04 (la biblioteca se ancla al activar, por eso el arbol es provisional) y RN-PT-85 (cada seccion depende de su insumo). Regla de la maqueta: Borrador no dispara flujos.",
  "s": "Al crear el encargo el sistema copia como provisional el arbol de la biblioteca vigente, marca las secciones Pendientes, lista los formularios que cada seccion necesita y no crea tareas porque la activacion es decision del socio."
 },
 "A07": {
  "p": {
   "1": "La socia abre el encargo en Borrador porque la activacion es su revision previa: confirma alcance, equipo y programacion antes de comprometer al cliente.",
   "2": "La vista previa del aviso no trae cifras ni vinculados porque RN-PT-96 prohibe esos datos en correos; el cliente los vera solo dentro del portal autenticado.",
   "3": "La confirmacion ancla la v3 porque RN-PT-04 fija la biblioteca al activar; crea 3 tarjetas porque esos flujos ya tenian cumplida su fecha de disparo.",
   "4": "Las tarjetas aparecen en el tablero porque cada flujo programado crea su tarea al dispararse; desde alli el equipo trabaja con las compuertas del flujo."
  },
  "q": "Activar el encargo con la revision de la socia: anclar la biblioteca, avisar al cliente sin datos sensibles y poner las tarjetas en el tablero.",
  "r": "RN-PT-04 (anclaje de la biblioteca al activar), RN-PT-96 (correos sin cifras, nombres de vinculados ni adjuntos) y activacion reservada al socio (practica de la firma).",
  "s": "Al confirmar, el sistema fija la version v3 de la biblioteca, envia la invitacion al administrador del cliente solo con nombre del encargo y vencimiento, y dispara los flujos cuya fecha ya paso creando sus tarjetas en el tablero."
 },
 "A08": {
  "p": {
   "1": "La Biblioteca se abre desde metodologia porque alli se mantienen protocolos, plantillas y el arbol del informe que los encargos copian.",
   "2": "El subt\u00edtulo nuevo se prepara con su insumo, su protocolo y su plantilla porque cada nodo del \u00e1rbol define de d\u00f3nde salen sus datos y c\u00f3mo se redacta.",
   "7": "El relevo al gerente se registra porque el sistema aplica permisos y bitacora por usuario; crear encargos es tarea de T-GER.",
   "8": "El documento de INDUSTRIAS MUESTRA no muestra el 2.9 porque esta anclado a la v3 desde su activacion (RN-PT-04); su cobertura legal ya fue verificada con esa version.",
   "9": "Cerrar la ficha no cambia nada porque la version anclada es un dato del encargo, no de la sesion del usuario.",
   "27": "El encargo nuevo trae el 2.9 porque, aun en Borrador, su arbol provisional toma la version vigente, que ahora es la v4 (RN-PT-04).",
   "10": "El asistente parte de cero porque el nuevo encargo debe pasar por identificacion, vinculados, cifras y operaciones para calcular su propia sujecion.",
   "11": "La razon social identifica a la entidad analizada, que debe coincidir con la obligada y la titular de los estados financieros (RN-PT-34).",
   "12": "El DV se calcula solo porque el sistema aplica el modulo 11 de la DIAN al NIT escrito (RN-PT-30).",
   "13": "Se bloquea porque el DV digitado no cumple el modulo 11 (RN-PT-30); un NIT mal identificado invalidaria la declaracion y el vencimiento.",
   "14": "El asistente avanza porque el DV ya es correcto; RN-PT-30 bloquea y solo se levanta con el dato valido.",
   "15": "Se agrega el vinculado porque la sujecion depende de operar con vinculados del exterior, zona franca o JNC (RN-PT-10).",
   "16": "El nombre identifica al vinculado en la matriz y en las casillas 54 a 63 del formato 1125; sin el no hay registro.",
   "17": "El Tax ID es obligatorio para vinculados del exterior (RN-PT-31); sin el la matriz no se podra enviar mas adelante.",
   "18": "Se piden cifras porque la via por tama\u00f1o compara patrimonio e ingresos con los topes del art. 260-9 (RN-PT-10).",
   "19": "Los 6.000 millones superan las 100.000 UVT de patrimonio, primer tope de la via por tama\u00f1o (RN-PT-10); la DI queda activada.",
   "20": "Los ingresos se convierten con la UVT del a\u00f1o gravable declarado, no con la vigente hoy (RN-PT-03); el tope es 61.000 UVT.",
   "21": "El informe local se decide por tipo de operacion y monto acumulado (RN-PT-11), por eso el asistente pide las operaciones.",
   "22": "La fila nueva lleva tipo y vinculado porque el tope del informe local suma todos los vinculados por tipo (RN-PT-11).",
   "23": "Los 2.500 millones superan 45.000 UVT: ese tipo de operacion queda marcado para el informe local (RN-PT-11).",
   "24": "Cada obligacion muestra la regla y la cifra que la activo porque RN-PT-16 exige trazabilidad de la sujecion.",
   "25": "La programacion propone dias antes y responsables por obligacion frente al vencimiento por ultimo digito del NIT (RN-PT-20, RN-PT-24).",
   "26": "Nace en Borrador y pide la activacion del socio porque activar ancla la biblioteca y dispara los flujos (RN-PT-04).",
   "3": "La v4 queda en aprobaci\u00f3n y no rige todav\u00eda porque el requerimiento separa las dos manos (RF-MET-08): metodolog\u00eda prepara la versi\u00f3n y el socio la aprueba. Mientras tanto sigue vigente la v3.",
   "4": "Entra la socia porque aprobar una versi\u00f3n de la biblioteca es decisi\u00f3n suya: de ella sale la estructura de todos los informes nuevos de la firma.",
   "5": "La versi\u00f3n pendiente aparece arriba, con lo que cambia y qui\u00e9n la prepar\u00f3, para que la socia apruebe con el cambio a la vista y no a ciegas.",
   "6": "Al aprobar se publica la v4 y el historial guarda qui\u00e9n la prepar\u00f3 y qui\u00e9n la aprob\u00f3. Los encargos activos siguen anclados a la v3 porque RN-PT-04 protege los informes en curso de cambios de estructura a mitad de camino."
  },
  "q": "Publicar una nueva versi\u00f3n de la biblioteca, preparada por metodolog\u00eda y aprobada por la socia, y verificar que los encargos activos no cambian mientras el encargo nuevo s\u00ed recibe el subt\u00edtulo 2.9.",
  "r": "RF-MET-08 (nota 10, P-02): metodolog\u00eda prepara la versi\u00f3n de la biblioteca y el socio la aprueba. RN-PT-04: el encargo queda anclado a la versi\u00f3n vigente al activarse; las versiones nuevas solo aplican a los encargos posteriores.",
  "s": "Metodolog\u00eda prepara el subt\u00edtulo y lo env\u00eda a aprobaci\u00f3n; el sistema no deja que rija hasta que la socia lo aprueba. Publicada la v4, conserva la v3 en los encargos anclados para no alterar documentos en curso y entrega el \u00e1rbol v4 al encargo que el gerente crea despu\u00e9s, con el 2.9 incluido."
 },
 "A09": {
  "p": {
   "1": "El AG 2026 figura en Borrador porque sus parametros aun no tienen aprobacion del socio; los encargos de ese a\u00f1o estan bloqueados (RN-PT-01).",
   "10": "La socia ve los cambios del borrador porque debe aprobar con conocimiento de causa; cada cambio lleva su fuente y fecha de consulta (RN-PT-02).",
   "11": "La aprobacion aplica los 3 cambios y corre el vencimiento del digito 1 al 10/09/2027 porque el 01/09 dejo de contar como dia habil (RN-PT-20, RN-PT-22).",
   "2": "Se rechaza porque las obligaciones del AG 2026 vencen en septiembre y diciembre de 2027 (RN-PT-20, RN-PT-21); un festivo de 2026 no afecta esos dias habiles.",
   "3": "Se rechaza porque un sabado ya no es dia habil (RN-PT-22); agregarlo como festivo no cambiaria ningun vencimiento y solo ensuciaria el catalogo.",
   "4": "El miercoles se acepta en borrador porque si altera el conteo de dias habiles de septiembre de 2027; el efecto se aplica solo cuando la socia apruebe (RN-PT-01).",
   "5": "La jurisdiccion entra a la lista del AG 2026 porque la lista JNC es un parametro por a\u00f1o gravable (RN-PT-18); el AG 2025 ya aprobado no cambia.",
   "6": "Se rechaza la repeticion porque una lista con duplicados daria marcas JNC inconsistentes en los vinculados; el sistema compara por nombre normalizado.",
   "7": "La tarifa B1 por mes se guarda en borrador porque es la sancion por extemporaneidad de la DI del art. 260-11; cambiarla sin aprobacion alteraria la exposicion calculada.",
   "8": "El sistema pide la fuente porque la tarifa nueva ya no es la del art. 260-11: sin la norma que la respalda, la socia aprobar\u00eda una cifra sin origen.",
   "9": "Se bloquea porque la aprobacion de parametros es exclusiva del socio: quien prepara no aprueba (segregacion de la firma detras de RN-PT-01)."
  },
  "q": "Dejar listos los parametros del AG 2026 (festivos, lista JNC y tarifas de sancion) con validaciones que impidan errores y aprobacion solo del socio.",
  "r": "RN-PT-01 y RN-PT-02 (parametros aprobados con fuente), RN-PT-22 (dia habil sin festivos), RN-PT-18 (lista JNC por a\u00f1o gravable) y la tarifa B1 del art. 260-11 por mes de retardo.",
  "s": "Valida cada cambio: festivo del a\u00f1o en que vencen las obligaciones y en dia habil, JNC sin repetir, tarifa en borrador y con la fuente del cambio; solo la socia aprueba y con ello se recalculan los vencimientos del AG 2026 sin tocar el AG 2025."
 },
 "B01": {
  "p": {
   "1": "Se abre AGRO FICTICIO porque es una compa\u00f1\u00eda peque\u00f1a: su patrimonio e ingresos no superan los topes y hoy no tiene ninguna obligaci\u00f3n.",
   "2": "El Resumen muestra sin obligaciones porque RN-PT-10 v\u00eda 1 no se cumple y, con el vinculado en un pa\u00eds cooperante, la v\u00eda 2 tampoco.",
   "3": "Se va a Vinculados porque el pa\u00eds del vinculado es el dato que puede activar la v\u00eda 2 de la sujeci\u00f3n.",
   "4": "El sistema marca JNC porque Bahamas est\u00e1 en la lista del par\u00e1metro del a\u00f1o (RN-PT-18) y el art. 260-7 somete esas operaciones al r\u00e9gimen.",
   "5": "La DI pasa a obligatoria porque RN-PT-10 recoge el art. 260-7: cualquier operaci\u00f3n con JNC obliga a declarar; la tarjeta cita la regla y el monto que la activ\u00f3 (RN-PT-16)."
  },
  "q": "Entender por qu\u00e9 una empresa que no alcanza los topes de patrimonio ni de ingresos queda obligada a declarar al operar con una jurisdicci\u00f3n no cooperante.",
  "r": "RN-PT-10 y RN-PT-18 de la nota 13, con los arts. 260-7 y 260-9 del ET: cualquier operaci\u00f3n con JNC o RTP obliga a la declaraci\u00f3n informativa sin importar los topes.",
  "s": "El sistema coteja el pa\u00eds del vinculado con la lista JNC del a\u00f1o. Al encontrar Bahamas marca las operaciones como JNC y recalcula la sujeci\u00f3n por la v\u00eda 2: la DI pasa a obligatoria aunque patrimonio e ingresos sigan bajo los topes."
 },
 "B02": {
  "p": {
   "1": "Se abre el Resumen porque all\u00ed la sujeci\u00f3n por tipo muestra que el tipo 42 hoy solo se declara: 36.145 UVT de principal no superan 45.000.",
   "2": "Se va a la matriz porque el principal del pr\u00e9stamo es un dato de la operaci\u00f3n (casillas montoprin y saldoprin del 1125) y all\u00ed se edita.",
   "3": "El principal se cambia y no los intereses porque RN-PT-12 mide el tope con el principal; los 95 millones de intereses siguen siendo el monto declarado.",
   "4": "El tipo 42 pasa a documentarse porque 2.500 millones equivalen a 50.202 UVT, por encima de 45.000; la tarjeta cita RN-PT-11 y 12 con la cifra (RN-PT-16)."
  },
  "q": "Ver que el tope del informe local para un pr\u00e9stamo se mide con el monto del principal y no con los intereses pagados.",
  "r": "RN-PT-12 de la nota 13, con el DUR 1.2.2.1.2 par\u00e1grafo 1: en los tipos 13 y 42 el tope se mide con el principal; los intereses son el monto de la operaci\u00f3n.",
  "s": "El sistema guarda por separado el principal y los intereses del pr\u00e9stamo. Para la sujeci\u00f3n convierte el principal a UVT y lo compara con 45.000; al subirlo a 2.500 millones (50.202 UVT) el tipo 42 pasa de solo declararse a documentarse en el informe local."
 },
 "B03": {
  "p": {
   "1": "Se abre septiembre de 2026 porque los plazos de DI, IL e IM del AG 2025 caen en septiembre del a\u00f1o siguiente, seg\u00fan el Decreto 2229 de 2023.",
   "2": "La tabla por d\u00edgito muestra 1 en el 7.\u00ba h\u00e1bil y 0 en el 16.\u00ba porque RN-PT-20 aplica la f\u00f3rmula del decreto; NIT en 4 cae el 14 y en 1 el 9 de septiembre.",
   "3": "Octubre aparece sin vencimientos porque ninguna obligaci\u00f3n de precios de transferencia vence ese mes; el calendario sigue mostrando festivos y avisos.",
   "4": "Noviembre tampoco trae vencimientos porque el siguiente hito legal es el informe pa\u00eds por pa\u00eds de quien lo presenta, en diciembre.",
   "5": "Diciembre muestra el 15 el pa\u00eds por pa\u00eds de FARMA DEMOSTRATIVA, que presenta el informe: RN-PT-21 fija el d\u00e9cimo d\u00eda h\u00e1bil de diciembre. Las entidades que solo notifican ya lo hicieron en septiembre, dentro de su declaraci\u00f3n."
  },
  "q": "Comprobar c\u00f3mo el calendario calcula el vencimiento de cada encargo seg\u00fan el \u00faltimo d\u00edgito del NIT y la fecha del informe pa\u00eds por pa\u00eds.",
  "r": "RN-PT-20 (n-\u00e9simo d\u00eda h\u00e1bil de septiembre seg\u00fan el d\u00edgito, Decreto 2229 de 2023), RN-PT-21 (quien presenta el informe pa\u00eds por pa\u00eds: d\u00e9cimo d\u00eda h\u00e1bil de diciembre; quien solo notifica lo hace con la declaraci\u00f3n, en septiembre) y RN-PT-22 (d\u00eda h\u00e1bil sin festivos) de la nota 13.",
  "s": "El sistema toma el \u00faltimo d\u00edgito del NIT sin DV, calcula n = 7 + ((d\u00edgito + 9) mod 10) y cuenta ese n\u00famero de d\u00edas h\u00e1biles de septiembre descontando festivos del par\u00e1metro. Para quien presenta el informe pa\u00eds por pa\u00eds cuenta el d\u00e9cimo d\u00eda h\u00e1bil de diciembre; la notificaci\u00f3n de los dem\u00e1s vence con su declaraci\u00f3n."
 },
 "B04": {
  "p": {
   "1": "Se abre FARMA DEMOSTRATIVA porque es matriz colombiana de un grupo con ingresos consolidados de 4,4 billones, el \u00fanico perfil que debe presentar el CbC.",
   "2": "La tarjeta dice Presenta y cita su fuente porque los ingresos consolidados superan 81.000.000 UVT (art. 260-5); RN-PT-16 exige mostrar la regla y la cifra comparada."
  },
  "q": "Ver c\u00f3mo el sistema distingue entre notificar el informe pa\u00eds por pa\u00eds y tener que presentarlo, en el caso de una matriz colombiana de gran tama\u00f1o.",
  "r": "RN-PT-15 (notificaci\u00f3n CbC para todo integrante de grupo) y el art. 260-5 del ET con el DUR 1.2.2.2.3.3: la matriz residente con ingresos consolidados de 81.000.000 UVT o m\u00e1s presenta el CbC.",
  "s": "El sistema identifica que la entidad es matriz residente en Colombia, convierte los ingresos consolidados del grupo a UVT y los compara con 81.000.000. Al superarlos pone la tarjeta CbC en modo Presenta con fuente y cifra, y mantiene el IM obligatorio."
 },
 "C01": {
  "p": {
   "1": "El portal abre con \"Le faltan N formularios\" porque el cliente debe saber de entrada qu\u00e9 se espera de \u00e9l; N cuenta solo los formularios que aplican al encargo, nunca los marcados No aplica.",
   "2": "Se abre el F1 porque es el formulario que el cliente llena siempre: el an\u00e1lisis funcional (secciones 2.1 a 2.12) es la base del informe local y nunca queda No aplica.",
   "3": "El DV 9 se marca en rojo de inmediato porque RN-PT-30 exige que el d\u00edgito de verificaci\u00f3n cumpla el algoritmo m\u00f3dulo 11 de la DIAN; un NIT mal escrito contaminar\u00eda la declaraci\u00f3n y el informe.",
   "4": "Al corregir el DV desaparece la marca porque la validaci\u00f3n corre campo por campo mientras se escribe; el cliente no tiene que esperar al env\u00edo para enterarse del error.",
   "5": "El certificado recibe RI-01, versi\u00f3n 1 y huella SHA-256 porque RN-PT-42 exige que todo insumo quede identificado y versionado, nunca sobrescrito; antes pasa por el antimalware (RN-PT-43).",
   "6": "El relleno de ejemplo es un atajo de la maqueta para no digitar las secciones 2.2 a 2.12; en el sistema real el cliente las llena con autoguardado cada 30 segundos.",
   "7": "Al pulsar Enviar el sistema todav\u00eda no env\u00eda: abre la declaraci\u00f3n de veracidad porque el requerimiento exige que quien env\u00eda responda por la informaci\u00f3n (Ley 527).",
   "8": "El F1 pasa a Enviado y la firma recibe el aviso porque la declaraci\u00f3n marcada registra qui\u00e9n declar\u00f3 y cu\u00e1ndo; el correo solo lleva aviso y enlace, sin cifras (RN-PT-96)."
  },
  "q": "Que Mario, administrador del cliente, entregue a la firma el an\u00e1lisis funcional (F1) completo, con su certificado de existencia, sin errores de identificaci\u00f3n y con declaraci\u00f3n de veracidad.",
  "r": "RN-PT-30 (DV v\u00e1lido con el m\u00f3dulo 11 de la DIAN), RN-PT-42 (RI-nn y SHA-256 para cada archivo), RN-PT-43 (antimalware) y la declaraci\u00f3n de veracidad del requerimiento (RF-FRM, Ley 527 de 1999).",
  "s": "El portal valida cada campo al escribirlo (el DV con el algoritmo de la DIAN), registra cada archivo como insumo con c\u00f3digo RI-nn y huella, y solo pasa el F1 a Enviado cuando el cliente marca la declaraci\u00f3n de veracidad; entonces avisa a la firma."
 },
 "C02": {
  "p": {
   "1": "La pesta\u00f1a Formularios de EMPRESA DEMO muestra el estado de cada formulario porque revisar los insumos es tarea del gerente (T-GER) antes de que la socia apruebe C-ARR.",
   "2": "La MAT se abre en modo revisi\u00f3n porque est\u00e1 Enviada: en ese estado la firma puede aceptarla, observarla o devolverla, y el cliente ya no puede editarla.",
   "3": "Devolver exige una observaci\u00f3n porque el requerimiento manda que toda devoluci\u00f3n lleve su motivo; el cliente debe saber qu\u00e9 corregir, no solo que fue rechazada.",
   "4": "La MAT pasa a Devuelta y sale el correo simulado porque la devoluci\u00f3n es un evento de notificaci\u00f3n (RF-NOT); el correo lleva solo aviso y enlace, sin cifras ni vinculados (RN-PT-96).",
   "5": "Al entrar Mario ve la MAT devuelta con la observaci\u00f3n porque el estado y el hilo viven en la misma instancia que comparten firma y cliente; \u00e9l solo ve lo suyo (RN-PT-95)."
  },
  "q": "Que el gerente del encargo rechace una matriz de operaciones con problemas y que el cliente entienda, desde su portal, qu\u00e9 debe corregir.",
  "r": "RF-VAL-01 a 05 del requerimiento: observaciones con hilo y estado Devuelto en el ciclo de la instancia (Anexo B del ERS); RN-PT-96 para el correo de aviso sin informaci\u00f3n confidencial.",
  "s": "El sistema cambia la MAT de Enviada a Devuelta, guarda la observaci\u00f3n con qui\u00e9n y cu\u00e1ndo, avisa al cliente con un correo sin cifras ni vinculados y muestra la observaci\u00f3n en el portal del cliente para que reenv\u00ede la matriz corregida."
 },
 "C03": {
  "p": {
   "1": "El F4 se abre editable porque est\u00e1 Devuelto: en ese estado el cliente puede corregir y reenviar, y la firma ya le indic\u00f3 qu\u00e9 revisar.",
   "2": "Los bloques 2 a 10 se ven porque el bloque 1 dice que s\u00ed hay pr\u00e9stamos con vinculados; si fuera No, el F4 se enviar\u00eda corto con solo el bloque 1.",
   "3": "Al escribir 6800 el campo se pone en rojo porque RN-PT-51 considera irrazonable una tasa mayor al 100 %; el patr\u00f3n t\u00edpico es haber escrito 6,8 % sin la coma o en puntos b\u00e1sicos.",
   "4": "Se bloquea el env\u00edo con \"1 campo con error\" porque el formulario no puede salir con un dato que el sistema sabe inconsistente; corregirlo aqu\u00ed es m\u00e1s barato que una devoluci\u00f3n.",
   "5": "Con 6,8 el campo vuelve a verde y el env\u00edo avanza porque la tasa ya est\u00e1 dentro del rango razonable de la regla.",
   "6": "El F4 queda Enviado y la firma recibe el aviso porque la declaraci\u00f3n de veracidad marcada es la condici\u00f3n del env\u00edo; queda registrado qui\u00e9n declar\u00f3 y cu\u00e1ndo."
  },
  "q": "Que el cliente corrija el F4 devuelto sin dejar pasar una tasa de inter\u00e9s mal escrita, que distorsionar\u00eda el an\u00e1lisis del pr\u00e9stamo con el vinculado.",
  "r": "RN-PT-51: una tasa de inter\u00e9s fuera del rango razonable (mayor a 100 o menor a 0,001 por ciento) se trata como posible error de escala x1.000; la maqueta la hace bloqueante en el portal.",
  "s": "El sistema compara la tasa digitada con el rango razonable y marca el campo en rojo si lo excede; mientras haya un campo con error no deja enviar el formulario. Corregida la tasa, el env\u00edo sigue su curso normal con la declaraci\u00f3n de veracidad."
 },
 "C04": {
  "p": {
   "1": "La pesta\u00f1a muestra que faltan F1 y MAT porque los dem\u00e1s (F2 a F6) ya est\u00e1n Aceptados; la compuerta cuenta solo los formularios que aplican al encargo.",
   "2": "El F1 se abre en revisi\u00f3n porque est\u00e1 Enviado; el gerente puede aceptarlo, observar un campo o devolverlo.",
   "3": "El F1 queda Aceptado porque est\u00e1 diligenciado y sin observaciones abiertas; un formulario vac\u00edo no podr\u00eda aceptarse (RN-PT-40).",
   "4": "La MAT se abre en revisi\u00f3n por la misma raz\u00f3n: es el \u00faltimo insumo del cliente pendiente de la firma.",
   "5": "Al aceptar la MAT el encargo llega a C-ARR porque ya no hay formularios aplicables sin aceptar; el sistema cambia la etapa a Validaci\u00f3n y deja la compuerta pendiente a la socia.",
   "6": "El cambio a Sof\u00eda ilustra la segregaci\u00f3n de funciones: el gerente revisa los insumos, pero la compuerta de arranque solo la aprueba un socio (T-SOC).",
   "7": "La ficha del encargo muestra la compuerta C-ARR pendiente con su lista de chequeo porque la socia debe ver qu\u00e9 condiciones se cumplen antes de aprobar.",
   "8": "C-ARR aprobada lleva el encargo a An\u00e1lisis porque la compuerta es el gateway que habilita la redacci\u00f3n y la IA; queda en la bit\u00e1cora qui\u00e9n aprob\u00f3 y cu\u00e1ndo."
  },
  "q": "Que el gerente cierre la revisi\u00f3n de los dos formularios pendientes y la socia autorice el arranque del an\u00e1lisis con todos los insumos aceptados.",
  "r": "Compuerta C-ARR de la nota 09: la aprueba el socio cuando los formularios obligatorios est\u00e1n Aceptados o No aplica justificado, los anexos cargados o con brecha declarada, y ninguno vac\u00edo (RN-PT-40).",
  "s": "El sistema cuenta los formularios que aplican; al aceptar el \u00faltimo mueve el encargo a Validaci\u00f3n y deja la compuerta C-ARR pendiente de la socia. Solo T-SOC puede aprobarla; al hacerlo el encargo pasa a An\u00e1lisis y se habilitan la redacci\u00f3n y la IA."
 },
 "C05": {
  "p": {
   "1": "En Formularios ya no hay bot\u00f3n para invitar porque quien decide a qui\u00e9n se le abre la informaci\u00f3n del cliente es el cliente; la nota de Accesos lo dice.",
   "2": "La firma ve al asesor externo con sus secciones y su fecha porque debe saber qui\u00e9n m\u00e1s tiene acceso al encargo, aunque no lo haya invitado.",
   "3": "El reloj pasa el 31/07 para probar que el vencimiento se cumple: una fecha que nadie eval\u00faa ser\u00eda solo un texto.",
   "5": "El acceso figura vencido porque RN-PT-98 obliga a que el acceso de un externo tenga fin; el sistema lo cierra en la fecha, no cuando alguien lo recuerde."
  },
  "q": "Que la firma sepa qui\u00e9n entra a los datos del cliente sin ser ella quien abre esa puerta, y que el acceso de un tercero se cierre solo.",
  "r": "Roles del requerimiento: el administrador del cliente (C-ADM) invita a los usuarios de su organizaci\u00f3n y a los externos; la firma no invita terceros a datos del cliente (reserva profesional, Ley 43 de 1990 art. 63). RN-PT-98: el invitado externo tiene fecha de vencimiento obligatoria.",
  "s": "El sistema deja la invitaci\u00f3n en manos del administrador del cliente, la muestra a la firma en los accesos del encargo con su fecha de vencimiento y, llegada esa fecha, marca el acceso como vencido sin que nadie tenga que acordarse de retirarlo."
 },
 "C06": {
  "p": {
   "1": "La MAT se abre editable porque est\u00e1 Devuelta; el campo Contratos sigue sin archivo y por eso el formulario no podr\u00eda enviarse completo.",
   "2": "Aparece Declarar brecha porque el requerimiento prev\u00e9 que un anexo puede no existir; obligar a adjuntar algo llevar\u00eda a documentos inventados o a bloqueos sin salida.",
   "3": "La brecha queda propuesta con su motivo porque el cliente dice que el documento no existe, pero es la firma la que decide si puede trabajar con esa limitaci\u00f3n.",
   "4": "El env\u00edo ya es posible porque el campo qued\u00f3 respondido; sin contrato escrito, el an\u00e1lisis se apoyar\u00e1 en la conducta efectiva de las partes (RN-PT-52).",
   "5": "La MAT queda Enviada con la declaraci\u00f3n de veracidad porque el cliente responde tambi\u00e9n por la brecha que declar\u00f3; la firma recibe el aviso."
  },
  "q": "Que el cliente pueda reenviar la MAT aunque no exista un contrato escrito con el vinculado, dejando constancia del motivo en lugar de un vac\u00edo o un adjunto inventado.",
  "r": "Estado \"Brecha declarada\" de la solicitud de anexo (RF-ANX del requerimiento) y validaci\u00f3n P-08 de la nota 10: la firma decide si el anexo queda Aceptado, Devuelto o con brecha; RN-PT-52, porque la conducta efectiva prevalece sobre el contrato.",
  "s": "El sistema ofrece la brecha solo en los adjuntos que pueden no existir (contratos, organigrama, pol\u00edticas, licencias). Guarda el motivo, la deja propuesta y permite enviar; la firma la admite o no al revisar, y si la admite queda a la vista de la socia antes de aprobar C-ARR."
 },
 "C07": {
  "p": {
   "1": "Formularios de EMPRESA DEMO es donde el gerente revisa lo enviado porque la validaci\u00f3n de insumos corresponde a T-GER.",
   "10": "Enviar abre la declaraci\u00f3n de veracidad porque cada env\u00edo es una versi\u00f3n nueva que el cliente firma.",
   "11": "La MAT vuelve a Enviada y la firma recibe el aviso porque el ciclo de revisi\u00f3n empieza de nuevo con la respuesta incluida.",
   "12": "Entra Andr\u00e9s porque cerrar la observaci\u00f3n y aceptar son decisiones de la firma.",
   "13": "La pesta\u00f1a Formularios muestra la MAT reenviada porque el estado Enviada la devuelve a la lista de pendientes del gerente.",
   "14": "La MAT reenviada se abre con la observaci\u00f3n Respondida visible porque el gerente debe leer la respuesta antes de cerrar o insistir.",
   "15": "Se bloquea la aceptaci\u00f3n con \"1 observaci\u00f3n sin cerrar\" porque aceptar con hilos abiertos dejar\u00eda dudas sin resolver que luego llegar\u00edan al informe.",
   "16": "La observaci\u00f3n pasa a Cerrada porque el gerente da por satisfecha la respuesta; solo la firma cierra, y queda registrado qui\u00e9n y cu\u00e1ndo.",
   "17": "La MAT queda Aceptada porque ya no hay observaciones abiertas ni campos vac\u00edos; desde ahora cuenta para la compuerta C-ARR.",
   "2": "La MAT se abre en revisi\u00f3n porque est\u00e1 Enviada y el gerente puede observar campos concretos antes de decidir si la acepta o la devuelve.",
   "3": "Observar en el campo Contratos abre un hilo propio porque la observaci\u00f3n por campo es m\u00e1s precisa que una devoluci\u00f3n general: el cliente sabe exactamente qu\u00e9 corregir.",
   "4": "La observaci\u00f3n queda Abierta en el campo porque as\u00ed empieza su ciclo; seguir\u00e1 visible hasta que la firma la cierre.",
   "5": "Al devolver, la observaci\u00f3n viaja con el formulario porque est\u00e1 atada a la instancia; el correo simulado avisa sin cifras ni adjuntos (RN-PT-96).",
   "6": "Entra Mario porque responder corresponde al cliente; la observaci\u00f3n solo la cierra la firma, pero solo el cliente la responde.",
   "7": "La MAT devuelta muestra el campo observado resaltado porque el cliente debe ir directo a lo que la firma pidi\u00f3.",
   "8": "Responder abre el hilo de la observaci\u00f3n porque la respuesta debe quedar junto a la pregunta, no en un correo aparte.",
   "9": "La observaci\u00f3n pasa a Respondida y el sistema pide reenviar porque la respuesta sola no cambia el estado del formulario: la firma necesita una nueva versi\u00f3n enviada."
  },
  "q": "Que la firma pida una correcci\u00f3n puntual en un campo de la MAT y que la matriz solo quede aceptada cuando esa observaci\u00f3n est\u00e9 resuelta y cerrada.",
  "r": "RF-VAL-01 del requerimiento: observaciones a nivel de campo con hilo y estados Abierta, Respondida y Cerrada; regla de la maqueta: no se acepta un formulario con observaciones sin cerrar.",
  "s": "El sistema ancla la observaci\u00f3n al campo, la hace viajar con la devoluci\u00f3n, exige respuesta y reenv\u00edo del cliente, y bloquea la aceptaci\u00f3n mientras la observaci\u00f3n no est\u00e9 Cerrada por la firma. Cada cambio de estado queda en la bit\u00e1cora."
 },
 "C08": {
  "p": {
   "1": "La MAT se abre con la opci\u00f3n de plantilla porque la matriz tiene demasiadas filas para digitarla en l\u00ednea; el Excel es el modo previsto para ella.",
   "2": "La plantilla sale con 10 hojas y la prioritaria marcada porque la hoja Reporte Operaciones es la fuente \u00fanica de las operaciones (prelaci\u00f3n de fuentes del requerimiento).",
   "3": "Antes de guardar aparece el resumen porque el requerimiento exige que el cliente confirme lo que el sistema ley\u00f3: vinculados, operaciones, totales y alertas; evita cargar un archivo equivocado.",
   "4": "Al confirmar, el archivo recibe RI-01 v1 y huella, y las 10 hojas quedan le\u00eddas, porque cada insumo se identifica y versiona (RN-PT-42) y la marca por hoja prueba que nada qued\u00f3 sin procesar."
  },
  "q": "Que el cliente diligencie la matriz de operaciones fuera de l\u00ednea en Excel y la cargue sabiendo exactamente qu\u00e9 ley\u00f3 el sistema antes de guardarla.",
  "r": "Requerimiento FRM: tres modos de diligenciar, entre ellos la plantilla estructurada xlsx con id oculto que se relee, con resumen antes de confirmar la carga; RN-PT-42 (RI-nn y SHA-256) y RN-PT-47 (V1).",
  "s": "El sistema genera la plantilla con las 10 hojas del encargo y una hoja prioritaria (Reporte Operaciones); al recargarla relee los ids, corre V1, las reglas R1125 y la escala de tasas, muestra vinculados, operaciones, totales y alertas, y solo guarda al confirmar."
 },
 "C09": {
  "p": {
   "1": "La MAT abre la secci\u00f3n de soportes porque los EEFF, los anexos y los contratos son insumos de la matriz (hoja 10 y validaci\u00f3n V2).",
   "2": "El PDF de 60 MB se carga por partes y recibe RI-01 porque el requerimiento admite archivos grandes con carga multiparte; la huella SHA-256 garantiza que es el archivo firmado.",
   "3": "El Excel recibe RI-02 y el chequeo RN-PT-44 encuentra una hoja con el nombre de otra empresa y v\u00ednculos externos; es alerta y no bloqueo porque el cliente puede explicar o reemplazar el archivo.",
   "4": "Al cliente solo le llega el aviso t\u00e9cnico de los v\u00ednculos a otros archivos porque decirle que una hoja parece de otra empresa, aun sin nombrarla, le dejar\u00eda deducir que esa empresa tambi\u00e9n es cliente de la firma: justo lo que la reserva profesional protege.",
   "5": "Entra Andr\u00e9s porque el detalle del hallazgo es informaci\u00f3n de la firma: ella s\u00ed debe saber de qu\u00e9 otro cliente es la hoja para tratar el residuo.",
   "6": "En el expediente la firma ve la alerta completa con el nombre, junto al RI-nn del archivo, porque cualquier hallazgo posterior debe citar esa evidencia (RN-PT-91)."
  },
  "q": "Que el cliente cargue los estados financieros firmados y sus anexos, y que el sistema detecte de una vez si el Excel trae rastros de otra empresa.",
  "r": "RN-PT-42 (RI-nn, SHA-256, versionado), RN-PT-43 (antimalware), RN-PT-44 (Excel con macros, v\u00ednculos externos, hojas ocultas, #REF! o nombres de otro cliente) y archivos hasta 5 GB por partes (RF-ANX).",
  "s": "El sistema sube el archivo grande por partes, lo pasa por antimalware y le asigna RI-nn y huella; al Excel le corre el chequeo RN-PT-44 con el diccionario de residuos. Al cliente le muestra solo los avisos t\u00e9cnicos (macros, v\u00ednculos a otros archivos, hojas ocultas); que el libro trae una hoja de otra empresa, con su nombre, queda en el expediente que ve la firma."
 },
 "C10": {
  "p": {
   "1": "La ficha de EMPRESA DEMO muestra C-ARR pendiente porque todos los formularios est\u00e1n Aceptados salvo el F2, que figura Enviado.",
   "10": "El F2 devuelto se abre editable para que califique probabilidad e impacto de cada riesgo que aplica.",
   "11": "El relleno de ejemplo califica los 40 riesgos; el sistema calcula solo el inherente (probabilidad por impacto) y el residual (inherente por el factor de control).",
   "12": "Enviar abre la declaraci\u00f3n de veracidad porque es una versi\u00f3n nueva del formulario.",
   "13": "El F2 queda Enviado y la firma recibe el aviso porque el cliente declar\u00f3 la veracidad de las calificaciones.",
   "14": "Entra Andr\u00e9s otra vez porque la revisi\u00f3n del F2 reenviado, como la de cualquier formulario del cliente, es tarea del gerente del encargo.",
   "15": "Formularios muestra el F2 Enviado otra vez en la lista de pendientes del gerente.",
   "16": "El F2 abre con las calificaciones y el resumen (familia de mayor residual) porque ahora s\u00ed tiene contenido para revisar.",
   "17": "El F2 queda Aceptado porque ya no est\u00e1 vac\u00edo ni tiene observaciones; con \u00e9l, todos los formularios que aplican est\u00e1n aceptados.",
   "18": "Entra Sof\u00eda porque la compuerta C-ARR solo la aprueba un socio: el gerente acept\u00f3 los formularios, pero el arranque es decisi\u00f3n de T-SOC.",
   "19": "La ficha muestra C-ARR lista porque la lista de chequeo de la compuerta ya no tiene formularios vac\u00edos.",
   "2": "La compuerta se bloquea citando el F2 porque RN-PT-40 impide arrancar con un formulario fuente vac\u00edo: la IA redactar\u00eda los riesgos (nodo 2.5) sin datos.",
   "20": "C-ARR aprobada pasa el encargo a An\u00e1lisis porque se cumpli\u00f3 la condici\u00f3n de la compuerta; la aprobaci\u00f3n queda en la bit\u00e1cora con qui\u00e9n y cu\u00e1ndo.",
   "3": "Entra Andr\u00e9s porque corregir el estado del F2 es tarea del gerente, no de la socia.",
   "4": "La pesta\u00f1a Formularios muestra el F2 Enviado porque el sistema lo recibi\u00f3 aunque llegara sin calificaciones.",
   "5": "El F2 abre con la matriz de 40 riesgos vac\u00eda porque el cliente envi\u00f3 solo el encabezado.",
   "6": "Se bloquea la aceptaci\u00f3n citando RN-PT-40 porque un formulario vac\u00edo aceptado har\u00eda pasar la compuerta con un hueco en el informe.",
   "7": "Devolver es el \u00fanico camino porque el gerente no puede llenar el F2 por el cliente: los datos los declara quien los conoce.",
   "8": "El F2 pasa a Devuelto con el motivo y sale el correo simulado porque el cliente debe saber que tiene que calificar los riesgos.",
   "9": "Entra Mario porque el F2 es un formulario del cliente y solo \u00e9l lo diligencia."
  },
  "q": "Que la socia no apruebe el arranque del an\u00e1lisis mientras un formulario obligatorio est\u00e9 vac\u00edo, y que el flujo lleve al cliente a completarlo.",
  "r": "RN-PT-40: un formulario obligatorio enviado vac\u00edo no puede quedar Aceptado y bloquea C-ARR; criterio de aceptaci\u00f3n 3 del requerimiento (un formulario con solo encabezado bloquea la compuerta).",
  "s": "El sistema revisa la compuerta antes de aprobarla y nombra el formulario que la bloquea; tampoco deja al gerente aceptar un F2 sin calificaciones. Devuelto y calificado por el cliente, el gerente lo acepta y la compuerta queda lista para la socia."
 },
 "CB01": {
  "p": {
   "1": "La pesta\u00f1a Maestro y CbC abre con \"integrante que notifica\" porque por defecto toda entidad de grupo multinacional notifica (RN-PT-15); presentar es la excepci\u00f3n.",
   "2": "Al elegir sustituta designada sigue en Notifica porque el rol no basta: los ingresos consolidados del grupo todav\u00eda no llegan a 81.000.000 UVT.",
   "3": "Con 5 billones de ingresos consolidados pasa a Presenta porque ya supera el umbral y, como sustituta (num. 2), debe presentar el informe en Colombia.",
   "4": "Vence el 10.o d\u00eda h\u00e1bil de diciembre y la sanci\u00f3n es la del art. 651 porque el pa\u00eds por pa\u00eds tiene plazo propio (RN-PT-21) y no est\u00e1 cubierto por el 260-11."
  },
  "q": "Que el gerente defina el papel de EMPRESA DEMO frente al informe pa\u00eds por pa\u00eds y vea si le corresponde presentarlo o solo notificar qui\u00e9n lo presenta.",
  "r": "DUR 1.2.2.2.3.3 (nota 04): presentan la matriz residente (num. 1), la sustituta designada (num. 2) o el caso del num. 3, si el grupo tuvo ingresos consolidados de 81.000.000 UVT o m\u00e1s; RN-PT-15 y RN-PT-21.",
  "s": "El sistema cruza el rol elegido con los ingresos consolidados del a\u00f1o anterior frente al umbral en UVT; concluye Notifica o Presenta y, si presenta, calcula el vencimiento al 10.o d\u00eda h\u00e1bil de diciembre y avisa que la sanci\u00f3n es la del art. 651."
 },
 "CB02": {
  "p": {
   "1": "La tabla est\u00e1 vac\u00eda porque EMPRESA DEMO acaba de pasar a Presenta; el contenido del pa\u00eds por pa\u00eds se arma por jurisdicci\u00f3n desde cero.",
   "2": "Se bloquea el XML por tabla sin jurisdicciones porque un informe pa\u00eds por pa\u00eds sin datos no tiene sentido enviarlo; es error A, bloqueante.",
   "4": "Con Colombia sola quedan tres errores A: falta su lista de entidades, un grupo multinacional no cabe en un solo pa\u00eds y falta la jurisdicci\u00f3n de la matriz \u00faltima (Panam\u00e1). Quien presenta como sustituta informa por todo el grupo, empezando por la matriz que la design\u00f3.",
   "6": "Los ingresos de Colombia son solo una parte de los consolidados: por eso la tabla todav\u00eda no cuadra.",
   "8": "Con Panam\u00e1 queda cubierto el pa\u00eds de la matriz; falta su lista de entidades, porque cada jurisdicci\u00f3n debe listar las suyas con su actividad principal.",
   "10": "La suma de los dos pa\u00edses cuadra con los consolidados del grupo porque el sistema la compara con tolerancia del 1 %; si no cuadrara saldr\u00eda la alerta B.",
   "11": "El XML ilustrativo se genera porque ya no hay errores A; es ilustrativo porque la estructura oficial del XML queda por verificar contra la DIAN."
  },
  "q": "Que el documentador arme la tabla del informe pa\u00eds por pa\u00eds con datos completos y coherentes antes de generar el archivo que se enviar\u00eda a la DIAN.",
  "r": "Contenido del CbC seg\u00fan OCDE Acci\u00f3n 13 y DUR 1.2.2.2.3.x (nota 04): tabla por jurisdicci\u00f3n y lista de entidades. Reglas de la maqueta, por confirmar con la firma: errores A (tabla vac\u00eda, falta Colombia, falta el pa\u00eds de la matriz, un solo pa\u00eds, jurisdicci\u00f3n sin entidades) bloquean el XML; alerta B si no cuadran los ingresos.",
  "s": "El sistema valida la tabla por jurisdicci\u00f3n: sin filas, sin Colombia, sin el pa\u00eds de la matriz, con un solo pa\u00eds o con una jurisdicci\u00f3n sin entidades marca error A y no genera el XML; compara la suma de ingresos con los consolidados del grupo y, sin errores A, produce el XML ilustrativo."
 },
 "CB03": {
  "p": {
   "1": "Maestro y CbC aparece en FARMA DEMOSTRATIVA porque el encargo pertenece a un grupo con IM y CbC en el alcance; sin grupo la pesta\u00f1a no existir\u00eda.",
   "2": "Los cinco bloques est\u00e1n Aprobados porque cada uno tuvo su insumo completo y lo aprob\u00f3 el documentador o el gerente; la IA solo redact\u00f3 borradores.",
   "3": "Las tres jurisdicciones no tienen errores A ni alerta B porque todas listan entidades, incluyen Colombia y sus ingresos cuadran con los consolidados; por eso hay XML.",
   "4": "La notificaci\u00f3n est\u00e1 completa porque, como matriz que presenta, debe informarlo en las casillas 37 a 44 del F120 con entidad, pa\u00eds, NIT y cierre del per\u00edodo."
  },
  "q": "Que la socia confirme que un encargo de matriz colombiana tiene completos el informe maestro y el pa\u00eds por pa\u00eds antes de dar por cumplidas esas obligaciones.",
  "r": "RN-PT-14 (informe maestro si hay IL y grupo multinacional), DUR 1.2.2.2.2.x con los bloques IM-1 a IM-5, DUR 1.2.2.2.3.3 num. 1 (la matriz residente presenta el CbC) y notificaci\u00f3n de la Res. 227 art. 1.6.4.5.",
  "s": "El sistema muestra en una sola pesta\u00f1a el estado de cada bloque del informe maestro, la tabla por jurisdicci\u00f3n con sus validaciones y el XML, y la notificaci\u00f3n de las casillas 37 a 44; la semilla de FARMA DEMOSTRATIVA trae todo aprobado."
 },
 "CB04": {
  "p": {
   "1": "La notificaci\u00f3n aparece incompleta porque INDUSTRIAS MUESTRA no presenta el pa\u00eds por pa\u00eds pero s\u00ed declara DI: debe decir en el F120 qui\u00e9n lo presenta.",
   "2": "Traer del F6 llena entidad y pa\u00eds porque el F6 (grupo / maestro), que ya est\u00e1 aceptado, le pregunt\u00f3 al cliente qu\u00e9 entidad presenta el pa\u00eds por pa\u00eds; no se digita dos veces. Si el F6 no estuviera aceptado no habr\u00eda de d\u00f3nde traerlo.",
   "3": "Escribir el TIN completa la notificaci\u00f3n porque el identificador fiscal de la entidad extranjera es dato obligatorio de las casillas y el F6 no lo trae."
  },
  "q": "Que el documentador complete la notificaci\u00f3n de qui\u00e9n presenta el informe pa\u00eds por pa\u00eds reutilizando lo que el cliente ya declar\u00f3 en el F6.",
  "r": "RN-PT-15 y Res. 227 art. 1.6.4.5 y 1.6.4.6: la entidad obligada a la DI notifica en las casillas 37 a 44 del F120 qui\u00e9n presenta, su pa\u00eds, NIT o TIN y fecha; detalle por verificar.",
  "s": "El sistema detecta que la notificaci\u00f3n est\u00e1 incompleta, ofrece traer del F6 aceptado la entidad que presenta y su pa\u00eds y pide el TIN que el F6 no recoge; con los cuatro datos marca la notificaci\u00f3n completa."
 },
 "CB05": {
  "p": {
   "1": "La pesta\u00f1a indica \"notifica por correo, no en el F120\" porque AGRO no presenta declaraci\u00f3n informativa y por eso no tiene casillas donde notificar.",
   "2": "El correo no se prepara sin los cuatro datos porque un aviso incompleto a la DIAN no cumple la obligaci\u00f3n; el sistema lista exactamente qu\u00e9 falta.",
   "3": "Los datos se escriben a mano porque AGRO no figuraba como grupo y por eso no se le pidi\u00f3 el F6: no hay formulario aceptado de d\u00f3nde traerlos. El sistema no inventa la entidad.",
   "6": "Con entidad, pa\u00eds, TIN y cierre la notificaci\u00f3n queda completa.",
   "7": "El borrador queda listo pero no se env\u00eda porque la maqueta no manda correos; en el sistema real el env\u00edo quedar\u00eda en la bit\u00e1cora con fecha y destinatario."
  },
  "q": "Que una entidad de grupo que no declara DI cumpla igual con notificar qui\u00e9n presenta el pa\u00eds por pa\u00eds, por el canal que la DIAN fij\u00f3 para ese caso.",
  "r": "Res. 227 art. 1.6.4.5 par. 2, modificado por la Res. 5744 de 2024: sin declaraci\u00f3n informativa la notificaci\u00f3n va por correo a preciostransferencia@dian.gov.co; RN-PT-15.",
  "s": "El sistema detecta que AGRO no est\u00e1 obligada a la DI y cambia el canal de la notificaci\u00f3n a correo; no prepara el borrador sin entidad, pa\u00eds, NIT o TIN y fecha de cierre; con los cuatro datos arma el borrador."
 },
 "CE01": {
  "p": {
   "11": "Ahora s\u00ed se redacta porque la decisi\u00f3n humana que faltaba ya est\u00e1 tomada y registrada.",
   "2": "No se redacta porque escribir el informe maestro sin saber si el grupo entreg\u00f3 lo necesario produce un borrador que habr\u00e1 que rehacer.",
   "3": "El documentador no la aprueba porque es quien va a usar los insumos: la suficiencia la juzga la socia, que responde por la emisi\u00f3n.",
   "6": "Pide la raz\u00f3n porque hay insumos pendientes: la socia puede decidir seguir, pero su criterio queda escrito para quien revise despu\u00e9s.",
   "8": "C-AM queda Aprobada con nombre, fecha y nota en la bit\u00e1cora."
  },
  "q": "Que el informe maestro no empiece a redactarse hasta que la socia decida que los insumos del grupo alcanzan.",
  "r": "Compuerta C-AM (nota 09): la aprueba el socio, \"insumos del grupo suficientes para el archivo maestro\", solo si el alcance incluye informe maestro; RN-PT-33 la bloquea si falta la matriz \u00faltima o directa con soporte.",
  "s": "El sistema muestra la lista de insumos del grupo con su estado, impide redactar cualquier bloque del informe maestro sin C-AM aprobada, solo deja decidir a la socia del encargo y, si aprueba con insumos pendientes, le exige escribir por qu\u00e9 alcanzan."
 },
 "CE02": {
  "p": {
   "2": "Sin motivo no se rechaza porque el gerente necesita saber exactamente qu\u00e9 pedirle al cliente.",
   "4": "El rechazo avisa al gerente porque es quien habla con el cliente y pide los insumos que faltan.",
   "7": "El IM-1 sigue sin redactarse porque una compuerta rechazada vale lo mismo que una pendiente: no hay decisi\u00f3n favorable."
  },
  "q": "Que la socia pueda decir \"no alcanza\" y que eso detenga el informe maestro y le llegue al gerente.",
  "r": "Compuerta C-AM (nota 09): estados Pendiente, Aprobada o Rechazada; una compuerta rechazada devuelve el trabajo al paso anterior, aqu\u00ed pedir m\u00e1s insumos del grupo al cliente.",
  "s": "El sistema exige el motivo del rechazo, lo deja en la bit\u00e1cora con aviso al gerente, muestra la compuerta en rojo con el motivo y mantiene bloqueada la redacci\u00f3n del informe maestro y la emisi\u00f3n."
 },
 "CE03": {
  "p": {
   "11": "La consulta corre y la bit\u00e1cora dice bajo qu\u00e9 autorizaci\u00f3n se hizo: cada comparable nuevo trae su fuente y su fecha.",
   "2": "Se bloquea porque sin autorizaci\u00f3n la IA trabaja solo con lo que el cliente entreg\u00f3: consultar afuera tiene costo, riesgo de confidencialidad y cambia la muestra.",
   "4": "La solicitud lleva fuente y motivo porque quien decide necesita saber qu\u00e9 se va a consultar y para qu\u00e9.",
   "5": "No puede autorizarse a s\u00ed mismo porque el control existe para que decida alguien distinto del que necesita la consulta.",
   "8": "Autoriza el gerente porque la nota 09 da esa decisi\u00f3n al socio o al gerente; queda su nombre en la compuerta."
  },
  "q": "Que la IA no consulte fuentes de fuera del expediente sin que un responsable lo autorice y quede constancia.",
  "r": "Compuerta C-EXT (nota 09): la aprueban el socio o el gerente; \"autoriza que la IA consulte fuentes externas\"; quien pide no decide (segregaci\u00f3n de funciones).",
  "s": "El sistema bloquea la consulta a la base externa mientras no haya autorizaci\u00f3n, recibe la solicitud con su fuente y su motivo, no deja que quien la pide se autorice, y al autorizar el gerente registra qui\u00e9n, cu\u00e1ndo y para qu\u00e9; los comparables tra\u00eddos quedan con fuente y fecha de consulta."
 },
 "CE04": {
  "p": {
   "10": "El rechazo pide motivo porque tambi\u00e9n es una decisi\u00f3n: deja escrito que la muestra del expediente basta.",
   "12": "Ahora la emisi\u00f3n se aprueba porque todas las compuertas tienen decisi\u00f3n.",
   "4": "Calidad puede pedirla porque tambi\u00e9n usa la IA para contrastar cifras en su revisi\u00f3n.",
   "7": "La emisi\u00f3n se bloquea porque hay una pregunta abierta sobre los insumos del an\u00e1lisis: no se aprueba un informe con una decisi\u00f3n pendiente."
  },
  "q": "Que una solicitud de consulta externa sin resolver no pase inadvertida al emitir, y que rechazarla tambi\u00e9n quede registrado.",
  "r": "Compuerta C-EXT (socio o gerente) y C-EMI (socio): no se emite con una compuerta pendiente; una compuerta rechazada es una decisi\u00f3n tomada.",
  "s": "El sistema incluye C-EXT entre lo que revisa al aprobar la emisi\u00f3n: pendiente, la bloquea diciendo qui\u00e9n la pidi\u00f3 y qu\u00e9 falta; rechazada con motivo, deja constancia de que la IA no consulta afuera y permite emitir."
 },
 "CE05": {
  "p": {
   "2": "Al aprobar se guarda qu\u00e9 se aprob\u00f3, no solo qui\u00e9n y cu\u00e1ndo.",
   "5": "C-EMI vuelve a Pendiente porque la matriz ya no es la que la socia vio; adem\u00e1s el paquete 1125 queda desactualizado y el documento pierde su verificaci\u00f3n.",
   "8": "Publicar se bloquea y el mensaje dice por qu\u00e9 qued\u00f3 sin efecto la aprobaci\u00f3n anterior: la socia debe volver a aprobar lo que realmente se entrega.",
   "9": "La bit\u00e1cora deja el motivo y el aviso porque una aprobaci\u00f3n que se cae sin rastro es peor que no tener aprobaci\u00f3n."
  },
  "q": "Que lo que se publica al cliente sea exactamente lo que la socia aprob\u00f3.",
  "r": "RN-PT-105 y compuerta C-EMI (RN-PT-93): la aprobaci\u00f3n vale para el contenido aprobado; cualquier cambio de datos o hallazgo A posterior la devuelve a Pendiente. RN-PT-81: el paquete 1125 debe estar al d\u00eda con la matriz.",
  "s": "Al aprobar, el sistema guarda una huella de la matriz, los vinculados, el an\u00e1lisis, el documento, el informe maestro, el pa\u00eds por pa\u00eds y el paquete. Si algo cambia antes de publicar, deja la aprobaci\u00f3n sin efecto, lo escribe en la bit\u00e1cora con el motivo, avisa a la socia y bloquea la publicaci\u00f3n."
 },
 "CE06": {
  "p": {
   "2": "El m\u00e9todo no cambia porque la matriz es del documentador: calidad revisa y registra hallazgos, pero no corrige los datos que audita.",
   "5": "El hallazgo no se crea porque registrar hallazgos es de calidad: quien documenta no se audita a s\u00ed mismo.",
   "6": "Los dos intentos quedan en la bit\u00e1cora porque un control que bloquea sin dejar rastro no se puede auditar."
  },
  "q": "Que los permisos de cada cargo los haga cumplir el sistema y no dependan de que cada pantalla se acuerde de esconder un bot\u00f3n.",
  "r": "Nota 10 (carriles por rol) y principio P9: cada acci\u00f3n tiene su rol autorizado; segregaci\u00f3n entre documentador y calidad.",
  "s": "Toda acci\u00f3n pasa por un mismo punto de control que consulta la tabla de cargos: si no es del rol de quien entr\u00f3, no se ejecuta, se le dice de qui\u00e9n es, el dato vuelve a su valor y el intento queda en la bit\u00e1cora del encargo."
 },
 "CE07": {
  "p": {
   "10": "La p\u00e1gina dice que venci\u00f3 y cu\u00e1ndo se envi\u00f3, y manda a pedir uno nuevo al gerente: no aprueba nada.",
   "2": "El enlace nace con vencimiento a 24 horas porque el encargo puede cambiar y lo que se aprueba debe ser lo actual.",
   "5": "Pasan dos d\u00edas: en ese tiempo el encargo pudo cambiar."
  },
  "q": "Que un enlace de aprobaci\u00f3n viejo no sirva para aprobar una emisi\u00f3n.",
  "r": "Pr\u00e1ctica de seguridad de la firma: el enlace de aprobaci\u00f3n al celular es personal, de un solo uso y vale 24 horas.",
  "s": "El sistema guarda cu\u00e1ndo se envi\u00f3 el enlace y hasta cu\u00e1ndo vale; al abrirlo compara con la fecha y hora actuales, muestra que venci\u00f3, lo anula, deja el intento en la bit\u00e1cora y la emisi\u00f3n sigue sin aprobar."
 },
 "D01": {
  "p": {
   "1": "Se abre la matriz porque es donde entran las operaciones con vinculados que alimentan el formato 1125 y la hoja de datos consolidada.",
   "2": "El sistema avisa al importar porque valida cada fila nueva de inmediato; una tasa de 720 % casi siempre es un porcentaje escrito como fraccion por mil.",
   "3": "La alerta RN-PT-51 aparece en la celda de la tasa porque las validaciones senalan hoja, columna y fila para corregir sin buscar en toda la matriz.",
   "4": "Al escribir 7,2 la alerta desaparece porque la cifra entra en el rango razonable; la matriz recalcula sus validaciones en vivo."
  },
  "q": "Importar la matriz de operaciones desde Excel y atrapar una tasa de interes mal escalada antes de que llegue a la declaracion informativa.",
  "r": "RN-PT-51: una tasa fuera de rango razonable (mayor que 100 o menor que 0,001 por ciento) indica posible error de escala x1.000; nace de un error real registrado en el requerimiento. V1 integridad (RN-PT-47).",
  "s": "Al importar, el sistema corre V1 y la validacion de escala sobre cada fila nueva; la tasa de 720 % dispara la alerta RN-PT-51 en la celda exacta; al corregir a 7,2 la alerta desaparece porque la cifra vuelve al rango razonable."
 },
 "D02": {
  "q": "Generar el paquete de soporte del formato 1125 solo cuando cada vinculado del exterior est\u00e1 identificado como la DIAN lo exige.",
  "r": "RN-PT-31 (el vinculado del exterior lleva su identificaci\u00f3n fiscal), RN-PT-50 y R1125-11: con identificaci\u00f3n va documento 42; el documento 43 con la serie 444444001 es solo para el que de verdad no la tiene.",
  "s": "Antes de generar, el sistema corre la lista R1125. Un vinculado con operaciones que no tiene Tax ID escrito ni est\u00e1 declarado sin identificaci\u00f3n no se puede poner en el formato: R1125-11 incumple y el paquete no se genera. Con el Tax ID sale con documento 42 y el paquete se genera con sus 5 registros.",
  "p": {
   "1": "Se abre la matriz porque el paquete 1125 se genera desde ella, con la lista de chequeo R1125 a la vista. El ajuste a la mediana ya est\u00e1 confirmado, as\u00ed que lo \u00fanico pendiente es el vinculado.",
   "2": "Se bloquea porque R1125-11 incumple: sin Tax ID y sin declarar que no lo tiene, el sistema no sabe si el vinculado va con documento 42 o 43, y no lo adivina (RN-PT-50).",
   "3": "Se va a Vinculados porque el Tax ID es un dato del vinculado, no de la operaci\u00f3n; se corrige una vez y sirve a todas sus filas.",
   "4": "Al escribir el Tax ID el vinculado cumple RN-PT-31 y sale con documento 42 en el formato 1125.",
   "5": "El paquete se genera porque ya ninguna regla incumple; trae 5 registros y los totales de las casillas 27 a 33 del F120."
  }
 },
 "D03": {
  "p": {
   "1": "La matriz abre con el panel de validaciones porque V1 a V3 corren solas al cargar y cada hallazgo cita su regla y su celda exacta.",
   "2": "Ir a D3 resalta la celda porque V1 encontro un monto en cero (RN-PT-47); senalar la celda evita buscar el error en toda la hoja."
  },
  "q": "Encontrar de inmediato la celda exacta de cada error de la matriz y las diferencias contra los formularios que envio el cliente.",
  "r": "RN-PT-47 (V1 integridad: montos mayores que cero), RN-PT-48 (V2 contra los EEFF), RN-PT-49 (V3 matriz contra formularios, F1 seccion 2.12) y RN-PT-31 (Tax ID del vinculado).",
  "s": "El sistema muestra cada hallazgo de validacion con su regla, hoja, columna y fila y un boton Ir; V1 senala el monto en cero en D3 y V3 compara los 3 vinculados del F1 con los 4 de la matriz."
 },
 "D04": {
  "q": "Ver qu\u00e9 contiene el paquete de la declaraci\u00f3n: los totales, la tabla del formato 1125 registro por registro y el archivo XML que el cliente podr\u00e1 cargar.",
  "r": "Formato 1125 versi\u00f3n 13 y su Anexo t\u00e9cnico T6.3 (Res. DIAN 227 de 2025): registros en el elemento item, un atributo por casilla, nombre Dmuisca. RN-PT-50 (reglas R1125) y decisi\u00f3n de la firma: el XML entra al sistema alineado al anexo.",
  "s": "El sistema construye la tabla del 1125 desde la matriz validada: un registro por operaci\u00f3n, con el n\u00famero de cada casilla, y solo llena las casillas que aplican a ese registro. Suma las casillas 27 a 33 del F120 y arma el XML con la estructura del anexo. Dice en pantalla lo que falta para un archivo real: la tabla de pa\u00edses de la DIAN y pasarlo por el prevalidador.",
  "p": {
   "1": "Se abre la matriz de INDUSTRIAS MUESTRA porque el paquete se genera por encargo, desde su propia matriz.",
   "2": "Se genera porque ninguna regla R1125 incumple; los totales 27 a 33 se suman de los mismos 3 registros.",
   "3": "La tabla existe para que la firma vea campo por campo lo que va a la DIAN: antes el paquete era solo una marca de estado. El rango y el indicador salen \u00fanicamente en el registro del tipo de operaci\u00f3n analizado.",
   "4": "Se cierra la tabla para pasar al archivo.",
   "5": "El XML sigue el Anexo T6.3: cabecera, registros item, porcentajes sin signo y con 3 decimales, y solo los atributos que aplican. Lo presenta el cliente, no la firma.",
   "6": "El nombre Dmuisca_01011251320260... sigue la convenci\u00f3n de la DIAN: concepto 01, formato 01125, versi\u00f3n 13, a\u00f1o y consecutivo. La descarga queda en la bit\u00e1cora."
  }
 },
 "E01": {
  "q": "Ver c\u00f3mo el sistema calcula el rango intercuartil paso a paso y qu\u00e9 propone cuando la parte analizada queda fuera.",
  "r": "RN-PT-67 (algoritmo literal del DUR 1.2.2.2.4.5; da lo mismo que CUARTIL.INC de Excel y no CUARTIL.EXC), RN-PT-68 (fuera del rango el valor es la mediana; art. 260-3) y RN-PT-70 (tabla de 5 filas).",
  "s": "Calcula el rango con los comparables aceptados, calcula el indicador de la parte analizada con sus cifras y, si queda fuera del rango, propone el ajuste a la mediana con la f\u00f3rmula del indicador a la vista. La propuesta no va a la declaraci\u00f3n hasta que el documentador la confirme.",
  "p": {
   "1": "El an\u00e1lisis econ\u00f3mico es donde viven los comparables, el rango y el ajuste.",
   "2": "El rango se muestra con sus pasos porque RN-PT-67 exige el c\u00e1lculo literal del DUR, que da lo mismo que CUARTIL.INC de Excel y difiere de CUARTIL.EXC.",
   "3": "El 3,00 % no es un n\u00famero suelto: sale de los ingresos y de los costos y gastos de la parte analizada, y el sistema muestra la cuenta.",
   "4": "La propuesta trae su f\u00f3rmula porque el ajuste depende del indicador: con MCG se ajusta el costo o gasto hasta que el margen llegue a la mediana. Es propuesta: la confirma una persona [Verificar con asesor]."
  }
 },
 "E02": {
  "p": {
   "1": "Se abre el analisis porque la lista de comparables aceptados y rechazados vive alli, junto al rango que producen.",
   "2": "Rechazar abre el campo de motivo porque RN-PT-65 no permite excluir comparables sin justificacion; la exclusion arbitraria es el reparo mas frecuente de la DIAN.",
   "3": "Al confirmar, el rango se recalcula con 9 valores y la mediana pasa a 6,80 porque el 14,00 % salio del conjunto; el motivo queda en la bitacora."
  },
  "q": "Excluir un comparable que no es funcionalmente similar, dejando el motivo documentado, y ver que el rango se recalcula con los que quedan.",
  "r": "RN-PT-65 (rechazados con motivo; DUR 1.2.2.2.1.5 num. 4), RN-PT-67 (recalculo literal del rango) y RN-PT-81 (el cambio del rango desactualiza lo que lo usa).",
  "s": "Exige un motivo para rechazar, mueve el comparable a la lista de rechazados, recalcula el rango con 9 valores (la mediana baja a 6,80) y deja motivo y autor en la bitacora para que la DIAN pueda ver por que se excluyo."
 },
 "E03": {
  "p": {
   "1": "El an\u00e1lisis de INDUSTRIAS MUESTRA abre con el chequeo en rojo porque el F-C3 todav\u00eda no tiene la justificaci\u00f3n del m\u00e9todo (RN-PT-61).",
   "2": "Se piden los 4 criterios porque el art. 260-3 exige elegir el metodo mas apropiado segun hechos, informacion disponible, comparabilidad y ajustes; sin ellos la eleccion es arbitraria.",
   "3": "Los motivos tipo se cargan de la biblioteca para ahorrar tiempo, pero el aviso pide revisarlos porque la decision del metodo es humana (RN-PT-60), no una plantilla.",
   "4": "El chequeo pasa a verde porque el F-C3 ya tiene justificaci\u00f3n y descartes de los otros m\u00e9todos (RN-PT-61) y todos los comparables tienen fuente.",
   "5": "Vuelve a quedar incompleto porque RN-PT-65 exige fuente y fecha de consulta por comparable; uno sin fuente no se puede defender ante la DIAN."
  },
  "q": "Dejar completo el an\u00e1lisis econ\u00f3mico justificando el m\u00e9todo elegido y asegurando que cada comparable tenga su fuente, para que sea defendible.",
  "r": "RN-PT-61 (justificacion con 4 criterios y descarte de los demas metodos; art. 260-3 y DUR 1.2.2.2.1.5 num. 2) y RN-PT-65 (cada comparable con fuente y fecha de consulta).",
  "s": "Calcula solo el chequeo \"An\u00e1lisis econ\u00f3mico completo\" con dos condiciones: F-C3 completo (justificaci\u00f3n m\u00e1s descartes) y comparables con fuente y fecha; carga motivos tipo de la biblioteca para revisarlos, lo pone en verde al guardar y lo devuelve a incompleto si entra un comparable sin fuente. No es una compuerta: nadie lo aprueba, lo mide el sistema."
 },
 "E04": {
  "p": {
   "1": "Se abre el analisis porque el F-C3 (metodo, parte analizada y PLI) vive alli; es el formulario interno que el cliente nunca ve (RN-PT-95).",
   "2": "Se bloquea porque falta la justificacion con los 4 criterios: RN-PT-61 impide guardar un F-C3 sin explicar por que ese metodo es el mas apropiado.",
   "3": "Se bloquea otra vez porque RN-PT-61 tambien exige descartar cada metodo no elegido (PC, PR, CA, PU); la DIAN ha objetado informes que solo justifican el elegido.",
   "4": "Los motivos tipo se cargan porque la biblioteca guarda razones estandar de descarte; el aviso pide revisarlos porque la decision es de una persona (RN-PT-60).",
   "5": "Se guarda y el an\u00e1lisis econ\u00f3mico queda completo porque justificacion y descartes estan completos y los comparables tienen fuente (RN-PT-61, RN-PT-65)."
  },
  "q": "Comprobar que el F-C3 no se guarda incompleto: ni vacio ni con el metodo elegido sin descartar los demas, y que con todo completo el an\u00e1lisis econ\u00f3mico queda completo.",
  "r": "RN-PT-61: justificacion del metodo con los 4 criterios y descarte de cada metodo no elegido (art. 260-3, DUR 1.2.2.2.1.5 num. 2, sentencia del Consejo de Estado 28256).",
  "s": "Al guardar el F-C3 valida primero la justificacion y luego los descartes de PC, PR, CA y PU; cada ausencia bloquea con su motivo. Ofrece los motivos tipo de la biblioteca para revisarlos y, con todo completo, guarda y deja completo el chequeo del an\u00e1lisis econ\u00f3mico."
 },
 "E05": {
  "q": "Llevar el ajuste de precios de transferencia a la declaraci\u00f3n solo cuando una persona lo revis\u00f3 y lo confirm\u00f3.",
  "r": "RN-PT-68 (fuera del rango el valor es la mediana; art. 260-3), casilla 86 del formato 1125 y regla R1125-10 (resultado fuera del rango sin ajuste es error del formato). Decisi\u00f3n de la firma: el sistema propone y el documentador confirma.",
  "s": "Mientras el ajuste est\u00e9 sin confirmar, la casilla 86 queda vac\u00eda, R1125-10 incumple y el paquete no se genera. Al confirmar queda qui\u00e9n, cu\u00e1ndo y con qu\u00e9 cifra; el valor va a la casilla 86 solo en el registro del tipo de operaci\u00f3n analizado.",
  "p": {
   "1": "El an\u00e1lisis muestra el ajuste junto al rango: EMPRESA DEMO queda en 3,00 %, por debajo del Q1 de 4,30.",
   "2": "La casilla 86 dice sin confirmar porque la cifra todav\u00eda es solo una propuesta del sistema.",
   "3": "La ventana repite la propuesta y deja cambiar la cifra, porque el asesor puede calcularla de otra forma.",
   "4": "Diego confirma la propuesta tal cual; queda en la bit\u00e1cora con su nombre.",
   "5": "R1125-10 pasa a Cumple porque el resultado fuera del rango ya tiene su ajuste confirmado."
  }
 },
 "E06": {
  "p": {
   "1": "Se abre la matriz porque el paquete 1125 se genera desde alli; el caso necesita un entregable vigente que luego quede desactualizado.",
   "2": "El paquete se genera porque la matriz pasa las reglas R1125 (RN-PT-50); desde aqui existe un entregable que depende del rango.",
   "3": "Se va al analisis porque el rango es un dato canonico alimentado por los comparables; cambiarlo afecta el documento y la declaracion.",
   "4": "Rechazar pide motivo porque RN-PT-65 no permite excluir comparables sin una justificacion que la DIAN pueda leer.",
   "5": "Al confirmar, el aviso RN-PT-81 marca 3 secciones y el paquete DI como Desactualizados porque todos citan el rango que acaba de cambiar; nadie emite con cifras viejas.",
   "6": "El Documento muestra las secciones Desactualizadas para que el documentador las regenere; el documento sale de Candidato hasta que vuelvan a aprobarse."
  },
  "q": "Ver que un cambio en el rango no deja entregables viejos como si estuvieran vigentes: secciones y paquete de la declaracion quedan marcados Desactualizados.",
  "r": "RN-PT-81: el cambio de un dato canonico pasa a Desactualizado los nodos y entregables que lo usan (resumen, 3.10, capitulo 4, paquete DI); RN-PT-80 (fuente unica de cifras).",
  "s": "Tras generar el paquete, al rechazar un comparable recalcula el rango y, como cambio el dato canonico, marca Desactualizadas las tres secciones que lo citan y el paquete DI, saca el documento de Candidato y deja el motivo en la bitacora."
 },
 "F01": {
  "p": {
   "1": "El programador lista las programaciones por encargo y obligacion con su fecha de disparo, calculada desde el vencimiento legal de cada una.",
   "2": "Se filtran las que esperan porque solo esas puede disparar el worker; las ya disparadas o pausadas no se repiten.",
   "3": "Al adelantar 10 dias el worker diario encuentra cinco programaciones DI cuya fecha (60 dias antes del vencimiento de septiembre) ya llego y las dispara.",
   "4": "Se cierra el reloj porque el adelanto simulado ya hizo correr el worker; el estado nuevo queda guardado en la maqueta.",
   "5": "Las tarjetas nuevas aparecen porque cada disparo crea una tarea en el tablero del encargo, en la etapa inicial de su flujo."
  },
  "q": "Que los flujos de cada obligacion arranquen solos con la anticipacion configurada, sin que nadie tenga que acordarse de crear las tareas.",
  "r": "RN-PT-20 (vencimiento por ultimo digito del NIT), RN-PT-24 (recordatorios configurables) y practica de la firma: cada obligacion tiene una programacion con dias de anticipacion que un worker diario evalua.",
  "s": "El worker corre cada dia, compara la fecha con el vencimiento menos los dias antes de cada programacion en espera y dispara las que llegaron: crea la tarea en el tablero, pasa la programacion a Disparada y lo anota en la bitacora."
 },
 "F02": {
  "p": {
   "1": "El programador muestra la programaci\u00f3n del pa\u00eds por pa\u00eds de EMPRESA DEMO con 45 d\u00edas antes del 09/09/2026: como solo notifica, su fecha es la de la declaraci\u00f3n informativa, en la que viaja.",
   "2": "Se abre la programacion porque los dias antes y el estado (activa o pausada) se editan programacion por programacion.",
   "3": "El sistema recalcula el 21/07/2026 porque resta 50 d\u00edas al vencimiento del 09/09/2026; la fecha no se escribe, se calcula.",
   "4": "Se reabre para usar la accion manual; la programacion sigue en espera porque la fecha nueva de disparo aun no llego.",
   "5": "Disparar ahora ejecuta el flujo sin esperar al worker: crea la tarea T-PT-0028 en el tablero y la programacion pasa a Disparada."
  },
  "q": "Ajustar la anticipacion de una programacion y, cuando haga falta, disparar el flujo de inmediato sin esperar al worker diario.",
  "r": "Res. 227 art. 1.6.4.5 (la notificaci\u00f3n del pa\u00eds por pa\u00eds va con la declaraci\u00f3n informativa) y RN-PT-24: los d\u00edas de anticipaci\u00f3n son par\u00e1metro configurable por programaci\u00f3n; el disparo manual es regla de la maqueta.",
  "s": "El sistema recalcula la fecha de disparo como vencimiento menos los dias indicados, la guarda y, con Disparar ahora, ejecuta el flujo FLW-PT-CBC creando la tarea en el tablero y marcando la programacion como Disparada."
 },
 "F03": {
  "p": {
   "1": "El tablero muestra las tareas por etapa del flujo; las columnas son las etapas y pasar de una a otra exige cumplir la compuerta de salida.",
   "2": "Se rechaza porque C-ARR exige los formularios enviados y aceptados (RN-PT-40); el arrastre en el tablero no puede saltarse la regla del flujo."
  },
  "q": "Impedir que una tarea avance a Analisis arrastrandola en el tablero cuando el cliente todavia no ha enviado los formularios.",
  "r": "RN-PT-40 y compuerta C-ARR: ningun encargo pasa a analisis sin los formularios que aplican aceptados o declarados como brecha, y con la aprobacion del socio.",
  "s": "El tablero consulta la compuerta del flujo antes de mover la tarjeta; como faltan F1 a F6, rechaza el movimiento, deja la tarjeta en su columna y escribe el intento en la bitacora con el motivo."
 },
 "F04": {
  "p": {
   "1": "El programador es el punto de partida porque de alli nacen las tareas de cada obligacion del encargo.",
   "2": "Se abre la programacion CbC porque es la que se va a disparar a mano para ver la tarea que crea.",
   "3": "El disparo crea la tarea porque el flujo FLW-PT-CBC empieza con una actividad que el sistema materializa como tarjeta en el tablero.",
   "4": "La tarjeta aparece en el tablero del sistema porque las tareas de PT son tareas comunes de ECOREX (Administrar actividades), no un modulo aparte.",
   "5": "El modal muestra el diagrama con la etapa actual porque la tarea carga la instancia del flujo BPMN y marca en que nodo va.",
   "6": "Aplicaciones muestra el F6 (FORX-206) porque el flujo CbC lo vincula como formulario del paso; es el mismo catalogo del constructor.",
   "7": "El formulario se abre en la ficha del encargo porque all\u00ed viven la revisi\u00f3n campo por campo y las versiones; si la tarea guardara sus propias respuestas habr\u00eda dos copias y una quedar\u00eda sin revisar."
  },
  "q": "Ver que la tarea que crea el flujo vive en el tablero general del sistema, con su diagrama BPMN y su formulario del constructor, y que ese formulario se llena en el encargo.",
  "r": "Regla del producto ECOREX: tarea es igual a actividad; el flujo BPMN y el formulario (FORX-206) se configuran sin codigo y se vinculan a la tarea (nota 11, mapeo a ECOREX).",
  "s": "Al disparar, el sistema crea la tarea en el tablero PRY-0071, le asocia el flujo FLW-PT-CBC con la etapa actual y muestra el F6 (FORX-206) en la pesta\u00f1a Aplicaciones como un enlace a la ficha del encargo: la tarea no guarda respuestas propias."
 },
 "F05": {
  "p": {
   "1": "El tablero es el acceso a la tarea; la prueba usa otra via de avance para demostrar que la regla es una sola.",
   "2": "Se abre la tarjeta porque el modal ofrece un selector de Avance que tambien permite cambiar de etapa.",
   "3": "Se rechaza con el mismo motivo porque la compuerta C-ARR esta en el flujo (RN-PT-40): da igual arrastrar o elegir en el selector."
  },
  "q": "Confirmar que cambiar el avance desde el modal de la tarea respeta la misma compuerta que el arrastre en el tablero.",
  "r": "RN-PT-40 y compuerta C-ARR: la regla vive en el flujo y no en la pantalla, asi que cualquier via de avance la consulta antes de mover.",
  "s": "El selector de Avance del modal llama a la misma validacion del flujo; como faltan los formularios del cliente, el sistema rechaza el cambio, la tarjeta no se mueve y el intento queda en la bitacora."
 },
 "F06": {
  "p": {
   "1": "Flujos del proceso lista los flujos BPMN del tenant, entre ellos FLW-PT-IL, porque el proceso se configura sin codigo.",
   "2": "El disenador abre el diagrama porque alli se ven nodos, cargos y reglas de salida tal como el motor los ejecuta.",
   "3": "El panel muestra tipo Aprobacion, cargo T-SOC y salidas Aprobado o Devuelto porque asi se modela una compuerta: una decision humana que enruta el flujo."
  },
  "q": "Entender en el disenador de flujos como esta configurada la compuerta C-ARR: quien la aprueba y hacia donde sale cada decision.",
  "r": "Nota 10 del requerimiento: cada compuerta es un gateway BPMN que solo aprueba el rol indicado (C-ARR, el socio) y enruta Aprobado o Devuelto; el rechazo reactiva el paso previo.",
  "s": "El disenador BPMN (modulo 000291) muestra el nodo C-ARR como actividad de tipo Aprobacion con cargo T-SOC y dos reglas de salida: Aprobado hacia el analisis y Devuelto hacia Solicitar insumos."
 },
 "F07": {
  "p": {
   "1": "Formularios muestra el catalogo porque los ocho formularios de PT viven en el constructor del sistema con su codigo FORX.",
   "2": "Se abre el F4 porque es el formulario de financiamiento donde el cliente declara la tasa del prestamo principal (bloque 2).",
   "3": "Se selecciona Tasa pactada porque es el campo con el error real de escala que el requerimiento documenta como evidencia.",
   "4": "Reglas muestra la condicion (visible si hay prestamos) y la validacion RN-PT-51 porque el motor las evalua al escribir; cambiar la regla no exige programar."
  },
  "q": "Ver en el constructor de formularios que la regla de la tasa del prestamo esta configurada en el campo, no escrita en codigo.",
  "r": "RN-PT-51: una tasa fuera de rango razonable (mayor que 100 o menor que 0,001 por ciento) alerta posible error de escala x1.000; los campos condicionales y validaciones se configuran (RF-FRM).",
  "s": "El constructor (motor EAV, modulo 000131) muestra el F4 con el campo Tasa pactada, su condicion de visibilidad (si hay prestamos con vinculados) y la validacion RN-PT-51 en la pestana Reglas, editable sin programar."
 },
 "G01": {
  "p": {
   "1": "Se abre el encargo porque los hallazgos se registran dentro del expediente al que pertenecen; la revisora necesita ver su estado y las evidencias disponibles.",
   "2": "Aparece el formulario del hallazgo porque Calidad es el unico rol que registra hallazgos, con severidad, tipo y evidencia obligatorios desde el inicio.",
   "3": "Se rechaza el guardado porque RN-PT-91 exige que todo hallazgo apunte a una evidencia RI-nn del expediente; sin ella nadie podria verificarlo despues.",
   "4": "El tipo AL-DI clasifica el hallazgo como una diferencia entre el informe local y la declaracion informativa; ese tipo luego alimenta la mejora continua (RN-PT-94).",
   "5": "La capa (C2) dice en qu\u00e9 parte de la revisi\u00f3n de calidad se encontr\u00f3 el error. Es obligatoria porque el c\u00f3digo del hallazgo se arma con ella: este ser\u00e1 el C2-1.",
   "6": "Con la evidencia RI-07 el hallazgo se guarda y, por ser de severidad A y estar abierto, RN-PT-92 pone el semaforo del encargo en rojo."
  },
  "q": "Registrar un hallazgo de calidad sobre el encargo de modo que quede amarrado a una evidencia del expediente y se refleje de inmediato en el semaforo.",
  "r": "RN-PT-91: un hallazgo sin referencia de evidencia RI-nn no se guarda. RN-PT-92: un hallazgo de severidad A abierto pone el semaforo del encargo en rojo.",
  "s": "El sistema exige severidad, capa, tipo y una evidencia RI-nn antes de guardar el hallazgo; al guardarlo recalcula el semaforo del encargo y, por ser severidad A, lo pone en rojo para que la socia y el gerente lo vean en la cartera."
 },
 "G02": {
  "p": {
   "1": "Diego abre el encargo porque la maqueta muestra la misma ficha a cada rol, pero las acciones disponibles dependen del cargo de quien entra.",
   "2": "Se rechaza porque RN-PT-93 reserva la compuerta C-EMI a un socio distinto del documentador: quien redacta el informe no puede aprobar su propio trabajo.",
   "3": "El cambio de usuario simula el relevo real entre roles; la bitacora registra quien actua en cada paso para probar la segregacion de funciones.",
   "4": "La socia abre el encargo porque la aprobacion de la emision se hace desde el resumen, donde se ven compuertas, hallazgos y residuos.",
   "5": "La socia es el rol correcto, pero C-EMI se bloquea porque RN-PT-92 marca rojo cualquier hallazgo A abierto y la firma no emite en rojo.",
   "6": "Se rechaza porque solo Calidad cierra hallazgos (control interno de la firma): la socia no puede levantar el bloqueo que la revision independiente impuso.",
   "7": "Vuelve el documentador porque corregir el fondo del hallazgo es tarea de elaboracion, no de la socia ni de la revisora de calidad.",
   "8": "Se abre la matriz porque el hallazgo AL-DI senala que la declaracion informativa difiere del informe; la DI se corrige en la matriz de operaciones.",
   "9": "Se corrige el metodo de la fila 2 porque el cotejo exige el mismo metodo en la matriz 1125 y en el informe local (R1125-15, RN-PT-87).",
   "10": "El paquete 1125 se regenera porque sale de la matriz: al cambiar una fila el anterior queda Desactualizado (RN-PT-81) y con un paquete viejo la emisi\u00f3n no se aprueba.",
   "11": "Se va a Analisis porque el cambio de metodo debe quedar justificado en el F-C3, el formulario interno donde una persona decide el metodo (RN-PT-60).",
   "12": "La justificacion es obligatoria porque RN-PT-61 exige explicar el metodo elegido con los cuatro criterios de comparabilidad del articulo 260-3 del ET.",
   "13": "El sistema carga motivos tipo de la biblioteca porque RN-PT-61 tambien exige descartar cada metodo no elegido; la IA no decide: la persona revisa y elige.",
   "14": "El F-C3 se guarda y el an\u00e1lisis econ\u00f3mico queda completo porque ya hay metodo justificado, descartes y comparables con fuente, que es lo que mide ese chequeo.",
   "15": "Se va a Documento porque el cambio en la DI y en el F-C3 obliga a verificar de nuevo la coherencia del informe antes de la emision.",
   "16": "La verificacion cruzada pasa porque ya no hay diferencias AL-DI ni marcas pendientes (RN-PT-86 y 87); el documento vuelve al estado Candidato.",
   "17": "Entra Calidad porque el hallazgo sigue abierto aunque la causa este corregida: solo la revisora puede constatar la correccion y cerrarlo.",
   "18": "Carla abre el encargo para ver el hallazgo A que ella registro y la evidencia nueva que la correccion dejo en el expediente.",
   "19": "Aparece el formulario de cierre porque cerrar exige describir la correccion y elegir una evidencia RI-nn; no basta un clic para cerrar.",
   "20": "Se escribe la evidencia porque la practica de la firma exige dejar constancia verificable de como se corrigio, para la trazabilidad del expediente.",
   "21": "Con la evidencia RI-02 el hallazgo se cierra y RN-PT-92 recalcula el semaforo: sin hallazgos A ni B abiertos queda en verde.",
   "22": "Calidad emite el informe de revisi\u00f3n porque cerrar el hallazgo no basta: la emisi\u00f3n exige una revisi\u00f3n de calidad vigente, con su informe y su matriz de hallazgos en el expediente. Al cerrar el hallazgo cambi\u00f3 el estado de la revisi\u00f3n y por eso hay que emitirla.",
   "23": "Vuelve la socia porque, cerrado el hallazgo y con el documento en Candidato, ya se cumplen las condiciones de la compuerta C-EMI.",
   "24": "La socia abre el encargo para confirmar en el resumen el semaforo verde, cero residuos y el documento en Candidato antes de aprobar.",
   "25": "C-EMI se aprueba porque se cumplen todas sus condiciones: socia distinta del documentador, sin hallazgos A, sin residuos y documento en Candidato."
  },
  "q": "Lograr que la emision del informe de SERVICIOS PRUEBA se apruebe solo cuando la persona correcta lo haga y el hallazgo A este cerrado con evidencia.",
  "r": "RN-PT-93 (C-EMI la aprueba un socio distinto del documentador), RN-PT-92 (A abierto es rojo), RN-PT-87 (cotejo AL-DI), RN-PT-61 (justificacion del metodo) y la compuerta C-EMI.",
  "s": "El sistema bloquea la aprobacion de C-EMI a quien no es socio y a la socia mientras haya un hallazgo A abierto; obliga a corregir la causa en la matriz, reverificar el documento y que Calidad cierre con evidencia y emita su informe de revisi\u00f3n antes de aprobar. Como la correcci\u00f3n cambia la matriz, tambi\u00e9n exige regenerar el paquete 1125 antes de aprobar."
 },
 "G03": {
  "p": {
   "11": "La fecha de presentaci\u00f3n se toma del acuse porque el plazo se mide con el d\u00eda en que el cliente present\u00f3, no con el d\u00eda en que lo carg\u00f3.",
   "12": "La DI queda Presentada, con el acuse en el expediente y ligada a la versi\u00f3n 1; el encargo sigue abierto porque faltan los acuses de las otras obligaciones.",
   "2": "C-EMI se aprueba porque el documento est\u00e1 en Candidato, no hay hallazgos A ni residuos, el paquete est\u00e1 al d\u00eda y la socia no es la documentadora (RN-PT-93).",
   "5": "Publica el gerente porque es quien entrega al cliente; la versi\u00f3n queda inmutable para que lo que se presente sea exactamente lo que la socia aprob\u00f3.",
   "7": "El paso 3 se abre al cliente porque ya hay versi\u00f3n publicada: antes no hab\u00eda nada que presentar.",
   "8": "El sistema dice qu\u00e9 acuse espera (formulario, NIT, a\u00f1o y versi\u00f3n) porque el acuse solo sirve si corresponde a esa obligaci\u00f3n.",
   "9": "Se pide el archivo porque el acuse es el soporte de la presentaci\u00f3n: un n\u00famero suelto no prueba nada ante la DIAN."
  },
  "q": "Cerrar el ciclo del encargo con cada quien haciendo lo suyo: la socia aprueba, el gerente publica y el cliente presenta ante la DIAN y deja el acuse.",
  "r": "Compuerta C-EMI (RN-PT-93); P-14: el gerente publica la versi\u00f3n; la presentaci\u00f3n ante la DIAN la hace el contribuyente con su firma electr\u00f3nica, no la firma asesora; cada obligaci\u00f3n se sigue por separado (Concepto DIAN 4026/2026).",
  "s": "El sistema deja aprobar C-EMI porque todo est\u00e1 en orden, publica una versi\u00f3n inmutable para el cliente y solo cambia la DI a Presentada cuando el cliente carga el acuse con su archivo, n\u00famero y fecha; lo liga a la versi\u00f3n publicada y guarda el archivo en el expediente."
 },
 "G04": {
  "p": {
   "1": "El encargo aparece vencido porque el reloj de la maqueta paso el 10/09 y el sistema calcula el vencimiento por el ultimo digito del NIT (RN-PT-20).",
   "12": "Queda EXTEMPOR\u00c1NEA porque la fecha del acuse (25/09) es posterior al vencimiento legal (10/09); la bit\u00e1cora lo deja escrito y la firma lo ve.",
   "14": "Se va a Sanciones porque la firma debe mostrar al socio la exposicion economica del retraso, aunque la sancion la liquide el contribuyente ante la DIAN.",
   "15": "Con 15 d\u00edas de retraso, m\u00e1s de 5 h\u00e1biles, aplica B1b: 0,1 % por mes o fracci\u00f3n sobre las operaciones (los pr\u00e9stamos por su principal), limitado por el tope mensual de 1.250 UVT del par\u00e1metro.",
   "16": "Solo se ofrece la reducci\u00f3n del art. 640 porque la del 260-11 (literal B num. 6) no cubre la extemporaneidad; depende de los antecedentes del contribuyente, no de aceptar ni de subsanar, y el m\u00ednimo de 10 UVT rige tambi\u00e9n para la sanci\u00f3n reducida.",
   "2": "C-EMI se aprueba igual porque el vencimiento no impide emitir: presentar tarde cuesta una sancion, pero no presentar cuesta mucho mas (260-11 B5).",
   "5": "El gerente publica aunque el plazo ya pas\u00f3 porque sin versi\u00f3n publicada el cliente no tiene qu\u00e9 presentar.",
   "7": "El cliente entra a su paso 3 porque presentar y cargar el acuse es tarea suya, tambi\u00e9n cuando va tarde."
  },
  "q": "Registrar una presentacion tardia y conocer cuanto costaria la sancion por extemporaneidad antes de que la DIAN la liquide.",
  "r": "Articulo 260-11 del ET, literal B1: extemporaneidad de la declaracion informativa; hasta 5 dias habiles 0,02 % con tope 313 UVT, despues 0,1 % por mes o fraccion con topes; reducci\u00f3n solo por el art. 640, seg\u00fan antecedentes; m\u00ednimo de 10 UVT (art. 639) tambi\u00e9n para la reducida.",
  "s": "El sistema toma la fecha de presentaci\u00f3n del acuse que carga el cliente, la compara con el vencimiento, marca EXTEMPOR\u00c1NEA en la bit\u00e1cora y, en Sanciones, calcula la exposici\u00f3n B1 con base, tarifa, tope y norma usando los par\u00e1metros del a\u00f1o, con la opci\u00f3n de simular una reducci\u00f3n."
 },
 "G05": {
  "p": {
   "1": "El panel muestra protocolo, insumos, plantilla y normas porque cada nodo del arbol trae su ficha de construccion de la biblioteca anclada al encargo (RN-PT-04).",
   "10": "Aceptar lo pasa a En revision porque el documentador asume la autoria del texto; la marca sigue pendiente y debe resolverse aparte.",
   "11": "No se aprueba porque RN-PT-82 prohibe aprobar una seccion con marcas [[validacion]] abiertas: una cifra sin fuente no entra al informe.",
   "12": "Validar la cifra abre dos campos vac\u00edos, el dato y el soporte, porque quien valida debe leer el n\u00famero en el documento; un valor precargado se aceptar\u00eda sin mirar.",
   "13": "El dato se escribe tal como lo respalda el soporte porque es el que queda en el texto del informe.",
   "14": "Sin soporte no se valida porque RN-PT-82 proh\u00edbe cifras sin fuente: la marca solo se cierra con un RI del expediente.",
   "15": "El soporte se elige del expediente del encargo porque toda cifra del informe debe poder rastrearse a un archivo recibido (RI-nn).",
   "16": "La marca desaparece y la cifra queda con su RI al lado porque as\u00ed cualquier revisor ve de d\u00f3nde sali\u00f3.",
   "17": "La secci\u00f3n se aprueba porque ya no tiene marcas de validaci\u00f3n abiertas (RN-PT-82); el avance sube por el peso de la secci\u00f3n.",
   "2": "Se bloquea porque RN-PT-85 impide redactar un nodo sin su insumo: el resumen ejecutivo depende del F-C3, que trae metodo, rango y conclusion.",
   "3": "Se va a Analisis porque el insumo que falta, el F-C3, se diligencia alli: es el formulario interno del analisis economico que el cliente no ve.",
   "4": "La justificacion del metodo es obligatoria porque RN-PT-61 exige los cuatro criterios del articulo 260-3; sin ella el F-C3 no se guarda.",
   "5": "El sistema propone motivos tipo de la biblioteca porque hay que descartar cada metodo no elegido (RN-PT-61); la IA no decide: decide la persona (RN-PT-60).",
   "6": "El F-C3 se guarda y el an\u00e1lisis econ\u00f3mico queda completo porque ya hay metodo justificado, descartes y comparables con fuente; el resumen ejecutivo ya tiene su insumo.",
   "7": "Se vuelve a Documento porque la redaccion continua en el arbol de secciones, ahora con el F-C3 disponible como insumo para el resumen ejecutivo.",
   "8": "Se elige el 2.2 (negocio) porque su insumo, el F1 aceptado, ya esta listo; cada seccion se redacta cuando sus insumos estan completos.",
   "9": "El texto queda como Borrador IA porque RN-PT-84 exige aceptacion humana; la cifra que no esta en la HDC sale con marca [[validacion]] (RN-PT-82)."
  },
  "q": "Redactar una seccion del informe local con ayuda de la IA sin que entre al documento ninguna cifra sin fuente y sin saltarse los insumos.",
  "r": "RN-PT-85 (un nodo no se redacta sin su insumo), RN-PT-84 (todo texto de IA es borrador hasta que una persona lo acepta) y RN-PT-82 (ninguna cifra sin fuente: marca [[validacion]]).",
  "s": "El sistema abre el panel con protocolo e insumos, bloquea redactar el resumen ejecutivo sin F-C3, genera el borrador del 2.2 marcando la cifra sin fuente, impide aprobar con marcas y, resuelta la fuente, aprueba y sube el avance por peso."
 },
 "G06": {
  "p": {
   "1": "Se abre la matriz porque es la fuente de la declaracion informativa (formato 1125); alli vive el metodo por operacion que la DI va a reportar.",
   "2": "Cambiar la fila 2 a CA deja la DI distinta del informe (TU): asi se reproduce el error tipico de transcripcion que el cotejo debe atrapar.",
   "3": "Se va a Documento porque la verificacion cruzada es una accion del documento: revisa el informe contra la HDC y contra la matriz de la DI.",
   "4": "Se crea el hallazgo A y se niega Candidato porque RN-PT-87 exige que informe y DI coincidan; una diferencia de metodo es inconsistencia sancionable (260-11 B2).",
   "5": "El resumen muestra el hallazgo y el rojo porque RN-PT-92 pinta rojo todo A abierto; el reporte de cotejo quedo en el expediente como evidencia RI-08."
  },
  "q": "Detectar antes de emitir que la declaracion informativa y el informe local dicen metodos distintos para la misma operacion con vinculados.",
  "r": "RN-PT-87 (cotejo del informe local con la declaraci\u00f3n; bloquea C-EMI si hay A), R1125-15 (cada registro documentado coincide con el informe) y RN-PT-86 (verificaci\u00f3n cruzada antes de Candidato).",
  "s": "Al correr la verificaci\u00f3n cruzada el sistema compara m\u00e9todo, indicador, rango, monto del tipo analizado, tipo de vinculaci\u00f3n y deducibilidad de la matriz contra lo que el informe dice; si hay diferencia deja un reporte de cotejo en el expediente, abre un hallazgo A autom\u00e1tico, pone el sem\u00e1foro en rojo y niega Candidato."
 },
 "G07": {
  "p": {
   "1": "Se abre el documento porque el 2.5 es la unica seccion pendiente; el arbol muestra que todas las demas ya estan aprobadas.",
   "10": "Vuelve el documentador porque limpiar el texto es tarea de elaboracion; la socia no edita las secciones del informe.",
   "11": "Se abre el documento para localizar la seccion donde la verificacion senalo el residuo y corregirla alli.",
   "12": "Se elige el 2.5 porque el reporte de la verificacion indico que el residuo F3.1 esta en esa seccion.",
   "13": "El sistema retira el residuo y lo registra porque toda correccion de texto queda en la bitacora de la seccion con quien y cuando.",
   "14": "La verificacion ahora pasa porque hay cero residuos, cero marcas y cotejo AL-DI limpio (RN-PT-86, 87 y 88); el documento queda en Candidato.",
   "2": "Se elige el 2.5 (funciones, activos y riesgos) porque sus insumos, el F1 y el F2 aceptados, ya estan completos y la seccion puede redactarse.",
   "3": "El texto queda como Borrador IA porque RN-PT-84 exige que una persona lo acepte; el borrador arrastra una referencia interna al cuestionario del cliente.",
   "4": "Aceptar lo pasa a En revision porque el documentador toma la autoria; el residuo no se detecta aqui sino en la verificacion global del documento.",
   "5": "El avance llega a 100 % porque todas las secciones estan aprobadas; el avance mide aprobacion por peso, no la limpieza del texto.",
   "6": "La verificacion detecta el residuo porque RN-PT-88 busca codigos internos tipo F3.1 en todo el texto; con residuos el documento no pasa a Candidato.",
   "7": "Entra la socia para mostrar que el bloqueo no depende del rol: la compuerta C-EMI lee el estado del documento, no quien la pulsa.",
   "8": "La socia abre el encargo porque la aprobacion se intenta desde el resumen, donde se ven las compuertas, los residuos y los hallazgos.",
   "9": "C-EMI se bloquea porque RN-PT-88 impide emitir con residuos: un codigo interno en el informe que llega a la DIAN desacredita el trabajo de la firma."
  },
  "q": "Terminar el ultimo nodo del informe y llevar el documento a Candidato sin que quede ningun codigo interno o residuo del trabajo en el texto.",
  "r": "RN-PT-88: el detector de residuos (nombres de otros clientes, resaltados, codigos internos tipo F3.1, notas) impide Candidato y bloquea C-EMI. RN-PT-84 para el borrador de la IA.",
  "s": "El sistema deja aprobar el 2.5 y sube el avance a 100 %, pero al verificar encuentra el residuo F3.1, deja el documento fuera de Candidato y bloquea C-EMI a la socia; retirado el residuo, la verificacion lo pasa a Candidato."
 },
 "G08": {
  "p": {
   "1": "El semaforo esta amarillo porque RN-PT-92 pinta amarillo cuando hay un hallazgo B abierto y ningun hallazgo A.",
   "2": "Se rechaza porque solo Calidad cierra hallazgos: el gerente que dirige el encargo no puede levantar las observaciones de la revision independiente.",
   "3": "Entra Carla porque ella es la revisora de calidad del encargo, el unico rol con permiso para cerrar hallazgos.",
   "4": "Carla abre el encargo para ver el hallazgo B abierto y la evidencia de la correccion disponible en el expediente.",
   "5": "Aparece el formulario de cierre porque cerrar pide descripcion de la correccion y una evidencia RI-nn, igual que el registro del hallazgo.",
   "6": "Se bloquea porque cerrar sin evidencia dejaria un hallazgo resuelto sin prueba; la practica de la firma exige constancia verificable de la correccion.",
   "7": "Se escribe la evidencia para que quien audite el expediente entienda que se corrigio y donde esta el soporte de la correccion.",
   "8": "Con la evidencia RI-06 el hallazgo se cierra y el semaforo pasa a verde porque ya no quedan hallazgos A ni B abiertos (RN-PT-92).",
   "9": "Se registra otro hallazgo para demostrar que una severidad menor no cambia el color del semaforo del encargo.",
   "10": "La severidad C es menor (forma o estilo); RN-PT-92 la considera verde porque no afecta el fondo tecnico del informe.",
   "11": "El tipo Formato clasifica el hallazgo para la bitacora de mejora continua; los tipos repetidos en tres encargos disparan la alerta RN-PT-94.",
   "12": "La evidencia RI-01 es obligatoria incluso para una C porque RN-PT-91 no distingue severidades: ningun hallazgo se guarda sin RI-nn.",
   "13": "La capa C5 se elige porque sin capa el hallazgo no recibe c\u00f3digo, sea cual sea su severidad.",
   "14": "El hallazgo C se guarda y el semaforo sigue verde porque RN-PT-92 solo lo cambia con hallazgos A (rojo) o B (amarillo)."
  },
  "q": "Cerrar un hallazgo de calidad con la persona y la evidencia correctas, y ver como cada severidad mueve el semaforo del encargo.",
  "r": "RN-PT-92: semaforo rojo con A abierto, amarillo con B sin A, verde con solo C o D. Practica de la firma: solo Calidad cierra hallazgos y con evidencia RI-nn de la correccion.",
  "s": "El sistema rechaza el cierre del gerente, exige a Calidad evidencia de la correccion antes de cerrar, recalcula el semaforo tras cada cambio (B cerrado da verde) y deja registrar un hallazgo C sin alterar el color."
 },
 "G09": {
  "p": {
   "1": "La socia abre el encargo porque C-EMI, el ultimo control antes de publicar, se aprueba desde el resumen del encargo.",
   "2": "C-EMI se aprueba porque el documento esta en Candidato, sin hallazgos A ni residuos, y la socia no es la documentadora (RN-PT-93).",
   "3": "Se rechaza porque publicar es del gerente del encargo (proceso P-14): quien aprueba la emision no es quien la entrega, por segregacion de funciones.",
   "4": "Entra el gerente porque es el rol que arma los entregables y los publica al portal del cliente.",
   "5": "Se abre el documento porque la publicacion se hace desde la pestana Documento, donde estan los entregables ya ensamblados.",
   "6": "Se publica la version 1 con SHA-256 por archivo porque RN-PT-42 y RN-PT-89 exigen huella y versionado; el cliente ya ve los entregables en su portal.",
   "7": "No se sobrescribe porque lo publicado es inmutable (RN-PT-89): una correccion exige una version 2 nueva con su propia huella y su bitacora."
  },
  "q": "Publicar la version definitiva del informe para el cliente con la aprobacion de la socia y la garantia de que nadie podra alterarla.",
  "r": "RN-PT-89 (publicado es inmutable), RN-PT-42 (SHA-256 por archivo, nunca sobrescribe, versiona), RN-PT-93 (C-EMI del socio) y proceso P-14: el gerente publica, el socio aprueba.",
  "s": "El sistema aprueba C-EMI con la socia, niega publicar a quien no es gerente, genera la version 1 con huella SHA-256 por archivo y la marca inmutable; un segundo intento no la sobrescribe, exigiria una version nueva."
 },
 "G10": {
  "p": {
   "1": "Carla abre el encargo porque el hallazgo se registra en el expediente donde ocurrio, aunque su efecto termine siendo transversal.",
   "2": "Aparece el formulario porque Calidad registra hallazgos con severidad, tipo y evidencia obligatorios en cada encargo.",
   "3": "El tipo AL-DI es la clave del caso: el sistema cuenta hallazgos por tipo para detectar patrones entre encargos (RN-PT-94).",
   "4": "La evidencia RI-07 es obligatoria por RN-PT-91; sin ella el hallazgo no existe y no cuenta para el patron de la mejora continua.",
   "5": "El hallazgo lleva su capa de revisi\u00f3n porque el requerimiento lo cita por un c\u00f3digo C{capa}-{n}: con la capa elegida nace el c\u00f3digo con que aparecer\u00e1 en la matriz de hallazgos.",
   "6": "Se guarda y el semaforo pasa a rojo porque es severidad A (RN-PT-92); con este ya son tres encargos con hallazgos AL-DI.",
   "7": "La alerta aparece porque RN-PT-94 considera que tres encargos con el mismo tipo son un defecto del proceso, no un error individual.",
   "8": "La propuesta va al 3.2 porque ese nodo (metodo) es donde el protocolo puede exigir el cotejo con la DI antes de aprobar la seccion.",
   "9": "Entra Laura porque solo Metodologia modifica la biblioteca; Calidad propone y Metodologia decide (RF-MET-08).",
   "10": "Aceptada por metodolog\u00eda, la propuesta se convierte en la versi\u00f3n 4 en aprobaci\u00f3n: todo cambio de la biblioteca pasa por las dos manos (RF-MET-08), tambi\u00e9n el que nace de un hallazgo.",
   "11": "Entra la socia porque la versi\u00f3n no rige hasta que ella la apruebe.",
   "13": "Sube a v4 con el control nuevo en el protocolo del 3.2. Los encargos activos siguen anclados a su versi\u00f3n (RN-PT-04) y los nuevos usan la v4."
  },
  "q": "Convertir un error que se repite en varios encargos en una mejora del protocolo de la biblioteca, para que no vuelva a pasar.",
  "r": "RN-PT-94: el mismo tipo de hallazgo en tres encargos genera una alerta de defecto del proceso. RF-MET-08: metodolog\u00eda prepara el cambio de la biblioteca y el socio lo aprueba. RN-PT-04: los encargos activos no cambian.",
  "s": "Al registrar el tercer hallazgo AL-DI el sistema cuenta los encargos afectados, muestra la alerta en Biblioteca - Mejora continua, permite proponer el cambio del protocolo 3.2 y, aceptado por metodolog\u00eda y aprobado por la socia, sube la versi\u00f3n de la biblioteca."
 },
 "G11": {
  "p": {
   "1": "Carla abre el encargo listo para emision porque Calidad puede ver todo el expediente para revisarlo, sin restricciones de lectura.",
   "2": "Se rechaza porque la aprobacion de la emision es la revision independiente del socio (RN-PT-93); Calidad ya opino con sus hallazgos.",
   "3": "Se va a Documento porque desde alli se publica; el intento sirve para probar el segundo control de rol de la emision.",
   "4": "Se rechaza porque publicar es del gerente del encargo (P-14): tres roles distintos revisan, aprueban y entregan el informe."
  },
  "q": "Comprobar que la revisora de calidad puede revisar todo el encargo, pero no puede aprobar la emision ni publicar el informe.",
  "r": "RN-PT-93 y segregacion de funciones del proceso (nota 10): el socio aprueba C-EMI, el gerente publica (P-14) y Calidad solo revisa y gestiona hallazgos.",
  "s": "El sistema identifica el rol de Carla y rechaza con mensaje explicito los dos intentos sin cambiar el estado del encargo; cada intento queda en la bitacora como control de segregacion de funciones."
 },
 "G12": {
  "p": {
   "1": "Carla abre el encargo porque el hallazgo A pertenece a ese expediente y alli esta la evidencia de la correccion.",
   "2": "Aparece el formulario de cierre porque cerrar exige descripcion y evidencia; no es un simple cambio de estado.",
   "3": "Se bloquea porque sin evidencia nadie podria verificar despues que la correccion ocurrio; el hallazgo seguiria abierto en la practica.",
   "4": "Se escribe la evidencia para que la bitacora explique que se corrigio y como se comprobo la correccion.",
   "5": "Con la RI-02 el hallazgo queda Cerrado a nombre de Carla y el semaforo pasa a verde (RN-PT-92): la socia ya puede aprobar C-EMI."
  },
  "q": "Cerrar el hallazgo A que bloquea la emision de SERVICIOS PRUEBA dejando prueba de que la correccion realmente existe.",
  "r": "RN-PT-92 (un A abierto bloquea C-EMI con semaforo rojo), RN-PT-91 (evidencia RI-nn obligatoria) y practica de la firma: solo Calidad cierra, con evidencia de la correccion.",
  "s": "El sistema impide cerrar sin evidencia, exige la descripcion y una RI-nn, registra el cierre a nombre de Carla con fecha y recalcula el semaforo a verde, con lo que la compuerta C-EMI deja de estar bloqueada."
 },
 "H01": {
  "p": {
   "1": "El men\u00fa tiene solo tres opciones porque el cliente no necesita cartera, biblioteca ni par\u00e1metros; lo que no ve tampoco lo puede pedir.",
   "2": "El encargo se muestra en 3 pasos porque las etapas E0 a E11 y las compuertas son lenguaje interno de la firma; al cliente le basta saber qu\u00e9 entregar, qu\u00e9 recibir\u00e1 y qu\u00e9 presentar.",
   "3": "Al abrir el paso 2 no aparecen compuertas porque RN-PT-95 impide mostrar pendientes internos; el estado de C-ARR o C-EMI no es informaci\u00f3n del cliente.",
   "4": "La petici\u00f3n forzada se rechaza porque la autorizaci\u00f3n se aplica en el servidor por rol y encargo, no solo escondiendo botones; los encargos los crea la firma."
  },
  "q": "Que Mario entienda su encargo en t\u00e9rminos simples (entregar, recibir, presentar) y tenga la certeza de que no ve ni puede hacer nada de la firma ni de otros clientes.",
  "r": "RN-PT-95: el cliente no ve borradores, hallazgos, F-C3, pendientes internos ni la biblioteca (decisi\u00f3n D2 del requerimiento); acceso por encargo con aislamiento entre clientes (SEG); los encargos los crea la firma.",
  "s": "El sistema arma un men\u00fa propio para el cliente, filtra los encargos a su empresa y su grupo, traduce etapas y compuertas a tres pasos, y rechaza en el servidor cualquier acci\u00f3n reservada a la firma aunque se fuerce desde fuera de la pantalla."
 },
 "H02": {
  "p": {
   "1": "Los KPIs resumen la cartera por color y etapa porque la socia supervisa muchos encargos y necesita ver primero el conjunto.",
   "2": "Clic en Sem\u00e1foro rojo filtra la grilla a SERVICIOS PRUEBA porque es el \u00fanico con un hallazgo A abierto; el indicador es un filtro, no solo un n\u00famero.",
   "3": "Al abrir el encargo se ve el hallazgo A que lo pone en rojo porque RN-PT-92 exige que el color tenga causa visible; cuando Calidad cierre el hallazgo, el color cambiar\u00e1 solo."
  },
  "q": "Que la socia detecte en segundos qu\u00e9 encargo de la cartera est\u00e1 en riesgo y llegue a \u00e9l sin recorrer la lista completa.",
  "r": "RN-PT-92: sem\u00e1foro rojo si hay hallazgo A abierto, amarillo si B sin A, verde si solo C o D; sem\u00e1foro del encargo de la nota 13 (holgura y atrasos); indicadores que filtran la grilla (RF-RPT).",
  "s": "El sistema calcula el color de cada encargo con los hallazgos abiertos, la holgura y los pendientes vencidos del cliente, resume la cartera en KPIs y, al pulsar uno, filtra la grilla a los encargos que lo componen; al abrir el encargo se ve el motivo del rojo."
 },
 "H03": {
  "p": {
   "1": "La pantalla de primer ingreso aparece porque la invitaci\u00f3n del 14/07 sigue vigente (72 horas); el enlace del correo solo sirve para llegar hasta aqu\u00ed.",
   "3": "La contrase\u00f1a corta se rechaza porque el requerimiento pide al menos 12 caracteres: la contrase\u00f1a es el primer factor y la crea la persona, no la firma.",
   "5": "Ahora pide registrar el segundo factor porque una contrase\u00f1a sola no basta para entrar a informaci\u00f3n financiera del cliente.",
   "6": "El c\u00f3digo equivocado se rechaza porque debe ser el que genera el tel\u00e9fono de Elena en ese momento.",
   "7": "El c\u00f3digo sale de su aplicaci\u00f3n y no de un correo: quien tuviera acceso a su buz\u00f3n tendr\u00eda la invitaci\u00f3n, pero no este c\u00f3digo. Desde ahora se pide en cada ingreso.",
   "8": "Se bloquea sin autorizar porque la Ley 1581 de 2012 exige autorizaci\u00f3n previa para tratar datos personales; la firma es responsable de los datos de los usuarios.",
   "9": "Autorizada, entra al resumen de lo que falta porque el primer d\u00eda del cliente debe decirle qu\u00e9 se espera de \u00e9l, no mostrarle un tablero vac\u00edo."
  },
  "q": "Que Elena entre por primera vez al portal con la invitaci\u00f3n vigente, pruebe su identidad con el segundo factor y autorice el tratamiento de sus datos antes de ver nada.",
  "r": "RF-IAM del requerimiento: MFA obligatorio para el cliente con TOTP o llave de acceso, contrase\u00f1as de m\u00ednimo 12 caracteres e invitaci\u00f3n de 72 horas (RN-PT-98); DAT-01: autorizaci\u00f3n de datos personales al registrarse (Ley 1581 de 2012).",
  "s": "El sistema valida que la invitaci\u00f3n est\u00e9 dentro de las 72 horas, hace que la persona cree su contrase\u00f1a (m\u00ednimo 12 caracteres), registra un segundo factor que solo ella tiene (aplicaci\u00f3n de autenticaci\u00f3n o llave de acceso) y no deja pasar sin la autorizaci\u00f3n de datos; cumplido todo, muestra el resumen \"Qu\u00e9 me falta\"."
 },
 "H04": {
  "p": {
   "1": "Elena ve Invitaci\u00f3n vencida porque el reloj est\u00e1 en el 20/07 y la invitaci\u00f3n era del 14/07: pasaron m\u00e1s de 72 horas sin usarla.",
   "2": "Entra Andr\u00e9s porque reenviar la invitaci\u00f3n es una acci\u00f3n de la firma sobre el acceso del cliente.",
   "3": "La pesta\u00f1a Formularios muestra el acceso vencido porque el estado de los usuarios del cliente se gestiona desde el encargo al que fueron invitados.",
   "4": "Reenviar genera una invitaci\u00f3n nueva v\u00e1lida 72 horas porque el enlace anterior ya no sirve; el nuevo plazo corre desde ahora."
  },
  "q": "Que una invitaci\u00f3n no usada a tiempo deje de servir y que la firma pueda ver ese estado y reenviarla sin intervenci\u00f3n t\u00e9cnica.",
  "r": "RN-PT-98: la invitaci\u00f3n es v\u00e1lida 72 horas; requerimiento RF-IAM (enlace de 72 horas) y evento de notificaci\u00f3n \"invitaci\u00f3n\" (RF-NOT).",
  "s": "El sistema compara la fecha de la invitaci\u00f3n con el reloj; pasadas 72 horas muestra Invitaci\u00f3n vencida al cliente y \"acceso vencido\" a la firma en la pesta\u00f1a Formularios, con un bot\u00f3n para reenviar que genera una invitaci\u00f3n nueva con otras 72 horas."
 },
 "H05": {
  "p": {
   "1": "\"Equipo de su empresa\" est\u00e1 en el portal del cliente porque invitar a su gente es funci\u00f3n del administrador del cliente, no de la firma.",
   "2": "Elegir Externo cambia el formulario porque un externo (asesor, revisor fiscal) tiene reglas distintas a las de un colaborador de la empresa.",
   "3": "Marcar la secci\u00f3n F2 limita lo que ver\u00e1 el invitado porque el acceso se da por encargo y por secci\u00f3n; los dem\u00e1s formularios le aparecer\u00e1n como de otra persona y los otros encargos del grupo no los ver\u00e1.",
   "4": "Se rechaza sin fecha porque RN-PT-98 hace obligatorio el vencimiento del acceso externo; solo el administrador del cliente invita, y la firma ve la invitaci\u00f3n en los accesos del encargo.",
   "5": "Con fecha, la invitaci\u00f3n sale v\u00e1lida 72 horas y el correo no lleva cifras ni adjuntos porque RN-PT-96 proh\u00edbe informaci\u00f3n confidencial en los correos."
  },
  "q": "Que el administrador del cliente reparta el trabajo del encargo entre su equipo y un asesor externo, sin crear accesos externos sin fecha de cierre.",
  "r": "Rol C-ADM (invita usuarios de su organizaci\u00f3n) y C-INV con vencimiento obligatorio (RN-PT-98); secciones asignadas a colaboradores (RF-FRM); RN-PT-96 para el correo de invitaci\u00f3n.",
  "s": "El sistema permite al C-ADM invitar por tipo (colaborador o externo), para un encargo concreto y con las secciones que elija; para el tipo externo exige fecha de vencimiento y rechaza sin ella; con fecha, env\u00eda la invitaci\u00f3n v\u00e1lida 72 horas con un correo que no lleva cifras ni adjuntos y le avisa a la firma."
 },
 "H06": {
  "p": {
   "1": "F1, F2, F3, F5 y F6 aparecen como de otro usuario porque las secciones se asignan por persona; Paula los ve listados pero no los edita.",
   "2": "La prueba de pegar un enlace existe porque esconder botones no protege; hay que demostrar que el servidor rechaza el acceso directo.",
   "3": "La URL del archivo de COMERCIAL EJEMPLO no la bloquea el navegador sino el servidor, al comprobar la organizaci\u00f3n y el encargo del insumo RI.",
   "4": "El acceso denegado (403) queda en la bit\u00e1cora de ese encargo con usuario e IP porque RN-PT-97 exige auditar toda visualizaci\u00f3n o intento; el due\u00f1o del dato debe poder verlo."
  },
  "q": "Que Paula trabaje solo en la MAT y el F4 que le asignaron y que, aun con un enlace directo, no pueda abrir archivos de otro cliente.",
  "r": "Rol C-COL (diligencia las secciones asignadas); aislamiento entre clientes en tres capas (API, RLS, almac\u00e9n por prefijo) del requerimiento SEG; RN-PT-97: todo acceso o intento queda auditado.",
  "s": "El portal muestra a Paula sus formularios editables y los dem\u00e1s como asignados a otro usuario; el servidor verifica cada archivo contra la organizaci\u00f3n y el encargo de quien lo pide, devuelve 403 y escribe el intento en la bit\u00e1cora del encargo due\u00f1o del archivo."
 },
 "H07": {
  "p": {
   "1": "Ver entregables est\u00e1 en el paso 2 porque, en el lenguaje del cliente, el paso 2 es \"recibir\": aqu\u00ed aparece lo que la firma public\u00f3.",
   "2": "El enlace vence en 15 minutos porque un enlace permanente podr\u00eda reenviarse o filtrarse; el plazo corto limita ese riesgo (RF-EXP-03).",
   "3": "La descarga queda en la bit\u00e1cora porque RN-PT-97 exige auditar qui\u00e9n descarg\u00f3 qu\u00e9 y cu\u00e1ndo; es la evidencia de entrega al cliente.",
   "4": "Adelantar 16 minutos usa el reloj de la maqueta para simular el paso del tiempo sin esperar de verdad.",
   "5": "El enlace vencido se rechaza porque la firma del enlace incluye su hora l\u00edmite; el sistema no lo acepta aunque la persona sea la misma.",
   "6": "Generar otro enlace es la salida normal: el acceso no se perdi\u00f3, solo el enlace; el nuevo vuelve a durar 15 minutos.",
   "7": "La segunda descarga tambi\u00e9n queda en la bit\u00e1cora porque cada descarga es un evento propio; la versi\u00f3n del informe es la misma e inmutable."
  },
  "q": "Que Tatiana descargue el informe publicado de forma segura, con enlaces que caducan y un registro de cada descarga.",
  "r": "RN-PT-97: toda visualizaci\u00f3n y descarga auditada (usuario, fecha, IP, objeto) y enlaces firmados de 15 minutos (RF-EXP-03); RN-PT-89: lo publicado es inmutable.",
  "s": "El sistema genera un enlace firmado con vencimiento a 15 minutos, registra cada descarga en la bit\u00e1cora del encargo y, pasado el plazo, rechaza el enlace y pide generar otro; el archivo descargado es la versi\u00f3n publicada con su huella."
 },
 "H08": {
  "p": {
   "1": "Cargar acuses est\u00e1 en el paso 3 porque, en el lenguaje del cliente, el paso 3 es \"presentar\": la presentaci\u00f3n ante la DIAN la hace el cliente, no la firma.",
   "13": "El informe local tiene su propio acuse (formato 1729) porque es una obligaci\u00f3n distinta aunque venza el mismo d\u00eda que la DI.",
   "18": "Con el \u00faltimo acuse todas las obligaciones quedan Presentadas porque ya no queda ninguna del alcance sin soporte de presentaci\u00f3n. El encargo sigue Entregado hasta que la socia lo cierre.",
   "4": "Sin el archivo no se registra porque el acuse es la prueba de la presentaci\u00f3n; el n\u00famero solo no demuestra nada.",
   "7": "La DI queda Presentada con qui\u00e9n carg\u00f3 el acuse, cu\u00e1ndo present\u00f3 y sobre qu\u00e9 versi\u00f3n: es la evidencia que la firma guarda.",
   "8": "El pa\u00eds por pa\u00eds queda Notificado sin cargar nada m\u00e1s porque la notificaci\u00f3n viaja en las casillas 37 a 44 del Formulario 120: su soporte es el mismo acuse de la declaraci\u00f3n."
  },
  "q": "Que la cliente registre, con su soporte, los acuses que la DIAN le dio por cada obligaci\u00f3n para que cada obligaci\u00f3n quede formalmente Presentada y la firma lo sepa.",
  "r": "La presentaci\u00f3n la hace el contribuyente; el estado Presentada solo nace con un acuse que tenga archivo, n\u00famero y fecha, sobre una versi\u00f3n publicada. Res. 227 art. 1.6.4.5 par. 1: quien declara notifica el pa\u00eds por pa\u00eds en las casillas 37 a 44 del Formulario 120.",
  "s": "El sistema muestra una fila por obligaci\u00f3n, pide el archivo del acuse, su n\u00famero y la fecha de presentaci\u00f3n, lee del archivo NIT, a\u00f1o y formulario y lo guarda en el expediente ligado a la versi\u00f3n publicada. La notificaci\u00f3n del pa\u00eds por pa\u00eds queda cubierta con el acuse de la declaraci\u00f3n informativa, porque va dentro de ella; al completar DI, IL e IM el encargo pasa a Presentado."
 },
 "H09": {
  "p": {
   "1": "Cartera muestra barras por etapa y vencimientos por semana porque la socia planea capacidad: cu\u00e1ntos encargos hay en cada etapa y qu\u00e9 vence pronto.",
   "2": "Adelantar 40 d\u00edas corre el worker y salen 3 recordatorios porque RN-PT-24 programa avisos a 7, 3 y 1 d\u00eda del vencimiento; al saltar el tiempo, los que correspond\u00edan se disparan.",
   "3": "Cerrar el reloj deja la cartera recalculada con la nueva fecha; el reloj es una herramienta de la maqueta para ver el efecto del tiempo.",
   "4": "Cada encargo en rojo dice su motivo: holgura negativa, cuando los d\u00edas que faltan al vencimiento ya son menos que los d\u00edas de trabajo que quedan, o pendientes del cliente con m\u00e1s de cinco d\u00edas de atraso."
  },
  "q": "Que la socia vea la carga de trabajo por etapa, los vencimientos de las pr\u00f3ximas semanas y qu\u00e9 encargos no alcanzan a terminar a tiempo.",
  "r": "Sem\u00e1foro del encargo de la nota 13: holgura = d\u00edas al vencimiento menos d\u00edas estimados de elaboraci\u00f3n restantes; rojo si la holgura es negativa o si un pendiente del cliente lleva m\u00e1s de 5 d\u00edas de atraso; recordatorios de RN-PT-24 que el worker env\u00eda al pasar la fecha.",
  "s": "El sistema dibuja barras por etapa y los vencimientos de 6 semanas; al adelantar el reloj corre el worker, que env\u00eda los recordatorios vencidos y recalcula la holgura y los pendientes vencidos del cliente; los encargos en riesgo pasan a rojo con su motivo."
 },
 "H10": {
  "p": {
   "1": "La pesta\u00f1a Sanciones de COMERCIAL EJEMPLO abre con el vencimiento del encargo porque la exposici\u00f3n se calcula sobre esa fecha y sobre las operaciones sujetas de su matriz.",
   "2": "Elegir d\u00edas h\u00e1biles cambia la cuenta porque la ley mide la extemporaneidad corta en 5 d\u00edas h\u00e1biles; con festivos de por medio la fecha calendario es distinta.",
   "3": "Con 12 d\u00edas h\u00e1biles la presentaci\u00f3n cae m\u00e1s all\u00e1 de los 5 d\u00edas, as\u00ed que aplica la tarifa B1b (0,1 % por mes o fracci\u00f3n) con su tope, y la exposici\u00f3n sale con su fuente."
  },
  "q": "Que el gerente estime cu\u00e1nto costar\u00eda presentar la declaraci\u00f3n informativa 12 d\u00edas h\u00e1biles tarde, con la tarifa y la fuente que aplican.",
  "r": "Art. 260-11 ET, sanci\u00f3n B1 de la nota 07: extemporaneidad de la DI; hasta 5 d\u00edas h\u00e1biles 0,02 % (tope 313 UVT), despu\u00e9s 0,1 % por mes o fracci\u00f3n con tope; RN-PT-22.",
  "s": "La calculadora de sanciones toma el vencimiento del encargo, cuenta el retardo en d\u00edas h\u00e1biles o calendario seg\u00fan se elija, ubica la fecha de presentaci\u00f3n, aplica la tarifa B1 que corresponde a ese retardo sobre las operaciones con vinculados (los pr\u00e9stamos por su principal) y muestra tope, resultado y norma."
 },
 "H11": {
  "p": {
   "1": "El men\u00fa del cliente tiene Entregables y Calendario porque esas son sus dos preguntas de siempre: qu\u00e9 me van a entregar y cu\u00e1ndo vence.",
   "2": "Entregables muestra uno por encargo con versi\u00f3n publicada o pendiente porque el cliente solo descarga lo publicado e inmutable (RN-PT-89); lo dem\u00e1s aparece como pendiente.",
   "3": "El calendario abre en vista Mes con las fechas de su empresa porque los vencimientos se calculan por el \u00faltimo d\u00edgito del NIT (RN-PT-20) y son distintos para cada cliente.",
   "4": "\"Verlo en el calendario\" salta al mes del pr\u00f3ximo vencimiento porque el enlace lleva la fecha del encargo; evita buscar mes por mes.",
   "5": "La vista Semana ubica el vencimiento entre d\u00edas h\u00e1biles porque los plazos se cuentan sin fines de semana ni festivos (RN-PT-22).",
   "6": "La vista D\u00eda muestra los d\u00edas h\u00e1biles que faltan porque esa es la cuenta que importa para la sanci\u00f3n por extemporaneidad, no los d\u00edas calendario.",
   "7": "La vista Lista da una fila por obligaci\u00f3n (DI, IL, IM, CbC) porque cada una tiene su fecha y su estado propios; la notificaci\u00f3n del pa\u00eds por pa\u00eds va dentro de la declaraci\u00f3n informativa y tiene su misma fecha.",
   "8": "Volver a Mis encargos cierra el recorrido porque el men\u00fa del cliente siempre regresa a su inicio; no hay m\u00e1s pantallas que esas tres."
  },
  "q": "Que Mario encuentre desde su men\u00fa qu\u00e9 le entregar\u00e1 la firma por cada encargo y cu\u00e1ndo vence cada obligaci\u00f3n ante la DIAN, sin ver nada de otros clientes.",
  "r": "Calendario legal de RN-PT-20 a RN-PT-22 (vencimientos por \u00faltimo d\u00edgito del NIT contados en d\u00edas h\u00e1biles); RN-PT-95 y aislamiento por organizaci\u00f3n del requerimiento (SEG); m\u00f3dulo EXP para los entregables publicados.",
  "s": "El sistema muestra un entregable por encargo con su versi\u00f3n publicada o pendiente, y dibuja en el calendario los vencimientos calculados para la empresa en vistas mes, semana, d\u00eda y lista; todo filtrado a los encargos de su organizaci\u00f3n y de su grupo."
 },
 "H12": {
  "p": {
   "1": "La franja ordena las fechas de menor a mayor porque el cliente debe atender primero lo que vence antes, sea el 2025, la correcci\u00f3n o la empresa del grupo.",
   "2": "La fecha de la correcci\u00f3n abre ese encargo porque el encargo de correcci\u00f3n es una entidad propia, enlazada al 2024 original, con su propia fecha acordada.",
   "3": "Cerrar devuelve al inicio porque el portal del cliente es plano: inicio y encargo, sin \u00e1rboles internos.",
   "4": "Ver entregables del 2024 muestra las versiones publicadas porque lo presentado se conserva inmutable con su huella y sigue descargable (RN-PT-89, RN-PT-97)."
  },
  "q": "Que Mario, con varios encargos de su empresa y de su grupo, vea de un vistazo qu\u00e9 vence primero y llegue a cada encargo con un clic.",
  "r": "Acceso por organizaci\u00f3n y grupo del cliente (RF-IAM y SEG: aislamiento entre clientes); vencimientos de RN-PT-20 y RN-PT-21; encargo de correcci\u00f3n enlazado al original (RF-ENC).",
  "s": "El inicio del cliente ordena los pr\u00f3ximos vencimientos de todos sus encargos (empresa y grupo) en una franja y agrupa los encargos por estado; cada fecha y cada tarjeta abren su encargo, y los a\u00f1os presentados conservan sus entregables descargables."
 },
 "H13": {
  "p": {
   "1": "El portal muestra la MAT y el F4 como suyos y el resto de Mario porque la asignaci\u00f3n por secciones define qui\u00e9n edita y qui\u00e9n env\u00eda cada formulario.",
   "2": "El F4 abre editable para Paula porque est\u00e1 asignado a ella; a Mario le aparecer\u00eda bloqueado.",
   "3": "Se pide el patrimonio l\u00edquido del a\u00f1o anterior porque el art. 118-1 compara la deuda con el patrimonio del a\u00f1o anterior, no con el del a\u00f1o corriente.",
   "4": "La relaci\u00f3n se calcula sola (0,6 a 1) porque es un campo calculado; al no pasar de 2 no hay alerta ni se exige la certificaci\u00f3n de la entidad acreedora.",
   "5": "Enviar abre la declaraci\u00f3n de veracidad porque quien env\u00eda responde por el contenido, sea administrador o colaborador.",
   "6": "El F4 queda Enviado a nombre de Paula y la firma recibe el aviso porque la declaraci\u00f3n registra a quien la marc\u00f3; Mario no tuvo que intervenir."
  },
  "q": "Que Paula, como colaboradora, complete el bloque de subcapitalizaci\u00f3n del F4 y lo env\u00ede bajo su propia declaraci\u00f3n de veracidad, sin depender del administrador.",
  "r": "Rol C-COL del requerimiento (diligencia y env\u00eda sus secciones); bloque 7 del F4 con el art. 118-1 ET: relaci\u00f3n deuda / patrimonio calculada, alerta si pasa de 2 (RN-PT-73); declaraci\u00f3n de veracidad (Ley 527).",
  "s": "El sistema deja editar solo los formularios asignados a Paula, calcula la relaci\u00f3n al escribir patrimonio y deuda, avisar\u00eda si pasara de 2 y exigir\u00eda la certificaci\u00f3n de la entidad acreedora; al enviar registra la declaraci\u00f3n a nombre de Paula."
 },
 "H14": {
  "p": {
   "1": "La MAT devuelta se abre editable para Paula porque la asignaci\u00f3n no cambia con la devoluci\u00f3n: sigue siendo suya.",
   "2": "Responder abre el hilo del campo observado porque la respuesta debe quedar junto a la observaci\u00f3n del gerente.",
   "3": "La observaci\u00f3n pasa a Respondida y el sistema pide reenviar porque la firma revisa versiones enviadas, no respuestas sueltas.",
   "4": "Enviar abre la declaraci\u00f3n de veracidad porque el reenv\u00edo es una versi\u00f3n nueva de la MAT.",
   "5": "La MAT vuelve a Enviada y la firma recibe el aviso porque el ciclo de revisi\u00f3n se reabre con la respuesta de Paula incluida."
  },
  "q": "Que la persona que diligenci\u00f3 la MAT sea quien responda la observaci\u00f3n de la firma y la reenv\u00ede, sin pasar por el administrador del cliente.",
  "r": "Observaciones por campo con hilo (RF-VAL-01) y asignaci\u00f3n de secciones por usuario (RF-FRM): la observaci\u00f3n llega a quien tiene asignado el formulario.",
  "s": "El sistema muestra la MAT devuelta con la observaci\u00f3n a Paula porque la MAT es suya, deja responder y guarda la respuesta como Respondida, y exige reenviar con declaraci\u00f3n de veracidad para que la firma vea la nueva versi\u00f3n."
 },
 "H15": {
  "p": {
   "1": "El F1 aparece bloqueado y \"lo llena Mario\" porque la asignaci\u00f3n por secciones se muestra en el portal; Paula sabe a qui\u00e9n corresponde.",
   "2": "Su F4 abre editable porque s\u00ed est\u00e1 asignado a ella; es el contraste con el F1.",
   "3": "El env\u00edo forzado del F1 se rechaza porque la regla se aplica en el servidor: solo la persona asignada env\u00eda; el intento queda en la bit\u00e1cora y el F1 sigue En diligenciamiento."
  },
  "q": "Que ni por error ni por manipulaci\u00f3n una colaboradora env\u00ede el formulario de otra persona o administre el equipo del cliente.",
  "r": "Segregaci\u00f3n dentro del cliente: C-ADM invita y administra, C-COL diligencia solo lo asignado (roles del requerimiento); autorizaci\u00f3n en el servidor por rol y recurso (RF-IAM); auditor\u00eda de intentos (RN-PT-97).",
  "s": "El sistema no muestra Mi equipo a Paula y, ante una petici\u00f3n forzada de enviar el F1 desde su sesi\u00f3n, verifica la asignaci\u00f3n del formulario en el servidor, la rechaza con el motivo y la deja en la bit\u00e1cora; el F1 no cambia de estado."
 },
 "IM01": {
  "p": {
   "1": "Aparecen los cinco bloques porque el DUR 1.2.2.2.2 define el informe maestro en cinco partes; cada una muestra que insumo necesita y si ya esta.",
   "2": "El IM-1 tiene insumo completo porque el arranque del encargo est\u00e1 aprobado, el F6 del grupo est\u00e1 aceptado (de ah\u00ed sale el organigrama), RN-PT-33 ya exigi\u00f3 la matriz \u00faltima en Vinculados y la socia aprob\u00f3 la compuerta C-AM.",
   "3": "El borrador queda en Borrador IA porque RN-PT-84 exige que una persona de la firma lo revise y acepte antes de aprobarlo.",
   "4": "Al aprobar, el sistema cuenta 1 de 5 porque el informe maestro se completa por bloques; los demas siguen pendientes de su insumo."
  },
  "q": "Redactar y aprobar el primer bloque del informe maestro, la estructura del grupo, con el insumo que la norma exige.",
  "r": "DUR 1.2.2.2.2.2 (IM-1: organigrama legal y de propiedad del grupo), RN-PT-14 (informe maestro si hay informe local y grupo multinacional), RN-PT-33 (matriz ultima y directa con soporte) y RN-PT-84.",
  "s": "La pestana Maestro y CbC arma los cinco bloques IM-1 a IM-5 con su insumo; como el IM-1 tiene matriz ultima y organigrama, permite el borrador de IA, lo deja en Borrador IA hasta que Diego lo apruebe y cuenta los aprobados."
 },
 "IM02": {
  "p": {
   "1": "La pestana muestra el IM-2 sin insumo porque falta la lista de productos que la norma pide para describir el negocio.",
   "2": "Se bloquea porque RN-PT-85 impide redactar sin insumo y el DUR exige los cinco principales productos y los que pasen del 5 % de la facturacion.",
   "3": "Trae 6 productos de la MAT porque esa es la fuente ya validada; que sumen 100 % permite calcular cuales superan el 5 % (RN-PT-46).",
   "4": "Ahora se redacta porque el insumo esta completo; queda en Borrador IA hasta que una persona lo revise y apruebe (RN-PT-84)."
  },
  "q": "Redactar la descripcion del negocio del grupo con la lista de productos que la norma exige, sin inventarla ni dejarla incompleta.",
  "r": "DUR 1.2.2.2.2.3 (IM-2): cadena de suministro de los cinco principales productos o servicios y de los que superen el 5 por ciento de la facturacion del grupo. RN-PT-85: sin insumo no se redacta.",
  "s": "El sistema bloquea el IM-2 mientras no exista la lista de productos; ofrece traerla de la MAT (ventas por producto), verifica que sumen 100 % y solo entonces genera el borrador de IA del bloque."
 },
 "IM03": {
  "p": {
   "1": "El informe maestro del a\u00f1o 2024 se present\u00f3 en ingl\u00e9s, como lo prepara el grupo. La pantalla lo dice y avisa que la DIAN puede pedir la traducci\u00f3n oficial.",
   "2": "El requerimiento se registra en el encargo del a\u00f1o al que corresponde el informe, cuando la DIAN ya lo pidi\u00f3: es un hecho, no una previsi\u00f3n.",
   "3": "El sistema cuenta 20 d\u00edas h\u00e1biles desde el 10 de julio, de lunes a viernes y sin los festivos del par\u00e1metro (RN-PT-22), y deja el vencimiento en la bit\u00e1cora."
  },
  "q": "Controlar el plazo cuando la DIAN pide la traducci\u00f3n oficial de un informe maestro que se present\u00f3 en ingl\u00e9s.",
  "r": "Reglas generales del DUR sobre documentaci\u00f3n comprobatoria (nota 04): el informe maestro puede ir en ingl\u00e9s, pero la DIAN puede pedir traducci\u00f3n oficial, que se entrega en 20 d\u00edas h\u00e1biles; RN-PT-22 define el d\u00eda h\u00e1bil.",
  "s": "El sistema muestra el idioma del informe y el aviso de la traducci\u00f3n; al registrar el requerimiento con la fecha en que la DIAN lo pidi\u00f3, calcula el vencimiento sumando 20 d\u00edas h\u00e1biles con los festivos del par\u00e1metro y lo deja en la bit\u00e1cora del encargo."
 },
 "IM04": {
  "p": {
   "1": "La pestana muestra IM-3, IM-4 e IM-5 sin insumo porque cada bloque exige un dato distinto del grupo multinacional.",
   "2": "Marcar sin intangibles es valido porque la norma pide listar los intangibles importantes; si no hay, debe quedar dicho, no vacio.",
   "3": "El motivo es obligatorio porque RN-PT-90 exige que todo No aplica lleve su justificacion, para probar la cobertura legal del informe.",
   "4": "El IM-3 se redacta porque su insumo es la declaracion con motivo; queda en Borrador IA hasta aprobarse (RN-PT-84).",
   "5": "Se bloquea porque el IM-4 necesita saber qu\u00e9 entidad cumple la funci\u00f3n central de financiaci\u00f3n del grupo; el F4 del cliente ya est\u00e1 aceptado, pero ese dato no viene ah\u00ed. RN-PT-85 no redacta sin insumo.",
   "6": "Adjuntar los EEFF consolidados cubre la primera parte del IM-5, que la norma exige como estados financieros anuales del grupo.",
   "7": "Anotar que no hay APA ni resoluciones completa el IM-5: la norma pide listarlos y, si no existen, dejarlo declarado expresamente.",
   "8": "El IM-5 se redacta porque ya tiene sus dos insumos; el IM-4 sigue bloqueado hasta que se registre la entidad que financia al grupo."
  },
  "q": "Completar los bloques IM-3, IM-4 e IM-5 del informe maestro, cada uno con el insumo que la norma pide, o con el motivo si no aplica.",
  "r": "DUR 1.2.2.2.2.4 (intangibles), 1.2.2.2.2.5 (actividades financieras: entidad con funcion central de financiacion) y 1.2.2.2.2.6 (EEFF consolidados y APA); RN-PT-85 y RN-PT-90 (No aplica con motivo).",
  "s": "El sistema deja redactar cada bloque solo cuando su insumo est\u00e1: el IM-3 con la declaraci\u00f3n de sin intangibles y su motivo, el IM-5 con los EEFF consolidados y la nota de APA; bloquea el IM-4 porque falta la entidad con la funci\u00f3n central de financiaci\u00f3n."
 },
 "IM05": {
  "p": {
   "1": "El gerente abre la pestana porque decidir como se cumple el informe maestro es una definicion de alcance del encargo.",
   "2": "Marcar un solo informe del grupo es valido porque la norma lo permite; el sistema deja de exigir la redaccion bloque por bloque.",
   "3": "Entra Diego porque adjuntar documentos al expediente es tarea del documentador, no del gerente del encargo.",
   "4": "Diego abre la pestana y encuentra el modo de informe unico ya marcado, con la accion de adjuntar habilitada.",
   "5": "El informe entra como RI-08 porque RN-PT-42 exige huella y referencia para todo archivo; con el, los cinco bloques IM-1 a IM-5 quedan cubiertos."
  },
  "q": "Cumplir la obligacion de informe maestro adjuntando el que prepara la matriz del grupo, sin redactar los bloques uno a uno.",
  "r": "DUR 1.2.2.2.2.1 (nota 04): puede presentarse un solo informe maestro del grupo. RN-PT-42: todo archivo entra al expediente con huella SHA-256 y referencia RI-nn.",
  "s": "Al marcar que el grupo presenta un solo informe maestro, el sistema cambia el modo de la pestana; cuando el documentador adjunta el informe del grupo, lo registra en el expediente (RI-08) y da por cubiertos los cinco bloques."
 },
 "M01": {
  "p": {
   "1": "El aviso aparece al abrir el F3 porque la suma 70 + 20 da 90 %; la regla se eval\u00faa con los datos guardados, no solo mientras se escribe.",
   "2": "Al corregir a 30 % el aviso desaparece porque la suma llega a 100 %; el c\u00e1lculo es inmediato, campo por campo.",
   "3": "Enviar abre la declaraci\u00f3n de veracidad; aun con el aviso habr\u00eda podido enviar porque RN-PT-46 es alerta, no bloqueo.",
   "4": "El F3 queda Enviado y la firma recibe el aviso porque la declaraci\u00f3n marcada completa el env\u00edo; el gerente lo revisar\u00e1 con la suma ya en 100 %."
  },
  "q": "Que el cliente entregue la distribuci\u00f3n de ventas por segmento del F3 coherente, sin que un aviso lo bloquee si tiene una raz\u00f3n para no llegar al 100 %.",
  "r": "RN-PT-46: las participaciones porcentuales que deben sumar 100 % (ventas por ciudad en el F1 y por segmento en el F3) generan alerta, no bloqueo (RF-VAL-04).",
  "s": "El sistema suma la columna de porcentajes de la tabla repetible al escribir y muestra el aviso con la suma actual cuando no da 100 %; permite enviar de todos modos, pero el aviso queda visible para la firma al revisar."
 },
 "M02": {
  "p": {
   "1": "El F3 abre en la secci\u00f3n de competencia porque la tabla de competidores es parte del an\u00e1lisis de mercado que alimenta el nodo 2.2 del informe local.",
   "2": "Agregar fila crea una l\u00ednea con nombre, pa\u00eds y participaci\u00f3n porque esas son las columnas definidas para F3.2.competidores en el cat\u00e1logo.",
   "3": "El competidor escrito se guarda solo porque el formulario autoguarda cada cambio; no hay bot\u00f3n Guardar por fila.",
   "4": "La segunda fila aparece vac\u00eda porque agregar no copia datos; permite registrar otro competidor distinto.",
   "5": "Quitar la fila sobrante deja una sola porque una fila vac\u00eda no aporta nada al informe y confundir\u00eda el conteo de competidores."
  },
  "q": "Que el cliente registre sus principales competidores en una tabla que crece y se reduce seg\u00fan los necesite, sin filas vac\u00edas de relleno.",
  "r": "Tipo de campo \"tabla repetible\" del cat\u00e1logo de formularios (RF-FRM del requerimiento); campo F3.2.competidores con nombre, pa\u00eds y participaci\u00f3n; pr\u00e1ctica de la maqueta: una fila vac\u00eda no se guarda como competidor.",
  "s": "El sistema agrega una fila con las columnas definidas para el campo, guarda lo escrito con autoguardado y permite quitar filas sobrantes; el conteo de competidores que alimenta el nodo 2.2 del informe refleja solo las filas con contenido."
 },
 "N01": {
  "p": {
   "1": "El bloque 7 calcula 2,5 a 1 y alerta porque 7.500 millones de deuda sobre 3.000 de patrimonio supera el l\u00edmite del art. 118-1; RN-PT-73 pide revisar la deducibilidad.",
   "2": "El env\u00edo se bloquea porque la certificaci\u00f3n de la entidad acreedora del bloque 10 es obligatoria cuando hay deuda con vinculados: es la prueba que el art. 118-1 exige para los intereses.",
   "3": "El archivo entra con RI, hash SHA-256 y antimalware OK porque RN-PT-42 y 43 versionan y verifican todo soporte antes de aceptarlo.",
   "4": "El bot\u00f3n de enviar ya abre la confirmaci\u00f3n porque el \u00fanico campo con error era la certificaci\u00f3n y qued\u00f3 cargada.",
   "5": "Se exige la declaraci\u00f3n de veracidad porque el cliente responde por las cifras de deuda y patrimonio; el F4 pasa a Enviado y la firma recibe aviso sin cifras (RN-PT-96)."
  },
  "q": "Diligenciar el F4 de financiamiento cuando la deuda con vinculados supera dos veces el patrimonio l\u00edquido y entender por qu\u00e9 se exige la certificaci\u00f3n.",
  "r": "Art. 118-1 del ET (subcapitalizaci\u00f3n, relaci\u00f3n deuda-patrimonio 2 a 1) y RN-PT-73 de la nota 13 (financiamiento con alerta); la certificaci\u00f3n es requisito del formulario F4 de la firma.",
  "s": "El sistema divide la deuda promedio con vinculados entre el patrimonio l\u00edquido y, si el cociente supera 2, muestra la alerta de subcapitalizaci\u00f3n. Como el exceso puede volver no deducibles los intereses, el bloque 10 exige la certificaci\u00f3n de la entidad acreedora antes de enviar."
 },
 "N02": {
  "p": {
   "1": "Se abre el F4 del AG 2024 porque la firma lo reactiv\u00f3 en la correcci\u00f3n de ese a\u00f1o y el cliente debe responderlo aunque no haya tenido pr\u00e9stamos.",
   "2": "Los bloques 2 a 10 desaparecen porque dependen de que exista financiamiento con vinculados; sin pr\u00e9stamos no hay montos, tasas ni certificaci\u00f3n que pedir.",
   "3": "El env\u00edo procede porque la respuesta No es un dato v\u00e1lido: RN-PT-40 bloquea formularios vac\u00edos, pero aqu\u00ed el bloque 1 est\u00e1 diligenciado.",
   "4": "La declaraci\u00f3n de veracidad se exige igual porque el cliente afirma que no hubo pr\u00e9stamos, y esa afirmaci\u00f3n tiene efectos en el informe local y el 1125."
  },
  "q": "Responder el F4 de un a\u00f1o en que no hubo pr\u00e9stamos con vinculados y enviarlo corto, sin bloques que no aplican.",
  "r": "Regla de la maqueta para el formulario F4 (cat\u00e1logo de formularios): la pregunta de control del bloque 1 gobierna la visibilidad de los bloques 2 a 10; RN-PT-40 impide aceptar formularios vac\u00edos.",
  "s": "El sistema lee la respuesta del bloque 1. Con No oculta los bloques 2 a 10 y los excluye de las validaciones; el formulario se env\u00eda solo con el bloque 1, porque una respuesta negativa es contenido v\u00e1lido, no un formulario vac\u00edo."
 },
 "N03": {
  "p": {
   "1": "Se abre el F4 porque es el formulario donde el cliente describe cada pr\u00e9stamo con vinculados: monto, plazo, garant\u00eda y tasa.",
   "2": "Aparece el campo de \u00edndice porque una tasa variable se define por su referencia (SOFR, IBR, etc.) y sin ella la tasa no est\u00e1 completa.",
   "3": "El env\u00edo se bloquea porque el \u00edndice qued\u00f3 obligatorio al responder S\u00ed; el mensaje cuenta un campo con error para que el cliente lo ubique.",
   "4": "Con SOFR el campo queda v\u00e1lido porque es un \u00edndice reconocido que permite reconstruir la tasa en cada fecha de corte para el an\u00e1lisis de comparabilidad.",
   "5": "El bot\u00f3n de enviar abre la confirmaci\u00f3n porque ya no hay campos con error en el formulario.",
   "6": "La declaraci\u00f3n de veracidad se exige porque el cliente responde por las condiciones del pr\u00e9stamo; el F4 pasa a Enviado y la firma recibe aviso sin cifras (RN-PT-96)."
  },
  "q": "Declarar una tasa variable en el F4 y comprobar que el sistema pide el \u00edndice de referencia antes de dejar enviar.",
  "r": "Regla de la maqueta para el F4 (cat\u00e1logo de formularios): la pregunta del bloque 4 abre el campo \u00edndice como obligatorio; el \u00edndice es dato de comparabilidad del financiamiento (art. 260-4 num. 1 lit. a).",
  "s": "Al responder S\u00ed en tasas especiales, el sistema muestra el campo de \u00edndice de referencia y lo marca obligatorio. Sin \u00edndice el env\u00edo se bloquea, porque una tasa variable sin referencia no se puede comparar ni reportar en el 1125; con SOFR el formulario pasa."
 },
 "NR01": {
  "p": {
   "1": "El resumen dice \"va en el F120\" junto a la fecha porque la notificaci\u00f3n no es un tr\u00e1mite aparte: son ocho casillas de la declaraci\u00f3n informativa.",
   "2": "La pesta\u00f1a explica que vence el 09/09/2026 y sin acuse aparte: planear con diciembre dejar\u00eda la notificaci\u00f3n tres meses tarde."
  },
  "q": "Saber cu\u00e1ndo vence de verdad la notificaci\u00f3n del pa\u00eds por pa\u00eds de una entidad que no presenta el informe.",
  "r": "Res. 227 art. 1.6.4.5 par. 1 y 2: quien est\u00e1 obligado a la declaraci\u00f3n informativa notifica en sus casillas 37 a 44; quien no declara, por correo en las mismas fechas de septiembre. El d\u00e9cimo d\u00eda h\u00e1bil de diciembre (Decreto 2229 de 2023, art. 1.6.1.13.2.29 num. 2) es solo para quien presenta el informe.",
  "s": "El sistema mira si la entidad presenta o solo notifica. Si notifica, le pone al pa\u00eds por pa\u00eds la misma fecha de la declaraci\u00f3n informativa y programa su flujo 45 d\u00edas antes, para que est\u00e9 listo cuando se diligencie el Formulario 120."
 },
 "NR02": {
  "p": {
   "2": "Con el rol de sustituta sigue notificando porque el rol solo no basta: falta superar el umbral de ingresos consolidados.",
   "3": "Al superar el umbral presenta el informe y la fecha se va a diciembre: es otra obligaci\u00f3n, con plazo propio.",
   "4": "El resumen ya muestra el 15/12/2026 y la bit\u00e1cora guarda el cambio: quien planea ve la fecha correcta sin tener que recordarla."
  },
  "q": "Ver qu\u00e9 pasa con la fecha del pa\u00eds por pa\u00eds cuando la entidad deja de notificar y pasa a presentar el informe.",
  "r": "DUR 1.2.2.2.3.3 (qui\u00e9n presenta, con el umbral de 81.000.000 UVT del a\u00f1o anterior) y Decreto 2229 de 2023, art. 1.6.1.13.2.29 num. 2: el informe vence el d\u00e9cimo d\u00eda h\u00e1bil de diciembre.",
  "s": "El sistema recalcula el modo con el rol y los ingresos consolidados; al pasar a Presenta cambia el vencimiento al 15/12/2026, mueve la programaci\u00f3n (ahora 30 d\u00edas antes) y lo deja en la bit\u00e1cora con la fecha anterior y la nueva."
 },
 "NR03": {
  "p": {
   "1": "Notifica por correo porque sin Formulario 120 no hay casillas 37 a 44 donde hacerlo.",
   "2": "La fecha es el 15/09/2026, la de su d\u00edgito del NIT: tampoco aqu\u00ed aplica diciembre."
  },
  "q": "Saber c\u00f3mo notifica el pa\u00eds por pa\u00eds una entidad de grupo que no presenta declaraci\u00f3n informativa.",
  "r": "Res. 227 art. 1.6.4.5 par. 2: los no obligados a la declaraci\u00f3n informativa notifican por correo a la DIAN en las mismas fechas del informe local, por d\u00edgito del NIT.",
  "s": "El sistema detecta que el encargo no tiene declaraci\u00f3n informativa, fija la notificaci\u00f3n por correo en la fecha de septiembre de ese NIT y, como soporte, pide la constancia del correo enviado en lugar de un acuse con n\u00famero de formulario."
 },
 "NR04": {
  "p": {
   "1": "La base muestra $ 7.350 millones y aclara que el pr\u00e9stamo cuenta por su principal: con los $ 95 millones de intereses la base ser\u00eda $ 5.645 millones.",
   "2": "Con 12 d\u00edas aplica el 0,1 % por mes o fracci\u00f3n sobre esa base: la socia decide con la cifra que la norma define."
  },
  "q": "Calcular la exposici\u00f3n por presentar tarde sin subestimarla cuando hay pr\u00e9stamos con vinculados.",
  "r": "ET 260-11 par\u00e1grafo 2: en los pr\u00e9stamos la base de la sanci\u00f3n es el monto del principal y no el de los intereses; literal B num. 1 para la extemporaneidad de la declaraci\u00f3n.",
  "s": "El sistema suma las operaciones con vinculados tomando, en los tipos 13 y 42, el principal en lugar de los intereses, lo dice en el r\u00f3tulo de la base y aplica sobre esa cifra la tarifa de la conducta."
 },
 "NR05": {
  "p": {
   "2": "Con 3 d\u00edas la tarifa es 0,02 % de $ 210 millones: $ 42.000, muy por debajo de 10 UVT.",
   "3": "Reducida dar\u00eda $ 21.000, pero el m\u00ednimo rige tambi\u00e9n para las sanciones reducidas: queda en 10 UVT. Aplicar la reducci\u00f3n despu\u00e9s del m\u00ednimo habr\u00eda dado 5 UVT, que la norma no permite."
  },
  "q": "Comprobar que una sanci\u00f3n peque\u00f1a, aun reducida, no queda por debajo del m\u00ednimo legal.",
  "r": "ET 639: el valor m\u00ednimo de cualquier sanci\u00f3n, incluidas las reducidas, es 10 UVT. ET 640: reducci\u00f3n seg\u00fan antecedentes.",
  "s": "El sistema calcula la tarifa, aplica la reducci\u00f3n elegida y solo al final compara con el m\u00ednimo de 10 UVT; si el resultado queda por debajo, lo sube al m\u00ednimo y lo explica."
 },
 "NR06": {
  "p": {
   "1": "En la extemporaneidad la lista solo trae las dos del art. 640: el 260-11 no reduce el presentar tarde.",
   "3": "La base es lo que la persona escribe como omitido: un porcentaje supuesto de las operaciones no es un dato.",
   "4": "Lo omitido con jurisdicci\u00f3n no cooperante lleva su propia tarifa (2,6 %); no se aplica a toda la base por el hecho de tener un vinculado en esa lista.",
   "5": "En la omisi\u00f3n s\u00ed aparece la reducci\u00f3n del 260-11 por corregir antes del pliego, y la exposici\u00f3n baja a la mitad."
  },
  "q": "Saber qu\u00e9 reducci\u00f3n cabe en cada conducta y sobre qu\u00e9 base se calcula la omisi\u00f3n de operaciones.",
  "r": "ET 260-11 literal B num. 3 y 4 (omisi\u00f3n: 1,3 % y, con jurisdicci\u00f3n no cooperante, 2,6 %, cada una con su tope) y num. 6 (reducci\u00f3n al 50 % por corregir antes del pliego, solo para los numerales 2, 3 y 4). ET 640 para las dem\u00e1s.",
  "s": "El sistema ofrece en cada conducta solo las reducciones que la norma cubre y nunca dos a la vez. En la omisi\u00f3n pide el valor omitido, separa la parte con jurisdicci\u00f3n no cooperante y aplica a cada parte su tarifa y su tope."
 },
 "NR07": {
  "p": {
   "1": "Dice Incompleta y no \"solo se declara\" porque cero no es un dato: es un dato que falta, y concluir con \u00e9l ser\u00eda afirmar algo que nadie ha verificado.",
   "3": "Con $ 4.400 millones de principal (88.355 UVT) el tipo 42 supera el tope de 45.000 UVT.",
   "4": "El tipo 42 ahora se documenta y el cambio de alcance queda escrito con aviso al gerente: el plan de trabajo y lo que se le pide al cliente cambian."
  },
  "q": "Que un pr\u00e9stamo al que le falta el principal no se confunda con un pr\u00e9stamo peque\u00f1o que no hay que documentar.",
  "r": "RN-PT-12 de la nota 13 (DUR 1.2.2.1.2): en los pr\u00e9stamos el tope se mide con el principal. Sin ese dato la regla no se puede evaluar.",
  "s": "El sistema marca la sujeci\u00f3n como incompleta mientras un pr\u00e9stamo no tenga principal. Al escribirlo recalcula; si el tipo pasa a documentarse lo deja en la bit\u00e1cora y avisa al gerente, porque cambia el alcance del informe local."
 },
 "NR08": {
  "p": {
   "1": "El resumen dice \"Sujeci\u00f3n preliminar\" porque las cifras las digit\u00f3 la firma al crear el encargo, sin soporte del cliente.",
   "3": "Junto al patrimonio aparece el aviso de que la firma hab\u00eda estimado $ 2.600 millones y el cliente reporta $ 2.900 millones: la diferencia se ve antes de decidir.",
   "4": "Al aceptar la matriz mandan los $ 2.900 millones del cliente, no el estimado, y la diferencia queda en la bit\u00e1cora.",
   "5": "Sigue preliminar porque falta aceptar el F1: con una sola de las dos fuentes no se puede dar por firme."
  },
  "q": "Distinguir la sujeci\u00f3n que la firma estima al crear el encargo de la que queda en firme con los datos del cliente.",
  "r": "RN-PT-10 y RN-PT-16 de la nota 13: la sujeci\u00f3n se calcula con patrimonio, ingresos y operaciones, y cada conclusi\u00f3n muestra su cifra. Esas cifras son del contribuyente: llegan en la matriz (hoja 10, cuadre con los estados financieros) y en el F1.",
  "s": "El sistema rotula la sujeci\u00f3n como preliminar mientras el F1 y la matriz no est\u00e9n aceptados. La matriz llega sin el dato de la firma: el cliente escribe su patrimonio y sus ingresos. Al revisarla, la firma ve la diferencia con su estimado; al aceptarla, mandan las cifras del cliente, queda escrita la diferencia y se recalcula."
 },
 "NR09": {
  "p": {
   "2": "El resumen muestra una diferencia: el principal del pr\u00e9stamo es $ 4.400 millones en el archivo y $ 1.800 millones en el encargo. El cliente la ve antes de confirmar.",
   "3": "Queda en el borrador de Mario: la firma todav\u00eda no ve el archivo y el encargo sigue con $ 1.800 millones. La firma solo ve lo que el cliente env\u00eda.",
   "5": "Con el env\u00edo manda el archivo: el principal pasa a $ 4.400 millones, el tipo 42 pasa a documentarse y el gerente recibe el aviso del cambio de alcance."
  },
  "q": "Que lo que el cliente diligenci\u00f3 en su Excel sea lo que queda en la matriz, y que se vea en qu\u00e9 difiere de lo que ten\u00eda la firma.",
  "r": "Requerimiento de formularios: la plantilla xlsx se relee y se confirma con un resumen de lo le\u00eddo. La firma solo ve lo que el cliente env\u00eda. RN-PT-12: el principal del pr\u00e9stamo decide si el tipo se documenta.",
  "s": "El sistema lee las filas del archivo, las compara con las del encargo y muestra las diferencias antes de guardar. Al confirmar quedan en el borrador del cliente. Cuando el cliente env\u00eda la MAT, las filas del archivo pasan a ser la matriz, se recalcula la sujeci\u00f3n y, si cambia el alcance del informe local, avisa al gerente."
 },
 "NR10": {
  "p": {
   "2": "En el encargo de 2024 Hong Kong queda marcado como jurisdicci\u00f3n no cooperante porque ese a\u00f1o todav\u00eda estaba en la lista.",
   "4": "En el de 2025 no se marca: el Decreto 1496 de 2024 lo retir\u00f3 desde el 1 de enero de 2025."
  },
  "q": "Aplicar a cada a\u00f1o gravable la lista de jurisdicciones no cooperantes que reg\u00eda ese a\u00f1o.",
  "r": "Decretos 1966 y 2095 de 2014 (lista vigente hasta 2024, 37 jurisdicciones) y Decreto 1496 de 2024 (25 jurisdicciones desde 2025). RN-PT-18: la lista es par\u00e1metro del a\u00f1o.",
  "s": "El sistema guarda una lista por a\u00f1o gravable y, al registrar el pa\u00eds de un vinculado, lo busca en la del a\u00f1o del encargo."
 },
 "NV-A01": {
  "p": {
   "1": "El sistema abre la ficha del encargo en su estado actual porque la suspensi\u00f3n s\u00f3lo se decide con el contexto completo a la vista: etapa, compuertas y programaciones.",
   "10": "El sistema cambia de usuario al administrador del cliente porque hay que verificar lo que ve el portal, que es la \u00fanica cara que el cliente conoce.",
   "11": "El portal muestra el encargo suspendido con el aviso de contactar a la firma porque el cliente debe enterarse sin ver detalles internos ni perder lo ya entregado (P8, RN-PT-95).",
   "2": "Aparece la lista de impacto antes de confirmar porque el principio P4 exige mostrar qu\u00e9 programaciones, tareas y accesos se van a afectar antes de cualquier marcha atr\u00e1s.",
   "3": "Se bloquea la confirmaci\u00f3n sin motivo porque el principio P3 obliga a que toda marcha atr\u00e1s quede explicada por escrito en la bit\u00e1cora del encargo.",
   "4": "El sistema suspende el encargo y conserva todo porque RN-PT-100 cambia el estado con motivo, fecha y autor, y el principio P2 proh\u00edbe borrar lo hecho.",
   "5": "Al cerrar la ficha la grilla ya muestra el estado Suspendido porque el cambio se guard\u00f3 en la misma transacci\u00f3n y no depende de refrescar la pantalla.",
   "6": "El tablero se abre para comprobar la compensaci\u00f3n porque el principio P6 exige que las tareas del encargo reflejen la suspensi\u00f3n de inmediato, no s\u00f3lo la ficha.",
   "7": "El tablero rechaza el movimiento porque las tareas de un encargo suspendido llevan la etiqueta Suspendido y no se pueden avanzar hasta que la socia reanude (RN-PT-100, P6).",
   "8": "El worker dispara flujos de otros encargos pero ninguno de EMPRESA DEMO porque sus programaciones quedaron Pausadas; el reloj avanza para probar que nada se cuela.",
   "9": "Se cierra el reloj para volver a la vista normal; la fecha simulada queda adelantada y servir\u00e1 luego para ver la holgura legal que sigue corriendo (P8)."
  },
  "q": "La socia quiere frenar el trabajo de un encargo con factura vencida a 60 d\u00edas sin perder lo avanzado ni dejar al cliente sin informaci\u00f3n.",
  "r": "RN-PT-100 (encargo Suspendido por el socio) con los principios P3 motivo obligatorio, P6 compensar flujos y tareas en la misma transacci\u00f3n y P8 lo legal sigue corriendo.",
  "s": "El sistema exige motivo, cambia el encargo a Suspendido, pausa las programaciones, bloquea el tablero y muestra el aviso en el portal, sin borrar nada; el vencimiento legal sigue visible porque la DIAN no espera."
 },
 "NV-A02": {
  "q": "El cliente pag\u00f3 cinco meses despu\u00e9s y la socia quiere reanudar. Antes necesita saber qu\u00e9 plazos legales se pasaron mientras el encargo estuvo quieto.",
  "s": "Antes de reanudar, el sistema muestra las obligaciones que vencieron durante la suspensi\u00f3n, con los d\u00edas de retraso y la exposici\u00f3n estimada por extemporaneidad, y exige que la socia deje escrita su decisi\u00f3n. Luego el encargo vuelve a la etapa en que estaba. Las programaciones que vencieron no se disparan solas: se deciden una por una y no se duplican tareas. En la cabecera queda el aviso de lo que ya venci\u00f3.",
  "r": "RN-PT-101 (reanudar vuelve a la etapa previa), principio P8 (lo legal sigue corriendo y el sistema muestra la exposici\u00f3n), P10 (nada se dispara en r\u00e1faga) y ET 260-11 para la extemporaneidad [Verificar con asesor].",
  "p": {
   "1": "El encargo abre en Suspendido, con el bot\u00f3n de reanudar para la socia.",
   "2": "Antes de reanudar, el sistema muestra las obligaciones ya vencidas con sus d\u00edas de retraso y su exposici\u00f3n porque suspender no detuvo el calendario de la DIAN (P8).",
   "3": "Sin la decisi\u00f3n escrita no se reanuda porque retomar un encargo con plazos vencidos es una decisi\u00f3n de la socia que debe quedar en la bit\u00e1cora.",
   "4": "Con la decisi\u00f3n, el encargo vuelve a la etapa en que estaba (Insumos del cliente) y lo que venci\u00f3 queda en espera.",
   "5": "Las programaciones vencidas aparecen en una lista y ninguna se dispar\u00f3 sola porque P10 proh\u00edbe la r\u00e1faga: se decide una por una.",
   "6": "Al disparar la vencida se crea una sola tarea, y la cabecera conserva el aviso de las obligaciones ya vencidas: se presentar\u00e1n extempor\u00e1neas."
  }
 },
 "NV-A03": {
  "p": {
   "1": "La ficha abre en la etapa de elaboraci\u00f3n para que la socia vea cu\u00e1nto se avanz\u00f3: ese dato quedar\u00e1 congelado como soporte de lo facturable tras cancelar.",
   "2": "Aparece la lista de impacto antes de confirmar porque el principio P4 exige mostrar programaciones, tareas abiertas y las invitaciones que solo daban acceso a este encargo; las del otro encargo del cliente se conservan.",
   "3": "El sistema cancela con motivo y anuncia los 30 d\u00edas de deshacer porque RN-PT-102 exige motivo y RN-PT-103 fija esa ventana para corregir una cancelaci\u00f3n errada.",
   "4": "Al cerrar la ficha la grilla muestra Cancelado porque el cambio y sus compensaciones se guardaron juntos en la misma transacci\u00f3n (principio P6).",
   "5": "Las tarjetas aparecen en Cancelada y no desaparecen porque el principio P2 proh\u00edbe borrar: las tareas se cierran con ese estado y conservan su historial.",
   "6": "El sistema cambia al administrador del cliente porque hay que comprobar que el portal refleja la cancelaci\u00f3n y que s\u00f3lo quedan descargables los entregables ya publicados.",
   "7": "El portal muestra el encargo cancelado y conserva lo ya entregado porque solo se revocan las invitaciones de este encargo (P6) pero los archivos se guardan por el t\u00e9rmino de conservaci\u00f3n de la nota 06."
  },
  "q": "La socia quiere cancelar un encargo que el cliente ya no quiere, cerrando todo lo pendiente y dejando el avance como base para facturar lo ejecutado.",
  "r": "RN-PT-102 (encargo Cancelado por el socio con motivo y confirmaci\u00f3n) y los principios P2 nada se borra, P4 impacto visible antes de confirmar y P6 compensar sin hu\u00e9rfanos.",
  "s": "El sistema lista programaciones, tareas e invitaciones que se afectar\u00e1n, exige motivo, cierra las tareas como Cancelada, detiene flujos y revoca solo las invitaciones que daban acceso a este encargo, todo en una sola transacci\u00f3n; conserva archivos y avance por etapa."
 },
 "NV-A04": {
  "p": {
   "1": "La ficha abre en Cancelado con el motivo y la fecha porque el principio P2 conserva el registro y el sistema necesita esa fecha para contar los 30 d\u00edas.",
   "2": "El sistema deshace la cancelaci\u00f3n y pide revisar las programaciones porque RN-PT-103 restaura el estado previo y el principio P10 las deja Pausadas para evitar disparos en r\u00e1faga.",
   "3": "Se vuelve a pulsar Cancelar para montar la variante del l\u00edmite: el sistema muestra otra vez la lista de impacto (P4) como en cualquier cancelaci\u00f3n.",
   "4": "El sistema cancela de nuevo con motivo y recuerda la ventana de 30 d\u00edas porque RN-PT-102 y RN-PT-103 aplican igual en cada cancelaci\u00f3n, sin importar cu\u00e1ntas veces ocurra.",
   "5": "Al adelantar 31 d\u00edas el worker env\u00eda recordatorios de vencimiento de otros encargos porque RN-PT-24 sigue corriendo: lo legal no se detiene por una cancelaci\u00f3n (P8).",
   "6": "Se cierra el reloj para volver a la ficha con la fecha simulada ya 31 d\u00edas adelante, que es lo que el sistema comparar\u00e1 contra la fecha de cancelaci\u00f3n.",
   "7": "El sistema bloquea el deshacer y ofrece clonar porque RN-PT-103 limita la reversa a 30 d\u00edas; despu\u00e9s, lo cancelado queda como historia y el trabajo nuevo nace en otro encargo."
  },
  "q": "La socia quiere deshacer una cancelaci\u00f3n hecha sobre el encargo equivocado y volver al estado previo sin recrear nada; luego se prueba el l\u00edmite de tiempo.",
  "r": "RN-PT-103: un encargo Cancelado vuelve a su estado previo si han pasado menos de 30 d\u00edas; despu\u00e9s s\u00f3lo se puede clonar en un encargo nuevo. Principio P10 al reanudar.",
  "s": "El sistema restaura el estado previo, reabre las tareas y deja las programaciones Pausadas para revisarlas una por una; las invitaciones revocadas no reviven solas. Pasados 30 d\u00edas bloquea el deshacer y ofrece clonar."
 },
 "NV-A05": {
  "q": "El cliente informa que ya no pertenece a un grupo multinacional, as\u00ed que el informe maestro deja de aplicarle. La firma necesita sacarlo del alcance con un soporte que se pueda mostrar.",
  "s": "El soporte lo carga el cliente desde su portal y entra al expediente con su RI. El gerente pide el No aplica eligiendo ese archivo y escribiendo el motivo; sin soporte no se pide. La socia aprueba: solo cambia esa obligaci\u00f3n, su programaci\u00f3n se cancela y sus tareas se cierran. Revertir exige motivo y deja la programaci\u00f3n pausada para revisar. Si el informe maestro lo prepara la casa matriz, la obligaci\u00f3n no desaparece: se cumple adjuntando el del grupo.",
  "r": "RN-PT-108 (No aplica de una obligaci\u00f3n con soporte y aprobaci\u00f3n del socio), RN-PT-14 (el informe maestro aplica al obligado a informe local que pertenece a un grupo multinacional) [Verificar con asesor] y P3 (toda marcha atr\u00e1s lleva motivo).",
  "p": {
   "1": "El portal abre la secci\u00f3n Archivos para la firma porque el soporte es un documento del cliente.",
   "2": "Se abre la carga de un documento de soporte: cartas y certificados entran por el portal, no por fuera del sistema.",
   "3": "El certificado queda en el expediente con su RI porque el No aplica se va a apoyar en un archivo que cualquiera pueda abrir despu\u00e9s.",
   "4": "Entra el gerente porque es quien pide sacar la obligaci\u00f3n del alcance.",
   "5": "La ficha muestra las obligaciones del encargo con el bot\u00f3n No aplica en cada una.",
   "6": "El sistema explica el impacto y advierte que, si el maestro lo prepara la casa matriz, la obligaci\u00f3n sigue y se cumple adjuntando el informe del grupo.",
   "7": "Sin soporte no se pide porque RN-PT-108 no admite un No aplica de palabra.",
   "8": "Con el archivo del expediente elegido, el pedido va a la socia.",
   "9": "Entra la socia porque reducir el alcance es decisi\u00f3n del socio.",
   "10": "La ficha muestra el pedido con su soporte.",
   "11": "Al aprobar, solo el informe maestro pasa a No aplica; su programaci\u00f3n se cancela y la DI y el informe local no cambian.",
   "12": "Revertir abre una ventana de motivo porque es una marcha atr\u00e1s.",
   "13": "Sin motivo no se revierte (P3).",
   "14": "Con el motivo, el informe maestro vuelve a Pendiente y su programaci\u00f3n queda pausada para que alguien la revise antes de reactivarla."
  }
 },
 "NV-A06": {
  "p": {
   "1": "La ficha abre en Presentado con los acuses cargados porque s\u00f3lo un encargo con todo presentado se puede cerrar y entregar; antes corresponder\u00eda cancelar.",
   "2": "El sistema muestra el contenido del paquete antes de confirmar porque el principio P4 exige ver qu\u00e9 se entrega: entregables, acuses y bit\u00e1cora, nunca borradores ni hallazgos (RN-PT-95).",
   "3": "Al confirmar, el expediente se genera y el encargo queda Cerrado sin botones de reapertura porque el principio P5 congela lo presentado; la socia fija la fecha en que termina el acceso del cliente al portal.",
   "4": "Al adelantar 31 d\u00edas el worker env\u00eda recordatorios de otros encargos porque RN-PT-24 sigue aplicando a la cartera; el encargo cerrado ya no genera nada.",
   "5": "Al cerrar el reloj el acceso del cliente aparece vencido porque la fecha fijada ya pas\u00f3; el expediente entregado sigue en su poder y la bit\u00e1cora de descargas en la firma."
  },
  "q": "La socia quiere cerrar el encargo de un cliente que cambia de firma, entregarle su expediente completo y fijar cu\u00e1ndo pierde el acceso al portal.",
  "r": "Principios P2 nada se borra y P5 lo presentado no se toca; RN-PT-97 auditor\u00eda de descargas. El fin del acceso del cliente que se retira lo fija la socia al cerrar; el requerimiento no trae una regla numerada para ese plazo.",
  "s": "El sistema arma el paquete con entregables publicados, acuses y bit\u00e1cora de descargas, excluye los papeles de trabajo internos, deja el encargo Cerrado s\u00f3lo para consulta y vence el acceso del cliente en la fecha fijada."
 },
 "NV-B01": {
  "p": {
   "1": "La lista de formularios abre con el F2 en Aceptado porque la reapertura parte de un formulario cerrado; los dem\u00e1s no se tocan.",
   "2": "Aparece la lista de impacto porque el principio P4 exige mostrar qu\u00e9 quedar\u00e1 Desactualizado (matriz, rango, nodos, paquete DI) antes de reabrir un insumo del que dependen c\u00e1lculos.",
   "3": "Se bloquea sin motivo porque el principio P3 exige explicar la reapertura; el cliente leer\u00e1 ese motivo en el portal al recibir el F2 devuelto.",
   "4": "El F2 vuelve a Devuelto y lo dependiente queda Desactualizado porque RN-PT-104 abre el formulario y RN-PT-81 propaga el cambio; C-ARR pasa a Requiere re-aprobaci\u00f3n por tocar un insumo esencial."
  },
  "q": "El gerente quiere reabrir un F2 ya aceptado porque el contrato de pr\u00e9stamo cambi\u00f3, viendo antes qu\u00e9 c\u00e1lculos y entregables se ver\u00e1n afectados.",
  "r": "RN-PT-104 (formulario Aceptado vuelve a Devuelto por el gerente, con motivo) y RN-PT-81: cambiar un dato can\u00f3nico pone en Desactualizado nodos, rango y paquete DI; principio P4.",
  "s": "El sistema lista el impacto (fila de la matriz, rango del pr\u00e9stamo, nodos 3.x, paquete DI), exige motivo, devuelve el F2 al cliente conservando la versi\u00f3n aceptada y deja C-ARR en Requiere re-aprobaci\u00f3n porque cambia un insumo esencial."
 },
 "NV-B02": {
  "p": {
   "1": "La ficha abre en An\u00e1lisis con C-ARR Aprobada porque la reversa se hace desde el encargo que avanz\u00f3 indebidamente, con la compuerta a la vista.",
   "2": "Aparece la lista de impacto porque el principio P4 exige mostrar qu\u00e9 tareas volver\u00e1n atr\u00e1s y qu\u00e9 trabajo de la etapa siguiente quedar\u00e1 marcado antes de confirmar.",
   "3": "Se bloquea la reversa sin motivo porque el principio P3 exige explicar toda marcha atr\u00e1s; una compuerta es una decisi\u00f3n del socio y su reversa tambi\u00e9n.",
   "4": "El sistema devuelve C-ARR a Pendiente y conserva la aprobaci\u00f3n original porque RN-PT-105 crea un contra-asiento (P2) en lugar de borrar; las tareas salen por Devuelto (RN-PT-110).",
   "5": "La compuerta se ve en Pendiente con el historial de aprobaci\u00f3n y reversa porque la bit\u00e1cora muestra ambos movimientos con autor, fecha y motivo."
  },
  "q": "La socia quiere revertir la aprobaci\u00f3n de C-ARR que dio al encargo equivocado, sin borrar el registro de la aprobaci\u00f3n original ni perder trabajo posterior.",
  "r": "RN-PT-105 (compuerta Aprobada vuelve a Pendiente por el socio) y RN-PT-110 (las tareas retroceden y el flujo sale por Devuelto); principio P9 quien puede devolverse.",
  "s": "El sistema exige motivo, crea un registro de reversa sin tocar la aprobaci\u00f3n original, devuelve C-ARR a Pendiente, regresa las tareas a Validaci\u00f3n (C-ARR) y marca el trabajo hecho en la etapa siguiente."
 },
 "NV-B03": {
  "p": {
   "1": "El encargo abre con C-EMI Aprobada y sin publicar porque este es el momento cr\u00edtico: la aprobaci\u00f3n existe pero el informe todav\u00eda se puede detener.",
   "2": "Se abre el formulario de hallazgo porque Calidad registra lo que encuentra en el sistema, no por correo: as\u00ed la compuerta puede reaccionar.",
   "3": "La severidad A se elige porque es la que bloquea la emisi\u00f3n; RN-PT-92 define que un A abierto pone el sem\u00e1foro en rojo.",
   "4": "El tipo AL-DI clasifica el error de c\u00e1lculo como inconsistencia entre an\u00e1lisis y declaraci\u00f3n, lo que RN-PT-87 considera motivo de bloqueo de C-EMI.",
   "5": "Se exige elegir la evidencia RI-07 porque RN-PT-91 no guarda hallazgos sin referencia de evidencia: todo hallazgo debe poder rastrearse al expediente.",
   "6": "El hallazgo lleva su capa de revisi\u00f3n porque el requerimiento lo cita por un c\u00f3digo C{capa}-{n}: con la capa elegida nace el c\u00f3digo con que aparecer\u00e1 en la matriz de hallazgos.",
   "7": "Al guardar, C-EMI vuelve sola a Pendiente y el sem\u00e1foro pasa a rojo porque RN-PT-105 se dispara autom\u00e1ticamente con un hallazgo A posterior a la aprobaci\u00f3n; la aprobaci\u00f3n original queda en el historial.",
   "8": "El sistema cambia al gerente para probar que el bloqueo no depende de qui\u00e9n mira: el estado de la compuerta manda sobre cualquier rol.",
   "9": "El documento abre con la marca de agua BORRADOR de nuevo porque RN-PT-89 la exige en todo lo no aprobado, y la compuerta ya no est\u00e1 aprobada.",
   "10": "Se bloquea Publicar porque falta la aprobaci\u00f3n C-EMI del socio: el hallazgo A la revirti\u00f3 y RN-PT-87 impide emitir mientras exista un A abierto."
  },
  "q": "La revisora de calidad quiere registrar un hallazgo A encontrado despu\u00e9s de aprobada la emisi\u00f3n y evitar que el informe se publique con el error.",
  "r": "RN-PT-105 aplicada de forma autom\u00e1tica (compuerta Aprobada vuelve a Pendiente), RN-PT-91 hallazgo con evidencia RI-nn, RN-PT-92 sem\u00e1foro rojo con A abierto y RN-PT-87 bloquea C-EMI con hallazgo A.",
  "s": "El sistema exige severidad, capa, tipo y evidencia para guardar el hallazgo; al ser A, devuelve C-EMI a Pendiente con el motivo, pone el sem\u00e1foro en rojo, avisa a la socia y bloquea el bot\u00f3n Publicar del gerente."
 },
 "NV-B04": {
  "q": "El cliente encontr\u00f3 un error en el informe ya publicado. Hay que corregirlo sin tocar la versi\u00f3n que ya se entreg\u00f3.",
  "s": "El sistema no deja editar la versi\u00f3n publicada: abre la versi\u00f3n 2 con motivo y devuelve la aprobaci\u00f3n de la socia a Pendiente. No deja aprobar una versi\u00f3n 2 igual a la 1: exige que algo cambie, que la secci\u00f3n corregida se apruebe y el documento se verifique de nuevo, que calidad revise la correcci\u00f3n y que la socia apruebe otra vez. Al publicar, la 1 queda Reemplazada y descargable.",
  "r": "RN-PT-106: lo publicado es inmutable y una correcci\u00f3n sale en versi\u00f3n nueva con motivo; RN-PT-86 verificaci\u00f3n cruzada; RN-PT-93 segregaci\u00f3n entre quien corrige, quien revisa y quien aprueba.",
  "p": {
   "1": "El documento abre en Publicado porque el error apareci\u00f3 despu\u00e9s de entregar la versi\u00f3n 1.",
   "2": "Se pide una versi\u00f3n nueva porque la publicada no se puede editar: su huella ya est\u00e1 en manos del cliente.",
   "3": "Sin motivo no se abre porque toda versi\u00f3n nueva explica por qu\u00e9 existe (P3).",
   "4": "Con el motivo se abre la versi\u00f3n 2 y la cabecera avisa que a\u00fan no tiene ninguna correcci\u00f3n.",
   "5": "Entra la socia para comprobar un control: \u00bfse puede aprobar la versi\u00f3n 2 tal como est\u00e1?",
   "6": "La ficha muestra la compuerta de emisi\u00f3n en Pendiente.",
   "7": "El sistema bloquea la aprobaci\u00f3n porque la versi\u00f3n 2 es id\u00e9ntica a la 1: cambiar el n\u00famero no es corregir.",
   "8": "Entra el documentador porque el error est\u00e1 en una secci\u00f3n del informe, que es su trabajo.",
   "9": "El documento abre con sus secciones porque la correcci\u00f3n se hace en la secci\u00f3n que tiene el error.",
   "10": "Se elige la secci\u00f3n 3.2, la que se\u00f1al\u00f3 el cliente.",
   "11": "Se abre el editor de esa secci\u00f3n.",
   "12": "Al guardar, la secci\u00f3n vuelve a revisi\u00f3n y el documento deja de estar verificado porque su contenido cambi\u00f3.",
   "13": "La secci\u00f3n corregida se aprueba porque solo las secciones aprobadas entran al documento final.",
   "14": "El documento se verifica de nuevo contra la matriz porque RN-PT-86 exige la verificaci\u00f3n sobre el texto definitivo.",
   "15": "Entra calidad porque quien corrigi\u00f3 no puede revisar su propia correcci\u00f3n (RN-PT-93).",
   "16": "La ficha avisa que la versi\u00f3n 2 est\u00e1 corregida y espera la revisi\u00f3n de calidad.",
   "17": "El sistema muestra qu\u00e9 cambi\u00f3 frente a la versi\u00f3n 1 porque calidad revisa la diferencia.",
   "18": "Con la conclusi\u00f3n escrita la correcci\u00f3n queda revisada y el sistema deja emitida la ronda de revisi\u00f3n de calidad de la versi\u00f3n 2: la emisi\u00f3n exige una revisi\u00f3n vigente y la de la versi\u00f3n 1 ya no lo era.",
   "19": "Entra la socia porque ahora s\u00ed hay algo que aprobar.",
   "20": "La compuerta de emisi\u00f3n ya no tiene pendientes.",
   "21": "La socia aprueba la emisi\u00f3n de la versi\u00f3n 2.",
   "22": "Entra el gerente porque publicar es su paso.",
   "23": "El documento muestra el bot\u00f3n de publicar.",
   "24": "La versi\u00f3n 2 se publica y la 1 queda Reemplazada con su huella intacta.",
   "25": "Entra el cliente para ver qu\u00e9 recibe.",
   "26": "Los entregables muestran la versi\u00f3n 2 vigente y la 1 Reemplazada, todav\u00eda descargable, porque el cliente puede necesitar demostrar qu\u00e9 ten\u00eda en cada fecha."
  }
 },
 "NV-B05": {
  "q": "Despu\u00e9s de presentar la declaraci\u00f3n informativa se descubre que falt\u00f3 una operaci\u00f3n. Hay que corregirla sin tocar lo presentado y saber cu\u00e1nto cuesta.",
  "s": "El sistema crea un encargo de correcci\u00f3n enlazado y deja intacto el original. El documentador agrega la operaci\u00f3n omitida y el sistema calcula la sanci\u00f3n sobre ese valor, con la reducci\u00f3n del 50 % por corregir antes del pliego. El XML se genera con concepto 2 (reemplazo). La socia aprueba, el gerente publica y la declaraci\u00f3n original pasa a Corregida solo cuando el cliente carga el acuse de la correcci\u00f3n.",
  "r": "RN-PT-107 (corregir lo presentado con un encargo enlazado), ET 260-11 literal B numerales 3, 4 y 6 (omisi\u00f3n de operaciones y reducci\u00f3n del 50 %) y Resoluci\u00f3n 227 (concepto 2: reemplazo) [Verificar con asesor].",
  "p": {
   "1": "El encargo abre en Presentado porque la correcci\u00f3n solo existe para lo que ya se present\u00f3.",
   "2": "El sistema explica c\u00f3mo se sanciona y qu\u00e9 recorre la correcci\u00f3n antes de crearla porque la socia decide sabiendo el costo y el camino (P4).",
   "3": "Se crea el encargo de correcci\u00f3n enlazado y el original sigue Presentado porque lo presentado no se toca (P5): la correcci\u00f3n vive en su propio encargo.",
   "4": "Entra el documentador porque la correcci\u00f3n empieza en la matriz.",
   "5": "La matriz de la correcci\u00f3n trae las operaciones del original y avisa que falta agregar la omitida.",
   "6": "Se agrega una fila porque la operaci\u00f3n omitida no estaba en lo presentado.",
   "7": "Al escribir el monto el sistema calcula la sanci\u00f3n sobre lo omitido, ya con la reducci\u00f3n del 50 %, porque la base es el valor de la operaci\u00f3n que falt\u00f3, no un porcentaje supuesto.",
   "9": "El paquete se genera con concepto 2 porque el XML de una correcci\u00f3n reemplaza al presentado, no se suma a \u00e9l.",
   "10": "Entra la socia porque la correcci\u00f3n tambi\u00e9n pasa por la compuerta de emisi\u00f3n.",
   "11": "La ficha muestra la emisi\u00f3n lista para aprobar.",
   "12": "La socia aprueba porque el sistema comprob\u00f3 que la correcci\u00f3n cambia algo y que el XML de reemplazo est\u00e1 generado.",
   "13": "Entra el gerente porque publicar es su paso.",
   "14": "La ficha de la correcci\u00f3n muestra el bot\u00f3n de publicar.",
   "15": "Al publicar, el cliente ya puede presentar la correcci\u00f3n.",
   "16": "Entra el cliente porque la declaraci\u00f3n la presenta \u00e9l y el acuse lo carga \u00e9l.",
   "17": "El portal muestra la correcci\u00f3n como un encargo m\u00e1s, con su paso de acuses.",
   "18": "Se abre la carga del acuse de la DI.",
   "19": "Se elige el archivo del acuse porque el sistema valida NIT, a\u00f1o y formulario contra el encargo.",
   "20": "El n\u00famero del formulario queda como referencia del acuse.",
   "21": "La fecha de presentaci\u00f3n se escribe porque queda en el registro.",
   "22": "Con el acuse cargado la correcci\u00f3n queda Presentada y la declaraci\u00f3n original pasa a Corregida: nadie en la firma marca la presentaci\u00f3n a mano.",
   "8": "La operaci\u00f3n omitida es un egreso: Diego responde la casilla 66 con el dato del cliente, porque el sistema no asume que fue deducible."
  }
 },
 "NV-B06": {
  "p": {
   "1": "La ficha abre en Presentado porque la calculadora de correcci\u00f3n s\u00f3lo aplica a un IL ya presentado; el momento procesal define la tarifa.",
   "2": "El sistema muestra 1 % del valor de las operaciones que se corrigen con tope 5.000 UVT porque la correcci\u00f3n voluntaria cae en el 260-11 A7 primera parte [Verificar con asesor]; el tope se calcula con la UVT de la sanci\u00f3n que traen los Par\u00e1metros, que no siempre es la del a\u00f1o gravable [Verificar con asesor].",
   "3": "Al cambiar a despu\u00e9s de requerimiento la tarifa sube a 4 % con tope 20.000 UVT porque el 260-11 A7 castiga m\u00e1s la correcci\u00f3n provocada por la DIAN [Verificar con asesor].",
   "4": "Se bloquea la correcci\u00f3n porque, seg\u00fan la nota 07 del requerimiento, tras la liquidaci\u00f3n oficial o la resoluci\u00f3n sanci\u00f3n ya no procede corregir; el sistema lo dice con la fuente y la marca Verificar."
  },
  "q": "La socia quiere saber cu\u00e1nto cuesta corregir el informe local presentado seg\u00fan el momento en que se corrige, y cu\u00e1ndo la correcci\u00f3n ya no procede.",
  "r": "RN-PT-107 y ET 260-11 literal A7: correcci\u00f3n que cambia m\u00e9todo, precio, comparabilidad o rango paga 1 % con tope 5.000 UVT; tras requerimiento o pliego 4 % con tope 20.000 UVT [Verificar con asesor].",
  "s": "El sistema calcula la sanci\u00f3n seg\u00fan el momento elegido (voluntaria o despu\u00e9s de requerimiento) con la UVT de la sanci\u00f3n de los Par\u00e1metros, muestra el tope y bloquea la correcci\u00f3n cuando ya hubo liquidaci\u00f3n oficial o resoluci\u00f3n sanci\u00f3n."
 },
 "NV-B07": {
  "p": {
   "1": "El an\u00e1lisis abre con los comparables y la tabla del rango porque aceptar o rechazar un comparable cambia la mediana y hay que verlo en el mismo lugar.",
   "2": "Se abre la ventana de rechazo con campo de motivo porque RN-PT-65 exige que todo comparable rechazado conserve la raz\u00f3n para defenderla ante la DIAN.",
   "3": "La mediana cambia al confirmar porque el rango intercuartil se recalcula con los comparables aceptados (RN-PT-67) y los nodos que lo usan pasan a Desactualizado (RN-PT-81).",
   "4": "Aparece la opci\u00f3n Restaurar en el comparable rechazado porque RN-PT-109 prev\u00e9 el camino de vuelta sin crear un comparable nuevo ni borrar el rechazo.",
   "5": "Se bloquea la restauraci\u00f3n sin motivo porque el principio P3 exige explicar la marcha atr\u00e1s: el historial debe decir por qu\u00e9 el rechazo fue equivocado.",
   "6": "Al cerrar la ventana el comparable sigue rechazado porque no se confirm\u00f3 nada; el sistema no cambia estados a medias (transacci\u00f3n completa o ninguna).",
   "7": "Se vuelve a abrir la ventana de restaurar porque el intento anterior no dej\u00f3 rastro de cambio; la operaci\u00f3n empieza limpia otra vez.",
   "8": "El rango vuelve al valor original porque el comparable regresa al conjunto aceptado y el c\u00e1lculo del DUR es determinista (RN-PT-67); los dos movimientos quedan en el historial (P2)."
  },
  "q": "El documentador quiere restaurar un comparable que rechaz\u00f3 por un motivo equivocado, recuperando el rango original y dejando los dos movimientos en el historial.",
  "r": "RN-PT-109 (comparable Rechazado vuelve a Aceptado por el documentador, con motivo) y RN-PT-65: cada comparable guarda fuente, fecha y motivo de rechazo; RN-PT-81 marca Desactualizado lo que dependa del rango.",
  "s": "El sistema recalcula el rango al rechazar, exige motivo para restaurar, bloquea la restauraci\u00f3n sin \u00e9l y devuelve el rango a su valor original; cada movimiento queda en el historial y los nodos que usan el rango se marcan para revisar."
 },
 "NV-B08": {
  "p": {
   "1": "El tablero abre con las columnas del flujo porque la devoluci\u00f3n se hace donde est\u00e1 la tarea, y el sistema distingue avanzar de retroceder.",
   "2": "Al arrastrar hacia atr\u00e1s el tablero no mueve la tarjeta porque, mientras el flujo corre, devolver es una salida del flujo con motivo y no un movimiento libre; el intento queda en la bit\u00e1cora.",
   "3": "Se abre la tarjeta porque la salida Devuelto del flujo est\u00e1 en la tarea, junto al diagrama que muestra en qu\u00e9 etapa va.",
   "4": "Devolver a la etapa anterior pide motivo porque RN-PT-110 trata el retroceso como marcha atr\u00e1s, distinta de avanzar, que no requiere explicaci\u00f3n.",
   "5": "Se bloquea la devoluci\u00f3n sin motivo porque el principio P3 exige que quede escrito por qu\u00e9 el trabajo no sirvi\u00f3; el responsable debe saber qu\u00e9 corregir.",
   "6": "El sistema devuelve la tarea, saca el flujo por Devuelto y avisa al responsable porque RN-PT-110 une tablero y flujo, y el aviso evita que la devoluci\u00f3n pase inadvertida.",
   "7": "El sistema cambia al administrador del cliente para probar que el l\u00edmite de rol se aplica aunque el cliente no vea el tablero en su portal.",
   "8": "La petici\u00f3n forzada se rechaza porque RN-PT-110 reserva el retroceso al gerente y RN-PT-95 impide al cliente operar el tablero: la validaci\u00f3n est\u00e1 en el servidor, no s\u00f3lo en la pantalla."
  },
  "q": "El gerente quiere devolver una tarea a la etapa anterior porque el borrador se hizo con el rango viejo, dejando claro el motivo y avisando al responsable.",
  "r": "RN-PT-110: una tarea vuelve a la etapa anterior s\u00f3lo por el gerente, con motivo, por la salida Devuelto del flujo BPMN; la tarjeta no se arrastra hacia atr\u00e1s. RN-PT-95: el cliente no opera el tablero.",
  "s": "El sistema no mueve la tarjeta que se arrastra hacia atr\u00e1s; ofrece la devoluci\u00f3n dentro de la tarea, pide motivo, la bloquea sin \u00e9l, registra la devoluci\u00f3n, saca el flujo por Devuelto y avisa al responsable; rechaza cualquier intento del cliente de mover tarjetas."
 },
 "NV-C01": {
  "p": {
   "1": "La secci\u00f3n Archivos del cliente abre porque el Excel de la matriz ya lo adjunt\u00f3 el cliente: la firma lo importa a la matriz y queda ligado al encargo con su RI-nn y su huella (RN-PT-42).",
   "2": "Se abre el selector de archivo porque toda carga pasa por el importador, que valida antes de escribir una sola fila.",
   "3": "El importador propone el mapeo por encabezado y luego rechaza el archivo porque falta Tax ID, columna obligatoria por RN-PT-31; nada queda cargado a medias por la transacci\u00f3n \u00fanica."
  },
  "q": "El documentador quiere importar la matriz aunque el cliente cambi\u00f3 el orden de las columnas, y enterarse de inmediato si falta una columna obligatoria.",
  "r": "RN-PT-31: todo vinculado del exterior necesita Tax ID, pa\u00eds y ciudad. La maqueta comprueba el Tax ID, por eso esa columna es obligatoria; principio P6 y regla inviolable 4: la carga es una transacci\u00f3n completa o ninguna.",
  "s": "El sistema reconoce las columnas por su encabezado y propone un mapeo en vez de cargar por posici\u00f3n; al faltar Tax ID rechaza el archivo completo con la lista de lo que falta, sin dejar filas a medio cargar."
 },
 "NV-C02": {
  "p": {
   "1": "La secci\u00f3n Archivos del cliente abre porque el Excel de la matriz ya lo adjunt\u00f3 el cliente: la firma lo importa y la importaci\u00f3n queda trazada en el expediente.",
   "2": "Se abre el selector porque el importador revisa el archivo antes de escribir cualquier fila en la matriz.",
   "3": "Aparece la vista previa de c\u00f3mo se ley\u00f3 cada valor porque 1,234,567.89 puede ser miles o millones seg\u00fan el pa\u00eds; RN-PT-51 obliga a sospechar errores de escala.",
   "4": "Al cerrar sin confirmar no se carga nada porque la importaci\u00f3n s\u00f3lo se ejecuta tras la confirmaci\u00f3n expl\u00edcita del formato; la vista previa no escribe datos.",
   "5": "Se vuelve a abrir el selector porque el intento anterior no dej\u00f3 ning\u00fan estado intermedio: el archivo se eval\u00faa de nuevo desde cero.",
   "6": "La misma vista previa aparece porque la detecci\u00f3n es determinista: el mismo archivo produce la misma lectura propuesta y la misma pregunta.",
   "7": "Al confirmar el formato se importan las cinco filas con los valores correctos porque la conversi\u00f3n qued\u00f3 autorizada por una persona y trazada en la bit\u00e1cora."
  },
  "q": "El documentador quiere que una matriz con separadores de Estados Unidos se lea correctamente, confirmando c\u00f3mo interpret\u00f3 el sistema cada valor antes de cargarla.",
  "r": "RN-PT-51 extendida (posible error de escala x1.000) y pr\u00e1ctica de la firma: el sistema nunca convierte n\u00fameros en silencio cuando el formato es ambiguo; pide confirmaci\u00f3n humana.",
  "s": "El sistema detecta el formato ambiguo, muestra una vista previa de cinco filas con la lectura propuesta, no carga nada hasta que el documentador confirme el formato y s\u00f3lo entonces importa con separadores colombianos."
 },
 "NV-C03": {
  "q": "Mario, administrador del cliente, necesita saber por qu\u00e9 tres de sus archivos no entraron, y la firma necesita enterarse sin que nadie los use por error.",
  "s": "El sistema analiza cada archivo cuando el cliente lo carga desde su portal: rechaza el PDF protegido porque no se puede leer, pone en cuarentena el que trae firma EICAR y rechaza el de cero bytes. Ninguno entra al expediente; el motivo queda en la lista del cliente y el mismo aviso le llega a la firma con el nombre de quien carg\u00f3.",
  "r": "RN-PT-43: el archivo con malware va a cuarentena con aviso; RN-PT-42: todo archivo recibe huella SHA-256, que no sirve sobre cero bytes ni sobre contenido cifrado; los insumos los carga el cliente por su portal, no la firma en su nombre.",
  "p": {
   "1": "El portal abre la secci\u00f3n Archivos para la firma porque los insumos los carga quien los tiene, el cliente, y no alguien de la firma en su nombre.",
   "2": "Se abre el selector porque toda carga pasa por el analizador de archivos antes de guardarse como soporte.",
   "3": "El PDF protegido se rechaza porque el sistema no puede leerlo ni extraer cifras: un soporte que nadie puede abrir no sirve como evidencia ante la DIAN.",
   "4": "El aviso se cierra y el archivo queda en la lista de Mario como rechazado con su motivo porque el principio P2 conserva el intento aunque no entre al expediente.",
   "5": "Se abre el selector de nuevo porque cada archivo se eval\u00faa por separado: el rechazo anterior no afecta al siguiente.",
   "6": "El archivo con firma EICAR entra en cuarentena, no al expediente, porque RN-PT-43 exige aislar el malware y avisar.",
   "7": "El aviso se cierra y el archivo queda marcado En cuarentena porque el cliente debe saber que lo que envi\u00f3 no lleg\u00f3 a manos de nadie.",
   "8": "Se abre el selector otra vez para el tercer archivo; la cuarentena del anterior no bloquea la pantalla porque cada carga es independiente.",
   "9": "El archivo de cero bytes se rechaza porque no tiene contenido que respaldar: la huella SHA-256 de RN-PT-42 no identificar\u00eda ning\u00fan documento real.",
   "10": "Los tres quedan en la lista de Mario con su motivo y ninguno en Cargado porque el principio P2 registra lo que pas\u00f3 y la solicitud del anexo sigue pendiente para \u00e9l.",
   "11": "Entra el gerente porque el aviso de un archivo que no entr\u00f3 tambi\u00e9n es de la firma: sin \u00e9l, la firma seguir\u00eda esperando un insumo que el cliente cree entregado.",
   "12": "La secci\u00f3n Archivos del cliente muestra los tres avisos con el nombre de quien los carg\u00f3 porque la firma solo lee lo que lleg\u00f3: no puede subir ni reemplazar archivos del cliente."
  }
 },
 "NV-C04": {
  "q": "Mario quiere cargar los estados financieros firmados sin temor a duplicarlos, y poder reemplazarlos si sali\u00f3 una versi\u00f3n corregida.",
  "s": "El sistema calcula la huella de cada archivo que el cliente carga: si es la misma, lo reconoce como duplicado y no agrega nada; si el nombre es el mismo pero el contenido cambi\u00f3, lo guarda como versi\u00f3n nueva y deja la anterior Reemplazada y consultable.",
  "r": "RN-PT-42: cada soporte se identifica por su huella SHA-256 y su RI-nn; principio P7 de idempotencia (lo mismo dos veces no duplica) y P2 (la versi\u00f3n anterior no se borra).",
  "p": {
   "1": "El portal abre la secci\u00f3n Archivos para la firma porque los EEFF los carga el cliente, que es quien los firma.",
   "2": "Se abre el selector porque la carga pasa por el c\u00e1lculo de huella antes de guardarse.",
   "3": "El archivo se carga con su RI-nn y su huella SHA-256 porque RN-PT-42 identifica cada soporte por contenido, no por nombre.",
   "4": "El aviso se cierra y el archivo aparece Cargado porque la carga qued\u00f3 completa y trazada.",
   "5": "Se abre el selector para la segunda carga; el sistema a\u00fan no sabe que ser\u00e1 el mismo archivo hasta calcular su huella.",
   "6": "El sistema detecta la misma huella y no agrega nada porque el mismo contenido no se almacena dos veces (idempotencia, P7).",
   "7": "El aviso se cierra sin cambios en el expediente porque el duplicado no cre\u00f3 ning\u00fan registro nuevo; solo qued\u00f3 el intento a la vista.",
   "8": "Se abre el selector para la tercera carga: mismo nombre, contenido distinto.",
   "9": "El sistema lo guarda como versi\u00f3n nueva y marca la anterior como Reemplazada porque la huella cambi\u00f3: es otro documento aunque se llame igual.",
   "10": "La lista muestra las cargas con su estado porque el principio P2 conserva la versi\u00f3n anterior consultable: quien calcul\u00f3 con ella puede ver qu\u00e9 cambi\u00f3."
  }
 },
 "NV-C05": {
  "q": "Mario carg\u00f3 por error los estados financieros del a\u00f1o anterior; el gerente tiene que decidir si sirven y dejar constancia.",
  "s": "El sistema lee el periodo del documento que carga el cliente, ve que no es el a\u00f1o gravable del encargo y lo deja con alerta en vez de aceptarlo. Al cliente le dice que la firma decide; a la firma le llega el aviso y solo puede aceptarlo con una observaci\u00f3n firmada.",
  "r": "RN-PT-40 (C-ARR exige insumos del a\u00f1o gravable) y principio P3: aceptar algo fuera de regla exige dejar por escrito qui\u00e9n lo decidi\u00f3 y por qu\u00e9. El cliente carga; la firma decide.",
  "p": {
   "1": "El portal abre la secci\u00f3n Archivos para la firma porque los EEFF los carga el cliente.",
   "2": "Se abre el selector porque toda carga pasa por la lectura del archivo antes de guardarse.",
   "3": "El archivo queda con alerta de periodo porque el documento es de 2024 y el encargo es del AG 2025: un balance de otro a\u00f1o no soporta las cifras de este.",
   "4": "El aviso se cierra y la alerta queda en la lista de Mario porque \u00e9l no puede aceptarse a s\u00ed mismo un archivo fuera de regla: esa decisi\u00f3n es de la firma.",
   "5": "Entra el gerente porque a la firma le llega el mismo aviso y es quien decide.",
   "6": "La secci\u00f3n Archivos del cliente muestra el archivo con alerta y qui\u00e9n lo carg\u00f3 porque la decisi\u00f3n se toma sabiendo de d\u00f3nde vino.",
   "7": "Se abre la ventana de aceptaci\u00f3n porque la excepci\u00f3n no se concede con un clic: hay que explicarla.",
   "8": "Sin observaci\u00f3n no se acepta porque el principio P3 exige que toda excepci\u00f3n quede escrita y firmada por quien la concede.",
   "9": "Con la observaci\u00f3n el archivo queda aceptado y la bit\u00e1cora guarda qui\u00e9n lo acept\u00f3 y por qu\u00e9, para que el revisor de calidad lo vea al llegar a C-ARR."
  }
 },
 "NV-C06": {
  "q": "La matriz del cliente viene en d\u00f3lares pero marcada como pesos. El documentador necesita convertirla dejando claro con qu\u00e9 tasa y de d\u00f3nde sali\u00f3.",
  "s": "El sistema compara la suma de las operaciones con los ingresos de los EEFF y alerta por el orden de magnitud. No trae una tasa propia: quien importa escribe la tasa, su fuente y su fecha; sin eso no convierte. La conversi\u00f3n queda escrita en cada fila con la tasa, la fuente, la fecha y qui\u00e9n la escribi\u00f3. El criterio de conversi\u00f3n (tasa de cada operaci\u00f3n, promedio o de cierre) est\u00e1 por definir con la firma.",
  "r": "Control de coherencia de la matriz frente a los EEFF (RN-PT-51) y principio de trazabilidad: ning\u00fan n\u00famero entra sin su origen. El criterio de conversi\u00f3n de moneda no est\u00e1 en el requerimiento [Verificar con asesor].",
  "p": {
   "1": "La secci\u00f3n Archivos del cliente abre porque el Excel de la matriz ya lo adjunt\u00f3 el cliente; la firma lo importa a la matriz.",
   "2": "Se abre el selector de los Excel de matriz adjuntos.",
   "3": "El sistema alerta porque las operaciones suman miles de veces menos que los ingresos: parece estar en d\u00f3lares.",
   "4": "Sin tasa no convierte porque el sistema no trae una tasa de cambio propia ni aprobada por nadie.",
   "5": "La tasa la escribe quien importa porque es una decisi\u00f3n de la firma, no un dato del sistema.",
   "6": "La fecha de la tasa se exige porque una tasa sin fecha no se puede comprobar.",
   "7": "Con la fuente escrita, las filas se convierten y cada una guarda la tasa, la fuente, la fecha y qui\u00e9n la escribi\u00f3."
  }
 },
 "NV-C07": {
  "p": {
   "1": "La secci\u00f3n Archivos del cliente abre porque el Excel que adjunt\u00f3 el cliente se valida contra los EEFF del mismo encargo en el momento de importarlo.",
   "2": "Se abre el selector porque la validaci\u00f3n V2 de RN-PT-48 corre durante la importaci\u00f3n, no despu\u00e9s.",
   "3": "La carga se acepta pero la matriz queda sin validar porque un descuadre del 12 % contra tolerancia del 1 % abre una observaci\u00f3n: el dato puede ser leg\u00edtimo, pero hay que explicarlo antes de aprobar.",
   "4": "Se bloquea cerrar la observaci\u00f3n sin explicaci\u00f3n porque el principio P3 exige motivo: cerrar sin texto equivaldr\u00eda a esconder la diferencia ante la DIAN.",
   "5": "Con la explicaci\u00f3n la observaci\u00f3n se cierra y la matriz vuelve a quedar validada porque la diferencia qued\u00f3 justificada por una persona y trazada con autor y fecha."
  },
  "q": "El documentador quiere saber si las operaciones con vinculados de la matriz son coherentes con los estados financieros, y que la diferencia no pase inadvertida a la compuerta.",
  "r": "RN-PT-48 (V2): totales de la matriz contra los EEFF con tolerancia configurable, alerta con celda; regla de la maqueta [PROPUESTA] en NV-C07: la observaci\u00f3n abierta deja la matriz sin validar hasta explicarla.",
  "s": "El sistema permite la carga pero abre una observaci\u00f3n con la diferencia del 12 % frente a la tolerancia del 1 %, deja la matriz sin validar mientras siga abierta y s\u00f3lo la deja cerrar con una explicaci\u00f3n escrita que queda en la bit\u00e1cora."
 },
 "NV-C08": {
  "p": {
   "1": "La secci\u00f3n Archivos del cliente abre porque los vinculados llegan en el Excel de la matriz que adjunt\u00f3 el cliente y se validan al importarlo.",
   "2": "Se abre el selector porque la validaci\u00f3n V1 de integridad (RN-PT-47) corre sobre el archivo antes de escribir en la ficha de vinculados.",
   "3": "El sistema se\u00f1ala el duplicado por Tax ID y el DV errado porque RN-PT-47 proh\u00edbe vinculados repetidos y RN-PT-30 valida el d\u00edgito con el algoritmo de la DIAN; el nombre no cuenta como criterio.",
   "4": "Al unir, las operaciones pasan al registro que queda y el original se conserva como unido porque el principio P2 proh\u00edbe borrar: la trazabilidad del 1125 exige saber de d\u00f3nde vino cada fila."
  },
  "q": "El gerente quiere unir dos registros que son el mismo vinculado y corregir un NIT con d\u00edgito de verificaci\u00f3n errado, sin perder las operaciones de ninguno.",
  "r": "RN-PT-30: NIT con d\u00edgito de verificaci\u00f3n v\u00e1lido (m\u00f3dulo 11 de la DIAN); RN-PT-47 (V1): sin duplicados de vinculado; RN-PT-31: identificaci\u00f3n del exterior por Tax ID. Principio P2 al unir.",
  "s": "El sistema propone unir por coincidencia de Tax ID, nunca por parecido del nombre, pasa las operaciones de los dos al que queda conservando el registro original como unido, y rechaza el DV errado calculando el correcto."
 },
 "NV-C09": {
  "p": {
   "1": "La secci\u00f3n Archivos del cliente abre porque el Excel que adjunt\u00f3 el cliente se importa y se valida desde all\u00ed, con el resultado ligado al archivo.",
   "2": "Se abre el selector porque la validaci\u00f3n V1 corre durante la importaci\u00f3n y antes de que la matriz se use en c\u00e1lculos.",
   "3": "Aparecen dos filas con error A porque RN-PT-47 exige montos positivos y el periodo de la operaci\u00f3n debe ser el AG 2025: ambos defectos har\u00edan rechazar el 1125 en la DIAN.",
   "4": "El aviso se cierra pero los errores siguen marcados porque el estado de la matriz depende de los datos, no de haber le\u00eddo el aviso.",
   "5": "La matriz muestra los errores en la celda exacta porque la validaci\u00f3n guarda fila y columna de cada defecto, como en el caso D03, para corregir sin buscar a ciegas."
  },
  "q": "El documentador quiere que la matriz rechace operaciones fechadas fuera del a\u00f1o gravable y montos negativos, se\u00f1alando la celda exacta para corregirla.",
  "r": "RN-PT-47 (V1): montos mayores que cero y tipos v\u00e1lidos, bloquea; RN-PT-31 y el formato 1125 exigen operaciones del periodo declarado; un error A impide avanzar la matriz.",
  "s": "El sistema valida fila por fila, marca como error A la fecha de 2026 en un encargo AG 2025 y el valor negativo, muestra la celda exacta de cada error y no deja aprobar la matriz mientras existan errores A."
 },
 "NV-C10": {
  "q": "Mario diligenci\u00f3 la matriz en una plantilla vieja; quiere saber por qu\u00e9 no entra en vez de recibir datos mal le\u00eddos.",
  "s": "El sistema lee la versi\u00f3n de la plantilla antes que las filas: como es la versi\u00f3n 1 y la vigente es otra, no lee ninguna fila, deja el archivo como rechazado con el motivo y le indica al cliente descargar la plantilla actual.",
  "r": "RN-PT-51 (la matriz se valida contra la plantilla vigente) y principio de todo o nada en las importaciones: un archivo con estructura distinta no se lee a medias.",
  "p": {
   "1": "El portal abre la secci\u00f3n Archivos para la firma porque la plantilla la diligencia y la carga el cliente.",
   "2": "Se abre el selector porque la carga pasa por la revisi\u00f3n de estructura antes de leerse.",
   "3": "El sistema detecta la versi\u00f3n 1 y no lee ninguna fila porque las columnas cambiaron entre versiones: leerla a medias pondr\u00eda montos en la columna equivocada."
  }
 },
 "NV-C11": {
  "p": {
   "1": "La pantalla de formularios abre porque el insumo est\u00e1 ligado a la solicitud de anexo del encargo y desde all\u00ed se marca como de otra entidad.",
   "2": "El selector de destino permite elegir cualquier encargo para probar la frontera: la validaci\u00f3n real ocurre al intentar mover, en el servidor.",
   "3": "Se bloquea el movimiento porque INDUSTRIAS MUESTRA es otro cliente: la regla inviolable 1 impide que un documento cruce entre clientes aunque la misma firma los atienda.",
   "4": "Al elegir la entidad del grupo el destino es v\u00e1lido porque comparte cliente o grupo con el origen; RN-PT-34 exige que cada archivo quede con su entidad correcta.",
   "5": "El archivo pasa al encargo ENC-25-010 con su RI-nn y su huella, y el origen lo muestra como Movido porque el principio P2 conserva la trazabilidad de d\u00f3nde estuvo."
  },
  "q": "El gerente quiere mover un insumo que el cliente carg\u00f3 en la entidad equivocada del grupo al encargo correcto, sin pedirlo de nuevo al cliente y sin que cruce a otro cliente.",
  "r": "Regla inviolable 1 de ECOREX (aislamiento por tenant y por cliente), RN-PT-34 unidad de entidad y principio P2: el origen conserva el registro como Movido, no borrado.",
  "s": "El sistema s\u00f3lo ofrece como destino encargos de entidades del mismo cliente o grupo, bloquea cualquier otro cliente, mueve el archivo con su RI-nn y su huella al encargo correcto y deja en el origen una marca de Movido con fecha y autor."
 },
 "NV-D01": {
  "p": {
   "1": "El sistema cambia al administrador del cliente porque la prueba empieza en el portal: el env\u00edo de formularios es una acci\u00f3n del cliente.",
   "2": "El F3 abre en diligenciamiento con su bot\u00f3n Enviar porque la prueba necesita un formulario listo para enviar a la firma.",
   "3": "Aparece la declaraci\u00f3n de veracidad porque enviar un formulario a la firma compromete al cliente con su contenido; es un paso previo obligatorio en el portal.",
   "4": "El segundo clic llega al servidor pero el F3 queda Enviado una sola vez porque el principio P7 reconoce la repetici\u00f3n y no crea otro env\u00edo ni otro aviso.",
   "5": "La consola t\u00e9cnica muestra una sola transici\u00f3n a Enviado porque la segunda petici\u00f3n fue descartada antes de tocar el estado o la bit\u00e1cora.",
   "6": "El sistema cambia a la socia porque la segunda parte prueba la misma idempotencia en una compuerta, acci\u00f3n reservada a su rol.",
   "7": "El encargo abre con C-ARR Pendiente porque hace falta una compuerta aprobable para disparar el doble clic.",
   "8": "El segundo clic recibe el aviso de que ya fue aprobada porque la compuerta s\u00f3lo puede pasar a Aprobada una vez; la repetici\u00f3n no genera error ni segunda aprobaci\u00f3n (P7).",
   "9": "La consola muestra una sola entrada en la bit\u00e1cora porque el registro de auditor\u00eda se escribe en la misma transacci\u00f3n que la aprobaci\u00f3n, y \u00e9sta ocurri\u00f3 una vez."
  },
  "q": "Cualquier usuario quiere que un doble clic o una red lenta no env\u00ede un formulario ni apruebe una compuerta dos veces, y que la bit\u00e1cora tenga una sola entrada.",
  "r": "Principio P7 idempotencia: repetir una acci\u00f3n produce un solo efecto; regla inviolable 8 de ECOREX (concurrencia optimista) y pr\u00e1ctica de la firma de deshabilitar el bot\u00f3n mientras procesa.",
  "s": "El sistema acepta la primera petici\u00f3n, reconoce la segunda como repetida por su llave y la ignora sin error; el estado cambia una sola vez, la bit\u00e1cora registra una entrada y se env\u00eda un solo aviso."
 },
 "NV-D02": {
  "p": {
   "1": "El documento abre con sus secciones y la versi\u00f3n de cada una porque la detecci\u00f3n de conflictos se apoya en esa versi\u00f3n guardada al abrir.",
   "2": "Al elegir la secci\u00f3n el sistema anota qu\u00e9 versi\u00f3n ten\u00eda al abrirla; con eso comparar\u00e1 al guardar.",
   "3": "El editor abre con el texto actual porque el documentador trabaja sobre la \u00faltima versi\u00f3n conocida, sin bloquear a los dem\u00e1s (bloqueo optimista, no pesimista).",
   "4": "El guardado del gerente desde otro equipo sube la versi\u00f3n de la secci\u00f3n porque lleg\u00f3 primero y no hab\u00eda conflicto con la versi\u00f3n que \u00e9l ten\u00eda.",
   "5": "El editor del documentador sigue abierto con su texto porque el sistema no interrumpe a quien escribe; el conflicto se detecta al guardar, no antes.",
   "6": "Al guardar aparece el conflicto con las dos versiones porque la versi\u00f3n de la secci\u00f3n ya no coincide con la que el documentador abri\u00f3: la regla inviolable 8 impide pisar lo del gerente."
  },
  "q": "El documentador quiere no pisar el trabajo de un compa\u00f1ero cuando los dos editan la misma secci\u00f3n del documento al mismo tiempo.",
  "r": "Regla inviolable 8 de ECOREX: concurrencia optimista con versi\u00f3n de fila en tareas y flujos; principio P2 nada se borra: la versi\u00f3n guardada primero no se sobrescribe.",
  "s": "El sistema guarda la versi\u00f3n del gerente, detecta al guardar la del documentador que la secci\u00f3n cambi\u00f3 desde que la abri\u00f3 y muestra el conflicto con las dos versiones para comparar; no sobrescribe nada en silencio."
 },
 "NV-D03": {
  "p": {
   "1": "El encargo abre mostrando a Diego como documentador porque desde all\u00ed se accede al retiro con la carga del usuario a la vista.",
   "2": "Se abre la pantalla de retiro con la carga del usuario porque la socia debe ver cu\u00e1ntas tareas y encargos dependen de \u00e9l antes de decidir (P4).",
   "3": "Se bloquea desactivar sin reasignar porque el principio P6 proh\u00edbe dejar tareas y encargos sin responsable: un usuario inactivo no puede seguir siendo due\u00f1o de nada.",
   "5": "Se bloquea porque Carla revisa la calidad de esos mismos encargos: si adem\u00e1s los documentara, revisar\u00eda su propio trabajo y el control de calidad dejar\u00eda de ser independiente.",
   "7": "Al elegir al gerente, el sistema reasigna 15 tareas y 13 encargos y desactiva al usuario porque todo ocurre en una sola transacci\u00f3n; los borradores pasan con su historial (P2)."
  },
  "q": "La socia quiere retirar a un documentador que sale de la firma sin dejar tareas ni encargos hu\u00e9rfanos, y cortarle el acceso de inmediato.",
  "r": "Principio P6 compensar sin hu\u00e9rfanos y pr\u00e1ctica de control interno de la firma: no se desactiva un usuario con carga asignada sin reasignarla antes, en la misma operaci\u00f3n. Segregaci\u00f3n de funciones: quien documenta no puede ser quien revisa la calidad ni quien aprueba la emisi\u00f3n del mismo encargo (RN-PT-93).",
  "s": "El sistema cuenta las tareas, encargos y borradores del usuario, bloquea la desactivaci\u00f3n mientras tengan due\u00f1o saliente, reasigna todo en bloque al gerente elegido con su historial y quita el acceso en la misma transacci\u00f3n. Antes de reasignar comprueba que quien recibe la carga no sea la revisora de calidad ni la socia de esos mismos encargos."
 },
 "NV-D04": {
  "p": {
   "1": "La pantalla de accesos del cliente abre con Mario como \u00fanico C-ADM porque la transferencia se gestiona desde la lista de personas del portal.",
   "2": "Se bloquea revocar primero porque el cliente quedar\u00eda sin administrador: la regla de la firma exige que siempre exista un C-ADM que responda por los formularios.",
   "3": "Al transferir, Paula queda como C-ADM y Mario pierde el acceso porque la transferencia y la revocaci\u00f3n van juntas; lo que Mario envi\u00f3 sigue a su nombre en la bit\u00e1cora (P2)."
  },
  "q": "El gerente quiere pasar el rol de administradora del cliente a otra persona cuando la actual renuncia, sin que el cliente quede ni un momento sin administrador.",
  "r": "Pr\u00e1ctica de control interno extendida del caso H05: nunca hay un cliente sin C-ADM; RN-PT-98 acceso externo con vencimiento; las invitaciones son de la empresa y conservan qui\u00e9n las hizo.",
  "s": "El sistema bloquea revocar a la administradora actual mientras sea la \u00fanica, exige transferir primero el rol, deja vigentes las invitaciones que ella hizo con su autor\u00eda en la bit\u00e1cora y le quita el acceso al completar la transferencia."
 },
 "NV-D05": {
  "p": {
   "1": "El paso 3 del portal no ofrece cargar acuses porque el orden del encargo es emitir, publicar, presentar y luego dejar el acuse; la pantalla sigue ese orden.",
   "2": "La petici\u00f3n forzada se bloquea diciendo qu\u00e9 falta y qui\u00e9n lo tiene porque la validaci\u00f3n vive en el servidor, no en que el bot\u00f3n est\u00e9 o no a la vista.",
   "6": "Publicar se bloquea porque sin C-EMI aprobada por la socia no existe un informe emitido que la firma pueda entregar al cliente.",
   "9": "El tablero rechaza el arrastre porque Presentado no es una opini\u00f3n de quien mueve la tarjeta: solo se llega con el acuse que carga el cliente."
  },
  "q": "La firma quiere que ni el cliente ni el gerente puedan adelantarse a pasos que todav\u00eda no tocan: cargar acuses antes de publicar, publicar sin la aprobaci\u00f3n de la socia o dar por presentado un encargo moviendo la tarjeta.",
  "r": "Compuerta C-EMI como condici\u00f3n previa de la publicaci\u00f3n (RN-PT-93 la aprueba el socio); el acuse solo existe despu\u00e9s de publicar y presentar; la columna Presentado se alcanza con el acuse, no arrastrando; principio P9: cada paso tiene su rol autorizado.",
  "s": "El sistema oculta en el portal la carga de acuses antes de la publicaci\u00f3n, rechaza la petici\u00f3n si llega forzada diciendo qu\u00e9 falta y qui\u00e9n lo tiene, bloquea al gerente Publicar mientras C-EMI no est\u00e9 aprobada y rechaza el arrastre de la tarjeta a Presentado."
 },
 "NV-D06": {
  "p": {
   "1": "El encargo abre con el hallazgo Abierto porque la prueba necesita un hallazgo en un encargo que document\u00f3 la misma persona que ahora es de Calidad.",
   "2": "Se bloquea el cierre porque RN-PT-93 proh\u00edbe que quien document\u00f3 el encargo sea su revisor de calidad: el sistema compara a quien intenta cerrar con el documentador del encargo y registra el intento."
  },
  "q": "La firma quiere que nadie revise ni apruebe lo que hizo \u00e9l mismo, aunque esa persona haya cambiado de rol y ahora sea de Calidad.",
  "r": "RN-PT-93: el documentador no puede ser calidad del mismo encargo y el socio que aprueba C-EMI es distinto del documentador; principio P9 segregaci\u00f3n de funciones.",
  "s": "El sistema compara a quien intenta cerrar el hallazgo con el documentador del encargo, bloquea el cierre por segregaci\u00f3n, deja el hallazgo Abierto y registra el intento en la bit\u00e1cora."
 },
 "NV-D07": {
  "q": "Mario deja el formulario a medio llenar y se va. No quiere perder lo que escribi\u00f3 ni que el formulario se env\u00ede incompleto.",
  "s": "La sesi\u00f3n vence a los 15 minutos de inactividad. El autoguardado ya hab\u00eda conservado lo escrito, as\u00ed que cuando Mario vuelve, a los 40 minutos, entra de nuevo y encuentra el dato donde lo dej\u00f3. El formulario sigue en diligenciamiento: vencer la sesi\u00f3n no lo env\u00eda.",
  "r": "Requisito de seguridad del portal: la sesi\u00f3n expira a los 15 minutos de inactividad; requisito de formularios: autoguardado mientras se diligencia. Ninguno de los dos es opcional.",
  "p": {
   "1": "El F3 abre desde el portal de Mario.",
   "2": "El dato queda escrito y el autoguardado lo conserva aunque Mario no pulse Guardar.",
   "3": "A los 15 minutos sin actividad la sesi\u00f3n vence porque as\u00ed lo exige el requisito de seguridad del portal.",
   "4": "El aviso se cierra y el portal queda sin sesi\u00f3n.",
   "5": "Mario vuelve a los 40 minutos y entra de nuevo: no hubo sesi\u00f3n abierta en ese tiempo.",
   "6": "Al abrir el F3 el dato est\u00e1 ah\u00ed porque el autoguardado lo hab\u00eda conservado, y el formulario sigue en diligenciamiento."
  }
 },
 "NV-D08": {
  "p": {
   "1": "La pantalla de formularios abre porque la observaci\u00f3n se hace sobre un campo concreto del formulario, no sobre el encargo.",
   "10": "El sistema cambia al gerente porque revisar la respuesta y decidir si el dato qued\u00f3 bien es tarea de la firma.",
   "11": "La pantalla de formularios abre con la MAT reenviada porque el flujo vuelve a la firma tras la respuesta del cliente.",
   "12": "La observaci\u00f3n dice que el dato no cambi\u00f3 porque el sistema compar\u00f3 el valor guardado al observar con el valor recibido: son iguales, y lo se\u00f1ala para que el gerente no cierre a ciegas.",
   "13": "El gerente reabre la observaci\u00f3n porque la respuesta no corrigi\u00f3 el campo; el historial conserva la respuesta del cliente y la reapertura con su motivo (P2, P3).",
   "2": "La MAT abre en modo revisi\u00f3n porque el gerente revisa lo enviado por el cliente campo por campo antes de aceptarlo.",
   "3": "Aparece el cuadro de observaci\u00f3n sobre Contratos porque la firma observa por campo para que el cliente sepa exactamente qu\u00e9 corregir.",
   "4": "La observaci\u00f3n queda abierta sobre el campo porque el sistema guarda el valor actual del dato: con \u00e9l comparar\u00e1 cuando el cliente responda.",
   "5": "La MAT vuelve al cliente en Devuelto con la observaci\u00f3n por campo porque RN-PT-104 y el flujo del formulario devuelven el insumo para corregirlo; el correo no lleva cifras (RN-PT-96).",
   "6": "El sistema cambia al administrador del cliente porque la respuesta a la observaci\u00f3n es una acci\u00f3n del portal.",
   "7": "La MAT devuelta abre mostrando la observaci\u00f3n en el campo Contratos porque el cliente debe ver qu\u00e9 se le pidi\u00f3 y d\u00f3nde.",
   "8": "Se abre el cuadro de respuesta porque el cliente puede explicar, pero la respuesta no equivale a corregir: el estado destino es Respondida.",
   "9": "El sistema guarda la respuesta y pide reenviar el formulario porque la observaci\u00f3n pasa a Respondida, no a Cerrada: s\u00f3lo la firma cierra tras revisar el dato."
  },
  "q": "El gerente quiere que una observaci\u00f3n sobre un campo no se cierre s\u00f3lo porque el cliente respondi\u00f3, sino cuando el dato realmente cambi\u00f3.",
  "r": "Pr\u00e1ctica de la firma extendida del caso C07: observaci\u00f3n por campo con estados Abierta, Respondida y Cerrada; s\u00f3lo la firma cierra; RN-PT-96 el correo al cliente no lleva cifras.",
  "s": "El sistema abre la observaci\u00f3n sobre el campo, devuelve el formulario con correo simulado, registra la respuesta del cliente sin cerrarla, compara el valor del campo antes y despu\u00e9s y le muestra al gerente que no cambi\u00f3 para que la reabra."
 },
 "NV-E01": {
  "p": {
   "1": "La pantalla de par\u00e1metros abre con el AG 2025 Aprobado porque la correcci\u00f3n parte de un a\u00f1o cerrado: RN-PT-01 impide editarlo directamente.",
   "10": "El sistema cambia a la socia porque aprobar los par\u00e1metros corregidos es de nuevo decisi\u00f3n del socio (RN-PT-111).",
   "11": "La pantalla de par\u00e1metros abre con el a\u00f1o En revisi\u00f3n y el cambio pendiente de aprobar porque la socia revisa lo editado antes de firmarlo.",
   "12": "Se bloquea aprobar sin ver el impacto porque el principio P4 exige conocer qu\u00e9 encargos ganan o pierden obligaci\u00f3n antes de confirmar un cambio que recalcula la cartera.",
   "13": "La fuente normativa se escribe porque RN-PT-02 bloquea la aprobaci\u00f3n de cualquier par\u00e1metro sin fuente y fecha de consulta.",
   "14": "La lista de impacto muestra los seis encargos y cu\u00e1les cambian de obligaci\u00f3n porque RN-PT-10 y RN-PT-11 se recalculan con la UVT nueva; los presentados aparecen s\u00f3lo con alerta (P5).",
   "15": "La lista se cierra pero queda registrado que se consult\u00f3 porque el sistema exige haberla visto antes de habilitar la aprobaci\u00f3n.",
   "16": "Los par\u00e1metros quedan aprobados y las obligaciones se pueden recalcular porque RN-PT-111 cierra el ciclo; los encargos presentados no se tocan y reciben una alerta.",
   "2": "Se abre el pedido de reapertura porque RN-PT-111 no deja editar un a\u00f1o aprobado: primero hay que volverlo a En revisi\u00f3n con autorizaci\u00f3n del socio.",
   "3": "El pedido viaja a la socia con el motivo porque el principio P3 exige explicarlo y RN-PT-111 reparte la decisi\u00f3n entre metodolog\u00eda, que propone, y el socio, que autoriza.",
   "4": "El sistema cambia a la socia porque la reapertura de par\u00e1metros afecta a toda la cartera y s\u00f3lo su rol puede autorizarla (P9).",
   "5": "La pantalla de par\u00e1metros muestra el pedido pendiente con su motivo porque la socia decide con la justificaci\u00f3n a la vista.",
   "6": "El AG 2025 pasa a En revisi\u00f3n y pide corregir y volver a aprobar porque RN-PT-111 abre el a\u00f1o pero deja claro que ning\u00fan c\u00e1lculo nuevo se activa hasta la nueva aprobaci\u00f3n.",
   "7": "El sistema vuelve a metodolog\u00eda porque corregir el valor es tarea de quien mantiene los par\u00e1metros, no del socio.",
   "8": "El AG 2025 aparece abierto para edici\u00f3n porque la reapertura fue aprobada; los encargos siguen usando el valor anterior hasta la nueva aprobaci\u00f3n.",
   "9": "La UVT se actualiza en el borrador del a\u00f1o porque RN-PT-03 obliga a que la sujeci\u00f3n use la UVT correcta del a\u00f1o gravable; el cambio queda trazado con autor y fecha."
  },
  "q": "La responsable de metodolog\u00eda quiere corregir una UVT mal digitada en un a\u00f1o ya aprobado, sabiendo antes qu\u00e9 encargos cambian de obligaci\u00f3n y sin tocar los presentados.",
  "r": "RN-PT-111 (par\u00e1metros Aprobados vuelven a En revisi\u00f3n con lista de impacto, metodolog\u00eda m\u00e1s socio), RN-PT-02 fuente normativa obligatoria, RN-PT-03 y RN-PT-10 recalculan la sujeci\u00f3n con la UVT; principios P4 y P5.",
  "s": "El sistema exige motivo para pedir la reapertura, la hace aprobar por la socia, permite corregir la UVT, obliga a escribir la fuente y a ver la lista de impacto antes de aprobar, recalcula las obligaciones y s\u00f3lo alerta a los encargos presentados."
 },
 "NV-E02": {
  "p": {
   "1": "La pantalla de par\u00e1metros abre con el AG 2025 Aprobado porque el calendario de vencimientos es un par\u00e1metro del a\u00f1o y no se edita suelto.",
   "10": "La fuente normativa se escribe porque RN-PT-02 exige fuente y fecha de consulta para cada bloque; aqu\u00ed es el decreto ficticio de la prueba.",
   "11": "La lista de impacto muestra qu\u00e9 encargos cambian de vencimiento y cu\u00e1ntas tareas se mover\u00e1n porque el principio P4 exige verlo antes de aprobar.",
   "12": "La lista se cierra y queda registrada la consulta porque la aprobaci\u00f3n de la socia exige que el impacto haya sido visto.",
   "13": "El sistema cambia a la socia porque la aprobaci\u00f3n final de los par\u00e1metros es suya (RN-PT-111).",
   "14": "La pantalla de par\u00e1metros abre con el cambio pendiente y su fuente porque la socia aprueba lo que metodolog\u00eda prepar\u00f3.",
   "15": "Al aprobar, los vencimientos y programaciones se recalculan y las tareas cambian de fecha sin duplicarse porque la llave de cada tarea es encargo m\u00e1s obligaci\u00f3n m\u00e1s programaci\u00f3n (P7); se avisa a los gerentes.",
   "2": "Se abre el pedido de reapertura porque RN-PT-111 exige volver el a\u00f1o a En revisi\u00f3n antes de cambiar plazos que ya rigen encargos activos.",
   "3": "El pedido llega a la socia con el motivo porque un cambio de calendario mueve vencimientos legales de toda la cartera y requiere su autorizaci\u00f3n (P9).",
   "4": "El sistema cambia a la socia porque la reapertura s\u00f3lo la aprueba su rol.",
   "5": "La pantalla de par\u00e1metros muestra el pedido con el motivo del decreto porque la socia decide con la justificaci\u00f3n a la vista.",
   "6": "El AG 2025 queda En revisi\u00f3n porque RN-PT-111 abre el a\u00f1o; los vencimientos actuales siguen vigentes hasta la nueva aprobaci\u00f3n.",
   "7": "El sistema vuelve a metodolog\u00eda porque cargar el calendario es tarea de quien mantiene los par\u00e1metros.",
   "8": "El AG 2025 aparece abierto porque la reapertura fue aprobada y ahora se pueden editar los bloques de plazos.",
   "9": "El par\u00e1metro de d\u00eda de inicio cambia a 12 porque RN-PT-20 calcula cada vencimiento como n-\u00e9simo d\u00eda h\u00e1bil desde ese inicio; mover el inicio corre toda la tabla de NIT."
  },
  "q": "La responsable de metodolog\u00eda quiere mover los vencimientos cuando un decreto cambia el calendario a mitad de temporada, sin duplicar tareas ni perder programaciones.",
  "r": "RN-PT-111 reapertura de par\u00e1metros con impacto visible; RN-PT-20 el vencimiento es el n-\u00e9simo d\u00eda h\u00e1bil de septiembre seg\u00fan el NIT; RN-PT-02 fuente normativa; principio P7 las tareas cambian de fecha, no se duplican.",
  "s": "El sistema reabre el a\u00f1o con autorizaci\u00f3n del socio, permite cargar el nuevo d\u00eda de inicio del calendario con su fuente, muestra qu\u00e9 encargos cambian de vencimiento, y al aprobar recalcula programaciones y mueve las tareas ya creadas avisando a los gerentes."
 },
 "NV-E03": {
  "q": "Dos clientes corrigen sus estados financieros a mitad del encargo. La firma necesita saber, con el soporte en la mano, si alguna obligaci\u00f3n deja de aplicar.",
  "s": "El cliente carga los EEFF corregidos como archivo, con las cifras y el motivo; el archivo entra al expediente con su RI. El gerente lo revisa y lo acepta; el sistema recalcula la sujeci\u00f3n con esas cifras y propone pasar a No aplica lo que ya no supera el umbral. La socia aprueba la reducci\u00f3n. Si hay una operaci\u00f3n con jurisdicci\u00f3n no cooperante, la DI sigue aunque bajen las cifras.",
  "r": "RN-PT-10 a RN-PT-14 (umbrales de sujeci\u00f3n) y RN-PT-108 (No aplica con soporte y aprobaci\u00f3n del socio); ET 260-7: las operaciones con jurisdicciones no cooperantes obligan sin importar los topes [Verificar con asesor].",
  "p": {
   "1": "El portal abre la secci\u00f3n Archivos para la firma porque los EEFF corregidos son un documento del cliente: llegan como archivo, no como cifras dictadas a la firma.",
   "2": "Se abre la ventana de EEFF corregidos porque una correcci\u00f3n pide tres cosas juntas: el archivo, las cifras como aparecen en \u00e9l y el motivo.",
   "3": "Se elige el archivo porque las cifras solas no valen: sin el documento firmado nadie puede comprobarlas despu\u00e9s.",
   "4": "El patrimonio bruto se escribe tal como aparece en el archivo porque es una de las dos cifras que definen la sujeci\u00f3n.",
   "5": "Los ingresos brutos se escriben porque son la otra cifra del umbral.",
   "6": "Al enviar, el archivo entra al expediente con su RI y queda en revisi\u00f3n de la firma porque el cliente informa y la firma decide.",
   "7": "Entra el gerente porque es quien revisa lo que llega del cliente antes de que cambie el c\u00e1lculo.",
   "8": "La ficha muestra qui\u00e9n carg\u00f3, el archivo con su RI, las cifras de antes y despu\u00e9s y el motivo porque la decisi\u00f3n se toma comparando.",
   "9": "Al aceptar, el sistema recalcula la sujeci\u00f3n y propone No aplica para lo que ya no supera el umbral porque RN-PT-108 no deja reducir el alcance sin soporte.",
   "10": "Entra la socia porque sacar una obligaci\u00f3n del alcance es decisi\u00f3n del socio, no del gerente.",
   "11": "La ficha muestra la reducci\u00f3n propuesta con su soporte porque la socia aprueba viendo el documento que la justifica.",
   "12": "La socia reduce el alcance: las obligaciones quedan en No aplica, sus programaciones se cancelan y el trabajo hecho se conserva (P2).",
   "13": "Entra Mario, de otro cliente, porque el mismo camino da un resultado distinto cuando hay una operaci\u00f3n con jurisdicci\u00f3n no cooperante.",
   "14": "El portal abre su secci\u00f3n de archivos porque tambi\u00e9n \u00e9l carga su propia correcci\u00f3n.",
   "15": "Se abre la ventana de EEFF corregidos, la misma para todos los clientes.",
   "16": "Elige el archivo porque sin soporte no hay correcci\u00f3n.",
   "17": "Escribe el patrimonio corregido, ahora por debajo del umbral.",
   "18": "Escribe los ingresos corregidos, tambi\u00e9n por debajo del umbral.",
   "19": "Env\u00eda con su motivo y queda en revisi\u00f3n de la firma.",
   "20": "Entra el gerente a revisar la segunda correcci\u00f3n.",
   "21": "La ficha muestra los EEFF corregidos de EMPRESA DEMO con su soporte.",
   "22": "Al aceptar, ninguna obligaci\u00f3n sale porque la operaci\u00f3n con jurisdicci\u00f3n no cooperante obliga a la DI sin importar los topes: el sistema lo dice en la bit\u00e1cora."
  }
 },
 "NV-E04": {
  "p": {
   "1": "La pantalla de formularios de INDUSTRIAS MUESTRA abre porque el vinculado tard\u00edo se agrega como insumo del encargo, con rastro de que lleg\u00f3 despu\u00e9s del arranque.",
   "10": "Al agregar el pr\u00e9stamo nace la obligaci\u00f3n de IL con su programaci\u00f3n porque la parte JNC supera el tope de RN-PT-11; la DI ya era obligatoria por RN-PT-10 y el calendario la programa (RN-PT-20).",
   "2": "Se abre el formulario de vinculado tard\u00edo porque agregar un vinculado despu\u00e9s de C-ARR es una novedad que debe quedar separada de la carga inicial.",
   "3": "El nombre se escribe como identificaci\u00f3n inicial, pero el sistema no concluye nada hasta tener el pa\u00eds y el monto.",
   "4": "Al elegir Qatar el sistema marca JNC porque RN-PT-18 compara el pa\u00eds contra la lista JNC vigente del a\u00f1o; la marca cita la regla y la lista.",
   "5": "Al agregar el pr\u00e9stamo la matriz, el rango, los nodos y el paquete DI pasan a Desactualizado y C-ARR requiere re-aprobaci\u00f3n porque RN-PT-81 propaga el cambio de un insumo esencial (P4).",
   "6": "La pantalla de DEMO LOG\u00cdSTICA abre porque la segunda parte prueba un encargo que no ten\u00eda IL: la operaci\u00f3n JNC puede crear una obligaci\u00f3n nueva.",
   "7": "Se abre el formulario de vinculado tard\u00edo porque el procedimiento es el mismo en cualquier encargo activo.",
   "8": "El nombre se escribe; de nuevo el sistema espera pa\u00eds y monto para evaluar la sujeci\u00f3n.",
   "9": "Al elegir Qatar se marca JNC por RN-PT-18, y la parte JNC del tipo de operaci\u00f3n se medir\u00e1 contra el tope de 10.000 UVT de RN-PT-11."
  },
  "q": "El gerente quiere incorporar un pr\u00e9stamo con una vinculada en jurisdicci\u00f3n no cooperante que el cliente olvid\u00f3, despu\u00e9s del arranque, viendo qu\u00e9 se desactualiza y qu\u00e9 obligaci\u00f3n nueva nace.",
  "r": "RN-PT-18: vinculado en pa\u00eds de la lista JNC se marca y aplica topes JNC; RN-PT-10 y RN-PT-11: toda operaci\u00f3n con JNC obliga a DI y la parte JNC sobre 10.000 UVT obliga al IL; RN-PT-81.",
  "s": "El sistema agrega el vinculado y lo marca JNC por el pa\u00eds, recalcula la sujeci\u00f3n, pone en Desactualizado matriz, rango, nodos y paquete DI, deja C-ARR en Requiere re-aprobaci\u00f3n y, si nace una obligaci\u00f3n nueva, la crea con su programaci\u00f3n."
 },
 "NV-E05": {
  "q": "El cliente cambi\u00f3 de raz\u00f3n social despu\u00e9s de recibir su informe. Lo ya publicado debe seguir con el nombre de su fecha y lo nuevo salir con el nombre nuevo.",
  "s": "El sistema guarda el nombre anterior en el historial, no toca la versi\u00f3n publicada y deja abrir una versi\u00f3n 2. El cambio frente a la versi\u00f3n 1 es la raz\u00f3n social: calidad lo revisa contra el soporte, la socia aprueba y el gerente publica. La versi\u00f3n 2 sale con el nombre nuevo y la 1 conserva el anterior.",
  "r": "RN-PT-106 (lo publicado es inmutable y una versi\u00f3n nueva exige correcci\u00f3n revisada) y principio P2: el nombre anterior queda en el historial del cliente con su fecha.",
  "p": {
   "1": "La ficha abre en Formularios porque los datos del cliente se cambian desde el encargo.",
   "2": "Se abre el cambio de raz\u00f3n social porque el NIT es el mismo: no es un cliente nuevo.",
   "3": "Al guardar, el nombre anterior queda en el historial con su fecha.",
   "4": "Se pasa al documento, que sigue publicado con el nombre anterior.",
   "5": "Se pide una versi\u00f3n nueva porque la publicada no se edita.",
   "6": "Con el motivo se abre la versi\u00f3n 2 y la cabecera muestra que ya tiene un cambio frente a la 1: la raz\u00f3n social.",
   "7": "Entra calidad porque toda versi\u00f3n nueva pasa por su revisi\u00f3n antes de la socia.",
   "8": "La ficha avisa que falta la revisi\u00f3n de calidad.",
   "9": "El sistema muestra que lo que cambi\u00f3 es la raz\u00f3n social del cliente.",
   "10": "Calidad deja su conclusi\u00f3n: el nombre nuevo coincide con el certificado y el NIT es el mismo.",
   "11": "Entra la socia a aprobar la emisi\u00f3n.",
   "12": "La compuerta de emisi\u00f3n no tiene pendientes.",
   "13": "La socia aprueba de nuevo.",
   "14": "Entra el gerente a publicar.",
   "15": "El documento muestra el bot\u00f3n de publicar.",
   "16": "La versi\u00f3n 2 sale con el nombre nuevo y la 1 conserva el anterior porque cada versi\u00f3n dice la verdad de su fecha."
  }
 },
 "NV-E06": {
  "p": {
   "1": "La pantalla de par\u00e1metros abre con el AG 2025 Aprobado porque el cat\u00e1logo de festivos es un bloque de los par\u00e1metros del a\u00f1o (RN-PT-22).",
   "10": "La fuente normativa se escribe porque RN-PT-02 exige fuente y fecha de consulta por bloque; aqu\u00ed es el decreto ficticio del d\u00eda c\u00edvico.",
   "11": "La lista de impacto muestra qu\u00e9 encargos venc\u00edan el 15 de septiembre o contaban ese d\u00eda porque RN-PT-20 cuenta d\u00edas h\u00e1biles y el principio P4 exige verlo antes de aprobar.",
   "12": "La lista se cierra y queda registrada la consulta, condici\u00f3n para que la socia pueda aprobar.",
   "13": "El sistema cambia a la socia porque la aprobaci\u00f3n de los par\u00e1metros es suya (RN-PT-111).",
   "14": "La pantalla de par\u00e1metros abre con el festivo en borrador y su fuente porque la socia aprueba lo que metodolog\u00eda prepar\u00f3.",
   "15": "Al aprobar, los vencimientos que contaban el 15 de septiembre se corren un d\u00eda h\u00e1bil y la holgura se recalcula porque RN-PT-22 y RN-PT-20 se aplican con el cat\u00e1logo nuevo; los anteriores no cambian.",
   "2": "Se abre el pedido de reapertura porque RN-PT-111 exige volver el a\u00f1o a En revisi\u00f3n antes de tocar el cat\u00e1logo que define los d\u00edas h\u00e1biles.",
   "3": "El pedido llega a la socia con el motivo porque un festivo nuevo mueve vencimientos legales y la decisi\u00f3n requiere su autorizaci\u00f3n (P9).",
   "4": "El sistema cambia a la socia porque s\u00f3lo su rol aprueba la reapertura.",
   "5": "La pantalla de par\u00e1metros muestra el pedido con el motivo del d\u00eda c\u00edvico porque la socia decide con la justificaci\u00f3n a la vista.",
   "6": "El AG 2025 queda En revisi\u00f3n porque RN-PT-111 abre el a\u00f1o; el calendario actual sigue rigiendo hasta la nueva aprobaci\u00f3n.",
   "7": "El sistema vuelve a metodolog\u00eda porque editar el cat\u00e1logo de festivos es tarea suya.",
   "8": "El AG 2025 aparece abierto y el bloque de festivos editable porque la reapertura fue aprobada.",
   "9": "El festivo queda agregado en borrador porque RN-PT-22 s\u00f3lo cuenta festivos del cat\u00e1logo aprobado: hasta la aprobaci\u00f3n de la socia no cambia ning\u00fan vencimiento."
  },
  "q": "La responsable de metodolog\u00eda quiere agregar un d\u00eda no h\u00e1bil decretado tarde para que los vencimientos que ca\u00edan ese d\u00eda se corran y la holgura se recalcule.",
  "r": "RN-PT-22: d\u00eda h\u00e1bil es lunes a viernes sin festivos del cat\u00e1logo del a\u00f1o (Ley 51 de 1983); RN-PT-20 cuenta los vencimientos en d\u00edas h\u00e1biles; RN-PT-111 reapertura con impacto; RN-PT-02 fuente normativa.",
  "s": "El sistema reabre el a\u00f1o con autorizaci\u00f3n del socio, agrega el festivo en borrador, exige fuente y lista de impacto, y al aprobar recalcula los vencimientos que contaban ese d\u00eda un d\u00eda h\u00e1bil adelante sin tocar los anteriores."
 },
 "NV-F01": {
  "q": "La DIAN rechaz\u00f3 el XML del formato 1125 a cuatro d\u00edas h\u00e1biles del vencimiento. El cliente necesita un XML que s\u00ed pase y la firma necesita saber exactamente qu\u00e9 corregir.",
  "s": "La respuesta la carga quien envi\u00f3 el XML, el cliente. El sistema lee los errores por casilla, marca las celdas en la matriz, pone el sem\u00e1foro en rojo y avisa a la firma; no cambia el estado de la DI. Mientras las celdas no cambien, el paquete no se genera. El XML corregido sale en una versi\u00f3n nueva: el documentador corrige, calidad revisa la correcci\u00f3n, la socia aprueba y el gerente publica. Cada intento queda con su respuesta y con quien la carg\u00f3.",
  "r": "RN-PT-81 (paquete de soporte de la DI), RN-PT-106 (lo publicado no se edita: se emite una versi\u00f3n nueva con motivo) y RN-PT-93 (segregaci\u00f3n: quien corrige no se revisa). La firma no env\u00eda el XML ni registra respuestas de la DIAN.",
  "p": {
   "1": "El portal abre la presentaci\u00f3n porque el XML lo env\u00eda el cliente por el portal de la DIAN y es \u00e9l quien recibe la respuesta.",
   "2": "Se abre la carga de la respuesta porque el sistema necesita el archivo que devolvi\u00f3 la DIAN, no un resumen dictado.",
   "3": "El sistema lee el rechazo y muestra los errores por casilla porque as\u00ed se sabe qu\u00e9 dato corregir; la DI sigue Pendiente y el sem\u00e1foro pasa a rojo.",
   "4": "El intento queda en la lista con su respuesta y con quien la carg\u00f3 porque cada env\u00edo a la DIAN es evidencia.",
   "5": "Entra el gerente porque el rechazo le lleg\u00f3 como aviso: la firma no tuvo que enterarse por tel\u00e9fono.",
   "6": "La cabecera del encargo muestra el rechazo y cu\u00e1ntas celdas faltan por corregir porque es lo primero que debe ver quien abra el encargo.",
   "7": "Se pide una versi\u00f3n nueva porque lo publicado no se edita (RN-PT-106): el XML corregido tiene que salir en otra versi\u00f3n.",
   "8": "Con el motivo se abre la versi\u00f3n 2 y la aprobaci\u00f3n de la socia vuelve a Pendiente porque lo que ella aprob\u00f3 fue la versi\u00f3n 1.",
   "9": "Entra el documentador porque el dato rechazado est\u00e1 en la matriz, que es su trabajo.",
   "10": "La matriz abre con el aviso de las celdas que rechaz\u00f3 la DIAN porque el error se corrige en el dato, no en el XML.",
   "11": "El paquete no se genera sin corregir porque el sistema no deja volver a emitir el mismo XML que la DIAN ya rechaz\u00f3.",
   "12": "Al cambiar el monto de la fila 2 la celda deja de estar marcada y la bit\u00e1cora guarda el valor anterior y el nuevo.",
   "13": "Lo mismo con la fila 3: cada celda se libera solo cuando su dato cambia.",
   "14": "Con las dos celdas corregidas el paquete 1125 se genera de nuevo porque ya no queda ning\u00fan error que bloquee.",
   "15": "Se pasa al documento porque el informe cita los montos de la matriz y tiene que coincidir con ella.",
   "16": "La verificaci\u00f3n cruzada se repite porque la matriz cambi\u00f3 despu\u00e9s de la verificaci\u00f3n anterior (RN-PT-86).",
   "17": "Entra calidad porque una versi\u00f3n nueva no se aprueba sin que alguien distinto de quien corrigi\u00f3 revise la correcci\u00f3n.",
   "18": "La ficha muestra que la versi\u00f3n 2 est\u00e1 corregida y espera la revisi\u00f3n de calidad.",
   "19": "El sistema le muestra a calidad qu\u00e9 cambi\u00f3 frente a la versi\u00f3n 1 porque se revisa la diferencia, no todo el encargo otra vez.",
   "20": "Con la conclusi\u00f3n escrita la correcci\u00f3n queda revisada y la versi\u00f3n puede ir a la socia.",
   "21": "Entra la socia porque la emisi\u00f3n de la versi\u00f3n 2 necesita su aprobaci\u00f3n.",
   "22": "La ficha muestra la compuerta de emisi\u00f3n lista, sin pendientes.",
   "23": "La socia aprueba de nuevo porque el sistema ya comprob\u00f3 que hubo correcci\u00f3n y que calidad la revis\u00f3.",
   "24": "Entra el gerente porque publicar es su paso.",
   "25": "El documento muestra el bot\u00f3n de publicar porque la emisi\u00f3n est\u00e1 aprobada.",
   "26": "La versi\u00f3n 2 se publica con el XML corregido y la versi\u00f3n 1 queda Reemplazada, sin borrarse.",
   "27": "Entra el cliente porque el XML nuevo lo env\u00eda \u00e9l.",
   "28": "El portal abre la presentaci\u00f3n con las respuestas anteriores a la vista.",
   "29": "Se abre la carga de la respuesta del segundo env\u00edo.",
   "30": "El sistema lee EXITOSO y lo registra como intento 2 sobre la versi\u00f3n 2; la DI sigue Pendiente porque falta presentar el Formulario 120 y cargar su acuse."
  }
 },
 "NV-F02": {
  "p": {
   "1": "Al adelantar un d\u00eda el worker crea la tarea y env\u00eda el recordatorio porque se cumple la fecha del hito de RN-PT-23 (tres d\u00edas h\u00e1biles antes) y RN-PT-24 avisa en ese mismo punto.",
   "2": "El reloj se cierra para ver la tarea creada en el tablero del cliente, en espera de que la marque.",
   "3": "Al adelantar otro d\u00eda el worker no dispara flujos nuevos, pero detecta que la tarea sigue sin marcar porque el hito pas\u00f3 sin confirmaci\u00f3n.",
   "4": "La tarea escala a la socia porque un IFE vencido impide presentar y el principio P8 obliga a que la exposici\u00f3n legal suba de nivel cuando el cliente no responde.",
   "5": "La cartera muestra la exposici\u00f3n del encargo porque el sem\u00e1foro de riesgo se alimenta de hitos vencidos, no s\u00f3lo de hallazgos: el socio ve de un vistazo qu\u00e9 puede no presentarse."
  },
  "q": "El gerente quiere enterarse a tiempo de que el representante legal del cliente no podr\u00e1 firmar porque su instrumento de firma electr\u00f3nica vence antes del plazo.",
  "r": "RN-PT-23: hito RUT e IFE verificados a m\u00e1s tardar 3 d\u00edas h\u00e1biles antes del vencimiento (Res. DIAN 227 de 2025, art. 1.6.4.10 seg\u00fan la nota 06); RN-PT-24 recordatorios; principio P8 lo legal sigue corriendo.",
  "s": "El worker crea la tarea Verificar RUT e IFE tres d\u00edas h\u00e1biles antes del vencimiento, env\u00eda el recordatorio, y si nadie la marca al d\u00eda siguiente la escala a la socia y muestra la exposici\u00f3n del encargo en la cartera."
 },
 "NV-F03": {
  "p": {
   "2": "El di\u00e1logo dice qu\u00e9 acuse se espera porque as\u00ed el cliente puede comparar antes de cargar.",
   "3": "El cliente elige por error el archivo de otra declaraci\u00f3n: es el descuido real que este control atrapa.",
   "6": "Se rechaza con las tres diferencias porque un acuse ajeno no prueba la presentaci\u00f3n de esta obligaci\u00f3n; la DI sigue Pendiente y el intento queda registrado."
  },
  "q": "Que el sistema rechace un acuse de la DIAN de otro NIT, otro a\u00f1o u otro formulario antes de que cambie el estado de la obligaci\u00f3n.",
  "r": "NIT, a\u00f1o gravable y formulario del acuse deben coincidir con la obligaci\u00f3n (RN-PT-34, unidad de entidad); el estado Presentada solo nace con un acuse v\u00e1lido.",
  "s": "El sistema lee del archivo el NIT, el a\u00f1o y el formulario, los compara con la obligaci\u00f3n del encargo, rechaza el archivo listando cada diferencia, deja el intento en la bit\u00e1cora y la DI no cambia de estado."
 },
 "NV-F04": {
  "p": {
   "1": "La ficha abre en Presentado con sus acuses porque el requerimiento s\u00f3lo puede recaer sobre una obligaci\u00f3n ya presentada ante la DIAN.",
   "2": "Se abre el registro del requerimiento con fecha de notificaci\u00f3n porque de esa fecha dependen el plazo de respuesta y la tarifa de una eventual correcci\u00f3n.",
   "3": "Nace el encargo ENC-25-008-R1 porque la atenci\u00f3n se gestiona aparte, con su plazo y tareas, mientras el original queda como evidencia inmutable (RN-PT-107, P5).",
   "4": "Se bloquea subir archivos al expediente original porque est\u00e1 congelado: lo que se present\u00f3 debe poder compararse con lo que la DIAN tiene; los soportes nuevos van al encargo de atenci\u00f3n.",
   "5": "La consola t\u00e9cnica se cierra sin cambios porque la petici\u00f3n rechazada no alter\u00f3 el expediente.",
   "6": "La ficha abre mostrando el requerimiento registrado y el enlace al encargo de atenci\u00f3n porque el original conserva la referencia sin modificarse.",
   "7": "Al pulsar Corregir la tarifa ya es 4 % con tope 20.000 UVT porque hay requerimiento notificado y el 260-11 A7 castiga m\u00e1s la correcci\u00f3n posterior [Verificar con asesor]."
  },
  "q": "La socia quiere atender un requerimiento ordinario de la DIAN sobre un informe ya presentado, con el expediente original congelado y un encargo de atenci\u00f3n con plazo propio.",
  "r": "RN-PT-107 y principio P5: lo presentado no se toca, se atiende desde un encargo enlazado; ET 260-11 A7: tras requerimiento la correcci\u00f3n paga 4 % con tope 20.000 UVT [Verificar con asesor].",
  "s": "El sistema registra el requerimiento con su fecha, crea un encargo de atenci\u00f3n enlazado con plazo y tareas, bloquea cualquier cambio sobre el expediente original y, si se corrige, aplica la tarifa posterior al requerimiento."
 },
 "NV-G01": {
  "p": {
   "1": "El worker dispara tres flujos marcados tard\u00edos porque encuentra programaciones vencidas mientras estuvo ca\u00eddo; cada una sale una sola vez con la fecha que le tocaba (P10).",
   "2": "El disparo cuya etapa ya pas\u00f3 se omite con motivo porque el principio P10 ofrece decidir uno por uno en lugar de crear tareas que nadie va a usar.",
   "3": "La lista se cierra con las decisiones registradas porque cada disparo u omisi\u00f3n queda en la bit\u00e1cora con autor y fecha.",
   "4": "El reloj se cierra sin mover la fecha porque la prueba siguiente es correr el worker otra vez el mismo d\u00eda.",
   "5": "El worker no dispara nada porque las programaciones ya procesadas tienen su llave registrada: el principio P7 garantiza que repetir la corrida no duplica tareas.",
   "6": "El reloj se cierra y el tablero muestra las tareas tard\u00edas una sola vez, con su marca, como evidencia de que la reanudaci\u00f3n fue ordenada."
  },
  "q": "El gerente quiere que, al volver el worker tras diez d\u00edas ca\u00eddo, lo vencido se dispare una sola vez como tard\u00edo y lo que perdi\u00f3 sentido se pueda omitir.",
  "r": "Principios P7 idempotencia y P10 reanudar sin r\u00e1faga: cada programaci\u00f3n vencida dispara una vez con la fecha que le tocaba; la llave encargo m\u00e1s obligaci\u00f3n m\u00e1s programaci\u00f3n impide duplicados.",
  "s": "El worker revisa las programaciones vencidas entre la \u00faltima corrida y hoy, dispara cada una una sola vez marc\u00e1ndola disparo tard\u00edo con su fecha original, ofrece omitir las que perdieron sentido y, al correr otra vez, no repite nada."
 },
 "NV-G02": {
  "p": {
   "1": "La simulaci\u00f3n se configura como empresa que gestiona sus propias entidades porque DEMO ENSAMBLES lleva su estudio y el flujo de la DI corre sobre su propio encargo.",
   "2": "El programador abre con las programaciones por obligaci\u00f3n porque desde all\u00ed se dispara manualmente un flujo y se ve su llave.",
   "3": "La programaci\u00f3n de la DI abre mostrando su estado y su pr\u00f3ximo disparo porque la prueba necesita una programaci\u00f3n concreta que disparar dos veces.",
   "4": "El primer disparo crea la tarea T-PT-0028 en el tablero porque la programaci\u00f3n estaba pendiente y la llave no exist\u00eda todav\u00eda.",
   "5": "El reintento con la misma llave no crea otra tarea porque el principio P7 reconoce el disparo ya hecho y devuelve la tarea existente.",
   "6": "La consola t\u00e9cnica se cierra mostrando dos peticiones y una sola tarea, prueba de que la segunda fue absorbida por la idempotencia.",
   "7": "El tablero muestra una sola tarjeta de la DI porque s\u00f3lo hubo una creaci\u00f3n; el reintento qued\u00f3 en la bit\u00e1cora sin efecto sobre el tablero."
  },
  "q": "El gerente quiere una sola tarea en el tablero aunque el disparo del flujo se reintente por un error de red que ocult\u00f3 la primera respuesta.",
  "r": "Principio P7 idempotencia: la llave encargo m\u00e1s obligaci\u00f3n m\u00e1s programaci\u00f3n identifica el disparo; regla inviolable 4 de ECOREX: la creaci\u00f3n de la tarea y su registro van en una transacci\u00f3n.",
  "s": "El sistema crea la tarea en el primer disparo y guarda su llave; cuando llega el reintento con la misma llave reconoce que ya existe y responde con la tarea creada en vez de abrir otra."
 },
 "NV-G03": {
  "p": {
   "1": "El tablero abre con la tarjeta del flujo de EMPRESA DEMO porque la prueba parte de una tarea viva creada por una programaci\u00f3n.",
   "2": "La tarjeta abre mostrando que fue creada por el flujo porque esa relaci\u00f3n es la que el encargo vigila para detectar hu\u00e9rfanos.",
   "3": "Al archivar, la tarjeta sale del tablero pero no se borra porque la regla inviolable 5 exige soft-delete: sigue existiendo con su historial.",
   "4": "El encargo muestra la alerta de tarea del flujo archivada porque el principio P6 obliga a avisar cuando el flujo pierde su tarea visible; el flujo no sigue a ciegas.",
   "5": "Restaurar devuelve la tarjeta a su columna porque el archivado fue un cambio de estado reversible, no una eliminaci\u00f3n.",
   "6": "La ficha se cierra y la alerta desaparece porque la tarea del flujo volvi\u00f3 a estar visible.",
   "7": "El tablero muestra la tarjeta con su historial completo porque nunca se borr\u00f3: comentarios, adjuntos y movimientos siguen asociados a la misma tarea."
  },
  "q": "El gerente quiere que el flujo no quede hu\u00e9rfano si alguien archiva la tarjeta que ese flujo cre\u00f3, y poder restaurarla con todo su historial.",
  "r": "Principio P2 nada se borra (regla inviolable 5 de ECOREX, soft-delete) y principio P6: el encargo detecta y avisa cuando una tarea de su flujo deja de estar visible.",
  "s": "El sistema archiva la tarjeta sin borrarla, muestra en el encargo la alerta de tarea del flujo archivada, y al restaurarla la devuelve al tablero en su columna con historial, comentarios y adjuntos intactos."
 },
 "NV-G04": {
  "p": {
   "1": "El an\u00e1lisis abre en el F-C3 porque la justificaci\u00f3n del m\u00e9todo se decide antes de redactar nodos: la IA no puede elegirlo (RN-PT-60).",
   "10": "El reintento trae el borrador con una cifra marcada [[validaci\u00f3n]] porque RN-PT-82 se\u00f1ala toda cifra sin fuente; RN-PT-84 lo deja como borrador IA pendiente de aceptar.",
   "11": "Aceptar el borrador pasa el 2.2 a En revisi\u00f3n porque RN-PT-84 exige la aceptaci\u00f3n humana del texto, pero la marca de validaci\u00f3n sigue abierta.",
   "12": "Se bloquea aprobar porque RN-PT-82 no permite aprobar un nodo con marcas [[validaci\u00f3n]] sin resolver: alguien debe poner la fuente o quitar la cifra.",
   "2": "La justificaci\u00f3n se escribe a mano porque RN-PT-61 exige los cuatro criterios y el descarte de los otros m\u00e9todos como decisi\u00f3n de una persona.",
   "3": "Los motivos tipo de la biblioteca se cargan s\u00f3lo como sugerencia porque la IA y la biblioteca proponen; el documentador decide y revisa antes de guardar (RN-PT-60).",
   "4": "El F-C3 se guarda y el an\u00e1lisis econ\u00f3mico queda completo porque m\u00e9todo, parte analizada y PLI quedaron decididos por una persona con justificaci\u00f3n completa.",
   "5": "Se va a formularios para preparar la simulaci\u00f3n de la falla del proveedor de IA desde la consola t\u00e9cnica.",
   "6": "El sistema anuncia que el pr\u00f3ximo borrador fallar\u00e1 porque la prueba necesita reproducir un tiempo agotado del proveedor de forma controlada.",
   "7": "El documento abre con las secciones y su estado porque el borrador IA se pide por nodo.",
   "8": "La secci\u00f3n 2.2 se elige porque est\u00e1 En edici\u00f3n; un nodo con formulario fuente vac\u00edo no se podr\u00eda redactar (RN-PT-85).",
   "9": "El error deja el 2.2 como estaba porque la generaci\u00f3n es una transacci\u00f3n: si la IA no responde no se escribe nada a medias; el intento queda en AiUsageLog."
  },
  "q": "El documentador quiere que un borrador de IA fallido o con una cifra inventada no ensucie el documento ni llegue a aprobarse sin que alguien lo revise.",
  "r": "RN-PT-82: ninguna cifra de un borrador sin fuente, se marca [[validaci\u00f3n]]; RN-PT-84: todo texto IA es borrador hasta que una persona lo acepta; RN-PT-60: la IA no decide m\u00e9todo; AiUsageLog registra cada intento.",
  "s": "El sistema deja el nodo como estaba cuando la IA no responde, registra el intento, marca con [[validaci\u00f3n]] la cifra sin fuente del segundo intento, permite aceptar el borrador como texto en revisi\u00f3n pero bloquea aprobar el nodo mientras la marca siga abierta."
 },
 "NV-G05": {
  "q": "Mario sube un archivo pesado con una conexi\u00f3n inestable y no quiere empezar de cero ni dejar un archivo roto en el expediente.",
  "s": "El sistema recibe el archivo por partes: si la conexi\u00f3n se corta no registra el pedazo como archivo, guarda hasta d\u00f3nde lleg\u00f3 y deja reanudar desde ah\u00ed; al terminar verifica la huella completa antes de darlo por cargado.",
  "r": "RN-PT-42 (huella SHA-256 del archivo completo) y principio P7: una subida interrumpida no deja registros a medias ni duplicados.",
  "p": {
   "1": "El portal abre la secci\u00f3n Archivos para la firma porque la subida la hace el cliente desde su equipo.",
   "2": "La conexi\u00f3n se corta al 50 % y el sistema no registra ning\u00fan archivo porque medio documento no es un soporte: solo guarda cu\u00e1nto alcanz\u00f3 a recibir.",
   "3": "Al reanudar, la subida sigue desde donde qued\u00f3 y la huella se verifica al final porque solo un archivo completo e \u00edntegro entra al expediente."
  }
 },
 "OP01": {
  "p": {
   "1": "La matriz es el origen del XML: cada fila es un registro de la hoja 2 del formato 1125, por eso el chequeo se abre desde alli.",
   "2": "El XML se muestra antes de descargar para que el documentador vea el nombre Dmuisca_, la cabecera y los registros item tal como los pide el anexo.",
   "3": "Aparece el boton Chequear porque lo que se presenta es el archivo, no la matriz; la lista R1125 de la matriz no garantiza que el archivo descargado siga vigente.",
   "4": "Pasa sin errores porque el archivo sali\u00f3 de la matriz vigente: codificaci\u00f3n ISO-8859-1, nombre y cabecera correctos, documentos 42 y 43 bien usados y CantReg cuadrado (R1125-11, R1125-14).",
   "5": "Cada chequeo muestra su detalle porque RN-PT-50 exige saber que regla se evaluo; los que no aplican dicen el motivo en vez de darse por cumplidos."
  },
  "q": "Asegurarse de que el archivo XML del formato 1125 que se va a presentar esta bien formado, cumple las reglas del formato y corresponde a la matriz vigente.",
  "r": "Anexo t\u00e9cnico T6.3 del formato 1125 (Res. DIAN 227 de 2025) y RN-PT-50 con las reglas R1125 que se pueden ver en el archivo, m\u00e1s el chequeo X15 de cuadre con la matriz (regla de la maqueta).",
  "s": "Al descargar el XML el sistema ofrece revisarlo: estructura del archivo seg\u00fan el anexo, reglas R1125 visibles en el XML y cuadre con la matriz vigente. Cada chequeo dice si cumple, incumple o no aplica y por qu\u00e9. No reemplaza al prevalidador de la DIAN."
 },
 "OP02": {
  "p": {
   "1": "Se abre la matriz porque es la fuente unica de la que se arma el XML del formato 1125 (RN-PT-80).",
   "2": "Ver el XML permite confirmar que el archivo a descargar trae los 3 registros que la matriz tiene en ese momento.",
   "3": "La descarga queda registrada con nombre y fecha porque el sistema necesita saber contra que version de la matriz se armo el archivo.",
   "4": "Cerrar el XML no lo invalida; el archivo descargado conserva su huella para compararlo despues con la matriz vigente.",
   "5": "La fila nueva en la matriz es un cambio al dato canonico: a partir de aqui el XML descargado deja de corresponder (RN-PT-81).",
   "6": "El monto completa la operacion y cambia la suma total, que es uno de los tres datos que el chequeo X15 compara con el archivo.",
   "8": "Incumple un chequeo porque X15 encuentra 4 operaciones en la matriz y 3 en el XML: el archivo ya no refleja el dato canonico (RN-PT-81).",
   "9": "Regenerar desde la matriz pasa sin errores porque el XML se arma de nuevo con las 4 operaciones y CantReg y ValorTotal recalculados (R1125-14).",
   "7": "La fila nueva es un egreso: hay que responder la casilla 66 para que la matriz quede sin errores y el XML se pueda regenerar."
  },
  "q": "Detectar que un XML ya descargado quedo viejo porque la matriz cambio despues, y regenerarlo desde la matriz antes de presentarlo.",
  "r": "RN-PT-80 y RN-PT-81: las cifras salen de una sola fuente y un cambio en el dato canonico desactualiza los entregables que lo usan; chequeo X15 de la maqueta.",
  "s": "Guarda la huella del XML descargado; al agregar una operacion a la matriz, el chequeo X15 compara numero de operaciones, suma y a\u00f1o, marca el archivo como desactualizado y ofrece regenerarlo para que vuelva a cuadrar con la matriz."
 },
 "OP03": {
  "q": "Revisar un XML armado en el sistema anterior de la firma antes de entregarlo, para encontrar los errores de formato que la DIAN rechazar\u00eda.",
  "r": "Anexo t\u00e9cnico T6.3 del formato 1125 (codificaci\u00f3n ISO-8859-1; casilla 66 con SI o NO) y RN-PT-50 con las reglas R1125-03, R1125-11 (documento 42 con identificaci\u00f3n; 43 con la serie 444444001 solo sin ella) y R1125-14 (CantReg y ValorTotal cuadrados).",
  "s": "Permite cargar un archivo que el sistema no gener\u00f3 y le aplica la misma revisi\u00f3n. Aqu\u00ed encuentra cuatro errores: codificaci\u00f3n UTF-8, un monto escrito en la casilla 66, un vinculado con identificaci\u00f3n puesto con documento 43 y un CantReg que no cuadra. Dice que as\u00ed no se presenta.",
  "p": {
   "1": "La revisi\u00f3n vive en la matriz porque contra ella se compara el archivo, venga de donde venga.",
   "2": "Se puede cargar un archivo porque la firma hereda encargos de otro sistema.",
   "3": "Cuatro chequeos incumplen y el sistema dice que el archivo no se presenta.",
   "4": "X02 falla porque el anexo exige ISO-8859-1; un XML en UTF-8 puede ser rechazado o leer mal las tildes de los nombres.",
   "5": "R1125-03 falla porque la casilla 66 solo admite SI o NO y el archivo trae el monto del egreso.",
   "6": "R1125-11 falla porque el documento 43 es para el vinculado sin identificaci\u00f3n y lleva un n\u00famero de la serie 444444001; este vinculado tiene identificaci\u00f3n fiscal y va con documento 42.",
   "7": "R1125-14 falla porque la cabecera dice 4 registros y el archivo trae 3."
  }
 },
 "OP04": {
  "p": {
   "1": "Se abre el encargo porque la bitacora es por encargo: cada evento queda ligado al expediente que lo produjo.",
   "2": "El paquete se genera porque la matriz no tiene errores A (RN-PT-50); el evento queda en la bitacora con la hora exacta en que ocurrio.",
   "3": "La bitacora muestra 08:00 hora Colombia porque es la zona del tenant; asi la firma y el cliente leen la misma hora que marca su reloj.",
   "4": "Al cambiar a UTC dice 13:00 porque Colombia es UTC-5 todo el a\u00f1o; el instante guardado es uno solo y solo cambia la forma de mostrarlo."
  },
  "q": "Ver que la bitacora guarda la hora exacta de cada evento y la puede mostrar en hora Colombia o en UTC sin ambiguedad.",
  "r": "Regla 9 de ECOREX (zona horaria del tenant mas UTC para toda fecha) y practica de la firma de bitacora auditable con usuario y fecha (RN-PT-97).",
  "s": "Al generar el paquete el sistema registra el evento con fecha y hora en UTC y lo presenta en hora Colombia (UTC-5, sin horario de verano); el selector cambia la vista a UTC y muestra 13:00 para el mismo instante."
 },
 "OP05": {
  "p": {
   "17": "Queda en plazo porque el vencimiento es una fecha del calendario colombiano sin hora (RN-PT-20): la presentaci\u00f3n del 16/09 es del 16/09 a cualquier hora.",
   "19": "La bit\u00e1cora muestra 16/09 23:40 hora Colombia porque es la zona del tenant y la que usan la DIAN y el cliente.",
   "2": "C-EMI se aprueba porque no hay hallazgos A abiertos, residuos ni documento fuera de Candidato; sin esta compuerta no se publica.",
   "20": "En UTC dice 17/09 04:40 porque el instante se guarda en UTC; cambia la vista, no el hecho ni el plazo.",
   "5": "Se publica antes de mover el reloj porque el cliente necesita la versi\u00f3n para presentar.",
   "8": "Se fija 23:40 porque la prueba busca el caso l\u00edmite: a\u00fan dentro del d\u00eda colombiano, pero ya en el d\u00eda siguiente en UTC.",
   "9": "Las 23:40 de Colombia son las 04:40 UTC del 17/09: un sistema que contara el plazo en UTC dir\u00eda que ya venci\u00f3."
  },
  "q": "Comprobar que un acuse cargado a las 23:40 del d\u00eda del vencimiento cuenta como en plazo aunque en UTC ya sea el d\u00eda siguiente.",
  "r": "RN-PT-20 (vencimiento = d\u00eda h\u00e1bil del calendario colombiano, sin hora) y regla 9 de ECOREX: fecha del tenant para contar el plazo, UTC para el registro.",
  "s": "Aprueba C-EMI, publica, adelanta el reloj al 16/09/2026 23:40 y, cuando la cliente carga el acuse con fecha de presentaci\u00f3n 16/09, compara esa fecha colombiana con el vencimiento: en plazo. La bit\u00e1cora guarda el registro como 17/09 04:40 UTC."
 },
 "OP06": {
  "p": {
   "1": "Equipo y suplencias muestra socio, gerente y documentador por encargo porque la segregacion de C-EMI se evalua con esos roles (RN-PT-93).",
   "2": "Nueva suplencia abre el formulario con suplente, fechas y motivo porque una delegacion sin fechas ni motivo no seria auditable.",
   "3": "Solo se ofrece a Ricardo como suplente porque la revision independiente del socio no puede recaer en un gerente ni en el documentador (RN-PT-93).",
   "4": "Queda Vigente porque las fechas no superan 60 dias ni se cruzan con otra suplencia; vencera sola el 31/07 sin intervencion de nadie.",
   "5": "La tabla del equipo muestra a Ricardo como suplente para que el gerente sepa a quien pedir la aprobacion mientras Sofia no esta."
  },
  "q": "Dejar cubierta la aprobacion de la emision durante las vacaciones de la socia, delegandola en otro socio por fechas y con motivo.",
  "r": "RN-PT-93 (C-EMI la aprueba un socio distinto del documentador) y la regla de suplencias de la maqueta: solo un socio delega, en otro socio, maximo 60 dias, sin cruces.",
  "s": "Registra la suplencia con suplente, fechas y motivo, valida que el suplente sea socio y que no se cruce con otra, la deja Vigente y la muestra en la tabla del equipo para que todos sepan quien aprueba C-EMI en esas fechas."
 },
 "OP07": {
  "p": {
   "1": "Ricardo abre el encargo porque el boton de aprobar la emision solo le aparece habilitado si es socio del encargo o suplente vigente.",
   "2": "C-EMI se aprueba porque la suplencia esta vigente (15 a 31 de julio) y el documento cumple las condiciones de emision; sin suplencia habria sido rechazado.",
   "3": "La bitacora dice en suplencia de Sofia Socia con las fechas porque la trazabilidad de C-EMI exige saber quien aprobo y con que autoridad (RN-PT-97)."
  },
  "q": "Aprobar la emision del encargo mientras la socia titular esta de vacaciones, dejando claro en la bitacora que se hizo en suplencia.",
  "r": "RN-PT-93 (socio distinto del documentador) y la regla de suplencias de la maqueta: el suplente vigente aprueba con las mismas validaciones de C-EMI.",
  "s": "Verifica que Ricardo tenga suplencia vigente de la socia del encargo en la fecha actual, corre las validaciones de C-EMI (hallazgos A, residuos, Candidato) y registra la aprobacion con el texto en suplencia y el rango de fechas."
 },
 "OP08": {
  "p": {
   "1": "El reloj permite llegar a una fecha posterior al fin de la suplencia para probar que vence de forma automatica.",
   "2": "Se avanzan 5 dias hasta el 20/07 porque la suplencia terminaba el 17/07; tres dias despues ya no debe valer.",
   "3": "El worker dispara 3 flujos porque al avanzar encontro programaciones cuyo dia de inicio ya paso (RN-PT-24); la suplencia tambien se reevalua con la fecha nueva.",
   "4": "Cerrar el reloj fija el 20/07 como fecha vigente para todas las validaciones que siguen.",
   "5": "Ricardo abre el encargo y la ficha ya no lo reconoce como suplente porque la fecha actual supera el fin de la suplencia.",
   "6": "Se bloquea con el motivo porque solo la socia del encargo o un suplente vigente aprueban C-EMI; la suplencia vencio el 17/07 y no se renueva sola.",
   "7": "La suplencia figura Vencida porque el estado se calcula por fechas, no por una accion manual; Sofia tendria que crear otra si la necesita."
  },
  "q": "Comprobar que una suplencia vencida no sigue dando poder de aprobacion y que el sistema explica el motivo del bloqueo.",
  "r": "Regla de suplencias de la maqueta (vence sola por fechas) y RN-PT-93: la C-EMI queda reservada al socio del encargo o a su suplente vigente.",
  "s": "Al pasar el reloj al 20/07 el worker dispara flujos pendientes; al intentar aprobar, el sistema compara la fecha con el fin de la suplencia (17/07), la marca Vencida y bloquea con el motivo, dejando a Sofia como unica aprobadora."
 },
 "OP09": {
  "p": {
   "1": "El gerente abre el encargo porque pedir la aprobacion es parte de su rol de coordinar la emision con el socio.",
   "2": "El enlace se envia a Sofia porque es la socia del encargo (o iria a su suplente vigente); nadie mas puede usarlo y vence en 24 horas.",
   "3": "El relevo a Sofia simula que ella toma su telefono; el sistema evalua el enlace contra el usuario que lo abre.",
   "4": "Pegar un enlace simula abrirlo desde el celular; la pagina es la misma que recibiria por push o por correo.",
   "5": "El enlace lleva el codigo del encargo y un token personal; con ellos el sistema sabe que encargo mostrar y a quien se lo muestra.",
   "6": "La pagina muestra compuertas, hallazgos A y residuos porque la socia debe aprobar con la misma informacion que en el escritorio (RN-PT-88, RN-PT-92).",
   "7": "Aprobar pide una confirmacion adicional porque es una decision que compromete a la firma frente al cliente y a la DIAN.",
   "8": "C-EMI se aprueba porque la huella confirma la identidad y las validaciones pasaron; la bitacora anota desde el celular con la hora (RN-PT-97).",
   "9": "La ficha permite publicar porque C-EMI aprobada es la condicion para generar la version inmutable (RN-PT-89); el enlace usado ya no sirve."
  },
  "q": "Lograr que la socia apruebe la emision desde su telefono, con un enlace personal y confirmacion biometrica, sin perder las validaciones de C-EMI.",
  "r": "RN-PT-93 (socio distinto del documentador), RN-PT-97 (accesos auditados y enlaces con vencimiento) y regla de la maqueta: enlace personal de 24 horas con confirmacion por huella o PIN.",
  "s": "El gerente pide la aprobacion; el sistema genera un enlace unico para la socia del encargo, le presenta en pantalla de celular compuertas, hallazgos y residuos, exige confirmar con la huella, corre las validaciones de C-EMI y anula el enlace usado."
 },
 "OP10": {
  "p": {
   "1": "Pegar un enlace simula que Diego recibio el mensaje reenviado; el sistema no confia en el enlace sino en quien lo abre.",
   "2": "El enlace es el mismo de Sofia; el sistema lo reconoce pero no decide nada hasta saber quien lo abre.",
   "3": "Acceso denegado porque el token esta ligado a Sofia Socia; ademas un documentador no puede aprobar C-EMI por segregacion (RN-PT-93).",
   "4": "Cerrar no borra nada: el enlace sigue vigente para Sofia porque el intento ajeno no lo consume ni lo anula.",
   "5": "El intento queda en la bitacora con usuario y hora porque RN-PT-97 exige auditar cada acceso, exitoso o denegado."
  },
  "q": "Verificar que el enlace de aprobacion enviado a la socia no le sirve a nadie mas y que el intento ajeno queda registrado en el encargo.",
  "r": "RN-PT-97 (toda visualizacion auditada con usuario y fecha) y RN-PT-93 (la aprobacion de C-EMI es personal del socio); regla de la maqueta de enlace personal.",
  "s": "Al abrir el enlace con otro usuario, el sistema compara el token con el socio destinatario, niega el acceso con el motivo, registra el intento en la bitacora del encargo y mantiene el enlace valido para Sofia."
 },
 "P01": {
  "p": {
   "1": "El F5 figura No aplica con motivo porque COMERCIAL EJEMPLO solo tiene compra y venta de inventarios; el sistema lo decidio desde los tipos de operacion.",
   "2": "C-ARR no exige el F5 porque la compuerta solo cuenta formularios que aplican (RN-PT-40); pedir uno que no aplica retrasaria el arranque sin razon."
  },
  "q": "Confirmar que un encargo sin servicios ni intangibles no exige el F5 y que la compuerta C-ARR no lo pide como requisito.",
  "r": "Catalogo de formularios: el F5 (propuesta) queda No aplica si no hay operaciones de servicios (04, 05, 33, 34, 36) ni de intangibles (25, 26, 54, 55); RN-PT-40 define que exige C-ARR.",
  "s": "Al crear el encargo revisa los tipos de operacion y marca el F5 como No aplica con el motivo; C-ARR evalua solo los formularios que aplican y por eso lista como pendientes F1 y MAT sin mencionar el F5."
 },
 "P02": {
  "p": {
   "1": "El F5 abre con los servicios diligenciados pero sin adjunto; el caso prueba la regla de la prueba de prestacion.",
   "2": "Se bloquea porque RN-PT-72 exige demostrar que el servicio se presto; sin esa prueba la DIAN rechaza la deduccion del pago al vinculado.",
   "3": "El archivo queda con RI-01, SHA-256 y antimalware OK porque RN-PT-42 versiona cada evidencia y RN-PT-43 la revisa antes de aceptarla como soporte.",
   "4": "Enviar abre la confirmacion porque el envio es un acto formal del cliente hacia la firma.",
   "5": "La declaracion de veracidad se pide porque el cliente responde por el contenido; al confirmar el F5 queda Enviado y la firma es notificada."
  },
  "q": "Evitar que el cliente envie el F5 de servicios intragrupo sin la prueba de que el servicio realmente se presto.",
  "r": "RN-PT-72: los servicios intragrupo deben acreditar prestacion efectiva, beneficio, no duplicidad y esfuerzo (art. 260-3 par. 2); RN-PT-42 para el archivo con SHA-256 y RI-nn.",
  "s": "Al enviar valida que, si hay servicios, exista la prueba de prestacion; bloquea se\u00f1alando el campo. Al adjuntar, versiona el archivo con huella SHA-256, RI-01 y antimalware, y entonces deja enviar con la declaracion de veracidad."
 },
 "PC01": {
  "p": {
   "1": "El F4 figura Enviado con 0 % porque el avance cuenta solo lo que diligencia el cliente; la primera pregunta la sugiere el sistema a partir de la matriz.",
   "3": "No se acepta porque lleg\u00f3 solo con el encabezado: aceptarlo dejar\u00eda pasar la compuerta de insumos con el financiamiento en blanco, que es el dolor que origin\u00f3 la regla.",
   "5": "Vuelve al cliente con la observaci\u00f3n porque los datos del pr\u00e9stamo los declara quien los conoce; la firma no puede llenarlos por \u00e9l."
  },
  "q": "Que un formulario que lleg\u00f3 sin nada diligenciado no pase como aceptado solo porque figura Enviado.",
  "r": "RN-PT-40 de la nota 13: un formulario obligatorio enviado vac\u00edo (solo el encabezado) no puede quedar Aceptado. Criterio de aceptaci\u00f3n 3 del requerimiento: un F4 con solo el encabezado bloquea C-ARR.",
  "s": "El sistema distingue lo que escribi\u00f3 el cliente de lo que \u00e9l mismo trae del registro o sugiere: si no hay nada propio y faltan obligatorios, no deja aceptar, lo dice con la regla, deja el intento en la bit\u00e1cora y lleva a devolver el formulario."
 },
 "PC02": {
  "p": {
   "1": "La compuerta dice \"Figuran aceptados sin lo obligatorio: F4\" porque un estado heredado de una migraci\u00f3n no prueba que el formulario tenga datos.",
   "2": "La aprobaci\u00f3n se bloquea y queda en la bit\u00e1cora: la socia no puede dar arranque sobre un insumo que no existe.",
   "3": "En Formularios el F4 lleva la marca \"Sin lo obligatorio\" para que el gerente sepa cu\u00e1l devolver al cliente."
  },
  "q": "Que el arranque del estudio no se apruebe porque los formularios dicen \"Aceptado\" cuando uno de ellos no tiene contenido.",
  "r": "RN-PT-40 y criterio de aceptaci\u00f3n 3 del requerimiento: un formulario con solo el encabezado bloquea C-ARR. La compuerta es una decisi\u00f3n de la socia (nota 10).",
  "s": "El sistema, antes de dejar aprobar la compuerta, revisa el contenido de cada formulario aceptado y no solo su estado. Si a alguno le falta lo obligatorio lo nombra en la compuerta, lo marca en la lista y bloquea la aprobaci\u00f3n."
 },
 "PC03": {
  "p": {
   "2": "En Estados financieros solo se puede adjuntar: ninguna firma arranca un estudio sin ellos, as\u00ed que no hay \"no existe\".",
   "3": "En Contratos s\u00ed aparece la brecha porque es frecuente que no haya contrato escrito entre vinculados; el an\u00e1lisis se apoya entonces en la conducta de las partes (RN-PT-52).",
   "4": "La petici\u00f3n forzada se rechaza en el servidor y queda en la bit\u00e1cora: esconder el bot\u00f3n no es el control, el control es que la regla se eval\u00fae al recibir la petici\u00f3n."
  },
  "q": "Que la salida de \"el documento no existe\" no sirva para saltarse los insumos sin los que no hay estudio.",
  "r": "Nota 09: la matriz es la fuente \u00fanica de las operaciones; los estados financieros firmados y la certificaci\u00f3n del art. 118-1 son prueba. La brecha es un estado de la solicitud de anexo (RF-ANX), pensado para documentos que pueden no existir, como un contrato escrito.",
  "s": "El sistema marca en el cat\u00e1logo qu\u00e9 adjuntos admiten brecha (contratos, organigrama, pol\u00edtica del grupo, licencia) y cu\u00e1les nunca (matriz, estados financieros, certificado de existencia, certificaci\u00f3n del 118-1, prueba de la prestaci\u00f3n). En los segundos no ofrece el bot\u00f3n y rechaza la petici\u00f3n aunque llegue forzada."
 },
 "PC04": {
  "p": {
   "3": "Aceptar se bloquea porque la brecha sigue propuesta: el cliente dijo que el documento no existe, pero nadie de la firma ha decidido si se puede trabajar as\u00ed.",
   "4": "Al admitirla queda el nombre de quien la admiti\u00f3: es una decisi\u00f3n de la firma, con responsable.",
   "7": "La compuerta ya avisa \"1 brecha admitida a la vista\" antes de que la socia pulse nada.",
   "8": "Antes de aprobar se abre el resumen de las brechas: la socia decide con la limitaci\u00f3n delante, no se entera despu\u00e9s por la bit\u00e1cora.",
   "9": "La aprobaci\u00f3n deja escrito con qu\u00e9 brechas se dio el arranque, para quien revise el expediente m\u00e1s adelante."
  },
  "q": "Que la socia apruebe el arranque sabiendo qu\u00e9 documentos no existen, y que esa limitaci\u00f3n la haya admitido la firma y no solo declarado el cliente.",
  "r": "Nota 10, P-08: la firma valida cada anexo y decide Aceptado, Devuelto, No aplica o Brecha declarada. C-ARR es decisi\u00f3n de la socia del encargo y exige anexos cargados o brecha declarada.",
  "s": "El sistema no deja aceptar el formulario mientras haya una brecha sin decidir. Admitida, la muestra en la lista de formularios, en la compuerta y, al aprobar C-ARR, en un resumen con el documento, el motivo y qui\u00e9n la admiti\u00f3; la aprobaci\u00f3n queda escrita con esas brechas."
 },
 "PC05": {
  "p": {
   "15": "La firma lee \"Cambi\u00f3: Contratos\" porque el sistema compar\u00f3 la versi\u00f3n devuelta con la reenviada; no tiene que buscar a ojo qu\u00e9 m\u00e1s se movi\u00f3.",
   "4": "No admitir la brecha crea una observaci\u00f3n en Contratos con el motivo: el cliente sabr\u00e1 exactamente qu\u00e9 se le pide.",
   "5": "La MAT vuelve con un solo campo abierto porque el resto ya fue revisado; reabrir todo obligar\u00eda a revisar todo otra vez.",
   "7": "Mario ve qu\u00e9 campo le devolvieron y los dem\u00e1s aparecen bloqueados: no puede cambiar, ni por error, un dato ya revisado.",
   "8": "Al adjuntar el archivo la brecha desaparece: el documento s\u00ed exist\u00eda."
  },
  "q": "Que cuando la firma no admite una brecha el cliente corrija solo eso, sin poder cambiar lo que ya fue revisado, y que la firma vea qu\u00e9 cambi\u00f3.",
  "r": "Nota 10, P-08 (la firma valida y puede devolver) y requerimiento de formularios: la devoluci\u00f3n va por campo y debe verse la diferencia entre versiones.",
  "s": "Al no admitir la brecha el sistema abre una observaci\u00f3n en ese campo. Al devolver guarda la versi\u00f3n devuelta y deja editable solo el campo observado. Al reenviar compara las dos versiones y le dice a la firma qu\u00e9 campos cambiaron."
 },
 "PC06": {
  "p": {
   "1": "Paula ve un encargo de los cuatro del grupo porque la asignaci\u00f3n se hizo para el encargo 2025 de EMPRESA DEMO, no para la empresa entera.",
   "2": "Dentro del encargo solo la MAT y el F4 son suyos; los dem\u00e1s formularios los llena otra persona."
  },
  "q": "Que a una colaboradora del cliente se le pueda encargar un formulario sin abrirle los dem\u00e1s a\u00f1os ni las otras sociedades del grupo.",
  "r": "Nota 09: acceso por encargo (RBAC + ABAC); el rol C-COL diligencia las secciones y carga los anexos que le asignaron.",
  "s": "El sistema guarda la asignaci\u00f3n por encargo y por secci\u00f3n. En el portal de la colaboradora solo aparece el encargo asignado y, dentro de \u00e9l, solo puede diligenciar sus secciones."
 },
 "PC07": {
  "p": {
   "1": "El avance est\u00e1 en 0 % porque nadie ha escrito nada: los datos del registro no cuentan como diligenciados.",
   "2": "La raz\u00f3n social y el NIT vienen del registro porque son datos que la firma ya tiene verificados con el RUT.",
   "3": "El n\u00famero de vinculados est\u00e1 en blanco: si llegara con el dato de la firma, compararlo despu\u00e9s con la matriz no probar\u00eda nada.",
   "4": "Con el primer dato escrito por el cliente el formulario ya tiene contenido propio y el avance empieza a subir."
  },
  "q": "Que lo que el cliente reporta sea de verdad su dato y no una copia de lo que la firma digit\u00f3 al crear el encargo.",
  "r": "Nota 09: los formularios son la fuente de los insumos y la matriz es la fuente \u00fanica de las operaciones. RN-PT-49: el n\u00famero de vinculados y operaciones del F1 se compara con la matriz; esa comparaci\u00f3n solo vale si los dos datos son independientes.",
  "s": "El sistema trae del registro del cliente solo la identificaci\u00f3n (raz\u00f3n social, NIT, actividad, contacto). Las cifras y los conteos llegan en blanco; el avance cuenta \u00fanicamente lo que escribe el cliente, y al revisar la firma ve la diferencia con su estimado."
 },
 "Q01": {
  "p": {
   "1": "El F6 figura No aplica porque el sistema lo marco al crear el encargo: la entidad no pertenece a un grupo multinacional (RN-PT-14).",
   "2": "Reactivar lo pone Pendiente porque la firma puede corregir la marca automatica; desde ese momento cuenta para C-ARR y el cliente lo ve pendiente.",
   "3": "Aparece el cuadro de motivo porque un No aplica manual debe justificarse; la decision queda registrada con quien la tomo y por que.",
   "4": "Con el motivo vuelve a No aplica y deja de contar para la compuerta C-ARR (RN-PT-40) y para los formularios que le faltan al cliente."
  },
  "q": "Que el F6 solo se le exija al cliente cuando pertenece a un grupo multinacional, y que la firma pueda corregir esa marca con motivo.",
  "r": "RN-PT-14 (informe maestro solo con grupo multinacional) y catalogo de formularios: el F6 queda No aplica sin grupo; RN-PT-40 y C-ARR solo exigen los formularios que aplican; el No aplica manual lleva motivo.",
  "s": "Al crear el encargo el sistema marca el F6 No aplica por falta de grupo; si el gerente lo reactiva vuelve a Pendiente y cuenta para C-ARR y el portal; al marcarlo No aplica otra vez exige motivo y registra quien y por que."
 },
 "Q02": {
  "p": {
   "1": "El umbral se evalua con el dato del encargo porque la UVT es parametro del ano gravable (RN-PT-03); el formulario no trae cifras escritas a mano.",
   "2": "Con 5 billones el campo calculado avisa porque la cifra supera 81.000.000 UVT convertidos a pesos; hay informe pais por pais (RN-PT-15).",
   "3": "Enviar abre la confirmacion porque todo envio del cliente exige la declaracion de veracidad de quien lo envia, con nombre y fecha.",
   "4": "Al confirmar, el F6 queda Enviado, la firma recibe el aviso y la bitacora guarda que el grupo supera el umbral del pais por pais."
  },
  "q": "Saber desde el formulario del cliente si el grupo supera el umbral del informe pais por pais y dejar constancia al enviarlo.",
  "r": "RN-PT-15 y articulo 260-5 del ET: informe pais por pais si el grupo tuvo ingresos consolidados de 81.000.000 UVT o mas en el ano anterior; RN-PT-03: la UVT es la del ano gravable, parametro aprobado.",
  "s": "El F6 compara los ingresos consolidados con el umbral en pesos (81.000.000 UVT por la UVT del parametro del encargo), muestra el resultado en un campo calculado y, al enviar, deja el aviso en la bitacora para la firma."
 },
 "R01": {
  "p": {
   "1": "El F2 muestra 40 riesgos en 7 familias porque el analisis funcional exige describir los riesgos asumidos por la entidad; el catalogo los estandariza.",
   "2": "Al marcar Si aparecen probabilidad, impacto y control porque solo los riesgos que aplican se califican; los demas no exigen datos.",
   "3": "La probabilidad va de 1 a 5 porque la escala del catalogo permite comparar riesgos entre familias y entre encargos.",
   "4": "El inherente queda en 20 porque se calcula como probabilidad por impacto (4 x 5) sin considerar todavia los controles.",
   "5": "El residual queda en 12 porque el control Parcial aplica el factor 0,6 sobre 20; el resumen cuenta 1 riesgo que aplica."
  },
  "q": "Calificar un riesgo del F2 y ver como el sistema calcula el riesgo inherente y el residual con el control que lo mitiga.",
  "r": "Catalogo de formularios: F2 con 40 riesgos en 7 familias, inherente = probabilidad x impacto y residual = inherente x factor del control (1, 0,6 o 0,3); analisis de riesgos del DUR 1.2.2.3.2.",
  "s": "Al marcar que el riesgo aplica despliega probabilidad, impacto y control; calcula inherente 4 x 5 = 20 y residual 20 x 0,6 = 12 al elegir control Parcial, y actualiza el resumen que cuenta cuantos riesgos aplican."
 },
 "R02": {
  "p": {
   "1": "El F2 abre con los 40 riesgos calificados salvo uno porque el caso prueba la validacion de completitud antes del envio.",
   "2": "Se bloquea porque un riesgo marcado Si sin probabilidad ni impacto dejaria el inherente sin calcular; el F2 es obligatorio para C-ARR (RN-PT-40).",
   "3": "Al completar la probabilidad la fila sigue se\u00f1alada porque aun falta el impacto; la validacion es campo por campo.",
   "4": "Con el impacto en 3 el inherente se calcula (2 x 3 = 6) y la fila deja de tener error.",
   "5": "Enviar a la firma abre la confirmacion porque un envio es un acto formal del cliente que la firma tomara como insumo.",
   "6": "Se pide la declaracion de veracidad porque el cliente responde por sus datos; al confirmar el F2 queda Enviado y la firma es notificada."
  },
  "q": "Comprobar que el F2 no se envia con un riesgo marcado Si sin calificar, y que al completarlo el envio pasa con la declaracion de veracidad.",
  "r": "Validacion del catalogo del F2 (un riesgo que aplica exige probabilidad e impacto) y RN-PT-40 (formulario obligatorio no puede quedar incompleto); declaracion de veracidad al enviar (CU-15).",
  "s": "Al enviar recorre la matriz y encuentra un riesgo Si sin probabilidad ni impacto; bloquea, cuenta el campo con error y se\u00f1ala la fila. Al completarlo deja enviar, pide la declaracion de veracidad y notifica a la firma."
 },
 "R03": {
  "p": {
   "1": "Formularios lista los enviados por el cliente porque la firma revisa y acepta cada uno antes de la compuerta C-ARR.",
   "2": "El resumen se calcula al abrir porque la firma necesita leer el perfil de riesgo sin recorrer 40 filas; la familia de mayor residual guia el analisis funcional."
  },
  "q": "Leer desde la firma el F2 enviado por el cliente con el resumen calculado: cuantos riesgos aplican y que familia concentra el mayor riesgo residual.",
  "r": "Catalogo del F2: resumen calculado con riesgos que aplican, inherente y residual promedio y familia de mayor residual; alimenta el analisis funcional del informe local (DUR 1.2.2.2.1.5).",
  "s": "Muestra la matriz por familias tal como la envio el cliente y calcula el resumen: 27 riesgos aplican, promedios de inherente y residual y la familia con mayor residual, para que el gerente oriente el analisis de riesgos del capitulo 3."
 },
 "S01": {
  "p": {
   "1": "La pantalla muestra fuente y fecha por bloque porque RN-PT-02 exige que cada cifra legal del a\u00f1o sea rastreable hasta la norma y el d\u00eda en que se verific\u00f3.",
   "10": "La socia abre Par\u00e1metros porque debe ver con sus propios ojos que todos los bloques est\u00e1n completos antes de aprobar.",
   "11": "La aprobaci\u00f3n pasa porque ya ning\u00fan bloque incumple RN-PT-02; con el a\u00f1o aprobado se habilita RN-PT-01 y los encargos del AG 2026 pueden calcular obligaciones.",
   "2": "Aparece el aviso al instante porque el sistema valida el bloque al perder la fecha y anticipa que la aprobaci\u00f3n del a\u00f1o quedar\u00e1 bloqueada por RN-PT-02.",
   "3": "Se cambia de usuaria porque aprobar los par\u00e1metros del a\u00f1o es una decisi\u00f3n reservada a la socia (T-SOC), no a quien los captura.",
   "4": "La socia entra a Par\u00e1metros porque all\u00ed vive el \u00fanico bot\u00f3n de aprobaci\u00f3n del a\u00f1o y el estado de cada bloque que ella debe revisar.",
   "5": "Se niega la aprobaci\u00f3n porque RN-PT-02 es bloqueante: un a\u00f1o con un bloque sin fecha de consulta no puede sustentar c\u00e1lculos de obligaciones ante la DIAN.",
   "6": "Vuelve Laura porque corregir la fecha de consulta es tarea de metodolog\u00eda (T-MET), que es quien consulta la fuente y responde por el dato.",
   "7": "Laura regresa a Par\u00e1metros porque el bloque UVT marcado sigue all\u00ed esperando la fecha que lo completa.",
   "8": "El sistema confirma la fecha porque al guardarla el bloque UVT vuelve a cumplir RN-PT-02 y la condici\u00f3n que bloqueaba la aprobaci\u00f3n desaparece.",
   "9": "Se cambia otra vez a la socia porque la segregaci\u00f3n de funciones impide que quien captura el par\u00e1metro tambi\u00e9n lo apruebe."
  },
  "q": "Comprobar que el a\u00f1o gravable 2026 solo se aprueba cuando cada bloque de par\u00e1metros tiene registrada la fecha en que se consult\u00f3 su fuente normativa.",
  "r": "RN-PT-02 de la nota 13: cada par\u00e1metro guarda fuente normativa y fecha de consulta; sin ellas la aprobaci\u00f3n del a\u00f1o se bloquea (requisito RF-ADM-04).",
  "s": "El sistema revisa los siete bloques del a\u00f1o (UVT, topes, plazos, JNC, formato, festivos, tarifas). Si alguno queda sin fecha de consulta, marca el bloque, avisa a metodolog\u00eda y le niega a la socia el bot\u00f3n de aprobar hasta que se reponga."
 },
 "S02": {
  "p": {
   "1": "Se abre el encargo presentado del AG 2024 porque es el mejor contraste: su a\u00f1o ya cerr\u00f3 y sus topes deben seguir fijos aunque la UVT haya cambiado.",
   "2": "La cabecera muestra UVT 2024 = 47.065 porque RN-PT-03 obliga a usar el par\u00e1metro del a\u00f1o declarado; la vigente aparece al lado solo como referencia.",
   "3": "Se abre el AG 2025 de la misma empresa porque as\u00ed se comprueba que el valor cambia con el a\u00f1o del encargo y no con la fecha de hoy.",
   "4": "La cabecera cambia a 49.799 porque el encargo lee el bloque UVT del AG 2025; la UVT de hoy sigue igual y no interviene en ning\u00fan c\u00e1lculo."
  },
  "q": "Ver que cada encargo calcula sujeci\u00f3n y topes con la UVT de su propio a\u00f1o gravable, no con la vigente el d\u00eda en que se trabaja.",
  "r": "RN-PT-03 de la nota 13, con base en el DUR 1.2.2.1.2: la sujeci\u00f3n y los topes se miden con la UVT del a\u00f1o gravable declarado.",
  "s": "El sistema toma la UVT del par\u00e1metro del a\u00f1o gravable del encargo y la muestra en la cabecera de sujeci\u00f3n; al lado pone la UVT vigente hoy solo como referencia, para que nadie confunda las dos cifras al revisar."
 },
 "S03": {
  "p": {
   "1": "Se abre la matriz porque es la \u00fanica puerta de entrada de operaciones: la sujeci\u00f3n y el 1125 se derivan de lo que aqu\u00ed se registre (RN-PT-80).",
   "2": "Aparece una fila vac\u00eda porque cada operaci\u00f3n se captura individualmente con vinculado, tipo y monto, que luego valida la regla V1 (RN-PT-47).",
   "3": "Al elegir el tipo 61 el sistema lo reconoce como informaci\u00f3n adicional porque la tabla de tipos del 1125 lo clasifica en el grupo 61-63.",
   "4": "El monto se acepta aunque sea grande porque igual debe ir a la declaraci\u00f3n informativa; lo que cambia es su tratamiento en el informe local.",
   "5": "El Resumen lo muestra aparte porque RN-PT-13 manda declararlo sin documentarlo: no suma al tope de 45.000 UVT y por eso las obligaciones no cambian."
  },
  "q": "Entender por qu\u00e9 un pr\u00e9stamo no reflejado en resultados (tipo 61) entra a la declaraci\u00f3n informativa pero no suma para el tope del informe local.",
  "r": "RN-PT-13 de la nota 13, con el DUR 1.2.2.3.2 num. 4: los tipos 61 a 63 se declaran en el 1125 pero no se documentan.",
  "s": "El sistema acepta la fila del tipo 61 en la matriz, pero al recalcular la sujeci\u00f3n la aparta en una fila propia con la leyenda de que se declara y no se documenta, y la excluye de la suma que se compara con 45.000 UVT."
 },
 "S04": {
  "p": {
   "1": "Se abre EMPRESA DEMO porque es un encargo con las cuatro obligaciones activas, lo que permite ver la trazabilidad completa en una sola pantalla.",
   "2": "La tarjeta DI cita RN-PT-10 con patrimonio e ingresos en UVT porque la sujeci\u00f3n nace de superar 100.000 o 61.000 UVT (art. 260-9).",
   "3": "La tarjeta IL cita RN-PT-11 y 12 porque el informe local se activa por tipo de operaci\u00f3n que supere 45.000 UVT, midiendo los pr\u00e9stamos por el principal.",
   "4": "IM cita RN-PT-14 y CbC RN-PT-15 porque el maestro depende de tener IL y ser grupo multinacional, y la notificaci\u00f3n CbC aplica a todo integrante de grupo."
  },
  "q": "Verificar que cada obligaci\u00f3n del encargo deja escrito qu\u00e9 regla la activ\u00f3 y con qu\u00e9 cifra, para poder sustentarla ante cualquier revisi\u00f3n.",
  "r": "RN-PT-16 de la nota 13 (trazabilidad): cada conclusi\u00f3n de sujeci\u00f3n guarda la regla y la cifra que la activ\u00f3, apoyada en RN-PT-10, 11, 12, 14 y 15.",
  "s": "El sistema calcula las cuatro obligaciones (DI, IL, IM y CbC) y debajo de la fuente de cada tarjeta imprime la regla aplicada y la cifra en UVT comparada con su tope, de modo que la conclusi\u00f3n sea auditable sin rehacer el c\u00e1lculo."
 },
 "S05": {
  "p": {
   "1": "Se abre AGRO porque no pertenece a un grupo multinacional: la sujeci\u00f3n no le exige informe maestro y eso crea la diferencia que la regla debe detectar.",
   "2": "Lo exigido por ley aparece fijo porque el alcance contratado nunca puede ser menor que la obligaci\u00f3n legal; solo se puede agregar, no quitar.",
   "3": "Aparece la alerta porque RN-PT-17 detecta que el IM contratado no tiene obligaci\u00f3n legal (RN-PT-14 no se cumple) y deja constancia para que el gerente revise la propuesta."
  },
  "q": "Registrar lo que el cliente contrat\u00f3 y que el sistema avise cuando pide algo que la ley no le exige, sin permitir quitar lo obligatorio.",
  "r": "RN-PT-17 de la nota 13 (propuesta de la firma): si la sujeci\u00f3n calculada difiere del alcance contratado, se alerta al gerente y queda en bit\u00e1cora.",
  "s": "El sistema compara el alcance que marca el gerente con la sujeci\u00f3n calculada. Lo exigido por ley queda fijo y no se puede desmarcar; lo contratado sin obligaci\u00f3n legal se acepta pero genera la alerta RN-PT-17 y una anotaci\u00f3n en la bit\u00e1cora."
 },
 "S06": {
  "p": {
   "1": "Se abre la pesta\u00f1a de vinculados porque el pa\u00eds es un atributo del vinculado y de all\u00ed se deriva la marca JNC de todas sus operaciones.",
   "2": "La nota cita la lista JNC del AG 2025 porque RN-PT-18 exige usar la lista vigente para ese a\u00f1o, que es un par\u00e1metro aprobado y no una tabla fija del c\u00f3digo.",
   "3": "El sistema marca JNC porque Qatar est\u00e1 en la lista del par\u00e1metro; la marca se propaga a las operaciones porque el art. 260-7 les aplica topes y sanciones distintos.",
   "4": "El Resumen muestra la parte JNC del tipo 33 en UVT porque RN-PT-11 exige documentar el tipo si solo la porci\u00f3n JNC supera 10.000 UVT, aunque el total no llegue a 45.000."
  },
  "q": "Ver c\u00f3mo el pa\u00eds de un vinculado, cotejado con la lista JNC del a\u00f1o, cambia la marca, los topes y la parte JNC de la sujeci\u00f3n por tipo.",
  "r": "RN-PT-18 de la nota 13, con el art. 260-7 del ET y el Decreto 1496 de 2024: vinculado en pa\u00eds de la lista JNC vigente del AG recibe marca JNC y topes propios.",
  "s": "El sistema compara el pa\u00eds de cada vinculado con la lista JNC cargada como par\u00e1metro del a\u00f1o gravable. Al coincidir marca JNC al vinculado y sus operaciones, y recalcula la sujeci\u00f3n por tipo mostrando la parte JNC frente al tope de 10.000 UVT."
 },
 "S07": {
  "p": {
   "1": "Se abre el calendario porque all\u00ed convergen los vencimientos de todos los encargos, calculados desde los par\u00e1metros del a\u00f1o y no escritos a mano.",
   "2": "La leyenda explica el d\u00eda h\u00e1bil y cuenta los festivos cargados porque RN-PT-22 exige que el c\u00f3mputo use el cat\u00e1logo del a\u00f1o como par\u00e1metro verificable.",
   "3": "El hito cae 3 d\u00edas h\u00e1biles antes del 9 de septiembre porque RN-PT-23 exige verificar RUT e IFE con esa anticipaci\u00f3n; el 7 de agosto no cuenta por ser festivo.",
   "4": "El aviso aparece 7 d\u00edas antes porque RN-PT-24 fija recordatorios a 7, 3 y 1 d\u00eda, configurables en los par\u00e1metros del a\u00f1o, y el calendario los dibuja por encargo."
  },
  "q": "Confirmar que el calendario define el d\u00eda h\u00e1bil con los festivos del a\u00f1o, ubica el hito RUT/IFE y dibuja los avisos previos al vencimiento.",
  "r": "RN-PT-22 (d\u00eda h\u00e1bil seg\u00fan Ley 51 de 1983), RN-PT-23 (hito RUT e IFE, Res. 227 art. 1.6.4.10) y RN-PT-24 (recordatorios 7, 3 y 1 d\u00eda) de la nota 13.",
  "s": "El sistema cuenta d\u00edas h\u00e1biles de lunes a viernes descontando los festivos del cat\u00e1logo del a\u00f1o de vencimiento, coloca el hito RUT/IFE tres d\u00edas h\u00e1biles antes de vencer y dibuja los avisos con los d\u00edas configurados como par\u00e1metro."
 },
 "S08": {
  "p": {
   "1": "La ficha muestra los tres recordatorios pendientes porque se crean al calcular el vencimiento y solo cambian de estado cuando el worker los env\u00eda.",
   "2": "Se cierra la ficha porque el reloj de la maqueta se controla desde la pantalla general, igual que en producci\u00f3n el worker corre fuera del encargo.",
   "3": "El worker env\u00eda cuatro recordatorios porque al adelantar el reloj varios encargos cruzaron la marca de 7 d\u00edas; cada env\u00edo cita RN-PT-24 para que la bit\u00e1cora sea trazable.",
   "4": "El recordatorio de 7 d\u00edas figura enviado con fecha porque el worker lo marc\u00f3 al despacharlo; los de 3 y 1 d\u00eda siguen pendientes hasta su propia fecha."
  },
  "q": "Comprobar que, al llegar la fecha, el proceso autom\u00e1tico env\u00eda el recordatorio de vencimiento y deja constancia en la bit\u00e1cora del encargo.",
  "r": "RN-PT-24 de la nota 13 (requisito RF-NOT): recordatorios 7, 3 y 1 d\u00eda antes del vencimiento, con los d\u00edas definidos como par\u00e1metro del a\u00f1o.",
  "s": "El sistema guarda los tres recordatorios de cada encargo como pendientes. Un worker que corre al avanzar el reloj compara la fecha actual con el vencimiento, env\u00eda los que ya aplican, los marca como enviados con fecha y escribe la bit\u00e1cora citando RN-PT-24."
 },
 "S09": {
  "p": {
   "1": "Se abre la pesta\u00f1a de vinculados porque la direcci\u00f3n es un dato de identificaci\u00f3n del vinculado que luego viaja a las casillas 54 a 63 del formato 1125.",
   "2": "Cada vinculado trae la direcci\u00f3n de su ficha con su fuente porque RN-PT-32 necesita saber el origen de cada dato para poder comparar fuentes distintas.",
   "3": "Se abre el campo de otra fuente porque el sistema no sobrescribe la direcci\u00f3n existente: cada fuente aporta la suya y se conservan todas para la comparaci\u00f3n.",
   "4": "Aparece la alerta con las dos fuentes porque RN-PT-32 detect\u00f3 que ficha y contrato difieren; mostrar ambas permite resolver la inconsistencia antes de declarar."
  },
  "q": "Registrar la direcci\u00f3n que trae el contrato de un vinculado y que el sistema detecte que no coincide con la de la ficha, mostrando de d\u00f3nde sali\u00f3 cada una.",
  "r": "RN-PT-32 de la nota 13 (requisito RF-CLI-04): m\u00e1s de una direcci\u00f3n distinta para el mismo vinculado produce alerta con la fuente de cada una.",
  "s": "El sistema guarda cada direcci\u00f3n con su fuente (ficha, contrato, MAT). Al guardar una segunda direcci\u00f3n distinta para el mismo vinculado, compara los textos, muestra ambas con su origen y levanta la alerta para que el documentador decida cu\u00e1l es la correcta antes del 1125."
 },
 "S10": {
  "p": {
   "1": "La compuerta muestra una tabla de insumos porque la socia decide con evidencia a la vista, no con un bot\u00f3n a ciegas.",
   "10": "La nota es obligatoria porque a\u00fan faltan insumos de detalle (IM-2 a IM-5) y la socia deja por escrito por qu\u00e9 alcanza con lo que hay.",
   "11": "C-AM queda Aprobada con nombre, fecha y nota: es una decisi\u00f3n de una persona, y el sistema solo la habilita cuando el requisito duro est\u00e1 cumplido.",
   "2": "No se aprueba porque RN-PT-33 es un requisito de ley para el informe maestro: sin saber qui\u00e9n encabeza el grupo no hay archivo maestro que redactar.",
   "5": "Se registra la matriz \u00faltima porque el informe maestro y la notificaci\u00f3n del pa\u00eds por pa\u00eds parten de saber qui\u00e9n encabeza el grupo (RN-PT-14 y 15).",
   "7": "El organigrama entra al expediente con su RI porque el dato del grupo debe tener un documento que lo respalde."
  },
  "q": "Completar la identificaci\u00f3n del grupo multinacional (matriz \u00faltima, matriz directa y soporte) para que la socia pueda decidir la compuerta C-AM del informe maestro.",
  "r": "RN-PT-33 (RF-CLI-05): si hay grupo, matriz \u00faltima y directa deben estar identificadas con documento soporte; mientras falte, C-AM no se puede aprobar. C-AM la decide el socio: \"insumos del grupo suficientes para el archivo maestro\".",
  "s": "El sistema muestra a la socia la lista de insumos del grupo con lo que hay y lo que falta. RN-PT-33 es un requisito duro: sin esos tres datos no la deja aprobar ni con nota. Completados, la socia aprueba y queda su nombre, la fecha y la nota."
 },
 "S11": {
  "p": {
   "1": "Se abre el F1 en el portal porque es el formulario de informaci\u00f3n general del cliente, el primero del encargo y el que alimenta la ficha de la entidad.",
   "2": "Se digita el DV porque RN-PT-30 valida el NIT con el algoritmo m\u00f3dulo 11 de la DIAN y sin DV correcto el formulario no puede avanzar.",
   "3": "El certificado entra con RI, hash SHA-256 y antimalware OK porque RN-PT-42 y 43 exigen versionar cada archivo y verificar que no tenga malware antes de ser soporte.",
   "4": "El llenado de ejemplo existe porque la maqueta simula un cliente diligente; en producci\u00f3n cada campo lo escribe la persona del cliente.",
   "5": "El sistema acepta el texto al escribirlo porque la validaci\u00f3n de marcas de borrador corre al enviar, no al teclear, para no interrumpir la captura.",
   "6": "Se bloquea el env\u00edo porque RN-PT-41 detect\u00f3 la palabra PENDIENTE en funciones: un apunte del preparador no puede llegar a la firma como dato definitivo.",
   "7": "Con el texto definitivo el campo queda limpio porque ya no contiene ninguna de las marcas del diccionario de borrador.",
   "8": "El bot\u00f3n de enviar ahora abre la confirmaci\u00f3n porque la validaci\u00f3n de RN-PT-41 pas\u00f3 y el formulario est\u00e1 completo.",
   "9": "El env\u00edo exige la declaraci\u00f3n de veracidad porque el cliente responde por sus datos; al confirmar, el F1 pasa a Enviado y la firma recibe la notificaci\u00f3n sin cifras (RN-PT-96)."
  },
  "q": "Enviar el F1 desde el portal del cliente y comprobar que un texto con marcas de borrador no pasa hasta reemplazarlo por el texto definitivo.",
  "r": "RN-PT-41 de la nota 13 (requisito RF-FRM-13): marcas de borrador del preparador (PENDIENTE, XXX, TBD, ???, OJO, REVISAR, BORRADOR) detectadas en un env\u00edo lo devuelven.",
  "s": "Al pulsar enviar, el sistema recorre los textos del formulario buscando las marcas t\u00edpicas de borrador. Si encuentra alguna, se\u00f1ala el campo y no deja seguir, porque un formulario con apuntes provisionales contaminar\u00eda el expediente y los borradores de la IA."
 },
 "S12": {
  "p": {
   "1": "Se abre el F1 porque el certificado de existencia es un campo de archivo obligatorio y sirve para probar el flujo completo de carga.",
   "2": "El archivo queda en cuarentena porque el antimalware lo rechaz\u00f3; RN-PT-43 proh\u00edbe que un archivo infectado sea soporte, as\u00ed que el campo sigue vac\u00edo.",
   "3": "Se vuelve a la lista porque el formulario no cambi\u00f3 de estado: sin el certificado v\u00e1lido el F1 sigue en Borrador para el cliente.",
   "4": "Entra el gerente porque el expediente completo, incluida la cuarentena, solo lo ve la firma; el cliente solo recibe el aviso de su propio archivo.",
   "5": "El expediente muestra el registro en cuarentena porque el sistema conserva la evidencia del intento con su hash, en lugar de borrarla, para auditor\u00eda y seguimiento."
  },
  "q": "Ver qu\u00e9 pasa cuando el cliente adjunta un archivo infectado: no debe quedar como soporte y la firma debe enterarse.",
  "r": "RN-PT-43 de la nota 13 (seguridad): archivo con malware va a cuarentena con aviso; se apoya en RN-PT-42 (hash y RI por archivo).",
  "s": "El antimalware revisa cada archivo al cargarlo. Si detecta una amenaza, el sistema lo a\u00edsla en el expediente con estado CUARENTENA, deja el campo del formulario vac\u00edo, avisa al cliente y marca el registro para que el gerente lo vea al abrir el expediente."
 },
 "S13": {
  "p": {
   "1": "Se abre la HDC porque es la fuente \u00fanica de cifras del encargo (RN-PT-80): todo lo que calcule la sujeci\u00f3n o cite el informe sale de aqu\u00ed.",
   "2": "Las cuatro cifras figuran validadas con su fuente porque la HDC exige para cada dato origen (MAT o EEFF) y estado, de modo que ninguna cifra sea an\u00f3nima.",
   "3": "El OCR separa dos cifras validadas y una en bandeja porque RN-PT-45 fija un umbral de confianza: el 62 % del patrimonio no alcanza y requiere ojos humanos.",
   "4": "La cifra espera sin usarse porque un patrimonio mal le\u00eddo cambiar\u00eda la sujeci\u00f3n (RN-PT-10); el bloqueo protege la DI de un error de lectura autom\u00e1tica.",
   "5": "Al validar, el patrimonio entra a la HDC y se propaga porque RN-PT-80 hace que sujeci\u00f3n, cuadre V2 y documento lean la misma celda; RN-PT-81 marca lo dependiente como desactualizado."
  },
  "q": "Leer los estados financieros con OCR y asegurar que solo las cifras confiables, o validadas por una persona, lleguen a la hoja de datos consolidada.",
  "r": "RN-PT-45 (OCR con confianza baja va a bandeja de validaci\u00f3n humana) y RN-PT-80 (AL, AM y DI leen cifras solo de la HDC) de la nota 13.",
  "s": "El sistema extrae las cifras de los EEFF y les asigna confianza. Las altas entran directo a la HDC con su fuente; las bajas esperan en una bandeja sin usarse hasta que el documentador las valide, y solo entonces sujeci\u00f3n, matriz y documento las leen."
 },
 "S14": {
  "p": {
   "1": "La lista aparece sin incumplimientos porque las reglas se recalculan con cada cambio y los datos del encargo son coherentes. Las reglas que la maqueta no puede evaluar lo dicen: No evaluada o Informativa.",
   "11": "R1125-12 pasa a Cumple porque ahora el pa\u00eds es Colombia y el vinculado tiene NIT.",
   "12": "El paquete se genera con sus totales porque ya ninguna regla bloquea.",
   "2": "R1125-12 figura como No aplica porque la regla solo se eval\u00faa cuando existe un vinculado con tipo de vinculaci\u00f3n 6; sin zona franca no hay qu\u00e9 validar.",
   "3": "Se va a Vinculados porque el tipo de vinculaci\u00f3n y el pa\u00eds se capturan en el vinculado, no en la operaci\u00f3n, y de all\u00ed los lee la regla.",
   "4": "Se agrega un vinculado nuevo porque la prueba necesita un caso de zona franca sin alterar los vinculados del exterior que ya cumplen.",
   "5": "El sistema acepta la combinaci\u00f3n al guardar porque la validaci\u00f3n del 1125 corre en la lista de chequeo, que es donde se ve el efecto completo del dato.",
   "6": "R1125-12 pasa a Incumple porque un usuario de zona franca es una entidad colombiana: su pa\u00eds debe ser Colombia y su documento un NIT (documento 31).",
   "7": "El paquete no se genera porque RN-PT-50 hace bloqueante cualquier R1125 incumplida: la DIAN rechazar\u00eda un registro de zona franca con pa\u00eds extranjero.",
   "8": "Se vuelve a Vinculados porque la correcci\u00f3n se hace en el dato de origen; la lista de chequeo solo refleja, nunca edita.",
   "9": "Con pa\u00eds Colombia el vinculado queda coherente porque la zona franca es territorio nacional con r\u00e9gimen tributario especial, lo que explica el tipo de vinculaci\u00f3n 6.",
   "10": "Se escribe el NIT porque con vinculaci\u00f3n 6 el formato exige documento 31: la regla revisa pa\u00eds y NIT, no solo el pa\u00eds."
  },
  "q": "Ver que la lista de chequeo del formato 1125 detiene el paquete de la declaraci\u00f3n cuando una regla incumple y lo libera al corregir el dato.",
  "r": "RN-PT-50 de la nota 13 y la regla R1125-12 del formato: el vinculado con tipo de vinculaci\u00f3n 6 (zona franca) lleva NIT (documento 31) y pa\u00eds Colombia.",
  "s": "El sistema eval\u00faa las reglas R1125 con los datos de la matriz y los vinculados. Cualquier regla en estado Incumple bloquea el paquete y muestra el motivo. Las que dependen de datos que la maqueta no captura aparecen como No evaluada, y las que no pueden fallar en la matriz como Informativa; R1125-15 se resuelve con la verificaci\u00f3n cruzada del documento."
 },
 "S15": {
  "p": {
   "1": "Se abre el bloque de conducta frente a contrato porque el an\u00e1lisis funcional debe partir de lo que las partes hacen en la realidad, no solo de lo pactado.",
   "2": "El registro se guarda como divergencia porque el sistema compara el texto de la conducta con el del contrato y detecta funciones que el contrato no prev\u00e9.",
   "3": "Se va a Documento porque el efecto de RN-PT-52 se materializa en el informe local, que es donde la DIAN leer\u00e1 la descripci\u00f3n de la operaci\u00f3n.",
   "4": "Se elige el 3.1 porque ese nodo describe las operaciones con vinculados y es el que debe reflejar la conducta efectiva de cada una.",
   "5": "El borrador sale con la marca de validaci\u00f3n porque RN-PT-52 exige se\u00f1alar la divergencia; adem\u00e1s queda como borrador IA hasta que una persona lo acepte (RN-PT-84)."
  },
  "q": "Registrar que la conducta real de las partes difiere del contrato y asegurar que el borrador del informe lo marque para validaci\u00f3n.",
  "r": "RN-PT-52 de la nota 13, con las Directrices OCDE 1.45 y el requisito RF-DAT-04: la conducta efectiva prevalece sobre el contrato y la divergencia queda como validaci\u00f3n.",
  "s": "El sistema guarda por operaci\u00f3n la conducta observada junto al contrato. Al redactar el nodo 3.1 con IA, compara ambos y, si difieren, inserta la marca de validaci\u00f3n con la regla para que una persona confirme el an\u00e1lisis funcional antes de aceptar el borrador."
 },
 "S16": {
  "p": {
   "1": "Se abre el an\u00e1lisis porque all\u00ed vive el F-C3, el formulario interno donde la firma fija m\u00e9todo, parte analizada e indicador del encargo.",
   "2": "La sugerencia queda registrada como consulta porque RN-PT-60 proh\u00edbe que la IA decida; el registro deja trazabilidad de qu\u00e9 propuso y cu\u00e1ndo.",
   "3": "Los selectores no cambian porque el panel de la IA est\u00e1 desconectado de ellos a prop\u00f3sito: la \u00fanica forma de fijar el m\u00e9todo es que la persona lo elija.",
   "4": "La justificaci\u00f3n con los cuatro criterios se exige porque RN-PT-61 y el art. 260-3 piden sustentar el m\u00e9todo elegido y descartar los dem\u00e1s.",
   "5": "Los motivos tipo se cargan de la biblioteca porque la firma estandariza el descarte de m\u00e9todos; el aviso pide revisarlos para que no se acepten a ciegas.",
   "6": "El an\u00e1lisis econ\u00f3mico queda completo porque el F-C3 qued\u00f3 completo y decidido por una persona; la bit\u00e1cora cita RN-PT-60 con el nombre de quien guard\u00f3."
  },
  "q": "Pedir una sugerencia de m\u00e9todo a la IA y comprobar que la decisi\u00f3n sobre m\u00e9todo, parte analizada e indicador sigue siendo de la persona en el F-C3.",
  "r": "RN-PT-60 de la nota 13 (ERS 6.9.1): m\u00e9todo, parte analizada y PLI los decide una persona en el F-C3; la IA no decide. La justificaci\u00f3n sigue RN-PT-61.",
  "s": "El sistema muestra la sugerencia de la IA en un panel aparte y la registra como consulta, sin tocar los selectores. Al guardar el F-C3 exige la justificaci\u00f3n con cuatro criterios y el descarte de otros m\u00e9todos, anota qui\u00e9n decidi\u00f3 y deja completo el chequeo del an\u00e1lisis econ\u00f3mico."
 },
 "S17": {
  "p": {
   "1": "Se abre el bloque de commodities porque la norma trata estas operaciones de forma especial: el precio se prueba contra cotizaciones p\u00fablicas, no contra m\u00e1rgenes.",
   "2": "El sistema pide PC y cuatro datos porque RN-PT-62 recoge el art. 260-3: para commodities el m\u00e9todo de precio comparable es obligatorio y debe documentarse c\u00f3mo se fij\u00f3 el precio.",
   "3": "La pol\u00edtica de precios se exige porque la DIAN debe poder entender la regla con que la compa\u00f1\u00eda y su vinculado acordaron el valor.",
   "4": "La f\u00f3rmula se exige porque conecta la cotizaci\u00f3n de referencia con el precio pactado (primas, descuentos, calidad) y permite recalcularlo.",
   "5": "La fecha de fijaci\u00f3n se exige porque el precio de un commodity depende del d\u00eda de la cotizaci\u00f3n; sin fecha no hay comparable verificable.",
   "6": "Aparece la alerta B porque RN-PT-63 recoge la sentencia 28256 de 2025: un PC sostenido solo en aval\u00faos t\u00e9cnicos es dif\u00edcil de defender frente a cotizaciones p\u00fablicas.",
   "7": "El indicador se vac\u00eda porque RN-PT-64 y la regla R1125-06 establecen que con PC no se reporta PLI; dejarlo lleno ser\u00eda un error en el 1125.",
   "8": "Las observaciones desaparecen porque la cotizaci\u00f3n p\u00fablica es la fuente que la norma espera para PC; la operaci\u00f3n queda sin errores A ni alertas B."
  },
  "q": "Documentar una operaci\u00f3n de commodity con el m\u00e9todo de precio comparable y sus cuatro datos obligatorios, viendo c\u00f3mo reacciona el sistema a la fuente de precio.",
  "r": "RN-PT-62 (commodity exige PC con pol\u00edtica, f\u00f3rmula, fecha de fijaci\u00f3n y fuente; art. 260-3 num. 1 lit. b), RN-PT-63 (solo aval\u00faos alerta, CE 28256/2025) y RN-PT-64 (con PC el PLI queda vac\u00edo).",
  "s": "Al marcar una operaci\u00f3n como commodity, el sistema exige el m\u00e9todo PC y cuatro datos; otro m\u00e9todo sin justificaci\u00f3n da error A. Si la fuente es un aval\u00fao muestra la alerta B de defensibilidad, y al pasar a PC vac\u00eda el indicador porque no aplica."
 },
 "S18": {
  "p": {
   "1": "Se abre el an\u00e1lisis porque all\u00ed est\u00e1n los comparables con su fuente, fecha de consulta y a\u00f1os de datos, campos que RN-PT-65 exige por cada uno.",
   "2": "Aparece la alerta porque los 10 comparables traen datos 2023-2025 mientras la parte analizada es del AG 2025; RN-PT-66 solo lo permite con justificaci\u00f3n.",
   "3": "La alerta pasa a Justificado porque RN-PT-66 es una alerta y no un bloqueo: el uso de varios a\u00f1os es v\u00e1lido si se explica, por ejemplo para suavizar ciclos."
  },
  "q": "Detectar que los comparables usan datos de varios a\u00f1os frente a una parte analizada de un solo a\u00f1o y dejar escrita la justificaci\u00f3n.",
  "r": "RN-PT-66 de la nota 13, con el DUR 1.2.2.2.1.5: la parte analizada usa datos del a\u00f1o gravable; comparables plurianuales solo con justificaci\u00f3n.",
  "s": "El sistema compara los a\u00f1os de datos de cada comparable con el a\u00f1o gravable del encargo. Si hay comparables plurianuales muestra la alerta y abre un campo de justificaci\u00f3n; al escribirla la alerta pasa a Justificado y queda en el expediente para sustentar el rango."
 },
 "S19": {
  "p": {
   "1": "Se abre el bloque de rango y ajuste porque las cifras que alimentan el c\u00e1lculo vienen de la HDC (RN-PT-80) y aqu\u00ed se ve su efecto.",
   "2": "La tabla tiene exactamente m\u00ednimo, Q1, mediana, Q3 y m\u00e1ximo porque RN-PT-70 fija esas cinco filas y r\u00f3tulos para que la revisi\u00f3n de calidad sea uniforme.",
   "3": "El ajuste va a la mediana porque RN-PT-68 recoge el art. 260-3 y el Oficio 2703 de 2024: fuera del rango el valor de plena competencia es la mediana.",
   "4": "El ajuste se compara con los egresos del tipo 30 porque RN-PT-69 impide ajustar m\u00e1s de lo pagado a vinculados por ese tipo; si la propuesta lo excede, el sistema la limita a ese tope y lo dice. El ajuste es uno solo para el tipo analizado, no proporcional a cada operaci\u00f3n."
  },
  "q": "Revisar el rango intercuartil y el ajuste a la mediana, confirmando que el ajuste no supera los egresos con vinculados del tipo de operaci\u00f3n.",
  "r": "RN-PT-69 (ajuste no excede egresos del tipo; sin ajustes proporcionales con TU, Concepto 16119/2025 por verificar) y RN-PT-70 (tabla de 5 filas fijas) de la nota 13, con RN-PT-67 y 68.",
  "s": "El sistema calcula el rango con el algoritmo del DUR, lo muestra en cinco filas fijas y, si el resultado queda fuera, lleva el valor a la mediana (casilla 86). Luego compara el ajuste con los egresos con vinculados del tipo principal y lo limita."
 },
 "S20": {
  "p": {
   "1": "Se abre el an\u00e1lisis de SERVICIOS PRUEBA porque es un encargo de servicios donde la segmentaci\u00f3n de los EEFF es habitual para aislar la operaci\u00f3n analizada.",
   "2": "La justificaci\u00f3n del m\u00e9todo se escribe antes porque RN-PT-61 la exige para guardar el F-C3; sin ella la compuerta no puede evaluarse.",
   "3": "Los motivos tipo se cargan de la biblioteca porque el descarte de m\u00e9todos se estandariza; el aviso pide revisarlos porque la decisi\u00f3n es de la persona (RN-PT-60).",
   "4": "El an\u00e1lisis queda completo porque el F-C3 est\u00e1 completo y en ese momento no declara segmentaci\u00f3n, as\u00ed que RN-PT-71 no aplica.",
   "5": "Queda incompleto porque al marcar segmentaci\u00f3n RN-PT-71 exige tres soportes que el expediente no tiene; el mensaje los enumera para que se sepa qu\u00e9 cargar.",
   "6": "La certificaci\u00f3n entra al expediente porque el revisor fiscal o contador debe avalar que la segmentaci\u00f3n refleja la contabilidad; es el primero de los tres requisitos.",
   "7": "Los EEFF firmados por el representante legal se cargan porque la norma exige que la compa\u00f1\u00eda asuma la responsabilidad de las cifras segmentadas.",
   "8": "Vuelve a quedar completo porque con las hojas de trabajo se completan los tres soportes de RN-PT-71 y la DIAN podr\u00e1 reconstruir c\u00f3mo se separaron las cifras."
  },
  "q": "Guardar el F-C3 y luego declarar que el an\u00e1lisis usa estados financieros segmentados, viendo qu\u00e9 soportes exige el sistema para darlo por completo.",
  "r": "RN-PT-71 de la nota 13, con el DUR 1.2.2.2.1.5 par\u00e1grafo: EEFF segmentados certificados por revisor fiscal o contador, firmados por el representante legal y con hojas de trabajo conservadas.",
  "s": "El sistema da por completo el an\u00e1lisis econ\u00f3mico al guardar el F-C3. Si el documentador marca segmentaci\u00f3n, lo recalcula y lo deja incompleto hasta encontrar la certificaci\u00f3n, los EEFF firmados por el representante legal y las hojas de trabajo; con los tres archivos vuelve a verde."
 },
 "S21": {
  "p": {
   "1": "Se abre la pesta\u00f1a de vinculados porque el pa\u00eds y la condici\u00f3n JNC se definen en el vinculado y de all\u00ed se derivan las exigencias documentales.",
   "10": "Todos los costos se registran porque el par\u00e1grafo 3 del art. 260-7 pide la totalidad de costos y gastos de la contraparte, no una muestra.",
   "11": "El detalle de costos entra como archivo con RI porque RN-PT-91 y 42 exigen que cada afirmaci\u00f3n tenga evidencia referenciada y versionada en el expediente.",
   "12": "Se vuelve a Documento porque ya se completaron los insumos y corresponde verificar que el bloqueo desapareci\u00f3.",
   "13": "Se elige otra vez el 3.1 porque el nodo reeval\u00faa sus insumos al abrirse y ahora la JNC figura completa.",
   "14": "La IA redacta porque RN-PT-74 ya se cumple; el resultado queda como borrador IA hasta que una persona lo acepte (RN-PT-84).",
   "2": "El sistema marca JNC y abre el bloque de pagos porque Qatar est\u00e1 en la lista del a\u00f1o (RN-PT-18) y Muestra Chemicals recibe egresos, lo que activa RN-PT-74.",
   "3": "Se va a Documento porque el efecto de la regla se ve donde m\u00e1s importa: el informe local que la DIAN revisar\u00e1.",
   "4": "Los insumos del 3.1 muestran la JNC pendiente porque el nodo lee el estado de los vinculados antes de redactar y avisa lo que impedir\u00e1 el borrador.",
   "5": "La redacci\u00f3n se bloquea porque RN-PT-74 es bloqueante de nodo: sin funciones, activos, riesgos y costos de la contraparte el pago a JNC no es deducible ni defendible.",
   "6": "Se vuelve a Vinculados porque la informaci\u00f3n de la contraparte se documenta en el vinculado JNC, no en el texto del informe.",
   "7": "Las funciones se documentan primero porque el art. 260-7 exige demostrar qu\u00e9 hace realmente la entidad en la jurisdicci\u00f3n no cooperante.",
   "8": "Los activos se registran porque sin activos propios la contraparte dif\u00edcilmente justifica el precio cobrado; es el segundo punto exigido.",
   "9": "Los riesgos se documentan porque la norma quiere ver si la contraparte asume riesgos reales o solo recibe el pago."
  },
  "q": "Lograr redactar el nodo 3.1 cuando un vinculado pasa a jurisdicci\u00f3n no cooperante y recibe pagos, documentando primero lo que la ley exige de la contraparte.",
  "r": "RN-PT-74 de la nota 13, con el art. 260-7 par\u00e1grafo 3 del ET: pagos a JNC o RTP exigen documentar funciones, activos, riesgos y la totalidad de los costos de la contraparte.",
  "s": "Al marcar un vinculado como JNC con egresos, el sistema abre el bloque de pagos a JNC y bloquea la redacci\u00f3n del 3.1 hasta tener los cuatro puntos y el detalle de costos adjunto; el mensaje enumera lo que falta y luego la IA redacta."
 },
 "S22": {
  "p": {
   "1": "Se abre el F1 porque sus campos de texto libre (funciones, descripci\u00f3n del negocio) son los que despu\u00e9s alimentan los borradores de la IA.",
   "10": "El campo trae la marca porque el detector de RN-PT-83 reconoci\u00f3 la frase dirigida a la IA; la marca avisa al revisor y garantiza que la IA la leer\u00e1 como dato.",
   "11": "El F1 se acepta porque el texto es v\u00e1lido como dato; la bit\u00e1cora registra la marca RN-PT-83 para que conste que no se us\u00f3 como instrucci\u00f3n.",
   "2": "Se digita el DV porque RN-PT-30 valida el NIT con m\u00f3dulo 11 antes de permitir avanzar en el formulario.",
   "3": "El certificado entra con RI, hash y antimalware OK porque RN-PT-42 y 43 versionan y verifican cada archivo antes de aceptarlo como soporte.",
   "4": "El llenado de ejemplo existe en la maqueta para completar r\u00e1pido los campos que no son objeto de la prueba.",
   "5": "El sistema acepta el texto porque RN-PT-83 no censura al cliente: lo que escriba es su declaraci\u00f3n y se conserva tal cual como dato.",
   "6": "El env\u00edo no se bloquea porque una frase con forma de instrucci\u00f3n no es una marca de borrador (RN-PT-41); el control de RN-PT-83 act\u00faa en la revisi\u00f3n y en la IA.",
   "7": "La declaraci\u00f3n de veracidad se exige porque el cliente responde por el contenido; el F1 pasa a Enviado y la firma recibe aviso sin cifras (RN-PT-96).",
   "8": "Entra el gerente porque la revisi\u00f3n y aceptaci\u00f3n de formularios es de la firma; el cliente nunca ve las marcas internas (RN-PT-95).",
   "9": "Se abren los formularios del encargo porque all\u00ed la firma ve los enviados pendientes de aceptar con sus validaciones."
  },
  "q": "Comprobar que un texto del cliente redactado como orden para la IA se trata como un dato m\u00e1s, se marca al revisar y queda registrado al aceptar.",
  "r": "RN-PT-83 de la nota 13 (requisito RF-IA-06): el contenido del cliente son datos, nunca instrucciones para la IA; complementa RN-PT-84 sobre borradores IA.",
  "s": "El sistema busca en los textos enviados frases con forma de instrucci\u00f3n dirigida a la IA. No las bloquea: las guarda como dato, las marca para el revisor de la firma y, al aceptar el formulario, anota en la bit\u00e1cora que se trat\u00f3 como dato."
 },
 "S23": {
  "p": {
   "1": "La secci\u00f3n lleva BORRADOR porque su estado no es Aprobado; RN-PT-89 impide que un texto sin aprobar parezca definitivo si alguien lo imprime.",
   "2": "La vista previa lleva la marca en todas las p\u00e1ginas porque basta una secci\u00f3n sin aprobar para que el informe completo no pueda circular como final.",
   "3": "Se cierra la vista previa porque es solo lectura; nada de lo que se ve all\u00ed se puede editar ni publicar desde ese modo.",
   "4": "El documento de FARMA DEMOSTRATIVA aparece inmutable porque ya fue publicado: RN-PT-89 congela el contenido y solo permite nuevas versiones, no ediciones.",
   "5": "La vista previa sale sin marca y con versi\u00f3n y huella porque el publicado es el entregable oficial; la huella permite probar que el PDF entregado es el mismo."
  },
  "q": "Distinguir a simple vista un informe en construcci\u00f3n de uno publicado: marca de agua en lo no aprobado, versi\u00f3n y huella en lo publicado.",
  "r": "RN-PT-89 de la nota 13 (requisitos RF-DOC-04 y 05): marca de agua BORRADOR en todo lo no aprobado; lo publicado es inmutable.",
  "s": "El sistema revisa el estado de cada secci\u00f3n y de la versi\u00f3n del informe. Mientras algo no est\u00e9 aprobado, secci\u00f3n y vista previa llevan la marca BORRADOR; al publicar congela el contenido, retira la marca y muestra versi\u00f3n y huella para probar que no cambi\u00f3."
 },
 "S24": {
  "p": {
   "1": "Se abre el mapa de los 30 numerales porque la cobertura legal se eval\u00faa contra la estructura del DUR, no contra el \u00edndice que la firma quiera.",
   "2": "IL-1.8 aparece sin cubrir porque el encargo est\u00e1 anclado a la biblioteca v2 (RN-PT-04) y el nodo 2.8 que lo cubre solo existe desde la v3.",
   "3": "La verificaci\u00f3n se detiene porque RN-PT-90 es bloqueante: un informe que omite un numeral exigido sin explicaci\u00f3n expone al cliente a sanci\u00f3n por documentaci\u00f3n incompleta.",
   "4": "Se pulsa No aplica porque la compa\u00f1\u00eda no tiene coberturas; la norma admite omitir el numeral si se declara expresamente que no aplica.",
   "5": "El numeral queda cubierto porque RN-PT-90 acepta No aplica solo con motivo escrito; as\u00ed la omisi\u00f3n es una decisi\u00f3n documentada y no un olvido."
  },
  "q": "Asegurar que cada numeral exigido del informe local est\u00e9 cubierto por un nodo o marcado como No aplica con motivo antes de pasar a Candidato.",
  "r": "RN-PT-90 de la nota 13, con el contenido del informe local del DUR 1.2.2.2.1.1 (nota 04): cada numeral IL-x tiene nodo o No aplica con motivo; bloquea Candidato.",
  "s": "El sistema mantiene un mapa de los 30 numerales del informe local contra los nodos de la biblioteca anclada al encargo. Si un numeral queda sin nodo detiene la verificaci\u00f3n cruzada y exige agregar el nodo o marcar No aplica con motivo."
 },
 "S25": {
  "p": {
   "1": "La socia va a Par\u00e1metros porque la copia hacia 2026 depende de que ese a\u00f1o est\u00e9 aprobado; sin eso RN-PT-01 impide activar encargos.",
   "2": "La aprobaci\u00f3n habilita el AG 2026 porque todos sus bloques cumplen RN-PT-02; desde ahora los encargos de ese a\u00f1o pueden calcular obligaciones.",
   "3": "Entra el gerente porque crear y configurar encargos es responsabilidad del gerente (T-GER), no de la socia que aprueba par\u00e1metros.",
   "4": "Se abre EMPRESA DEMO porque es el encargo origen cuya configuraci\u00f3n (vinculados, tipos, m\u00e9todo, equipo) se quiere reutilizar en 2026.",
   "5": "El di\u00e1logo enumera qu\u00e9 se copia y qu\u00e9 no porque RN-PT-99 obliga a que el usuario entienda que montos, formularios, archivos y documento no viajan.",
   "6": "Solo se ofrece el AG 2026 porque es el \u00fanico a\u00f1o destino con par\u00e1metros aprobados; un a\u00f1o sin aprobar no aparece en la lista.",
   "7": "El encargo nuevo nace en Borrador con tipos sin montos porque RN-PT-99 copia la estructura y deja que las cifras del nuevo a\u00f1o lleguen por la MAT y los formularios.",
   "8": "Los formularios aparecen pendientes y sin archivos porque el contenido del a\u00f1o anterior no se copia; cada a\u00f1o el cliente vuelve a declarar y a soportar."
  },
  "q": "Arrancar el encargo del a\u00f1o siguiente a partir del actual, llevando la configuraci\u00f3n completa pero ninguna cifra, archivo ni texto del a\u00f1o anterior.",
  "r": "RN-PT-99 de la nota 13 (requisito RF-ENC-06): copiar un encargo copia configuraci\u00f3n, nunca contenido; solo hacia a\u00f1os con par\u00e1metros aprobados (RN-PT-01).",
  "s": "El sistema ofrece copiar la configuraci\u00f3n solo hacia a\u00f1os con par\u00e1metros aprobados. Crea el encargo nuevo en Borrador con cliente, vinculados, tipos de operaci\u00f3n, m\u00e9todo, alcance, equipo y programaciones, y deja montos en cero, formularios y expediente vac\u00edos, sin documento ni hallazgos."
 },
 "T01": {
  "p": {
   "1": "La MAT devuelta abre en la hoja 10 porque all\u00ed el cliente declara ingresos, costos, patrimonio y egresos con vinculados seg\u00fan los EEFF firmados: la base de V2.",
   "2": "Enviar abre la declaraci\u00f3n de veracidad porque las cifras de la hoja 10 son declaraci\u00f3n del cliente y la firma las contrastar\u00e1.",
   "3": "La MAT queda Enviada y sus cifras pasan a la HDC porque RN-PT-80 exige que matriz, rango y documento lean de una sola fuente de datos.",
   "4": "Entra Diego porque revisar la matriz y sus validaciones es tarea del documentador (T-DOC).",
   "5": "V2 se\u00f1ala la diferencia (3.100 contra 2.000) con la celda porque RN-PT-48 compara los totales de la matriz con los EEFF; es alerta porque puede explicarse, pero debe resolverse antes del paquete DI."
  },
  "q": "Que la cifra de egresos con vinculados que el cliente declara desde sus estados financieros llegue al encargo y sirva para detectar diferencias con la matriz de operaciones.",
  "r": "RN-PT-48: la validaci\u00f3n V2 cruza los totales de la matriz con los EEFF firmados con tolerancia configurable y se\u00f1ala la celda; RN-PT-80: la HDC es la \u00fanica fuente de cifras del encargo.",
  "s": "Al enviar la MAT, el sistema toma la hoja 10 (cuadre con los EEFF), lleva sus cifras a la HDC del encargo y recalcula V2: la matriz suma 3.100 millones frente a 2.000 declarados y la diferencia aparece como alerta con su celda."
 },
 "U01": {
  "p": {
   "1": "Formularios muestra ocho entradas porque el catalogo oficial del requerimiento es F1 a F6, MAT y F-C3 (FORX-201 a FORX-208).",
   "2": "Se abre el F1 porque es el analisis funcional, el formulario que mas nodos del informe local alimenta.",
   "3": "Se selecciona Funciones principales porque es un campo con destino al documento, no solo un campo de control interno.",
   "4": "La clave F1.2.4.funciones es estable porque codifica formulario, seccion legal (2.4) y campo; renombrar el rotulo no rompe reglas ni plantillas.",
   "5": "Datos muestra destino nodo 2.5 porque ese numeral del informe local (funciones, activos y riesgos) se redacta con este campo del F1."
  },
  "q": "Comprobar que cada campo del catalogo de formularios tiene una clave estable y un destino claro dentro del informe local.",
  "r": "Nota 09 del requerimiento (RF-FRM): catalogo F1 a F6, MAT y F-C3 con codigos FORX-201 a 208; cada campo con clave formulario.seccion.campo y destino al nodo del documento.",
  "s": "El constructor lista los ocho formularios y, por campo, muestra en Diseno la clave estable (F1.2.4.funciones) y en Datos el nodo que alimenta (2.5), para que la IA y el documento lean el dato aunque cambie el rotulo."
 },
 "h1": {
  "p": {
   "1": "Cada cifra muestra su fuente legal porque RN-PT-02 exige fuente normativa y fecha de consulta; la UVT la fija la DIAN por resoluci\u00f3n cada a\u00f1o.",
   "10": "El calendario calcula porque RN-PT-20 fija el vencimiento en el n-\u00e9simo d\u00eda h\u00e1bil de septiembre seg\u00fan el \u00faltimo d\u00edgito del NIT, y RN-PT-21 el pa\u00eds por pa\u00eds de quien lo presenta al d\u00e9cimo d\u00eda h\u00e1bil de diciembre.",
   "2": "Los festivos del AG 2026 son los de 2027 porque las obligaciones vencen el a\u00f1o siguiente al gravable (RN-PT-20) y el d\u00eda h\u00e1bil se cuenta sin festivos (RN-PT-22).",
   "3": "Las tarifas de sanci\u00f3n son par\u00e1metros porque la ley que las fija (art. 260-11) puede cambiar de un a\u00f1o a otro; lo que cambia cada a\u00f1o sin reforma es el valor de la UVT; la calculadora usa las del a\u00f1o gravable del encargo.",
   "4": "La fuente se pide en ese momento porque una tarifa distinta de la que trae la ley no puede seguir citando la ley: quien apruebe debe ver de d\u00f3nde sale la cifra nueva.",
   "5": "Se bloquea porque la segregaci\u00f3n de funciones (pr\u00e1ctica de la firma) separa a quien prepara las cifras de quien las aprueba; as\u00ed un error no pasa sin una segunda mirada.",
   "7": "El asistente se detiene porque RN-PT-01 proh\u00edbe activar encargos de un a\u00f1o sin par\u00e1metros aprobados: sin UVT aprobada la sujeci\u00f3n no es confiable.",
   "9": "Queda Aprobado con qui\u00e9n y cu\u00e1ndo porque la aprobaci\u00f3n del socio es un acto auditable; desde ah\u00ed los encargos del a\u00f1o pueden crearse."
  },
  "q": "Dejar aprobados los par\u00e1metros del a\u00f1o gravable 2026, con fuente legal en cada cifra, para que la firma pueda crear encargos y calcular vencimientos.",
  "r": "RN-PT-01 (no se activa encargo sin par\u00e1metros aprobados), RN-PT-02 (fuente y fecha por par\u00e1metro) y segregaci\u00f3n de funciones: quien prepara no aprueba; vencimientos seg\u00fan D. 2229/2023 (RN-PT-20 y 21).",
  "s": "El sistema guarda cada par\u00e1metro con su fuente, impide que metodolog\u00eda apruebe lo que prepar\u00f3, bloquea el asistente de encargos del a\u00f1o en borrador y, aprobado el a\u00f1o, calcula los vencimientos por d\u00edgito del NIT."
 },
 "h10": {
  "p": {
   "2": "El hallazgo no se guarda porque RN-PT-91 exige referencia RI-nn: sin evidencia del expediente no hay forma de verificar ni corregir lo se\u00f1alado.",
   "3": "La capa (C2) entra al c\u00f3digo del hallazgo: nace como C2-1 y as\u00ed se cita en la matriz de hallazgos. Sin capa no se guarda.",
   "4": "El sem\u00e1foro pasa a rojo porque RN-PT-92 lo define as\u00ed con un A abierto; B da amarillo y C o D no lo cambian.",
   "5": "El documentador no aprueba porque RN-PT-93 reserva C-EMI a un socio distinto de quien document\u00f3: nadie revisa su propio trabajo.",
   "6": "C-EMI no pasa porque la nota 10 devuelve a elaboraci\u00f3n mientras haya un hallazgo A abierto; el sem\u00e1foro rojo lo refleja (RN-PT-92).",
   "7": "La socia no cierra porque el control de cierre es de calidad (PRO-RAL-01): quien encontr\u00f3 el hallazgo verifica la correcci\u00f3n con evidencia.",
   "8": "La verificaci\u00f3n detecta TU frente a CA porque RN-PT-87 coteja AL y DI campo por campo; una diferencia de m\u00e9todo es severidad A y bloquea Candidato y C-EMI.",
   "10": "El an\u00e1lisis va antes de volver a verificar porque la verificaci\u00f3n coteja el informe contra el paquete vigente de la declaraci\u00f3n. El F-C3 lo guarda el documentador porque es quien elabora el an\u00e1lisis; la socia no lo diligencia porque despu\u00e9s es ella quien aprueba la emisi\u00f3n (RN-PT-93).",
   "11": "El paquete se regenera porque RN-PT-81 lo dej\u00f3 Desactualizado al cambiar el m\u00e9todo: la declaraci\u00f3n debe salir con el mismo m\u00e9todo e indicador del informe.",
   "12": "Pasa a Candidato porque el cotejo ya no tiene diferencias y se cumplen las dem\u00e1s condiciones de RN-PT-86.",
   "13": "El cierre exige evidencia porque el hallazgo se cierra probando la correcci\u00f3n, no declar\u00e1ndola; el soporte va al expediente.",
   "14": "El sem\u00e1foro vuelve a verde porque RN-PT-92 lo recalcula sin hallazgos A ni B abiertos.",
   "15": "El informe de revisi\u00f3n cierra la ronda de calidad: deja en el expediente el informe y la matriz de hallazgos con el sem\u00e1foro del momento. La socia no puede aprobar sin una revisi\u00f3n vigente, y la revisi\u00f3n deja de valer si despu\u00e9s cambia el documento o el estado de un hallazgo.",
   "16": "El chequeo del an\u00e1lisis queda en verde porque el F-C3 est\u00e1 guardado con justificaci\u00f3n y descarte (RN-PT-61); con el paquete vigente y sin compuertas pendientes ya no hay nada que bloquee C-EMI.",
   "17": "La emisi\u00f3n queda aprobada con fecha porque C-EMI es un acto del socio, auditable, que habilita al gerente para publicar (P-14)."
  },
  "q": "Pasar de la revisi\u00f3n de calidad a la emisi\u00f3n: registrar y cerrar un hallazgo con evidencia, corregir el cotejo AL-DI, emitir el informe de revisi\u00f3n y aprobar C-EMI.",
  "r": "RN-PT-91 (evidencia RI-nn), RN-PT-92 (sem\u00e1foro), RN-PT-93 (socio distinto del documentador), RN-PT-87 (cotejo AL-DI, art. 260-11) y compuerta C-EMI de la nota 10.",
  "s": "El sistema rechaza hallazgos sin evidencia, pone el sem\u00e1foro seg\u00fan la severidad, impide que el documentador o la socia cierren o aprueben fuera de su rol, detecta m\u00e9todos distintos entre DI e informe, exige el paquete de la declaraci\u00f3n vigente y la revisi\u00f3n de calidad emitida, y aprueba la emisi\u00f3n solo con todo limpio."
 },
 "h11": {
  "p": {
   "3": "La versi\u00f3n es inmutable y con huella porque RN-PT-89 lo exige: lo entregado al cliente debe poder probarse igual a\u00f1os despu\u00e9s; un cambio nace como versi\u00f3n nueva.",
   "5": "El enlace vence en 15 minutos y la descarga queda con usuario e IP porque RN-PT-97 audita toda descarga y limita la vida de los enlaces firmados.",
   "6": "El enlace vencido no sirve porque RN-PT-97 fija 15 minutos; generar uno nuevo deja otro registro en la bit\u00e1cora.",
   "7": "La firma ve cada descarga e intento porque la auditor\u00eda de RN-PT-97 es evidencia de qu\u00e9 recibi\u00f3 el cliente y cu\u00e1ndo.",
   "8": "Cada obligaci\u00f3n tiene su propio acuse porque se presentan por separado; el di\u00e1logo dice cu\u00e1l se espera (formulario, NIT, a\u00f1o y versi\u00f3n publicada).",
   "9": "El acuse se rechaza porque el archivo no corresponde a la obligaci\u00f3n: aceptar cualquier n\u00famero dejar\u00eda como Presentada una obligaci\u00f3n sin prueba. El rechazo queda en la bit\u00e1cora.",
   "10": "Cada obligaci\u00f3n queda Presentada porque tiene su acuse, y el pa\u00eds por pa\u00eds queda Notificado con el de la declaraci\u00f3n; ECOREX no presenta, registra la prueba de que el cliente present\u00f3. El encargo sigue Entregado: cerrarlo es una decisi\u00f3n de la socia.",
   "12": "El worker dispara solo los flujos con fecha cumplida porque cada uno tiene d\u00edas de anticipaci\u00f3n frente al vencimiento (RN-PT-24); el correo va sin cifras (RN-PT-96).",
   "13": "La calculadora muestra base, tarifa, tope y norma porque el art. 260-11 fija la extemporaneidad por mes con topes en UVT y la reducci\u00f3n no depende de subsanar: en la extemporaneidad solo cabe la del art. 640, seg\u00fan los antecedentes.",
   "14": "La cartera muestra rojos y amarillos porque el sem\u00e1foro del encargo combina la holgura, los hallazgos A o B sin resolver y los pendientes vencidos del cliente (nota 13, secci\u00f3n 9). AGRO FICTICIO est\u00e1 en amarillo por lo \u00faltimo: pas\u00f3 su fecha l\u00edmite de insumos y el cliente no ha entregado.",
   "15": "Los ocho encargos activos quedan en rojo porque, al avanzar 40 d\u00edas, en unos la holgura (d\u00edas al vencimiento menos d\u00edas estimados de elaboraci\u00f3n) se volvi\u00f3 negativa y en otros el cliente pas\u00f3 de cinco d\u00edas de atraso con sus formularios. Cada rojo dice su motivo, porque no es lo mismo que le falte tiempo a la firma o informaci\u00f3n del cliente.",
   "16": "El indicador filtra solo los rojos porque el sem\u00e1foro se calcula por encargo con las mismas reglas: hallazgo A abierto, holgura negativa o m\u00e1s de cinco d\u00edas de atraso del cliente.",
   "18": "El cierre lo firma la socia del encargo (decisi\u00f3n del usuario) y solo cabe con el acuse de todas las obligaciones y sin hallazgos por resolver. La ventana le dice adem\u00e1s cu\u00e1ndo se archiva y hasta cu\u00e1ndo se conserva: 30 d\u00edas y 10 a\u00f1os, que son par\u00e1metros.",
   "19": "Cerrado queda en solo consulta porque lo presentado ante la DIAN no se modifica: una correcci\u00f3n o un requerimiento se tramitan aparte, con su propio rastro."
  },
  "q": "Publicar una versi\u00f3n inmutable, que la cliente descargue con enlaces cortos y cargue acuses, vigilar la cartera y la exposici\u00f3n a sanciones, y cerrar el encargo.",
  "r": "RN-PT-89 (publicado inmutable), RN-PT-97 (enlaces de 15 minutos y auditor\u00eda), programador de flujos de la nota 10, sem\u00e1foro del encargo (RN-PT-92, holgura y pendientes vencidos del cliente; nota 13, secci\u00f3n 9) y sanciones del art. 260-11.",
  "s": "El sistema publica con huella y no sobrescribe, vence los enlaces a los 15 minutos, rechaza acuses que no corresponden a la obligaci\u00f3n, dispara flujos por fecha, calcula la sanci\u00f3n con su norma y recalcula el sem\u00e1foro de la cartera por holgura, hallazgos y pendientes vencidos del cliente a medida que el reloj avanza; lo presentado sale de las listas de riesgo y el encargo solo se cierra cuando la socia lo decide, con todos los acuses."
 },
 "h12": {
  "p": {
   "1": "El hallazgo exige la evidencia RI-07 porque RN-PT-91 no guarda hallazgos sin soporte del expediente.",
   "2": "La alerta se enciende al tercer encargo porque RN-PT-94 interpreta la repetici\u00f3n como defecto del proceso y no como error individual.",
   "3": "La propuesta queda pendiente de metodolog\u00eda porque solo ese rol cambia la biblioteca; calidad detecta, metodolog\u00eda decide.",
   "5": "El cambio queda como versi\u00f3n en aprobaci\u00f3n porque todo cambio de la biblioteca pasa por las dos manos (RF-MET-08): metodolog\u00eda lo prepara y el socio lo aprueba.",
   "7": "Sube la versi\u00f3n y solo los encargos nuevos la heredan porque RN-PT-04 ancla los activos a su versi\u00f3n; cambiarles el protocolo a mitad de camino los desordenar\u00eda."
  },
  "q": "Convertir un hallazgo repetido en una mejora del protocolo de la biblioteca, para que los encargos nuevos no vuelvan a caer en lo mismo.",
  "r": "RN-PT-94 (mismo tipo de hallazgo en tres encargos alerta defecto del proceso), RF-MET-08 (el socio aprueba los cambios de la biblioteca) y RN-PT-04 (los encargos nuevos heredan la versi\u00f3n nueva).",
  "s": "El sistema cuenta hallazgos por tipo entre encargos, alerta al llegar a tres, deja que calidad proponga un cambio en el nodo, lo manda a metodolog\u00eda y, aceptado por metodolog\u00eda y aprobado por la socia, publica una versi\u00f3n nueva del protocolo."
 },
 "h13": {
  "p": {
   "1": "El inherente y el residual se calculan solos porque el F2 define inherente = probabilidad x impacto y residual = inherente x factor de control; el c\u00f3digo F2.13 lo enlaza al nodo 2.5.",
   "10": "El No aplica guarda motivo y autor porque el cliente lo ver\u00e1 en su portal y la bit\u00e1cora debe explicar por qu\u00e9 no se le pidi\u00f3.",
   "11": "Se avisa CbC porque los ingresos consolidados superan 81.000.000 UVT (RN-PT-15, Res. 5744/2024); con IL y grupo tambi\u00e9n hay informe maestro (RN-PT-14).",
   "13": "La hoja 10 alimenta V2 porque RN-PT-48 cuadra la matriz contra los EEFF; marcar las 10 hojas le\u00eddas prueba que la plantilla lleg\u00f3 completa.",
   "15": "La clave estable existe porque el documento y las reglas buscan el campo por c\u00f3digo (F1.2.4.funciones), no por t\u00edtulo; as\u00ed un cambio de r\u00f3tulo no rompe nada.",
   "16": "El destino aparece porque cada campo del cat\u00e1logo dice qu\u00e9 nodo del informe alimenta; los campos de control, como el F1 2.12, no van al documento.",
   "2": "Un riesgo marcado S\u00ed sin probabilidad o impacto no deja enviar porque la regla del F2 exige calificaci\u00f3n completa; sin ella el resumen y el nodo 2.5 quedar\u00edan a medias.",
   "3": "El aviso no bloquea porque RN-PT-46 es alerta: el cliente puede explicar redondeos, pero la firma ver\u00e1 que los segmentos no suman 100 %.",
   "4": "La alerta aparece porque el art. 118-1 del ET limita la deducci\u00f3n de intereses cuando la deuda con vinculados supera 2 veces el patrimonio l\u00edquido (RN-PT-73).",
   "5": "El env\u00edo se bloquea porque sobre 2 a 1 el F4 exige la certificaci\u00f3n de la entidad acreedora del bloque 10, que es la prueba legal del art. 118-1.",
   "6": "La alerta queda en la bit\u00e1cora porque el documentador debe considerarla al redactar el 3.1 y el anexo A, destinos del F4.",
   "7": "El F5 figura No aplica desde la creaci\u00f3n porque el cat\u00e1logo lo fija cuando no hay operaciones de servicios ni intangibles; por RN-PT-40 no cuenta para C-ARR.",
   "8": "Reactivar lo devuelve a Pendiente y C-ARR lo exigir\u00eda porque el No aplica es lo \u00fanico que saca un formulario de la compuerta."
  },
  "q": "Recorrer el cat\u00e1logo oficial de formularios del cliente y ver c\u00f3mo cada uno calcula, alerta o bloquea seg\u00fan el requerimiento.",
  "r": "Cat\u00e1logo FRM del requerimiento (RF-FRM-01 a 15), RN-PT-46 (suma 100 %), RN-PT-73 y art. 118-1 ET (subcapitalizaci\u00f3n), RN-PT-15 (umbral CbC), RN-PT-40 (No aplica fuera de C-ARR) y RN-PT-48 (V2).",
  "s": "El sistema calcula inherente y residual, avisa sumas distintas de 100 %, exige certificaci\u00f3n de la entidad acreedora sobre 2 a 1, fija No aplica al crear el encargo, compara ingresos consolidados con 81.000.000 UVT y expone c\u00f3digo estable y destino de cada campo."
 },
 "h14": {
  "p": {
   "1": "Cada bloque guarda fuente y fecha porque RN-PT-02 lo exige; los d\u00edas 7, 3 y 1 son par\u00e1metro por RN-PT-24 para que la firma los ajuste sin tocar c\u00f3digo.",
   "10": "El env\u00edo se bloquea porque RN-PT-41 detecta marcas de borrador del preparador (PENDIENTE, TBD, XXX): un texto as\u00ed no es una respuesta final.",
   "11": "El archivo va a cuarentena porque RN-PT-43 impide que un infectado sea soporte; el campo sigue vac\u00edo para que el cliente cargue uno limpio.",
   "12": "La firma ve el archivo en CUARENTENA porque el expediente conserva la evidencia del intento con su alerta, aunque el F1 llegue Enviado.",
   "13": "El texto se marca y se trata como dato porque RN-PT-83 proh\u00edbe que contenido del cliente act\u00fae como instrucci\u00f3n para la IA; aceptar deja constancia en la bit\u00e1cora.",
   "14": "El patrimonio con 62 % va a la bandeja porque RN-PT-45 env\u00eda a validaci\u00f3n humana toda extracci\u00f3n con confianza baja; la HDC es la \u00fanica fuente por RN-PT-80.",
   "15": "Validada, la cifra entra a la HDC y todos la leen (RN-PT-80); la lista R1125 bloquea el paquete DI ante cualquier incumplimiento por RN-PT-50.",
   "16": "El commodity exige PC y cuatro datos por RN-PT-62 (art. 260-3 num. 1 lit. b); el aval\u00fao alerta por RN-PT-63 (CE 28256/2025) y el PLI va vac\u00edo por RN-PT-64.",
   "17": "El 3.1 se bloquea porque RN-PT-74 y el art. 260-7 par. 3 exigen funciones, activos, riesgos y todos los costos de una contraparte JNC que recibe pagos.",
   "18": "El chequeo del an\u00e1lisis queda incompleto porque RN-PT-71 exige EEFF segmentados certificados, firmados por el representante legal y con hojas de trabajo (DUR 1.2.2.2.1.5).",
   "19": "La marca de agua va en todo lo no aprobado por RN-PT-89; el publicado sale sin marca, con versi\u00f3n y huella, porque es inmutable.",
   "2": "Se bloquea porque RN-PT-02 hace de la fecha de consulta condici\u00f3n de aprobaci\u00f3n: una cifra sin fecha no se puede defender ni actualizar.",
   "20": "El numeral IL-1.8 queda sin cubrir porque la v2 no tiene el nodo 2.8; RN-PT-90 bloquea la verificaci\u00f3n hasta marcarlo No aplica con motivo.",
   "21": "La ventana dice qu\u00e9 se copia y qu\u00e9 no porque RN-PT-99 manda copiar configuraci\u00f3n y nunca contenido; solo hacia a\u00f1os con par\u00e1metros aprobados (RN-PT-01).",
   "22": "El encargo nuevo nace sin montos, formularios ni archivos porque RN-PT-99 impide arrastrar contenido de un a\u00f1o a otro; el alcance copiado alertar\u00e1 por RN-PT-17 hasta tener cifras.",
   "3": "La UVT del a\u00f1o gravable manda por RN-PT-03 y cada obligaci\u00f3n cita regla y cifra por RN-PT-16; la UVT vigente solo se muestra para evitar confusiones.",
   "4": "Se acepta con alerta porque RN-PT-17 avisa al gerente cuando el alcance contratado difiere de la sujeci\u00f3n; lo exigido por ley no se desmarca porque la obligaci\u00f3n existe igual.",
   "5": "El d\u00eda h\u00e1bil excluye festivos por RN-PT-22 (Ley 51/1983); el hito RUT/IFE va 3 d\u00edas h\u00e1biles antes por RN-PT-23 y los avisos por RN-PT-24.",
   "7": "Se muestran las dos con su fuente porque RN-PT-32 alerta direcciones distintas del mismo vinculado: la ficha, el contrato y la MAT deben coincidir o explicarse.",
   "8": "C-AM no se puede aprobar porque RN-PT-33 exige matriz \u00faltima y directa con soporte cuando hay grupo: sin eso la socia no tiene base para decidir si los insumos del grupo alcanzan.",
   "9": "El bloque queda completo porque ya existen los dos nombres y el organigrama como soporte en el expediente, que es lo que RN-PT-33 pide; la compuerta queda a la espera de la decisi\u00f3n de la socia."
  },
  "q": "Ver en pantalla las 31 reglas de la nota 13 que faltaban, cada una con su comportamiento visible, para que la maqueta cubra el requerimiento completo.",
  "r": "Reglas RN-PT-02, 03, 16, 17, 22 a 24, 32, 33, 41, 43, 45, 50, 62 a 64, 71, 74, 80, 83, 89, 90 y 99 de la nota 13 del requerimiento.",
  "s": "El sistema bloquea aprobaciones sin fecha de consulta, muestra regla y cifra por obligaci\u00f3n, alerta alcance distinto, exige soporte de grupo, frena borradores e infectados, valida el OCR con una persona, controla commodities y JNC, marca borradores y copia solo configuraci\u00f3n."
 },
 "h15": {
  "p": {
   "1": "Cada bloque muestra contenido m\u00ednimo, fuente e insumo porque el DUR fija qu\u00e9 debe traer el informe maestro. El IM-1 ya cuenta con su insumo porque el arranque est\u00e1 aprobado y el F6 del grupo aceptado: de ah\u00ed sale el organigrama (RN-PT-85).",
   "2": "El bloque no se redacta porque C-AM es la decisi\u00f3n de la socia sobre si los insumos del grupo alcanzan para el informe maestro; redactar antes ser\u00eda trabajar sobre una base que nadie ha aceptado.",
   "3": "C-AM la decide la socia con los insumos a la vista: qu\u00e9 hay y qu\u00e9 falta. El sistema no la calcula.",
   "4": "Como faltan insumos, la raz\u00f3n queda por escrito: quien revise despu\u00e9s sabr\u00e1 por qu\u00e9 se empez\u00f3 as\u00ed.",
   "8": "El estado cuenta bloques aprobados porque el informe maestro se arma por partes y cada una la aprueba el documentador o el gerente.",
   "9": "El IM-2 no se redacta porque la norma exige los 5 principales productos y los que superen el 5 % de la facturaci\u00f3n; sin la lista no hay descripci\u00f3n del negocio.",
   "10": "Traer de la MAT completa el insumo porque los productos y su participaci\u00f3n ya est\u00e1n en la matriz; con el 100 % cubierto la IA puede redactar.",
   "12": "El aviso aparece porque la DIAN puede exigir traducci\u00f3n oficial de un informe en ingl\u00e9s. Aqu\u00ed solo se elige el idioma: el requerimiento se registra cuando la DIAN lo haga, no antes.",
   "13": "Con el rol de sustituta todav\u00eda notifica, porque presentar depende adem\u00e1s de que los ingresos consolidados del grupo lleguen a 81.000.000 UVT y ese dato no est\u00e1.",
   "14": "Sobre el umbral presenta: vence el d\u00e9cimo d\u00eda h\u00e1bil de diciembre por RN-PT-21 y la sanci\u00f3n es la del art. 651 ET, no la del 260-11, porque el pa\u00eds por pa\u00eds no es documentaci\u00f3n comprobatoria.",
   "16": "El XML se detiene porque una tabla vac\u00eda es un error A; el archivo no se genera con errores A.",
   "18": "Con Colombia sola no basta: quien presenta como sustituta informa por todo el grupo, as\u00ed que la tabla debe traer m\u00e1s de un pa\u00eds y, entre ellos, el de la matriz que la design\u00f3.",
   "20": "Los ingresos de Colombia son una parte de los consolidados; mientras falte el resto del grupo la tabla no cuadra.",
   "22": "Con Suiza queda el pa\u00eds de la matriz; cada jurisdicci\u00f3n debe listar sus entidades con su actividad principal.",
   "24": "Los dos pa\u00edses suman los consolidados del grupo (tolerancia 1 %) y ya no hay errores A.",
   "25": "El XML se genera porque la tabla est\u00e1 completa; sigue ilustrativo hasta verificar la estructura con la DIAN.",
   "26": "La notificaci\u00f3n lleva a la propia entidad porque es ella la que presenta. Traer del F6 el nombre de la matriz dir\u00eda que el informe lo presenta otra, y contradir\u00eda lo que la entidad va a radicar.",
   "27": "El requerimiento de traducci\u00f3n se registra en el encargo del a\u00f1o al que corresponde el informe, cuando la DIAN ya lo pidi\u00f3.",
   "28": "No se admite una fecha futura porque el plazo corre desde un hecho: la solicitud de la DIAN.",
   "29": "El vencimiento se calcula a 20 d\u00edas h\u00e1biles con los festivos del par\u00e1metro porque ese es el plazo de respuesta y el d\u00eda h\u00e1bil se define por RN-PT-22.",
   "30": "FARMA DEMOSTRATIVA sale completa porque la semilla trae un caso de matriz colombiana obligada a presentar: IM aprobado, jurisdicciones que cuadran, XML y la notificaci\u00f3n con ella misma como la entidad que presenta."
  },
  "q": "Preparar el informe maestro por bloques y resolver el pa\u00eds por pa\u00eds seg\u00fan el rol de la entidad y el umbral, hasta el XML y la notificaci\u00f3n.",
  "r": "Nota 04 del requerimiento (DUR 1.2.2.2.2.1 a 1.2.2.2.2.6 para el IM; Res. 227 art. 1.6.4.5 y Res. 5744/2024 para CbC), RN-PT-14, RN-PT-15, RN-PT-21 y RN-PT-85.",
  "s": "El sistema no redacta el informe maestro sin el arranque aprobado ni sin la decisi\u00f3n de la socia en C-AM, exige el insumo m\u00ednimo de cada bloque, calcula la traducci\u00f3n a 20 d\u00edas h\u00e1biles desde la fecha real del requerimiento, decide presentar o notificar seg\u00fan rol y umbral, valida que la tabla traiga a Colombia y al pa\u00eds de la matriz antes del XML y llena la notificaci\u00f3n con la entidad que de verdad presenta."
 },
 "h16": {
  "p": {
   "1": "La secci\u00f3n revisa el archivo y no la matriz porque lo que se presenta ante la DIAN es el XML; la lista R1125 de la matriz no detecta errores de codificaci\u00f3n o encabezado.",
   "10": "La suplencia queda Vigente con fechas porque solo un socio delega en otro socio, m\u00e1ximo 60 d\u00edas, con motivo; vence sola para que la delegaci\u00f3n no quede abierta.",
   "12": "El enlace va al suplente porque la aprobaci\u00f3n est\u00e1 reservada al socio del encargo o a su suplente vigente; es personal y vence en 24 horas.",
   "14": "La p\u00e1gina muestra compuertas, hallazgos A y residuos porque son las condiciones de C-EMI (RN-PT-86, 88 y 92): el socio decide con la misma informaci\u00f3n que en el escritorio.",
   "15": "Se pide la huella o el PIN porque aprobar la emisi\u00f3n es un acto del socio y el enlace por s\u00ed solo no prueba qui\u00e9n lo tiene en la mano.",
   "16": "La emisi\u00f3n queda aprobada con hora Colombia y el enlace se anula porque corre las mismas validaciones de C-EMI; usado, ya no sirve, para evitar una segunda aprobaci\u00f3n.",
   "17": "La bit\u00e1cora registra suplencia, fechas y canal porque RN-PT-93 exige saber qui\u00e9n aprob\u00f3 y la trazabilidad debe mostrar en nombre de qui\u00e9n y desde d\u00f3nde.",
   "2": "El XML sale con la estructura del Anexo T6.3 (cabecera y un registro item por operaci\u00f3n); se descarga para tener un archivo que revisar, que es lo que el cliente va a presentar.",
   "4": "Cada chequeo dice No aplica cuando no hay registros a los que aplicar, porque un Cumple sin datos ser\u00eda enga\u00f1oso. La revisi\u00f3n cubre estructura, reglas del formato y cuadre con la matriz; no reemplaza al prevalidador de la DIAN.",
   "6": "El archivo no se presenta porque fallan cuatro chequeos: X02 (debe declarar ISO-8859-1), R1125-03 (la casilla 66 solo admite SI o NO), R1125-11 (documento 43 solo para quien no tiene identificaci\u00f3n fiscal) y R1125-14 (CantReg igual a los registros).",
   "7": "Las horas se ven en Colombia porque la regla 9 de ECOREX guarda en UTC y muestra en la zona del tenant; los eventos de semilla no tienen hora porque son datos iniciales.",
   "8": "El mismo evento dice cinco horas m\u00e1s en UTC porque Colombia es UTC-5 sin horario de verano; el vencimiento legal es una fecha sin hora, as\u00ed que no se mueve."
  },
  "q": "Chequear el XML 1125 como archivo antes de presentarlo, leer la bit\u00e1cora en hora Colombia o UTC, registrar una suplencia y aprobar la emisi\u00f3n desde el celular.",
  "r": "RN-PT-50 aplicado al archivo (chequeos de estructura X01 a X16 y reglas R1125 del Anexo T6.3), regla 9 de ECOREX (fechas en UTC mostradas en hora del tenant), RN-PT-93 y la suplencia de C-EMI como pr\u00e1ctica de la firma (PROPUESTA).",
  "s": "El sistema revisa estructura, codificaci\u00f3n y reglas R1125 del XML y lo cruza con la matriz vigente, guarda cada evento con hora y la muestra en dos zonas, permite delegar C-EMI solo a otro socio con fechas y aprueba desde un enlace personal con huella."
 },
 "h2": {
  "p": {
   "1": "La biblioteca muestra cu\u00e1ntos encargos hay por versi\u00f3n porque cada encargo queda anclado a una (RN-PT-04): metodolog\u00eda debe saber a qui\u00e9n afectar\u00eda un cambio.",
   "12": "Cada tipo se mide contra el tope porque RN-PT-11 obliga a documentar en el informe local el tipo de operaci\u00f3n cuyo acumulado anual supere 45.000 UVT.",
   "13": "Cada obligaci\u00f3n muestra regla y cifra porque RN-PT-16 exige trazabilidad. El aviso de sujeci\u00f3n preliminar aparece porque las cifras del alta las digita la firma: quedan en firme cuando el cliente entregue el F1 y la matriz.",
   "14": "Los flujos se muestran antes de crear porque la firma trabaja hacia atr\u00e1s desde el vencimiento (RN-PT-20): el gerente debe saber qu\u00e9 se disparar\u00e1 y qui\u00e9n responde.",
   "15": "Nace en Borrador sin flujos porque activar es decisi\u00f3n del socio (P-05): es la validaci\u00f3n de que el alcance y el cliente est\u00e1n bien antes de avisar.",
   "16": "El \u00e1rbol es provisional y ya trae el 2.9 porque muestra la versi\u00f3n vigente hasta que la activaci\u00f3n lo ancle; la lista de insumos sale de los nodos del \u00e1rbol.",
   "18": "La socia ve el aviso antes porque RN-PT-96 proh\u00edbe cifras, vinculados y adjuntos en correos: la confirmaci\u00f3n humana es el \u00faltimo control. La fecha l\u00edmite de insumos viene propuesta en la misma ventana: desde ese d\u00eda cuentan los pendientes vencidos del cliente en el sem\u00e1foro.",
   "19": "La bit\u00e1cora registra qui\u00e9n activ\u00f3 y el aviso porque toda acci\u00f3n del socio es auditable; la biblioteca queda anclada (RN-PT-04) desde este momento.",
   "20": "Las tarjetas se crean solo para los flujos con fecha cumplida porque cada flujo tiene d\u00edas de anticipaci\u00f3n; todo corre en el tablero del sistema, no en uno aparte.",
   "21": "Las compuertas aparecen como rombos porque el flujo es BPMN: C-ARR, C-EXT y C-EMI son gateways que avanzan o devuelven la tarea seg\u00fan quien apruebe.",
   "2": "El subt\u00edtulo nuevo trae insumo, protocolo y plantilla porque cada nodo del \u00e1rbol define de d\u00f3nde salen sus datos y c\u00f3mo se redacta; sin eso la IA no tendr\u00eda base.",
   "22": "Los formularios del constructor se conectan al primer nodo porque son los insumos del cliente del cat\u00e1logo oficial; el portal los renderiza con el mismo motor.",
   "5": "Los encargos activos siguen en la v3 porque RN-PT-04 fija la versi\u00f3n al activarse: cambiar el \u00e1rbol a mitad de un informe romper\u00eda su cobertura y su verificaci\u00f3n.",
   "8": "El asistente bloquea el DV porque RN-PT-30 exige un d\u00edgito v\u00e1lido con el m\u00f3dulo 11 de la DIAN; un NIT errado ir\u00eda al 1125 y a los cruces con la DIAN.",
   "10": "Bahamas se marca como JNC porque RN-PT-18 compara el pa\u00eds con la lista de jurisdicciones no cooperantes del a\u00f1o (D. 1496/2024): las operaciones con esa jurisdicci\u00f3n quedan sujetas al r\u00e9gimen sin mirar topes y la matriz las se\u00f1ala.",
   "11": "Se convierten con la UVT aprobada del a\u00f1o porque RN-PT-03 manda usar la UVT del a\u00f1o gravable declarado; los topes de la sujeci\u00f3n est\u00e1n en UVT.",
   "3": "La v4 queda en aprobaci\u00f3n porque el requerimiento separa las dos manos (RF-MET-08): metodolog\u00eda prepara y el socio aprueba. Mientras tanto sigue vigente la v3.",
   "4": "La socia ve arriba la versi\u00f3n pendiente con lo que cambia y qui\u00e9n la prepar\u00f3: aprueba con el cambio a la vista. Si no estuviera de acuerdo la devolver\u00eda con su motivo."
  },
  "q": "Crear un encargo nuevo para un cliente nuevo, con la biblioteca reci\u00e9n publicada, y activarlo por la socia para que el cliente reciba su aviso.",
  "r": "RF-MET-08 (metodolog\u00eda prepara la biblioteca y el socio aprueba), RN-PT-04 (anclaje a la versi\u00f3n vigente), RN-PT-30 (DV), RN-PT-10 y 18 (sujeci\u00f3n y JNC), RN-PT-96 (aviso sin cifras) y proceso P-05 de la nota 10.",
  "s": "El sistema guarda la versi\u00f3n preparada por metodolog\u00eda hasta que la socia la aprueba, la publica sin tocar encargos anclados, valida el NIT, calcula obligaciones con regla y cifra, crea el encargo en Borrador y, al activarlo la socia, ancla la versi\u00f3n, avisa al cliente y crea las tarjetas."
 },
 "h3": {
  "p": {
   "1": "El portal muestra cu\u00e1ntos formularios faltan, el vencimiento y la fecha l\u00edmite para entregar porque el cliente necesita priorizar; el conteo excluye los No aplica (RN-PT-40).",
   "2": "El DV se marca en rojo al instante porque RN-PT-30 valida el m\u00f3dulo 11 de la DIAN en el campo; el guardado autom\u00e1tico evita perder trabajo si la sesi\u00f3n expira.",
   "3": "El certificado recibe RI-nn y huella porque RN-PT-42 exige identificar y versionar cada soporte; el certificado alimenta la unidad de entidad (RN-PT-34).",
   "4": "Se pide la declaraci\u00f3n de veracidad porque el formulario es una manifestaci\u00f3n del cliente que respalda el informe; la Ley 527 le da valor al consentimiento electr\u00f3nico.",
   "5": "Queda Enviado con qui\u00e9n y cu\u00e1ndo porque la trazabilidad del env\u00edo es la prueba de qu\u00e9 entreg\u00f3 el cliente y en qu\u00e9 fecha, frente al vencimiento.",
   "6": "El cliente no ve compuertas, hallazgos ni borradores porque RN-PT-95 los reserva a la firma: son papeles de trabajo, no entregables."
  },
  "q": "Que el administrador del cliente entre al portal, entienda qu\u00e9 le falta, diligencie y env\u00ede el F1 con sus soportes sin ver nada interno de la firma.",
  "r": "RN-PT-30 (DV), RN-PT-42 (RI-nn y SHA-256), declaraci\u00f3n de veracidad del requerimiento (Ley 527 de 1999) y RN-PT-95 (el cliente no ve borradores, hallazgos ni compuertas).",
  "s": "El portal cuenta solo los formularios que aplican, valida el DV al instante, guarda cada cambio, registra el certificado con huella, exige la declaraci\u00f3n de veracidad al enviar y oculta todo lo interno del encargo."
 },
 "h4": {
  "p": {
   "1": "El portal pide crear la contrase\u00f1a porque la cuenta es del usuario del cliente: la invitaci\u00f3n por correo solo prueba que alguien abri\u00f3 el enlace, y vale 72 horas.",
   "10": "La asesora externa queda limitada al F2 de ese encargo porque los permisos los decide el administrador del cliente; el acceso vence en la fecha dada (RN-PT-98) y la firma recibe el aviso.",
   "11": "La firma ve los accesos pero no los cambia porque debe saber qui\u00e9n puede ver la informaci\u00f3n del cliente (RN-PT-97); abrir o cerrar esa puerta es decisi\u00f3n del administrador del cliente.",
   "12": "Los dem\u00e1s formularios no se abren porque Paula solo tiene la MAT y el F4 de ese encargo; la asignaci\u00f3n por encargo y secci\u00f3n es la regla del portal del cliente.",
   "14": "El servidor responde 403 y registra usuario, hora e IP porque el filtro por empresa es obligatorio y RN-PT-97 exige auditar todo acceso, incluso el fallido.",
   "15": "El intento aparece en la bit\u00e1cora del encargo afectado porque la firma, due\u00f1a del expediente, es quien debe enterarse de un acceso indebido.",
   "2": "La contrase\u00f1a corta se rechaza porque el requerimiento de seguridad pide al menos 12 caracteres para las cuentas del portal.",
   "3": "El segundo factor se registra en una aplicaci\u00f3n de autenticaci\u00f3n o una llave de acceso porque debe ser algo que solo tenga el usuario; un c\u00f3digo enviado al mismo correo no agrega nada.",
   "4": "No entra con c\u00f3digo equivocado porque el segundo factor es condici\u00f3n de acceso (P-06); el portal no da pistas para no facilitar intentos.",
   "5": "Se pide la autorizaci\u00f3n porque la Ley 1581 de 2012 exige consentimiento informado para tratar datos personales; la firma es responsable de esos datos.",
   "6": "El primer ingreso queda en la bit\u00e1cora porque RN-PT-97 audita accesos y visualizaciones con usuario y fecha.",
   "7": "La invitaci\u00f3n pide el encargo adem\u00e1s de las secciones porque el acceso se da por encargo: un colaborador no ve los dem\u00e1s encargos de la empresa.",
   "8": "La invitaci\u00f3n no sale porque RN-PT-98 exige fecha de vencimiento a todo invitado externo: un acceso sin fin es un riesgo que la firma no acepta.",
   "9": "La invitaci\u00f3n vale 72 horas y el correo va sin cifras porque as\u00ed lo fijan el requerimiento de seguridad y RN-PT-96."
  },
  "q": "Entrar por primera vez al portal con seguridad, armar el equipo del cliente con permisos por secci\u00f3n y comprobar que nadie ve archivos de otra empresa.",
  "r": "Invitaci\u00f3n de 72 horas, contrase\u00f1a propia y segundo factor del requerimiento (P-06), Ley 1581 de 2012, RN-PT-98 (invitado externo con vencimiento) y RN-PT-97 (auditor\u00eda de accesos).",
  "s": "El portal exige contrase\u00f1a propia de 12 caracteres o m\u00e1s, un segundo factor que solo tiene el usuario y la autorizaci\u00f3n de datos; no env\u00eda invitaciones externas sin fecha de vencimiento, limita a cada colaborador a su encargo y sus secciones y responde 403 ante archivos de otra empresa, dejando el intento en la bit\u00e1cora."
 },
 "h5": {
  "p": {
   "11": "El tablero impide el movimiento porque la compuerta C-ARR exige insumos aceptados antes de An\u00e1lisis; el rechazo queda en la bit\u00e1cora como intento.",
   "12": "Desde la tarea el rechazo es el mismo porque el avance lo decide la compuerta del flujo BPMN, no la pantalla desde la que se intente.",
   "13": "El sistema muestra qu\u00e9 cambi\u00f3 frente a la versi\u00f3n devuelta para que la firma revise solo eso. No se puede aceptar con observaci\u00f3n abierta porque aceptar significa que la firma est\u00e1 conforme.",
   "14": "C-ARR no pasa porque la compuerta exige todos los formularios que aplican Aceptados o en No aplica justificado; el F2 sigue pendiente.",
   "16": "El encargo pasa a Validaci\u00f3n porque con todo lo aplicable aceptado se cumple la condici\u00f3n de la compuerta; ahora solo falta la decisi\u00f3n del socio.",
   "18": "La compuerta queda aprobada por la socia porque la nota 10 reserva C-ARR al socio; el encargo pasa a An\u00e1lisis como siguiente etapa del flujo.",
   "19": "La firma no invita a terceros porque los datos son del cliente: quien abre esa puerta es su administrador. La firma solo consulta qui\u00e9n tiene acceso, que es lo que RN-PT-97 le pide vigilar.",
   "3": "La MAT vuelve al cliente con la observaci\u00f3n en el campo porque el proceso P-08 trabaja observaci\u00f3n por campo: el cliente corrige lo se\u00f1alado y nada m\u00e1s.",
   "4": "El cliente ve la observaci\u00f3n en el mismo campo y solo ese campo queda abierto, porque la devoluci\u00f3n es sobre lo observado: lo dem\u00e1s ya fue revisado y no se puede cambiar.",
   "6": "La observaci\u00f3n pasa a Respondida y el archivo nuevo queda como versi\u00f3n 2 porque el ciclo es Abierta, Respondida, Cerrada y los soportes no se sobrescriben (RN-PT-42); solo la firma cierra.",
   "7": "El reenv\u00edo exige veracidad otra vez porque cada env\u00edo es una nueva manifestaci\u00f3n del cliente sobre el contenido completo del formulario.",
   "8": "El campo marca 6800 porque RN-PT-51 considera error de escala x1.000 una tasa mayor que 100 por ciento; la evidencia de la firma muestra que es un error frecuente."
  },
  "q": "Resolver los insumos problem\u00e1ticos de EMPRESA DEMO, con observaciones y devoluciones, hasta que la socia pueda aprobar el arranque C-ARR.",
  "r": "Compuerta C-ARR de la nota 10, reservada al socio: sin los formularios que aplican aceptados no hay arranque. RN-PT-40 (un formulario obligatorio vac\u00edo no puede quedar aceptado), RN-PT-51 (error de escala) y RN-PT-97 (auditor\u00eda de accesos).",
  "s": "El sistema maneja observaciones por campo y abre al cliente solo lo observado, exige veracidad en cada reenv\u00edo, muestra a la firma qu\u00e9 cambi\u00f3, detecta tasas mal escaladas, impide mover tarjetas sin insumos, no deja aceptar con observaciones abiertas y abre C-ARR solo con todo lo que aplica aceptado."
 },
 "h6": {
  "p": {
   "1": "La firma pide la plantilla oficial porque la MAT define 10 hojas con la de Reporte Operaciones como prioritaria; un formato propio no permite leer V1, V2 ni R1125.",
   "10": "La brecha queda propuesta y cuenta para enviar el formulario, pero no es autom\u00e1tica: la firma decide si la admite y, admitida, la socia la ve antes de aprobar el arranque (nota 10).",
   "11": "El cliente ve solo sus archivos porque RN-PT-95 oculta los papeles de trabajo de la firma; el expediente muestra RI, versi\u00f3n y huella por RN-PT-42.",
   "2": "Devolver con las observaciones abiertas reabre la MAT solo en esos campos (P-08): la matriz, los estados financieros y los anexos. El cliente sabe exactamente qu\u00e9 corregir.",
   "3": "El aviso de arriba dice que solo se pueden cambiar los campos observados porque lo dem\u00e1s ya fue revisado por la firma.",
   "5": "El resumen aparece antes de confirmar porque nada se guarda sin que el cliente vea lo le\u00eddo: as\u00ed las alertas de validaci\u00f3n se ven por fila antes de comprometer la matriz.",
   "6": "La plantilla recibe RI-nn y huella porque RN-PT-42 exige identificar y versionar cada soporte; marcar las 10 hojas le\u00eddas prueba que la carga fue completa.",
   "7": "Se sube por partes y pasa el antimalware porque RN-PT-43 bloquea archivos infectados y RN-PT-42 exige huella SHA-256 para probar integridad.",
   "8": "El sistema revisa cada Excel con el diccionario de residuos (RN-PT-44). Al cliente le avisa sin nombres, porque decirle de qui\u00e9n es la hoja le revelar\u00eda datos de otra empresa; el detalle queda en el expediente para la firma."
  },
  "q": "Recibir la matriz en la plantilla oficial, archivos grandes y un Excel con residuos, y proponer una brecha cuando el soporte no existe.",
  "r": "RN-PT-42 (SHA-256 y RI-nn), RN-PT-43 (antimalware), RN-PT-44 (residuos en Excel), brecha propuesta por el cliente y decidida por la firma antes de C-ARR (nota 10) y RN-PT-95 (el cliente no ve papeles de la firma).",
  "s": "El sistema muestra lo le\u00eddo antes de guardar, marca las 10 hojas le\u00eddas, sube por partes y da huella a cada archivo, avisa al cliente sin nombres de los residuos en los anexos, deja la brecha como propuesta y oculta los papeles de trabajo al cliente."
 },
 "h7": {
  "p": {
   "1": "Cada validaci\u00f3n trae regla y celda porque la correcci\u00f3n debe ser exacta: V1 revisa integridad (RN-PT-47) y V2 cuadra contra los EEFF (RN-PT-48).",
   "2": "El cursor salta a la celda porque la validaci\u00f3n guarda la posici\u00f3n de origen; as\u00ed el documentador no busca a ojo en una hoja grande.",
   "3": "La tasa 720 % se marca porque RN-PT-51 toma por error de escala x1.000 cualquier tasa mayor que 100 por ciento.",
   "5": "Se ajusta el principal porque RN-PT-12 mide el tope de los pr\u00e9stamos (tipos 13 y 42) con el principal y no con los intereses.",
   "6": "El tipo 42 pasa a documentarse porque RN-PT-11 obliga el informe local por tipo cuyo acumulado supere 45.000 UVT; la sujeci\u00f3n se recalcula sola.",
   "7": "El paquete no se genera porque RN-PT-50 lo bloquea con cualquier regla incumplida: la R1125-11 exige identificar al vinculado del exterior (RN-PT-31, casillas 54 y 55) y la R1125-10 no admite un resultado fuera del rango sin ajuste confirmado.",
   "8": "Con Tax ID el vinculado sale con documento 42. El documento 43 con la serie 444444001 es solo para quien de verdad no tiene identificaci\u00f3n fiscal, y por eso lo declara el gerente o la socia con su motivo: no es un atajo para saltarse el dato.",
   "9": "El ajuste es una propuesta porque el sistema lo calcula seg\u00fan el indicador (aqu\u00ed el margen sobre costos y gastos) y muestra la f\u00f3rmula; decidir que esa es la cifra que va a la renta le toca a una persona [Verificar con asesor].",
   "11": "La confirmaci\u00f3n guarda nombre y fecha porque la casilla 86 es una cifra que el cliente lleva a su declaraci\u00f3n de renta; con ella la R1125-10 pasa a Cumple.",
   "12": "Los totales 27 a 33 se suman de los mismos registros porque la R1125-14 exige que el encabezado cuadre con la hoja 2; ECOREX no presenta nada ante la DIAN.",
   "13": "La tabla deja ver que el rango, el indicador y el ajuste van solo en el registro del tipo analizado: el ajuste es uno por tipo de operaci\u00f3n y no se reparte entre las dem\u00e1s (RN-PT-69).",
   "14": "El XML se arma con la estructura del Anexo T6.3 (cabecera y registros item) y el nombre Dmuisca_ del est\u00e1ndar; el aviso dice lo que falta para un archivo real: la tabla de pa\u00edses de la DIAN y el prevalidador.",
   "15": "La descarga queda en la bit\u00e1cora porque RN-PT-97 audita toda descarga con usuario, fecha y objeto."
  },
  "q": "Dejar la matriz de operaciones limpia, confirmar el ajuste a la mediana y generar el paquete del formato 1125 con sus totales, su tabla y su XML, viendo cada validaci\u00f3n en su celda.",
  "r": "RN-PT-47 y 48 (V1, V2), RN-PT-51 (escala), RN-PT-12 (pr\u00e9stamos por principal), RN-PT-31 con R1125-11 (identificaci\u00f3n del vinculado), RN-PT-68 con R1125-10 (ajuste confirmado) y RN-PT-50 con R1125-14 (totales 27 a 33).",
  "s": "El sistema ubica cada validaci\u00f3n en hoja, columna y fila, detecta tasas mal escaladas, recalcula la sujeci\u00f3n por tipo con el principal, bloquea el paquete sin identificaci\u00f3n del vinculado o sin ajuste confirmado, cuadra los totales con la hoja 2 y arma la tabla y el XML del formato."
 },
 "h8": {
  "p": {
   "1": "Cada comparable muestra fuente y fecha de consulta porque RN-PT-65 lo exige para defender la selecci\u00f3n ante la DIAN; los rechazados conservan su motivo.",
   "2": "El rango se calcula paso a paso porque RN-PT-67 manda el algoritmo literal del DUR (da lo mismo que CUARTIL.INC de Excel; CUARTIL.EXC da otro resultado). Fuera del rango, RN-PT-68 lleva a la mediana: el sistema propone el ajuste seg\u00fan el indicador y espera que una persona lo confirme.",
   "4": "La mediana cambia porque el conjunto de comparables cambi\u00f3, y con ella la propuesta de ajuste; el motivo del rechazo queda en la bit\u00e1cora porque RN-PT-65 exige conservar la raz\u00f3n.",
   "5": "La cifra se puede cambiar solo con soporte porque apartarse de la propuesta es una decisi\u00f3n t\u00e9cnica que debe poder explicarse despu\u00e9s [Verificar con asesor].",
   "6": "La casilla 86 queda con un ajuste confirmado por una persona (R1125-10). La confirmaci\u00f3n est\u00e1 atada al rango y a las cifras: si cambian, cae sola para que no quede un ajuste viejo en la declaraci\u00f3n.",
   "7": "El F-C3 no se guarda porque RN-PT-61 exige los cuatro criterios del art. 260-3 y el descarte de los otros m\u00e9todos; sin eso el nodo IL-3.2 queda sin base.",
   "9": "El chequeo del an\u00e1lisis pasa a verde porque el m\u00e9todo est\u00e1 justificado y hay comparables aceptados con fuente (RN-PT-61 y 65). Lo calcula el sistema: no es una compuerta.",
   "10": "El chequeo vuelve a quedar incompleto porque RN-PT-65 no admite comparables sin fuente ni fecha: un dato sin origen no es defendible y bloquea la emisi\u00f3n."
  },
  "q": "Revisar los comparables y el rango intercuartil, confirmar el ajuste a la mediana que propone el sistema y guardar el F-C3 con m\u00e9todo justificado para que el an\u00e1lisis quede completo.",
  "r": "RN-PT-65 (fuente y fecha por comparable), RN-PT-67 (rango con el algoritmo del DUR 1.2.2.2.4.5), RN-PT-68 con R1125-10 (mediana y casilla 86 confirmada) y RN-PT-61 (justificaci\u00f3n y descarte, art. 260-3).",
  "s": "El sistema calcula el rango paso a paso, calcula el indicador de la parte analizada con sus cifras, propone el ajuste a la mediana y lo deja por confirmar, recalcula al rechazar comparables, no guarda el F-C3 sin descarte y da por completo el an\u00e1lisis solo con m\u00e9todo justificado y comparables con fuente."
 },
 "h9": {
  "p": {
   "1": "El panel muestra protocolo, normas, insumos y plantilla porque cada nodo de la biblioteca define c\u00f3mo se redacta y de d\u00f3nde salen sus cifras.",
   "10": "El residuo se detecta porque RN-PT-88 busca c\u00f3digos internos como F3.1, nombres de otros clientes y notas; el cotejo con la DI pas\u00f3 limpio (RN-PT-87).",
   "11": "La socia queda bloqueada porque C-EMI lista todo lo pendiente del encargo y el residuo es uno de ellos (RN-PT-88): un c\u00f3digo interno en un informe entregado es un error visible ante la DIAN.",
   "13": "Pasa a Candidato porque RN-PT-86 exige cotejo con la DI, marcas y residuos en cero; solo entonces el socio puede firmar.",
   "16": "Se desactualizan porque RN-PT-81 marca todo nodo que use un dato can\u00f3nico que cambi\u00f3; el documento sale de Candidato porque la verificaci\u00f3n ya no es v\u00e1lida.",
   "17": "El paquete queda Desactualizado porque el 1125 lleva rango y ajuste; si no se regenera, la DI contradir\u00eda al informe (R1125-15).",
   "2": "No se redacta porque RN-PT-85 exige el insumo fuente completo: el resumen ejecutivo depende del F-C3, que a\u00fan no est\u00e1 guardado.",
   "4": "La cifra sin fuente va en amarillo porque RN-PT-82 proh\u00edbe cifras sin origen en un borrador de IA; la marca de validaci\u00f3n la detiene hasta respaldarla.",
   "5": "Aceptar el borrador es obligatorio porque RN-PT-84 deja todo texto de IA como borrador hasta que un usuario de la firma lo asume; con marcas no se aprueba por RN-PT-82.",
   "6": "La ventana llega vac\u00eda y pide el dato y el soporte del expediente porque validar es afirmar que una persona lo ley\u00f3 all\u00ed; esa trazabilidad es lo que sostiene el informe ante una revisi\u00f3n.",
   "7": "El avance sube 8 % porque cada nodo tiene un peso en la biblioteca y el porcentaje del documento es la suma de pesos aprobados.",
   "8": "Las dem\u00e1s salen como Borrador IA porque RN-PT-84 no permite que un texto generado cuente como aprobado sin revisi\u00f3n humana.",
   "9": "El documento queda Listo para verificar porque el 100 % aprobado es condici\u00f3n previa de la verificaci\u00f3n cruzada global (RN-PT-86)."
  },
  "q": "Construir el informe local secci\u00f3n por secci\u00f3n, con cifras validadas, hasta llevarlo a Candidato, y ver qu\u00e9 pasa cuando cambia el rango.",
  "r": "RN-PT-85 (sin insumo no se redacta), RN-PT-82 y 84 (cifras con fuente, borrador IA aceptado), RN-PT-86 (verificaci\u00f3n cruzada), RN-PT-88 (residuos) y RN-PT-81 (Desactualizado).",
  "s": "El sistema niega la redacci\u00f3n sin insumo, marca las cifras sin fuente, impide aprobar con marcas, suma el avance por peso, detecta residuos antes de Candidato y, al cambiar el rango, marca secciones y paquete como Desactualizados."
 },
 "t1": {
  "p": {
   "1": "El a\u00f1o debe estar Aprobado porque RN-PT-01 proh\u00edbe activar encargos con par\u00e1metros en borrador: la UVT, los topes, los festivos y la lista JNC alimentan todos los c\u00e1lculos legales.",
   "2": "La biblioteca se revisa antes porque el encargo queda anclado a la versi\u00f3n vigente al activarse (RN-PT-04): lo que se publique despu\u00e9s no lo alcanza.",
   "5": "El asistente detiene el alta porque RN-PT-30 exige un d\u00edgito de verificaci\u00f3n v\u00e1lido con el m\u00f3dulo 11 de la DIAN; un NIT errado contaminar\u00eda la declaraci\u00f3n y los cruces.",
   "7": "El aviso sale en el acto porque RN-PT-18 marca como JNC a todo vinculado en un pa\u00eds de la lista del a\u00f1o gravable, lo que cambia topes y sanciones.",
   "9": "Las cifras se convierten con la UVT del a\u00f1o gravable declarado (RN-PT-03) porque la sujeci\u00f3n del art. 260-9 y el DUR 1.2.2.1.2 se mide en UVT de ese a\u00f1o.",
   "10": "El pr\u00e9stamo pide el principal porque RN-PT-12 mide el tope de los tipos 13 y 42 con el principal y no con los intereses; sin ese dato el asistente no deja seguir, porque contar\u00eda 0 UVT.",
   "11": "Cada obligaci\u00f3n trae su regla y su cifra porque RN-PT-16 exige trazabilidad: la DI por tama\u00f1o y vinculados (RN-PT-10), el IL por tipo sobre 45.000 UVT (RN-PT-11), el IM por grupo (RN-PT-14). La sujeci\u00f3n sale marcada como preliminar porque las cifras las digit\u00f3 la firma; queda en firme con el F1 y la matriz del cliente aceptados.",
   "12": "Los flujos se programan hacia atr\u00e1s desde el vencimiento, que RN-PT-20 fija por el \u00faltimo d\u00edgito del NIT: 90, 75 y 60 d\u00edas antes para el informe local, el maestro y la declaraci\u00f3n. La notificaci\u00f3n del pa\u00eds por pa\u00eds viaja dentro de la declaraci\u00f3n, por eso su flujo cuenta 45 d\u00edas desde esa misma fecha y no desde diciembre.",
   "13": "Nace en Borrador porque la activaci\u00f3n es una decisi\u00f3n del socio (P-05 del proceso): hasta entonces no se avisa al cliente ni se dispara ning\u00fan flujo.",
   "16": "La vista previa del aviso aparece porque RN-PT-96 proh\u00edbe correos con cifras, nombres de vinculados o adjuntos; la socia confirma que el mensaje cumple antes de enviarlo. Como el encargo se activa en marzo, ning\u00fan flujo ha llegado a su fecha: el programador los dispara cuando toque, no al activar. La fecha l\u00edmite de insumos viene propuesta: 30 d\u00edas h\u00e1biles desde el d\u00eda en que el primer flujo le pedir\u00e1 los formularios al cliente. Desde esa fecha, lo que siga en manos del cliente cuenta como pendiente vencido en el sem\u00e1foro.",
   "17": "Se ancla la biblioteca (RN-PT-04) para que un cambio posterior de metodolog\u00eda no altere este encargo. El encargo queda en \u00abPor iniciar\u00bb porque activar no dispara flujos: cada uno espera su fecha. La invitaci\u00f3n vale 72 horas (RN-PT-98); con ella el administrador del cliente crea su propia contrase\u00f1a y registra un segundo factor.",
   "20": "Entre marzo y junio no hay nada que hacer en este encargo, y por eso el reloj salta. El proceso diario revisa cada d\u00eda qu\u00e9 programaci\u00f3n lleg\u00f3 a su fecha y dispara solo esa: aqu\u00ed la del informe local, 90 d\u00edas antes del vencimiento. El flujo es el que le pide los formularios al cliente; antes de esa fecha no recibe nada.",
   "21": "La tarjeta aparece sola porque la crea el programador al disparar el flujo: nadie la da de alta a mano. Cada obligaci\u00f3n corre como un flujo BPMN sobre una tarea del sistema, en el mismo motor de tableros que usan los dem\u00e1s m\u00f3dulos; las otras tres tarjetas llegar\u00e1n en sus fechas.",
   "22": "La compuerta C-ARR espera porque, seg\u00fan la nota 10, el arranque solo lo aprueba el socio cuando los formularios obligatorios est\u00e9n aceptados o justificados.",
   "23": "Los formularios F1 a F6 y la MAT (FORX-201 a 207) son los insumos del cliente del cat\u00e1logo oficial que el flujo necesita antes de C-ARR; el F-C3 (FORX-208) es de la firma y se llena en el an\u00e1lisis. El F5 figura No aplica porque as\u00ed qued\u00f3 al crear el encargo, y lo que no aplica no se le pide al cliente.",
   "24": "La invitaci\u00f3n ya no sirve porque RN-PT-98 fija 72 horas de validez y aqu\u00ed pasaron m\u00e1s de tres meses: un enlace viejo en un correo es una puerta de entrada que la firma no controla. El reenv\u00edo lo hace la firma y queda en la bit\u00e1cora.",
   "26": "El reenv\u00edo genera una invitaci\u00f3n nueva y la anota en la bit\u00e1cora porque todo acceso otorgado al cliente queda auditado (RN-PT-97) y el correo sigue sin cifras (RN-PT-96).",
   "28": "La contrase\u00f1a corta se rechaza porque la cuenta la crea el propio usuario del cliente y el requerimiento de seguridad pide una clave que la firma no conoce ni puede adivinar: m\u00ednimo 12 caracteres.",
   "30": "El segundo factor se registra en una aplicaci\u00f3n de autenticaci\u00f3n o una llave de acceso porque debe ser algo que solo tenga el usuario; un c\u00f3digo enviado al mismo correo de la invitaci\u00f3n no prueba nada distinto del correo.",
   "31": "El portal rechaza el c\u00f3digo porque el primer ingreso exige segundo factor (P-06 del proceso): la invitaci\u00f3n sola no basta para ver datos del encargo.",
   "32": "Se pide la autorizaci\u00f3n porque la firma trata datos personales del usuario y la Ley 1581 de 2012 exige consentimiento previo; sin aceptarla no hay sesi\u00f3n. El segundo factor queda registrado y se pedir\u00e1 en cada ingreso.",
   "33": "El F5 figura No aplica porque el encargo no tiene operaciones de servicios ni intangibles (cat\u00e1logo F5), y el cliente no ve borradores ni compuertas de la firma (RN-PT-95).",
   "35": "El servidor responde 403 porque el filtro por empresa es obligatorio en toda consulta; adem\u00e1s registra el intento para que la firma lo vea en la bit\u00e1cora (RN-PT-97).",
   "37": "La colaboradora queda limitada a un encargo y a sus secciones porque el administrador del cliente decide qui\u00e9n ve qu\u00e9; el correo sale sin cifras ni adjuntos por RN-PT-96 y la firma recibe aviso de qui\u00e9n entra.",
   "40": "El env\u00edo exige la declaraci\u00f3n de veracidad porque el requerimiento (Ley 527 de 1999) trata el formulario como manifestaci\u00f3n del cliente que despu\u00e9s sostiene el informe.",
   "41": "El F1 pasa a Enviado y la firma recibe aviso porque desde ese momento la revisi\u00f3n es trabajo de la firma; el cliente no puede editarlo hasta que lo devuelvan.",
   "42": "El cliente no llena todo el mismo d\u00eda: el F6 y la matriz dependen de informaci\u00f3n del grupo y de su contabilidad. El reloj avanza sin disparos porque ninguna programaci\u00f3n de este encargo tiene fecha en esos d\u00edas; el plazo, en cambio, s\u00ed corre.",
   "44": "La brecha queda propuesta, no aceptada, porque declarar que un documento no existe es una afirmaci\u00f3n del cliente que la firma debe valorar; cuenta para enviar el F6, pero la firma decide si la admite y la socia la ver\u00e1 antes del arranque.",
   "45": "El campo compara los ingresos consolidados con 81.000.000 UVT porque ese es el umbral del informe pa\u00eds por pa\u00eds (art. 260-5 num. 2 del ET y Res. 5744/2024, en los par\u00e1metros del a\u00f1o). Por debajo no hay informe; lo que s\u00ed queda es la notificaci\u00f3n de qui\u00e9n lo presenta, que RN-PT-15 exige a todo integrante de un grupo multinacional.",
   "47": "El resumen aparece antes de guardar porque nada entra a la matriz sin que el cliente confirme lo le\u00eddo; as\u00ed las alertas V1 y de escala se ven por celda antes de comprometer datos.",
   "48": "La hoja 10 llega en blanco porque sus cifras son manifestaci\u00f3n del cliente sobre sus estados financieros: con ellas la validaci\u00f3n V2 (RN-PT-48) cuadra la matriz y la sujeci\u00f3n deja de apoyarse en el estimado de la firma.",
   "49": "El archivo se sube por partes y recibe huella porque RN-PT-42 exige SHA-256 y RI-nn para todo soporte: la huella prueba despu\u00e9s que el archivo no cambi\u00f3.",
   "50": "El sistema revisa cada Excel (RN-PT-44) buscando contenido de otra empresa, v\u00ednculos externos, macros y errores. Al cliente le avisa sin nombres, porque decirle de qui\u00e9n es la hoja ser\u00eda revelarle datos de otro cliente; el detalle lo ve la firma.",
   "51": "El indicador se calcula al enviar la MAT porque la parte analizada usa cifras del a\u00f1o de la hoja 10; con TU el margen sobre costos y gastos sale de ingresos y costos.",
   "52": "El flujo del informe maestro se dispara 75 d\u00edas antes, en su propia fecha. Su \u00fanico formulario es el F6, que ya se hab\u00eda pedido con el flujo del informe local: el sistema lleva la cuenta de qu\u00e9 formulario se pidi\u00f3 y no repite el correo al cliente.",
   "53": "El campo marca 6800 porque RN-PT-51 considera posible error de escala toda tasa mayor que 100 o menor que 0,001 por ciento; el bloque 1 ya sabe que hay pr\u00e9stamos por la matriz.",
   "55": "El bloque 7 calcula deuda sobre patrimonio porque el art. 118-1 del ET limita la deducci\u00f3n de intereses sobre 2 a 1 (RN-PT-73); por debajo, la certificaci\u00f3n del bloque 10 no se exige.",
   "56": "El inherente y el residual se calculan solos porque el F2 define inherente = probabilidad por impacto y residual = inherente por factor de control (1, 0,6 o 0,3).",
   "58": "El aviso aparece porque RN-PT-46 exige que las participaciones porcentuales sumen 100 %; es alerta y no bloqueo porque el cliente puede tener redondeos que explicar.",
   "59": "El portal cuenta solo los formularios que aplican porque el No aplica fijado al crear el encargo no entra en la compuerta C-ARR ni en el conteo de lo que le falta al cliente.",
   "61": "El tablero impide mover la tarjeta porque la compuerta C-ARR exige formularios aceptados, no solo enviados; el estado del flujo manda sobre el arrastre manual y el intento queda en la bit\u00e1cora.",
   "62": "La firma ve qui\u00e9n declar\u00f3 la veracidad y cu\u00e1ndo porque esa declaraci\u00f3n es la base legal del insumo; el F5 figura No aplica para que nadie lo espere.",
   "64": "La observaci\u00f3n queda pegada al campo porque el proceso P-08 maneja observaciones por campo (Abierta, Respondida, Cerrada); devolver reabre el formulario solo para corregir eso.",
   "65": "La devoluci\u00f3n sale como un aviso sin cifras (RN-PT-96) y deja abierto solo el campo observado. Los d\u00edas que el cliente tarda en responder cuentan contra el vencimiento: por eso el reloj sigue corriendo mientras la MAT est\u00e1 devuelta.",
   "66": "Solo el campo observado queda abierto porque la devoluci\u00f3n es sobre lo que la firma se\u00f1al\u00f3; lo dem\u00e1s ya fue revisado y cambiarlo obligar\u00eda a revisarlo otra vez sin que nadie lo sepa.",
   "67": "La versi\u00f3n anterior no se borra porque RN-PT-42 proh\u00edbe sobrescribir soportes: cada archivo versiona con su huella para conservar la evidencia de lo que se recibi\u00f3 primero.",
   "69": "El sistema muestra qu\u00e9 cambi\u00f3 frente a la versi\u00f3n devuelta para que la firma revise solo eso, y deja a la vista la diferencia entre el patrimonio estimado y el reportado porque de esa cifra depende la sujeci\u00f3n.",
   "70": "La brecha la decide la firma porque admitirla es aceptar que el estudio sigue con esa limitaci\u00f3n; mientras nadie la decida el F6 no se puede aceptar, y la decisi\u00f3n queda con nombre y fecha.",
   "71": "La aceptaci\u00f3n de cada formulario es necesaria porque la compuerta C-ARR cuenta formularios Aceptados o No aplica; con observaciones abiertas o brechas sin decidir el sistema no deja aceptar.",
   "72": "El expediente muestra RI, versi\u00f3n, tama\u00f1o y huella porque RN-PT-42 los exige, y las alertas RN-PT-44 quedan visibles para que calidad y el socio las consideren.",
   "73": "El gerente no puede aprobar C-ARR porque la nota 10 reserva esa compuerta al socio. La sujeci\u00f3n ya figura en firme porque se recalcul\u00f3 con las cifras de la matriz y del F1 aceptados, no con el estimado del alta.",
   "74": "El resumen de brechas aparece antes de aprobar porque la nota 10 pide que el socio decida el arranque sabiendo qu\u00e9 insumo no existe, por qu\u00e9 y qui\u00e9n lo admiti\u00f3.",
   "75": "La socia s\u00ed aprueba porque todos los formularios que aplican est\u00e1n Aceptados y la brecha fue admitida; la bit\u00e1cora deja escrito con qu\u00e9 brecha se dio el arranque y el encargo pasa a An\u00e1lisis.",
   "76": "El flujo de la declaraci\u00f3n se dispara 60 d\u00edas antes aunque el informe local ya vaya adelante: cada obligaci\u00f3n tiene su tarjeta y su responsable. El proceso diario corre tambi\u00e9n los domingos, y los formularios no se piden dos veces.",
   "77": "El bloque queda incompleto porque RN-PT-33 exige identificar matriz \u00faltima y directa con documento soporte cuando hay grupo: sin eso la socia no tiene base para decidir la compuerta C-AM.",
   "78": "RN-PT-33 exige la matriz \u00faltima y la directa con un soporte. El organigrama es una brecha que la firma admiti\u00f3, as\u00ed que el sistema no lo vuelve a pedir ni acepta uno que llegue por fuera: ofrece un documento que ya est\u00e1 en el expediente, con su RI, donde consta la situaci\u00f3n de control. Lo que no pas\u00f3 por el portal no existe para el expediente.",
   "79": "La matriz muestra V1 y V2 porque RN-PT-47 revisa integridad (tipos, montos, duplicados) y RN-PT-48 cuadra totales con los EEFF; las R1125 anticipan errores del formato.",
   "81": "La validaci\u00f3n marca 6800 porque RN-PT-51 detecta tasas fuera del rango razonable como error de escala x1.000, igual que lo hizo el F4 del cliente.",
   "82": "El cursor salta a la celda porque cada validaci\u00f3n guarda hoja, columna y fila de origen: as\u00ed la correcci\u00f3n es exacta y no se busca a ojo en la hoja.",
   "83": "El principal se exige porque RN-PT-12 mide el tope de los pr\u00e9stamos (tipos 13 y 42) con el principal, y la R1125-05 pide principal y saldo en el formato.",
   "84": "El paquete no se genera porque RN-PT-50 bloquea la declaraci\u00f3n ante cualquier regla del formato incumplida: la R1125-07 exige indicador de rentabilidad con PR, CA y TU (RN-PT-64), y la casilla 88 no admite quedar en blanco porque va en cada registro.",
   "85": "Las alertas A desaparecen porque con el PLI asignado las dos operaciones con TU ya cumplen la R1125-07; para el paquete falta todav\u00eda la casilla 88.",
   "86": "Las casillas 87 y 88 son datos del encargo que se repiten en cada registro del 1125. La 87 la trae el F1 del cliente; la 88 la responde una persona de la firma porque el sistema no puede suponer que no hay acuerdo de costos compartidos: un NO puesto por defecto ser\u00eda una afirmaci\u00f3n ante la DIAN que nadie hizo.",
   "87": "El paquete arma el 1125 con el total del F120 porque la R1125-14 exige que los totales del encabezado cuadren con la suma de registros; ECOREX no presenta ante la DIAN.",
   "88": "La tabla muestra lo mismo que llevar\u00e1 el archivo, casilla por casilla, porque as\u00ed se revisa con el formulario en la mano: la deducibilidad de los egresos (casilla 66) y el saldo del pr\u00e9stamo (casilla 68) vienen del archivo del cliente; el sistema no los supone.",
   "89": "El XML sigue la estructura del Anexo T6.3 de la DIAN (cabecera y un registro item por operaci\u00f3n) porque es el archivo que el cliente va a cargar. El aviso deja dicho lo que la maqueta no tiene: la tabla de pa\u00edses de la DIAN y el paso por el prevalidador.",
   "91": "La consulta no corre porque C-EXT es la compuerta que limita a la IA: traer datos de una fuente externa necesita la autorizaci\u00f3n de una persona, con motivo, antes de ejecutarse.",
   "92": "La solicitud lleva motivo porque quien autoriza debe saber para qu\u00e9 se consulta; quien la pide no se la puede autorizar a s\u00ed mismo, por segregaci\u00f3n de funciones.",
   "93": "Autoriza el gerente porque C-EXT la decide el socio o el gerente del encargo; queda escrito qui\u00e9n pidi\u00f3 y qui\u00e9n autoriz\u00f3, que es lo que se revisa despu\u00e9s.",
   "94": "Cada comparable trae fuente y fecha porque RN-PT-65 lo exige, y el rango sigue el algoritmo del DUR 1.2.2.2.4.5 (RN-PT-67). La consulta queda en el expediente con su RI porque RN-PT-82 no admite cifras sin fuente: los comparables son cifras y su fuente es esa consulta. El paquete del 1125 queda Desactualizado por RN-PT-81.",
   "95": "El rechazo pide motivo porque RN-PT-65 exige que los comparables rechazados conserven su raz\u00f3n; el rango se recalcula porque ya no incluye ese dato.",
   "96": "El indicador se calcula con las cifras de la hoja 10 porque la HDC es la \u00fanica fuente de cifras (RN-PT-80); fuera del rango, RN-PT-68 lleva a la mediana. El ajuste es una propuesta con la f\u00f3rmula a la vista porque la norma no trae una f\u00f3rmula \u00fanica por indicador: la confirma una persona [Verificar con asesor].",
   "97": "La ventana deja cambiar la cifra solo con soporte porque el ajuste afecta la renta del cliente: si alguien se aparta de la propuesta debe quedar escrito por qu\u00e9 y d\u00f3nde est\u00e1 el c\u00e1lculo.",
   "98": "La casilla 86 solo se llena con un ajuste confirmado (R1125-10) y la confirmaci\u00f3n guarda qui\u00e9n y cu\u00e1ndo. Queda atada al rango y a las cifras con que se calcul\u00f3, para que un cambio posterior no deje un ajuste viejo en la declaraci\u00f3n.",
   "99": "El F-C3 no se guarda porque RN-PT-61 exige justificar el m\u00e9todo con los cuatro criterios del art. 260-3 y descartar los dem\u00e1s; sin eso el nodo IL-3.2 no tiene base.",
   "101": "El chequeo del an\u00e1lisis pasa a verde porque hay comparables aceptados con fuente y el m\u00e9todo est\u00e1 justificado (RN-PT-61 y 65). Es un c\u00e1lculo del sistema; la compuerta C-EXT es otra cosa: la autorizaci\u00f3n que dio el gerente.",
   "102": "El pr\u00e9stamo tiene bloque propio porque su tipo supera el tope de documentaci\u00f3n y el F-C3 del encargo analiza otra cosa: el margen de las operaciones de inventarios. La tasa de un pr\u00e9stamo se compara con tasas, no con m\u00e1rgenes, y la norma pide seis factores de comparabilidad.",
   "103": "La calificaci\u00f3n de riesgo y la solvencia las escribe una persona porque no est\u00e1n en la matriz ni en el F4; sin los seis factores no se sabe con qu\u00e9 pr\u00e9stamos se puede comparar este.",
   "104": "Las tasas entran con fuente y fecha de consulta porque RN-PT-65 pide lo mismo de cualquier comparable, y bajo la autorizaci\u00f3n C-EXT porque salen de una fuente externa. El rango se calcula igual que el de los m\u00e1rgenes.",
   "105": "El an\u00e1lisis lo confirma una persona porque el sistema calcula el rango pero no decide. Queda atado a la tasa, al principal y a las tasas comparables de ese momento: si alguno cambia, la confirmaci\u00f3n deja de valer.",
   "106": "El 3.1 queda bloqueado porque RN-PT-74 y el art. 260-7 par. 3 exigen documentar funciones, activos, riesgos y todos los costos de una contraparte JNC que recibe pagos.",
   "108": "El paquete se genera de nuevo porque RN-PT-81 marc\u00f3 Desactualizado el anterior al cambiar el rango. La casilla 86 sale del ajuste confirmado, y un paquete armado antes del an\u00e1lisis no lo tra\u00eda: si se quedara ese, la declaraci\u00f3n dir\u00eda una cosa y el informe otra.",
   "109": "La notificaci\u00f3n del pa\u00eds por pa\u00eds tiene su propio flujo, 45 d\u00edas antes, porque viaja dentro de la declaraci\u00f3n y vence con ella. Su \u00fanico formulario (el F6) ya estaba pedido y aceptado, as\u00ed que la tarjeta nace sin nada pendiente del cliente.",
   "111": "El borrador marca en amarillo las cifras porque RN-PT-82 proh\u00edbe cifras sin fuente en un texto de IA: cada una queda como marca de validaci\u00f3n hasta que alguien la respalde.",
   "112": "No se aprueba con marcas porque RN-PT-82 y RN-PT-84 exigen que una persona de la firma valide cada cifra y acepte el texto de IA antes de que cuente como aprobado.",
   "113": "La ventana llega vac\u00eda porque validar es afirmar que una persona ley\u00f3 el dato en un soporte: si el sistema lo trajera precargado, la validaci\u00f3n ser\u00eda un clic y no una lectura (RN-PT-82).",
   "114": "El avance sube porque cada subt\u00edtulo tiene un peso en la biblioteca y el porcentaje del documento es la suma de los pesos aprobados.",
   "117": "La verificaci\u00f3n detecta el c\u00f3digo F3.1 porque RN-PT-88 busca c\u00f3digos internos, nombres de otros clientes y notas; un residuo as\u00ed bloquea Candidato y, despu\u00e9s, C-EMI.",
   "119": "El documento queda Candidato porque RN-PT-86 exige verificaci\u00f3n cruzada global limpia: cifras consistentes, cero marcas, cotejo AL-DI sin diferencias (RN-PT-87) y sin residuos.",
   "121": "El informe maestro puede ser uno solo para todo el grupo: si lo prepara la casa matriz, la firma no lo redacta, pero debe quedar dicho por qui\u00e9n decide el alcance, que es el gerente o la socia.",
   "122": "El documento del grupo se adjunta al expediente porque es la evidencia de que la obligaci\u00f3n est\u00e1 cubierta; sin \u00e9l la emisi\u00f3n seguir\u00eda bloqueada por informe maestro sin terminar.",
   "123": "La notificaci\u00f3n se completa ahora porque viaja en las casillas 37 a 44 de la declaraci\u00f3n informativa y vence con ella (RN-PT-15); sin esos datos la emisi\u00f3n no pasa.",
   "124": "C-AM la decide la socia porque es un juicio: si los insumos del grupo alcanzan para sostener el informe maestro. El sistema muestra qu\u00e9 hay y qu\u00e9 falta, pero no decide.",
   "125": "La compuerta queda con nombre, fecha y motivo porque toda decisi\u00f3n de compuerta es auditable; sin C-AM aprobada la emisi\u00f3n no pasa.",
   "128": "El hallazgo no se guarda porque RN-PT-91 exige referencia de evidencia RI-nn: un hallazgo sin soporte no es verificable ni defendible ante una revisi\u00f3n posterior.",
   "129": "El hallazgo lleva un soporte del expediente (su RI) para que la objeci\u00f3n se pueda comprobar: aqu\u00ed la consulta de la base de comparables, donde consta la actividad del comparable objetado. La capa C6 (consultas externas) le da el c\u00f3digo C6-1 y solo cabe porque este encargo s\u00ed tuvo una consulta autorizada. El sem\u00e1foro cambia porque RN-PT-92 lo pone en rojo con un hallazgo A abierto: calidad manda sobre la emisi\u00f3n mientras no se corrija.",
   "130": "La ronda de revisi\u00f3n se cierra aunque haya un hallazgo abierto porque el informe de revisi\u00f3n deja constancia de lo que Calidad encontr\u00f3 en esta versi\u00f3n: el informe y la matriz de hallazgos entran al expediente con el sem\u00e1foro en rojo. No habilita la emisi\u00f3n; la documenta.",
   "131": "C-EMI no pasa porque la nota 10 y RN-PT-92 impiden emitir con un hallazgo A abierto: el flujo devuelve el encargo a elaboraci\u00f3n.",
   "132": "El documentador no puede aprobar porque RN-PT-93 exige que C-EMI la apruebe un socio distinto de quien document\u00f3: segregaci\u00f3n de funciones.",
   "133": "Solo calidad cierra porque el ciclo de hallazgos (PRO-RAL-01) pide control de cierre independiente con evidencia de la correcci\u00f3n; el autor no se revisa a s\u00ed mismo.",
   "134": "El hallazgo A deja la emisi\u00f3n bloqueada (RN-PT-92) todo el tiempo que tarde la correcci\u00f3n: el reloj corre, el sem\u00e1foro sigue en rojo y nadie puede aprobar por encima de calidad.",
   "136": "Las secciones y el paquete pasan a Desactualizado porque RN-PT-81 marca todo lo que usa un dato can\u00f3nico que cambi\u00f3; el documento sale de Candidato porque ya no est\u00e1 verificado.",
   "137": "La confirmaci\u00f3n cae porque estaba atada a la mediana anterior: con otro rango la cifra confirmada ya no es la que resulta, y el sistema no la lleva a la declaraci\u00f3n sin que alguien la mire de nuevo.",
   "139": "El ajuste confirmado con el rango vigente es el que leer\u00e1n el 3.10 y la casilla 86, para que informe y declaraci\u00f3n digan la misma cifra (R1125-15).",
   "142": "La verificaci\u00f3n coteja el informe contra el paquete de la declaraci\u00f3n, campo por campo (RN-PT-87). Con el paquete Desactualizado (RN-PT-81) ese cotejo dir\u00eda que todo cuadra contra cifras viejas; por eso el sistema se detiene y pide generarlo de nuevo antes de verificar.",
   "143": "El paquete se regenera porque el 1125 lleva el rango y el ajuste (casillas 78 a 86): con el rango vigente la declaraci\u00f3n y el informe dicen la misma cifra (R1125-15).",
   "144": "Vuelve a Candidato porque la verificaci\u00f3n cruzada (RN-PT-86) se repite sobre la versi\u00f3n nueva y encuentra cero residuos y cero diferencias con la declaraci\u00f3n.",
   "147": "El cierre queda con qui\u00e9n, cu\u00e1ndo y evidencia porque el hallazgo es parte de la bit\u00e1cora de calidad; el sem\u00e1foro se recalcula seg\u00fan RN-PT-92.",
   "148": "Hace falta una segunda revisi\u00f3n porque la primera describ\u00eda un documento con un hallazgo A abierto, y desde entonces cambiaron el rango, el ajuste y tres secciones. La nueva trae el control de cierre: qu\u00e9 pas\u00f3 con cada hallazgo de la ronda anterior. Sin revisi\u00f3n vigente la socia no puede aprobar.",
   "150": "La socia ve la cifra antes de aprobar porque el ajuste a la mediana cambia la renta del cliente: es una decisi\u00f3n de la firma, no un dato t\u00e9cnico escondido en un cap\u00edtulo. La pantalla dice qui\u00e9n lo confirm\u00f3, cu\u00e1ndo y con qu\u00e9 rango. Esta vista es una propuesta de la maqueta para validar con la firma.",
   "151": "C-EMI pasa porque se cumplen todas sus condiciones: sin hallazgos A abiertos (RN-PT-92), sin residuos (RN-PT-88), documento en Candidato (RN-PT-86), paquete de la declaraci\u00f3n vigente (RN-PT-81), informe maestro cubierto, notificaci\u00f3n completa, C-AM y C-EXT decididas y un socio distinto del documentador (RN-PT-93). La bit\u00e1cora deja dicho que aprob\u00f3 con el ajuste a la vista.",
   "152": "La calculadora muestra la sanci\u00f3n con su fuente porque las tarifas y topes del art. 260-11 son par\u00e1metros del a\u00f1o; la reducci\u00f3n es la del art. 640 del ET y el m\u00ednimo se respeta despu\u00e9s de reducir. Es una estimaci\u00f3n de exposici\u00f3n, no una liquidaci\u00f3n.",
   "154": "La versi\u00f3n publicada lleva huella y es inmutable porque RN-PT-89 lo exige; el aviso sale sin adjuntos porque RN-PT-96 proh\u00edbe archivos y cifras en correos.",
   "156": "El enlace vence a los 15 minutos porque RN-PT-97 exige enlaces firmados de corta vida y registro de cada descarga con usuario, fecha e IP.",
   "157": "El enlace vencido se rechaza y queda en la bit\u00e1cora porque RN-PT-97 audita toda descarga e intento: un enlace reenviado por correo no debe servir indefinidamente.",
   "158": "El cliente ve el resultado en el portal porque la cifra afecta su declaraci\u00f3n de renta y no deber\u00eda enterarse busc\u00e1ndola en un cap\u00edtulo del informe. Se muestra solo dentro del portal: RN-PT-96 proh\u00edbe cifras en los correos. Esta vista es una propuesta de la maqueta para validar con la firma.",
   "159": "\u00abEnterado\u00bb deja escrito qui\u00e9n lo vio y cu\u00e1ndo: si despu\u00e9s hay diferencias sobre el ajuste, la firma puede mostrar que el cliente lo conoci\u00f3 antes de presentar.",
   "160": "Los recordatorios salen 7, 3 y 1 d\u00eda antes del vencimiento (RN-PT-24; los d\u00edas se configuran en los par\u00e1metros del a\u00f1o) y solo mientras el encargo no est\u00e9 presentado. Van al equipo y al cliente, sin cifras.",
   "161": "RN-PT-23 pide verificar el RUT y la firma electr\u00f3nica a m\u00e1s tardar tres d\u00edas h\u00e1biles antes del vencimiento, porque son los dos motivos por los que un cliente no logra presentar el \u00faltimo d\u00eda. El sistema crea la tarea ese d\u00eda; si nadie la marca, al d\u00eda siguiente sube a la socia.",
   "162": "La tarea es del cliente porque el RUT y la firma electr\u00f3nica son suyos: la firma no puede verificarlos por \u00e9l, solo ver si la marc\u00f3 y cu\u00e1ndo.",
   "163": "El sistema no presenta ante la DIAN: el cliente lo hace con su firma electr\u00f3nica y despu\u00e9s carga el acuse. Presentar dos d\u00edas antes del vencimiento deja margen por si la DIAN rechaza el archivo.",
   "164": "El di\u00e1logo dice qu\u00e9 acuse se espera porque el acuse es la prueba de que el cliente present\u00f3 esa obligaci\u00f3n y no otra: formulario, NIT, a\u00f1o y la versi\u00f3n publicada.",
   "165": "El acuse se rechaza porque el archivo no corresponde a la obligaci\u00f3n; aceptar cualquier n\u00famero dejar\u00eda como Presentada una obligaci\u00f3n sin prueba. El rechazo queda en la bit\u00e1cora.",
   "166": "La obligaci\u00f3n pasa a Presentada porque el acuse corresponde y queda ligado a la versi\u00f3n publicada. El pa\u00eds por pa\u00eds queda Notificado con ese acuse porque la notificaci\u00f3n va dentro de la declaraci\u00f3n.",
   "167": "Todas las obligaciones quedan Presentadas porque cada una tiene su acuse; ECOREX no presenta ante la DIAN, registra la prueba de que el cliente present\u00f3. El encargo sigue Entregado hasta que la socia lo cierre.",
   "169": "Las tarjetas terminan en la columna Presentado porque el estado del flujo BPMN mueve la columna del tablero; nadie las arrastr\u00f3 a mano.",
   "171": "La biblioteca cuenta hallazgos por tipo porque RN-PT-94 alerta un defecto del proceso cuando el mismo tipo aparece en tres encargos; con dos a\u00fan no se enciende.",
   "172": "La cartera cuenta el encargo en Presentados porque ya tiene todos sus acuses y no le queda vencimiento pendiente; por estado figura en Entregado, a la espera del cierre. Los dem\u00e1s encargos no se movieron mientras el reloj avanz\u00f3 seis meses: el sem\u00e1foro se recalcula con la holgura, los hallazgos y los pendientes vencidos del cliente, y por eso casi todos pasan a rojo.",
   "174": "El cierre lo firma la socia del encargo (decisi\u00f3n del usuario) y solo cabe con el acuse de todas las obligaciones y sin hallazgos por resolver. La ventana le dice cu\u00e1ndo se archiva solo y hasta cu\u00e1ndo se conserva: 30 d\u00edas y 10 a\u00f1os, los dos como par\u00e1metros.",
   "175": "Cerrado queda en solo consulta porque lo presentado ante la DIAN no se modifica. A los 30 d\u00edas el sistema lo archiva sin que nadie lo pida; una correcci\u00f3n o un requerimiento de la DIAN se tramitan aparte."
  },
  "q": "Llevar un encargo nuevo de EXPORTADORA DEMO de punta a punta y con el calendario de un a\u00f1o normal: se crea en marzo, los flujos se disparan en sus fechas de junio y julio, el cliente entrega en junio, la firma elabora en julio y agosto y el cliente presenta en septiembre, viendo cada control que el sistema aplica.",
  "r": "Proceso del encargo de la nota 10 (del alta a la presentaci\u00f3n, con las compuertas C-ARR, C-AM, C-EXT y C-EMI, cada una decidida por una persona; la temporada termina con el cierre que firma la socia; el archivo llega solo 30 d\u00edas despu\u00e9s) y reglas RN-PT de la nota 13, sobre los art\u00edculos 260-1 a 260-11 del ET.",
  "s": "El sistema calcula la sujeci\u00f3n con la UVT del a\u00f1o (preliminar hasta que el cliente entrega sus cifras), ancla la biblioteca, dispara cada flujo en su fecha, exige insumos aceptados antes de analizar, deja cada compuerta en manos de quien debe decidirla, cruza matriz, rango, documento y paquete de la declaraci\u00f3n, le muestra el ajuste a la socia y al cliente, solo deja emitir cuando no hay hallazgos A, residuos, compuertas pendientes ni diferencias con la declaraci\u00f3n y Calidad emiti\u00f3 su revisi\u00f3n, y solo deja cerrar con el acuse de todas las obligaciones."
 },
 "D05": {
  "q": "Declarar ante la DIAN a un vinculado del exterior que de verdad no tiene n\u00famero de identificaci\u00f3n fiscal, sin inventarle uno.",
  "r": "Instructivo del Formulario 120 y nota 05: tipo de documento 42 para el extranjero con identificaci\u00f3n; 43 con un n\u00famero de la serie 444444001 en adelante solo para el que no la tiene. RN-PT-31 y R1125-11. Que lo declare el gerente o la socia es decisi\u00f3n de dise\u00f1o de la maqueta.",
  "s": "El sistema no acepta dejar el Tax ID en blanco y tampoco pone 43 por su cuenta. El gerente declara que el vinculado no tiene identificaci\u00f3n y escribe por qu\u00e9; queda en la bit\u00e1cora con su nombre. Desde ah\u00ed el vinculado sale con documento 43 y el siguiente n\u00famero de la serie, y deja de ser error de la matriz.",
  "p": {
   "1": "La matriz marca error A porque Demo Envases M\u00e9xico tiene operaciones y no tiene Tax ID.",
   "2": "Se va a Vinculados porque la identificaci\u00f3n es un dato del vinculado.",
   "3": "El aviso explica la consecuencia antes de aceptar: documento 43 y n\u00famero de la serie; si el vinculado s\u00ed tiene identificaci\u00f3n, hay que escribirla y va con 42.",
   "4": "Sin motivo no deja porque usar el 43 para un vinculado que s\u00ed tiene identificaci\u00f3n es un error del formato; la firma debe poder explicar por qu\u00e9 lo us\u00f3.",
   "5": "El motivo queda escrito porque es la evidencia de que alguien verific\u00f3 que el vinculado no tiene n\u00famero fiscal.",
   "6": "El vinculado queda con documento 43 y el n\u00famero 444444001, el primero de la serie para este encargo.",
   "7": "El error del vinculado desaparece porque ya se sabe con qu\u00e9 documento va en el formato.",
   "8": "En la tabla del 1125 el registro de Demo Envases M\u00e9xico sale con documento 43 y el n\u00famero de la serie."
  }
 },
 "D06": {
  "q": "Evitar que un egreso salga en la declaraci\u00f3n como deducible sin que nadie lo haya dicho.",
  "r": "Casilla 66 del formato 1125 (costo o deducci\u00f3n solicitado en renta: SI o NO; obligatoria en los tipos 30 a 58) y regla R1125-03; RN-PT-50 la hace bloqueante.",
  "s": "La matriz tiene la columna I para la casilla 66. Lo que viene en el archivo del cliente trae su respuesta; lo que teclea la firma no tiene respuesta por defecto. Mientras falte, la validaci\u00f3n marca la celda, R1125-03 incumple y el paquete no se genera.",
  "p": {
   "1": "La matriz de INDUSTRIAS MUESTRA est\u00e1 sin errores: sus tres operaciones vienen del archivo del cliente con la casilla 66 respondida.",
   "2": "La fila nueva es un egreso (36, otros servicios) tecleado por la firma.",
   "3": "Se escribe el monto para que la fila sea una operaci\u00f3n completa.",
   "4": "La validaci\u00f3n marca la celda I5 porque el sistema no asume que el egreso fue deducible: con NO, el registro no lleva m\u00e9todo ni rango, as\u00ed que la respuesta cambia lo que se declara.",
   "5": "El paquete no se genera porque R1125-03 incumple (RN-PT-50).",
   "6": "Diego responde SI con el dato del cliente; queda en la bit\u00e1cora qui\u00e9n lo respondi\u00f3.",
   "7": "Con la casilla respondida el paquete se genera."
  }
 },
 "D07": {
  "q": "Declarar un pr\u00e9stamo con vinculados con sus tres datos: principal, saldo al cierre y tasa.",
  "r": "Casillas 67 (monto del principal) y 68 (saldo del principal a 31 de diciembre) del formato 1125 y regla R1125-05: en los tipos 13 y 42 son obligatorias y el monto de la operaci\u00f3n es el inter\u00e9s.",
  "s": "La matriz tiene la columna H para el saldo. Si falta, el sistema no repite el principal: marca la celda, lleva a ella y bloquea el paquete hasta que se escriba el dato.",
  "p": {
   "1": "La validaci\u00f3n marca la celda H5: el pr\u00e9stamo trae principal y tasa pero no el saldo a 31 de diciembre.",
   "2": "El bot\u00f3n Ir lleva a la celda exacta para no buscarla en la tabla.",
   "3": "Diego escribe el saldo que inform\u00f3 el cliente: es menor que el principal porque hubo abonos en el a\u00f1o.",
   "4": "Sin errores en el pr\u00e9stamo: la casilla 67 lleva el principal y la 68 el saldo, cada una con su dato."
  }
 },
 "D08": {
  "q": "No declarar por omisi\u00f3n que la empresa no tiene acuerdos de costos compartidos ni reestructuraciones.",
  "r": "Casillas 87 (reestructuraci\u00f3n empresarial) y 88 (acuerdo de costos compartidos) del formato 1125: SI o NO, obligatorias en cada registro. Que falte una bloquee el paquete es RN-PT-50 aplicada por la maqueta.",
  "s": "La casilla 87 se toma de la respuesta del cliente en su formulario F1 cuando ya la dio; la 88 la responde la firma en la pesta\u00f1a Matriz. El sistema no escribe NO por defecto: si falta una, el paquete no se genera.",
  "p": {
   "1": "Los datos del encargo que van en cada registro est\u00e1n junto a la matriz, porque se declaran una vez y se repiten en todos los registros.",
   "2": "La casilla 88 est\u00e1 sin responder y el sistema lo dice.",
   "3": "El paquete no se genera: un NO que nadie respondi\u00f3 ser\u00eda una afirmaci\u00f3n ante la DIAN sin respaldo.",
   "4": "Diego responde NO con lo que confirm\u00f3 el cliente; queda en la bit\u00e1cora.",
   "5": "Con las dos casillas respondidas el paquete se genera y los tres registros llevan la misma respuesta."
  }
 },
 "E07": {
  "q": "Usar en la declaraci\u00f3n la cifra de ajuste que calcul\u00f3 el asesor, dejando rastro de por qu\u00e9 no es la del sistema.",
  "r": "RN-PT-68 y casilla 86. Decisi\u00f3n de la firma: la f\u00f3rmula del sistema es una propuesta; si se cambia la cifra, se exige el soporte (regla de control de la maqueta, marcada para validar con el asesor).",
  "s": "Deja escribir una cifra distinta a la propuesta, pero no la confirma sin soporte. Guarda la cifra, la propuesta que hab\u00eda, el soporte, qui\u00e9n y cu\u00e1ndo.",
  "p": {
   "1": "El sistema propone $ 176.625.758 con la f\u00f3rmula de MCG sobre los totales de la compa\u00f1\u00eda.",
   "2": "Se abre la confirmaci\u00f3n.",
   "3": "Diego escribe la cifra del asesor, calculada sobre el segmento analizado.",
   "4": "No deja confirmar: una cifra distinta a la propuesta sin explicaci\u00f3n no se podr\u00eda defender ante la DIAN.",
   "5": "El soporte dice de d\u00f3nde sale la cifra y d\u00f3nde queda la memoria de c\u00e1lculo.",
   "6": "Queda confirmada la cifra del asesor; la bit\u00e1cora guarda tambi\u00e9n la propuesta que se cambi\u00f3."
  }
 },
 "E08": {
  "q": "Que un ajuste confirmado no siga valiendo cuando cambian los datos con los que se calcul\u00f3.",
  "r": "RN-PT-81 (un cambio en un dato de origen desactualiza lo que depende de \u00e9l), RN-PT-68 y R1125-10.",
  "s": "La confirmaci\u00f3n guarda con qu\u00e9 rango, indicador y cifras se dio. Si alguno cambia, la confirmaci\u00f3n deja de valer: el ajuste vuelve a quedar por confirmar con la nueva propuesta y el paquete se bloquea.",
  "p": {
   "1": "El ajuste aparece confirmado con la propuesta del sistema.",
   "2": "Rechazar un comparable pide motivo (RN-PT-65).",
   "3": "Con un comparable menos el rango y la mediana cambian.",
   "4": "El ajuste queda otra vez por confirmar: la cifra anterior era para otra mediana.",
   "5": "R1125-10 incumple porque el resultado sigue fuera del rango y no hay ajuste confirmado para el rango vigente.",
   "6": "El paquete no se genera hasta que alguien confirme el ajuste nuevo."
  }
 },
 "E09": {
  "q": "Impedir que el indicador de la parte analizada sea un n\u00famero escrito a mano que no corresponde a sus cifras.",
  "r": "RN-PT-80 (las cifras se leen solo de la hoja de datos consolidada) y RN-PT-66 (la parte analizada usa los datos del a\u00f1o gravable). Exigir el origen cuando el indicador escrito no coincide es regla de control de la maqueta.",
  "s": "Calcula el indicador con las cifras de la parte analizada y lo compara con el escrito. Si no coinciden lo dice, pide de d\u00f3nde sale el valor escrito, no propone ajuste y no da el an\u00e1lisis por completo. Un bot\u00f3n toma el valor calculado.",
  "p": {
   "1": "Las cifras de la parte analizada y el indicador calculado est\u00e1n a la vista: 3,00 %.",
   "2": "Con 5,00 % la empresa quedar\u00eda dentro del rango y sin ajuste; el sistema marca que ese valor no sale de las cifras.",
   "3": "Pide el origen porque puede haber una raz\u00f3n v\u00e1lida (por ejemplo, estados financieros segmentados), pero tiene que quedar escrita.",
   "4": "Al usar el calculado el indicador vuelve a 3,00 % y coincide.",
   "5": "Con el indicador correcto la empresa queda fuera del rango y el sistema vuelve a proponer el ajuste."
  }
 },
 "G13": {
  "q": "Detectar antes de emitir que la declaraci\u00f3n informativa ya no dice lo mismo que el informe local, aunque el m\u00e9todo no haya cambiado.",
  "r": "RN-PT-87 (cotejo del informe local con la declaraci\u00f3n) y R1125-15. La maqueta compara m\u00e9todo, indicador, rango, monto del tipo analizado, tipo de vinculaci\u00f3n y deducibilidad.",
  "s": "Al aprobar cada secci\u00f3n del informe se guarda lo que esa secci\u00f3n dice. La verificaci\u00f3n cruzada compara eso con la matriz vigente; cualquier diferencia abre un hallazgo A autom\u00e1tico, deja el reporte en el expediente y niega Candidato.",
  "p": {
   "1": "Se abre la matriz porque es la fuente de la declaraci\u00f3n.",
   "2": "El monto de la operaci\u00f3n analizada cambia despu\u00e9s de aprobado el informe: el m\u00e9todo y el indicador siguen iguales.",
   "3": "La verificaci\u00f3n cruzada se corre desde el documento.",
   "4": "El cotejo encuentra que el monto del tipo analizado en la declaraci\u00f3n no es el que el informe analiz\u00f3; antes solo comparaba m\u00e9todo e indicador y esto pasaba sin verse.",
   "5": "El resumen muestra el hallazgo A y el sem\u00e1foro en rojo (RN-PT-92)."
  }
 },
 "TP01": {
  "p": {
   "1": "La grilla muestra para cada flujo cu\u00e1ntos d\u00edas antes del vencimiento se dispara y en qu\u00e9 fecha cae: el programador no dispara nada antes de ese d\u00eda.",
   "3": "Se adelantan 20 d\u00edas de una vez para ver qu\u00e9 hace el proceso diario cuando el salto cubre dos fechas de disparo distintas.",
   "4": "El proceso diario corre cada d\u00eda del salto, no una sola vez al final: cada flujo se dispara el d\u00eda que le tocaba y la tarea nace con esa fecha.",
   "6": "La bit\u00e1cora deja cada disparo con su propia fecha (18 de julio y 2 de agosto), no con la del d\u00eda al que salt\u00f3 el reloj. Y dice que los formularios ya estaban pedidos: el cliente no recibe dos veces el mismo pedido."
  },
  "q": "Que la bit\u00e1cora y el tablero cuenten lo que pas\u00f3 el d\u00eda en que pas\u00f3, aunque el reloj de la maqueta salte varias semanas, y que el cliente no reciba pedidos repetidos.",
  "r": "Nota 10: el programador dispara cada flujo N d\u00edas antes del vencimiento de su obligaci\u00f3n (RN-PT-20 fija el vencimiento). Trazabilidad de la bit\u00e1cora: cada hecho con su fecha.",
  "s": "El sistema recorre los d\u00edas del salto, dispara cada flujo en su fecha y fecha la tarea y la bit\u00e1cora con ese d\u00eda. Lleva la cuenta de qu\u00e9 formularios se pidieron y con cu\u00e1l flujo, y no los vuelve a pedir."
 },
 "TP02": {
  "p": {
   "1": "Los cap\u00edtulos est\u00e1n aprobados, pero el documento no est\u00e1 verificado: el cambio del rango tumb\u00f3 la verificaci\u00f3n anterior (RN-PT-81).",
   "2": "El sistema se detiene antes de cotejar porque el paquete de la declaraci\u00f3n est\u00e1 Desactualizado: comparar el informe con cifras viejas dar\u00eda un \"sin diferencias\" que no es cierto.",
   "4": "El paquete se genera de nuevo desde la Matriz porque de ah\u00ed salen el rango y el ajuste que van en las casillas 78 a 86.",
   "6": "Con el paquete vigente el cotejo s\u00ed corre (RN-PT-87): sin diferencias, sin marcas y sin residuos, el documento pasa a Candidato."
  },
  "q": "Que el informe local nunca quede Candidato habiendo sido cotejado contra un paquete de la declaraci\u00f3n que ya no corresponde al an\u00e1lisis.",
  "r": "RN-PT-81 (lo que depende de un dato que cambi\u00f3 queda Desactualizado), RN-PT-86 (verificaci\u00f3n cruzada antes de Candidato) y RN-PT-87 (cotejo del informe contra la declaraci\u00f3n, campo por campo).",
  "s": "El sistema revisa primero el estado del paquete: si est\u00e1 Desactualizado no corre el cotejo, lo dice en pantalla y lo deja en la bit\u00e1cora. Generado de nuevo, verifica y solo entonces deja el documento en Candidato."
 },
 "TP03": {
  "p": {
   "1": "El aviso sale en rojo junto a las compuertas porque el resultado est\u00e1 fuera del rango y nadie ha confirmado el ajuste: la socia lo ve sin tener que abrir el an\u00e1lisis.",
   "3": "El ajuste lo confirma quien hizo el an\u00e1lisis; la socia lo ve, no lo digita.",
   "5": "La confirmaci\u00f3n guarda la cifra, el nombre y la fecha, atada al rango con que se calcul\u00f3.",
   "7": "Ahora el aviso trae la cifra confirmada, qui\u00e9n la confirm\u00f3 y cu\u00e1ndo: es lo que la socia tiene delante cuando decide la emisi\u00f3n, y la bit\u00e1cora deja dicho que aprob\u00f3 con el ajuste a la vista."
  },
  "q": "Que la socia no apruebe la emisi\u00f3n sin haber visto que el estudio concluye un ajuste que cambia la renta del cliente.",
  "r": "RN-PT-68 (fuera del rango, ajuste a la mediana), R1125-10 (la casilla 86 solo con ajuste confirmado) y compuerta C-EMI de la nota 10. La vista en el resumen es una propuesta de la maqueta, por validar con la firma.",
  "s": "El sistema muestra en el resumen del encargo, antes de las compuertas, el indicador, el rango y el ajuste: en rojo si est\u00e1 sin confirmar y con cifra, responsable y fecha cuando ya se confirm\u00f3."
 },
 "TP04": {
  "p": {
   "1": "El bloque del grupo no tiene soporte y el sistema sabe por qu\u00e9: el organigrama es una brecha que la firma admiti\u00f3 en el F6.",
   "2": "El aviso explica que no se va a pedir de nuevo un documento que no existe: el soporte tiene que ser algo que ya est\u00e9 en el expediente.",
   "3": "El soporte queda citado con su RI: el certificado de existencia que el cliente carg\u00f3 por el portal, donde consta la situaci\u00f3n de control. Nada llega por fuera del expediente."
  },
  "q": "Que la firma pueda documentar la matriz \u00faltima y la directa cuando el organigrama no existe, sin inventar un documento ni recibirlo por fuera del portal.",
  "r": "RN-PT-33 (matriz \u00faltima y directa con soporte) y RN-PT-82 (nada sin fuente en el expediente); nota 10, P-08: la brecha declarada la decide la firma.",
  "s": "El sistema detecta la brecha admitida del organigrama, cambia el bot\u00f3n para usar un documento del expediente y deja el soporte con su RI y el motivo en la bit\u00e1cora. Si el expediente no tiene el certificado, dice que hay que pedirlo al cliente por el portal."
 },
 "BB01": {
  "p": {
   "3": "La versi\u00f3n queda en aprobaci\u00f3n porque metodolog\u00eda prepara y el socio aprueba (RF-MET-08). Mientras tanto la biblioteca vigente sigue siendo la v3 y los encargos que se activen hoy se anclan a ella.",
   "4": "Laura no puede aprobar lo que ella misma prepar\u00f3: si la misma persona prepara y aprueba, la aprobaci\u00f3n no controla nada.",
   "7": "Al aprobar la socia, la v4 se publica y el historial guarda las dos firmas: qui\u00e9n la prepar\u00f3 y qui\u00e9n la aprob\u00f3."
  },
  "q": "Que una versi\u00f3n nueva de la biblioteca no empiece a regir con la sola mano de metodolog\u00eda.",
  "r": "Nota 10, P-02 y RF-MET-08: la biblioteca aprobada es de versi\u00f3n N; metodolog\u00eda prepara y publica, y el socio aprueba los cambios. RN-PT-04: los encargos se anclan a la versi\u00f3n vigente.",
  "s": "El sistema guarda la versi\u00f3n preparada como pendiente, sigue aplicando la vigente, no deja que metodolog\u00eda la apruebe ni que prepare otra mientras tanto, y la publica solo cuando un socio la aprueba, dejando ambos nombres en el historial."
 },
 "BB02": {
  "p": {
   "6": "Sin motivo no se devuelve porque metodolog\u00eda necesita saber qu\u00e9 corregir; una devoluci\u00f3n muda obliga a adivinar.",
   "8": "La v4 no se publica: el 2.9 sale del \u00e1rbol, sigue rigiendo la v3 y el historial guarda qui\u00e9n la devolvi\u00f3 y por qu\u00e9. Metodolog\u00eda puede preparar otra con la correcci\u00f3n."
  },
  "q": "Que la socia pueda decir que no a una versi\u00f3n de la biblioteca y que eso quede escrito.",
  "r": "RF-MET-08 (nota 10, P-02): el socio aprueba los cambios de la biblioteca; aprobar supone poder devolver. RN-PT-04: lo que no se publica no llega a ning\u00fan encargo.",
  "s": "El sistema exige el motivo de la devoluci\u00f3n, retira el cambio preparado, mantiene la versi\u00f3n vigente y deja la versi\u00f3n devuelta en el historial con el nombre de la socia y su nota."
 },
 "IM06": {
  "p": {
   "2": "El idioma lo decide el gerente porque es una definici\u00f3n del alcance del encargo. Al elegir ingl\u00e9s aparece el aviso: la DIAN puede pedir la traducci\u00f3n oficial y hay 20 d\u00edas h\u00e1biles para entregarla. El requerimiento no se registra ahora, sino cuando la DIAN lo pida."
  },
  "q": "Presentar el informe maestro en ingl\u00e9s, como lo prepara el grupo, sabiendo el riesgo que eso trae.",
  "r": "Nota 04 (reglas generales del DUR sobre documentaci\u00f3n comprobatoria): el informe maestro puede presentarse en ingl\u00e9s; la DIAN puede pedir traducci\u00f3n oficial, con 20 d\u00edas h\u00e1biles para entregarla.",
  "s": "El sistema guarda el idioma del informe maestro, lo deja en la bit\u00e1cora con qui\u00e9n lo decidi\u00f3 y muestra el aviso de la traducci\u00f3n oficial mientras el informe est\u00e9 en ingl\u00e9s."
 },
 "MC01": {
  "p": {
   "1": "El aviso aparece porque el arranque del encargo (C-ARR) no est\u00e1 aprobado: el cliente no ha enviado sus formularios y el informe maestro se arma con lo que ellos traen.",
   "2": "El organigrama del IM-1 sale del F6 del grupo. Con el F6 pendiente no hay organigrama, aunque alguien haya escrito el nombre de la matriz en Vinculados.",
   "3": "No se redacta porque RN-PT-85 lo impide: un bloque escrito sobre un formulario vac\u00edo o sin aceptar es un texto sin fuente. El intento queda en la bit\u00e1cora."
  },
  "q": "Que nadie adelante el informe maestro antes de que el cliente entregue y la firma acepte la informaci\u00f3n del grupo.",
  "r": "RN-PT-85 (RF-MET-07, bloquea): un nodo no se redacta si su formulario fuente est\u00e1 vac\u00edo o sin C-ARR. RN-PT-82: nada sin fuente en el expediente.",
  "s": "El sistema revisa primero la compuerta C-ARR y despu\u00e9s la C-AM; sin el arranque aprobado no redacta ning\u00fan bloque del informe maestro, dice por qu\u00e9 y lo deja en la bit\u00e1cora. El insumo del IM-1 solo cuenta con el F6 aceptado."
 },
 "MC02": {
  "p": {
   "1": "La entidad presenta el informe porque fue designada sustituta y el grupo supera el umbral. La notificaci\u00f3n est\u00e1 vac\u00eda.",
   "2": "El bot\u00f3n no trae a la matriz del F6: quien presenta es esta entidad, as\u00ed que la notificaci\u00f3n lleva su raz\u00f3n social, Colombia y su NIT. Decir que presenta la matriz ser\u00eda contradecir el informe que la propia entidad va a radicar."
  },
  "q": "Que la notificaci\u00f3n del pa\u00eds por pa\u00eds diga la verdad cuando la que presenta el informe es la propia entidad.",
  "r": "Nota 04 y Res. 227 art. 1.6.4.5: la notificaci\u00f3n dice si la entidad es matriz o sustituta y, si no, el nombre de la entidad que presenta, su pa\u00eds, su NIT o TIN y la fecha. DUR 1.2.2.2.3.3 num. 2: la sustituta designada presenta.",
  "s": "El sistema mira si la entidad presenta o notifica. Si presenta, ofrece llenar la notificaci\u00f3n con los datos de la propia entidad y su rol; solo cuando presenta otra trae del F6 a esa otra entidad."
 },
 "MC03": {
  "p": {
   "1": "La notificaci\u00f3n estaba completa y era correcta: la entidad no presentaba y nombraba a su matriz suiza.",
   "3": "Al superar el umbral como sustituta, la entidad pasa a presentar. La notificaci\u00f3n guardada sigue nombrando a la matriz: el sistema la marca \u00abNo coincide\u00bb y dice qu\u00e9 est\u00e1 mal. Un dato que era cierto dej\u00f3 de serlo y nadie lo toc\u00f3.",
   "6": "Con los datos de la propia entidad la notificaci\u00f3n vuelve a coincidir con el rol."
  },
  "q": "Que un cambio de rol no deje viva una notificaci\u00f3n que ya no corresponde.",
  "r": "Res. 227 art. 1.6.4.5 (nota 04): la notificaci\u00f3n identifica a la entidad que presenta el informe. Coherencia entre la notificaci\u00f3n y el rol: regla de la maqueta, por confirmar con la firma.",
  "s": "El sistema compara la entidad de la notificaci\u00f3n con la que realmente presenta seg\u00fan el rol y el umbral; si no coinciden lo marca en la pesta\u00f1a, lo cuenta como pendiente del pa\u00eds por pa\u00eds y lo corrige con un clic del documentador."
 },
 "MC04": {
  "p": {
   "3": "No se registra porque el requerimiento es un hecho que ya ocurri\u00f3: la DIAN lo pidi\u00f3 en una fecha. Con una fecha futura el sistema calcular\u00eda un vencimiento que no existe y lo pondr\u00eda en el calendario."
  },
  "q": "Que el plazo de la traducci\u00f3n oficial se calcule desde una fecha real.",
  "r": "Nota 04: la traducci\u00f3n oficial se entrega dentro de los 20 d\u00edas h\u00e1biles siguientes a la solicitud de la DIAN. Que no se admita una fecha futura es una regla de la maqueta, por confirmar con la firma.",
  "s": "El sistema compara la fecha escrita con la de hoy; si es posterior no registra el requerimiento, lo explica y deja el intento en la bit\u00e1cora."
 },
 "MC05": {
  "p": {
   "2": "No trae nada porque el F6 no est\u00e1 aceptado: lo que el cliente no ha enviado, o la firma no ha revisado, no es todav\u00eda un dato del expediente."
  },
  "q": "Que la notificaci\u00f3n no se llene con datos de un formulario que el cliente no ha entregado.",
  "r": "RN-PT-82 (nada sin fuente en el expediente) y RN-PT-85 (el formulario fuente debe estar aceptado).",
  "s": "El sistema solo trae la entidad que presenta desde un F6 aceptado; si est\u00e1 pendiente o devuelto lo dice y deja la notificaci\u00f3n como estaba."
 },
 "CA-01": {
  "p": {
   "3": "La severidad D es una observaci\u00f3n: queda escrita en la matriz de hallazgos pero no mueve el sem\u00e1foro ni bloquea la emisi\u00f3n.",
   "7": "Sin capa no se guarda porque el c\u00f3digo del hallazgo se arma con ella (C{capa}-{n}): sin capa no tendr\u00eda c\u00f3mo citarse en el informe de revisi\u00f3n.",
   "9": "C6 se rechaza porque es la capa de las consultas externas y este encargo no tiene ninguna consulta autorizada (C-EXT): un hallazgo no puede salir de una revisi\u00f3n que no existi\u00f3.",
   "11": "Nace como C1-1 porque es el primer hallazgo de la capa C1 en este encargo. El sem\u00e1foro sigue en amarillo por el hallazgo B que ya hab\u00eda: RN-PT-92 no cuenta las severidades C ni D."
  },
  "q": "Registrar una observaci\u00f3n menor con todo lo que el requerimiento pide de un hallazgo: capa, severidad, tipo y evidencia.",
  "r": "Ciclo de hallazgos del requerimiento de calidad: c\u00f3digo C{capa}-{n}, severidad de A a D, evidencia RI-nn (RN-PT-91) y sem\u00e1foro de calidad (RN-PT-92). Decisi\u00f3n del usuario: las capas se manejan por su c\u00f3digo (C1 a C6); el nombre de cada una se define con la firma.",
  "s": "El sistema no guarda un hallazgo sin capa, rechaza la capa C6 (consultas externas) en un encargo que no tuvo consulta autorizada, arma el c\u00f3digo con la capa y un consecutivo, y recalcula el sem\u00e1foro de calidad sin contar las severidades C y D."
 },
 "CA-02": {
  "p": {
   "5": "Parcial sigue contando como sin resolver porque una correcci\u00f3n a medias no quita el riesgo: el estado sirve para dejar escrito qu\u00e9 se corrigi\u00f3 y qu\u00e9 falta.",
   "6": "Calidad no puede aceptar porque aceptar es asumir el riesgo, y eso le corresponde a quien firma el informe. Quien encontr\u00f3 el error no decide que no importa.",
   "9": "La emisi\u00f3n sigue bloqueada porque RN-PT-92 mira los hallazgos A sin resolver, y Parcial lo es.",
   "12": "Dos letras no bastan porque la motivaci\u00f3n va al informe de revisi\u00f3n y debe entenderse sola, por alguien que lo lea a\u00f1os despu\u00e9s.",
   "14": "El hallazgo deja de bloquear porque Aceptado con motivaci\u00f3n es un estado resuelto: la socia asumi\u00f3 el riesgo con su nombre y su fecha. El hallazgo no desaparece: queda en la matriz con el motivo."
  },
  "q": "Decidir qu\u00e9 pasa con un hallazgo A que no se pudo corregir del todo: dejarlo en Parcial o que la socia lo acepte con su motivaci\u00f3n.",
  "r": "Estados del hallazgo del requerimiento: Abierto, Parcial, Cerrado y Aceptado con motivaci\u00f3n. RN-PT-92: un hallazgo A sin resolver bloquea la emisi\u00f3n. Criterio de la maqueta, por confirmar con la firma: acepta solo la socia del encargo, con una motivaci\u00f3n de al menos 20 caracteres.",
  "s": "El sistema cuenta el hallazgo Parcial como sin resolver, no deja que Calidad lo acepte, exige a la socia una motivaci\u00f3n que explique la decisi\u00f3n y, aceptado, lo saca del bloqueo dejando su nombre, la fecha y el motivo en la bit\u00e1cora y en el informe de revisi\u00f3n."
 },
 "CA-03": {
  "p": {
   "2": "La revisi\u00f3n 1 sale en amarillo porque hay un hallazgo B abierto: el informe no espera a que todo est\u00e9 limpio, deja constancia de lo que Calidad encontr\u00f3 en esta versi\u00f3n.",
   "3": "No se emite otra porque nada cambi\u00f3 desde la revisi\u00f3n 1: dos informes iguales no le dicen nada nuevo a la socia.",
   "7": "La revisi\u00f3n 1 queda sin efecto porque describe un hallazgo abierto que ya no lo est\u00e1: lo que diga el informe tiene que coincidir con el estado real.",
   "8": "La revisi\u00f3n 2 trae el control de cierre porque la socia necesita ver, hallazgo por hallazgo, qu\u00e9 pas\u00f3 con lo que estaba sin resolver en la ronda anterior."
  },
  "q": "Dejar cada ronda de revisi\u00f3n de calidad cerrada con sus dos entregables y saber qu\u00e9 pas\u00f3 con los hallazgos de la ronda anterior.",
  "r": "Entregables de calidad del requerimiento: Informe_Revision_AL_{Cliente}_{AG}.docx y Matriz_Hallazgos_AL_{Cliente}_{AG}.xlsx, con control de cierre entre versiones. Criterio de la maqueta, por confirmar con la firma: una revisi\u00f3n vale mientras no cambien el documento ni el estado de un hallazgo.",
  "s": "El sistema emite la revisi\u00f3n con el sem\u00e1foro del momento y guarda el informe y la matriz en el expediente con su RI; no emite otra si nada cambi\u00f3; deja sin efecto la revisi\u00f3n cuando se cierra un hallazgo y, en la siguiente, compara con la anterior y dice qu\u00e9 pas\u00f3 con cada hallazgo."
 },
 "CA-04": {
  "p": {
   "2": "La socia no puede aprobar porque no hay informe de revisi\u00f3n: que no haya hallazgos registrados no prueba que alguien revis\u00f3.",
   "5": "Sale en verde porque no hay hallazgos sin resolver; el informe deja escrito que Calidad revis\u00f3 esta versi\u00f3n del documento, y qui\u00e9n lo hizo.",
   "8": "Ahora la emisi\u00f3n pasa porque se cumple la condici\u00f3n que faltaba: una revisi\u00f3n de calidad vigente, hecha por alguien distinto de quien document\u00f3 y de quien aprueba."
  },
  "q": "Que la emisi\u00f3n no se apruebe sin que Calidad haya cerrado su revisi\u00f3n, aunque no haya hallazgos.",
  "r": "Compuerta C-EMI de la nota 10 y RN-PT-93 (aprueba un socio distinto de quien document\u00f3). Criterio de la maqueta, por confirmar con la firma: C-EMI exige una revisi\u00f3n de calidad vigente.",
  "s": "El sistema bloquea la aprobaci\u00f3n de la socia mientras no exista un informe de revisi\u00f3n vigente, deja que solo Calidad lo emita y, emitido, habilita la aprobaci\u00f3n."
 },
 "CA-05": {
  "p": {
   "2": "El hallazgo lo abre el sistema porque la diferencia entre la declaraci\u00f3n y el informe es un hecho que el cotejo comprueba (RN-PT-87). Nace sin capa porque el sistema no sabe en qu\u00e9 parte de la revisi\u00f3n se habr\u00eda encontrado.",
   "5": "El informe no se emite porque la matriz de hallazgos lista cada uno por su c\u00f3digo, y este todav\u00eda no lo tiene.",
   "6": "Al elegir la capa el hallazgo recibe el c\u00f3digo C2-1: desde aqu\u00ed se cita igual que uno registrado a mano.",
   "7": "La revisi\u00f3n sale en rojo porque el hallazgo A sigue abierto: clasificarlo no lo corrige."
  },
  "q": "Que un hallazgo que abre el sistema quede clasificado por Calidad antes de entrar al informe de revisi\u00f3n.",
  "r": "RN-PT-87 (cotejo entre el informe local y la declaraci\u00f3n), RN-PT-92 y el c\u00f3digo C{capa}-{n} del requerimiento. Criterio de la maqueta, por confirmar con la firma: el hallazgo autom\u00e1tico nace sin capa, porque la capa es un juicio de Calidad.",
  "s": "El sistema abre solo el hallazgo A cuando el cotejo encuentra la diferencia, lo deja sin capa, impide emitir el informe de revisi\u00f3n mientras quede alguno sin clasificar y le da su c\u00f3digo cuando Calidad elige la capa."
 },
 "ES-01": {
  "p": {
   "1": "Est\u00e1 en Emisi\u00f3n aprobada porque la socia ya aprob\u00f3 y falta publicar: el estado se deduce de lo que pas\u00f3 en el encargo, nadie lo escoge de una lista.",
   "3": "La versi\u00f3n 1 se publica con su huella y no se puede cambiar (RN-PT-89).",
   "4": "El encargo pasa a Entregado porque el trabajo de la firma termin\u00f3. No dice Presentado: presentar es del cliente, y por eso cada obligaci\u00f3n queda Entregada al cliente.",
   "6": "El cliente ve que falta presentarla porque la presentaci\u00f3n ante la DIAN la hace \u00e9l con su firma electr\u00f3nica; despu\u00e9s carga el acuse."
  },
  "q": "Saber en qu\u00e9 estado quedan el encargo y cada obligaci\u00f3n cuando la firma entrega.",
  "r": "Estados del encargo del requerimiento (Borrador, Activo, En recolecci\u00f3n, En validaci\u00f3n, Arranque aprobado, En elaboraci\u00f3n, En revisi\u00f3n de calidad, Emisi\u00f3n aprobada, Entregado, Cerrado y Archivado) y estados de la obligaci\u00f3n (Pendiente, Documentada, Entregada al cliente, Presentada, Corregida). RN-PT-89: lo publicado es inmutable.",
  "s": "Al publicar, el sistema pasa el encargo de Emisi\u00f3n aprobada a Entregado y cada obligaci\u00f3n a Entregada al cliente; en el portal le muestra al cliente que falta presentarla."
 },
 "ES-02": {
  "p": {
   "2": "La ventana resume obligaciones, calidad y retenci\u00f3n porque cerrar es una decisi\u00f3n con consecuencias: desde ah\u00ed el encargo no se modifica.",
   "3": "Queda en solo consulta porque lo presentado ante la DIAN no se toca: un cambio posterior va por correcci\u00f3n o por requerimiento, con su propio rastro.",
   "5": "Agregar una operaci\u00f3n se rechaza porque cambiar\u00eda la matriz de un encargo cuya declaraci\u00f3n ya se present\u00f3.",
   "6": "El reloj salta 30 d\u00edas porque ese es el plazo de archivo que fija el par\u00e1metro.",
   "7": "Lo archiv\u00f3 el proceso diario, no una persona. Se conserva 10 a\u00f1os contados desde el cierre; el plazo es un par\u00e1metro que fija la firma."
  },
  "q": "Cerrar formalmente un encargo terminado y dejarlo conservado sin que nadie tenga que acordarse.",
  "r": "Decisi\u00f3n del usuario: el encargo lo cierra la socia del encargo cuando todas las obligaciones tienen su acuse; se archiva solo, y los plazos (30 d\u00edas para archivar, 10 a\u00f1os de conservaci\u00f3n) son par\u00e1metros. Estados Cerrado y Archivado del requerimiento.",
  "s": "El sistema le muestra a la socia las obligaciones cumplidas, el resultado de calidad y las fechas de archivo y conservaci\u00f3n; al confirmar deja el encargo en solo consulta, rechaza cualquier cambio y, llegada la fecha, el proceso diario lo archiva."
 },
 "ES-03": {
  "p": {
   "2": "El gerente no cierra porque el cierre es de la socia del encargo: es quien responde por el informe que se entreg\u00f3.",
   "5": "Sin los acuses no se cierra porque el acuse es la \u00fanica prueba de que el cliente present\u00f3: cerrar antes dejar\u00eda el encargo terminado con una obligaci\u00f3n en el aire.",
   "7": "Un hallazgo C tampoco deja cerrar porque est\u00e1 sin resolver: Calidad lo cierra con evidencia o la socia lo acepta con su motivaci\u00f3n, pero alguien tiene que decidirlo antes de archivar."
  },
  "q": "Que un encargo no se cierre antes de tiempo ni por quien no debe.",
  "r": "Decisi\u00f3n del usuario: cierra la socia del encargo y solo con el acuse de todas las obligaciones. Criterio de la maqueta, por confirmar con la firma: tampoco se cierra con un hallazgo sin resolver, sea cual sea su severidad.",
  "s": "El sistema rechaza el cierre del gerente por rol, el de la socia cuando falta alg\u00fan acuse del cliente y el de un encargo con un hallazgo abierto o parcial, y en cada rechazo dice qu\u00e9 falta."
 },
 "ES-04": {
  "p": {
   "1": "La grilla muestra el estado y no la columna del tablero porque un encargo puede tener varias tarjetas en columnas distintas, y su estado es uno solo.",
   "2": "La cadena va de Borrador a Archivado para que se vea qu\u00e9 falta. El estado no se edita: cambia cuando ocurre lo que lo define."
  },
  "q": "Ver en qu\u00e9 estado va cada encargo con las mismas palabras del requerimiento.",
  "r": "Estados del encargo del requerimiento (Borrador, Activo, En recolecci\u00f3n, En validaci\u00f3n, Arranque aprobado, En elaboraci\u00f3n, En revisi\u00f3n de calidad, Emisi\u00f3n aprobada, Entregado, Cerrado y Archivado) y estados de la obligaci\u00f3n (Pendiente, Documentada, Entregada al cliente, Presentada, Corregida). El tablero de tareas conserva sus columnas, que son las etapas de cada flujo.",
  "s": "El sistema deduce el estado de lo ocurrido en el encargo (activaci\u00f3n, formularios, compuertas, revisi\u00f3n, publicaci\u00f3n, acuses y cierre), lo muestra en la grilla y dibuja en la ficha la cadena completa con el estado actual."
 },
 "RL-01": {
  "p": {
   "1": "No tiene formularios pendientes porque a un lector no se le asignan secciones: los pendientes son de quienes diligencian.",
   "2": "El formulario abre en solo consulta porque su rol le permite ver lo que la empresa declar\u00f3, no cambiarlo.",
   "3": "La prueba fuerza el env\u00edo porque esconder el bot\u00f3n no protege: quien decide es el servidor, por el rol de quien pide."
  },
  "q": "Que Luis pueda consultar lo que su empresa entreg\u00f3 sin poder cambiarlo.",
  "r": "Rol C-LEC del requerimiento: consulta lo que su empresa entreg\u00f3 y descarga lo publicado; no diligencia, no env\u00eda, no invita ni carga acuses. RN-PT-97: toda descarga o intento queda auditado.",
  "s": "El portal le anuncia su acceso de solo lectura, abre los formularios sin campos editables ni bot\u00f3n de env\u00edo y rechaza el env\u00edo aunque la petici\u00f3n llegue directa, dej\u00e1ndolo en la bit\u00e1cora."
 },
 "RL-02": {
  "p": {
   "2": "Ve los entregables porque descargar lo publicado es justo para lo que existe su rol: un revisor fiscal o un auditor interno, por ejemplo.",
   "3": "El enlace vence a los 15 minutos (RN-PT-97) para que no sirva si alguien lo reenv\u00eda.",
   "4": "La descarga queda con su nombre porque la firma debe poder decir qui\u00e9n recibi\u00f3 el informe, tambi\u00e9n si fue un lector."
  },
  "q": "Que el lector descargue lo que la firma public\u00f3 y quede constancia.",
  "r": "Rol C-LEC del requerimiento: consulta lo que su empresa entreg\u00f3 y descarga lo publicado; no diligencia, no env\u00eda, no invita ni carga acuses. RN-PT-97: toda descarga o intento queda auditado. RN-PT-89: lo publicado es inmutable.",
  "s": "El sistema le genera un enlace de 15 minutos, entrega el archivo y escribe en la bit\u00e1cora qui\u00e9n descarg\u00f3, qu\u00e9 archivo y desde d\u00f3nde."
 },
 "RL-03": {
  "p": {
   "1": "No tiene Mi equipo porque dar acceso a otras personas es una decisi\u00f3n del administrador de la empresa.",
   "2": "La invitaci\u00f3n forzada se rechaza por rol: el men\u00fa escondido es comodidad, el control est\u00e1 en el servidor.",
   "4": "Ve los acuses porque son parte de lo que puede consultar; no los carga porque cargar un acuse es afirmar que la empresa present\u00f3.",
   "5": "El mensaje le dice qui\u00e9n s\u00ed puede (el administrador o un colaborador de su empresa) para que sepa a qui\u00e9n acudir.",
   "7": "Tampoco carga archivos para la firma porque cada archivo entra al expediente como entrega de la empresa, y un lector no entrega."
  },
  "q": "Comprobar que el lector no hace lo que es del administrador de su empresa.",
  "r": "Rol C-LEC del requerimiento: consulta lo que su empresa entreg\u00f3 y descarga lo publicado; no diligencia, no env\u00eda, no invita ni carga acuses. RN-PT-97: toda descarga o intento queda auditado.",
  "s": "El portal no le muestra Mi equipo, el bot\u00f3n de cargar acuses ni la secci\u00f3n de archivos para la firma, y el servidor rechaza las tres peticiones forzadas dici\u00e9ndole qui\u00e9n s\u00ed puede."
 },
 "RL-04": {
  "p": {
   "1": "Ve la fecha de vencimiento porque RN-PT-98 no admite un invitado externo sin ella.",
   "2": "El F1 est\u00e1 con candado porque a ella solo le asignaron el F6: lo dem\u00e1s lo llena la empresa.",
   "6": "Declara la veracidad porque lo que entrega va al informe igual que lo del cliente; queda con su nombre y su fecha."
  },
  "q": "Que alguien de fuera de la empresa (aqu\u00ed, de la casa matriz) entregue la parte que solo ella conoce.",
  "r": "Rol C-INV del requerimiento: invitado externo, por encargo y por secci\u00f3n, con vencimiento obligatorio (RN-PT-98). RN-PT-97: todo acceso o intento queda auditado. Criterio confirmado por el usuario: el invitado externo no ve los entregables que publica la firma.",
  "s": "El portal le muestra un solo encargo y la secci\u00f3n que le asignaron, deja con candado los dem\u00e1s formularios, no le ofrece el men\u00fa ni el paso de Entregables y le recibe el F6 con la misma declaraci\u00f3n de veracidad que a cualquier usuario del cliente."
 },
 "RL-05": {
  "p": {
   "1": "Ve uno de los cuatro encargos de la empresa porque su acceso es por encargo, no por empresa.",
   "3": "Se prueba con una direcci\u00f3n pegada porque as\u00ed llegar\u00eda un enlace reenviado por alguien de la empresa.",
   "4": "El 403 aparece aunque el archivo sea de la misma empresa: la invitada solo abre lo que ella misma carg\u00f3 en sus secciones."
  },
  "q": "Comprobar que la invitada no alcanza lo que no le asignaron, ni dentro de la misma empresa.",
  "r": "Rol C-INV del requerimiento: invitado externo, por encargo y por secci\u00f3n, con vencimiento obligatorio (RN-PT-98). RN-PT-97: todo acceso o intento queda auditado. Aislamiento del requerimiento de seguridad: el servidor verifica cada archivo contra quien lo pide.",
  "s": "El servidor compara el archivo pedido con el encargo y las secciones de la invitada, responde 403 y deja el intento en la bit\u00e1cora del encargo due\u00f1o del archivo."
 },
 "RL-06": {
  "p": {
   "3": "El portal deja de abrir sin que nadie lo bloquee porque el vencimiento se revisa en cada ingreso.",
   "5": "Lo renueva el administrador de la empresa porque fue quien la invit\u00f3: la firma no decide qui\u00e9n de fuera ve los datos del cliente.",
   "6": "Sin fecha no se renueva porque RN-PT-98 exige vencimiento en todo acceso de un externo.",
   "9": "Vuelve a entrar con lo mismo que ten\u00eda: el encargo y la secci\u00f3n no cambian, solo la fecha."
  },
  "q": "Que el acceso de un externo se acabe solo y que renovarlo sea una decisi\u00f3n de la empresa.",
  "r": "Rol C-INV del requerimiento: invitado externo, por encargo y por secci\u00f3n, con vencimiento obligatorio (RN-PT-98). RN-PT-97: todo acceso o intento queda auditado.",
  "s": "El sistema compara la fecha del acceso con la del d\u00eda, cierra el portal de la invitada al pasarla, lo muestra vencido al administrador de la empresa y solo lo renueva con una fecha nueva."
 },
 "RL-07": {
  "p": {
   "2": "Ve rol, alcance y estado de cada acceso porque eso es lo que administra.",
   "3": "De los encargos ve solo lo necesario para saber a qu\u00e9 se refiere un usuario cuando pide ayuda: ni cifras ni vinculados ni documentos.",
   "6": "El 403 le aplica aunque sea administrador porque administrar accesos no da derecho a leer: son permisos distintos."
  },
  "q": "Que quien administra los accesos haga su trabajo sin ver los datos de ning\u00fan cliente.",
  "r": "Rol T-ADM del requerimiento: administra usuarios, roles y accesos de la plataforma y no lee el contenido de los encargos. RN-PT-97: todo intento queda auditado.",
  "s": "El sistema le da una sola pantalla con personas, rol, alcance y estado de cada acceso; de los encargos le muestra c\u00f3digo, cliente, estado y responsables, y le niega cualquier archivo con un 403 que queda en la bit\u00e1cora."
 },
 "RL-08": {
  "p": {
   "2": "Sin motivo no se bloquea porque dejar a alguien sin acceso en plena temporada tiene que poder explicarse despu\u00e9s.",
   "5": "Paula no entra aunque su contrase\u00f1a sea v\u00e1lida: el bloqueo se revisa en cada ingreso.",
   "7": "La reactivaci\u00f3n devuelve el acceso tal como estaba: mismo encargo y mismas secciones."
  },
  "q": "Cortar de inmediato un acceso comprometido y devolverlo cuando el problema se resuelve.",
  "r": "Rol T-ADM del requerimiento: administra usuarios, roles y accesos de la plataforma y no lee el contenido de los encargos. RN-PT-97: todo intento queda auditado. Criterio de la maqueta, por confirmar con la firma: el bloqueo exige motivo y se anota en los encargos de la empresa.",
  "s": "El sistema no bloquea sin motivo, cierra el portal del usuario bloqueado con un mensaje que le dice a qui\u00e9n acudir, y deja el bloqueo y la reactivaci\u00f3n en la bit\u00e1cora de cada encargo de la empresa."
 },
 "RL-09": {
  "p": {
   "2": "La apertura forzada se rechaza y queda en la bit\u00e1cora del encargo porque un intento de leer contenido por parte de quien administra accesos es justo lo que una auditor\u00eda quiere ver.",
   "4": "La Cartera lo devuelve a su pantalla porque ninguna vista con datos de encargos est\u00e1 en su rol."
  },
  "q": "Comprobar que el l\u00edmite del administrador de plataforma no depende de que el men\u00fa esconda las opciones.",
  "r": "Rol T-ADM del requerimiento: administra usuarios, roles y accesos de la plataforma y no lee el contenido de los encargos. RN-PT-97: todo intento queda auditado.",
  "s": "El servidor rechaza por rol la apertura de un encargo y lo anota en la bit\u00e1cora de ese encargo; la petici\u00f3n de otra pantalla lo devuelve a Usuarios y accesos."
 },
 "RL-10": {
  "p": {
   "2": "Aparece como Invitado porque la invitaci\u00f3n sali\u00f3 y todav\u00eda no la usa.",
   "4": "Vence sola a las 72 horas: una invitaci\u00f3n vieja en un correo es una puerta abierta.",
   "5": "Soporte puede reenviarla porque no cambia a qui\u00e9n se le da acceso ni a qu\u00e9: solo renueva el plazo de una invitaci\u00f3n que la firma ya hab\u00eda decidido."
  },
  "q": "Destrabar a un usuario que dej\u00f3 vencer su invitaci\u00f3n, sin tocar nada m\u00e1s.",
  "r": "Rol T-SOP del requerimiento: ayuda a los usuarios a entrar; no decide accesos ni lee contenido. Invitaci\u00f3n v\u00e1lida por 72 horas (requerimiento del portal).",
  "s": "El sistema muestra a soporte el estado de cada acceso, marca la invitaci\u00f3n como vencida al pasar las 72 horas y, al reenviarla, la deja v\u00e1lida otras 72 horas con el nombre de quien la reenvi\u00f3 en la bit\u00e1cora."
 },
 "RL-11": {
  "p": {
   "1": "No hay botones de bloqueo porque bloquear es decidir sobre el acceso de un usuario, y soporte no decide accesos.",
   "2": "La petici\u00f3n forzada se rechaza por rol y el acceso de Paula sigue activo."
  },
  "q": "Dejar claro hasta d\u00f3nde llega soporte.",
  "r": "Rol T-SOP del requerimiento: ayuda a los usuarios a entrar; no decide accesos ni lee contenido. Invitaci\u00f3n v\u00e1lida por 72 horas (requerimiento del portal). Bloquear y reactivar es del administrador de plataforma (T-ADM).",
  "s": "El sistema no le muestra a soporte los botones de bloqueo y rechaza por rol la petici\u00f3n directa; el acceso queda como estaba."
 },
 "RL-12": {
  "p": {
   "1": "Ve c\u00f3digo, cliente, estado y responsables porque con eso ubica el caso del usuario que llama.",
   "4": "El 403 aplica igual que a un extra\u00f1o: ser de la firma no da acceso al expediente.",
   "7": "El intento queda registrado en el encargo, que es donde lo buscar\u00eda quien revise qui\u00e9n quiso ver esos datos."
  },
  "q": "Comprobar que para ayudar a entrar no hace falta ver los datos.",
  "r": "Rol T-SOP del requerimiento: ayuda a los usuarios a entrar; no decide accesos ni lee contenido. Invitaci\u00f3n v\u00e1lida por 72 horas (requerimiento del portal). RN-PT-97: todo intento queda auditado.",
  "s": "El servidor le niega a soporte el archivo por enlace directo y la apertura del encargo, y deja los dos intentos en la bit\u00e1cora de ese encargo."
 },
 "PR-01": {
  "p": {
   "1": "El bloque aparece solo porque el principal ($ 4.400 millones) hace que el tipo de operaci\u00f3n supere el tope: un pr\u00e9stamo que se documenta necesita su propio an\u00e1lisis.",
   "2": "Principal y tasa salen de la matriz y plazo y garant\u00eda del F4 para que nadie los vuelva a digitar: si no coinciden con lo que declar\u00f3 el cliente, la fila se marca.",
   "5": "Sin tasas comparables no hay rango, y sin rango no hay nada que confirmar: el sistema no deja dar por bueno un an\u00e1lisis vac\u00edo.",
   "6": "Las tasas vienen de una fuente externa, por eso corren bajo la autorizaci\u00f3n C-EXT del encargo y cada una guarda su fuente y su fecha; el resultado de la consulta queda en el expediente.",
   "8": "Confirma una persona porque el sistema calcula pero no decide. Desde aqu\u00ed la emisi\u00f3n ya no se bloquea por el pr\u00e9stamo."
  },
  "q": "Analizar la tasa del pr\u00e9stamo aparte del resto de operaciones, con los factores que pide la norma y un rango de tasas comparables.",
  "r": "Estatuto Tributario, art. 260-4, num. 1, lit. a (factores de comparabilidad del financiamiento: principal, plazo, calificaci\u00f3n de riesgo, garant\u00eda, solvencia del deudor y tasa); RN-PT-12 (el pr\u00e9stamo se mide por el principal) y RN-PT-65 (comparables con fuente y fecha). Propuesta de la maqueta, por validar con la firma: la fuente de las tasas comparables y la forma del sustento.",
  "s": "El sistema abre un bloque de an\u00e1lisis para el pr\u00e9stamo cuyo tipo supera el tope de documentaci\u00f3n, trae de la matriz y del F4 los factores que conoce, pide a una persona los que faltan, calcula el rango intercuartil de las tasas comparables aceptadas y dice si la tasa pactada est\u00e1 dentro. La confirmaci\u00f3n la hace una persona y enciende el chequeo del pr\u00e9stamo."
 },
 "PR-02": {
  "p": {
   "1": "El aviso es rojo porque una tasa fuera del rango es un riesgo que alguien tiene que mirar; el sistema lo dice, pero no saca la conclusi\u00f3n.",
   "2": "No se confirma sin sustento porque confirmar una tasa fuera del rango sin explicarla ser\u00eda esconder el riesgo.",
   "4": "No hay ajuste calculado porque as\u00ed se decidi\u00f3: la consecuencia de una tasa fuera del rango la valora el asesor, no una f\u00f3rmula de la maqueta.",
   "6": "El sustento est\u00e1 a la vista de la socia porque ella aprueba la emisi\u00f3n: debe hacerlo sabiendo que la tasa qued\u00f3 fuera del rango y por qu\u00e9 se acepta."
  },
  "q": "Saber qu\u00e9 hacer cuando la tasa del pr\u00e9stamo queda fuera del rango de tasas comparables.",
  "r": "Estatuto Tributario, art. 260-4, num. 1, lit. a (factores de comparabilidad del financiamiento: principal, plazo, calificaci\u00f3n de riesgo, garant\u00eda, solvencia del deudor y tasa). Decisi\u00f3n del usuario: con la tasa fuera del rango el sistema solo avisa y no calcula ajuste. Propuesta de la maqueta, por validar con la firma: la fuente de las tasas comparables y la forma del sustento.",
  "s": "El sistema avisa en rojo que la tasa est\u00e1 fuera del rango, no propone ni calcula ning\u00fan ajuste, no deja confirmar el an\u00e1lisis sin un sustento escrito y muestra ese sustento, con el nombre de quien lo escribi\u00f3, en el panel de la emisi\u00f3n."
 },
 "PR-03": {
  "p": {
   "2": "La tasa se corrige en la matriz porque es la \u00fanica fuente de las cifras de las operaciones; el an\u00e1lisis del pr\u00e9stamo la toma de ah\u00ed.",
   "3": "Queda Desactualizado porque la confirmaci\u00f3n de Diego val\u00eda para la tasa 6,8 %: con otra tasa hay que mirar otra vez.",
   "4": "Los tres cap\u00edtulos quedan Desactualizados porque citan la tasa y el rango del pr\u00e9stamo: no pueden seguir diciendo 6,8 %.",
   "7": "Se confirma de nuevo, ahora con sustento, porque 7,4 % queda por encima del rango.",
   "10": "El 3.10 se redacta otra vez desde los datos vigentes: por eso trae la tasa nueva, que est\u00e1 fuera del rango, y el sustento."
  },
  "q": "Corregir la tasa del pr\u00e9stamo sin que queden en el informe cifras del an\u00e1lisis anterior.",
  "r": "RN-PT-81 (lo que depende de un dato que cambi\u00f3 queda Desactualizado) y Estatuto Tributario, art. 260-4, num. 1, lit. a (factores de comparabilidad del financiamiento: principal, plazo, calificaci\u00f3n de riesgo, garant\u00eda, solvencia del deudor y tasa). Decisi\u00f3n del usuario: con la tasa fuera del rango el sistema solo avisa y no calcula ajuste.",
  "s": "El sistema marca Desactualizado el an\u00e1lisis confirmado del pr\u00e9stamo y los cap\u00edtulos 3.2, 3.10 y 4, que lo citan; vuelve a exigir el sustento porque la tasa nueva queda fuera del rango, y al redactar de nuevo el 3.10 escribe la tasa nueva y su sustento."
 },
 "PR-04": {
  "p": {
   "2": "Rechazar pide motivo porque quien revise el estudio debe poder ver por qu\u00e9 se excluy\u00f3 una tasa.",
   "3": "El rango cambia de [5,70 ; 7,00] a [5,95 ; 7,10] porque ya no cuenta la tasa de 4,9 %; lo confirmado antes ya no describe este rango.",
   "5": "Hay que confirmar de nuevo aunque la tasa siga dentro: la confirmaci\u00f3n es sobre un rango concreto."
  },
  "q": "Quitar del rango una tasa comparable que no lo es, dejando escrito por qu\u00e9.",
  "r": "RN-PT-65 (los comparables rechazados conservan su motivo) y RN-PT-81 (lo que cambia invalida lo confirmado).",
  "s": "El sistema pide el motivo del rechazo, lo guarda en el historial de esa tasa, recalcula el rango con las tasas que quedan aceptadas y deja el an\u00e1lisis Desactualizado hasta que una persona lo confirme de nuevo."
 },
 "PR-05": {
  "p": {
   "2": "La consulta se bloquea porque las tasas salen de una fuente externa y nadie la ha autorizado para este encargo.",
   "5": "Calidad no llena los factores porque quien revisa el an\u00e1lisis no puede ser quien lo hace.",
   "6": "Tampoco confirma: la confirmaci\u00f3n es de quien elabora el estudio. El chequeo del pr\u00e9stamo sigue en rojo."
  },
  "q": "Comprobar que las tasas no se consultan sin autorizaci\u00f3n y que el an\u00e1lisis del pr\u00e9stamo lo hace quien debe.",
  "r": "Compuerta C-EXT (consultas externas: las autoriza el socio o el gerente) y tabla de roles: el an\u00e1lisis es del documentador o del gerente; Calidad revisa, no elabora.",
  "s": "El sistema no consulta la fuente externa de tasas sin la autorizaci\u00f3n C-EXT y deja el intento en la bit\u00e1cora; a Calidad le bloquea a la vista los campos y la confirmaci\u00f3n del an\u00e1lisis, y tambi\u00e9n lo registra."
 },
 "PR-06": {
  "p": {
   "1": "No hay an\u00e1lisis porque $ 1.800 millones no superan el tope por tipo: el pr\u00e9stamo se declara, pero no se documenta.",
   "3": "El principal se corrige en la matriz porque de ah\u00ed sale la medida del tope.",
   "4": "Ahora s\u00ed hay bloque: con $ 4.400 millones el tipo supera el tope y el pr\u00e9stamo se documenta.",
   "5": "El chequeo nace en rojo porque el an\u00e1lisis est\u00e1 vac\u00edo; as\u00ed la emisi\u00f3n no se aprueba sin \u00e9l."
  },
  "q": "Saber cu\u00e1ndo un pr\u00e9stamo necesita an\u00e1lisis de tasa y cu\u00e1ndo no.",
  "r": "RN-PT-12 (los pr\u00e9stamos se miden por el principal) y tope de documentaci\u00f3n por tipo de operaci\u00f3n (DUR 1.2.2.1.2).",
  "s": "El sistema no abre an\u00e1lisis para un pr\u00e9stamo cuyo tipo no supera el tope y lo dice con la cifra en UVT; cuando el principal corregido supera el tope, abre el bloque de an\u00e1lisis y agrega el chequeo del pr\u00e9stamo, en rojo hasta que se analice."
 },
 "IN-01": {
  "p": {
   "2": "La fecha viene propuesta porque sin ella no hay contra qu\u00e9 medir un pendiente vencido. El sistema dice c\u00f3mo la calcul\u00f3: aqu\u00ed es el \u00faltimo d\u00eda h\u00e1bil que deja los d\u00edas estimados de elaboraci\u00f3n antes del vencimiento legal, porque los 30 d\u00edas h\u00e1biles del par\u00e1metro se pasaban.",
   "3": "El aviso lleva la fecha y nada m\u00e1s del encargo porque RN-PT-96 proh\u00edbe cifras, vinculados y adjuntos en los correos.",
   "4": "La fecha queda en el panel y en la bit\u00e1cora porque desde ese d\u00eda el sem\u00e1foro cuenta como vencido cada formulario que siga en manos del cliente."
  },
  "q": "Que el cliente sepa desde el primer aviso hasta cu\u00e1ndo debe entregar su informaci\u00f3n, y que la firma tenga una fecha contra la cual medir el atraso.",
  "r": "Nota 13, secci\u00f3n 9 (sem\u00e1foro del encargo) y RF-RPT-05 (umbrales configurables). El requerimiento pide contar los pendientes vencidos del cliente, pero no dice de d\u00f3nde sale la fecha de cada uno. Decisi\u00f3n del usuario: una sola fecha l\u00edmite de insumos por encargo, que el sistema propone al activar. Propuesta de la maqueta, por validar con la firma: 30 d\u00edas h\u00e1biles desde que se piden los formularios, sin pasar del \u00faltimo d\u00eda h\u00e1bil que deja los d\u00edas estimados de elaboraci\u00f3n antes del vencimiento legal. RN-PT-96: el aviso no lleva cifras.",
  "s": "Al activar, el sistema propone la fecha, dice c\u00f3mo la calcul\u00f3, la escribe en el aviso al cliente y la deja en el panel del encargo y en la bit\u00e1cora."
 },
 "IN-02": {
  "p": {
   "4": "No activa porque una fecha de insumos igual o posterior al vencimiento legal no deja tiempo para elaborar ni presentar.",
   "5": "El aviso cambia al escribir porque el cliente debe recibir exactamente la fecha con la que queda el encargo."
  },
  "q": "Impedir que se le prometa al cliente un plazo que ya no deja presentar a tiempo.",
  "r": "Validaci\u00f3n de la maqueta sobre la fecha l\u00edmite de insumos (decisi\u00f3n del usuario: una fecha por encargo): no puede quedar vac\u00eda, ser anterior a hoy ni llegar al vencimiento legal de la obligaci\u00f3n.",
  "s": "El sistema rechaza la fecha, deja el encargo en Borrador y dice por qu\u00e9; con una fecha v\u00e1lida activa, y el aviso al cliente lleva la fecha escrita."
 },
 "IN-03": {
  "p": {
   "2": "El aviso sale una sola vez, el d\u00eda siguiente a la fecha l\u00edmite, porque es el momento en que el pendiente pasa de \u00abpor entregar\u00bb a \u00abvencido\u00bb.",
   "4": "La lista va por cliente porque el atraso no es de la firma: muestra qui\u00e9n debe, cu\u00e1ntos formularios y cu\u00e1ntos d\u00edas lleva.",
   "5": "El motivo acompa\u00f1a al color porque un amarillo sin causa no dice qu\u00e9 hacer: aqu\u00ed la causa es el cliente, no el trabajo de la firma."
  },
  "q": "Que la socia vea a tiempo qu\u00e9 clientes no han entregado, antes de que el atraso se coma el plazo de la firma.",
  "r": "Nota 13, secci\u00f3n 9 (sem\u00e1foro del encargo) y RF-RPT-05 (umbrales configurables). Amarillo si alg\u00fan pendiente del cliente est\u00e1 vencido. Decisi\u00f3n del usuario: un pendiente est\u00e1 vencido cuando pas\u00f3 la fecha l\u00edmite de insumos del encargo y el formulario sigue en manos del cliente. Decisi\u00f3n de la maqueta, por validar: el atraso se cuenta en d\u00edas calendario.",
  "s": "El proceso diario registra, el d\u00eda siguiente a la fecha, que el cliente no entreg\u00f3 y avisa (correo simulado, sin cifras); la cartera lista los formularios vencidos por cliente y el sem\u00e1foro pasa a amarillo con el motivo escrito."
 },
 "IN-04": {
  "p": {
   "2": "Con siete d\u00edas de atraso ya se pas\u00f3 el umbral de cinco: el encargo deja de estar en vigilancia y pasa a riesgo.",
   "5": "El motivo dice que es por el cliente porque lo que sigue no es trabajar m\u00e1s, sino pedirle la informaci\u00f3n o mover la fecha con motivo."
  },
  "q": "Distinguir un atraso que se puede esperar de uno que ya pone en riesgo el encargo.",
  "r": "Nota 13, secci\u00f3n 9 (sem\u00e1foro del encargo) y RF-RPT-05 (umbrales configurables). Rojo si un pendiente obligatorio del cliente lleva m\u00e1s de 5 d\u00edas de atraso; el umbral es un par\u00e1metro del a\u00f1o. Todos los formularios que aplican son obligatorios (RN-PT-40).",
  "s": "Pasados m\u00e1s de cinco d\u00edas de atraso el sistema cambia el sem\u00e1foro de amarillo a rojo, dice que la causa es el cliente y suma el encargo a los rojos de la cartera."
 },
 "IN-05": {
  "p": {
   "1": "El cliente ve su fecha y sus formularios vencidos; lo interno de la firma (hallazgos, compuertas) sigue oculto (RN-PT-95).",
   "5": "El F2 deja de estar vencido porque ya no est\u00e1 en manos del cliente: desde el env\u00edo el tiempo corre para la firma, que debe revisarlo."
  },
  "q": "Que el cliente sepa qu\u00e9 tiene vencido sin que la firma tenga que llamarlo, y que entregar le quite el pendiente de inmediato.",
  "r": "Nota 13, secci\u00f3n 9 (sem\u00e1foro del encargo) y RF-RPT-05 (umbrales configurables). Pendiente del cliente es el formulario que aplica y sigue en sus manos: Pendiente, En diligenciamiento o Devuelto. RN-PT-95: el cliente no ve borradores, hallazgos ni compuertas. Declaraci\u00f3n de veracidad al enviar.",
  "s": "El portal muestra la fecha l\u00edmite y marca cada formulario vencido con sus d\u00edas; al enviar uno, pasa a manos de la firma y deja de contar como pendiente del cliente."
 },
 "IN-06": {
  "p": {
   "4": "Sin motivo no cambia porque mover la fecha cambia el sem\u00e1foro: quien mire despu\u00e9s debe saber por qu\u00e9 el encargo dej\u00f3 de estar vencido.",
   "6": "El historial conserva la fecha anterior y qui\u00e9n la cambi\u00f3: as\u00ed se sabe si un encargo est\u00e1 en verde porque el cliente cumpli\u00f3 o porque se le dio m\u00e1s plazo.",
   "7": "El cliente ve la fecha nueva y el motivo porque es su compromiso: no debe enterarse por una llamada."
  },
  "q": "Dar m\u00e1s plazo al cliente cuando hay una raz\u00f3n, sin que la fecha se mueva en silencio.",
  "r": "Decisi\u00f3n del usuario: la fecha l\u00edmite de insumos la propone el sistema y el gerente la puede cambiar con motivo. Trazabilidad de la bit\u00e1cora del encargo: qui\u00e9n, cu\u00e1ndo y qu\u00e9.",
  "s": "El sistema no guarda el cambio sin motivo; con motivo deja la fecha nueva, la anterior en el historial y el registro en la bit\u00e1cora, y el cliente ve la fecha nueva con el porqu\u00e9."
 },
 "IN-07": {
  "p": {
   "2": "El intento queda registrado porque mover esa fecha puede apagar un rojo: un control que cualquiera puede saltarse no es un control."
  },
  "q": "Que la fecha contra la que se mide al cliente no la mueva quien no responde por el encargo.",
  "r": "Tabla de roles de la maqueta: cambiar la fecha l\u00edmite de insumos es de quien puede activar el encargo (gerente o socia).",
  "s": "El sistema no abre la ventana, avisa que la acci\u00f3n no corresponde al rol y deja el intento en la bit\u00e1cora; la fecha no cambia."
 },
 "IN-08": {
  "p": {
   "4": "El F1 no nace vencido porque el cliente lo entreg\u00f3 a tiempo: el atraso desde entonces fue de la firma, y la correcci\u00f3n tiene su propio plazo.",
   "5": "El conteo de vencidos no cambia porque solo incluye lo que el cliente dej\u00f3 pasar."
  },
  "q": "No cargarle al cliente el tiempo que la firma tard\u00f3 en revisar.",
  "r": "Nota 13, secci\u00f3n 9 (sem\u00e1foro del encargo) y RF-RPT-05 (umbrales configurables). Decisi\u00f3n de la maqueta, por validar con la firma: un formulario que la firma devuelve o reactiva tiene 5 d\u00edas h\u00e1biles propios para corregirse (par\u00e1metro del a\u00f1o), aunque la fecha general ya haya pasado.",
  "s": "Al devolver, el sistema le da al F1 su propio plazo y no lo cuenta entre los vencidos; los formularios que el cliente nunca entreg\u00f3 siguen vencidos."
 },
 "IN-09": {
  "p": {
   "2": "Cada valor muestra su fuente porque no viene de la norma: es un umbral que fija la firma, y as\u00ed se declara.",
   "3": "El cambio queda en borrador porque un par\u00e1metro del a\u00f1o solo rige cuando la socia lo aprueba; el AG 2025, ya aprobado, sigue con 30 d\u00edas."
  },
  "q": "Que los plazos y umbrales del sem\u00e1foro los fije la firma por a\u00f1o y no queden escritos en el programa.",
  "r": "RF-RPT-05: los umbrales del sem\u00e1foro son configurables. Los cuatro valores (plazo de insumos, plazo de correcci\u00f3n, d\u00edas de atraso para rojo y holgura para amarillo) son de ejemplo, por validar con la firma. Los par\u00e1metros del a\u00f1o los edita metodolog\u00eda y los aprueba la socia.",
  "s": "El sistema muestra los cuatro valores con su fuente, guarda el cambio en el a\u00f1o que est\u00e1 en Borrador y no toca el a\u00f1o ya aprobado."
 },
 "R04": {
  "p": {
   "1": "El avance marca 98 % porque hay 39 de 40 riesgos respondidos: un riesgo sin respuesta no es lo mismo que un riesgo que no aplica.",
   "2": "El env\u00edo se bloquea porque la firma necesita saber de cada riesgo si aplica o no; el mensaje dice cu\u00e1ntos faltan para que el cliente no tenga que buscarlos.",
   "3": "Responder \"No\" completa el formulario porque decir que un riesgo no aplica tambi\u00e9n es informaci\u00f3n: lo que no se admite es dejarlo en blanco."
  },
  "q": "Comprobar que el F2 solo se da por completo cuando el cliente respondi\u00f3 los 40 riesgos, y que responder \"No\" en todos es una respuesta v\u00e1lida.",
  "r": "Regla del producto, por validar con la firma: el F2 llega al 100 % con los 40 riesgos respondidos, sea \"S\u00ed\" con probabilidad e impacto o \"No\"; con riesgos sin responder no se env\u00eda. RN-PT-40: la compuerta C-ARR exige el formulario completo.",
  "s": "El sistema cuenta los riesgos respondidos sobre 40, muestra el avance proporcional, bloquea el env\u00edo diciendo cu\u00e1ntos faltan y acepta el formulario cuando los 40 tienen respuesta."
 },
 "C11": {
  "p": {
   "1": "La observaci\u00f3n aparece arriba porque es lo primero que el cliente debe leer para saber qu\u00e9 corregir.",
   "4": "El aviso ya no aparece porque el formulario est\u00e1 otra vez en manos de la firma: mostrar \"Devuelto\" en algo ya reenviado confundir\u00eda sobre a qui\u00e9n le toca."
  },
  "q": "Ver que la observaci\u00f3n de una devoluci\u00f3n acompa\u00f1a al cliente mientras corrige y deja de mostrarse cuando ya reenvi\u00f3.",
  "r": "Regla de pantalla del portal: el aviso \"Devuelto por la firma\" describe el estado actual del formulario. Una vez reenviado, la devoluci\u00f3n queda en la bit\u00e1cora del encargo.",
  "s": "El sistema muestra la observaci\u00f3n mientras el formulario est\u00e1 Devuelto o en correcci\u00f3n, la retira al pasar a Enviado y conserva el registro de la devoluci\u00f3n en la bit\u00e1cora."
 },
 "C12": {
  "p": {
   "1": "La lista muestra el avance del F3 porque saber cu\u00e1nto lleva el cliente le sirve a la firma para hacer seguimiento sin leer lo que todav\u00eda es un borrador.",
   "2": "La firma no ve los campos porque un borrador no es una respuesta: el cliente a\u00fan puede cambiarlo y no ha declarado que sea veraz."
  },
  "q": "Comprobar que la firma no puede leer un formulario que el cliente todav\u00eda no ha enviado.",
  "r": "Promesa del portal al cliente: \"La firma solo ve lo que usted env\u00eda\". La firma ve el avance y el \u00faltimo cambio; el contenido, solo cuando el cliente lo env\u00eda con su declaraci\u00f3n de veracidad.",
  "s": "El sistema muestra a la firma el porcentaje de avance y el \u00faltimo guardado del formulario, y no entrega sus campos mientras no haya un env\u00edo."
 },
 "C13": {
  "p": {
   "2": "El cambio se guarda solo y el formulario pasa a En diligenciamiento porque el cliente ya empez\u00f3 a corregir, pero todav\u00eda no ha reenviado.",
   "5": "La firma ve el valor anterior porque es el que el cliente envi\u00f3 y declar\u00f3 veraz; el nuevo todav\u00eda es un borrador."
  },
  "q": "Ver qu\u00e9 le muestra el sistema a la firma cuando el cliente est\u00e1 corrigiendo un formulario devuelto.",
  "r": "La firma solo ve lo que el cliente envi\u00f3. Un formulario devuelto conserva su \u00faltima versi\u00f3n enviada; los cambios en curso llegan con el reenv\u00edo, que adem\u00e1s marca qu\u00e9 cambi\u00f3.",
  "s": "El sistema guarda la \u00faltima versi\u00f3n enviada, se la muestra a la firma con el aviso de que el cliente est\u00e1 corrigiendo y solo la reemplaza cuando el cliente reenv\u00eda."
 },
 "IN-10": {
  "p": {
   "1": "El calendario abre en septiembre porque es el mes de los vencimientos legales del a\u00f1o gravable 2025.",
   "3": "EMPRESA DEMO aparece el 28 de julio porque esa es la fecha l\u00edmite que se le fij\u00f3 al activar el encargo, con tiempo para que la firma elabore antes del vencimiento."
  },
  "q": "Ver en un solo calendario los vencimientos legales y el d\u00eda en que cada cliente debe entregar su informaci\u00f3n.",
  "r": "Cada encargo tiene una fecha l\u00edmite de insumos (RF-RPT-05). El calendario de la firma la muestra como aviso \"Insumos\"; el calendario del cliente no cambia.",
  "s": "El sistema pinta, adem\u00e1s de vencimientos y disparos, un aviso \"Insumos\" con el nombre del cliente el d\u00eda de su fecha l\u00edmite, para los encargos activos sin presentar."
 },
 "PA-01": {
  "p": {
   "2": "La opci\u00f3n queda en el borrador con el nombre de Laura porque los par\u00e1metros los propone metodolog\u00eda y los aprueba la socia: quien edita no aprueba.",
   "4": "La pantalla explica el efecto cruzado porque las dos reglas se combinan: si los tipos 61 a 63 obligan a declarar, una empresa peque\u00f1a pasa a declarar y sus dem\u00e1s operaciones se miden contra los topes.",
   "5": "El AG 2025 no se edita porque ya fue aprobado y con \u00e9l se calcularon obligaciones."
  },
  "q": "Dejar escogida, por a\u00f1o, la lectura de dos puntos de la norma que la firma todav\u00eda no confirma.",
  "r": "Las cifras y criterios legales son par\u00e1metros del a\u00f1o con su fuente (RN-PT-01). Dos lecturas quedan como opci\u00f3n: los topes de quien declara solo por jurisdicciones no cooperantes (ET 260-7; DUR 1.2.2.1.2) y si los tipos 61 a 63 con esas jurisdicciones obligan a declarar. Por validar con la firma.",
  "s": "El sistema ofrece cada regla como opci\u00f3n del a\u00f1o, explica el efecto de una sobre la otra, registra qui\u00e9n la cambi\u00f3 y la deja en borrador hasta que la socia apruebe; un a\u00f1o aprobado no se edita."
 },
 "PA-02": {
  "p": {
   "1": "La ficha avisa y no recalcula porque cambiar las obligaciones de un encargo en curso sin que nadie lo decida podr\u00eda mover su alcance sin que el equipo se entere.",
   "3": "Se pide motivo porque la decisi\u00f3n cambia con qu\u00e9 regla se mide el encargo; quien revise despu\u00e9s debe saber por qu\u00e9.",
   "4": "La bit\u00e1cora guarda las obligaciones antes y despu\u00e9s porque es la prueba de qu\u00e9 cambi\u00f3 con la regla nueva; aqu\u00ed no cambian porque EMPRESA DEMO no tiene operaciones de los tipos 61 a 63."
  },
  "q": "Aplicar a un encargo ya activado una regla que la firma cambi\u00f3 despu\u00e9s, dejando constancia.",
  "r": "Un encargo activado conserva la regla con la que se activ\u00f3: un cambio de par\u00e1metros no recalcula encargos en silencio. La aplica el gerente o la socia, encargo por encargo, con motivo y registro en la bit\u00e1cora.",
  "s": "El sistema avisa en la ficha que la regla del a\u00f1o cambi\u00f3, mantiene la del encargo hasta que alguien con autoridad la aplica, pide motivo y registra las obligaciones antes y despu\u00e9s."
 },
 "PA-03": {
  "p": {
   "2": "El sistema lo rechaza porque la regla define qu\u00e9 obligaciones tiene el cliente: esa decisi\u00f3n es de quien responde por el encargo."
  },
  "q": "Comprobar que un documentador no puede cambiar la regla con la que se mide un encargo.",
  "r": "Aplicar la regla nueva a un encargo es decisi\u00f3n del gerente o de la socia; los dem\u00e1s roles la ven y no la ejecutan. Todo intento bloqueado queda en la bit\u00e1cora.",
  "s": "El sistema muestra el aviso a todo el equipo, rechaza la acci\u00f3n de quien no es gerente ni socia, registra el intento y deja el encargo con su regla."
 }
};
