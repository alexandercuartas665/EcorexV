/* Generado: el "por que" de cada simulacion (objetivo q, regla r, que hace el sistema s) y de sus pasos clave (p, por numero de paso).
   Lo leen el simulador en vivo de la maqueta, el simulador paso a paso del manual y el generador del manual. */
window.PORQUE = {
 "A01": {
  "p": {
   "1": "Se abre un asistente por pasos porque cada dato alimenta el siguiente c\u00e1lculo: identificaci\u00f3n, vinculados, cifras, operaciones, sujeci\u00f3n y programaci\u00f3n; as\u00ed nada se concluye sin su insumo.",
   "10": "El patrimonio se compara con 100.000 UVT porque ese es el primer tope de la v\u00eda por tama\u00f1o (RN-PT-10); 6.000 millones lo superan y la DI queda activada.",
   "11": "Los ingresos se convierten a UVT con el valor del a\u00f1o gravable declarado y no con la UVT de hoy (RN-PT-03); el tope de ingresos es 61.000 UVT.",
   "12": "Se piden las operaciones porque el informe local se decide por tipo de operaci\u00f3n y monto acumulado (RN-PT-11), no por el tama\u00f1o de la empresa.",
   "13": "Agregar la operaci\u00f3n crea una fila con tipo y vinculado porque el tope del informe local se mide por tipo sumando todos los vinculados (RN-PT-11).",
   "14": "El monto de 2.500 millones supera 45.000 UVT, por eso ese tipo de operaci\u00f3n queda marcado para documentarse en el informe local (RN-PT-11).",
   "15": "Cada obligaci\u00f3n muestra la regla y la cifra que la activ\u00f3 porque RN-PT-16 exige trazabilidad: quien revise debe ver por que se concluyo DI, IL, IM o CbC.",
   "16": "La programaci\u00f3n propone d\u00edas antes y responsables por obligaci\u00f3n porque cada flujo debe dispararse a tiempo frente al vencimiento por \u00faltimo d\u00edgito del NIT (RN-PT-20, RN-PT-24).",
   "17": "El encargo nace en Borrador y pide al socio activarlo porque la activaci\u00f3n ancla la biblioteca y dispara los flujos (RN-PT-04); crear y activar son decisiones separadas.",
   "2": "La raz\u00f3n social se pide primero porque identifica a la entidad analizada, que debe ser la misma obligada, declarante y titular de los estados financieros (RN-PT-34).",
   "3": "El sistema calcula el DV solo porque aplica el algoritmo m\u00f3dulo 11 de la DIAN al NIT escrito (RN-PT-30); as\u00ed evita que un d\u00edgito mal copiado llegue al expediente.",
   "4": "Se bloquea el avance porque el DV digitado no coincide con el del m\u00f3dulo 11 de la DIAN (RN-PT-30): un NIT mal identificado invalidaria la declaraci\u00f3n y el vencimiento.",
   "5": "El asistente deja seguir porque el DV ya cumple el m\u00f3dulo 11; la regla RN-PT-30 bloquea, no solo avisa, y solo se levanta con el dato correcto.",
   "6": "Aparece la fila del vinculado porque la sujeci\u00f3n depende de con quien se opera: vinculados del exterior, zona franca o JNC activan la declaraci\u00f3n (RN-PT-10).",
   "7": "El nombre del vinculado se guarda porque la DI y el informe local lo identifican por operaci\u00f3n; sin el no hay matriz ni casillas 54 a 63 del formato 1125.",
   "8": "Se pide el Tax ID porque todo vinculado del exterior debe llevar su identificaci\u00f3n fiscal (RN-PT-31) o la declaraci\u00f3n de que no la tiene; sin \u00e9l, la matriz no se podr\u00eda enviar m\u00e1s adelante.",
   "9": "El asistente pasa a cifras porque la v\u00eda por tama\u00f1o necesita patrimonio bruto e ingresos brutos del a\u00f1o para compararlos con los topes del art. 260-9 (RN-PT-10)."
  },
  "q": "Dejar registrado un cliente nuevo con su NIT validado, sus vinculados, cifras y operaciones, para que el sistema calcule las obligaciones y programe los flujos del encargo.",
  "r": "RN-PT-30 (DV con m\u00f3dulo 11 de la DIAN), RN-PT-10, 11, 14 y 15 (sujeci\u00f3n DI, IL, IM y CbC seg\u00fan topes en UVT del art. 260-9 y DUR 1.2.2.1.2) y RN-PT-03 (UVT del a\u00f1o gravable).",
  "s": "El asistente valida el DV, convierte las cifras a UVT del a\u00f1o gravable y las compara con los topes para concluir las obligaciones con su fuente; propone la programaci\u00f3n por obligaci\u00f3n y deja el encargo en Borrador hasta que el socio lo active."
 },
 "A02": {
  "p": {
   "1": "El asistente se abre normal porque la validaci\u00f3n del a\u00f1o gravable se hace cuando el c\u00e1lculo la necesita, no antes; as\u00ed el gerente puede preparar los datos del cliente.",
   "2": "Se elige un cliente existente porque la regla que se prueba no depende del cliente sino del a\u00f1o gravable del encargo.",
   "3": "Al cambiar a 2026 la pantalla se\u00f1ala que ese a\u00f1o est\u00e1 en borrador porque sus par\u00e1metros a\u00fan no tienen la aprobaci\u00f3n del socio (RN-PT-01).",
   "4": "El paso de vinculados sigue disponible porque capturar vinculados no usa par\u00e1metros del a\u00f1o; el bloqueo aplica solo donde empiezan los c\u00e1lculos.",
   "5": "Se puede agregar el vinculado porque sus datos (nombre, pa\u00eds, Tax ID) no dependen de UVT ni de topes; solo la lista JNC los afectar\u00eda y a\u00fan no se eval\u00faa.",
   "6": "El Tax ID se registra igual porque RN-PT-31 es una regla de identificaci\u00f3n del vinculado, independiente del estado de los par\u00e1metros del a\u00f1o.",
   "7": "El paso 3 muestra el bloqueo porque all\u00ed se convierten cifras a UVT y se comparan con topes; con par\u00e1metros en borrador el sistema no calcula nada (RN-PT-01).",
   "8": "No avanza porque RN-PT-01 es una regla que bloquea, no una alerta: hasta que la socia apruebe el AG 2026 no hay sujeci\u00f3n ni programaci\u00f3n posibles."
  },
  "q": "Mostrar que no se puede crear un encargo de un a\u00f1o gravable cuyos par\u00e1metros siguen en borrador, aunque el cliente y los vinculados ya est\u00e9n listos.",
  "r": "RN-PT-01: no se activa ni se calcula un encargo si UVT, topes, plazos, festivos, lista JNC y tarifas del a\u00f1o gravable no est\u00e1n aprobados por el socio.",
  "s": "El asistente deja capturar cliente y vinculados, pero al llegar al paso de cifras detiene el avance con el aviso RN-PT-01, porque convertir a UVT o comparar con topes en borrador dar\u00eda una sujeci\u00f3n no confiable."
 },
 "A03": {
  "p": {
   "1": "Se abre Par\u00e1metros del a\u00f1o gravable porque all\u00ed viven UVT, topes, plazos, festivos, JNC, tarifas y opciones que RN-PT-01 exige aprobados antes de cualquier encargo.",
   "2": "El cambio queda en el borrador con el nombre de Laura porque editar es tarea de metodolog\u00eda y la lista de cambios es lo que el socio revisa antes de aprobar.",
   "3": "El bot\u00f3n est\u00e1 deshabilitado y dice \"Lo aprueba el socio\" porque la firma separa quien prepara de quien aprueba: metodolog\u00eda ve que falta la aprobaci\u00f3n, pero no puede darla.",
   "4": "La petici\u00f3n directa se rechaza porque el permiso no depende de que la pantalla deshabilite el bot\u00f3n: el sistema vuelve a revisar el rol.",
   "7": "La aprobaci\u00f3n pasa porque quien aprueba es el socio, no edit\u00f3 el a\u00f1o y cada bloque tiene fecha de consulta (RN-PT-02); desde ah\u00ed RN-PT-01 deja calcular obligaciones del AG 2026."
  },
  "q": "Preparar la UVT del AG 2026 desde metodolog\u00eda y comprobar que la aprobaci\u00f3n de los par\u00e1metros la da \u00fanicamente el socio de la firma.",
  "r": "RN-PT-01 y RN-PT-02 (par\u00e1metros aprobados, cada bloque con fuente y fecha de consulta) y la segregaci\u00f3n de funciones de la firma: quien prepara no aprueba.",
  "s": "Permite a metodolog\u00eda editar y deja el cambio en el borrador; le muestra el bot\u00f3n de aprobar deshabilitado con \"Lo aprueba el socio\" y rechaza la petici\u00f3n directa; al entrar la socia aprueba y el a\u00f1o pasa a Aprobado."
 },
 "A05": {
  "p": {
   "1": "El men\u00fa lista filtros guardados porque la socia repite la misma consulta cada semana; guardarla evita rearmar las condiciones cada vez.",
   "2": "Queda el encargo en rojo porque el filtro usa condici\u00f3n O: basta que el sem\u00e1foro sea rojo o amarillo para que la fila permanezca. Hoy solo ENC-24-012 lo est\u00e1, por holgura negativa.",
   "3": "Se abre Agrupar porque la etapa del encargo es la segunda lectura natural de la cartera despu\u00e9s del color del sem\u00e1foro.",
   "4": "Agregar agrupaci\u00f3n crea un nivel porque el motor de tabla permite varios niveles anidados; el primero ser\u00e1 la etapa.",
   "5": "Las filas se reunen por etapa porque as\u00ed la socia ve en que fase del proceso se concentran los encargos en riesgo.",
   "6": "El clic derecho abre el men\u00fa de la fila porque marcar con color es una acci\u00f3n de la grilla, no un cambio del encargo.",
   "7": "La fila queda roja porque la marca es una preferencia visual del usuario; no cambia el sem\u00e1foro, que el sistema calcula con la holgura y los pendientes del cliente.",
   "8": "El grupo muestra conteo y subtotales porque la agrupaci\u00f3n resume cada etapa; la fila marcada conserva su color al reagrupar."
  },
  "q": "Encontrar r\u00e1pido los encargos en riesgo de la cartera: filtrar por color, agrupar por etapa, marcar una fila y leer los subtotales del grupo.",
  "r": "Pr\u00e1ctica de la firma para el seguimiento de cartera (CU-14) y el motor de tabla de ECOREX con filtros guardados, agrupaci\u00f3n con subtotales y marcas por usuario.",
  "s": "Aplica el filtro guardado como condici\u00f3n O (rojo o amarillo), agrupa las filas restantes por etapa con conteo y subtotales, y guarda la marca de color de la fila como preferencia del usuario sin alterar el sem\u00e1foro del encargo."
 },
 "A06": {
  "p": {
   "1": "La ficha abre en Borrador porque el gerente crea y el socio activa; mientras tanto no corren flujos ni se avisa al cliente.",
   "2": "El \u00e1rbol es provisional porque RN-PT-04 ancla la versi\u00f3n de la biblioteca solo al activar; si metodolog\u00eda publica otra versi\u00f3n antes, el encargo tomara la nueva.",
   "3": "Los insumos se listan por secci\u00f3n porque RN-PT-85 impide redactar un nodo sin su formulario fuente aceptado; el gerente sabe desde el inicio que pedir al cliente."
  },
  "q": "Comprobar que el encargo reci\u00e9n creado queda en Borrador, sin flujos ni tarjetas, pero ya con el \u00e1rbol del documento y los insumos que pedir\u00e1.",
  "r": "RN-PT-04 (la biblioteca se ancla al activar, por eso el \u00e1rbol es provisional) y RN-PT-85 (cada secci\u00f3n depende de su insumo). Regla de la maqueta: Borrador no dispara flujos.",
  "s": "Al crear el encargo el sistema copia como provisional el \u00e1rbol de la biblioteca vigente, marca las secciones Pendientes, lista los formularios que cada secci\u00f3n necesita y no crea tareas porque la activaci\u00f3n es decisi\u00f3n del socio."
 },
 "A07": {
  "p": {
   "1": "La socia abre el encargo en Borrador porque la activaci\u00f3n es su revisi\u00f3n previa: confirma alcance, equipo y programaci\u00f3n antes de comprometer al cliente.",
   "2": "La vista previa del aviso no trae cifras ni vinculados porque RN-PT-96 proh\u00edbe esos datos en correos; el cliente los ver\u00e1 solo dentro del portal autenticado.",
   "3": "La confirmaci\u00f3n ancla la v3 porque RN-PT-04 fija la biblioteca al activar; crea 3 tarjetas porque esos flujos ya tenian cumplida su fecha de disparo.",
   "4": "Las tarjetas aparecen en el tablero porque cada flujo programado crea su tarea al dispararse; desde all\u00ed el equipo trabaja con las compuertas del flujo."
  },
  "q": "Activar el encargo con la revisi\u00f3n de la socia: anclar la biblioteca, avisar al cliente sin datos sensibles y poner las tarjetas en el tablero.",
  "r": "RN-PT-04 (anclaje de la biblioteca al activar), RN-PT-96 (correos sin cifras, nombres de vinculados ni adjuntos) y activaci\u00f3n reservada al socio (pr\u00e1ctica de la firma).",
  "s": "Al confirmar, el sistema fija la versi\u00f3n v3 de la biblioteca, env\u00eda la invitaci\u00f3n al administrador del cliente solo con nombre del encargo y vencimiento, y dispara los flujos cuya fecha ya paso creando sus tarjetas en el tablero."
 },
 "A08": {
  "p": {
   "1": "La Biblioteca se abre desde metodolog\u00eda porque all\u00ed se mantienen protocolos, plantillas y el \u00e1rbol del informe que los encargos copian.",
   "10": "El asistente parte de cero porque el nuevo encargo debe pasar por identificaci\u00f3n, vinculados, cifras y operaciones para calcular su propia sujeci\u00f3n.",
   "11": "La raz\u00f3n social identifica a la entidad analizada, que debe coincidir con la obligada y la titular de los estados financieros (RN-PT-34).",
   "12": "El DV se calcula solo porque el sistema aplica el m\u00f3dulo 11 de la DIAN al NIT escrito (RN-PT-30).",
   "13": "Se bloquea porque el DV digitado no cumple el m\u00f3dulo 11 (RN-PT-30); un NIT mal identificado invalidaria la declaraci\u00f3n y el vencimiento.",
   "14": "El asistente avanza porque el DV ya es correcto; RN-PT-30 bloquea y solo se levanta con el dato v\u00e1lido.",
   "15": "Se agrega el vinculado porque la sujeci\u00f3n depende de operar con vinculados del exterior, zona franca o JNC (RN-PT-10).",
   "16": "El nombre identifica al vinculado en la matriz y en las casillas 54 a 63 del formato 1125; sin el no hay registro.",
   "17": "El Tax ID es obligatorio para vinculados del exterior (RN-PT-31); sin \u00e9l la matriz no se podr\u00e1 enviar m\u00e1s adelante.",
   "18": "Se piden cifras porque la v\u00eda por tama\u00f1o compara patrimonio e ingresos con los topes del art. 260-9 (RN-PT-10).",
   "19": "Los 6.000 millones superan las 100.000 UVT de patrimonio, primer tope de la v\u00eda por tama\u00f1o (RN-PT-10); la DI queda activada.",
   "2": "La secci\u00f3n nueva se prepara con su peso, sus normas, su protocolo, su plantilla, los insumos que exige y el contenido m\u00ednimo que cubre, porque cada secci\u00f3n del informe define de d\u00f3nde salen sus datos y c\u00f3mo se redacta.",
   "20": "Los ingresos se convierten con la UVT del a\u00f1o gravable declarado, no con la vigente hoy (RN-PT-03); el tope es 61.000 UVT.",
   "21": "El informe local se decide por tipo de operaci\u00f3n y monto acumulado (RN-PT-11), por eso el asistente pide las operaciones.",
   "22": "La fila nueva lleva tipo y vinculado porque el tope del informe local suma todos los vinculados por tipo (RN-PT-11).",
   "23": "Los 2.500 millones superan 45.000 UVT: ese tipo de operaci\u00f3n queda marcado para el informe local (RN-PT-11).",
   "24": "Cada obligaci\u00f3n muestra la regla y la cifra que la activ\u00f3 porque RN-PT-16 exige trazabilidad de la sujeci\u00f3n.",
   "25": "La programaci\u00f3n propone d\u00edas antes y responsables por obligaci\u00f3n frente al vencimiento por \u00faltimo d\u00edgito del NIT (RN-PT-20, RN-PT-24).",
   "26": "Nace en Borrador y pide la activaci\u00f3n del socio porque activar ancla la biblioteca y dispara los flujos (RN-PT-04).",
   "27": "El encargo nuevo trae el 2.9 porque, aun en Borrador, su \u00e1rbol provisional toma la versi\u00f3n vigente, que ahora es la v4 (RN-PT-04).",
   "3": "La v4 queda en aprobaci\u00f3n y no rige todav\u00eda porque el requerimiento separa las dos manos (RF-MET-08): metodolog\u00eda prepara la versi\u00f3n y el socio la aprueba. Mientras tanto sigue vigente la v3.",
   "4": "Entra la socia porque aprobar una versi\u00f3n de la biblioteca es decisi\u00f3n suya: de ella sale la estructura de todos los informes nuevos de la firma.",
   "5": "La versi\u00f3n pendiente aparece arriba, con lo que cambia y qui\u00e9n la prepar\u00f3, para que la socia apruebe con el cambio a la vista y no a ciegas.",
   "6": "Al aprobar se publica la v4 y el historial guarda qui\u00e9n la prepar\u00f3 y qui\u00e9n la aprob\u00f3. Los encargos activos siguen anclados a la v3 porque RN-PT-04 protege los informes en curso de cambios de estructura a mitad de camino.",
   "7": "El relevo al gerente se registra porque el sistema aplica permisos y bit\u00e1cora por usuario; crear encargos es tarea de T-GER.",
   "8": "El documento de INDUSTRIAS MUESTRA no muestra el 2.9 porque est\u00e1 anclado a la v3 desde su activaci\u00f3n (RN-PT-04); su cobertura legal ya fue verificada con esa versi\u00f3n.",
   "9": "Cerrar la ficha no cambia nada porque la versi\u00f3n anclada es un dato del encargo, no de la sesi\u00f3n del usuario."
  },
  "q": "Publicar una nueva versi\u00f3n de la biblioteca, preparada por metodolog\u00eda y aprobada por la socia, y verificar que los encargos activos no cambian mientras el encargo nuevo s\u00ed recibe el subt\u00edtulo 2.9.",
  "r": "RF-MET-08 (nota 10, P-02): metodolog\u00eda prepara la versi\u00f3n de la biblioteca y el socio la aprueba. RN-PT-04: el encargo queda anclado a la versi\u00f3n vigente al activarse; las versiones nuevas solo aplican a los encargos posteriores.",
  "s": "Metodolog\u00eda prepara el subt\u00edtulo y lo env\u00eda a aprobaci\u00f3n; el sistema no deja que rija hasta que la socia lo aprueba. Publicada la v4, conserva la v3 en los encargos anclados para no alterar documentos en curso y entrega el \u00e1rbol v4 al encargo que el gerente crea despu\u00e9s, con el 2.9 incluido."
 },
 "A09": {
  "p": {
   "1": "El AG 2026 figura en Borrador porque sus par\u00e1metros a\u00fan no tienen aprobaci\u00f3n del socio; los encargos de ese a\u00f1o est\u00e1n bloqueados (RN-PT-01).",
   "10": "La socia ve los cambios del borrador porque debe aprobar con conocimiento de causa; cada cambio lleva su fuente y fecha de consulta (RN-PT-02).",
   "11": "La aprobaci\u00f3n deja en firme los cambios y corre el vencimiento del d\u00edgito 1 al 10/09/2027 porque el 01/09 dej\u00f3 de contar como d\u00eda h\u00e1bil (RN-PT-20, RN-PT-22).",
   "2": "Se rechaza porque las obligaciones del AG 2026 vencen en septiembre y diciembre de 2027 (RN-PT-20, RN-PT-21); un festivo de 2026 no afecta esos d\u00edas h\u00e1biles.",
   "3": "Se rechaza porque un s\u00e1bado ya no es d\u00eda h\u00e1bil (RN-PT-22); agregarlo como festivo no cambiaria ning\u00fan vencimiento y solo ensuciaria el cat\u00e1logo.",
   "4": "El mi\u00e9rcoles se acepta en borrador porque si altera el conteo de d\u00edas h\u00e1biles de septiembre de 2027; el efecto se aplica solo cuando la socia apruebe (RN-PT-01).",
   "5": "La jurisdicci\u00f3n entra a la lista del AG 2026 porque la lista JNC es un par\u00e1metro por a\u00f1o gravable (RN-PT-18); el AG 2025 ya aprobado no cambia.",
   "6": "Se rechaza la repetici\u00f3n porque una lista con duplicados dar\u00eda marcas JNC inconsistentes en los vinculados; el sistema compara por nombre normalizado.",
   "7": "La tarifa B1 por mes se guarda en borrador porque es la sanci\u00f3n por extemporaneidad de la DI del art. 260-11; cambiarla sin aprobaci\u00f3n alteraria la exposici\u00f3n calculada.",
   "8": "El sistema pide la fuente porque la tarifa nueva ya no es la del art. 260-11: sin la norma que la respalda, la socia aprobar\u00eda una cifra sin origen.",
   "9": "El bot\u00f3n est\u00e1 deshabilitado para metodolog\u00eda porque la aprobaci\u00f3n de par\u00e1metros es exclusiva del socio: quien prepara no aprueba (segregaci\u00f3n de la firma detr\u00e1s de RN-PT-01).",
   "12": "El bloque de vencimientos por \u00faltimo d\u00edgito del NIT muestra el resultado de los par\u00e1metros: es donde se comprueba, sin abrir un encargo, que el festivo nuevo movi\u00f3 la fecha."
  },
  "q": "Dejar listos los par\u00e1metros del AG 2026 (festivos, lista JNC y tarifas de sanci\u00f3n) con validaciones que impidan errores y aprobaci\u00f3n solo del socio.",
  "r": "RN-PT-01 y RN-PT-02 (par\u00e1metros aprobados con fuente), RN-PT-22 (d\u00eda h\u00e1bil sin festivos), RN-PT-18 (lista JNC por a\u00f1o gravable) y la tarifa B1 del art. 260-11 por mes de retardo.",
  "s": "Valida cada cambio: festivo del a\u00f1o en que vencen las obligaciones y en d\u00eda h\u00e1bil, JNC sin repetir, tarifa en borrador y con la fuente del cambio; metodolog\u00eda no aprueba y la socia s\u00ed; la pantalla muestra los vencimientos que resultan, sin tocar el AG 2025."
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
 "BB03": {
  "p": {
   "10": "La versi\u00f3n describe el cambio (\u00abpeso 4 -> 6\u00bb) para que la socia sepa qu\u00e9 aprueba sin comparar a mano.",
   "13": "Aprobada, la versi\u00f3n 4 rige para los encargos nuevos; INDUSTRIAS MUESTRA se activ\u00f3 con la 3 y conserva el peso anterior (RN-PT-04).",
   "4": "No se crea una versi\u00f3n vac\u00eda: el n\u00famero de versi\u00f3n es escaso y cada una debe decir qu\u00e9 cambi\u00f3.",
   "8": "No se prepara porque RN-PT-90 exige que alguna secci\u00f3n cubra cada numeral del contenido m\u00ednimo: sin IL-1.9 el informe quedar\u00eda incompleto por dise\u00f1o."
  },
  "q": "Que un cambio a una secci\u00f3n de la biblioteca pase por las dos manos, no deje huecos en el contenido del informe y no altere los encargos en curso.",
  "r": "RF-MET-08: metodolog\u00eda prepara y el socio aprueba. RN-PT-90: el informe local cubre todo el contenido m\u00ednimo del DUR 1625 de 2016. RN-PT-04: cada encargo termina con la versi\u00f3n de la biblioteca con que se activ\u00f3.",
  "s": "\u00abCambiar esta secci\u00f3n\u00bb abre la secci\u00f3n con sus datos; si nada cambia responde \u00abSin cambios\u00bb y no crea versi\u00f3n; si el cambio dejar\u00eda un numeral del contenido m\u00ednimo sin ninguna secci\u00f3n que lo cubra, no lo prepara; preparado, describe qu\u00e9 cambi\u00f3, espera al socio y, aprobado, rige solo para los encargos que se activen despu\u00e9s."
 },
 "C01": {
  "p": {
   "1": "El portal abre con \"Le faltan N formularios\" porque el cliente debe saber de entrada qu\u00e9 se espera de \u00e9l; N cuenta solo los formularios que aplican al encargo, nunca los marcados No aplica.",
   "2": "Se abre el F1 porque es el formulario que el cliente llena siempre: el an\u00e1lisis funcional (secciones 2.1 a 2.12) es la base del informe local y nunca queda No aplica.",
   "3": "El DV 9 se marca en rojo de inmediato porque RN-PT-30 exige que el d\u00edgito de verificaci\u00f3n cumpla el algoritmo m\u00f3dulo 11 de la DIAN; un NIT mal escrito contaminar\u00eda la declaraci\u00f3n y el informe.",
   "4": "Al corregir el DV desaparece la marca porque la validaci\u00f3n corre campo por campo mientras se escribe; el cliente no tiene que esperar al env\u00edo para enterarse del error.",
   "5": "El certificado recibe RI-01, versi\u00f3n 1 y huella SHA-256 porque RN-PT-42 exige que todo insumo quede identificado y versionado, nunca sobrescrito; antes el sistema revisa el tipo, el tama\u00f1o y que el contenido no sea un programa (RN-PT-43). Mientras Mario no env\u00ede, ese archivo es parte de su borrador y la firma no lo ve.",
   "6": "Al pulsar Enviar el sistema todav\u00eda no env\u00eda: abre la declaraci\u00f3n de veracidad porque el requerimiento exige que quien env\u00eda responda por la informaci\u00f3n (Ley 527).",
   "7": "El F1 pasa a Enviado y la firma recibe el aviso porque la declaraci\u00f3n marcada registra qui\u00e9n declar\u00f3 y cu\u00e1ndo; el correo solo lleva aviso y enlace, sin cifras (RN-PT-96)."
  },
  "q": "Que Mario, administrador del cliente, entregue a la firma el an\u00e1lisis funcional (F1) completo, con su certificado de existencia, sin errores de identificaci\u00f3n y con declaraci\u00f3n de veracidad.",
  "r": "RN-PT-30 (DV v\u00e1lido con el m\u00f3dulo 11 de la DIAN), RN-PT-42 (RI-nn y SHA-256 para cada archivo), RN-PT-43 (no se recibe un programa ni un script) y la declaraci\u00f3n de veracidad del requerimiento (RF-FRM, Ley 527 de 1999).",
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
   "10": "La observaci\u00f3n pasa a Respondida y el sistema pide reenviar porque la respuesta sola no cambia el estado del formulario: la firma necesita una nueva versi\u00f3n enviada.",
   "11": "Enviar abre la declaraci\u00f3n de veracidad porque cada env\u00edo es una versi\u00f3n nueva que el cliente firma.",
   "12": "La MAT vuelve a Enviada y la firma recibe el aviso porque el ciclo de revisi\u00f3n empieza de nuevo con la respuesta incluida.",
   "13": "Entra Andr\u00e9s porque cerrar la observaci\u00f3n y aceptar son decisiones de la firma.",
   "14": "La pesta\u00f1a Formularios muestra la MAT reenviada porque el estado Enviada la devuelve a la lista de pendientes del gerente.",
   "15": "La MAT reenviada se abre con la observaci\u00f3n Respondida visible porque el gerente debe leer la respuesta antes de cerrar o insistir.",
   "16": "Se bloquea la aceptaci\u00f3n con \"1 observaci\u00f3n sin cerrar\" porque aceptar con hilos abiertos dejar\u00eda dudas sin resolver que luego llegar\u00edan al informe.",
   "17": "La observaci\u00f3n pasa a Cerrada porque el gerente da por satisfecha la respuesta; solo la firma cierra, y queda registrado qui\u00e9n y cu\u00e1ndo.",
   "18": "La MAT queda Aceptada porque ya no hay observaciones abiertas ni campos vac\u00edos; desde ahora cuenta para la compuerta C-ARR.",
   "2": "La MAT se abre en revisi\u00f3n porque est\u00e1 Enviada y el gerente puede observar campos concretos antes de decidir si la acepta o la devuelve.",
   "3": "Observar en el campo Contratos abre un hilo propio porque la observaci\u00f3n por campo es m\u00e1s precisa que una devoluci\u00f3n general: el cliente sabe exactamente qu\u00e9 corregir.",
   "4": "La observaci\u00f3n queda Abierta en el campo porque as\u00ed empieza su ciclo; seguir\u00e1 visible hasta que la firma la cierre.",
   "5": "Devolver abre una ventana que dice qu\u00e9 va a pasar: como hay una observaci\u00f3n por campo, el cliente solo podr\u00e1 cambiar ese campo. La nota adicional es opcional porque la observaci\u00f3n ya dice qu\u00e9 corregir.",
   "6": "Al confirmar, la observaci\u00f3n viaja con el formulario porque est\u00e1 atada a la instancia; el aviso al cliente no lleva cifras ni adjuntos (RN-PT-96).",
   "7": "Entra Mario porque responder corresponde al cliente; la observaci\u00f3n solo la cierra la firma, pero solo el cliente la responde.",
   "8": "La MAT devuelta muestra el campo observado resaltado porque el cliente debe ir directo a lo que la firma pidi\u00f3.",
   "9": "Responder abre el hilo de la observaci\u00f3n porque la respuesta debe quedar junto a la pregunta, no en un correo aparte."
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
   "10": "Al confirmar, los archivos del borrador pasan al expediente que ve la firma junto con el formulario: es una sola entrega.",
   "11": "Entra Andr\u00e9s porque el detalle del hallazgo es informaci\u00f3n de la firma: ella s\u00ed debe saber de qu\u00e9 otro cliente es la hoja para tratar el residuo.",
   "12": "En el expediente la firma ve la alerta completa con el nombre, junto al RI-nn del archivo, porque cualquier hallazgo posterior debe citar esa evidencia (RN-PT-91).",
   "2": "El PDF de 60 MB se recibe y queda como RI-01 porque cabe en el tope por archivo (250 MB); la huella SHA-256 garantiza que es el archivo firmado.",
   "3": "El Excel recibe RI-02 y el chequeo RN-PT-44 encuentra una hoja con el nombre de otra empresa y v\u00ednculos externos; es alerta y no bloqueo porque el cliente puede explicar o reemplazar el archivo.",
   "4": "Al cliente solo le llega el aviso t\u00e9cnico de los v\u00ednculos a otros archivos porque decirle que una hoja parece de otra empresa, aun sin nombrarla, le dejar\u00eda deducir que esa empresa tambi\u00e9n es cliente de la firma: justo lo que la reserva profesional protege.",
   "5": "Entra Andr\u00e9s antes del env\u00edo para comprobar la promesa del portal: lo que Mario carg\u00f3 todav\u00eda es parte de su borrador.",
   "6": "El expediente de la firma a\u00fan no trae los dos archivos porque pertenecen a un formulario que el cliente no ha enviado: la firma no ve borradores, tampoco sus adjuntos.",
   "7": "Vuelve Mario porque solo el cliente env\u00eda su formulario; nadie de la firma lo hace en su nombre.",
   "8": "La MAT se abre con los dos archivos ya cargados porque el borrador se guarda solo, con sus adjuntos.",
   "9": "Enviar abre la declaraci\u00f3n de veracidad porque quien env\u00eda responde por la informaci\u00f3n, incluidos los archivos."
  },
  "q": "Que el cliente cargue los estados financieros firmados y sus anexos, y que el sistema detecte de una vez si el Excel trae rastros de otra empresa.",
  "r": "RN-PT-42 (RI-nn, SHA-256, versionado), RN-PT-43 (tipos de archivo admitidos y tope de tama\u00f1o), RN-PT-44 (Excel con macros, v\u00ednculos externos, hojas ocultas, #REF! o nombres de otro cliente) y la promesa del portal: la firma solo ve lo que el cliente env\u00eda.",
  "s": "El sistema recibe cada archivo, le asigna RI-nn, versi\u00f3n y huella; al Excel le corre el chequeo RN-PT-44 con el diccionario de residuos. Al cliente le muestra solo los avisos t\u00e9cnicos (macros, v\u00ednculos a otros archivos, hojas ocultas); que el libro trae una hoja de otra empresa, con su nombre, queda en el expediente que ve la firma, y la firma solo lo ve cuando el cliente env\u00eda el formulario."
 },
 "C10": {
  "p": {
   "1": "La ficha de EMPRESA DEMO muestra C-ARR pendiente porque todos los formularios est\u00e1n Aceptados salvo el F2, que figura Enviado.",
   "10": "El F2 devuelto se abre editable y muestra el riesgo que qued\u00f3 sin responder.",
   "11": "Con \"No\" el riesgo queda respondido sin pedir probabilidad ni impacto: as\u00ed el cliente dice que no le aplica, y la matriz queda completa (40 de 40).",
   "12": "Enviar abre la declaraci\u00f3n de veracidad porque es una versi\u00f3n nueva del formulario.",
   "13": "El F2 queda Enviado y la firma recibe el aviso porque el cliente declar\u00f3 la veracidad de las calificaciones.",
   "14": "Entra Andr\u00e9s otra vez porque la revisi\u00f3n del F2 reenviado, como la de cualquier formulario del cliente, es tarea del gerente del encargo.",
   "15": "Formularios muestra el F2 Enviado otra vez en la lista de pendientes del gerente.",
   "16": "El F2 abre con los 40 riesgos respondidos y el resumen (familia de mayor residual) porque ahora s\u00ed est\u00e1 completo para revisar.",
   "17": "El F2 queda Aceptado porque ya no le falta nada ni tiene observaciones; con \u00e9l, todos los formularios que aplican est\u00e1n aceptados.",
   "18": "Entra Sof\u00eda porque la compuerta C-ARR solo la aprueba un socio: el gerente acept\u00f3 los formularios, pero el arranque es decisi\u00f3n de T-SOC.",
   "19": "La ficha muestra C-ARR lista porque la lista de chequeo de la compuerta ya no tiene formularios sin aceptar.",
   "2": "La compuerta se bloquea citando el F2 porque RN-PT-40 impide arrancar con un formulario fuente sin aceptar: la IA redactar\u00eda los riesgos (nodo 2.5) con datos incompletos.",
   "20": "C-ARR aprobada pasa el encargo a An\u00e1lisis porque se cumpli\u00f3 la condici\u00f3n de la compuerta; la aprobaci\u00f3n queda en la bit\u00e1cora con qui\u00e9n y cu\u00e1ndo.",
   "3": "Entra Andr\u00e9s porque corregir el estado del F2 es tarea del gerente, no de la socia.",
   "4": "La pesta\u00f1a Formularios muestra el F2 Enviado porque el sistema lo recibi\u00f3 aunque le faltara un riesgo por responder.",
   "5": "El F2 abre con 39 riesgos respondidos y uno sin marcar: el resumen dice cu\u00e1ntos faltan por responder.",
   "6": "Se bloquea la aceptaci\u00f3n citando RN-PT-40 y diciendo qu\u00e9 falta, porque un formulario incompleto aceptado har\u00eda pasar la compuerta con un hueco en el informe.",
   "7": "Devolver es el \u00fanico camino porque el gerente no puede llenar el F2 por el cliente: los datos los declara quien los conoce.",
   "8": "El F2 pasa a Devuelto con el motivo y el cliente recibe el aviso porque debe saber que le falta un riesgo por responder.",
   "9": "Entra Mario porque el F2 es un formulario del cliente y solo \u00e9l lo diligencia."
  },
  "q": "Que la socia no apruebe el arranque del an\u00e1lisis mientras un formulario obligatorio est\u00e9 incompleto, y que el flujo lleve al cliente a completarlo.",
  "r": "RN-PT-40: un formulario obligatorio al que le faltan datos no puede quedar Aceptado y bloquea C-ARR; criterio de aceptaci\u00f3n 3 del requerimiento. En el F2 cada uno de los 40 riesgos se responde con S\u00ed o No.",
  "s": "El sistema revisa la compuerta antes de aprobarla y nombra el formulario que la bloquea; tampoco deja al gerente aceptar un F2 con un riesgo sin responder. Devuelto y completado por el cliente, el gerente lo acepta y la compuerta queda lista para la socia."
 },
 "CB01": {
  "p": {
   "1": "La pesta\u00f1a Maestro y pa\u00eds por pa\u00eds abre con \"integrante que notifica\" porque por defecto toda entidad de grupo multinacional notifica (RN-PT-15); presentar es la excepci\u00f3n.",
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
   "1": "Las tablas est\u00e1n vac\u00edas porque EMPRESA DEMO acaba de pasar a Presenta; el pa\u00eds por pa\u00eds se arma por jurisdicci\u00f3n desde cero y el bloque dice qu\u00e9 falta.",
   "2": "La jurisdicci\u00f3n se elige de la lista de pa\u00edses, no se escribe a mano, para que el mismo pa\u00eds no quede dos veces con nombres distintos.",
   "3": "Los ingresos y los activos no pueden ser negativos: un signo menos ah\u00ed es un error de digitaci\u00f3n, y el sistema no lo guarda.",
   "5": "Cero es un dato v\u00e1lido: dice que no hubo ingresos con vinculados. Vac\u00edo, en cambio, es un dato que falta y deja las tablas Incompletas.",
   "6": "Una p\u00e9rdida se escribe con signo menos: utilidades e impuestos s\u00ed pueden ser negativos.",
   "12": "Con las nueve cifras ya solo falta la segunda tabla: qu\u00e9 entidades tiene el grupo en esa jurisdicci\u00f3n y a qu\u00e9 se dedican.",
   "16": "Sin actividad principal la entidad no se guarda: la tabla 2 del informe pide decir qu\u00e9 hace cada entidad.",
   "18": "Quedan Completas porque cada jurisdicci\u00f3n tiene sus nueve cifras y al menos una entidad con actividad.",
   "19": "El Excel es siempre un borrador de trabajo para revisar las dos tablas; no es el archivo que se presenta.",
   "20": "El XML es ilustrativo y su estructura est\u00e1 por verificar: por eso solo aparece si los par\u00e1metros del a\u00f1o lo piden."
  },
  "q": "Que el documentador arme las dos tablas del informe pa\u00eds por pa\u00eds con datos completos antes de emitir.",
  "r": "Contenido del pa\u00eds por pa\u00eds seg\u00fan OCDE Acci\u00f3n 13 y DUR 1.2.2.2.3.x (nota 04): tabla 1 con nueve cifras por jurisdicci\u00f3n y tabla 2 con las entidades y sus actividades principales. Una cifra vac\u00eda es un dato que falta; cero es un dato v\u00e1lido.",
  "s": "El sistema cuenta, por jurisdicci\u00f3n, las cifras vac\u00edas y las entidades sin actividad, y muestra Incompleto con la lista de lo que falta. Rechaza un ingreso, un n\u00famero de empleados o unos activos negativos, acepta p\u00e9rdidas con signo menos y, con todo lleno, marca Completo y ofrece el Excel en borrador."
 },
 "CB03": {
  "p": {
   "1": "Maestro y pa\u00eds por pa\u00eds est\u00e1 en FARMA DEMOSTRATIVA porque el encargo pertenece a un grupo con IM y CbC en el alcance; sin grupo la pesta\u00f1a no existir\u00eda.",
   "2": "Los cinco bloques est\u00e1n Aprobados porque cada uno tuvo su insumo completo y lo aprob\u00f3 el documentador o el gerente; la IA solo redact\u00f3 borradores.",
   "3": "Las tablas dicen Completo porque las cuatro jurisdicciones tienen sus nueve cifras y cada una lista sus entidades con la actividad principal.",
   "4": "La notificaci\u00f3n est\u00e1 completa porque, como matriz que presenta, debe informarlo en las casillas 37 a 44 del F120 con entidad, pa\u00eds, NIT y cierre del per\u00edodo."
  },
  "q": "Que la socia confirme que un encargo de matriz colombiana tiene completos el informe maestro y el pa\u00eds por pa\u00eds antes de dar por cumplidas esas obligaciones.",
  "r": "RN-PT-14 (informe maestro si hay IL y grupo multinacional), DUR 1.2.2.2.2.x con los bloques IM-1 a IM-5, DUR 1.2.2.2.3.3 num. 1 (la matriz residente presenta el CbC) y notificaci\u00f3n de la Res. 227 art. 1.6.4.5.",
  "s": "El sistema muestra en una sola pesta\u00f1a el estado de cada bloque del informe maestro, las dos tablas del pa\u00eds por pa\u00eds con lo que les falta, y la notificaci\u00f3n de las casillas 37 a 44; la semilla de FARMA DEMOSTRATIVA trae todo completo."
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
   "1": "La pesta\u00f1a indica que notifica por correo y no en el Formulario 120 porque AGRO no presenta declaraci\u00f3n informativa y por eso no tiene casillas donde notificar. El sistema lista qu\u00e9 datos faltan.",
   "2": "Los datos se escriben a mano porque AGRO no figuraba como grupo y por eso no se le pidi\u00f3 el F6: no hay formulario aceptado de d\u00f3nde traerlos. El sistema no inventa la entidad.",
   "5": "Con entidad, pa\u00eds, identificaci\u00f3n fiscal y cierre la notificaci\u00f3n queda completa. El correo lo env\u00eda quien corresponda por fuera del sistema."
  },
  "q": "Que una entidad de grupo que no declara DI deje listos los datos para notificar qui\u00e9n presenta el pa\u00eds por pa\u00eds, por el canal que la DIAN fij\u00f3 para ese caso.",
  "r": "Res. 227 art. 1.6.4.5 par. 2, modificado por la Res. 5744 de 2024: sin declaraci\u00f3n informativa la notificaci\u00f3n va por correo a la DIAN; RN-PT-15.",
  "s": "El sistema detecta que AGRO no est\u00e1 obligada a la DI y dice que la notificaci\u00f3n va por correo; marca qu\u00e9 falta hasta tener entidad, pa\u00eds, identificaci\u00f3n fiscal y fecha de cierre. No prepara ni env\u00eda el correo."
 },
 "CE01": {
  "p": {
   "2": "No se redacta porque escribir el informe maestro sin saber si el grupo entreg\u00f3 lo necesario produce un borrador que habr\u00e1 que rehacer.",
   "3": "El documentador no la aprueba porque es quien va a usar los insumos: la suficiencia la juzga la socia, que responde por la emisi\u00f3n. Por eso no tiene el bot\u00f3n, y la petici\u00f3n forzada se niega.",
   "6": "C-AM queda Aprobada con nombre y fecha, y anota la matriz \u00faltima y la directa con las que se aprob\u00f3.",
   "9": "Ahora s\u00ed se redacta porque la decisi\u00f3n humana que faltaba ya est\u00e1 tomada y registrada."
  },
  "q": "Que el informe maestro no empiece a redactarse hasta que la socia decida que los insumos del grupo alcanzan.",
  "r": "Compuerta C-AM (nota 09): la aprueba el socio del encargo, solo si el alcance incluye informe maestro; RN-PT-33 la bloquea si falta la matriz \u00faltima o directa con soporte, o si el F6 del grupo est\u00e1 sin aceptar.",
  "s": "El sistema muestra la propiedad del grupo y lo que falta para aprobar, impide redactar cualquier bloque del informe maestro sin C-AM aprobada, solo le ofrece la decisi\u00f3n a la socia del encargo y avisa al documentador y al gerente cuando ya se puede redactar."
 },
 "CE02": {
  "p": {
   "2": "Devolver abre una ventana que pide el motivo: la socia no aprueba ni deja la compuerta en silencio.",
   "3": "Sin motivo no se devuelve porque el gerente y el documentador necesitan saber exactamente qu\u00e9 pedirle al cliente.",
   "4": "La devoluci\u00f3n avisa al gerente y al documentador: uno habla con el cliente y el otro usa los insumos que faltan.",
   "7": "El IM-1 sigue sin redactarse porque una compuerta devuelta queda Pendiente: no hay decisi\u00f3n favorable."
  },
  "q": "Que la socia pueda decir \u00abno alcanza\u00bb y que eso detenga el informe maestro y le llegue al equipo.",
  "r": "Compuerta C-AM (nota 09): Aprobada o Pendiente; devolverla regresa el trabajo al paso anterior, aqu\u00ed pedir m\u00e1s insumos del grupo al cliente. Cada decisi\u00f3n queda en el historial de la compuerta.",
  "s": "El sistema exige el motivo de la devoluci\u00f3n, lo deja en el historial de la compuerta y en la bit\u00e1cora con aviso al gerente y al documentador, y mantiene bloqueada la redacci\u00f3n del informe maestro y la emisi\u00f3n."
 },
 "CE03": {
  "p": {
   "11": "La b\u00fasqueda se carga y la bit\u00e1cora dice bajo qu\u00e9 autorizaci\u00f3n se hizo: cada comparable nuevo trae su fuente y su fecha.",
   "2": "No carga porque los par\u00e1metros del a\u00f1o exigen la autorizaci\u00f3n antes de traer comparables de una fuente externa: consultar afuera tiene costo, riesgo de confidencialidad y cambia la muestra. Los comparables escritos a mano no la necesitan.",
   "4": "La solicitud lleva fuente y motivo porque quien decide necesita saber qu\u00e9 se va a consultar y para qu\u00e9.",
   "5": "Quien pide no decide: los botones Aprobar y Rechazar solo los ven el socio y el gerente, porque el control existe para que decida alguien distinto del que necesita la consulta.",
   "8": "Autoriza el gerente porque la nota 09 da esa decisi\u00f3n al socio o al gerente; queda su nombre en la compuerta."
  },
  "q": "Que la IA no consulte fuentes de fuera del expediente sin que un responsable lo autorice y quede constancia.",
  "r": "Compuerta C-EXT (nota 09): la piden el documentador o calidad y la deciden el socio o el gerente; quien pide no decide (segregaci\u00f3n de funciones). La exige la opci\u00f3n del a\u00f1o \u00abconsulta antes de cargar\u00bb.",
  "s": "El sistema bloquea la consulta a la base externa mientras no haya autorizaci\u00f3n, recibe la solicitud con su fuente y su motivo, no deja que quien la pide se autorice, y al autorizar el gerente registra qui\u00e9n, cu\u00e1ndo y para qu\u00e9; los comparables tra\u00eddos quedan con fuente y fecha de consulta."
 },
 "CE04": {
  "p": {
   "4": "Calidad puede pedirla porque tambi\u00e9n usa la IA para contrastar cifras en su revisi\u00f3n.",
   "7": "El bot\u00f3n de aprobar queda apagado porque hay una pregunta abierta sobre los insumos del an\u00e1lisis: no se aprueba un informe con una decisi\u00f3n pendiente, y la lista \u00abPara emitir falta\u00bb lo dice.",
   "10": "El rechazo pide motivo porque tambi\u00e9n es una decisi\u00f3n: deja escrito que la muestra del expediente basta.",
   "12": "Ahora la emisi\u00f3n se aprueba porque todas las compuertas tienen decisi\u00f3n."
  },
  "q": "Que una solicitud de consulta externa sin resolver no pase inadvertida al emitir, y que rechazarla tambi\u00e9n quede registrado.",
  "r": "Compuerta C-EXT (socio o gerente) y C-EMI (socio): no se emite con una compuerta pendiente; una compuerta rechazada es una decisi\u00f3n tomada.",
  "s": "El sistema incluye C-EXT entre lo que revisa al aprobar la emisi\u00f3n: pendiente, la bloquea diciendo qui\u00e9n la pidi\u00f3 y qu\u00e9 falta; rechazada con motivo, deja la constancia y permite emitir."
 },
 "CE05": {
  "p": {
   "2": "Al aprobar se guarda qu\u00e9 se aprob\u00f3, no solo qui\u00e9n y cu\u00e1ndo.",
   "5": "C-EMI vuelve a Pendiente porque la matriz ya no es la que la socia vio; adem\u00e1s el paquete 1125 queda desactualizado y el documento pierde su verificaci\u00f3n.",
   "8": "Publicar queda apagado y el historial de la compuerta dice por qu\u00e9 qued\u00f3 sin efecto la aprobaci\u00f3n anterior: la socia debe volver a aprobar lo que realmente se entrega.",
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
   "10": "La p\u00e1gina dice que venci\u00f3, cu\u00e1nto val\u00eda y desde cu\u00e1ndo, y manda a pedir uno nuevo al gerente: no aprueba nada.",
   "2": "El enlace nace con vencimiento a 24 horas, el valor inicial del a\u00f1o, porque el encargo puede cambiar y lo que se aprueba debe ser lo actual.",
   "5": "Pasan dos d\u00edas: en ese tiempo el encargo pudo cambiar."
  },
  "q": "Que un enlace de aprobaci\u00f3n viejo no sirva para aprobar una emisi\u00f3n.",
  "r": "Pr\u00e1ctica de seguridad de la firma: el enlace de aprobaci\u00f3n al celular es personal, de un solo uso y vale las horas que fije el a\u00f1o (24 de entrada).",
  "s": "El sistema guarda cu\u00e1ndo se envi\u00f3 el enlace y hasta cu\u00e1ndo vale; al abrirlo compara con la fecha y hora actuales, muestra que venci\u00f3, lo anula, deja el intento en la bit\u00e1cora y la emisi\u00f3n sigue sin aprobar."
 },
 "D01": {
  "p": {
   "1": "Se abre la matriz porque es la fuente del formato 1125: todo lo que se declara sale de estas filas.",
   "2": "La ventana pide el motivo porque volver a importar cambia datos ya revisados y debe quedar explicado.",
   "3": "Sin motivo no importa: la matriz sigue con las mismas filas y el aviso dice qu\u00e9 falta.",
   "4": "Con el motivo entra la fila nueva y las que ya estaban se conservan, porque la importaci\u00f3n nunca borra lo que no viene en el archivo; el motivo queda en la bit\u00e1cora.",
   "5": "La alerta RN-PT-51 aparece porque 720 % supera la tasa desde la que el a\u00f1o sospecha un error de escala (7,2 escrito como 720).",
   "6": "Corregida a 7,2 la alerta desaparece: la validaci\u00f3n se recalcula con cada cambio de la celda."
  },
  "q": "Cargar la matriz desde Excel dejando dicho por qu\u00e9, sin perder las filas que ya estaban, y corregir una tasa mal escrita.",
  "r": "RN-PT-44 (limpieza de lo importado) y RN-PT-51 (tasa con posible error de escala). La importaci\u00f3n exige motivo y no borra las filas que no vienen en el archivo.",
  "s": "El sistema no importa sin motivo; con motivo agrega la fila nueva, conserva las dem\u00e1s, deja el motivo en la bit\u00e1cora y se\u00f1ala la tasa de 720 % como posible error de escala. Corregida, la alerta desaparece."
 },
 "D02": {
  "p": {
   "1": "Se abre la matriz porque all\u00ed est\u00e1n las validaciones: la del vinculado sin Tax ID aparece en rojo con su celda.",
   "2": "La matriz no se confirma porque tiene un error: el aviso dice cu\u00e1ntos hay por corregir y el bot\u00f3n del paquete sigue apagado.",
   "3": "Se va a Vinculados porque el dato que falta es del vinculado, no de la operaci\u00f3n.",
   "4": "Con el Tax ID el vinculado sale en el 1125 con documento 42 y el error desaparece.",
   "5": "De vuelta en la matriz queda una alerta, no un error: los egresos de la matriz difieren de los estados financieros m\u00e1s de lo que el a\u00f1o tolera.",
   "6": "Con una alerta abierta la confirmaci\u00f3n pide una explicaci\u00f3n, porque quien confirma acepta la matriz tal como est\u00e1 y eso queda en la bit\u00e1cora.",
   "7": "La matriz queda confirmada con el nombre de quien lo hizo y la explicaci\u00f3n de la alerta.",
   "8": "La ventana pide el concepto (inicial o reemplazo) y el n\u00famero de env\u00edo porque ese n\u00famero es un consecutivo del cliente ante la DIAN y va en el nombre del archivo.",
   "9": "El paquete queda en la lista con su n\u00famero, qui\u00e9n lo gener\u00f3 y el nombre del XML; la bit\u00e1cora guarda el mismo dato."
  },
  "q": "Comprobar que el paquete 1125 no sale con un vinculado sin identificaci\u00f3n y que la matriz solo se confirma sin errores.",
  "r": "RN-PT-31 (datos del vinculado que exige el anexo) y R1125-11 (documento 42 o 43). La matriz se confirma antes de generar el paquete; con alertas abiertas pide una explicaci\u00f3n de al menos 10 caracteres.",
  "s": "El sistema no confirma la matriz mientras tenga un error; corregido el Tax ID, pide explicar la alerta de cuadre que queda, registra la confirmaci\u00f3n y genera el paquete con el n\u00famero de env\u00edo que se le indica."
 },
 "D03": {
  "p": {
   "1": "La matriz abre con el panel de validaciones porque V1 a V3 corren solas al cargar y cada una cita su regla y su celda.",
   "2": "V1 encontr\u00f3 un monto en cero (RN-PT-47) y nombra la celda D3: as\u00ed no hay que buscar el error en toda la hoja.",
   "3": "V3 compara los 3 vinculados que declara el F1 con los 4 de la matriz (RN-PT-49)."
  },
  "q": "Encontrar de inmediato la celda exacta de cada error de la matriz y las diferencias contra los formularios que envi\u00f3 el cliente.",
  "r": "RN-PT-47 (V1 integridad: montos mayores que cero), RN-PT-48 (V2 contra los EEFF), RN-PT-49 (V3 matriz contra formularios, F1 secci\u00f3n 2.12) y RN-PT-31 (Tax ID del vinculado).",
  "s": "El sistema muestra cada validaci\u00f3n con su regla y la celda; V1 se\u00f1ala el monto en cero en D3 y V3 compara los 3 vinculados del F1 con los 4 de la matriz."
 },
 "D04": {
  "p": {
   "1": "Se abre la matriz de INDUSTRIAS MUESTRA porque el paquete se genera por encargo, desde su propia matriz.",
   "2": "Se confirma la matriz porque el paquete solo se arma sobre una matriz que la firma dio por buena; cualquier cambio posterior la deja otra vez sin confirmar.",
   "3": "La ventana pide el concepto (inicial o reemplazo) y el n\u00famero de env\u00edo porque ese n\u00famero es un consecutivo del cliente ante la DIAN y va en el nombre del archivo.",
   "4": "El paquete queda en la lista con su n\u00famero, qui\u00e9n lo gener\u00f3 y el nombre del XML; la bit\u00e1cora guarda el mismo dato.",
   "5": "La tabla existe para que la firma vea campo por campo lo que va a la DIAN: antes el paquete era solo una marca de estado. El rango y el indicador salen \u00fanicamente en el registro del tipo de operaci\u00f3n analizado.",
   "6": "Se cierra la tabla para pasar al archivo.",
   "7": "El XML sigue el Anexo T6.3: cabecera, registros item, porcentajes sin signo y con 3 decimales, y solo los atributos que aplican. Lo presenta el cliente, no la firma.",
   "8": "El nombre Dmuisca_01011251320260... sigue la convenci\u00f3n de la DIAN: concepto 01, formato 01125, versi\u00f3n 13, a\u00f1o y consecutivo. La descarga queda en la bit\u00e1cora."
  },
  "q": "Ver qu\u00e9 contiene el paquete de la declaraci\u00f3n: los totales, la tabla del formato 1125 registro por registro y el archivo XML que el cliente podr\u00e1 cargar.",
  "r": "Formato 1125 versi\u00f3n 13 y su Anexo t\u00e9cnico T6.3 (Res. DIAN 227 de 2025): registros en el elemento item, un atributo por casilla, nombre Dmuisca. RN-PT-50 (reglas R1125) y decisi\u00f3n de la firma: el XML entra al sistema alineado al anexo.",
  "s": "El sistema construye la tabla del 1125 desde la matriz validada: un registro por operaci\u00f3n, con el n\u00famero de cada casilla, y solo llena las casillas que aplican a ese registro. Suma las casillas 27 a 33 del F120 y arma el XML con la estructura del anexo. Dice en pantalla lo que falta para un archivo real: la tabla de pa\u00edses de la DIAN y pasarlo por el prevalidador."
 },
 "D09": {
  "p": {
   "2": "La ventana propone el 2 porque el 1 ya se us\u00f3 en este cliente y a\u00f1o: el n\u00famero sale de los paquetes ya generados.",
   "5": "No se genera porque el n\u00famero de env\u00edo identifica el archivo ante la DIAN: repetirlo confundir\u00eda dos env\u00edos. El aviso dice cu\u00e1l usar.",
   "7": "Con el n\u00famero libre el paquete se genera; el anterior no se borra: queda en la lista como antecedente, con qui\u00e9n lo reemplaz\u00f3."
  },
  "q": "Que dos archivos del formato 1125 del mismo cliente y a\u00f1o no salgan con el mismo n\u00famero de env\u00edo.",
  "r": "Anexo T6.3 de la Resoluci\u00f3n DIAN 227 de 2025: el nombre del archivo lleva el concepto, el a\u00f1o y el n\u00famero de env\u00edo, que no se repite. RN-PT-107: una correcci\u00f3n se env\u00eda con concepto 2, reemplazo.",
  "s": "La ventana \u00abGenerar el paquete 1125\u00bb propone el siguiente n\u00famero libre del cliente en ese a\u00f1o, rechaza uno ya usado diciendo cu\u00e1l sigue y, al generar, deja el paquete anterior en la lista con el motivo \u00abLo reemplaza el paquete\u2026\u00bb."
 },
 "D10": {
  "p": {
   "2": "Cambiar un monto cambia un registro del formato: lo generado antes ya no es lo que dice la matriz.",
   "3": "El paquete guarda los registros con que se gener\u00f3; por eso puede decir contra la matriz de hoy qu\u00e9 fila y qu\u00e9 casilla difieren.",
   "4": "La confirmaci\u00f3n era de la matriz anterior: con el cambio hay que revisarla y confirmarla otra vez antes de generar un paquete nuevo."
  },
  "q": "Que nadie presente un paquete 1125 que ya no corresponde a la matriz.",
  "r": "RN-PT-81: lo que se gener\u00f3 con un dato que cambi\u00f3 queda Desactualizado. El paquete solo se genera con la matriz confirmada.",
  "s": "Al cambiar cualquier dato de los registros, el sistema marca el paquete como Desactualizado con la fecha y el motivo, lo compara con la matriz de hoy y dice la fila y la casilla que cambi\u00f3, deja la matriz sin confirmar y no permite generar otro hasta confirmarla."
 },
 "D11": {
  "p": {
   "3": "Sin motivo no se importa porque una carga masiva cambia la matriz de una vez: debe quedar escrito por qu\u00e9 se hizo.",
   "5": "Entra la fila nueva y las anteriores se conservan; como la matriz cambi\u00f3 despu\u00e9s del arranque, la aprobaci\u00f3n de C-ARR se retira y la socia la decide otra vez."
  },
  "q": "Que cargar la matriz desde Excel no borre trabajo ni pase por encima del arranque que ya aprob\u00f3 la socia.",
  "r": "RN-PT-44: al importar se limpian los residuos de Excel. Compuerta C-ARR: el alcance del encargo lo aprueba el socio; si la matriz cambia despu\u00e9s, se aprueba de nuevo. Toda importaci\u00f3n deja su motivo en la bit\u00e1cora.",
  "s": "La importaci\u00f3n exige un motivo, agrega las filas nuevas sin borrar las que hab\u00eda, lo anota en la bit\u00e1cora con qui\u00e9n y por qu\u00e9, y si C-ARR ya estaba aprobada la deja para aprobar de nuevo."
 },
 "D12": {
  "p": {
   "2": "Pide confirmar porque quitar una fila no se deshace y puede cambiar si el cliente declara o documenta.",
   "3": "Solo ahora se quita: queda en la bit\u00e1cora con el tipo y el monto, y las obligaciones se vuelven a calcular."
  },
  "q": "Que una operaci\u00f3n no se quite de la matriz por un clic equivocado.",
  "r": "Cada operaci\u00f3n de la matriz define obligaciones (RN-PT-10 y 11) y es un registro del formato 1125: quitarla cambia la sujeci\u00f3n y el paquete.",
  "s": "Al pulsar quitar, el sistema muestra el tipo y el monto de la operaci\u00f3n y espera la confirmaci\u00f3n; confirmada, la quita, lo anota en la bit\u00e1cora, recalcula las obligaciones y deja sin valer el paquete y la confirmaci\u00f3n de la matriz si los hab\u00eda."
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
   "1": "Se abre el an\u00e1lisis porque la lista de comparables aceptados y rechazados vive all\u00ed, junto al rango que producen.",
   "2": "Rechazar abre el campo de motivo porque RN-PT-65 no permite excluir comparables sin justificaci\u00f3n; la exclusi\u00f3n arbitraria es el reparo m\u00e1s frecuente de la DIAN.",
   "3": "Al confirmar, el rango se recalcula con 9 valores y la mediana pasa a 6,80 porque el 14,00 % sali\u00f3 del conjunto; el motivo queda en la bit\u00e1cora."
  },
  "q": "Excluir un comparable que no es funcionalmente similar, dejando el motivo documentado, y ver que el rango se recalcula con los que quedan.",
  "r": "RN-PT-65 (rechazados con motivo; DUR 1.2.2.2.1.5 num. 4), RN-PT-67 (rec\u00e1lculo literal del rango) y RN-PT-81 (el cambio del rango desactualiza lo que lo usa).",
  "s": "Exige un motivo para rechazar, mueve el comparable a la lista de rechazados, recalcula el rango con 9 valores (la mediana baja a 6,80) y deja motivo y autor en la bit\u00e1cora para que la DIAN pueda ver por que se excluy\u00f3."
 },
 "E03": {
  "p": {
   "1": "El an\u00e1lisis de INDUSTRIAS MUESTRA abre con el chequeo en rojo porque el F-C3 todav\u00eda no tiene la justificaci\u00f3n del m\u00e9todo (RN-PT-61).",
   "2": "Se piden los 4 criterios porque el art. 260-3 exige elegir el m\u00e9todo m\u00e1s apropiado seg\u00fan hechos, informaci\u00f3n disponible, comparabilidad y ajustes; sin ellos la elecci\u00f3n es arbitraria.",
   "3": "Los motivos tipo se cargan de la biblioteca para ahorrar tiempo, pero el aviso pide revisarlos porque la decisi\u00f3n del m\u00e9todo es humana (RN-PT-60), no una plantilla.",
   "4": "El chequeo pasa a verde porque el F-C3 ya tiene justificaci\u00f3n y descartes de los otros m\u00e9todos (RN-PT-61) y todos los comparables tienen fuente.",
   "5": "El comparable se escribe en una ventana con nombre, valor, fuente y fecha de consulta; la fuente y la fecha no son obligatorias para guardar, pero s\u00ed para que el an\u00e1lisis quede completo.",
   "6": "El nombre es lo \u00fanico obligatorio junto con el valor; no puede repetir uno que ya est\u00e9 en la lista.",
   "7": "El an\u00e1lisis vuelve a quedar incompleto porque RN-PT-65 exige fuente y fecha de consulta en cada comparable aceptado: la celda dice \u00abFalta (RN-PT-65)\u00bb."
  },
  "q": "Dejar completo el an\u00e1lisis econ\u00f3mico justificando el m\u00e9todo elegido y asegurando que cada comparable tenga su fuente, para que sea defendible.",
  "r": "RN-PT-61 (justificaci\u00f3n con 4 criterios y descarte de los dem\u00e1s m\u00e9todos; art. 260-3 y DUR 1.2.2.2.1.5 num. 2) y RN-PT-65 (cada comparable con fuente y fecha de consulta).",
  "s": "Calcula solo el chequeo \"An\u00e1lisis econ\u00f3mico completo\" con dos condiciones: F-C3 completo (justificaci\u00f3n m\u00e1s descartes) y comparables con fuente y fecha; carga motivos tipo de la biblioteca para revisarlos, lo pone en verde al guardar y lo devuelve a incompleto si entra un comparable sin fuente. No es una compuerta: nadie lo aprueba, lo mide el sistema."
 },
 "E04": {
  "p": {
   "1": "Se abre el an\u00e1lisis porque el F-C3 (m\u00e9todo, parte analizada y PLI) vive all\u00ed; es el formulario interno que el cliente nunca ve (RN-PT-95).",
   "2": "Se bloquea porque falta la justificaci\u00f3n con los 4 criterios: RN-PT-61 impide guardar un F-C3 sin explicar por qu\u00e9 ese m\u00e9todo es el m\u00e1s apropiado.",
   "3": "Se bloquea otra vez porque RN-PT-61 tambi\u00e9n exige descartar cada m\u00e9todo no elegido (PC, PR, CA, PU); la DIAN ha objetado informes que solo justifican el elegido.",
   "4": "Los motivos tipo se cargan porque la biblioteca guarda razones est\u00e1ndar de descarte; el aviso pide revisarlos porque la decisi\u00f3n es de una persona (RN-PT-60).",
   "5": "Se guarda y el an\u00e1lisis econ\u00f3mico queda completo porque justificaci\u00f3n y descartes est\u00e1n completos y los comparables tienen fuente (RN-PT-61, RN-PT-65)."
  },
  "q": "Comprobar que el F-C3 no se guarda incompleto: ni vac\u00edo ni con el m\u00e9todo elegido sin descartar los dem\u00e1s, y que con todo completo el an\u00e1lisis econ\u00f3mico queda completo.",
  "r": "RN-PT-61: justificaci\u00f3n del m\u00e9todo con los 4 criterios y descarte de cada m\u00e9todo no elegido (art. 260-3, DUR 1.2.2.2.1.5 num. 2, sentencia del Consejo de Estado 28256).",
  "s": "Al guardar el F-C3 valida primero la justificaci\u00f3n y luego los descartes de PC, PR, CA y PU; cada ausencia bloquea con su motivo. Ofrece los motivos tipo de la biblioteca para revisarlos y, con todo completo, guarda y deja completo el chequeo del an\u00e1lisis econ\u00f3mico."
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
   "1": "Se abre la matriz para ver el punto de partida: el paquete de la declaraci\u00f3n est\u00e1 Generado, al d\u00eda con los datos.",
   "2": "Se va al an\u00e1lisis porque el rango es un dato can\u00f3nico alimentado por los comparables; cambiarlo afecta el documento y la declaraci\u00f3n.",
   "3": "Rechazar pide motivo porque RN-PT-65 no permite excluir comparables sin una justificaci\u00f3n que la DIAN pueda leer.",
   "4": "Al confirmar, el aviso RN-PT-81 marca 3 secciones y el paquete DI como Desactualizados porque todos citan el rango que acaba de cambiar; nadie emite con cifras viejas.",
   "5": "El Documento muestra las secciones Desactualizadas para que el documentador las regenere; el documento sale de Candidato hasta que vuelvan a aprobarse."
  },
  "q": "Ver que un cambio en el rango no deja entregables viejos como si estuvieran vigentes: secciones y paquete de la declaraci\u00f3n quedan marcados Desactualizados.",
  "r": "RN-PT-81: el cambio de un dato can\u00f3nico pasa a Desactualizado los nodos y entregables que lo usan (resumen, 3.10, cap\u00edtulo 4, paquete DI); RN-PT-80 (fuente \u00fanica de cifras).",
  "s": "Tras generar el paquete, al rechazar un comparable recalcula el rango y, como cambi\u00f3 el dato can\u00f3nico, marca Desactualizadas las tres secciones que lo citan y el paquete DI, saca el documento de Candidato y deja el motivo en la bit\u00e1cora."
 },
 "E10": {
  "p": {
   "10": "El comparable entra aceptado, con fuente y fecha, y el rango se vuelve a calcular con uno m\u00e1s.",
   "5": "No entra porque el nombre ya est\u00e1 en la lista: dos filas del mismo comparable pesar\u00edan doble en el rango.",
   "7": "Con los valores por a\u00f1o el sistema deja el promedio: 4,1 y 4,3 dan 4,2."
  },
  "q": "Que la lista de comparables no tenga repetidos y que cada uno quede con su valor, su fuente y su fecha de consulta.",
  "r": "RN-PT-65: cada comparable lleva fuente y fecha de consulta. El rango intercuartil se calcula sobre los aceptados (DUR 1625 de 2016, art. 1.2.2.2.4.5).",
  "s": "La ventana \u00abNuevo comparable\u00bb exige nombre y valor, rechaza un nombre que ya est\u00e1 en la lista, admite el valor directo o por a\u00f1o (deja el promedio), no acepta una fecha de consulta futura, anota el alta en la bit\u00e1cora y recalcula el rango."
 },
 "F01": {
  "p": {
   "1": "El programador lista las programaciones por encargo y obligaci\u00f3n con su fecha de disparo, calculada desde el vencimiento legal de cada una.",
   "2": "Se filtran las que esperan porque solo esas puede disparar el proceso diario; las ya disparadas o pausadas no se repiten.",
   "3": "Al adelantar 10 d\u00edas el proceso diario encuentra cinco programaciones DI cuya fecha (60 d\u00edas antes del vencimiento de septiembre) ya lleg\u00f3 y las dispara.",
   "4": "Se cierra el reloj porque el adelanto simulado ya hizo correr el proceso diario; el estado nuevo queda guardado en la maqueta.",
   "5": "Las tarjetas nuevas aparecen porque cada disparo crea una tarea en el tablero del encargo, en la etapa inicial de su flujo."
  },
  "q": "Que los flujos de cada obligaci\u00f3n arranquen solos con la anticipaci\u00f3n configurada, sin que nadie tenga que acordarse de crear las tareas.",
  "r": "RN-PT-20 (vencimiento por \u00faltimo d\u00edgito del NIT), RN-PT-24 (recordatorios configurables) y pr\u00e1ctica de la firma: cada obligaci\u00f3n tiene una programaci\u00f3n con d\u00edas de anticipaci\u00f3n que el proceso diario eval\u00faa.",
  "s": "El proceso diario corre cada d\u00eda, compara la fecha con el vencimiento menos los d\u00edas antes de cada programaci\u00f3n en espera y dispara las que llegaron: crea la tarea en el tablero, pasa la programaci\u00f3n a Disparada y lo anota en la bit\u00e1cora."
 },
 "F02": {
  "p": {
   "1": "El programador muestra la programaci\u00f3n del pa\u00eds por pa\u00eds de EMPRESA DEMO con 45 d\u00edas antes del 09/09/2026: como solo notifica, su fecha es la de la declaraci\u00f3n informativa, en la que viaja.",
   "2": "Se abre la programaci\u00f3n porque los d\u00edas antes y el estado (activa o pausada) se editan programaci\u00f3n por programaci\u00f3n.",
   "3": "El sistema recalcula el 21/07/2026 porque resta 50 d\u00edas al vencimiento del 09/09/2026; la fecha no se escribe, se calcula.",
   "4": "Se reabre para usar la acci\u00f3n manual; la programaci\u00f3n sigue en espera porque la fecha nueva de disparo a\u00fan no lleg\u00f3.",
   "5": "Disparar ahora ejecuta el flujo sin esperar al proceso diario: crea la tarea T-PT-0028 en el tablero y la programaci\u00f3n pasa a Disparada."
  },
  "q": "Ajustar la anticipaci\u00f3n de una programaci\u00f3n y, cuando haga falta, disparar el flujo de inmediato sin esperar al proceso diario diario.",
  "r": "Res. 227 art. 1.6.4.5 (la notificaci\u00f3n del pa\u00eds por pa\u00eds va con la declaraci\u00f3n informativa) y RN-PT-24: los d\u00edas de anticipaci\u00f3n son par\u00e1metro configurable por programaci\u00f3n; el disparo manual es regla de la maqueta.",
  "s": "El sistema recalcula la fecha de disparo como vencimiento menos los d\u00edas indicados, la guarda y, con Disparar ahora, ejecuta el flujo FLW-PT-CBC creando la tarea en el tablero y marcando la programaci\u00f3n como Disparada."
 },
 "F03": {
  "p": {
   "1": "El tablero muestra las tareas por etapa del flujo; las columnas son las etapas y pasar de una a otra exige cumplir la compuerta de salida.",
   "2": "Se rechaza porque C-ARR exige los formularios enviados y aceptados (RN-PT-40); el arrastre en el tablero no puede saltarse la regla del flujo."
  },
  "q": "Impedir que una tarea avance a An\u00e1lisis arrastrandola en el tablero cuando el cliente todav\u00eda no ha enviado los formularios.",
  "r": "RN-PT-40 y compuerta C-ARR: ning\u00fan encargo pasa a an\u00e1lisis sin los formularios que aplican aceptados o declarados como brecha, y con la aprobaci\u00f3n del socio.",
  "s": "El tablero consulta la compuerta del flujo antes de mover la tarjeta; como faltan F1 a F6, rechaza el movimiento, deja la tarjeta en su columna y escribe el intento en la bit\u00e1cora con el motivo."
 },
 "F04": {
  "p": {
   "1": "El programador es el punto de partida porque de all\u00ed nacen las tareas de cada obligaci\u00f3n del encargo.",
   "2": "Se abre la programaci\u00f3n CbC porque es la que se va a disparar a mano para ver la tarea que crea.",
   "3": "El disparo crea la tarea porque el flujo FLW-PT-CBC empieza con una actividad que el sistema materializa como tarjeta en el tablero.",
   "4": "La tarjeta aparece en el tablero del sistema porque las tareas de PT son tareas comunes de ECOREX (Administrar actividades), no un m\u00f3dulo aparte.",
   "5": "El modal muestra el diagrama con la etapa actual porque la tarea carga la instancia del flujo BPMN y marca en que nodo va.",
   "6": "Aplicaciones muestra el F6 (FORX-206) porque el flujo CbC lo vincula como formulario del paso; es el mismo cat\u00e1logo del constructor.",
   "7": "El formulario se abre en la ficha del encargo porque all\u00ed viven la revisi\u00f3n campo por campo y las versiones; si la tarea guardara sus propias respuestas habr\u00eda dos copias y una quedar\u00eda sin revisar."
  },
  "q": "Ver que la tarea que crea el flujo vive en el tablero general del sistema, con su diagrama BPMN y su formulario del constructor, y que ese formulario se llena en el encargo.",
  "r": "Regla del producto ECOREX: tarea es igual a actividad; el flujo BPMN y el formulario (FORX-206) se configuran sin c\u00f3digo y se vinculan a la tarea (nota 11, mapeo a ECOREX).",
  "s": "Al disparar, el sistema crea la tarea en el tablero PT (Precios de Transferencia), le asocia el flujo FLW-PT-CBC con la etapa actual y muestra el F6 (FORX-206) en la pesta\u00f1a Aplicaciones como un enlace a la ficha del encargo: la tarea no guarda respuestas propias."
 },
 "F05": {
  "p": {
   "1": "El tablero es el acceso a la tarea; la prueba usa otra v\u00eda de avance para demostrar que la regla es una sola.",
   "2": "Se abre la tarjeta porque el modal ofrece un selector de Avance que tambi\u00e9n permite cambiar de etapa.",
   "3": "Se rechaza con el mismo motivo porque la compuerta C-ARR est\u00e1 en el flujo (RN-PT-40): da igual arrastrar o elegir en el selector."
  },
  "q": "Confirmar que cambiar el avance desde el modal de la tarea respeta la misma compuerta que el arrastre en el tablero.",
  "r": "RN-PT-40 y compuerta C-ARR: la regla vive en el flujo y no en la pantalla, as\u00ed que cualquier v\u00eda de avance la consulta antes de mover.",
  "s": "El selector de Avance del modal llama a la misma validaci\u00f3n del flujo; como faltan los formularios del cliente, el sistema rechaza el cambio, la tarjeta no se mueve y el intento queda en la bit\u00e1cora."
 },
 "F06": {
  "p": {
   "1": "Flujos del proceso lista los flujos BPMN del tenant, entre ellos FLW-PT-IL, porque el proceso se configura sin c\u00f3digo.",
   "2": "El dise\u00f1ador abre el diagrama porque all\u00ed se ven nodos, cargos y reglas de salida tal como el motor los ejecuta.",
   "3": "El panel muestra tipo Aprobaci\u00f3n, cargo T-SOC y salidas Aprobado o Devuelto porque as\u00ed se modela una compuerta: una decisi\u00f3n humana que enruta el flujo."
  },
  "q": "Entender en el dise\u00f1ador de flujos como est\u00e1 configurada la compuerta C-ARR: quien la aprueba y hacia donde sale cada decisi\u00f3n.",
  "r": "Nota 10 del requerimiento: cada compuerta es un gateway BPMN que solo aprueba el rol indicado (C-ARR, el socio) y enruta Aprobado o Devuelto; el rechazo reactiva el paso previo.",
  "s": "El dise\u00f1ador BPMN (m\u00f3dulo 000291) muestra el nodo C-ARR como actividad de tipo Aprobaci\u00f3n con cargo T-SOC y dos reglas de salida: Aprobado hacia el an\u00e1lisis y Devuelto hacia Solicitar insumos."
 },
 "F07": {
  "p": {
   "1": "Formularios muestra el cat\u00e1logo porque los ocho formularios de PT viven en el constructor del sistema con su c\u00f3digo FORX.",
   "2": "Se abre el F4 porque es el formulario de financiamiento donde el cliente declara la tasa del pr\u00e9stamo principal (bloque 2).",
   "3": "Se selecciona Tasa pactada porque es el campo con el error real de escala que el requerimiento documenta como evidencia.",
   "4": "Reglas muestra la condici\u00f3n (visible si hay pr\u00e9stamos) y la validaci\u00f3n RN-PT-51 porque el motor las eval\u00faa al escribir; cambiar la regla no exige programar."
  },
  "q": "Ver en el constructor de formularios que la regla de la tasa del pr\u00e9stamo est\u00e1 configurada en el campo, no escrita en c\u00f3digo.",
  "r": "RN-PT-51: una tasa fuera de rango razonable (mayor que 100 o menor que 0,001 por ciento) alerta posible error de escala x1.000; los campos condicionales y validaciones se configuran (RF-FRM).",
  "s": "El constructor (motor EAV, m\u00f3dulo 000131) muestra el F4 con el campo Tasa pactada, su condici\u00f3n de visibilidad (si hay pr\u00e9stamos con vinculados) y la validaci\u00f3n RN-PT-51 en la pesta\u00f1a Reglas, editable sin programar."
 },
 "G01": {
  "p": {
   "1": "Se abre el encargo porque los hallazgos se registran dentro del expediente al que pertenecen; la revisora necesita ver su estado y las evidencias disponibles.",
   "2": "Aparece el formulario del hallazgo porque Calidad es el \u00fanico rol que registra hallazgos, con severidad, tipo y evidencia obligatorios desde el inicio.",
   "3": "Se rechaza el guardado porque RN-PT-91 exige que todo hallazgo apunte a una evidencia RI-nn del expediente; sin ella nadie podr\u00eda verificarlo despu\u00e9s.",
   "4": "El tipo AL-DI clasifica el hallazgo como una diferencia entre el informe local y la declaraci\u00f3n informativa; ese tipo luego alimenta la mejora continua (RN-PT-94).",
   "5": "La capa (C2) dice en qu\u00e9 parte de la revisi\u00f3n de calidad se encontr\u00f3 el error. Es obligatoria porque el c\u00f3digo del hallazgo se arma con ella: este ser\u00e1 el C2-1.",
   "6": "Con la evidencia RI-07 el hallazgo se guarda con su c\u00f3digo C2-1 y queda abierto. El sem\u00e1foro del encargo no cambia: sale de la holgura y de los pendientes del cliente, y los hallazgos de calidad todav\u00eda no cuentan."
  },
  "q": "Registrar un hallazgo de calidad sobre el encargo de modo que quede amarrado a una evidencia del expediente, con su c\u00f3digo.",
  "r": "RN-PT-91: un hallazgo sin referencia de evidencia RI-nn no se guarda. Sem\u00e1foro del encargo: holgura y pendientes del cliente; los hallazgos de calidad todav\u00eda no cuentan (lo dice la leyenda de la cartera).",
  "s": "El sistema exige severidad, capa, tipo y una evidencia RI-nn antes de guardar el hallazgo y le arma el c\u00f3digo con la capa. El sem\u00e1foro del encargo queda igual: no mira los hallazgos."
 },
 "G02": {
  "p": {
   "1": "Diego abre el encargo y no encuentra el bot\u00f3n de aprobar: la compuerta C-EMI solo se le ofrece a quien la decide, el socio del encargo o su suplente vigente.",
   "2": "Se rechaza porque RN-PT-93 reserva la compuerta C-EMI a un socio distinto del documentador: quien redacta el informe no puede aprobar su propio trabajo. Aunque la petici\u00f3n llegue sin pasar por la pantalla, el sistema la niega.",
   "3": "El cambio de usuario simula el relevo real entre roles; la bit\u00e1cora registra quien act\u00faa en cada paso para probar la segregaci\u00f3n de funciones.",
   "4": "La socia abre la pesta\u00f1a Emisi\u00f3n y entregables porque all\u00ed est\u00e1 la compuerta C-EMI, con lo que falta para emitir.",
   "5": "La socia es el rol correcto, pero el bot\u00f3n queda apagado porque RN-PT-92 marca rojo cualquier hallazgo A abierto y la firma no emite en rojo; la lista \u00abPara emitir falta\u00bb lo dice.",
   "6": "Los hallazgos y las rondas de revisi\u00f3n viven en la pesta\u00f1a Calidad de la ficha, igual que en el sistema real.",
   "7": "Se rechaza porque solo Calidad cierra hallazgos (control interno de la firma): la socia no puede levantar el bloqueo que la revisi\u00f3n independiente impuso.",
   "8": "Vuelve el documentador porque corregir el fondo del hallazgo es tarea de elaboraci\u00f3n, no de la socia ni de la revisora de calidad.",
   "9": "Se abre la matriz porque el hallazgo AL-DI se\u00f1ala que la declaraci\u00f3n informativa difiere del informe; la DI se corrige en la matriz de operaciones.",
   "10": "Se corrige el m\u00e9todo de la fila 2 porque el cotejo exige el mismo m\u00e9todo en la matriz 1125 y en el informe local (R1125-15, RN-PT-87).",
   "11": "Al cambiar el m\u00e9todo la matriz qued\u00f3 sin confirmar y el paquete n.\u00ba 1 dej\u00f3 de valer: se confirma de nuevo antes de generar otro.",
   "12": "La ventana propone el n\u00famero que sigue a los ya generados para el cliente: un n\u00famero de env\u00edo no se repite.",
   "13": "El paquete nuevo reemplaza al anterior, que queda en la lista como desactualizado con el motivo.",
   "14": "Se va a An\u00e1lisis porque el cambio de m\u00e9todo debe quedar justificado en el F-C3, el formulario interno donde una persona decide el m\u00e9todo (RN-PT-60).",
   "15": "La justificaci\u00f3n es obligatoria porque RN-PT-61 exige explicar el m\u00e9todo elegido con los cuatro criterios de comparabilidad del art\u00edculo 260-3 del ET.",
   "16": "El sistema carga motivos tipo de la biblioteca porque RN-PT-61 tambi\u00e9n exige descartar cada m\u00e9todo no elegido; la IA no decide: la persona revisa y elige.",
   "17": "El F-C3 se guarda y el an\u00e1lisis econ\u00f3mico queda completo porque ya hay m\u00e9todo justificado, descartes y comparables con fuente, que es lo que mide ese chequeo.",
   "18": "Se va a Documento porque el cambio en la DI y en el F-C3 obliga a verificar de nuevo la coherencia del informe antes de la emisi\u00f3n.",
   "19": "La verificaci\u00f3n cruzada pasa porque ya no hay diferencias AL-DI ni marcas pendientes (RN-PT-86 y 87); el documento vuelve al estado Candidato.",
   "20": "Entra Calidad porque el hallazgo sigue abierto aunque la causa este corregida: solo la revisora puede constatar la correcci\u00f3n y cerrarlo.",
   "21": "Carla abre el encargo para ver el hallazgo A que ella registro y la evidencia nueva que la correcci\u00f3n dej\u00f3 en el expediente.",
   "22": "Aparece el formulario de cierre porque cerrar exige describir la correcci\u00f3n y elegir una evidencia RI-nn; no basta un clic para cerrar.",
   "23": "Se escribe la evidencia porque la pr\u00e1ctica de la firma exige dejar constancia verificable de como se corrigi\u00f3, para la trazabilidad del expediente.",
   "24": "Con la evidencia RI-02 el hallazgo se cierra y RN-PT-92 recalcula el sem\u00e1foro: sin hallazgos A ni B abiertos queda en verde.",
   "25": "La ronda pide la conclusi\u00f3n porque el informe de revisi\u00f3n tiene que decir, en palabras de Calidad, qu\u00e9 encontr\u00f3: el sem\u00e1foro solo no lo explica.",
   "26": "Calidad emite el informe de revisi\u00f3n porque cerrar el hallazgo no basta: la emisi\u00f3n exige una revisi\u00f3n de calidad vigente, con su informe y su matriz de hallazgos en el expediente. Al cerrar el hallazgo cambi\u00f3 el estado de la revisi\u00f3n y por eso hay que emitirla.",
   "27": "Vuelve la socia porque, cerrado el hallazgo y con el documento en Candidato, ya se cumplen las condiciones de la compuerta C-EMI.",
   "28": "La socia vuelve a Emisi\u00f3n y entregables para confirmar que ya no falta nada (sem\u00e1foro verde, cero residuos, documento en Candidato) antes de aprobar.",
   "29": "C-EMI se aprueba porque se cumplen todas sus condiciones: socia distinta del documentador, sin hallazgos A, sin residuos y documento en Candidato."
  },
  "q": "Lograr que la emisi\u00f3n del informe de SERVICIOS PRUEBA se apruebe solo cuando la persona correcta lo haga y el hallazgo A este cerrado con evidencia.",
  "r": "RN-PT-93 (C-EMI la aprueba un socio distinto del documentador), RN-PT-92 (A abierto es rojo), RN-PT-87 (cotejo AL-DI), RN-PT-61 (justificaci\u00f3n del m\u00e9todo) y la compuerta C-EMI.",
  "s": "El sistema bloquea la aprobaci\u00f3n de C-EMI a quien no es socio y a la socia mientras haya un hallazgo A abierto; obliga a corregir la causa en la matriz, reverificar el documento y que Calidad cierre con evidencia y emita su informe de revisi\u00f3n antes de aprobar. Como la correcci\u00f3n cambia la matriz, tambi\u00e9n exige regenerar el paquete 1125 antes de aprobar."
 },
 "G03": {
  "p": {
   "2": "C-EMI se aprueba porque el documento est\u00e1 en Candidato, no hay hallazgos A ni residuos, el paquete est\u00e1 al d\u00eda y la socia no es la documentadora (RN-PT-93).",
   "5": "Antes de publicar, la ventana dice a qui\u00e9n le llega el aviso y la lista exacta de archivos: la versi\u00f3n queda inmutable, as\u00ed que se confirma a la vista.",
   "6": "Publica el gerente porque es quien entrega al cliente; la versi\u00f3n queda inmutable para que lo que se presente sea exactamente lo que la socia aprob\u00f3.",
   "8": "El paso 3 se abre al cliente porque ya hay versi\u00f3n publicada: antes no hab\u00eda nada que presentar.",
   "9": "La ventana dice de qu\u00e9 formulario se copian los datos porque el acuse solo sirve si corresponde a esa obligaci\u00f3n.",
   "10": "Se pide el archivo porque el acuse es el soporte de la presentaci\u00f3n: un n\u00famero suelto no prueba nada ante la DIAN.",
   "12": "El NIT y el a\u00f1o se copian tal como salen en el acuse: el sistema no lee el archivo, compara lo que la persona escribe con la obligaci\u00f3n (admite el NIT con su d\u00edgito de verificaci\u00f3n).",
   "14": "La fecha de presentaci\u00f3n se toma del acuse porque el plazo se mide con el d\u00eda en que el cliente present\u00f3, no con el d\u00eda en que lo carg\u00f3.",
   "15": "La DI queda Presentada, con el acuse en el expediente y ligada a la versi\u00f3n 1; el encargo sigue abierto porque faltan los acuses de las otras obligaciones."
  },
  "q": "Cerrar el ciclo del encargo con cada quien haciendo lo suyo: la socia aprueba, el gerente publica y el cliente presenta ante la DIAN y deja el acuse.",
  "r": "Compuerta C-EMI (RN-PT-93); P-14: el gerente publica la versi\u00f3n; la presentaci\u00f3n ante la DIAN la hace el contribuyente con su firma electr\u00f3nica, no la firma asesora; cada obligaci\u00f3n se sigue por separado (Concepto DIAN 4026/2026).",
  "s": "El sistema deja aprobar C-EMI porque todo est\u00e1 en orden, publica una versi\u00f3n inmutable para el cliente y solo cambia la DI a Presentada cuando el cliente carga el acuse con su archivo, n\u00famero y fecha; lo liga a la versi\u00f3n publicada y guarda el archivo en el expediente."
 },
 "G04": {
  "p": {
   "1": "El encargo aparece vencido porque el reloj de la maqueta paso el 10/09 y el sistema calcula el vencimiento por el \u00faltimo d\u00edgito del NIT (RN-PT-20).",
   "2": "C-EMI se aprueba igual porque el vencimiento no impide emitir: presentar tarde cuesta una sanci\u00f3n, pero no presentar cuesta mucho m\u00e1s (260-11 B5).",
   "5": "Antes de publicar, la ventana dice a qui\u00e9n le llega el aviso y la lista exacta de archivos: la versi\u00f3n queda inmutable, as\u00ed que se confirma a la vista.",
   "6": "El gerente publica aunque el plazo ya pas\u00f3 porque sin versi\u00f3n publicada el cliente no tiene qu\u00e9 presentar.",
   "8": "El cliente entra a su paso 3 porque presentar y cargar el acuse es tarea suya, tambi\u00e9n cuando va tarde.",
   "12": "El NIT y el a\u00f1o se copian tal como salen en el acuse: el sistema no lee el archivo, compara lo que la persona escribe con la obligaci\u00f3n (admite el NIT con su d\u00edgito de verificaci\u00f3n).",
   "15": "Queda EXTEMPOR\u00c1NEA porque la fecha del acuse (25/09) es posterior al vencimiento legal (10/09); la bit\u00e1cora lo deja escrito y la firma lo ve.",
   "17": "Se vuelve al encargo porque la firma debe mostrar al socio la exposici\u00f3n econ\u00f3mica del retraso, aunque la sanci\u00f3n la liquide el contribuyente ante la DIAN.",
   "18": "La calculadora vive en el Resumen, plegada: es una estimaci\u00f3n de apoyo, no un paso del encargo, y por eso no ocupa una pesta\u00f1a.",
   "19": "Con la fecha real de presentaci\u00f3n la calculadora cuenta los d\u00edas h\u00e1biles de retraso: m\u00e1s de 5, as\u00ed que aplica el 0,1 % por mes o fracci\u00f3n sobre las operaciones (los pr\u00e9stamos por su principal), con su tope. Presentar tarde no tiene reducci\u00f3n: por eso no aparece la pregunta de subsanar."
  },
  "q": "Registrar una presentaci\u00f3n tard\u00eda y conocer cu\u00e1nto costar\u00eda la sanci\u00f3n por extemporaneidad antes de que la DIAN la liquide.",
  "r": "Art\u00edculo 260-11 del ET, literal B num. 1: extemporaneidad de la declaraci\u00f3n informativa; hasta 5 d\u00edas h\u00e1biles 0,02 % con tope 313 UVT, despu\u00e9s 0,1 % por mes o fracci\u00f3n con topes. Sanci\u00f3n m\u00ednima de 10 UVT (art. 639). Las tarifas y topes salen de los par\u00e1metros del a\u00f1o.",
  "s": "El sistema toma la fecha de presentaci\u00f3n del acuse que carga el cliente, la compara con el vencimiento, marca EXTEMPOR\u00c1NEA en la bit\u00e1cora y, en la Calculadora de exposici\u00f3n del Resumen, estima la sanci\u00f3n con base, retraso en d\u00edas h\u00e1biles, tarifa y tope de los par\u00e1metros del a\u00f1o."
 },
 "G05": {
  "p": {
   "1": "El panel muestra protocolo, insumos, plantilla y normas porque cada nodo del \u00e1rbol trae su ficha de construcci\u00f3n de la biblioteca anclada al encargo (RN-PT-04).",
   "10": "Aceptar lo pasa a En revisi\u00f3n porque el documentador asume la autor\u00eda del texto; la marca sigue pendiente y debe resolverse aparte.",
   "11": "No se aprueba porque RN-PT-82 proh\u00edbe aprobar una secci\u00f3n con marcas [[validaci\u00f3n]] abiertas: una cifra sin fuente no entra al informe.",
   "12": "Validar la cifra abre dos campos vac\u00edos, el dato y el soporte, porque quien valida debe leer el n\u00famero en el documento; un valor precargado se aceptar\u00eda sin mirar.",
   "13": "El dato se escribe tal como lo respalda el soporte porque es el que queda en el texto del informe.",
   "14": "Sin soporte no se valida porque RN-PT-82 proh\u00edbe cifras sin fuente: la marca solo se cierra con un RI del expediente.",
   "15": "El soporte se elige del expediente del encargo porque toda cifra del informe debe poder rastrearse a un archivo recibido (RI-nn).",
   "16": "La marca desaparece y la cifra queda con su RI al lado porque as\u00ed cualquier revisor ve de d\u00f3nde sali\u00f3.",
   "17": "La secci\u00f3n se aprueba porque ya no tiene marcas de validaci\u00f3n abiertas (RN-PT-82); el avance sube por el peso de la secci\u00f3n.",
   "2": "Se bloquea porque RN-PT-85 impide redactar un nodo sin su insumo: el resumen ejecutivo depende del F-C3, que trae m\u00e9todo, rango y conclusi\u00f3n.",
   "3": "Se va a An\u00e1lisis porque el insumo que falta, el F-C3, se diligencia all\u00ed: es el formulario interno del an\u00e1lisis econ\u00f3mico que el cliente no ve.",
   "4": "La justificaci\u00f3n del m\u00e9todo es obligatoria porque RN-PT-61 exige los cuatro criterios del art\u00edculo 260-3; sin ella el F-C3 no se guarda.",
   "5": "El sistema propone motivos tipo de la biblioteca porque hay que descartar cada m\u00e9todo no elegido (RN-PT-61); la IA no decide: decide la persona (RN-PT-60).",
   "6": "El F-C3 se guarda y el an\u00e1lisis econ\u00f3mico queda completo porque ya hay m\u00e9todo justificado, descartes y comparables con fuente; el resumen ejecutivo ya tiene su insumo.",
   "7": "Se vuelve a Documento porque la redacci\u00f3n continua en el \u00e1rbol de secciones, ahora con el F-C3 disponible como insumo para el resumen ejecutivo.",
   "8": "Se elige el 2.2 (negocio) porque su insumo, el F1 aceptado, ya est\u00e1 listo; cada secci\u00f3n se redacta cuando sus insumos est\u00e1n completos.",
   "9": "El texto queda como Borrador de IA porque RN-PT-84 exige aceptaci\u00f3n humana; la cifra que no est\u00e1 en la HDC sale con marca [[validaci\u00f3n]] (RN-PT-82)."
  },
  "q": "Redactar una secci\u00f3n del informe local con ayuda de la IA sin que entre al documento ninguna cifra sin fuente y sin saltarse los insumos.",
  "r": "RN-PT-85 (un nodo no se redacta sin su insumo), RN-PT-84 (todo texto de IA es borrador hasta que una persona lo acepta) y RN-PT-82 (ninguna cifra sin fuente: marca [[validaci\u00f3n]]).",
  "s": "El sistema abre el panel con protocolo e insumos, bloquea redactar el resumen ejecutivo sin F-C3, genera el borrador del 2.2 marcando la cifra sin fuente, impide aprobar con marcas y, resuelta la fuente, aprueba y sube el avance por peso."
 },
 "G06": {
  "p": {
   "1": "Se abre la matriz porque es la fuente de la declaraci\u00f3n informativa (formato 1125); all\u00ed vive el m\u00e9todo por operaci\u00f3n que la DI va a reportar.",
   "2": "Cambiar la fila 2 a CA deja la DI distinta del informe (TU): as\u00ed se reproduce el error t\u00edpico de transcripci\u00f3n que el cotejo debe atrapar.",
   "3": "Se va a Documento porque la verificaci\u00f3n cruzada es una acci\u00f3n del documento: revisa el informe contra la HDC y contra la matriz de la DI.",
   "4": "Se crea el hallazgo A y se niega Candidato porque RN-PT-87 exige que informe y DI coincidan; una diferencia de m\u00e9todo es inconsistencia sancionable (260-11 B2).",
   "5": "El resumen muestra el hallazgo A autom\u00e1tico; el reporte de cotejo qued\u00f3 en el expediente como evidencia RI-08. El sem\u00e1foro no cambia: no cuenta hallazgos."
  },
  "q": "Detectar antes de emitir que la declaraci\u00f3n informativa y el informe local dicen m\u00e9todos distintos para la misma operaci\u00f3n con vinculados.",
  "r": "RN-PT-87 (cotejo del informe local con la declaraci\u00f3n; bloquea C-EMI si hay A), R1125-15 (cada registro documentado coincide con el informe) y RN-PT-86 (verificaci\u00f3n cruzada antes de Candidato).",
  "s": "Al correr la verificaci\u00f3n cruzada el sistema compara m\u00e9todo, indicador, rango, monto del tipo analizado, tipo de vinculaci\u00f3n y deducibilidad de la matriz contra lo que el informe dice; si hay diferencia deja un reporte de cotejo en el expediente, abre un hallazgo A autom\u00e1tico y niega Candidato."
 },
 "G07": {
  "p": {
   "1": "Se abre el documento porque el 2.5 es la \u00fanica secci\u00f3n pendiente; el \u00e1rbol muestra que todas las dem\u00e1s ya est\u00e1n aprobadas.",
   "10": "Se abre el documento para localizar la secci\u00f3n donde qued\u00f3 el residuo y corregirla all\u00ed.",
   "11": "Se elige el 2.5 porque el aviso de residuos nombra esa secci\u00f3n.",
   "12": "El sistema retira el residuo y lo registra porque toda correcci\u00f3n de texto queda en la bit\u00e1cora con qui\u00e9n y cu\u00e1ndo.",
   "13": "Ahora s\u00ed se aprueba porque el texto qued\u00f3 limpio; el avance llega a 100 % porque todas las secciones est\u00e1n aprobadas.",
   "14": "La verificaci\u00f3n pasa porque hay cero residuos, cero marcas y el cotejo con la declaraci\u00f3n est\u00e1 limpio (RN-PT-86, 87 y 88); el documento queda en Candidato.",
   "2": "Se elige el 2.5 (funciones, activos y riesgos) porque sus insumos, el F1 y el F2 aceptados, ya est\u00e1n completos y la secci\u00f3n puede redactarse.",
   "3": "El texto queda como Borrador de IA porque RN-PT-84 exige que una persona lo acepte; el borrador arrastra una referencia interna al cuestionario del cliente y el sistema la se\u00f1ala como residuo.",
   "4": "Aceptar lo pasa a En revisi\u00f3n porque el documentador toma la autor\u00eda; aceptar no limpia el texto.",
   "5": "La secci\u00f3n no se aprueba porque RN-PT-88 no deja aprobar un texto con c\u00f3digos internos tipo F3.1: sigue En revisi\u00f3n y el aviso dice cu\u00e1ntos residuos tiene.",
   "6": "Entra la socia para mostrar que el bloqueo no depende del rol: la compuerta C-EMI lee el estado del documento, no qui\u00e9n la pulsa.",
   "7": "La socia abre la pesta\u00f1a Emisi\u00f3n y entregables porque la aprobaci\u00f3n se intenta all\u00ed, donde la compuerta lista lo que la detiene.",
   "8": "C-EMI se bloquea porque RN-PT-88 impide emitir con residuos: un c\u00f3digo interno en el informe que llega a la DIAN desacredita el trabajo de la firma.",
   "9": "Vuelve el documentador porque limpiar el texto es tarea de elaboraci\u00f3n; la socia no edita las secciones del informe."
  },
  "q": "Terminar la \u00faltima secci\u00f3n del informe y llevar el documento a Candidato sin que quede ning\u00fan c\u00f3digo interno o residuo del trabajo en el texto.",
  "r": "RN-PT-88: un residuo (nombres de otros clientes, resaltados, c\u00f3digos internos tipo F3.1, notas) no deja aprobar la secci\u00f3n, impide Candidato y bloquea C-EMI. RN-PT-84 para el borrador de la IA.",
  "s": "El sistema redacta el 2.5 con IA y se\u00f1ala el residuo F3.1; no deja aprobar la secci\u00f3n ni le deja a la socia aprobar la emisi\u00f3n. Retirado el residuo, la secci\u00f3n se aprueba, el avance llega a 100 % y la verificaci\u00f3n deja el documento en Candidato."
 },
 "G08": {
  "p": {
   "1": "El encargo tiene un hallazgo B abierto. Su sem\u00e1foro no lo refleja: sale de la holgura y de los pendientes del cliente.",
   "2": "Se rechaza porque solo Calidad cierra hallazgos: el gerente que dirige el encargo no puede levantar las observaciones de la revisi\u00f3n independiente.",
   "3": "Entra Carla porque ella es la revisora de calidad del encargo, el \u00fanico rol con permiso para cerrar hallazgos.",
   "4": "Carla abre el encargo para ver el hallazgo B abierto y la evidencia de la correcci\u00f3n disponible en el expediente.",
   "5": "Aparece el formulario de cierre porque cerrar pide descripci\u00f3n de la correcci\u00f3n y una evidencia RI-nn, igual que el registro del hallazgo.",
   "6": "Se bloquea porque cerrar sin evidencia dejar\u00eda un hallazgo resuelto sin prueba; la pr\u00e1ctica de la firma exige constancia verificable de la correcci\u00f3n.",
   "7": "Se escribe la evidencia para que quien audite el expediente entienda que se corrigi\u00f3 y donde est\u00e1 el soporte de la correcci\u00f3n.",
   "8": "Con la evidencia RI-06 el hallazgo se cierra. El sem\u00e1foro queda como estaba: los hallazgos de calidad todav\u00eda no cuentan.",
   "9": "Se registra otro hallazgo para ver que tampoco uno nuevo mueve el sem\u00e1foro del encargo.",
   "10": "La severidad C es menor (forma o estilo): no afecta el fondo t\u00e9cnico del informe.",
   "11": "El tipo Formato clasifica el hallazgo para la bit\u00e1cora de mejora continua; los tipos repetidos en tres encargos disparan la alerta RN-PT-94.",
   "12": "La evidencia RI-01 es obligatoria incluso para una C porque RN-PT-91 no distingue severidades: ning\u00fan hallazgo se guarda sin RI-nn.",
   "13": "La capa C5 se elige porque sin capa el hallazgo no recibe c\u00f3digo, sea cual sea su severidad.",
   "14": "El hallazgo C se guarda y el sem\u00e1foro sigue igual: ning\u00fan hallazgo lo cambia."
  },
  "q": "Cerrar un hallazgo de calidad con la persona y la evidencia correctas, y comprobar que el sem\u00e1foro del encargo no depende de los hallazgos.",
  "r": "Pr\u00e1ctica de la firma: solo Calidad cierra hallazgos y con evidencia RI-nn de la correcci\u00f3n. Sem\u00e1foro del encargo: holgura y pendientes del cliente; los hallazgos de calidad todav\u00eda no cuentan.",
  "s": "El sistema rechaza el cierre del gerente, exige a Calidad evidencia de la correcci\u00f3n antes de cerrar y deja registrar un hallazgo C. El sem\u00e1foro es el mismo antes y despu\u00e9s."
 },
 "G09": {
  "p": {
   "1": "La socia abre la pesta\u00f1a Emisi\u00f3n y entregables porque C-EMI, el \u00faltimo control antes de publicar, se aprueba all\u00ed.",
   "2": "C-EMI se aprueba porque el documento est\u00e1 en Candidato, sin hallazgos A ni residuos, y la socia no es la documentadora (RN-PT-93).",
   "3": "La socia no encuentra el bot\u00f3n Publicar porque publicar es del gerente del encargo (proceso P-14): quien aprueba la emisi\u00f3n no es quien la entrega. La petici\u00f3n forzada se rechaza por segregaci\u00f3n de funciones.",
   "4": "Entra el gerente porque es el rol que arma los entregables y los publica al portal del cliente.",
   "5": "Se abre la pesta\u00f1a Emisi\u00f3n y entregables porque all\u00ed est\u00e1n la compuerta C-EMI y el bot\u00f3n Publicar los entregables, que solo ve el gerente.",
   "6": "Antes de publicar, la ventana dice a qui\u00e9n le llega el aviso y la lista exacta de archivos: la versi\u00f3n queda inmutable, as\u00ed que se confirma a la vista.",
   "7": "Se publica la versi\u00f3n 1 con SHA-256 por archivo porque RN-PT-42 y RN-PT-89 exigen huella y versionado; el cliente ya ve los entregables en su portal.",
   "8": "No se sobrescribe porque lo publicado es inmutable (RN-PT-89): ya entregada la versi\u00f3n, el bot\u00f3n de publicar desaparece; una correcci\u00f3n exige abrir una versi\u00f3n 2 con su propia huella y su bit\u00e1cora."
  },
  "q": "Publicar la versi\u00f3n definitiva del informe para el cliente con la aprobaci\u00f3n de la socia y la garant\u00eda de que nadie podr\u00e1 alterarla.",
  "r": "RN-PT-89 (publicado es inmutable), RN-PT-42 (SHA-256 por archivo, nunca sobrescribe, versiona), RN-PT-93 (C-EMI del socio) y proceso P-14: el gerente publica, el socio aprueba.",
  "s": "El sistema aprueba C-EMI con la socia, niega publicar a quien no es gerente, genera la versi\u00f3n 1 con huella SHA-256 por archivo y la marca inmutable; un segundo intento no la sobrescribe, exigir\u00eda una versi\u00f3n nueva."
 },
 "G10": {
  "p": {
   "1": "Carla abre el encargo porque el hallazgo se registra en el expediente donde ocurri\u00f3, aunque su efecto termine siendo transversal.",
   "10": "Aceptada por metodolog\u00eda, la propuesta se convierte en la versi\u00f3n 4 por aprobar: todo cambio de la biblioteca pasa por las dos manos (RF-MET-08), tambi\u00e9n el que nace de un hallazgo.",
   "11": "Entra la socia porque la versi\u00f3n no rige hasta que ella la apruebe.",
   "13": "Sube a v4 con el control nuevo en el protocolo del 3.2. Los encargos activos siguen anclados a su versi\u00f3n (RN-PT-04) y los nuevos usan la v4.",
   "2": "Aparece el formulario porque Calidad registra hallazgos con severidad, tipo y evidencia obligatorios en cada encargo.",
   "3": "El tipo AL-DI es la clave del caso: el sistema cuenta hallazgos por tipo para detectar patrones entre encargos (RN-PT-94).",
   "4": "La evidencia RI-07 es obligatoria por RN-PT-91; sin ella el hallazgo no existe y no cuenta para el patr\u00f3n de la mejora continua.",
   "5": "El hallazgo lleva su capa de revisi\u00f3n porque el requerimiento lo cita por un c\u00f3digo C{capa}-{n}: con la capa elegida nace el c\u00f3digo con que aparecer\u00e1 en la matriz de hallazgos.",
   "6": "Se guarda y el sem\u00e1foro pasa a rojo porque es severidad A (RN-PT-92); con este ya son tres encargos con hallazgos AL-DI.",
   "7": "La alerta aparece porque RN-PT-94 considera que tres encargos con el mismo tipo son un defecto del proceso, no un error individual.",
   "8": "La propuesta va al 3.2 porque ese nodo (m\u00e9todo) es donde el protocolo puede exigir el cotejo con la DI antes de aprobar la secci\u00f3n.",
   "9": "Entra Laura porque solo Metodolog\u00eda modifica la biblioteca; Calidad propone y Metodolog\u00eda decide (RF-MET-08)."
  },
  "q": "Convertir un error que se repite en varios encargos en una mejora del protocolo de la biblioteca, para que no vuelva a pasar.",
  "r": "RN-PT-94: el mismo tipo de hallazgo en tres encargos genera una alerta de defecto del proceso. RF-MET-08: metodolog\u00eda prepara el cambio de la biblioteca y el socio lo aprueba. RN-PT-04: los encargos activos no cambian.",
  "s": "Al registrar el tercer hallazgo AL-DI el sistema cuenta los encargos afectados, muestra la alerta en Biblioteca - Mejora continua, permite proponer el cambio del protocolo 3.2 y, aceptado por metodolog\u00eda y aprobado por la socia, sube la versi\u00f3n de la biblioteca."
 },
 "G11": {
  "p": {
   "1": "Carla abre la pesta\u00f1a Emisi\u00f3n y entregables del encargo listo para emitir: Calidad puede ver todo el expediente, sin restricciones de lectura.",
   "2": "Se rechaza porque la aprobaci\u00f3n de la emisi\u00f3n es la revisi\u00f3n independiente del socio (RN-PT-93); Calidad ya opino con sus hallazgos.",
   "3": "Se rechaza porque publicar es del gerente del encargo (P-14): tres roles distintos revisan, aprueban y entregan el informe. Carla no tiene ninguno de los dos botones; las peticiones forzadas se niegan igual."
  },
  "q": "Comprobar que la revisora de calidad puede revisar todo el encargo, pero no puede aprobar la emisi\u00f3n ni publicar el informe.",
  "r": "RN-PT-93 y segregaci\u00f3n de funciones del proceso (nota 10): el socio aprueba C-EMI, el gerente publica (P-14) y Calidad solo revisa y gestiona hallazgos.",
  "s": "El sistema identifica el rol de Carla: no le ofrece los botones de aprobar ni de publicar y rechaza con mensaje expl\u00edcito las dos peticiones forzadas, sin cambiar el estado del encargo."
 },
 "G12": {
  "p": {
   "1": "Carla abre el encargo porque el hallazgo A pertenece a ese expediente y all\u00ed est\u00e1 la evidencia de la correcci\u00f3n.",
   "2": "Aparece el formulario de cierre porque cerrar exige descripci\u00f3n y evidencia; no es un simple cambio de estado.",
   "3": "Se bloquea porque sin evidencia nadie podr\u00eda verificar despu\u00e9s que la correcci\u00f3n ocurri\u00f3; el hallazgo seguir\u00eda abierto en la pr\u00e1ctica.",
   "4": "Se escribe la evidencia para que la bit\u00e1cora explique que se corrigi\u00f3 y como se comprob\u00f3 la correcci\u00f3n.",
   "5": "Con la RI-02 el hallazgo queda Cerrado a nombre de Carla y el sem\u00e1foro pasa a verde (RN-PT-92): la socia ya puede aprobar C-EMI."
  },
  "q": "Cerrar el hallazgo A que bloquea la emisi\u00f3n de SERVICIOS PRUEBA dejando prueba de que la correcci\u00f3n realmente existe.",
  "r": "RN-PT-92 (un A abierto bloquea C-EMI con sem\u00e1foro rojo), RN-PT-91 (evidencia RI-nn obligatoria) y pr\u00e1ctica de la firma: solo Calidad cierra, con evidencia de la correcci\u00f3n.",
  "s": "El sistema impide cerrar sin evidencia, exige la descripci\u00f3n y una RI-nn, registra el cierre a nombre de Carla con fecha y recalcula el sem\u00e1foro a verde, con lo que la compuerta C-EMI deja de estar bloqueada."
 },
 "G14": {
  "p": {
   "3": "Quien redacta el borrador queda como la persona que escribi\u00f3 la secci\u00f3n: es el dato que despu\u00e9s usa la regla.",
   "5": "No se aprueba porque los par\u00e1metros del a\u00f1o piden que la apruebe otra persona; el intento queda en la bit\u00e1cora y la secci\u00f3n sigue en revisi\u00f3n.",
   "9": "Andr\u00e9s no la escribi\u00f3, as\u00ed que la regla no lo detiene: la secci\u00f3n queda aprobada por \u00e9l y sigue figurando que la escribi\u00f3 Diego."
  },
  "q": "Que la firma pueda exigir cuatro ojos en el informe: quien escribe una secci\u00f3n no la aprueba.",
  "r": "Par\u00e1metros del a\u00f1o gravable, \u00ab\u00bfQuien escribe una secci\u00f3n puede aprobarla?\u00bb (por validar): S\u00ed de inicio; con No, la aprueba otra persona. RN-PT-84: el texto lo acepta y lo aprueba una persona de la firma.",
  "s": "El sistema guarda qui\u00e9n escribi\u00f3 cada secci\u00f3n y, con la opci\u00f3n en No, no deja que esa misma persona la apruebe: le dice por qu\u00e9, lo anota en la bit\u00e1cora y deja la secci\u00f3n en revisi\u00f3n para que la apruebe otra persona con permiso. Aprobar no cambia qui\u00e9n la escribi\u00f3."
 },
 "G15": {
  "p": {
   "2": "Solo se redactan las secciones que tienen sus insumos; las dem\u00e1s quedan pendientes y el aviso dice cu\u00e1les (RN-PT-85).",
   "4": "El texto de la IA reemplaza el de la plantilla y la secci\u00f3n pasa a \u00abBorrador de IA\u00bb; el anterior queda guardado como versi\u00f3n.",
   "5": "\u00abVolver al de la plantilla\u00bb solo aparece en un borrador de IA: repone el de la plantilla y el historial muestra los tres textos en orden."
  },
  "q": "Que el documentador pueda avanzar r\u00e1pido con la plantilla, probar la IA en una secci\u00f3n y devolverse sin perder ning\u00fan texto.",
  "r": "RN-PT-84: todo borrador, de plantilla o de IA, queda por aceptar. RN-PT-85: una secci\u00f3n sin sus insumos no se redacta. Cada guardado de una secci\u00f3n es una versi\u00f3n del texto.",
  "s": "\u00abRedactar las pendientes\u00bb escribe con la plantilla todas las secciones que tienen sus insumos y dice cu\u00e1les no; en una secci\u00f3n con borrador, \u00abRedactar otra vez con IA\u00bb lo reemplaza por el de la IA y \u00abVolver al de la plantilla\u00bb lo repone; cada texto queda en \u00abVersiones del texto\u00bb con qui\u00e9n y cu\u00e1ndo."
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
   "2": "Clic en Sem\u00e1foro rojo filtra la grilla a ENC-24-012 de EMPRESA DEMO porque es el \u00fanico con holgura negativa; el indicador es un filtro, no solo un n\u00famero. SERVICIOS PRUEBA tiene un hallazgo A abierto y no aparece: los hallazgos no cuentan.",
   "3": "Al abrir el encargo se ve el motivo del rojo, la holgura negativa: faltan menos d\u00edas para el vencimiento que los que la firma se reserva para elaborar."
  },
  "q": "Que la socia detecte en segundos qu\u00e9 encargo de la cartera est\u00e1 en riesgo y llegue a \u00e9l sin recorrer la lista completa.",
  "r": "Sem\u00e1foro del encargo (nota 13): rojo con holgura negativa o con un pendiente del cliente que pas\u00f3 los d\u00edas de atraso permitidos; amarillo con poca holgura o alg\u00fan pendiente vencido. Los hallazgos de calidad todav\u00eda no cuentan. Indicadores que filtran la grilla (RF-RPT).",
  "s": "El sistema calcula el color de cada encargo con la holgura y los pendientes vencidos del cliente, resume la cartera en KPIs y, al pulsar uno, filtra la grilla a los encargos que lo componen; al abrir el encargo se ve el motivo del rojo."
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
   "2": "No hay un paso aparte para generar el enlace: al pulsar Descargar el sistema pide un enlace personal de 15 minutos y baja el archivo. Un enlace permanente podr\u00eda reenviarse o filtrarse (RF-EXP-03). La descarga queda en la bit\u00e1cora porque RN-PT-97 exige auditar qui\u00e9n descarg\u00f3 qu\u00e9 y cu\u00e1ndo.",
   "3": "El enlace vencido se rechaza porque lleva su hora l\u00edmite: no sirve aunque lo abra la misma persona, y el intento queda en la bit\u00e1cora.",
   "5": "La segunda descarga tambi\u00e9n queda en la bit\u00e1cora porque cada descarga es un evento propio; la versi\u00f3n del informe es la misma e inmutable."
  },
  "q": "Que Tatiana descargue el informe publicado de forma segura, con enlaces que caducan y un registro de cada descarga.",
  "r": "RN-PT-97: toda visualizaci\u00f3n y descarga auditada (usuario, fecha, IP, objeto) y enlaces firmados de 15 minutos (RF-EXP-03); RN-PT-89: lo publicado es inmutable.",
  "s": "Al pulsar Descargar el sistema pide un enlace firmado que vence a los 15 minutos, baja el archivo y registra la descarga en la bit\u00e1cora del encargo; pasado el plazo rechaza ese enlace y deja registrado el intento: basta pulsar Descargar otra vez."
 },
 "H08": {
  "p": {
   "1": "Cargar acuses est\u00e1 en el paso 3 porque, en el lenguaje del cliente, el paso 3 es \"presentar\": la presentaci\u00f3n ante la DIAN la hace el cliente, no la firma.",
   "4": "Sin el archivo no se registra porque el acuse es la prueba de la presentaci\u00f3n; el n\u00famero solo no demuestra nada.",
   "6": "El NIT y el a\u00f1o se copian tal como salen en el acuse: el sistema no lee el archivo, compara lo que la persona escribe con la obligaci\u00f3n (admite el NIT con su d\u00edgito de verificaci\u00f3n).",
   "9": "La DI queda Presentada con qui\u00e9n carg\u00f3 el acuse, cu\u00e1ndo present\u00f3 y sobre qu\u00e9 versi\u00f3n: es la evidencia que la firma guarda.",
   "10": "El pa\u00eds por pa\u00eds queda Notificado sin cargar nada m\u00e1s porque la notificaci\u00f3n viaja en las casillas 37 a 44 del Formulario 120: su soporte es el mismo acuse de la declaraci\u00f3n.",
   "17": "El informe local tiene su propio acuse (formato 1729) porque es una obligaci\u00f3n distinta aunque venza el mismo d\u00eda que la DI.",
   "24": "Con el \u00faltimo acuse todas las obligaciones quedan Presentadas porque ya no queda ninguna del alcance sin soporte de presentaci\u00f3n. El encargo sigue Entregado hasta que la socia lo cierre."
  },
  "q": "Que la cliente registre, con su soporte, los acuses que la DIAN le dio por cada obligaci\u00f3n para que cada obligaci\u00f3n quede formalmente Presentada y la firma lo sepa.",
  "r": "La presentaci\u00f3n la hace el contribuyente; el estado Presentada solo nace con un acuse que tenga archivo, n\u00famero y fecha, sobre una versi\u00f3n publicada. Res. 227 art. 1.6.4.5 par. 1: quien declara notifica el pa\u00eds por pa\u00eds en las casillas 37 a 44 del Formulario 120.",
  "s": "El sistema muestra una fila por obligaci\u00f3n, pide el archivo del acuse, su n\u00famero y la fecha de presentaci\u00f3n, compara el NIT y el a\u00f1o que la persona copia del acuse con los de la obligaci\u00f3n y lo guarda en el expediente ligado a la versi\u00f3n publicada. La notificaci\u00f3n del pa\u00eds por pa\u00eds queda cubierta con el acuse de la declaraci\u00f3n informativa, porque va dentro de ella; al completar DI, IL e IM el encargo pasa a Presentado."
 },
 "H09": {
  "p": {
   "1": "Cartera muestra barras por etapa y vencimientos por semana porque la socia planea capacidad: cu\u00e1ntos encargos hay en cada etapa y qu\u00e9 vence pronto.",
   "2": "Adelantar 40 d\u00edas corre el proceso diario y salen 3 recordatorios porque RN-PT-24 programa avisos a 7, 3 y 1 d\u00eda del vencimiento; al saltar el tiempo, los que correspond\u00edan se disparan.",
   "3": "Cerrar el reloj deja la cartera recalculada con la nueva fecha; el reloj es una herramienta de la maqueta para ver el efecto del tiempo.",
   "4": "Cada encargo en rojo dice su motivo: holgura negativa, cuando los d\u00edas que faltan al vencimiento ya son menos que los d\u00edas de trabajo que quedan, o pendientes del cliente con m\u00e1s de cinco d\u00edas de atraso."
  },
  "q": "Que la socia vea la carga de trabajo por etapa, los vencimientos de las pr\u00f3ximas semanas y qu\u00e9 encargos no alcanzan a terminar a tiempo.",
  "r": "Sem\u00e1foro del encargo de la nota 13: holgura = d\u00edas al vencimiento menos d\u00edas estimados de elaboraci\u00f3n restantes; rojo si la holgura es negativa o si un pendiente del cliente lleva m\u00e1s de 5 d\u00edas de atraso; recordatorios de RN-PT-24 que el proceso diario env\u00eda al pasar la fecha.",
  "s": "El sistema dibuja barras por etapa y los vencimientos de 6 semanas; al adelantar el reloj corre el proceso diario, que env\u00eda los recordatorios vencidos y recalcula la holgura y los pendientes vencidos del cliente; los encargos en riesgo pasan a rojo con su motivo."
 },
 "H10": {
  "p": {
   "1": "El gerente abre el Resumen de COMERCIAL EJEMPLO porque all\u00ed est\u00e1 la Calculadora de exposici\u00f3n, junto a las obligaciones del encargo.",
   "2": "La calculadora vive en el Resumen, plegada: es una estimaci\u00f3n de apoyo, no un paso del encargo, y por eso no ocupa una pesta\u00f1a. Abre con la fecha en que venc\u00eda la declaraci\u00f3n de este encargo.",
   "3": "Con 12 d\u00edas h\u00e1biles la presentaci\u00f3n cae m\u00e1s all\u00e1 de los 5 d\u00edas, as\u00ed que aplica el 0,1 % por mes o fracci\u00f3n con su tope; el c\u00e1lculo lo dice paso a paso."
  },
  "q": "Que el gerente estime cu\u00e1nto costar\u00eda presentar la declaraci\u00f3n informativa 12 d\u00edas h\u00e1biles tarde, con la tarifa y la fuente que aplican.",
  "r": "Art. 260-11 ET, sanci\u00f3n B1 de la nota 07: extemporaneidad de la DI; hasta 5 d\u00edas h\u00e1biles 0,02 % (tope 313 UVT), despu\u00e9s 0,1 % por mes o fracci\u00f3n con tope; RN-PT-22.",
  "s": "La calculadora toma el vencimiento del encargo, cuenta en d\u00edas h\u00e1biles el retraso hasta la fecha en que se present\u00f3, aplica la tarifa que corresponde a ese retraso sobre las operaciones con vinculados (los pr\u00e9stamos por su principal) y muestra tope y resultado."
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
 "IA-01": {
  "p": {
   "2": "No aparecen \u00abRedactar con IA\u00bb ni \u00abRedactar las pendientes con IA\u00bb porque la opci\u00f3n del a\u00f1o est\u00e1 apagada: el bot\u00f3n no se ofrece si no se puede usar.",
   "3": "El borrador sale de la plantilla de la biblioteca con los datos del encargo: es el camino que siempre existe, con IA o sin ella.",
   "4": "Sin la opci\u00f3n, el bloque de revisi\u00f3n del m\u00e9todo con IA no se muestra; el F-C3 lo sigue decidiendo una persona.",
   "5": "Sin la opci\u00f3n, la hoja de datos solo se corrige a mano con su fuente: no se ofrece leer los estados financieros con IA."
  },
  "q": "Que la firma pueda trabajar un a\u00f1o entero sin IA: apagarla no le quita nada al encargo.",
  "r": "Par\u00e1metros del a\u00f1o gravable, bloque \u00abInteligencia artificial (por validar)\u00bb: las tres funciones son opciones del a\u00f1o y vienen apagadas. RN-PT-84: el borrador, venga de donde venga, lo acepta una persona.",
  "s": "El sistema lee las opciones del a\u00f1o del encargo: apagadas, no muestra los botones de IA ni la nota de datos que salen; deja el borrador de la plantilla, la hoja de datos a mano y el F-C3 sin revisi\u00f3n, y no registra ning\u00fan pedido a un proveedor."
 },
 "IA-02": {
  "p": {
   "2": "El laboratorio de la maqueta provoca que el pr\u00f3ximo borrador traiga una cifra que no estaba en los datos: as\u00ed se puede ver la regla sin depender de un proveedor.",
   "5": "La cifra 12,5 % no estaba en los datos que salieron, as\u00ed que no entra al texto como un dato m\u00e1s: queda entre marcas y aparece en la lista \u00abPor validar\u00bb.",
   "7": "No se aprueba porque RN-PT-82 no permite aprobar una secci\u00f3n con marcas de validaci\u00f3n sin resolver: alguien debe poner la fuente o quitar la cifra.",
   "8": "La verificaci\u00f3n cruzada tampoco pasa: mientras quede una marca por validar el informe no llega a Candidato."
  },
  "q": "Que una cifra inventada por la IA no llegue al informe sin que una persona la revise.",
  "r": "RN-PT-82: ninguna cifra sin fuente; la que no estaba en los datos enviados queda como marca por validar. RN-PT-84: todo texto de IA es borrador hasta que una persona lo acepta. RN-PT-86: la verificaci\u00f3n cruzada no deja pasar marcas abiertas.",
  "s": "El sistema compara las cifras del texto que devuelve la IA con las de los datos enviados: la que no estaba la convierte en una marca \u00abcifra sin respaldo en los datos\u00bb, lo anota en la bit\u00e1cora con el valor, y con la marca abierta no aprueba la secci\u00f3n ni pasa el informe a Candidato."
 },
 "IA-03": {
  "p": {
   "2": "El laboratorio de la maqueta hace que el pr\u00f3ximo pedido a la IA agote el tiempo: as\u00ed se ve qu\u00e9 pasa cuando el proveedor falla.",
   "4": "No cambia nada porque la revisi\u00f3n es solo una consulta y el pedido no se complet\u00f3: el m\u00e9todo, el indicador y la justificaci\u00f3n siguen como los guard\u00f3 Diego, y la bit\u00e1cora guarda el intento fallido.",
   "5": "Al reintentar la respuesta llega y se muestra en su bloque, con qui\u00e9n la pidi\u00f3: sigue sin tocar los selectores del F-C3."
  },
  "q": "Que una falla del proveedor de IA no deje el an\u00e1lisis a medias ni se pierda sin rastro.",
  "r": "RN-PT-60: la IA no decide el m\u00e9todo, solo opina. Cada pedido a la IA queda registrado, tambi\u00e9n el que falla: qui\u00e9n lo pidi\u00f3, a qu\u00e9 proveedor y qu\u00e9 pas\u00f3.",
  "s": "Si el proveedor no responde, el sistema no cambia nada del F-C3, registra en la bit\u00e1cora \u00abIA, revisi\u00f3n del m\u00e9todo\u2026: no se complet\u00f3\u00bb con el proveedor y el modelo, deja el intento en el registro de uso y dice c\u00f3mo seguir; al reintentar, la revisi\u00f3n se guarda aparte como consulta."
 },
 "IA-04": {
  "p": {
   "1": "La nota nombra el proveedor y el modelo del agente elegido porque el archivo sale completo, con los nombres que traiga: quien lo pide debe saber a d\u00f3nde va.",
   "3": "No se lee porque ese modelo solo recibe texto. La hoja de datos queda como estaba y el pedido fallido queda registrado; se sigue a mano o se cambia el agente en los par\u00e1metros."
  },
  "q": "Que el sistema no finja una lectura cuando el modelo elegido no puede leer el archivo.",
  "r": "Par\u00e1metros del a\u00f1o, \u00abAgente de IA que se usa\u00bb: para leer estados financieros el modelo debe aceptar im\u00e1genes o PDF, porque el archivo se env\u00eda completo. RN-PT-45: ninguna cifra le\u00edda se usa sin validarla una persona.",
  "s": "El sistema toma del agente elegido el proveedor y el modelo, los muestra en la nota de datos que salen y, si el modelo no lee im\u00e1genes ni PDF, no hace la lectura: no cambia la hoja de datos, deja el intento en la bit\u00e1cora y dice que se elija otro agente en los par\u00e1metros."
 },
 "IA-05": {
  "p": {
   "2": "La revisi\u00f3n queda con qui\u00e9n la pidi\u00f3 y sobre qu\u00e9 elecci\u00f3n; en ese momento coincide con el F-C3 guardado y no lleva aviso.",
   "4": "Al guardar de nuevo el F-C3, la revisi\u00f3n ya no corresponde a lo guardado: se conserva como antecedente, con el aviso de que es de la elecci\u00f3n anterior."
  },
  "q": "Que nadie lea una opini\u00f3n de la IA creyendo que habla de la elecci\u00f3n actual cuando ya se cambi\u00f3.",
  "r": "RN-PT-60: la revisi\u00f3n de la IA es consultiva y se refiere a la elecci\u00f3n guardada en el momento en que se pidi\u00f3.",
  "s": "El sistema guarda con la revisi\u00f3n el n\u00famero de guardado del F-C3 sobre el que se pidi\u00f3; si el F-C3 se guarda de nuevo, la revisi\u00f3n se conserva pero muestra el aviso de que lo que dice es de la elecci\u00f3n anterior."
 },
 "IM01": {
  "p": {
   "1": "Aparecen los cinco bloques porque el DUR 1.2.2.2.2 define el informe maestro en cinco partes; cada una muestra que insumo necesita y si ya est\u00e1.",
   "2": "El IM-1 tiene insumo completo porque el arranque del encargo est\u00e1 aprobado, el F6 del grupo est\u00e1 aceptado (de ah\u00ed sale el organigrama), RN-PT-33 ya exigi\u00f3 la matriz \u00faltima en Vinculados y la socia aprob\u00f3 la compuerta C-AM.",
   "3": "El borrador queda en Borrador de IA porque RN-PT-84 exige que una persona de la firma lo revise y acepte antes de aprobarlo.",
   "4": "Al aprobar, el sistema cuenta 1 de 5 porque el informe maestro se completa por bloques; los dem\u00e1s siguen pendientes de su insumo."
  },
  "q": "Redactar y aprobar el primer bloque del informe maestro, la estructura del grupo, con el insumo que la norma exige.",
  "r": "DUR 1.2.2.2.2.1 (IM-1: organigrama legal y de propiedad del grupo), RN-PT-14 (informe maestro si hay informe local y grupo multinacional), RN-PT-33 (matriz \u00faltima y directa con soporte) y RN-PT-84.",
  "s": "La pesta\u00f1a Maestro y pa\u00eds por pa\u00eds arma los cinco bloques IM-1 a IM-5 con su insumo; como el IM-1 tiene matriz \u00faltima y organigrama, permite el borrador de IA, lo deja en Borrador IA hasta que Diego lo apruebe y cuenta los aprobados."
 },
 "IM02": {
  "p": {
   "1": "La pesta\u00f1a muestra el IM-2 sin insumo porque falta la lista de productos que la norma pide para describir el negocio.",
   "2": "Se bloquea porque RN-PT-85 impide redactar sin insumo y el DUR exige los cinco principales productos y los que pasen del 5 % de la facturaci\u00f3n.",
   "3": "Trae 6 productos de la MAT porque esa es la fuente ya validada; que sumen 100 % permite calcular cu\u00e1les superan el 5 % (RN-PT-46).",
   "4": "Ahora se redacta porque el insumo est\u00e1 completo; queda en Borrador IA hasta que una persona lo revise y apruebe (RN-PT-84)."
  },
  "q": "Redactar la descripci\u00f3n del negocio del grupo con la lista de productos que la norma exige, sin inventarla ni dejarla incompleta.",
  "r": "DUR 1.2.2.2.2.2 (IM-2): cadena de suministro de los cinco principales productos o servicios y de los que superen el 5 por ciento de la facturaci\u00f3n del grupo. RN-PT-85: sin insumo no se redacta.",
  "s": "El sistema bloquea el IM-2 mientras no exista la lista de productos; ofrece traerla de la MAT (ventas por producto), verifica que sumen 100 % y solo entonces genera el borrador de IA del bloque."
 },
 "IM03": {
  "p": {
   "1": "El informe maestro del a\u00f1o 2024 se present\u00f3 en ingl\u00e9s, como lo prepara el grupo. La pantalla lo dice y avisa que la DIAN puede pedir la traducci\u00f3n oficial.",
   "2": "La fecha se escribe en el mismo aviso: es la del requerimiento de la DIAN, un hecho que ya ocurri\u00f3, no una previsi\u00f3n.",
   "3": "El sistema cuenta desde el 10 de julio los d\u00edas h\u00e1biles que fijan los par\u00e1metros del a\u00f1o (20 de entrada), de lunes a viernes y sin festivos (RN-PT-22), deja el vencimiento en la bit\u00e1cora y avisa al gerente, al documentador y al socio."
  },
  "q": "Controlar el plazo cuando la DIAN pide la traducci\u00f3n oficial de un informe maestro que se present\u00f3 en ingl\u00e9s.",
  "r": "Reglas generales del DUR sobre documentaci\u00f3n comprobatoria (nota 04): el informe maestro puede ir en ingl\u00e9s, pero la DIAN puede pedir traducci\u00f3n oficial; el plazo es una opci\u00f3n del a\u00f1o (20 d\u00edas h\u00e1biles de entrada); RN-PT-22 define el d\u00eda h\u00e1bil.",
  "s": "El sistema muestra el idioma del informe y el aviso de la traducci\u00f3n; al registrar el requerimiento con la fecha en que la DIAN lo pidi\u00f3, calcula el vencimiento sumando 20 d\u00edas h\u00e1biles con los festivos del par\u00e1metro y lo deja en la bit\u00e1cora del encargo."
 },
 "IM04": {
  "p": {
   "1": "La pesta\u00f1a muestra IM-3, IM-4 e IM-5 sin insumo porque cada bloque exige un dato distinto del grupo multinacional.",
   "2": "Marcar sin intangibles es v\u00e1lido porque la norma pide listar los intangibles importantes; si no hay, debe quedar dicho, no vac\u00edo.",
   "3": "El motivo es obligatorio porque RN-PT-90 exige que todo No aplica lleve su justificaci\u00f3n, para probar la cobertura legal del informe.",
   "4": "El IM-3 se redacta porque su insumo es la declaraci\u00f3n con motivo; queda en Borrador IA hasta aprobarse (RN-PT-84).",
   "5": "Se bloquea porque el IM-4 necesita saber qu\u00e9 entidad cumple la funci\u00f3n central de financiaci\u00f3n del grupo; el F4 del cliente ya est\u00e1 aceptado, pero ese dato no viene ah\u00ed. RN-PT-85 no redacta sin insumo.",
   "6": "Adjuntar los EEFF consolidados cubre la primera parte del IM-5, que la norma exige como estados financieros anuales del grupo.",
   "7": "Anotar que no hay APA ni resoluciones completa el IM-5: la norma pide listarlos y, si no existen, dejarlo declarado expresamente.",
   "8": "El IM-5 se redacta porque ya tiene sus dos insumos; el IM-4 sigue bloqueado hasta que se registre la entidad que financia al grupo."
  },
  "q": "Completar los bloques IM-3, IM-4 e IM-5 del informe maestro, cada uno con el insumo que la norma pide, o con el motivo si no aplica.",
  "r": "DUR 1.2.2.2.2.3 (intangibles), 1.2.2.2.2.4 (actividades financieras: entidad con funci\u00f3n central de financiaci\u00f3n) y 1.2.2.2.2.5 (EEFF consolidados y APA); RN-PT-85 y RN-PT-90 (No aplica con motivo).",
  "s": "El sistema deja redactar cada bloque solo cuando su insumo est\u00e1: el IM-3 con la declaraci\u00f3n de sin intangibles y su motivo, el IM-5 con los EEFF consolidados y la nota de APA; bloquea el IM-4 porque falta la entidad con la funci\u00f3n central de financiaci\u00f3n."
 },
 "IM05": {
  "p": {
   "1": "El gerente abre la pesta\u00f1a porque decidir como se cumple el informe maestro es una definici\u00f3n de alcance del encargo.",
   "2": "Marcar un solo informe del grupo es v\u00e1lido porque la norma lo permite; el sistema deja de exigir la redacci\u00f3n bloque por bloque.",
   "3": "Entra Diego porque adjuntar documentos al expediente es tarea del documentador, no del gerente del encargo.",
   "4": "Diego abre la pesta\u00f1a y encuentra el modo de informe \u00fanico ya marcado, con la acci\u00f3n de adjuntar habilitada.",
   "5": "El informe entra como RI-08 porque RN-PT-42 exige huella y referencia para todo archivo; con el, los cinco bloques IM-1 a IM-5 quedan cubiertos."
  },
  "q": "Cumplir la obligaci\u00f3n de informe maestro adjuntando el que prepara la matriz del grupo, sin redactar los bloques uno a uno.",
  "r": "DUR 1.2.2.2.2.1 (nota 04): puede presentarse un solo informe maestro del grupo. RN-PT-42: todo archivo entra al expediente con huella SHA-256 y referencia RI-nn.",
  "s": "Al marcar que el grupo presenta un solo informe maestro, el sistema cambia el modo de la pesta\u00f1a; cuando el documentador adjunta el informe del grupo, lo registra en el expediente (RI-08) y da por cubiertos los cinco bloques."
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
   "3": "El archivo entra con RI, y hash SHA-256 porque RN-PT-42 versiona y verifica todo soporte antes de aceptarlo.",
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
   "1": "La socia abre el Resumen porque all\u00ed est\u00e1 la Calculadora de exposici\u00f3n.",
   "2": "El valor de las operaciones afectadas abre en $ 7.350 millones: el pr\u00e9stamo cuenta por su principal. Con los $ 95 millones de intereses habr\u00eda sido $ 5.645 millones.",
   "3": "Con 12 d\u00edas aplica el 0,1 % por mes o fracci\u00f3n sobre esa base: la socia decide con la cifra que la norma define."
  },
  "q": "Calcular la exposici\u00f3n por presentar tarde sin subestimarla cuando hay pr\u00e9stamos con vinculados.",
  "r": "ET 260-11 par\u00e1grafo 2: en los pr\u00e9stamos la base de la sanci\u00f3n es el monto del principal y no el de los intereses; literal B num. 1 para la extemporaneidad de la declaraci\u00f3n.",
  "s": "El sistema suma las operaciones con vinculados tomando, en los tipos 13 y 42, el principal en lugar de los intereses, propone esa cifra como valor de las operaciones afectadas y aplica sobre ella la tarifa de la conducta."
 },
 "NR05": {
  "p": {
   "1": "La socia abre el Resumen porque all\u00ed est\u00e1 la Calculadora de exposici\u00f3n.",
   "2": "La calculadora vive en el Resumen, plegada: es una estimaci\u00f3n de apoyo, no un paso del encargo, y por eso no ocupa una pesta\u00f1a.",
   "3": "Con 3 d\u00edas h\u00e1biles la tarifa es 0,02 % de $ 210 millones: $ 42.000, muy por debajo de 10 UVT. El sistema sube la cifra al m\u00ednimo y lo dice. La pregunta de subsanar no aparece: presentar tarde no se reduce."
  },
  "q": "Comprobar que una sanci\u00f3n peque\u00f1a no queda por debajo del m\u00ednimo legal.",
  "r": "ET 639: el valor m\u00ednimo de cualquier sanci\u00f3n es 10 UVT. La sanci\u00f3n m\u00ednima y la UVT con que se liquida salen de los par\u00e1metros del a\u00f1o.",
  "s": "El sistema calcula la tarifa sobre el valor de las operaciones, compara con el m\u00ednimo de 10 UVT y, si el resultado queda por debajo, lo sube al m\u00ednimo, lo marca como limitada y lo explica en los pasos."
 },
 "NR06": {
  "p": {
   "1": "La socia abre el Resumen porque all\u00ed est\u00e1 la Calculadora de exposici\u00f3n.",
   "2": "Al presentar tarde la calculadora no pregunta por subsanar: el 260-11 no reduce la extemporaneidad.",
   "3": "En la omisi\u00f3n s\u00ed aparece la pregunta: corregir antes de requerimiento, pliego o resoluci\u00f3n reduce la sanci\u00f3n.",
   "4": "La base es lo que la persona escribe como valor afectado: un porcentaje supuesto de las operaciones no es un dato.",
   "5": "Con \u00abS\u00ed\u00bb la exposici\u00f3n baja en el porcentaje que fija el a\u00f1o en Par\u00e1metros (50 %).",
   "6": "Lo omitido con no cooperantes es otra conducta, con su propia tarifa (2,6 %) y su tope; no se mezcla con la omisi\u00f3n com\u00fan."
  },
  "q": "Saber qu\u00e9 reducci\u00f3n cabe en cada conducta y sobre qu\u00e9 base se calcula la omisi\u00f3n de operaciones.",
  "r": "ET 260-11 literal B num. 3 y 4 (omisi\u00f3n: 1,3 % y, con no cooperantes, 2,6 %, cada una con su tope) y num. 6 (reducci\u00f3n por corregir antes del pliego, solo para las conductas que la admiten). El porcentaje de la reducci\u00f3n es una opci\u00f3n del a\u00f1o.",
  "s": "El sistema pregunta por subsanar solo en las conductas que admiten reducci\u00f3n. La omisi\u00f3n se calcula sobre el valor que se escribe; la que toca a no cooperantes se elige como conducta aparte y lleva su tarifa y su tope."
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
   "1": "La ficha abre con el bot\u00f3n Suspender porque quien entra es la socia del encargo: de entrada solo ella, o su suplente vigente, lo suspende.",
   "10": "Se cierra el reloj. El vencimiento legal qued\u00f3 20 d\u00edas m\u00e1s cerca: la DIAN no espera.",
   "11": "Se entra como el administrador del cliente para ver lo que \u00e9l ve.",
   "12": "El portal le dice que el encargo est\u00e1 suspendido y que se comunique con la firma, sin mostrarle el motivo interno.",
   "2": "Antes de decidir, la ventana cuenta lo que se afecta: las programaciones que quedan en pausa y las tareas que no podr\u00e1n avanzar. Tambi\u00e9n recuerda que el vencimiento legal sigue corriendo.",
   "3": "Sin motivo no se suspende: el aviso sale en la misma ventana y nada cambia.",
   "4": "El motivo es obligatorio porque queda en la bit\u00e1cora: es lo que explica despu\u00e9s por qu\u00e9 el trabajo se detuvo.",
   "5": "El encargo queda Suspendido y la nota del panel dice desde cu\u00e1ndo, qui\u00e9n lo decidi\u00f3 y por qu\u00e9. No se borra nada (RN-PT-100).",
   "6": "Al cerrar la ficha, la grilla ya muestra el encargo como Suspendido.",
   "7": "Se abre el tablero para comprobar que la suspensi\u00f3n tambi\u00e9n lleg\u00f3 a las tareas del encargo.",
   "8": "El tablero no deja mover la tarjeta: las tareas de un encargo suspendido no avanzan hasta que se reanude.",
   "9": "El proceso diario dispara flujos de otros encargos pero ninguno de este: sus programaciones no se tocaron, sencillamente no salen mientras el encargo est\u00e9 suspendido."
  },
  "q": "La socia quiere frenar el trabajo de un encargo con factura vencida a 60 d\u00edas sin perder lo avanzado ni dejar al cliente sin informaci\u00f3n.",
  "r": "RN-PT-100: el encargo se suspende con motivo obligatorio; lo decide el socio del encargo o su suplente vigente (y el gerente, solo si el a\u00f1o lo permite). Lo legal sigue corriendo.",
  "s": "El sistema muestra el impacto, exige el motivo, deja el encargo Suspendido con qui\u00e9n, cu\u00e1ndo y por qu\u00e9, no dispara sus programaciones ni deja avanzar sus tareas, y le muestra al cliente \"Encargo suspendido: comun\u00edquese con la firma\". No borra nada."
 },
 "NV-A02": {
  "q": "El cliente pag\u00f3 m\u00e1s de cuatro meses despu\u00e9s y la socia quiere reanudar. Antes necesita saber qu\u00e9 plazos legales se pasaron mientras el encargo estuvo quieto.",
  "s": "Antes de reanudar, el sistema muestra las obligaciones que vencieron durante la suspensi\u00f3n, con los d\u00edas de retraso y la exposici\u00f3n estimada, y exige que la socia deje escrita su decisi\u00f3n. Luego el encargo vuelve al estado en que estaba. Lo que debi\u00f3 salir durante la suspensi\u00f3n no sale solo: queda Por revisar en Flujos y tareas y se decide uno por uno, sin duplicar tareas.",
  "r": "RN-PT-101 (reanudar vuelve al estado previo; lo atrasado queda por revisar, sin r\u00e1faga) y ET 260-11 para la extemporaneidad [Verificar con asesor].",
  "p": {
   "1": "El encargo abre Suspendido, con el bot\u00f3n Reanudar para la socia.",
   "2": "La ventana dice a qu\u00e9 estado vuelve el encargo, qu\u00e9 flujos debieron salir mientras estuvo suspendido y qu\u00e9 obligaciones ya vencieron, con sus d\u00edas de retraso y su exposici\u00f3n: suspender no detuvo el calendario de la DIAN.",
   "3": "Sin la decisi\u00f3n escrita no se reanuda: retomar un encargo con plazos vencidos es una decisi\u00f3n de la socia que debe quedar en la bit\u00e1cora.",
   "4": "La decisi\u00f3n queda con sus palabras: qu\u00e9 se hace con lo vencido y qui\u00e9n asume la sanci\u00f3n.",
   "5": "El encargo vuelve al estado en que estaba y ninguna tarea sali\u00f3 sola.",
   "6": "Los flujos que debieron salir quedaron Por revisar: el sistema no los dispara en r\u00e1faga, los deja para decidir uno por uno.",
   "7": "La programaci\u00f3n explica por qu\u00e9 est\u00e1 por revisar y ofrece dispararla ahora u omitirla con motivo.",
   "8": "Al dispararla sale una sola tarea, marcada como tard\u00eda con la fecha en que le tocaba."
  }
 },
 "NV-A03": {
  "p": {
   "1": "La ficha abre con el trabajo en curso: Cancelar encargo lo tiene la socia.",
   "2": "Antes de confirmar, la ventana cuenta lo que se afecta: programaciones que se detienen, tareas abiertas que se cierran sin borrarse e invitaciones sin usar de este encargo que se anulan. Tambi\u00e9n dice durante cu\u00e1ntos d\u00edas se puede deshacer.",
   "3": "Sin motivo no se cancela: el aviso sale en la misma ventana y nada cambia.",
   "4": "El motivo es obligatorio porque queda en la bit\u00e1cora.",
   "5": "El encargo queda Cancelado y la nota del panel dice hasta qu\u00e9 fecha se puede deshacer (RN-PT-102 y RN-PT-103).",
   "6": "Al cerrar la ficha, la grilla ya muestra el encargo como Cancelado.",
   "7": "Las tarjetas aparecen en Cancelada y no desaparecen: las tareas se cierran y conservan su historial.",
   "8": "Se entra como el administrador del cliente para ver lo que \u00e9l ve.",
   "9": "El portal le dice que el encargo est\u00e1 cancelado. Solo se anul\u00f3 la invitaci\u00f3n sin usar de este encargo; la del otro a\u00f1o sigue en pie."
  },
  "q": "La socia quiere cancelar un encargo que el cliente ya no quiere, cerrando todo lo pendiente sin perder el expediente.",
  "r": "RN-PT-102: el socio del encargo, o su suplente vigente, cancela con motivo obligatorio; el expediente se conserva. RN-PT-103 fija los d\u00edas para deshacer (opci\u00f3n del a\u00f1o, 30 de entrada).",
  "s": "El sistema muestra lo que se afectar\u00e1, exige el motivo, cierra las tareas abiertas sin borrarlas, detiene las programaciones y anula solo las invitaciones sin usar de este encargo. Al cliente le muestra \"Encargo cancelado\"."
 },
 "NV-A04": {
  "p": {
   "1": "La ficha abre Cancelado, con la nota que dice hasta cu\u00e1ndo se puede deshacer y el bot\u00f3n Deshacer cancelaci\u00f3n.",
   "10": "Se adelantan 31 d\u00edas: uno m\u00e1s que el plazo para deshacer.",
   "11": "Se cierra el reloj para volver al encargo.",
   "12": "Pasado el plazo, el bot\u00f3n Deshacer cancelaci\u00f3n ya no aparece y la nota deja de ofrecer fecha.",
   "13": "Aunque alguien lo pida sin el bot\u00f3n, el sistema lo rechaza y dice c\u00f3mo seguir: con un encargo nuevo.",
   "2": "La ventana dice a qu\u00e9 estado vuelve el encargo y advierte lo que no vuelve: las tareas cerradas no se reabren y las invitaciones anuladas no regresan.",
   "3": "El encargo vuelve al estado que ten\u00eda. Las tareas que se cerraron siguen cerradas y la invitaci\u00f3n anulada no reaparece: hay que invitar de nuevo.",
   "4": "Los flujos cuya tarea se cerr\u00f3 quedaron Por revisar; las programaciones que todav\u00eda no deb\u00edan salir siguen activas, con su fecha.",
   "5": "La programaci\u00f3n explica por qu\u00e9 est\u00e1 por revisar y ofrece dispararla ahora u omitirla con motivo.",
   "6": "Al dispararla sale una tarea nueva: la anterior, cerrada, queda como historia.",
   "7": "Para probar el l\u00edmite se cancela otra vez: la ventana vuelve a mostrar lo que se afecta.",
   "8": "El motivo es obligatorio en cada cancelaci\u00f3n.",
   "9": "El encargo queda Cancelado otra vez y la cuenta de los d\u00edas empieza de nuevo."
  },
  "q": "La socia quiere deshacer una cancelaci\u00f3n hecha sobre el encargo equivocado y volver al estado previo; luego se prueba el l\u00edmite de tiempo.",
  "r": "RN-PT-103: un encargo Cancelado vuelve a su estado previo dentro de los d\u00edas que fije el a\u00f1o (30 de entrada). Las programaciones futuras siguen activas y las que ya deb\u00edan salir quedan por revisar, una por una; las tareas cerradas no se reabren y las invitaciones anuladas no vuelven.",
  "s": "El sistema restaura el estado previo, deja por revisar los flujos cuya tarea se cerr\u00f3 y los que ya deb\u00edan salir, mantiene activas las programaciones futuras y no revive tareas ni invitaciones. Pasado el plazo oculta el bot\u00f3n y rechaza la petici\u00f3n."
 },
 "NV-A05": {
  "q": "El cliente informa que ya no pertenece a un grupo multinacional, as\u00ed que el informe maestro deja de aplicarle. La firma necesita sacarlo del alcance con un soporte que se pueda mostrar.",
  "s": "El cliente carga el certificado por su portal. El gerente pide que la obligaci\u00f3n no aplique con el motivo y el soporte adjunto; sin soporte no se pide. La socia aprueba: solo cambia esa obligaci\u00f3n, su programaci\u00f3n se pausa y su tarea se cierra. Revertir exige motivo, lo recibe el gerente y deja la programaci\u00f3n pausada para revisar.",
  "r": "RN-PT-108 (No aplica de una obligaci\u00f3n con soporte y aprobaci\u00f3n del socio), RN-PT-14 (el informe maestro aplica al obligado a informe local que pertenece a un grupo multinacional) [Verificar con asesor] y P3 (toda marcha atr\u00e1s lleva motivo).",
  "p": {
   "1": "El portal abre la secci\u00f3n Archivos para la firma porque el soporte es un documento del cliente.",
   "2": "Se abre la carga de un documento de soporte: cartas y certificados entran por el portal, no por fuera del sistema.",
   "3": "El certificado queda en el expediente con su RI porque el No aplica se va a apoyar en un archivo que cualquiera pueda abrir despu\u00e9s.",
   "4": "Entra el gerente porque es quien pide sacar la obligaci\u00f3n del alcance.",
   "5": "El Resumen muestra la secci\u00f3n \u00abObligaci\u00f3n exigida que no aplica\u00bb: al gerente le lista las obligaciones que la ley exige y siguen pendientes, con el bot\u00f3n para pedir que no apliquen.",
   "6": "La ventana pide el porqu\u00e9 y un soporte: el c\u00e1lculo exige la obligaci\u00f3n, as\u00ed que sacarla necesita una raz\u00f3n escrita y un documento.",
   "7": "Sin soporte no se pide porque RN-PT-108 no admite un No aplica de palabra.",
   "8": "Con el certificado adjunto el pedido queda \u00abPor decidir\u00bb y va a la socia; el soporte entra al expediente con su RI y su versi\u00f3n.",
   "9": "Entra la socia porque reducir el alcance es decisi\u00f3n del socio.",
   "10": "La socia ve el pedido con su motivo, su soporte y qui\u00e9n lo pidi\u00f3.",
   "11": "Al aprobar, solo el informe maestro pasa a No aplica; su programaci\u00f3n se pausa, su tarea se cierra y la DI y el informe local no cambian.",
   "12": "Revertir abre la ventana \u00abs\u00ed aplica\u00bb con motivo obligatorio porque es una marcha atr\u00e1s.",
   "13": "Sin motivo no se revierte (P3).",
   "14": "Con el motivo, el informe maestro vuelve a Pendiente y su programaci\u00f3n queda pausada para que alguien la revise antes de reactivarla."
  }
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
   "4": "El sistema devuelve C-ARR a Pendiente y conserva la aprobaci\u00f3n original porque RN-PT-105 crea un contra-asiento (P2) en lugar de borrar. Las tareas de la declaraci\u00f3n y del informe local vuelven a la compuerta; la del informe maestro no pasa por C-ARR y se queda donde est\u00e1.",
   "5": "La compuerta se ve en Pendiente con el historial de aprobaci\u00f3n y reversa porque la bit\u00e1cora muestra ambos movimientos con autor, fecha y motivo."
  },
  "q": "La socia quiere revertir la aprobaci\u00f3n de C-ARR que dio al encargo equivocado, sin borrar el registro de la aprobaci\u00f3n original ni perder trabajo posterior.",
  "r": "RN-PT-105 (compuerta Aprobada vuelve a Pendiente por el socio) y RN-PT-110 (las tareas retroceden y el flujo sale por Devuelto); principio P9 quien puede devolverse.",
  "s": "El sistema exige motivo, crea un registro de reversa sin tocar la aprobaci\u00f3n original, devuelve C-ARR a Pendiente y regresa a Validaci\u00f3n (C-ARR) las tareas de la declaraci\u00f3n y del informe local."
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
   "10": "Publicar queda apagado porque falta la aprobaci\u00f3n C-EMI del socio: el hallazgo A la revirti\u00f3 y RN-PT-87 impide emitir mientras exista un A abierto."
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
   "2": "Se pide una versi\u00f3n nueva porque la publicada no se puede editar: su huella ya est\u00e1 en manos del cliente, que la conserva hasta que se publique la siguiente.",
   "3": "Sin motivo no se abre porque toda versi\u00f3n nueva explica por qu\u00e9 existe (P3).",
   "4": "Con el motivo se abre la versi\u00f3n 2 y la cabecera avisa que a\u00fan no tiene ninguna correcci\u00f3n.",
   "5": "Entra la socia para comprobar un control: \u00bfse puede aprobar la versi\u00f3n 2 tal como est\u00e1?",
   "6": "La ficha muestra la compuerta de emisi\u00f3n en Pendiente.",
   "7": "El bot\u00f3n de aprobar queda apagado porque la versi\u00f3n 2 es id\u00e9ntica a la 1: cambiar el n\u00famero no es corregir.",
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
   "24": "Antes de publicar, la ventana dice a qui\u00e9n le llega el aviso y la lista exacta de archivos: la versi\u00f3n queda inmutable, as\u00ed que se confirma a la vista.",
   "25": "La versi\u00f3n 2 se publica y la 1 queda Reemplazada con su huella intacta.",
   "26": "Entra el cliente para ver qu\u00e9 recibe.",
   "27": "Los entregables muestran la versi\u00f3n 2 vigente y la 1 Reemplazada, todav\u00eda descargable, porque el cliente puede necesitar demostrar qu\u00e9 ten\u00eda en cada fecha."
  }
 },
 "NV-B05": {
  "p": {
   "1": "El encargo abre en Presentado porque la correcci\u00f3n solo existe para lo que ya se present\u00f3.",
   "2": "La ventana pregunta en qu\u00e9 momento se corrige porque de eso depende la sanci\u00f3n: no es lo mismo corregir por iniciativa propia que despu\u00e9s de un requerimiento.",
   "3": "Con \u00abVoluntaria\u00bb la ventana estima la exposici\u00f3n si la correcci\u00f3n tocara todas las operaciones: la socia decide sabiendo el costo (P4). Es una estimaci\u00f3n, no una liquidaci\u00f3n oficial.",
   "4": "Se abre el encargo de correcci\u00f3n enlazado, con una copia de la matriz, el an\u00e1lisis y el texto, y el original sigue Presentado porque lo presentado no se toca (P5).",
   "5": "Entra el documentador porque la correcci\u00f3n empieza en la matriz.",
   "6": "La matriz de la correcci\u00f3n trae las operaciones del original y avisa que falta agregar la omitida.",
   "7": "Se agrega una fila porque la operaci\u00f3n omitida no estaba en lo presentado.",
   "8": "Al escribir el monto el sistema calcula la sanci\u00f3n sobre lo omitido, ya con la reducci\u00f3n del 50 %, porque la base es el valor de la operaci\u00f3n que falt\u00f3, no un porcentaje supuesto.",
   "9": "La operaci\u00f3n omitida es un egreso: Diego responde la casilla 66 con el dato del cliente, porque el sistema no asume que fue deducible.",
   "10": "El F1 declaraba una operaci\u00f3n menos que la matriz corregida: es una alerta, y con alertas abiertas la confirmaci\u00f3n pide una explicaci\u00f3n.",
   "11": "La matriz de la correcci\u00f3n queda confirmada y la explicaci\u00f3n, en la bit\u00e1cora.",
   "12": "En una correcci\u00f3n la ventana propone el concepto 2, reemplazo (RN-PT-107), y el n\u00famero de env\u00edo que sigue al de la declaraci\u00f3n original.",
   "13": "El XML sale con concepto 2 porque reemplaza lo ya presentado; el n\u00famero de env\u00edo va en el nombre del archivo.",
   "14": "Entra la socia porque la correcci\u00f3n tambi\u00e9n pasa por la compuerta de emisi\u00f3n.",
   "15": "La ficha muestra la emisi\u00f3n lista para aprobar.",
   "16": "La socia aprueba porque el sistema comprob\u00f3 que la correcci\u00f3n cambia algo y que el XML de reemplazo est\u00e1 generado.",
   "17": "Entra el gerente porque publicar es su paso.",
   "18": "La ficha de la correcci\u00f3n muestra el bot\u00f3n de publicar.",
   "19": "Antes de publicar, la ventana dice a qui\u00e9n le llega el aviso y la lista exacta de archivos: la versi\u00f3n queda inmutable, as\u00ed que se confirma a la vista.",
   "20": "Al publicar, el cliente ya puede presentar la correcci\u00f3n.",
   "21": "Entra el cliente porque la declaraci\u00f3n la presenta \u00e9l y el acuse lo carga \u00e9l.",
   "22": "El portal muestra la correcci\u00f3n como un encargo m\u00e1s, con su paso de acuses.",
   "23": "Se abre la carga del acuse de la DI.",
   "24": "Se elige el archivo del acuse porque el sistema valida NIT, a\u00f1o y formulario contra el encargo.",
   "25": "El n\u00famero del formulario queda como referencia del acuse.",
   "26": "El NIT y el a\u00f1o se copian tal como salen en el acuse: el sistema no lee el archivo, compara lo que la persona escribe con la obligaci\u00f3n (admite el NIT con su d\u00edgito de verificaci\u00f3n).",
   "28": "La fecha de presentaci\u00f3n se escribe porque queda en el registro.",
   "29": "Con el acuse cargado la correcci\u00f3n queda Presentada y la declaraci\u00f3n original pasa a Corregida: nadie en la firma marca la presentaci\u00f3n a mano."
  },
  "q": "Despu\u00e9s de presentar la declaraci\u00f3n informativa se descubre que falt\u00f3 una operaci\u00f3n. Hay que corregirla sin tocar lo presentado y saber cu\u00e1nto cuesta.",
  "r": "RN-PT-107 (corregir lo presentado con un encargo enlazado), ET 260-11 literal B numerales 3, 4 y 6 (omisi\u00f3n de operaciones y reducci\u00f3n del 50 %) y Resoluci\u00f3n 227 (concepto 2: reemplazo) [Verificar con asesor].",
  "s": "El sistema crea un encargo de correcci\u00f3n enlazado y deja intacto el original. El documentador agrega la operaci\u00f3n omitida y el sistema calcula la sanci\u00f3n sobre ese valor, con la reducci\u00f3n del 50 % por corregir antes del pliego. El XML se genera con concepto 2 (reemplazo). La socia aprueba, el gerente publica y la declaraci\u00f3n original pasa a Corregida solo cuando el cliente carga el acuse de la correcci\u00f3n."
 },
 "NV-B06": {
  "p": {
   "1": "El Resumen del encargo presentado trae la secci\u00f3n \u00abDespu\u00e9s de presentar\u00bb, con Corregir en cada obligaci\u00f3n que ya tiene acuse.",
   "2": "La ventana pregunta en qu\u00e9 momento se corrige porque de eso depende la sanci\u00f3n.",
   "3": "La estimaci\u00f3n usa 1 % del valor de las operaciones con tope 5.000 UVT porque la correcci\u00f3n voluntaria cae en el 260-11 A7 primera parte [Verificar con asesor]; el tope se calcula con la UVT de la sanci\u00f3n que traen los Par\u00e1metros, que no siempre es la del a\u00f1o gravable [Verificar con asesor].",
   "4": "Al cambiar a despu\u00e9s de requerimiento la estimaci\u00f3n sube: 4 % con tope 20.000 UVT porque el 260-11 A7 castiga m\u00e1s la correcci\u00f3n provocada por la DIAN [Verificar con asesor].",
   "5": "Se bloquea porque tras la liquidaci\u00f3n oficial o la resoluci\u00f3n sanci\u00f3n ya no procede corregir: el camino es el recurso (RN-PT-107)."
  },
  "q": "La socia quiere saber cu\u00e1nto cuesta corregir el informe local presentado seg\u00fan el momento en que se corrige, y cu\u00e1ndo la correcci\u00f3n ya no procede.",
  "r": "RN-PT-107 y ET 260-11 literal A7: correcci\u00f3n que cambia m\u00e9todo, precio, comparabilidad o rango paga 1 % con tope 5.000 UVT; tras requerimiento o pliego 4 % con tope 20.000 UVT [Verificar con asesor].",
  "s": "El sistema estima la exposici\u00f3n seg\u00fan el momento elegido (voluntaria o despu\u00e9s de requerimiento) con las tarifas, topes y UVT de los Par\u00e1metros del a\u00f1o, y no deja abrir la correcci\u00f3n cuando ya hubo liquidaci\u00f3n oficial o resoluci\u00f3n sanci\u00f3n."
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
   "1": "El tablero abre con las columnas del flujo: la tarjeta est\u00e1 donde el flujo la tiene.",
   "10": "Entra el administrador del cliente para probar que el l\u00edmite de rol se aplica aunque el cliente no vea el tablero en su portal.",
   "11": "La petici\u00f3n forzada se rechaza porque el cliente no mueve tareas del tablero (RN-PT-95): la validaci\u00f3n est\u00e1 en el servidor, no solo en la pantalla.",
   "2": "Al arrastrar hacia atr\u00e1s el tablero no mueve la tarjeta y responde \u00abLa tarjeta la mueve el flujo: complete el paso o devu\u00e9lvalo desde la tarea\u00bb; el intento queda en la bit\u00e1cora.",
   "3": "Se abre la tarjeta porque lo que se puede hacer con el paso est\u00e1 en la tarea.",
   "4": "Reabrir actividad se rechaza porque el paso anterior es la compuerta C-ARR y ya est\u00e1 aprobada: esa decisi\u00f3n es del socio y se revierte en la ficha del encargo, con su propio registro.",
   "5": "Se cierra la tarea: nada cambi\u00f3.",
   "6": "La tarea de COMERCIAL EJEMPLO est\u00e1 en la compuerta C-ARR: una compuerta ofrece dos salidas, Aprobado y Devuelto.",
   "7": "Devuelto pide el motivo porque una devoluci\u00f3n sin explicaci\u00f3n no le dice al responsable qu\u00e9 corregir.",
   "8": "Sin motivo no devuelve: el mensaje pide escribirlo y la tarea sigue en la compuerta.",
   "9": "Con motivo la tarea vuelve al paso anterior, Solicitar insumos al cliente, y el motivo queda en el registro de la tarea."
  },
  "q": "El gerente quiere devolver una tarea dejando claro el motivo, y el sistema debe impedir que la tarjeta retroceda por fuera del flujo.",
  "r": "La tarjeta la mueve el flujo: una tarea solo vuelve atr\u00e1s por la salida Devuelto de una compuerta, con motivo (RN-PT-110). Una compuerta ya aprobada no se devuelve desde la tarea: C-ARR la revierte el socio en la ficha (RN-PT-105). RN-PT-95: el cliente no opera el tablero.",
  "s": "El sistema no mueve la tarjeta que se arrastra; rechaza reabrir un paso anterior a C-ARR aprobada y dice d\u00f3nde se revierte; en la compuerta ofrece la salida Devuelto, pide el motivo, no devuelve sin \u00e9l y deja el motivo en la tarea; rechaza cualquier intento del cliente de mover tarjetas."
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
  "q": "Mario, administrador del cliente, necesita saber por qu\u00e9 dos de sus archivos no entraron, y la firma necesita enterarse sin que nadie los use por error.",
  "s": "El sistema revisa cada archivo cuando el cliente lo carga desde su portal: rechaza el PDF protegido porque no se puede leer y rechaza el de cero bytes. Ninguno entra al expediente; el motivo queda en la lista del cliente y el mismo aviso le llega a la firma con el nombre de quien carg\u00f3.",
  "r": "RN-PT-42: todo archivo recibe huella SHA-256, que no sirve sobre cero bytes ni sobre contenido cifrado; los insumos los carga el cliente por su portal, no la firma en su nombre.",
  "p": {
   "1": "El portal abre la secci\u00f3n Archivos para la firma porque los insumos los carga quien los tiene, el cliente, y no alguien de la firma en su nombre.",
   "2": "Se abre el selector porque toda carga se revisa antes de guardarse como soporte.",
   "3": "El PDF protegido se rechaza porque el sistema no puede leerlo ni extraer cifras: un soporte que nadie puede abrir no sirve como evidencia ante la DIAN.",
   "4": "El aviso se cierra y el archivo queda en la lista de Mario como rechazado con su motivo: el intento se conserva aunque no entre al expediente.",
   "5": "Se abre el selector de nuevo porque cada archivo se eval\u00faa por separado: el rechazo anterior no afecta al siguiente.",
   "6": "El archivo de cero bytes se rechaza porque no tiene contenido que respaldar: la huella SHA-256 de RN-PT-42 no identificar\u00eda ning\u00fan documento real.",
   "7": "Los dos quedan en la lista de Mario con su motivo y ninguno en Cargado: la solicitud sigue pendiente para \u00e9l.",
   "8": "Entra el gerente porque el aviso de un archivo que no entr\u00f3 tambi\u00e9n es de la firma: sin \u00e9l, la firma seguir\u00eda esperando un insumo que el cliente cree entregado.",
   "9": "La firma ve los dos avisos con el nombre de quien los carg\u00f3: solo lee lo que lleg\u00f3, no sube ni reemplaza archivos del cliente."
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
   "1": "La pesta\u00f1a Formularios trae el expediente del encargo porque all\u00ed est\u00e1n los archivos que el cliente envi\u00f3, cada uno con su RI-nn, su versi\u00f3n y su huella.",
   "2": "Mover est\u00e1 en la fila del archivo, y solo para gerente y socio, porque cambiar un insumo de encargo es una decisi\u00f3n de quien responde por el expediente.",
   "3": "La lista deja elegir cualquier encargo para probar la frontera: la validaci\u00f3n real ocurre al intentar mover, en el servidor.",
   "4": "Se bloquea el movimiento porque INDUSTRIAS MUESTRA es otro cliente: la regla inviolable 1 impide que un documento cruce entre clientes aunque la misma firma los atienda. El mensaje nombra los dos clientes y el intento queda en la bit\u00e1cora.",
   "5": "Al elegir la entidad del grupo el destino es v\u00e1lido porque comparte cliente o grupo con el origen; RN-PT-34 exige que cada archivo quede con su entidad correcta.",
   "6": "El archivo pasa al encargo ENC-25-010 con su huella y all\u00ed recibe su propio RI-nn; el origen lo muestra como Movido porque el principio P2 conserva la trazabilidad de d\u00f3nde estuvo."
  },
  "q": "El gerente quiere mover un insumo que el cliente carg\u00f3 en la entidad equivocada del grupo al encargo correcto, sin pedirlo de nuevo al cliente y sin que cruce a otro cliente.",
  "r": "Regla inviolable 1 de ECOREX (aislamiento por tenant y por cliente), RN-PT-34 unidad de entidad y principio P2: el origen conserva el registro como Movido, no borrado.",
  "s": "Cada archivo del expediente trae su bot\u00f3n Mover. El sistema comprueba el destino al mover: bloquea cualquier otro cliente con un mensaje que nombra los dos clientes y anota el intento en la bit\u00e1cora; si el destino es del mismo cliente o grupo, el archivo queda en el origen como Movido, con fecha y autor, y en el destino entra con su propio RI-nn, la misma huella y la nota de d\u00f3nde vino."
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
   "3": "Transferir pide un motivo porque cambiar qui\u00e9n administra el portal del cliente es una decisi\u00f3n que debe poder explicarse despu\u00e9s: el motivo queda en la bit\u00e1cora.",
   "4": "Sin motivo la transferencia no se hace: Paula sigue como colaboradora y el intento no cambia nada.",
   "5": "Al transferir, Paula queda como C-ADM y Mario pierde el acceso porque la transferencia y la revocaci\u00f3n van juntas; lo que Mario envi\u00f3 sigue a su nombre en la bit\u00e1cora (P2)."
  },
  "q": "El gerente quiere pasar el rol de administradora del cliente a otra persona cuando la actual renuncia, sin que el cliente quede ni un momento sin administrador.",
  "r": "Pr\u00e1ctica de control interno extendida del caso H05: nunca hay un cliente sin C-ADM; RN-PT-98 acceso externo con vencimiento; las invitaciones son de la empresa y conservan qui\u00e9n las hizo.",
  "s": "El sistema bloquea revocar a la administradora actual mientras sea la \u00fanica, exige transferir primero el rol y pide el motivo; deja vigentes las invitaciones que ella hizo con su autor\u00eda en la bit\u00e1cora y le quita el acceso al completar la transferencia."
 },
 "NV-D05": {
  "p": {
   "1": "El paso 3 del portal no ofrece cargar acuses porque el orden del encargo es emitir, publicar, presentar y luego dejar el acuse; la pantalla sigue ese orden.",
   "2": "La petici\u00f3n forzada se bloquea diciendo qu\u00e9 falta y qui\u00e9n lo tiene porque la validaci\u00f3n vive en el servidor, no en que el bot\u00f3n est\u00e9 o no a la vista.",
   "6": "Publicar est\u00e1 apagado porque sin C-EMI aprobada por la socia no existe un informe emitido que la firma pueda entregar al cliente; el bot\u00f3n lo dice al pasar el cursor.",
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
   "10": "El sistema guarda la respuesta y pide reenviar el formulario porque la observaci\u00f3n pasa a Respondida, no a Cerrada: s\u00f3lo la firma cierra tras revisar el dato.",
   "11": "El sistema cambia al gerente porque revisar la respuesta y decidir si el dato qued\u00f3 bien es tarea de la firma.",
   "12": "La pantalla de formularios abre con la MAT reenviada porque el flujo vuelve a la firma tras la respuesta del cliente.",
   "13": "La observaci\u00f3n dice que el dato no cambi\u00f3 porque el sistema compar\u00f3 el valor guardado al observar con el valor recibido: son iguales, y lo se\u00f1ala para que el gerente no cierre a ciegas.",
   "14": "El gerente reabre la observaci\u00f3n porque la respuesta no corrigi\u00f3 el campo; el historial conserva la respuesta del cliente y la reapertura con su motivo (P2, P3).",
   "2": "La MAT abre en modo revisi\u00f3n porque el gerente revisa lo enviado por el cliente campo por campo antes de aceptarlo.",
   "3": "Aparece el cuadro de observaci\u00f3n sobre Contratos porque la firma observa por campo para que el cliente sepa exactamente qu\u00e9 corregir.",
   "4": "La observaci\u00f3n queda abierta sobre el campo porque el sistema guarda el valor actual del dato: con \u00e9l comparar\u00e1 cuando el cliente responda.",
   "5": "Devolver abre la ventana de confirmaci\u00f3n porque la firma debe ver, antes de devolver, que el cliente solo podr\u00e1 cambiar el campo observado; la nota adicional es opcional.",
   "6": "La MAT vuelve al cliente en Devuelto con la observaci\u00f3n por campo porque RN-PT-104 y el flujo del formulario devuelven el insumo para corregirlo; el aviso no lleva cifras (RN-PT-96).",
   "7": "El sistema cambia al administrador del cliente porque la respuesta a la observaci\u00f3n es una acci\u00f3n del portal.",
   "8": "La MAT devuelta abre mostrando la observaci\u00f3n en el campo Contratos porque el cliente debe ver qu\u00e9 se le pidi\u00f3 y d\u00f3nde.",
   "9": "Se abre el cuadro de respuesta porque el cliente puede explicar, pero la respuesta no equivale a corregir: el estado destino es Respondida."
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
   "4": "Se pasa a Emisi\u00f3n y entregables, donde sigue publicada la versi\u00f3n 1 con el nombre anterior.",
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
   "15": "La pesta\u00f1a Emisi\u00f3n y entregables muestra el bot\u00f3n de publicar.",
   "16": "Antes de publicar, la ventana dice a qui\u00e9n le llega el aviso y la lista exacta de archivos: la versi\u00f3n queda inmutable, as\u00ed que se confirma a la vista.",
   "17": "La versi\u00f3n 2 sale con el nombre nuevo y la 1 conserva el anterior porque cada versi\u00f3n dice la verdad de su fecha."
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
   "11": "La ventana se abre porque la matriz estaba confirmada; la revisi\u00f3n se hace al pulsar Generar.",
   "12": "El paquete no se genera porque las celdas que rechaz\u00f3 la DIAN siguen sin corregir: la ventana dice cu\u00e1les.",
   "13": "Se cierra la ventana para corregir las celdas en la matriz.",
   "14": "Al cambiar el monto de la fila 2 la celda deja de estar marcada y la bit\u00e1cora guarda el valor anterior y el nuevo.",
   "15": "Lo mismo con la fila 3: cada celda se libera solo cuando su dato cambia.",
   "16": "Los montos cambiaron, as\u00ed que la matriz qued\u00f3 sin confirmar: se confirma de nuevo antes del paquete.",
   "17": "Se propone el env\u00edo n.\u00ba 2 porque el n.\u00ba 1 ya se us\u00f3 con el archivo que la DIAN rechaz\u00f3.",
   "18": "El paquete queda en la lista con su n\u00famero, qui\u00e9n lo gener\u00f3 y el nombre del XML; la bit\u00e1cora guarda el mismo dato.",
   "19": "Se pasa al documento porque el informe cita los montos de la matriz y tiene que coincidir con ella.",
   "20": "La verificaci\u00f3n cruzada se repite porque la matriz cambi\u00f3 despu\u00e9s de la verificaci\u00f3n anterior (RN-PT-86).",
   "21": "Entra calidad porque una versi\u00f3n nueva no se aprueba sin que alguien distinto de quien corrigi\u00f3 revise la correcci\u00f3n.",
   "22": "La ficha muestra que la versi\u00f3n 2 est\u00e1 corregida y espera la revisi\u00f3n de calidad.",
   "23": "El sistema le muestra a calidad qu\u00e9 cambi\u00f3 frente a la versi\u00f3n 1 porque se revisa la diferencia, no todo el encargo otra vez.",
   "24": "Con la conclusi\u00f3n escrita la correcci\u00f3n queda revisada y la versi\u00f3n puede ir a la socia.",
   "25": "Entra la socia porque la emisi\u00f3n de la versi\u00f3n 2 necesita su aprobaci\u00f3n.",
   "26": "La ficha muestra la compuerta de emisi\u00f3n lista, sin pendientes.",
   "27": "La socia aprueba de nuevo porque el sistema ya comprob\u00f3 que hubo correcci\u00f3n y que calidad la revis\u00f3.",
   "28": "Entra el gerente porque publicar es su paso.",
   "29": "El documento muestra el bot\u00f3n de publicar porque la emisi\u00f3n est\u00e1 aprobada.",
   "30": "Antes de publicar, la ventana dice a qui\u00e9n le llega el aviso y la lista exacta de archivos: la versi\u00f3n queda inmutable, as\u00ed que se confirma a la vista.",
   "31": "La versi\u00f3n 2 se publica con el XML corregido y la versi\u00f3n 1 queda Reemplazada, sin borrarse.",
   "32": "Entra el cliente porque el XML nuevo lo env\u00eda \u00e9l.",
   "33": "El portal abre la presentaci\u00f3n con las respuestas anteriores a la vista.",
   "34": "Se abre la carga de la respuesta del segundo env\u00edo.",
   "35": "El sistema lee EXITOSO y lo registra como intento 2 sobre la versi\u00f3n 2; la DI sigue Pendiente porque falta presentar el Formulario 120 y cargar su acuse."
  },
  "q": "La DIAN rechaz\u00f3 el XML del formato 1125 a cuatro d\u00edas h\u00e1biles del vencimiento. El cliente necesita un XML que s\u00ed pase y la firma necesita saber exactamente qu\u00e9 corregir.",
  "r": "RN-PT-81 (paquete de soporte de la DI), RN-PT-106 (lo publicado no se edita: se emite una versi\u00f3n nueva con motivo) y RN-PT-93 (segregaci\u00f3n: quien corrige no se revisa). La firma no env\u00eda el XML ni registra respuestas de la DIAN.",
  "s": "La respuesta la carga quien envi\u00f3 el XML, el cliente. El sistema lee los errores por casilla, marca las celdas en la matriz, pone el sem\u00e1foro en rojo y avisa a la firma; no cambia el estado de la DI. Mientras las celdas no cambien, el paquete no se genera. El XML corregido sale en una versi\u00f3n nueva: el documentador corrige, calidad revisa la correcci\u00f3n, la socia aprueba y el gerente publica. Cada intento queda con su respuesta y con quien la carg\u00f3."
 },
 "NV-F02": {
  "p": {
   "1": "Al adelantar un d\u00eda se cumple la fecha del hito (tres d\u00edas h\u00e1biles antes del vencimiento) y el proceso diario crea la tarea.",
   "2": "Se cierra el reloj para ir a ver la tarea.",
   "3": "El Programador de flujos tiene el bot\u00f3n que corre el proceso diario a mano.",
   "4": "Correr otra vez el proceso no crea otra tarea: es una por encargo.",
   "5": "La tarea est\u00e1 en la primera columna del tablero Precios de Transferencia: es una tarea com\u00fan del sistema, sin flujo.",
   "6": "La tarea es del gerente del encargo y dice qu\u00e9 verificar y cu\u00e1ndo vence la declaraci\u00f3n; su bot\u00f3n fijo lleva al encargo.",
   "7": "El bot\u00f3n abre la ficha del encargo, donde est\u00e1n el cliente y sus datos.",
   "8": "En Flujos y tareas el aviso de RUT e IFE figura Enviado, con el n\u00famero de la tarea que lo atiende."
  },
  "q": "Que el gerente se entere a tiempo de que hay que verificar el RUT y la firma electr\u00f3nica del representante antes de presentar.",
  "r": "RN-PT-23: hito RUT e IFE verificados a m\u00e1s tardar 3 d\u00edas h\u00e1biles antes del vencimiento (Res. DIAN 227 de 2025, art. 1.6.4.10 seg\u00fan la nota 06). Los d\u00edas son una opci\u00f3n del a\u00f1o.",
  "s": "El proceso diario crea una sola vez la tarea \u00abVerificar RUT e IFE del representante\u00bb el d\u00eda del hito, a nombre del gerente del encargo, con un bot\u00f3n que lleva al encargo; la muestra en el tablero y en Flujos y tareas, y la deja en la bit\u00e1cora."
 },
 "NV-F03": {
  "p": {
   "2": "La ventana dice de qu\u00e9 formulario se copian los datos porque el acuse solo sirve si corresponde a esa obligaci\u00f3n.",
   "3": "El cliente elige por error el archivo de otra declaraci\u00f3n: es el descuido real que este control atrapa.",
   "5": "El NIT y el a\u00f1o se copian tal como salen en el acuse: el sistema no lee el archivo, compara lo que la persona escribe con la obligaci\u00f3n (admite el NIT con su d\u00edgito de verificaci\u00f3n).",
   "8": "Se rechaza con las dos diferencias porque un acuse ajeno no prueba la presentaci\u00f3n de esta obligaci\u00f3n; la DI sigue Pendiente y el intento queda registrado."
  },
  "q": "Que el sistema rechace un acuse de la DIAN de otro NIT o de otro a\u00f1o antes de que cambie el estado de la obligaci\u00f3n.",
  "r": "NIT y a\u00f1o gravable del acuse deben coincidir con la obligaci\u00f3n (RN-PT-34, unidad de entidad); se admite el NIT con su d\u00edgito de verificaci\u00f3n y el tipo de formulario no se revisa; el estado Presentada solo nace con un acuse v\u00e1lido.",
  "s": "El sistema compara el NIT, el a\u00f1o y la fecha que la persona copi\u00f3 del acuse con la obligaci\u00f3n del encargo, rechaza la carga listando cada diferencia, deja el intento en la bit\u00e1cora y la DI no cambia de estado."
 },
 "NV-F04": {
  "p": {
   "1": "La ficha abre en Presentado con sus acuses porque el requerimiento s\u00f3lo puede recaer sobre una obligaci\u00f3n ya presentada ante la DIAN.",
   "2": "Se abre el registro del requerimiento con la fecha de notificaci\u00f3n porque de ella depende el plazo de respuesta, que la ventana calcula con los meses del a\u00f1o.",
   "3": "Nace el encargo ENC-25-008-R1 porque la atenci\u00f3n se gestiona aparte, con su plazo y tareas, mientras el original queda como evidencia inmutable (RN-PT-107, P5).",
   "4": "Se bloquea subir archivos al expediente original porque est\u00e1 congelado: lo que se present\u00f3 debe poder compararse con lo que la DIAN tiene; los soportes nuevos van al encargo de respuesta.",
   "5": "La consola t\u00e9cnica se cierra sin cambios porque la petici\u00f3n rechazada no alter\u00f3 el expediente.",
   "6": "La ficha abre mostrando el requerimiento registrado y el enlace al encargo de respuesta porque el original conserva la referencia sin modificarse.",
   "7": "Corregir sigue disponible: la ventana pregunta en qu\u00e9 momento se corrige.",
   "8": "Se elige voluntaria para comprobar que el sistema no la admite con un requerimiento abierto.",
   "9": "Se rechaza porque la DIAN ya requiri\u00f3 esa obligaci\u00f3n: la correcci\u00f3n dej\u00f3 de ser voluntaria y debe abrirse como posterior al requerimiento, que cuesta m\u00e1s (260-11 A7) [Verificar con asesor]."
  },
  "q": "La socia quiere atender un requerimiento ordinario de la DIAN sobre un informe ya presentado, con el expediente original congelado y un encargo de respuesta con plazo propio.",
  "r": "RN-PT-107 y principio P5: lo presentado no se toca, se atiende desde un encargo enlazado; ET 260-11 A7: tras requerimiento la correcci\u00f3n paga 4 % con tope 20.000 UVT [Verificar con asesor].",
  "s": "El sistema registra el requerimiento con su fecha y su n\u00famero, crea un encargo de respuesta enlazado con plazo y tarea, bloquea cualquier cambio sobre el expediente original y no deja abrir una correcci\u00f3n voluntaria de esa obligaci\u00f3n."
 },
 "NV-G01": {
  "p": {
   "1": "El Programador de flujos tiene el bot\u00f3n \u00abRevisar vencidas ahora\u00bb, que corre el proceso diario sin esperar al d\u00eda siguiente.",
   "2": "El proceso dispara tres flujos marcados tard\u00edos, cada uno con la fecha que le tocaba, y deja dos Por revisar porque sus encargos ya pasaron la primera etapa.",
   "3": "La ventana de la programaci\u00f3n explica por qu\u00e9 qued\u00f3 Por revisar y ofrece omitirla o dispararla.",
   "4": "Omitir pide el motivo porque dejar de crear una tarea es una decisi\u00f3n que debe quedar explicada.",
   "5": "Sin motivo no se omite: la programaci\u00f3n sigue Por revisar.",
   "6": "Con motivo queda Omitida y el motivo va a la bit\u00e1cora del encargo; no se crea tarea.",
   "7": "Repetir el proceso no dispara nada: cada programaci\u00f3n sale una sola vez (P7).",
   "8": "La pesta\u00f1a Flujos y tareas del encargo dice que el flujo sali\u00f3 tarde y en qu\u00e9 fecha le tocaba."
  },
  "q": "Que, al volver el proceso diario tras diez d\u00edas sin correr, lo vencido salga una sola vez como tard\u00edo y lo que perdi\u00f3 sentido lo decida el gerente.",
  "r": "Principios P7 idempotencia y P10 reanudar sin r\u00e1faga: cada programaci\u00f3n vencida dispara una vez, con la fecha que le tocaba. Si el encargo ya pas\u00f3 la primera etapa, el disparo atrasado queda Por revisar y solo se omite con motivo.",
  "s": "El proceso diario revisa las programaciones vencidas, dispara una sola vez las que todav\u00eda sirven y las marca como tard\u00edas con su fecha original; las de encargos que ya pasaron la primera etapa quedan Por revisar, y el gerente las omite con motivo o las dispara. Al correr otra vez no repite nada."
 },
 "NV-G02": {
  "p": {
   "1": "El programador abre con las programaciones por obligaci\u00f3n porque desde all\u00ed se dispara manualmente un flujo y se ve su llave.",
   "2": "La programaci\u00f3n de la DI abre mostrando su estado y su pr\u00f3ximo disparo porque la prueba necesita una programaci\u00f3n concreta que disparar dos veces.",
   "3": "El primer disparo crea la tarea T-PT-0028 en el tablero porque la programaci\u00f3n estaba pendiente y la llave no exist\u00eda todav\u00eda.",
   "4": "El reintento con la misma llave no crea otra tarea porque el principio P7 reconoce el disparo ya hecho y devuelve la tarea existente.",
   "5": "La consola t\u00e9cnica se cierra mostrando dos peticiones y una sola tarea, prueba de que la segunda fue absorbida por la idempotencia.",
   "6": "El tablero muestra una sola tarjeta de la DI porque s\u00f3lo hubo una creaci\u00f3n; el reintento qued\u00f3 en la bit\u00e1cora sin efecto sobre el tablero."
  },
  "q": "El gerente quiere una sola tarea en el tablero aunque el disparo del flujo se reintente por un error de red que ocult\u00f3 la primera respuesta.",
  "r": "Principio P7 idempotencia: la llave encargo m\u00e1s obligaci\u00f3n m\u00e1s programaci\u00f3n identifica el disparo; regla inviolable 4 de ECOREX: la creaci\u00f3n de la tarea y su registro van en una transacci\u00f3n.",
  "s": "El sistema crea la tarea en el primer disparo y guarda su llave; cuando llega el reintento con la misma llave reconoce que ya existe y responde con la tarea creada en vez de abrir otra."
 },
 "NV-G03": {
  "p": {
   "1": "El tablero abre con la tarjeta de EMPRESA DEMO, que sigue su flujo.",
   "10": "Restaurar devuelve la tarjeta porque el archivado fue un cambio de estado reversible, no una eliminaci\u00f3n.",
   "11": "La ficha se cierra y la alerta desaparece.",
   "12": "El tablero muestra la tarjeta otra vez, con su historial completo.",
   "2": "La tarea muestra el bot\u00f3n Archivar, como cualquier tarea del sistema.",
   "3": "Archivar pregunta antes porque saca la tarea del tablero.",
   "4": "No se archiva: la tarea sigue un flujo de Precios de Transferencia y se cierra cuando el flujo termina o cuando se cancela el encargo.",
   "5": "Se cierra la tarea: la tarjeta sigue en su columna.",
   "6": "La tarea de FARMA DEMOSTRATIVA ya termin\u00f3 su flujo: es una tarea m\u00e1s del tablero.",
   "7": "El sistema vuelve a pedir confirmaci\u00f3n.",
   "8": "Ahora s\u00ed se archiva: sale del tablero pero no se borra (soft-delete); sigue existiendo con su historial.",
   "9": "El encargo muestra la alerta de tarea archivada porque el principio P6 obliga a avisar cuando una tarea suya deja de estar visible."
  },
  "q": "Que nadie saque del tablero, archiv\u00e1ndola, una tarea que todav\u00eda sigue su flujo; y que la que s\u00ed se archiva nunca se pierda.",
  "r": "La tarea de un flujo de Precios de Transferencia se cierra cuando el flujo termina o cuando se cancela el encargo: mientras corre no se archiva ni se saca del tablero. Principio P2 nada se borra (regla inviolable 5 de ECOREX, soft-delete) y principio P6: el encargo avisa cuando una tarea suya deja de estar visible.",
  "s": "El sistema pide confirmaci\u00f3n para archivar. Con el flujo en marcha lo rechaza y dice por qu\u00e9. Con el flujo terminado archiva la tarjeta sin borrarla, muestra en el encargo la alerta de tarea archivada y, al restaurarla, la devuelve al tablero con su historial."
 },
 "NV-G04": {
  "p": {
   "1": "El an\u00e1lisis abre en el F-C3 porque la justificaci\u00f3n del m\u00e9todo se decide antes de redactar nodos: la IA no puede elegirlo (RN-PT-60).",
   "10": "El reintento trae el borrador con una cifra marcada [[validaci\u00f3n]] porque RN-PT-82 se\u00f1ala toda cifra sin fuente; RN-PT-84 lo deja como borrador de IA pendiente de aceptar.",
   "11": "Aceptar el borrador pasa el 2.2 a En revisi\u00f3n porque RN-PT-84 exige la aceptaci\u00f3n humana del texto, pero la marca de validaci\u00f3n sigue abierta.",
   "12": "Se bloquea aprobar porque RN-PT-82 no permite aprobar un nodo con marcas [[validaci\u00f3n]] sin resolver: alguien debe poner la fuente o quitar la cifra.",
   "2": "La justificaci\u00f3n se escribe a mano porque RN-PT-61 exige los cuatro criterios y el descarte de los otros m\u00e9todos como decisi\u00f3n de una persona.",
   "3": "Los motivos tipo de la biblioteca se cargan s\u00f3lo como sugerencia porque la IA y la biblioteca proponen; el documentador decide y revisa antes de guardar (RN-PT-60).",
   "4": "El F-C3 se guarda y el an\u00e1lisis econ\u00f3mico queda completo porque m\u00e9todo, parte analizada y PLI quedaron decididos por una persona con justificaci\u00f3n completa.",
   "5": "Se va a Formularios porque all\u00ed est\u00e1 el laboratorio de novedades de la maqueta, que permite provocar la falla del proveedor de IA a voluntad.",
   "6": "El laboratorio anuncia que el pr\u00f3ximo pedido a la IA no se completar\u00e1: la prueba necesita reproducir un tiempo agotado del proveedor de forma controlada.",
   "7": "El documento abre con las secciones y su estado porque el borrador de IA se pide por nodo.",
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
   "1": "La matriz es el origen del XML: cada fila es un registro de la hoja 2 del formato 1125, por eso el chequeo se abre desde all\u00ed.",
   "2": "El XML se muestra antes de descargar para que el documentador vea el nombre Dmuisca_, la cabecera y los registros item tal como los pide el anexo.",
   "3": "Aparece el bot\u00f3n Chequear porque lo que se presenta es el archivo, no la matriz; la lista R1125 de la matriz no garantiza que el archivo descargado siga vigente.",
   "4": "Pasa sin errores porque el archivo sali\u00f3 de la matriz vigente: codificaci\u00f3n ISO-8859-1, nombre y cabecera correctos, documentos 42 y 43 bien usados y CantReg cuadrado (R1125-11, R1125-14).",
   "5": "Cada chequeo muestra su detalle porque RN-PT-50 exige saber que regla se evaluo; los que no aplican dicen el motivo en vez de darse por cumplidos."
  },
  "q": "Asegurarse de que el archivo XML del formato 1125 que se va a presentar est\u00e1 bien formado, cumple las reglas del formato y corresponde a la matriz vigente.",
  "r": "Anexo t\u00e9cnico T6.3 del formato 1125 (Res. DIAN 227 de 2025) y RN-PT-50 con las reglas R1125 que se pueden ver en el archivo, m\u00e1s el chequeo X15 de cuadre con la matriz (regla de la maqueta).",
  "s": "Al descargar el XML el sistema ofrece revisarlo: estructura del archivo seg\u00fan el anexo, reglas R1125 visibles en el XML y cuadre con la matriz vigente. Cada chequeo dice si cumple, incumple o no aplica y por qu\u00e9. No reemplaza al prevalidador de la DIAN."
 },
 "OP02": {
  "p": {
   "1": "Se abre la matriz porque es la fuente \u00fanica de la que se arma el XML del formato 1125 (RN-PT-80).",
   "2": "Ver el XML permite confirmar que el archivo a descargar trae los 3 registros que la matriz tiene en ese momento.",
   "3": "La descarga queda registrada con nombre y fecha porque el sistema necesita saber contra que versi\u00f3n de la matriz se arm\u00f3 el archivo.",
   "4": "Cerrar el XML no lo invalida; el archivo descargado conserva su huella para compararlo despu\u00e9s con la matriz vigente.",
   "5": "La fila nueva en la matriz es un cambio al dato can\u00f3nico: a partir de aqu\u00ed el XML descargado deja de corresponder (RN-PT-81).",
   "6": "El monto completa la operaci\u00f3n y cambia la suma total, que es uno de los tres datos que el chequeo X15 compara con el archivo.",
   "8": "Incumple un chequeo porque X15 encuentra 4 operaciones en la matriz y 3 en el XML: el archivo ya no refleja el dato can\u00f3nico (RN-PT-81).",
   "9": "Regenerar desde la matriz pasa sin errores porque el XML se arma de nuevo con las 4 operaciones y CantReg y ValorTotal recalculados (R1125-14).",
   "7": "La fila nueva es un egreso: hay que responder la casilla 66 para que la matriz quede sin errores y el XML se pueda regenerar."
  },
  "q": "Detectar que un XML ya descargado qued\u00f3 viejo porque la matriz cambio despu\u00e9s, y regenerarlo desde la matriz antes de presentarlo.",
  "r": "RN-PT-80 y RN-PT-81: las cifras salen de una sola fuente y un cambio en el dato can\u00f3nico desactualiza los entregables que lo usan; chequeo X15 de la maqueta.",
  "s": "Guarda la huella del XML descargado; al agregar una operaci\u00f3n a la matriz, el chequeo X15 compara n\u00famero de operaciones, suma y a\u00f1o, marca el archivo como desactualizado y ofrece regenerarlo para que vuelva a cuadrar con la matriz."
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
   "1": "Se abre el encargo porque la bit\u00e1cora es por encargo: cada evento queda ligado al expediente que lo produjo.",
   "2": "Se confirma la matriz porque el paquete solo se arma sobre una matriz que la firma dio por buena; cualquier cambio posterior la deja otra vez sin confirmar.",
   "3": "La ventana pide el concepto (inicial o reemplazo) y el n\u00famero de env\u00edo porque ese n\u00famero es un consecutivo del cliente ante la DIAN y va en el nombre del archivo.",
   "4": "El paquete se genera poco despu\u00e9s de las 08:00: ese evento es el que se busca en la bit\u00e1cora.",
   "5": "La bit\u00e1cora muestra la hora Colombia porque es la zona del tenant; as\u00ed la firma y el cliente leen la misma hora que marca su reloj.",
   "6": "Al cambiar a UTC la hora sube cinco (de las 08 a las 13) porque Colombia es UTC-5 todo el a\u00f1o; el instante guardado es uno solo y solo cambia la forma de mostrarlo."
  },
  "q": "Ver que la bit\u00e1cora guarda la hora exacta de cada evento y la puede mostrar en hora Colombia o en UTC sin ambig\u00fcedad.",
  "r": "Regla 9 de ECOREX (zona horaria del tenant m\u00e1s UTC para toda fecha) y pr\u00e1ctica de la firma de bit\u00e1cora auditable con usuario y fecha (RN-PT-97).",
  "s": "Al generar el paquete el sistema registra el evento con fecha y hora en UTC y lo presenta en hora Colombia (UTC-5, sin horario de verano); el selector cambia la vista a UTC y muestra cinco horas m\u00e1s para el mismo instante."
 },
 "OP05": {
  "p": {
   "2": "C-EMI se aprueba porque no hay hallazgos A abiertos, residuos ni documento fuera de Candidato; sin esta compuerta no se publica.",
   "5": "Antes de publicar, la ventana dice a qui\u00e9n le llega el aviso y la lista exacta de archivos: la versi\u00f3n queda inmutable, as\u00ed que se confirma a la vista.",
   "6": "Se publica antes de mover el reloj porque el cliente necesita la versi\u00f3n para presentar.",
   "9": "Se fija 23:40 porque la prueba busca el caso l\u00edmite: a\u00fan dentro del d\u00eda colombiano, pero ya en el d\u00eda siguiente en UTC.",
   "10": "Las 23:40 de Colombia son las 04:40 UTC del 17/09: un sistema que contara el plazo en UTC dir\u00eda que ya venci\u00f3.",
   "17": "El NIT y el a\u00f1o se copian tal como salen en el acuse: el sistema no lee el archivo, compara lo que la persona escribe con la obligaci\u00f3n (admite el NIT con su d\u00edgito de verificaci\u00f3n).",
   "20": "Queda en plazo porque el vencimiento es una fecha del calendario colombiano sin hora (RN-PT-20): la presentaci\u00f3n del 16/09 es del 16/09 a cualquier hora.",
   "22": "La bit\u00e1cora muestra 16/09 23:40 hora Colombia porque es la zona del tenant y la que usan la DIAN y el cliente.",
   "23": "En UTC dice 17/09 04:40 porque el instante se guarda en UTC; cambia la vista, no el hecho ni el plazo."
  },
  "q": "Comprobar que un acuse cargado a las 23:40 del d\u00eda del vencimiento cuenta como en plazo aunque en UTC ya sea el d\u00eda siguiente.",
  "r": "RN-PT-20 (vencimiento = d\u00eda h\u00e1bil del calendario colombiano, sin hora) y regla 9 de ECOREX: fecha del tenant para contar el plazo, UTC para el registro.",
  "s": "Aprueba C-EMI, publica, adelanta el reloj al 16/09/2026 23:40 y, cuando la cliente carga el acuse con fecha de presentaci\u00f3n 16/09, compara esa fecha colombiana con el vencimiento: en plazo. La bit\u00e1cora guarda el registro como 17/09 04:40 UTC."
 },
 "OP06": {
  "p": {
   "1": "Equipo y suplencias muestra socio, gerente y documentador por encargo porque la segregaci\u00f3n de C-EMI se eval\u00faa con esos roles (RN-PT-93).",
   "2": "Nueva suplencia abre el formulario con suplente, fechas y motivo porque una delegaci\u00f3n sin fechas ni motivo no ser\u00eda auditable.",
   "3": "La lista solo ofrece a Ricardo porque la revisi\u00f3n independiente del socio no puede recaer en un gerente ni en el documentador (RN-PT-93); el suplente se elige, no viene marcado.",
   "4": "Queda Vigente porque las fechas no superan 60 d\u00edas ni se cruzan con otra suplencia; vencera sola el 31/07 sin intervenci\u00f3n de nadie.",
   "5": "La tabla del equipo muestra a Ricardo como suplente para que el gerente sepa a quien pedir la aprobaci\u00f3n mientras Sof\u00eda no est\u00e1."
  },
  "q": "Dejar cubierta la aprobaci\u00f3n de la emisi\u00f3n durante las vacaciones de la socia, delegandola en otro socio por fechas y con motivo.",
  "r": "RN-PT-93 (C-EMI la aprueba un socio distinto del documentador) y la regla de suplencias de la maqueta: solo un socio delega, en otro socio, m\u00e1ximo 60 d\u00edas, sin cruces.",
  "s": "Registra la suplencia con suplente, fechas y motivo, valida que el suplente sea socio y que no se cruce con otra, la deja Vigente y la muestra en la tabla del equipo para que todos sepan quien aprueba C-EMI en esas fechas."
 },
 "OP07": {
  "p": {
   "1": "Ricardo abre el encargo porque el bot\u00f3n de aprobar la emisi\u00f3n solo le aparece habilitado si es socio del encargo o suplente vigente.",
   "2": "C-EMI se aprueba porque la suplencia est\u00e1 vigente (15 a 31 de julio) y el documento cumple las condiciones de emisi\u00f3n; sin suplencia habr\u00eda sido rechazado.",
   "3": "La bit\u00e1cora dice en suplencia de Sof\u00eda Socia con las fechas porque la trazabilidad de C-EMI exige saber quien aprob\u00f3 y con que autoridad (RN-PT-97)."
  },
  "q": "Aprobar la emisi\u00f3n del encargo mientras la socia titular est\u00e1 de vacaciones, dejando claro en la bit\u00e1cora que se hizo en suplencia.",
  "r": "RN-PT-93 (socio distinto del documentador) y la regla de suplencias de la maqueta: el suplente vigente aprueba con las mismas validaciones de C-EMI.",
  "s": "Verifica que Ricardo tenga suplencia vigente de la socia del encargo en la fecha actual, corre las validaciones de C-EMI (hallazgos A, residuos, Candidato) y registra la aprobaci\u00f3n con el texto en suplencia y el rango de fechas."
 },
 "OP08": {
  "p": {
   "1": "El reloj permite llegar a una fecha posterior al fin de la suplencia para probar que vence de forma autom\u00e1tica.",
   "2": "Se avanzan 5 d\u00edas hasta el 20/07 porque la suplencia terminaba el 17/07; tres d\u00edas despu\u00e9s ya no debe valer.",
   "3": "El proceso diario dispara 3 flujos porque al avanzar encontr\u00f3 programaciones cuyo d\u00eda de inicio ya paso (RN-PT-24); la suplencia tambi\u00e9n se reeval\u00faa con la fecha nueva.",
   "4": "Cerrar el reloj fija el 20/07 como fecha vigente para todas las validaciones que siguen.",
   "5": "Ricardo abre el encargo y la ficha ya no lo reconoce como suplente porque la fecha actual supera el fin de la suplencia: no le ofrece el bot\u00f3n y le dice qui\u00e9n decide.",
   "6": "Se bloquea con el motivo porque solo la socia del encargo o un suplente vigente aprueban C-EMI; la suplencia venci\u00f3 el 17/07 y no se renueva sola.",
   "7": "La suplencia figura Vencida porque el estado se calcula por fechas, no por una acci\u00f3n manual; Sof\u00eda tendr\u00eda que crear otra si la necesita."
  },
  "q": "Comprobar que una suplencia vencida no sigue dando poder de aprobaci\u00f3n y que el sistema explica el motivo del bloqueo.",
  "r": "Regla de suplencias de la maqueta (vence sola por fechas) y RN-PT-93: la C-EMI queda reservada al socio del encargo o a su suplente vigente.",
  "s": "Al pasar el reloj al 20/07 el proceso diario dispara flujos pendientes; al intentar aprobar, el sistema compara la fecha con el fin de la suplencia (17/07), la marca Vencida y bloquea con el motivo, dejando a Sof\u00eda como \u00fanica aprobadora."
 },
 "OP09": {
  "p": {
   "1": "El gerente abre el encargo porque pedir la aprobaci\u00f3n es parte de su rol de coordinar la emisi\u00f3n con el socio.",
   "2": "El enlace es para Sof\u00eda, la socia del encargo (o ir\u00eda a su suplente vigente). Es personal y vale las horas que fije el a\u00f1o: 24 de entrada.",
   "3": "El relevo a Sof\u00eda simula que ella toma su tel\u00e9fono, con su sesi\u00f3n iniciada: el sistema eval\u00faa el enlace contra el usuario que lo abre.",
   "4": "Pegar un enlace simula abrirlo desde el celular: a Sof\u00eda le llega como aviso dentro del sistema.",
   "5": "El enlace lleva el c\u00f3digo del encargo; el sistema sabe a qui\u00e9n se lo envi\u00f3.",
   "6": "La p\u00e1gina muestra compuertas, hallazgos A y residuos porque la socia debe aprobar con la misma informaci\u00f3n que en el escritorio (RN-PT-88, RN-PT-92).",
   "7": "Aprobar pide un segundo paso en la pantalla porque es una decisi\u00f3n que compromete a la firma frente al cliente y a la DIAN.",
   "8": "Al confirmar, C-EMI queda aprobada con su nombre, la fecha y la hora; la bit\u00e1cora anota que fue desde el celular (RN-PT-97).",
   "9": "La ficha permite publicar porque C-EMI aprobada es la condici\u00f3n para generar la versi\u00f3n inmutable (RN-PT-89); el enlace usado ya no sirve."
  },
  "q": "Lograr que la socia apruebe la emisi\u00f3n desde su tel\u00e9fono, con un enlace personal y un segundo paso de confirmaci\u00f3n, sin perder las validaciones de C-EMI.",
  "r": "RN-PT-93 (socio distinto del documentador), RN-PT-97 (accesos auditados y enlaces con vencimiento) y regla de la maqueta: enlace personal, con vigencia en horas que fija el a\u00f1o (24 de entrada), que llega como aviso dentro del sistema y exige haber iniciado sesi\u00f3n. El sistema real todav\u00eda no lo tiene.",
  "s": "El gerente pide la aprobaci\u00f3n; el sistema genera un enlace para la socia del encargo, le presenta en pantalla de celular compuertas, hallazgos y residuos, pide confirmar en un segundo paso, corre las validaciones de C-EMI y anula el enlace usado."
 },
 "OP10": {
  "p": {
   "1": "Pegar un enlace simula que Diego consigui\u00f3 el enlace de Sof\u00eda; el sistema no conf\u00eda en el enlace sino en quien lo abre.",
   "2": "El enlace es el mismo de Sof\u00eda; el sistema lo reconoce pero no decide nada hasta saber quien lo abre.",
   "3": "Acceso denegado porque el enlace es personal de Sof\u00eda Socia; adem\u00e1s un documentador no puede aprobar C-EMI por segregaci\u00f3n (RN-PT-93).",
   "4": "Cerrar no borra nada: el enlace sigue vigente para Sof\u00eda porque el intento ajeno no lo consume ni lo anula.",
   "5": "El intento queda en la bit\u00e1cora con usuario y hora porque RN-PT-97 exige auditar cada acceso, exitoso o denegado."
  },
  "q": "Verificar que el enlace de aprobaci\u00f3n enviado a la socia no le sirve a nadie m\u00e1s y que el intento ajeno queda registrado en el encargo.",
  "r": "RN-PT-97 (toda visualizaci\u00f3n auditada con usuario y fecha) y RN-PT-93 (la aprobaci\u00f3n de C-EMI es personal del socio); regla de la maqueta de enlace personal.",
  "s": "Al abrir el enlace con otro usuario, el sistema compara qui\u00e9n lo abre con el socio destinatario, niega el acceso con el motivo, registra el intento en la bit\u00e1cora del encargo y mantiene el enlace v\u00e1lido para Sof\u00eda."
 },
 "P01": {
  "p": {
   "1": "El F5 figura No aplica con motivo porque COMERCIAL EJEMPLO solo tiene compra y venta de inventarios; el sistema lo decidi\u00f3 desde los tipos de operaci\u00f3n.",
   "2": "C-ARR no exige el F5 porque la compuerta solo cuenta formularios que aplican (RN-PT-40); pedir uno que no aplica retrasaria el arranque sin raz\u00f3n."
  },
  "q": "Confirmar que un encargo sin servicios ni intangibles no exige el F5 y que la compuerta C-ARR no lo pide como requisito.",
  "r": "Cat\u00e1logo de formularios: el F5 (propuesta) queda No aplica si no hay operaciones de servicios (04, 05, 33, 34, 36) ni de intangibles (25, 26, 54, 55); RN-PT-40 define que exige C-ARR.",
  "s": "Al crear el encargo revisa los tipos de operaci\u00f3n y marca el F5 como No aplica con el motivo; C-ARR eval\u00faa solo los formularios que aplican y por eso lista como pendientes F1 y MAT sin mencionar el F5."
 },
 "P02": {
  "p": {
   "1": "El F5 abre con los servicios diligenciados pero sin adjunto; el caso prueba la regla de la prueba de prestaci\u00f3n.",
   "2": "Se bloquea porque RN-PT-72 exige demostrar que el servicio se presto; sin esa prueba la DIAN rechaza la deducci\u00f3n del pago al vinculado.",
   "3": "El archivo queda con RI-01, y SHA-256 porque RN-PT-42 versiona cada evidencia antes de aceptarla como soporte.",
   "4": "Enviar abre la confirmaci\u00f3n porque el envio es un acto formal del cliente hacia la firma.",
   "5": "La declaraci\u00f3n de veracidad se pide porque el cliente responde por el contenido; al confirmar el F5 queda Enviado y la firma es notificada."
  },
  "q": "Evitar que el cliente env\u00ede el F5 de servicios intragrupo sin la prueba de que el servicio realmente se presto.",
  "r": "RN-PT-72: los servicios intragrupo deben acreditar prestaci\u00f3n efectiva, beneficio, no duplicidad y esfuerzo (art. 260-3 par. 2); RN-PT-42 para el archivo con SHA-256 y RI-nn.",
  "s": "Al enviar valida que, si hay servicios, exista la prueba de prestaci\u00f3n; bloquea se\u00f1alando el campo. Al adjuntar, versiona el archivo con huella SHA-256 y RI-01, y entonces deja enviar con la declaraci\u00f3n de veracidad."
 },
 "PA-25": {
  "p": {
   "1": "Las tres vienen en \u00abNo (inicial)\u00bb: un a\u00f1o nuevo no usa IA hasta que la firma lo decida.",
   "2": "Cada funci\u00f3n se enciende por separado: redactar informes no enciende la revisi\u00f3n del m\u00e9todo ni la lectura de estados financieros.",
   "3": "Del agente solo se toman el proveedor y el modelo; para leer estados financieros el modelo debe aceptar im\u00e1genes o PDF.",
   "5": "El AG 2025 ya est\u00e1 aprobado: para cambiar sus opciones hay que reabrirlo con motivo y aprobaci\u00f3n del socio."
  },
  "q": "Que usar IA sea una decisi\u00f3n de la firma, por a\u00f1o y por funci\u00f3n, y no algo que venga encendido.",
  "r": "Par\u00e1metros del a\u00f1o gravable, bloque \u00abInteligencia artificial (por validar)\u00bb: redactar informes, revisar la elecci\u00f3n del m\u00e9todo y leer estados financieros son tres opciones, apagadas de inicio; los datos salen sin nombres ni identificaciones salvo que se diga lo contrario. Las propone metodolog\u00eda con el a\u00f1o en Borrador y las aprueba el socio (RN-PT-01).",
  "s": "El sistema muestra las tres funciones apagadas, deja encender cada una por separado y escoger el agente (del que toma solo proveedor y modelo), anota cada cambio en el borrador del a\u00f1o con qui\u00e9n lo hizo y no deja editar un a\u00f1o ya aprobado."
 },
 "PA-26": {
  "p": {
   "12": "El XML de hoy ya sale con las dos opciones nuevas: el mismo encargo, sin tocar la matriz, produce un archivo distinto porque cambi\u00f3 el criterio del a\u00f1o.",
   "2": "El Anexo describe el valor total como suma de la casilla pa\u00eds; la opci\u00f3n inicial suma los montos. La firma escoge cu\u00e1l rige en el a\u00f1o.",
   "3": "Si las operaciones bajo el tope no llevan an\u00e1lisis, enviar m\u00e9todo e indicador es discutible: la firma decide por a\u00f1o."
  },
  "q": "Que las lecturas del Anexo T6.3 que la firma a\u00fan no confirma se puedan cambiar por a\u00f1o sin tocar el programa.",
  "r": "Resoluci\u00f3n DIAN 227 de 2025, Anexo T6.3 (estructura del XML 1125). Son opciones del a\u00f1o \u00abpor validar\u00bb: el valor total del encabezado (suma de montos o suma de la casilla pa\u00eds) y si las operaciones bajo el tope env\u00edan m\u00e9todo e indicador (casillas 69 y 70). RN-PT-01: las propone metodolog\u00eda y las aprueba el socio.",
  "s": "Al armar el XML el sistema lee las opciones del a\u00f1o del encargo: calcula el valor total del encabezado con la regla escogida y, si as\u00ed se decidi\u00f3, omite las casillas 69 y 70 en las operaciones que no superan el tope."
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
   "1": "El bot\u00f3n est\u00e1 deshabilitado y al lado dice \"Figuran aceptados sin lo obligatorio: F4\" porque un estado heredado de una migraci\u00f3n no prueba que el formulario tenga datos.",
   "2": "La regla no vive solo en el bot\u00f3n: una petici\u00f3n que llegue sin pasar por \u00e9l tambi\u00e9n se rechaza y queda en la bit\u00e1cora.",
   "3": "La consola t\u00e9cnica se cierra: la petici\u00f3n rechazada no cambi\u00f3 nada.",
   "4": "En Formularios el F4 lleva la marca \"Sin lo obligatorio\" para que el gerente sepa cu\u00e1l devolver al cliente. El bloque de la compuerta repite all\u00ed el mismo motivo."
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
   "16": "La firma lee \"Cambi\u00f3: Contratos\" porque el sistema compar\u00f3 la versi\u00f3n devuelta con la reenviada; no tiene que buscar a ojo qu\u00e9 m\u00e1s se movi\u00f3.",
   "4": "No admitir la brecha crea una observaci\u00f3n en Contratos con el motivo: el cliente sabr\u00e1 exactamente qu\u00e9 se le pide.",
   "5": "Devolver abre la ventana que lo anuncia: con una observaci\u00f3n por campo, la MAT vuelve con un solo campo abierto porque el resto ya fue revisado; reabrir todo obligar\u00eda a revisar todo otra vez.",
   "6": "Se confirma sin nota adicional porque la observaci\u00f3n del campo ya le dice al cliente qu\u00e9 corregir; sin observaciones, la nota ser\u00eda obligatoria.",
   "8": "Mario ve qu\u00e9 campo le devolvieron y los dem\u00e1s aparecen bloqueados: no puede cambiar, ni por error, un dato ya revisado.",
   "9": "Al adjuntar el archivo la brecha desaparece: el documento s\u00ed exist\u00eda."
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
   "2": "Reactivar lo pone Pendiente porque la firma puede corregir la marca autom\u00e1tica; desde ese momento cuenta para C-ARR y el cliente lo ve pendiente.",
   "3": "Aparece el cuadro de motivo porque un No aplica manual debe justificarse; la decisi\u00f3n queda registrada con quien la tom\u00f3 y por qu\u00e9.",
   "4": "Con el motivo vuelve a No aplica y deja de contar para la compuerta C-ARR (RN-PT-40) y para los formularios que le faltan al cliente."
  },
  "q": "Que el F6 solo se le exija al cliente cuando pertenece a un grupo multinacional, y que la firma pueda corregir esa marca con motivo.",
  "r": "RN-PT-14 (informe maestro solo con grupo multinacional) y cat\u00e1logo de formularios: el F6 queda No aplica sin grupo; RN-PT-40 y C-ARR solo exigen los formularios que aplican; el No aplica manual lleva motivo.",
  "s": "Al crear el encargo el sistema marca el F6 No aplica por falta de grupo; si el gerente lo reactiva vuelve a Pendiente y cuenta para C-ARR y el portal; al marcarlo No aplica otra vez exige motivo y registra quien y por que."
 },
 "Q02": {
  "p": {
   "1": "El umbral se eval\u00faa con el dato del encargo porque la UVT es par\u00e1metro del a\u00f1o gravable (RN-PT-03); el formulario no trae cifras escritas a mano.",
   "2": "Con 5 billones el campo calculado dice que los ingresos superan el umbral porque la cifra pasa de las UVT del par\u00e1metro convertidas a pesos; hay informe pa\u00eds por pa\u00eds (RN-PT-15). No hay un aviso aparte: el resultado se lee en el mismo campo calculado.",
   "3": "Enviar abre la confirmaci\u00f3n porque todo envio del cliente exige la declaraci\u00f3n de veracidad de quien lo env\u00eda, con nombre y fecha.",
   "4": "Al confirmar, el F6 queda Enviado, la firma recibe el aviso y la bit\u00e1cora guarda que los ingresos consolidados superan el umbral y hay informe pa\u00eds por pa\u00eds."
  },
  "q": "Saber desde el formulario del cliente si el grupo supera el umbral del informe pa\u00eds por pa\u00eds y dejar constancia al enviarlo.",
  "r": "RN-PT-15 y art\u00edculo 260-5 del ET: informe pa\u00eds por pa\u00eds si el grupo tuvo ingresos consolidados de 81.000.000 UVT o m\u00e1s en el a\u00f1o anterior; RN-PT-03: la UVT es la del a\u00f1o gravable, par\u00e1metro aprobado.",
  "s": "El F6 compara los ingresos consolidados con el umbral en pesos (las UVT del umbral por la UVT del a\u00f1o anterior, las dos par\u00e1metros del a\u00f1o del encargo), muestra el resultado en un campo calculado y, al enviar, deja la anotaci\u00f3n en la bit\u00e1cora para la firma."
 },
 "R01": {
  "p": {
   "1": "El F2 muestra 40 riesgos en 7 familias porque el an\u00e1lisis funcional exige describir los riesgos asumidos por la entidad; el cat\u00e1logo los estandariza.",
   "2": "Al marcar Si aparecen probabilidad, impacto y control porque solo los riesgos que aplican se califican; los dem\u00e1s no exigen datos.",
   "3": "La probabilidad va de 1 a 5 porque la escala del cat\u00e1logo permite comparar riesgos entre familias y entre encargos.",
   "4": "El inherente queda en 20 porque se calcula como probabilidad por impacto (4 x 5) sin considerar todav\u00eda los controles.",
   "5": "El residual queda en 12 porque el control Parcial aplica el factor 0,6 sobre 20; el resumen cuenta 1 riesgo que aplica."
  },
  "q": "Calificar un riesgo del F2 y ver como el sistema calcula el riesgo inherente y el residual con el control que lo mitiga.",
  "r": "Cat\u00e1logo de formularios: F2 con 40 riesgos en 7 familias, inherente = probabilidad x impacto y residual = inherente x factor del control (1, 0,6 o 0,3); an\u00e1lisis de riesgos del DUR 1.2.2.3.2.",
  "s": "Al marcar que el riesgo aplica despliega probabilidad, impacto y control; calcula inherente 4 x 5 = 20 y residual 20 x 0,6 = 12 al elegir control Parcial, y actualiza el resumen que cuenta cu\u00e1ntos riesgos aplican."
 },
 "R02": {
  "p": {
   "1": "El F2 abre con los 40 riesgos calificados salvo uno porque el caso prueba la validaci\u00f3n de completitud antes del envio.",
   "2": "Se bloquea porque un riesgo marcado Si sin probabilidad ni impacto dejar\u00eda el inherente sin calcular; el F2 es obligatorio para C-ARR (RN-PT-40).",
   "3": "Al completar la probabilidad la fila sigue se\u00f1alada porque a\u00fan falta el impacto; la validaci\u00f3n es campo por campo.",
   "4": "Con el impacto en 3 el inherente se calcula (2 x 3 = 6) y la fila deja de tener error.",
   "5": "Enviar a la firma abre la confirmaci\u00f3n porque un envio es un acto formal del cliente que la firma tomara como insumo.",
   "6": "Se pide la declaraci\u00f3n de veracidad porque el cliente responde por sus datos; al confirmar el F2 queda Enviado y la firma es notificada."
  },
  "q": "Comprobar que el F2 no se env\u00eda con un riesgo marcado Si sin calificar, y que al completarlo el envio pasa con la declaraci\u00f3n de veracidad.",
  "r": "Validaci\u00f3n del cat\u00e1logo del F2 (un riesgo que aplica exige probabilidad e impacto) y RN-PT-40 (formulario obligatorio no puede quedar incompleto); declaraci\u00f3n de veracidad al enviar (CU-15).",
  "s": "Al enviar recorre la matriz y encuentra un riesgo Si sin probabilidad ni impacto; bloquea, cuenta el campo con error y se\u00f1ala la fila. Al completarlo deja enviar, pide la declaraci\u00f3n de veracidad y notifica a la firma."
 },
 "R03": {
  "p": {
   "1": "Formularios lista los enviados por el cliente porque la firma revisa y acepta cada uno antes de la compuerta C-ARR.",
   "2": "El resumen se calcula al abrir porque la firma necesita leer el perfil de riesgo sin recorrer 40 filas; la familia de mayor residual guia el an\u00e1lisis funcional."
  },
  "q": "Leer desde la firma el F2 enviado por el cliente con el resumen calculado: cu\u00e1ntos riesgos aplican y que familia concentra el mayor riesgo residual.",
  "r": "Cat\u00e1logo del F2: resumen calculado con riesgos que aplican, inherente y residual promedio y familia de mayor residual; alimenta el an\u00e1lisis funcional del informe local (DUR 1.2.2.2.1.5).",
  "s": "Muestra la matriz por familias tal como la envio el cliente y calcula el resumen: 27 riesgos aplican, promedios de inherente y residual y la familia con mayor residual, para que el gerente oriente el an\u00e1lisis de riesgos del cap\u00edtulo 3."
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
   "1": "La pesta\u00f1a Flujos y tareas muestra los tres recordatorios pendientes porque salen del vencimiento y solo cambian de estado cuando el proceso diario los env\u00eda.",
   "2": "Se cierra la ficha porque el reloj de la maqueta se controla desde la pantalla general, igual que en producci\u00f3n el proceso diario corre fuera del encargo.",
   "3": "El proceso diario env\u00eda cuatro recordatorios porque al adelantar el reloj varios encargos cruzaron la marca de 7 d\u00edas; cada env\u00edo cita RN-PT-24 para que la bit\u00e1cora sea trazable.",
   "4": "El recordatorio de 7 d\u00edas figura Enviado porque el proceso diario lo despach\u00f3 en su fecha; los de 3 y 1 d\u00eda siguen pendientes hasta la suya."
  },
  "q": "Comprobar que, al llegar la fecha, el proceso autom\u00e1tico env\u00eda el recordatorio de vencimiento y deja constancia en la bit\u00e1cora del encargo.",
  "r": "RN-PT-24 de la nota 13 (requisito RF-NOT): recordatorios 7, 3 y 1 d\u00eda antes del vencimiento, con los d\u00edas definidos como par\u00e1metro del a\u00f1o.",
  "s": "El sistema calcula los tres recordatorios de cada encargo desde su vencimiento. El proceso diario, que corre cada d\u00eda, env\u00eda el que llega a su fecha al equipo del encargo, lo marca como enviado y escribe la bit\u00e1cora citando RN-PT-24."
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
   "1": "La compuerta lista lo que falta para aprobar porque la socia decide con la evidencia a la vista, no con un bot\u00f3n a ciegas.",
   "2": "No se aprueba porque RN-PT-33 es un requisito de ley para el informe maestro: sin saber qui\u00e9n encabeza el grupo no hay archivo maestro que redactar.",
   "4": "Los datos del grupo se escriben en el mismo bloque de la compuerta: los llenan el documentador, el gerente o el socio.",
   "5": "Se registra la matriz \u00faltima porque el informe maestro y la notificaci\u00f3n del pa\u00eds por pa\u00eds parten de saber qui\u00e9n encabeza el grupo (RN-PT-14 y 15).",
   "7": "El organigrama entra al expediente con su RI porque el dato del grupo debe tener un documento que lo respalde.",
   "10": "C-AM queda Aprobada con nombre y fecha, y anota con qu\u00e9 matriz \u00faltima y directa se aprob\u00f3: si despu\u00e9s cambian, la aprobaci\u00f3n deja de valer."
  },
  "q": "Completar la identificaci\u00f3n del grupo multinacional (matriz \u00faltima, matriz directa y soporte) para que la socia pueda decidir la compuerta C-AM del informe maestro.",
  "r": "RN-PT-33 (RF-CLI-05): si hay grupo, matriz \u00faltima y directa deben estar identificadas con documento soporte; mientras falte, C-AM no se puede aprobar. C-AM la decide el socio: \"insumos del grupo suficientes para el archivo maestro\".",
  "s": "El sistema le muestra a la socia lo que falta para aprobar y deja el bot\u00f3n apagado mientras falte la matriz \u00faltima, la directa o el soporte (RN-PT-33). Completados, la socia aprueba y queda su nombre, la fecha y la propiedad del grupo que aprob\u00f3."
 },
 "S11": {
  "p": {
   "1": "Se abre el F1 en el portal porque es el formulario de informaci\u00f3n general del cliente, el primero del encargo y el que alimenta la ficha de la entidad.",
   "2": "Se digita el DV porque RN-PT-30 valida el NIT con el algoritmo m\u00f3dulo 11 de la DIAN y sin DV correcto el formulario no puede avanzar.",
   "3": "El certificado entra con su RI-nn y su huella SHA-256 porque RN-PT-42 y 43 exigen versionar cada archivo y revisar su tipo y su contenido antes de recibirlo como soporte.",
   "4": "El sistema acepta el texto al escribirlo porque la validaci\u00f3n de marcas de borrador corre al enviar, no al teclear, para no interrumpir la captura.",
   "5": "Se bloquea el env\u00edo porque RN-PT-41 detect\u00f3 la palabra PENDIENTE en funciones: un apunte del preparador no puede llegar a la firma como dato definitivo.",
   "6": "Con el texto definitivo el campo queda limpio porque ya no contiene ninguna de las marcas del diccionario de borrador.",
   "7": "El bot\u00f3n de enviar ahora abre la confirmaci\u00f3n porque la validaci\u00f3n de RN-PT-41 pas\u00f3 y el formulario est\u00e1 completo.",
   "8": "El env\u00edo exige la declaraci\u00f3n de veracidad porque el cliente responde por sus datos; al confirmar, el F1 pasa a Enviado y la firma recibe la notificaci\u00f3n sin cifras (RN-PT-96)."
  },
  "q": "Enviar el F1 desde el portal del cliente y comprobar que un texto con marcas de borrador no pasa hasta reemplazarlo por el texto definitivo.",
  "r": "RN-PT-41 de la nota 13 (requisito RF-FRM-13): marcas de borrador del preparador (PENDIENTE, XXX, TBD, ???, OJO, REVISAR, BORRADOR) detectadas en un env\u00edo lo devuelven.",
  "s": "Al pulsar enviar, el sistema recorre los textos del formulario buscando las marcas t\u00edpicas de borrador. Si encuentra alguna, se\u00f1ala el campo y no deja seguir, porque un formulario con apuntes provisionales contaminar\u00eda el expediente y los borradores de la IA."
 },
 "S12": {
  "q": "Ver qu\u00e9 pasa cuando el cliente adjunta un comprimido que trae un script: no debe quedar como soporte y el cliente debe saber qu\u00e9 quitar.",
  "r": "RN-PT-43 de la nota 13 (seguridad): no se recibe un programa ni un script, aunque venga dentro de un .zip o con otro nombre; se apoya en RN-PT-42 (solo lo recibido tiene RI-nn y huella).",
  "s": "Al cargar, el sistema revisa el tipo, el tama\u00f1o y el contenido. Si el .zip trae un ejecutable o un script, no lo recibe: el campo sigue vac\u00edo, nada entra al expediente y el mensaje nombra el archivo que hay que quitar.",
  "p": {
   "1": "Se abre el F1 porque el certificado de existencia es un campo de archivo obligatorio y sirve para probar la carga.",
   "2": "El explorador de archivos es de ejemplo: en la maqueta no hay disco, as\u00ed que ofrece archivos de prueba, uno por cada cosa que puede salir mal al cargar.",
   "3": "El comprimido no se recibe porque trae un script adentro; el mensaje dice cu\u00e1l es para que el cliente lo quite y vuelva a cargar, y el campo sigue vac\u00edo.",
   "4": "Se vuelve a la lista porque el formulario no cambi\u00f3 de estado: sin el certificado el F1 no se puede enviar.",
   "5": "Entra el gerente para comprobar el otro lado: la firma solo ve lo que el sistema recibi\u00f3.",
   "6": "El expediente no tiene el archivo porque un rechazo no deja registro de insumo: no hay RI-nn ni huella de algo que nunca se recibi\u00f3."
  }
 },
 "S13": {
  "p": {
   "1": "Se abre la hoja de datos consolidada porque es la fuente \u00fanica de cifras del encargo (RN-PT-80): todo lo que calcule la sujeci\u00f3n o cite el informe sale de aqu\u00ed.",
   "2": "Cada cifra muestra su fuente y qui\u00e9n la valid\u00f3 porque la hoja exige origen para cada dato, de modo que ninguna cifra sea an\u00f3nima.",
   "3": "Se elige el archivo porque la IA solo lee un PDF o una imagen que ya est\u00e9 en el expediente; la nota dice a qu\u00e9 proveedor y modelo sale y qui\u00e9n lo pide.",
   "4": "Las tres cifras le\u00eddas van a la bandeja porque RN-PT-45 no deja que una lectura autom\u00e1tica entre sola, sea cual sea su confianza; la bit\u00e1cora registra qu\u00e9 ley\u00f3 y qu\u00e9 no encontr\u00f3.",
   "5": "La hoja sigue con los valores que ten\u00eda porque un patrimonio mal le\u00eddo cambiar\u00eda la sujeci\u00f3n (RN-PT-10); nadie usa una lectura sin validar.",
   "6": "Al validar, el patrimonio entra a la hoja con la p\u00e1gina y el rengl\u00f3n como fuente y el nombre de quien lo valid\u00f3; sujeci\u00f3n, cuadre y documento leen esa misma celda.",
   "7": "Al descartar, la lectura se borra y sigue el valor anterior; la bit\u00e1cora guarda la decisi\u00f3n para que se sepa que la cifra le\u00edda no se us\u00f3."
  },
  "q": "Leer los estados financieros con IA y asegurar que ninguna cifra le\u00edda llegue a la hoja de datos consolidada sin que una persona la valide.",
  "r": "RN-PT-45 (toda cifra que lee la IA va a la bandeja de validaci\u00f3n humana) y RN-PT-80 (AL, AM y DI leen cifras solo de la hoja de datos consolidada) de la nota 13.",
  "s": "El sistema env\u00eda el archivo elegido al agente de IA, deja las cifras le\u00eddas en una bandeja con la p\u00e1gina y el rengl\u00f3n de origen y no cambia ning\u00fan valor en uso. Solo cuando el documentador valida una lectura entra a la hoja; si la descarta, sigue el valor anterior. Cada decisi\u00f3n queda en la bit\u00e1cora."
 },
 "S14": {
  "p": {
   "1": "La lista aparece sin incumplimientos porque las reglas se recalculan con cada cambio y los datos del encargo son coherentes. Las reglas que la maqueta no puede evaluar lo dicen: No evaluada o Informativa.",
   "10": "Se cierra la ventana para corregir el vinculado.",
   "11": "Se vuelve a Vinculados porque la correcci\u00f3n se hace en el dato de origen; la lista de chequeo solo refleja, nunca edita.",
   "12": "Con pa\u00eds Colombia el vinculado queda coherente porque la zona franca es territorio nacional con r\u00e9gimen tributario especial, lo que explica el tipo de vinculaci\u00f3n 6.",
   "13": "Se escribe el NIT porque con vinculaci\u00f3n 6 el formato exige documento 31: la regla revisa pa\u00eds y NIT, no solo el pa\u00eds.",
   "14": "R1125-12 pasa a Cumple porque ahora el pa\u00eds es Colombia y el vinculado tiene NIT.",
   "15": "El pa\u00eds y el NIT van en el registro del 1125: al cambiarlos, la matriz qued\u00f3 sin confirmar.",
   "16": "La ventana pide el concepto (inicial o reemplazo) y el n\u00famero de env\u00edo porque ese n\u00famero es un consecutivo del cliente ante la DIAN y va en el nombre del archivo.",
   "17": "El paquete queda en la lista con su n\u00famero, qui\u00e9n lo gener\u00f3 y el nombre del XML; la bit\u00e1cora guarda el mismo dato.",
   "2": "R1125-12 figura como No aplica porque la regla solo se eval\u00faa cuando existe un vinculado con tipo de vinculaci\u00f3n 6; sin zona franca no hay qu\u00e9 validar.",
   "3": "Se va a Vinculados porque el tipo de vinculaci\u00f3n y el pa\u00eds se capturan en el vinculado, no en la operaci\u00f3n, y de all\u00ed los lee la regla.",
   "4": "Se agrega un vinculado nuevo porque la prueba necesita un caso de zona franca sin alterar los vinculados del exterior que ya cumplen.",
   "5": "El sistema acepta la combinaci\u00f3n al guardar porque la validaci\u00f3n del 1125 corre en la lista de chequeo, que es donde se ve el efecto completo del dato.",
   "6": "R1125-12 pasa a Incumple porque un usuario de zona franca es una entidad colombiana: su pa\u00eds debe ser Colombia y su documento un NIT (documento 31).",
   "7": "La matriz se confirma porque el vinculado de zona franca mal registrado no es una alerta de la matriz: lo revisa la lista de reglas del formato.",
   "8": "La ventana pide el concepto (inicial o reemplazo) y el n\u00famero de env\u00edo porque ese n\u00famero es un consecutivo del cliente ante la DIAN y va en el nombre del archivo.",
   "9": "Una regla que incumple detiene el paquete (RN-PT-50): la ventana nombra la regla y el vinculado."
  },
  "q": "Ver que la lista de chequeo del formato 1125 detiene el paquete de la declaraci\u00f3n cuando una regla incumple y lo libera al corregir el dato.",
  "r": "RN-PT-50 de la nota 13 y la regla R1125-12 del formato: el vinculado con tipo de vinculaci\u00f3n 6 (zona franca) lleva NIT (documento 31) y pa\u00eds Colombia.",
  "s": "El sistema eval\u00faa las reglas R1125 con los datos de la matriz y los vinculados. Cualquier regla en estado Incumple bloquea el paquete y muestra el motivo. Las que dependen de datos que la maqueta no captura aparecen como No evaluada, y las que no pueden fallar en la matriz como Informativa; R1125-15 se resuelve con la verificaci\u00f3n cruzada del documento."
 },
 "S16": {
  "p": {
   "1": "Se abre el an\u00e1lisis porque all\u00ed vive el F-C3, el formulario interno donde la firma fija m\u00e9todo, parte analizada e indicador; el bot\u00f3n de la IA est\u00e1 apagado porque revisa una elecci\u00f3n guardada, no una a medio llenar.",
   "2": "La justificaci\u00f3n con los cuatro criterios se exige porque RN-PT-61 y el art. 260-3 piden sustentar el m\u00e9todo elegido y descartar los dem\u00e1s.",
   "3": "Los motivos tipo se cargan de la biblioteca porque la firma estandariza el descarte de m\u00e9todos; el aviso pide revisarlos para que no se acepten a ciegas.",
   "4": "El F-C3 queda guardado y decidido por una persona; la bit\u00e1cora cita RN-PT-60 con el nombre de quien guard\u00f3.",
   "5": "La revisi\u00f3n queda registrada como consulta porque RN-PT-60 proh\u00edbe que la IA decida; la nota dice qu\u00e9 datos salen, a qu\u00e9 proveedor y modelo, y qui\u00e9n la pidi\u00f3.",
   "6": "Los selectores no cambian porque el bloque de la IA est\u00e1 desconectado de ellos a prop\u00f3sito: la \u00fanica forma de fijar el m\u00e9todo es que la persona lo elija.",
   "7": "Queda qui\u00e9n la pidi\u00f3, cu\u00e1ndo y sobre qu\u00e9 elecci\u00f3n, para que se sepa si la opini\u00f3n corresponde al m\u00e9todo que hoy est\u00e1 guardado."
  },
  "q": "Pedir a la IA que revise el m\u00e9todo elegido y comprobar que la decisi\u00f3n sobre m\u00e9todo, parte analizada e indicador sigue siendo de la persona en el F-C3.",
  "r": "RN-PT-60 de la nota 13 (ERS 6.9.1): m\u00e9todo, parte analizada y PLI los decide una persona en el F-C3; la IA no decide. La justificaci\u00f3n sigue RN-PT-61.",
  "s": "El sistema exige la justificaci\u00f3n con cuatro criterios y el descarte de los otros m\u00e9todos, anota qui\u00e9n decidi\u00f3 y solo entonces deja pedir la revisi\u00f3n de la IA. La respuesta se guarda en un bloque aparte, con qui\u00e9n la pidi\u00f3 y cu\u00e1ndo, sin tocar los selectores."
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
   "14": "La IA redacta porque RN-PT-74 ya se cumple; el resultado queda como borrador de IA hasta que una persona lo acepte (RN-PT-84).",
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
   "10": "El F1 se acepta porque el texto es v\u00e1lido como dato; la bit\u00e1cora registra la marca RN-PT-83 para que conste que no se us\u00f3 como instrucci\u00f3n.",
   "2": "Se digita el DV porque RN-PT-30 valida el NIT con m\u00f3dulo 11 antes de permitir avanzar en el formulario.",
   "3": "El certificado entra con su RI-nn y su huella porque RN-PT-42 y 43 versionan cada archivo y revisan su tipo y su contenido antes de recibirlo como soporte.",
   "4": "El sistema acepta el texto porque RN-PT-83 no censura al cliente: lo que escriba es su declaraci\u00f3n y se conserva tal cual como dato.",
   "5": "El env\u00edo no se bloquea porque una frase con forma de instrucci\u00f3n no es una marca de borrador (RN-PT-41); el control de RN-PT-83 act\u00faa en la revisi\u00f3n y en la IA.",
   "6": "La declaraci\u00f3n de veracidad se exige porque el cliente responde por el contenido; el F1 pasa a Enviado y la firma recibe aviso sin cifras (RN-PT-96).",
   "7": "Entra el gerente porque la revisi\u00f3n y aceptaci\u00f3n de formularios es de la firma; el cliente nunca ve las marcas internas (RN-PT-95).",
   "8": "Se abren los formularios del encargo porque all\u00ed la firma ve los enviados pendientes de aceptar con sus validaciones.",
   "9": "El campo trae la marca porque el detector de RN-PT-83 reconoci\u00f3 la frase dirigida a la IA; la marca avisa al revisor y garantiza que la IA la leer\u00e1 como dato."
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
   "4": "El documento de FARMA DEMOSTRATIVA ya fue publicado: RN-PT-89 congela el contenido y solo permite versiones nuevas, no ediciones.",
   "5": "La vista previa sale sin marca porque el publicado es el entregable oficial."
  },
  "q": "Distinguir a simple vista un informe en construcci\u00f3n de uno publicado: marca de agua en lo no aprobado, sin marca en lo publicado.",
  "r": "RN-PT-89 de la nota 13 (requisitos RF-DOC-04 y 05): marca de agua BORRADOR en todo lo no aprobado; lo publicado es inmutable.",
  "s": "El sistema revisa el estado de cada secci\u00f3n y de la versi\u00f3n del informe. Mientras algo no est\u00e9 aprobado, secci\u00f3n y vista previa llevan la marca BORRADOR; al publicar congela el contenido y retira la marca."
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
   "1": "Formularios muestra ocho entradas porque el cat\u00e1logo oficial del requerimiento es F1 a F6, MAT y F-C3 (FORX-201 a FORX-208).",
   "2": "Se abre el F1 porque es el an\u00e1lisis funcional, el formulario que m\u00e1s nodos del informe local alimenta.",
   "3": "Se selecciona Funciones principales porque es un campo con destino al documento, no solo un campo de control interno.",
   "4": "La clave F1.2.4.funciones es estable porque codifica formulario, secci\u00f3n legal (2.4) y campo; renombrar el r\u00f3tulo no rompe reglas ni plantillas.",
   "5": "Datos muestra destino nodo 2.5 porque ese numeral del informe local (funciones, activos y riesgos) se redacta con este campo del F1."
  },
  "q": "Comprobar que cada campo del cat\u00e1logo de formularios tiene una clave estable y un destino claro dentro del informe local.",
  "r": "Nota 09 del requerimiento (RF-FRM): cat\u00e1logo F1 a F6, MAT y F-C3 con c\u00f3digos FORX-201 a 208; cada campo con clave formulario.seccion.campo y destino al nodo del documento.",
  "s": "El constructor lista los ocho formularios y, por campo, muestra en Dise\u00f1o la clave estable (F1.2.4.funciones) y en Datos el nodo que alimenta (2.5), para que la IA y el documento lean el dato aunque cambie el r\u00f3tulo."
 },
 "h1": {
  "p": {
   "1": "Cada cifra muestra su fuente legal porque RN-PT-02 exige fuente normativa y fecha de consulta; la UVT la fija la DIAN por resoluci\u00f3n cada a\u00f1o.",
   "10": "El calendario calcula porque RN-PT-20 fija el vencimiento en el n-\u00e9simo d\u00eda h\u00e1bil de septiembre seg\u00fan el \u00faltimo d\u00edgito del NIT, y RN-PT-21 el pa\u00eds por pa\u00eds de quien lo presenta al d\u00e9cimo d\u00eda h\u00e1bil de diciembre.",
   "2": "Los festivos del AG 2026 son los de 2027 porque las obligaciones vencen el a\u00f1o siguiente al gravable (RN-PT-20) y el d\u00eda h\u00e1bil se cuenta sin festivos (RN-PT-22).",
   "3": "Las tarifas de sanci\u00f3n son par\u00e1metros porque la ley que las fija (art. 260-11) puede cambiar de un a\u00f1o a otro; lo que cambia cada a\u00f1o sin reforma es el valor de la UVT; la calculadora usa las del a\u00f1o gravable del encargo.",
   "4": "La fuente se pide en ese momento porque una tarifa distinta de la que trae la ley no puede seguir citando la ley: quien apruebe debe ver de d\u00f3nde sale la cifra nueva.",
   "5": "El bot\u00f3n est\u00e1 apagado para Laura porque la segregaci\u00f3n de funciones (pr\u00e1ctica de la firma) separa a quien prepara las cifras de quien las aprueba; as\u00ed un error no pasa sin una segunda mirada.",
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
   "4": "La revisi\u00f3n de calidad queda en rojo porque RN-PT-92 lo define as\u00ed con un hallazgo A abierto; el amarillo avisa pero no bloquea. El sem\u00e1foro del encargo mide otra cosa: la holgura y los insumos del cliente.",
   "5": "El documentador no aprueba porque RN-PT-93 reserva C-EMI a un socio distinto de quien document\u00f3: nadie revisa su propio trabajo.",
   "6": "C-EMI no pasa porque la nota 10 devuelve a elaboraci\u00f3n mientras haya un hallazgo A abierto; la revisi\u00f3n de calidad en rojo lo refleja (RN-PT-92).",
   "7": "La socia no cierra porque el control de cierre es de calidad (PRO-RAL-01): quien encontr\u00f3 el hallazgo verifica la correcci\u00f3n con evidencia.",
   "8": "La verificaci\u00f3n detecta TU frente a CA porque RN-PT-87 coteja AL y DI campo por campo; una diferencia de m\u00e9todo es severidad A y bloquea Candidato y C-EMI.",
   "10": "El an\u00e1lisis va antes de volver a verificar porque la verificaci\u00f3n coteja el informe contra el paquete vigente de la declaraci\u00f3n. El F-C3 lo guarda el documentador porque es quien elabora el an\u00e1lisis; la socia no lo diligencia porque despu\u00e9s es ella quien aprueba la emisi\u00f3n (RN-PT-93).",
   "11": "El paquete se regenera porque RN-PT-81 lo dej\u00f3 Desactualizado al cambiar el m\u00e9todo, y la matriz se confirma de nuevo porque cambi\u00f3: la declaraci\u00f3n debe salir con el mismo m\u00e9todo e indicador del informe.",
   "12": "Pasa a Candidato porque el cotejo ya no tiene diferencias y se cumplen las dem\u00e1s condiciones de RN-PT-86.",
   "13": "El cierre exige evidencia porque el hallazgo se cierra probando la correcci\u00f3n, no declar\u00e1ndola; el soporte va al expediente.",
   "14": "El sem\u00e1foro de la revisi\u00f3n vuelve a verde porque RN-PT-92 lo recalcula sin hallazgos A ni B abiertos.",
   "15": "El informe de revisi\u00f3n cierra la ronda de calidad: deja en el expediente el informe y la matriz de hallazgos con el sem\u00e1foro del momento. La socia no puede aprobar sin una revisi\u00f3n vigente, y la revisi\u00f3n deja de valer si despu\u00e9s cambia el documento o el estado de un hallazgo.",
   "16": "La compuerta ya no lista pendientes porque el F-C3 est\u00e1 guardado con justificaci\u00f3n y descarte (RN-PT-61), el paquete est\u00e1 vigente y Calidad emiti\u00f3 su revisi\u00f3n: no queda nada que bloquee C-EMI.",
   "17": "La emisi\u00f3n queda aprobada con fecha porque C-EMI es un acto del socio, auditable, que habilita al gerente para publicar (P-14)."
  },
  "q": "Pasar de la revisi\u00f3n de calidad a la emisi\u00f3n: registrar y cerrar un hallazgo con evidencia, corregir el cotejo AL-DI, emitir el informe de revisi\u00f3n y aprobar C-EMI.",
  "r": "RN-PT-91 (evidencia RI-nn), RN-PT-92 (sem\u00e1foro), RN-PT-93 (socio distinto del documentador), RN-PT-87 (cotejo AL-DI, art. 260-11) y compuerta C-EMI de la nota 10.",
  "s": "El sistema rechaza hallazgos sin evidencia, pone el sem\u00e1foro seg\u00fan la severidad, impide que el documentador o la socia cierren o aprueben fuera de su rol, detecta m\u00e9todos distintos entre DI e informe, exige el paquete de la declaraci\u00f3n vigente y la revisi\u00f3n de calidad emitida, y aprueba la emisi\u00f3n solo con todo limpio."
 },
 "h11": {
  "p": {
   "4": "La versi\u00f3n es inmutable y con huella porque RN-PT-89 lo exige: lo entregado al cliente debe poder probarse igual a\u00f1os despu\u00e9s; un cambio nace como versi\u00f3n nueva.",
   "6": "Cada descarga sale con un enlace personal de 15 minutos y queda en la bit\u00e1cora porque RN-PT-97 audita toda descarga y limita la vida de los enlaces firmados.",
   "7": "El enlace vencido no sirve porque RN-PT-97 fija 15 minutos; el intento queda registrado y cada descarga nueva pide su propio enlace, con su registro en la bit\u00e1cora.",
   "8": "La firma ve cada descarga e intento porque la auditor\u00eda de RN-PT-97 es evidencia de qu\u00e9 recibi\u00f3 el cliente y cu\u00e1ndo.",
   "9": "Cada obligaci\u00f3n tiene su propio acuse porque se presentan por separado; el di\u00e1logo pide copiar los datos tal como salen en el acuse (n\u00famero del formulario, NIT, a\u00f1o y fecha) para compararlos con la obligaci\u00f3n.",
   "10": "El acuse se rechaza porque el NIT escrito no es el de la obligaci\u00f3n: aceptar cualquier dato dejar\u00eda como Presentada una obligaci\u00f3n sin prueba.",
   "11": "Cada obligaci\u00f3n queda Presentada porque tiene su acuse, y el pa\u00eds por pa\u00eds queda Notificado con el de la declaraci\u00f3n; ECOREX no presenta, registra la prueba de que el cliente present\u00f3. El encargo sigue Entregado: cerrarlo es una decisi\u00f3n de la socia.",
   "13": "El proceso diario dispara solo los flujos con fecha cumplida porque cada uno tiene d\u00edas de anticipaci\u00f3n frente al vencimiento (RN-PT-24); el correo va sin cifras (RN-PT-96).",
   "14": "La calculadora muestra base, retraso, tarifa y topes porque el art. 260-11 fija la extemporaneidad por mes o fracci\u00f3n con topes en UVT, tomados de los par\u00e1metros del a\u00f1o. Es una estimaci\u00f3n de exposici\u00f3n: no incluye alivios temporales ni reemplaza la liquidaci\u00f3n.",
   "15": "La cartera muestra rojos y amarillos porque el sem\u00e1foro del encargo combina la holgura y los pendientes vencidos del cliente (nota 13, secci\u00f3n 9); los hallazgos de calidad mueven el sem\u00e1foro de la revisi\u00f3n, no este. AGRO FICTICIO est\u00e1 en amarillo por lo segundo: pas\u00f3 su fecha l\u00edmite de insumos y el cliente no ha entregado.",
   "16": "Los diez encargos activos quedan en rojo porque, al avanzar 40 d\u00edas, la holgura (d\u00edas al vencimiento menos d\u00edas estimados de elaboraci\u00f3n) se volvi\u00f3 negativa en todos, y en ocho el cliente pas\u00f3 adem\u00e1s de cinco d\u00edas de atraso con sus formularios. Cada rojo dice su motivo, porque no es lo mismo que le falte tiempo a la firma o informaci\u00f3n del cliente.",
   "17": "El indicador filtra solo los rojos porque el sem\u00e1foro se calcula por encargo con las mismas reglas: holgura negativa o m\u00e1s de cinco d\u00edas de atraso del cliente.",
   "19": "El cierre lo firma la socia del encargo (decisi\u00f3n del usuario) y solo cabe con el acuse de todas las obligaciones y sin hallazgos por resolver. La ventana le dice adem\u00e1s cu\u00e1ndo se archiva y hasta cu\u00e1ndo se conserva: 30 d\u00edas y 10 a\u00f1os, que son par\u00e1metros.",
   "20": "Cerrado queda en solo consulta porque lo presentado ante la DIAN no se modifica: una correcci\u00f3n o un requerimiento se tramitan aparte, con su propio rastro.",
   "3": "Antes de publicar se ve a qui\u00e9n le llega y qu\u00e9 sale porque la publicaci\u00f3n no se deshace (RN-PT-89): la versi\u00f3n queda inmutable y el aviso al cliente sale en ese momento, sin adjuntos (RN-PT-96).",
   "12": "El bot\u00f3n corre el mismo proceso diario que el sistema corre solo cada d\u00eda: revisa qu\u00e9 programaci\u00f3n lleg\u00f3 a su fecha y, si ninguna lleg\u00f3, no crea nada. Solo lo tienen el gerente y el socio."
  },
  "q": "Publicar una versi\u00f3n inmutable, que la cliente descargue con enlaces cortos y cargue acuses, vigilar la cartera y la exposici\u00f3n a sanciones, y cerrar el encargo.",
  "r": "RN-PT-89 (publicado inmutable), RN-PT-97 (enlaces de 15 minutos y auditor\u00eda), programador de flujos de la nota 10, sem\u00e1foro del encargo (RN-PT-92, holgura y pendientes vencidos del cliente; nota 13, secci\u00f3n 9) y sanciones del art. 260-11.",
  "s": "El sistema publica con huella y no sobrescribe, vence los enlaces a los 15 minutos, rechaza acuses que no corresponden a la obligaci\u00f3n, dispara flujos por fecha, calcula la sanci\u00f3n con su norma y recalcula el sem\u00e1foro de la cartera por holgura y pendientes vencidos del cliente a medida que el reloj avanza; lo presentado sale de las listas de riesgo y el encargo solo se cierra cuando la socia lo decide, con todos los acuses."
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
   "11": "El F1 llega Enviado porque un texto con forma de instrucci\u00f3n no impide el env\u00edo: no es un error del cliente. Lo que importa es c\u00f3mo lo trata la firma, y eso se ve al abrirlo.",
   "12": "El texto se marca y se trata como dato porque RN-PT-83 proh\u00edbe que contenido del cliente act\u00fae como instrucci\u00f3n para la IA; aceptar deja constancia en la bit\u00e1cora.",
   "13": "Las cifras le\u00eddas van a la bandeja porque RN-PT-45 pide que una persona valide lo que extrae la IA antes de usarlo, con la p\u00e1gina y el rengl\u00f3n a la vista; la HDC es la \u00fanica fuente de cifras por RN-PT-80.",
   "14": "Validada, la cifra entra a la HDC y todos la leen (RN-PT-80); la lista R1125 bloquea el paquete DI ante cualquier incumplimiento por RN-PT-50.",
   "15": "El commodity exige PC y cuatro datos por RN-PT-62 (art. 260-3 num. 1 lit. b); el aval\u00fao alerta por RN-PT-63 (CE 28256/2025) y el PLI va vac\u00edo por RN-PT-64.",
   "16": "El 3.1 se bloquea porque RN-PT-74 y el art. 260-7 par. 3 exigen funciones, activos, riesgos y todos los costos de una contraparte JNC que recibe pagos.",
   "17": "El chequeo del an\u00e1lisis queda incompleto porque RN-PT-71 exige EEFF segmentados certificados, firmados por el representante legal y con hojas de trabajo (DUR 1.2.2.2.1.5).",
   "18": "La marca de agua va en todo lo no aprobado por RN-PT-89; el publicado sale sin marca, con versi\u00f3n y huella, porque es inmutable.",
   "2": "Se bloquea porque RN-PT-02 hace de la fecha de consulta condici\u00f3n de aprobaci\u00f3n: una cifra sin fecha no se puede defender ni actualizar.",
   "19": "La versi\u00f3n no se prepara porque RN-PT-90 exige que el contenido m\u00ednimo legal del informe local quede cubierto: si ninguna secci\u00f3n cubre un numeral, la biblioteca no puede regir as\u00ed.",
   "20": "La ventana dice qu\u00e9 se copia y qu\u00e9 no porque RN-PT-99 manda copiar configuraci\u00f3n y nunca contenido; solo hacia a\u00f1os con par\u00e1metros aprobados (RN-PT-01).",
   "21": "El encargo nuevo nace sin montos, formularios ni archivos porque RN-PT-99 impide arrastrar contenido de un a\u00f1o a otro; el alcance copiado alertar\u00e1 por RN-PT-17 hasta tener cifras.",
   "3": "La UVT del a\u00f1o gravable manda por RN-PT-03 y cada obligaci\u00f3n cita regla y cifra por RN-PT-16; la UVT vigente solo se muestra para evitar confusiones.",
   "4": "Se acepta con alerta porque RN-PT-17 avisa al gerente cuando el alcance contratado difiere de la sujeci\u00f3n; lo exigido por ley no se desmarca porque la obligaci\u00f3n existe igual.",
   "5": "El d\u00eda h\u00e1bil excluye festivos por RN-PT-22 (Ley 51/1983); el hito RUT/IFE va 3 d\u00edas h\u00e1biles antes por RN-PT-23 y los avisos por RN-PT-24.",
   "7": "Se muestran las dos con su fuente porque RN-PT-32 alerta direcciones distintas del mismo vinculado: la ficha, el contrato y la MAT deben coincidir o explicarse.",
   "8": "El bloque del grupo dice qu\u00e9 falta porque RN-PT-33 exige matriz \u00faltima y directa con soporte cuando hay grupo: sin eso C-AM queda bloqueada y la socia no tiene base para decidir.",
   "9": "El bloque queda completo porque ya existen los dos nombres y el organigrama como soporte en el expediente, que es lo que RN-PT-33 pide; la compuerta queda a la espera de la decisi\u00f3n de la socia."
  },
  "q": "Ver en pantalla las reglas de la nota 13 que faltaban, cada una con su comportamiento visible, para que la maqueta cubra el requerimiento completo.",
  "r": "Reglas RN-PT-02, 03, 16, 17, 22 a 24, 32, 33, 41, 45, 50, 62 a 64, 71, 74, 80, 83, 89, 90 y 99 de la nota 13 del requerimiento.",
  "s": "El sistema bloquea aprobaciones sin fecha de consulta, muestra regla y cifra por obligaci\u00f3n, alerta alcance distinto, exige soporte de grupo, frena borradores, trata como dato el texto dirigido a la IA, valida con una persona lo que lee la IA, controla commodities y JNC, marca borradores, cuida el contenido m\u00ednimo en la biblioteca y copia solo configuraci\u00f3n."
 },
 "h15": {
  "p": {
   "1": "Cada bloque muestra contenido m\u00ednimo, fuente e insumo porque el DUR fija qu\u00e9 debe traer el informe maestro. El IM-1 ya cuenta con su insumo porque el arranque est\u00e1 aprobado y el F6 del grupo aceptado: de ah\u00ed sale el organigrama (RN-PT-85).",
   "2": "El bloque no se redacta porque C-AM es la decisi\u00f3n de la socia sobre si los insumos del grupo alcanzan para el informe maestro; redactar antes ser\u00eda trabajar sobre una base que nadie ha aceptado.",
   "3": "C-AM la decide la socia con la propiedad del grupo a la vista: matriz \u00faltima, matriz directa y su soporte. El sistema no la calcula.",
   "7": "El estado cuenta bloques aprobados porque el informe maestro se arma por partes y cada una la aprueba el documentador o el gerente.",
   "8": "El IM-2 no se redacta porque la norma exige los 5 principales productos y los que superen el 5 % de la facturaci\u00f3n; sin la lista no hay descripci\u00f3n del negocio.",
   "9": "Traer de la MAT completa el insumo porque los productos y su participaci\u00f3n ya est\u00e1n en la matriz; con el 100 % cubierto la IA puede redactar.",
   "11": "El aviso aparece porque la DIAN puede exigir traducci\u00f3n oficial de un informe en ingl\u00e9s. Aqu\u00ed solo se elige el idioma: el requerimiento se registra cuando la DIAN lo haga, no antes.",
   "12": "Con el rol de sustituta todav\u00eda notifica, porque presentar depende adem\u00e1s de que los ingresos consolidados del grupo lleguen a 81.000.000 UVT y ese dato no est\u00e1.",
   "13": "Sobre el umbral presenta: vence el d\u00e9cimo d\u00eda h\u00e1bil de diciembre por RN-PT-21 y la sanci\u00f3n es la del art. 651 ET, no la del 260-11, porque el pa\u00eds por pa\u00eds no es documentaci\u00f3n comprobatoria.",
   "15": "Cada jurisdicci\u00f3n pide nueve cifras y sus entidades porque eso es lo que traen las tablas del informe pa\u00eds por pa\u00eds; una casilla vac\u00eda no es un cero, es un dato que falta, y por eso las tablas siguen Incompletas.",
   "17": "La entidad lleva su actividad principal porque la segunda tabla del informe lista, por jurisdicci\u00f3n, cada entidad del grupo con lo que hace; sin actividad la fila no dice nada.",
   "19": "La notificaci\u00f3n lleva a la propia entidad porque es ella la que presenta. Traer del F6 el nombre de la matriz dir\u00eda que el informe lo presenta otra, y contradir\u00eda lo que la entidad va a radicar.",
   "20": "El requerimiento de traducci\u00f3n se registra en el encargo del a\u00f1o al que corresponde el informe, con la fecha en que la DIAN lo pidi\u00f3: el plazo corre desde ese hecho, y por eso no se admite una fecha futura.",
   "21": "El vencimiento se calcula a 20 d\u00edas h\u00e1biles con los festivos del par\u00e1metro porque ese es el plazo de respuesta y el d\u00eda h\u00e1bil se define por RN-PT-22.",
   "22": "FARMA DEMOSTRATIVA sale completa porque la semilla trae un caso de matriz colombiana obligada a presentar: IM aprobado, jurisdicciones con sus cifras y sus entidades, tablas Completas y la notificaci\u00f3n con ella misma como la entidad que presenta.",
   "18": "Las tablas quedan Completas cuando cada jurisdicci\u00f3n tiene sus cifras y sus entidades. El Excel es un borrador para revisar; el XML solo se ofrece si los par\u00e1metros del a\u00f1o lo piden."
  },
  "q": "Preparar el informe maestro por bloques y resolver el pa\u00eds por pa\u00eds seg\u00fan el rol de la entidad y el umbral, hasta las tablas completas y la notificaci\u00f3n.",
  "r": "Nota 04 del requerimiento (DUR 1.2.2.2.2.1 a 1.2.2.2.2.5 para el IM; Res. 227 art. 1.6.4.5 y Res. 5744/2024 para CbC), RN-PT-14, RN-PT-15, RN-PT-21 y RN-PT-85.",
  "s": "El sistema no redacta el informe maestro sin el arranque aprobado ni sin la decisi\u00f3n de la socia en C-AM, exige el insumo m\u00ednimo de cada bloque, calcula la traducci\u00f3n a 20 d\u00edas h\u00e1biles desde la fecha real del requerimiento, decide presentar o notificar seg\u00fan rol y umbral, pide por cada jurisdicci\u00f3n sus nueve cifras y sus entidades antes de dar las tablas por completas y llena la notificaci\u00f3n con la entidad que de verdad presenta."
 },
 "h16": {
  "p": {
   "1": "La secci\u00f3n revisa el archivo y no la matriz porque lo que se presenta ante la DIAN es el XML; la lista R1125 de la matriz no detecta errores de codificaci\u00f3n o encabezado.",
   "10": "La suplencia queda Vigente con fechas porque solo un socio delega en otro socio, m\u00e1ximo 60 d\u00edas, con motivo; vence sola para que la delegaci\u00f3n no quede abierta.",
   "12": "El enlace va al suplente porque la aprobaci\u00f3n est\u00e1 reservada al socio del encargo o a su suplente vigente; es personal, llega como aviso dentro del sistema y vale 24 horas.",
   "14": "La p\u00e1gina muestra compuertas, hallazgos A y residuos porque son las condiciones de C-EMI (RN-PT-86, 88 y 92): el socio decide con la misma informaci\u00f3n que en el escritorio.",
   "15": "Se pide confirmar en un segundo paso porque aprobar la emisi\u00f3n es un acto del socio: el enlace es personal y exige haber iniciado sesi\u00f3n.",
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
  "s": "El sistema revisa estructura, codificaci\u00f3n y reglas R1125 del XML y lo cruza con la matriz vigente, guarda cada evento con hora y la muestra en dos zonas, permite delegar C-EMI solo a otro socio con fechas y aprueba desde un enlace personal con un segundo paso de confirmaci\u00f3n."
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
   "2": "La secci\u00f3n nueva trae norma, insumos, protocolo y plantilla porque cada nodo del \u00e1rbol define de d\u00f3nde salen sus datos y c\u00f3mo se redacta; sin eso la IA no tendr\u00eda base.",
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
   "18": "La compuerta queda aprobada por la socia porque la nota 10 reserva C-ARR al socio; el encargo queda en Arranque aprobado y desde ah\u00ed sigue el an\u00e1lisis.",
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
   "7": "El archivo queda con su versi\u00f3n y en el expediente recibe RI-nn y huella porque RN-PT-42 exige identificar cada soporte y poder probar despu\u00e9s que no cambi\u00f3.",
   "8": "El sistema revisa cada Excel con el diccionario de residuos (RN-PT-44). Al cliente solo le avisa lo t\u00e9cnico, los v\u00ednculos a otros archivos: decirle de qui\u00e9n parece la hoja le revelar\u00eda datos de otra empresa; ese detalle queda en el expediente para la firma."
  },
  "q": "Recibir la matriz en la plantilla oficial, archivos grandes y un Excel con residuos, y proponer una brecha cuando el soporte no existe.",
  "r": "RN-PT-42 (SHA-256 y RI-nn), RN-PT-44 (residuos en Excel), brecha propuesta por el cliente y decidida por la firma antes de C-ARR (nota 10) y RN-PT-95 (el cliente no ve papeles de la firma).",
  "s": "El sistema muestra lo le\u00eddo antes de guardar, marca las 10 hojas le\u00eddas, da versi\u00f3n y huella a cada archivo, avisa al cliente de los v\u00ednculos externos de los anexos sin nombrar a otras empresas, deja la brecha como propuesta y oculta los papeles de trabajo al cliente."
 },
 "h7": {
  "p": {
   "1": "Cada validaci\u00f3n trae regla y celda porque la correcci\u00f3n debe ser exacta: V1 revisa integridad (RN-PT-47) y V2 cuadra contra los EEFF (RN-PT-48).",
   "2": "La importaci\u00f3n pide el motivo porque cambia la matriz de un encargo en curso y debe quedar dicho por qu\u00e9; las filas que ya estaban no se borran.",
   "3": "La tasa 720 % se marca porque RN-PT-51 toma por error de escala x1.000 cualquier tasa mayor que 100 por ciento.",
   "5": "Se ajusta el principal porque RN-PT-12 mide el tope de los pr\u00e9stamos (tipos 13 y 42) con el principal y no con los intereses.",
   "6": "El tipo 42 pasa a documentarse porque RN-PT-11 obliga el informe local por tipo cuyo acumulado supere 45.000 UVT; la sujeci\u00f3n se recalcula sola.",
   "7": "La matriz no se confirma porque tiene un error por corregir: RN-PT-31 exige identificar al vinculado del exterior (R1125-11, casillas 54 y 55). Y sin la matriz confirmada RN-PT-50 no deja generar el paquete.",
   "8": "Con Tax ID el vinculado sale con documento 42. El documento 43 con la serie 444444001 es solo para quien de verdad no tiene identificaci\u00f3n fiscal, y por eso lo declara el gerente o la socia con su motivo: no es un atajo para saltarse el dato.",
   "9": "El ajuste es una propuesta porque el sistema lo calcula seg\u00fan el indicador (aqu\u00ed el margen sobre costos y gastos) y muestra la f\u00f3rmula; decidir que esa es la cifra que va a la renta le toca a una persona [Verificar con asesor].",
   "11": "La confirmaci\u00f3n guarda nombre y fecha porque la casilla 86 es una cifra que el cliente lleva a su declaraci\u00f3n de renta; con ella la R1125-10 pasa a Cumple.",
   "14": "Los totales 27 a 33 se suman de los mismos registros porque la R1125-14 exige que el encabezado cuadre con la hoja 2; ECOREX no presenta nada ante la DIAN.",
   "15": "La tabla deja ver que el rango, el indicador y el ajuste van solo en el registro del tipo analizado: el ajuste es uno por tipo de operaci\u00f3n y no se reparte entre las dem\u00e1s (RN-PT-69).",
   "16": "El XML se arma con la estructura del Anexo T6.3 (cabecera y registros item) y el nombre Dmuisca_ del est\u00e1ndar; el aviso dice lo que falta para un archivo real: la tabla de pa\u00edses de la DIAN y el prevalidador.",
   "17": "La descarga queda en la bit\u00e1cora porque RN-PT-97 audita toda descarga con usuario, fecha y objeto.",
   "12": "La alerta que queda abierta no impide confirmar, pero el sistema exige explicarla: quien revise despu\u00e9s sabr\u00e1 por qu\u00e9 la matriz se acept\u00f3 con esa diferencia frente a los estados financieros (RN-PT-48).",
   "13": "El paquete solo se genera con la matriz confirmada (RN-PT-50). El concepto y el n\u00famero de env\u00edo van en el nombre del archivo; el n\u00famero es un consecutivo del cliente en el a\u00f1o."
  },
  "q": "Dejar la matriz de operaciones limpia, confirmar el ajuste a la mediana y generar el paquete del formato 1125 con sus totales, su tabla y su XML, viendo cada validaci\u00f3n en su celda.",
  "r": "RN-PT-47 y 48 (V1, V2), RN-PT-51 (escala), RN-PT-12 (pr\u00e9stamos por principal), RN-PT-31 con R1125-11 (identificaci\u00f3n del vinculado), RN-PT-68 con R1125-10 (ajuste confirmado) y RN-PT-50 con R1125-14 (totales 27 a 33).",
  "s": "El sistema ubica cada validaci\u00f3n en su regla y su celda, detecta tasas mal escaladas, recalcula la sujeci\u00f3n por tipo con el principal, no confirma la matriz con un vinculado sin identificar, pide confirmar el ajuste, no genera el paquete sin la matriz confirmada, cuadra los totales con la hoja 2 y arma la tabla y el XML del formato."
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
   "11": "La emisi\u00f3n no se puede aprobar porque C-EMI lista todo lo pendiente del encargo y el documento con un residuo no llega a Candidato (RN-PT-88): un c\u00f3digo interno en un informe entregado es un error visible ante la DIAN.",
   "13": "Pasa a Candidato porque RN-PT-86 exige cotejo con la DI, marcas y residuos en cero; solo entonces el socio puede firmar.",
   "16": "Se desactualizan porque RN-PT-81 marca todo nodo que use un dato can\u00f3nico que cambi\u00f3; el documento sale de Candidato porque la verificaci\u00f3n ya no es v\u00e1lida.",
   "17": "El paquete queda Desactualizado porque el 1125 lleva rango y ajuste; si no se regenera, la DI contradir\u00eda al informe (R1125-15).",
   "2": "No se redacta porque RN-PT-85 exige el insumo fuente completo: el resumen ejecutivo depende del F-C3, que a\u00fan no est\u00e1 guardado.",
   "4": "La cifra sin fuente va en amarillo porque RN-PT-82 proh\u00edbe cifras sin origen en un borrador de IA; la marca de validaci\u00f3n la detiene hasta respaldarla.",
   "5": "Aceptar el borrador es obligatorio porque RN-PT-84 deja todo texto de IA como borrador hasta que un usuario de la firma lo asume; con marcas no se aprueba por RN-PT-82.",
   "6": "La ventana llega vac\u00eda y pide el dato y el soporte del expediente porque validar es afirmar que una persona lo ley\u00f3 all\u00ed; esa trazabilidad es lo que sostiene el informe ante una revisi\u00f3n.",
   "7": "El avance sube 8 % porque cada nodo tiene un peso en la biblioteca y el porcentaje del documento es la suma de pesos aprobados.",
   "8": "Las dem\u00e1s salen como Borrador de IA porque RN-PT-84 no permite que un texto generado cuente como aprobado sin revisi\u00f3n humana.",
   "9": "El documento queda Listo para verificar porque el 100 % aprobado es condici\u00f3n previa de la verificaci\u00f3n cruzada global (RN-PT-86)."
  },
  "q": "Construir el informe local secci\u00f3n por secci\u00f3n, con cifras validadas, hasta llevarlo a Candidato, y ver qu\u00e9 pasa cuando cambia el rango.",
  "r": "RN-PT-85 (sin insumo no se redacta), RN-PT-82 y 84 (cifras con fuente, borrador de IA aceptado), RN-PT-86 (verificaci\u00f3n cruzada), RN-PT-88 (residuos) y RN-PT-81 (Desactualizado).",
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
   "17": "Se ancla la biblioteca (RN-PT-04) para que un cambio posterior de metodolog\u00eda no altere este encargo. El encargo queda Activo y sin tarjetas en el tablero porque activar no dispara flujos: cada uno espera su fecha. La invitaci\u00f3n vale 72 horas (RN-PT-98); con ella el administrador del cliente crea su propia contrase\u00f1a y registra un segundo factor.",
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
   "49": "El archivo queda con su versi\u00f3n y en el expediente recibe RI-nn y huella porque RN-PT-42 exige SHA-256 y RI-nn para todo soporte: la huella prueba despu\u00e9s que el archivo no cambi\u00f3.",
   "50": "El sistema revisa cada Excel (RN-PT-44) buscando contenido de otra empresa, v\u00ednculos externos, macros y errores. Al cliente solo le avisa lo t\u00e9cnico, los v\u00ednculos: decirle de qui\u00e9n parece una hoja ser\u00eda revelarle datos de otro cliente; ese detalle lo ve la firma.",
   "51": "El indicador se calcula al enviar la MAT porque la parte analizada usa cifras del a\u00f1o de la hoja 10; con TU el margen sobre costos y gastos sale de ingresos y costos.",
   "52": "El flujo del informe maestro se dispara 75 d\u00edas antes, en su propia fecha. Su \u00fanico formulario es el F6, que ya se hab\u00eda pedido con el flujo del informe local: el sistema lleva la cuenta de qu\u00e9 formulario se pidi\u00f3 y no repite el correo al cliente.",
   "53": "El campo marca 6800 porque RN-PT-51 considera posible error de escala toda tasa mayor que 100 o menor que 0,001 por ciento; el bloque 1 ya sabe que hay pr\u00e9stamos por la matriz.",
   "55": "El bloque 7 calcula deuda sobre patrimonio porque el art. 118-1 del ET limita la deducci\u00f3n de intereses sobre 2 a 1 (RN-PT-73); por debajo, la certificaci\u00f3n del bloque 10 no se exige.",
   "56": "El inherente y el residual se calculan solos porque el F2 define inherente = probabilidad por impacto y residual = inherente por factor de control (1, 0,6 o 0,3).",
   "58": "El aviso aparece porque RN-PT-46 exige que las participaciones porcentuales sumen 100 %; es alerta y no bloqueo porque el cliente puede tener redondeos que explicar.",
   "59": "Su encargo cuenta solo los formularios que aplican porque el No aplica fijado al crear el encargo no entra en la compuerta C-ARR ni en el conteo de lo que le falta al cliente.",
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
   "73": "El gerente no tiene c\u00f3mo aprobar C-ARR porque la nota 10 reserva esa compuerta al socio. La sujeci\u00f3n ya figura en firme porque se recalcul\u00f3 con las cifras de la matriz y del F1 aceptados, no con el estimado del alta.",
   "74": "El resumen de brechas aparece antes de aprobar porque la nota 10 pide que el socio decida el arranque sabiendo qu\u00e9 insumo no existe, por qu\u00e9 y qui\u00e9n lo admiti\u00f3.",
   "75": "La socia s\u00ed aprueba porque todos los formularios que aplican est\u00e1n Aceptados y la brecha fue admitida; la bit\u00e1cora deja escrito con qu\u00e9 brecha se dio el arranque y el encargo queda en Arranque aprobado.",
   "76": "El flujo de la declaraci\u00f3n se dispara 60 d\u00edas antes aunque el informe local ya vaya adelante: cada obligaci\u00f3n tiene su tarjeta y su responsable. El proceso diario corre tambi\u00e9n los domingos, y los formularios no se piden dos veces.",
   "77": "El bloque queda incompleto porque RN-PT-33 exige identificar matriz \u00faltima y directa con documento soporte cuando hay grupo: sin eso la socia no tiene base para decidir la compuerta C-AM.",
   "78": "RN-PT-33 exige la matriz \u00faltima y la directa con un soporte. El organigrama es una brecha que la firma admiti\u00f3, as\u00ed que el sistema no lo vuelve a pedir ni acepta uno que llegue por fuera: ofrece un documento que ya est\u00e1 en el expediente, con su RI, donde consta la situaci\u00f3n de control. Lo que no pas\u00f3 por el portal no existe para el expediente. La ciudad de cada vinculado la pide el formato 1125 (RN-PT-31).",
   "79": "La matriz muestra V1 y V2 porque RN-PT-47 revisa integridad (tipos, montos, duplicados) y RN-PT-48 cuadra totales con los EEFF; las R1125 anticipan errores del formato.",
   "81": "La validaci\u00f3n marca 6800 porque RN-PT-51 detecta tasas fuera del rango razonable como error de escala x1.000, igual que lo hizo el F4 del cliente.",
   "82": "Cada validaci\u00f3n dice la regla y la fila que la produce: as\u00ed la correcci\u00f3n es exacta y no se busca a ojo en la hoja.",
   "83": "El principal se exige porque RN-PT-12 mide el tope de los pr\u00e9stamos (tipos 13 y 42) con el principal, y la R1125-05 pide principal y saldo en el formato.",
   "84": "La matriz no se confirma porque RN-PT-50 bloquea la declaraci\u00f3n ante cualquier regla del formato incumplida: la R1125-07 exige indicador de rentabilidad con PR, CA y TU (RN-PT-64). Sin matriz confirmada no hay paquete, y la casilla 88 no admite quedar en blanco porque va en cada registro.",
   "85": "Las alertas A desaparecen porque con el PLI asignado las dos operaciones con TU ya cumplen la R1125-07; para el paquete falta todav\u00eda la casilla 88.",
   "86": "Las casillas 87 y 88 son datos del encargo que se repiten en cada registro del 1125. La 87 la trae el F1 del cliente; la 88 la responde una persona de la firma porque el sistema no puede suponer que no hay acuerdo de costos compartidos: un NO puesto por defecto ser\u00eda una afirmaci\u00f3n ante la DIAN que nadie hizo.",
   "87": "El paquete arma el 1125 con el total del F120 porque la R1125-14 exige que los totales del encabezado cuadren con la suma de registros; el concepto y el n\u00famero de env\u00edo van en el nombre del archivo. ECOREX no presenta ante la DIAN.",
   "88": "La tabla muestra lo mismo que llevar\u00e1 el archivo, casilla por casilla, porque as\u00ed se revisa con el formulario en la mano: la deducibilidad de los egresos (casilla 66) y el saldo del pr\u00e9stamo (casilla 68) vienen del archivo del cliente; el sistema no los supone.",
   "89": "El XML sigue la estructura del Anexo T6.3 de la DIAN (cabecera y un registro item por operaci\u00f3n) porque es el archivo que el cliente va a cargar. El aviso deja dicho lo que la maqueta no tiene: la tabla de pa\u00edses de la DIAN y el paso por el prevalidador.",
   "91": "La consulta no corre porque C-EXT es la compuerta de las fuentes externas: traer datos de afuera necesita la autorizaci\u00f3n del socio o del gerente, con motivo, antes de cargarlos.",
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
   "108": "El paquete se genera de nuevo porque RN-PT-81 marc\u00f3 Desactualizado el anterior al cambiar el rango. La casilla 86 sale del ajuste confirmado, y un paquete armado antes del an\u00e1lisis no lo tra\u00eda: si se quedar\u00e1 ese, la declaraci\u00f3n dir\u00eda una cosa y el informe otra.",
   "109": "La notificaci\u00f3n del pa\u00eds por pa\u00eds tiene su propio flujo, 45 d\u00edas antes, porque viaja dentro de la declaraci\u00f3n y vence con ella. Su \u00fanico formulario (el F6) ya estaba pedido y aceptado, as\u00ed que la tarjeta nace sin nada pendiente del cliente.",
   "111": "El borrador marca en amarillo las cifras porque RN-PT-82 proh\u00edbe cifras sin fuente en un texto de IA: cada una queda como marca de validaci\u00f3n hasta que alguien la respalde.",
   "112": "No se aprueba con marcas porque RN-PT-82 y RN-PT-84 exigen que una persona de la firma valide cada cifra y acepte el texto de IA antes de que cuente como aprobado.",
   "113": "La ventana llega vac\u00eda porque validar es afirmar que una persona ley\u00f3 el dato en un soporte: si el sistema lo trajera precargado, la validaci\u00f3n ser\u00eda un clic y no una lectura (RN-PT-82).",
   "114": "El avance sube porque cada secci\u00f3n tiene un peso en la biblioteca y el porcentaje del documento es la suma de los pesos aprobados.",
   "117": "La verificaci\u00f3n detecta el c\u00f3digo F3.1 porque RN-PT-88 busca c\u00f3digos internos, nombres de otros clientes y notas; un residuo as\u00ed bloquea Candidato y, despu\u00e9s, C-EMI.",
   "119": "El documento queda Candidato porque RN-PT-86 exige verificaci\u00f3n cruzada global limpia: cifras consistentes, cero marcas, cotejo AL-DI sin diferencias (RN-PT-87) y sin residuos.",
   "121": "El informe maestro puede ser uno solo para todo el grupo: si lo prepara la casa matriz, la firma no lo redacta, pero debe quedar dicho por qui\u00e9n decide el alcance, que es el gerente o la socia.",
   "122": "El documento del grupo se adjunta al expediente porque es la evidencia de que la obligaci\u00f3n est\u00e1 cubierta; sin \u00e9l la emisi\u00f3n seguir\u00eda bloqueada por informe maestro sin terminar.",
   "123": "La notificaci\u00f3n se completa ahora porque viaja en las casillas 37 a 44 de la declaraci\u00f3n informativa y vence con ella (RN-PT-15); sin esos datos la emisi\u00f3n no pasa.",
   "124": "C-AM la decide la socia porque es un juicio: si lo que se sabe del grupo alcanza para sostener el informe maestro. El sistema muestra la matriz \u00faltima, la directa y su soporte, pero no decide.",
   "125": "La compuerta queda con nombre, fecha y motivo porque toda decisi\u00f3n de compuerta es auditable; sin C-AM aprobada la emisi\u00f3n no pasa.",
   "128": "El hallazgo no se guarda porque RN-PT-91 exige referencia de evidencia RI-nn: un hallazgo sin soporte no es verificable ni defendible ante una revisi\u00f3n posterior.",
   "129": "El hallazgo lleva un soporte del expediente (su RI) para que la objeci\u00f3n se pueda comprobar: aqu\u00ed la consulta de la base de comparables, donde consta la actividad del comparable objetado. La capa C6 (consultas externas) le da el c\u00f3digo C6-1 y solo cabe porque este encargo s\u00ed tuvo una consulta autorizada. El sem\u00e1foro de la revisi\u00f3n de calidad pasa a rojo porque RN-PT-92 lo pone as\u00ed con un hallazgo A abierto: calidad manda sobre la emisi\u00f3n mientras no se corrija.",
   "130": "La ronda de revisi\u00f3n se cierra aunque haya un hallazgo abierto porque el informe de revisi\u00f3n deja constancia de lo que Calidad encontr\u00f3 en esta versi\u00f3n: el informe y la matriz de hallazgos entran al expediente con el sem\u00e1foro de calidad en rojo. No habilita la emisi\u00f3n; la documenta.",
   "131": "C-EMI no pasa porque la nota 10 y RN-PT-92 impiden emitir con un hallazgo A abierto: el flujo devuelve el encargo a elaboraci\u00f3n.",
   "132": "El documentador no puede aprobar porque RN-PT-93 exige que C-EMI la apruebe un socio distinto de quien document\u00f3: segregaci\u00f3n de funciones.",
   "133": "Solo calidad cierra porque el ciclo de hallazgos (PRO-RAL-01) pide control de cierre independiente con evidencia de la correcci\u00f3n; el autor no se revisa a s\u00ed mismo.",
   "134": "El hallazgo A deja la emisi\u00f3n bloqueada (RN-PT-92) todo el tiempo que tarde la correcci\u00f3n: el reloj corre, el sem\u00e1foro de calidad sigue en rojo y nadie puede aprobar por encima de calidad.",
   "136": "Las secciones y el paquete pasan a Desactualizado porque RN-PT-81 marca todo lo que usa un dato can\u00f3nico que cambi\u00f3; el documento sale de Candidato porque ya no est\u00e1 verificado.",
   "137": "La confirmaci\u00f3n cae porque estaba atada a la mediana anterior: con otro rango la cifra confirmada ya no es la que resulta, y el sistema no la lleva a la declaraci\u00f3n sin que alguien la mire de nuevo.",
   "139": "El ajuste confirmado con el rango vigente es el que leer\u00e1n el 3.10 y la casilla 86, para que informe y declaraci\u00f3n digan la misma cifra (R1125-15).",
   "142": "La verificaci\u00f3n coteja el informe contra el paquete de la declaraci\u00f3n, campo por campo (RN-PT-87). Con el paquete Desactualizado (RN-PT-81) ese cotejo dir\u00eda que todo cuadra contra cifras viejas; por eso el sistema se detiene y pide generarlo de nuevo antes de verificar.",
   "143": "El paquete se regenera porque el 1125 lleva el rango y el ajuste (casillas 78 a 86): con el rango vigente la declaraci\u00f3n y el informe dicen la misma cifra (R1125-15).",
   "144": "Vuelve a Candidato porque la verificaci\u00f3n cruzada (RN-PT-86) se repite sobre la versi\u00f3n nueva y encuentra cero residuos y cero diferencias con la declaraci\u00f3n.",
   "147": "El cierre queda con qui\u00e9n, cu\u00e1ndo y evidencia porque el hallazgo es parte de la bit\u00e1cora de calidad; el sem\u00e1foro de la revisi\u00f3n de calidad se recalcula seg\u00fan RN-PT-92.",
   "148": "Hace falta una segunda revisi\u00f3n porque la primera describ\u00eda un documento con un hallazgo A abierto, y desde entonces cambiaron el rango, el ajuste y tres secciones. La nueva trae el control de cierre: qu\u00e9 pas\u00f3 con cada hallazgo de la ronda anterior. Sin revisi\u00f3n vigente la socia no puede aprobar.",
   "150": "La socia ve la cifra antes de aprobar porque el ajuste a la mediana cambia la renta del cliente: es una decisi\u00f3n de la firma, no un dato t\u00e9cnico escondido en un cap\u00edtulo. La pantalla dice qui\u00e9n lo confirm\u00f3, cu\u00e1ndo y con qu\u00e9 rango. Esta vista es una propuesta de la maqueta para validar con la firma.",
   "151": "C-EMI pasa porque se cumplen todas sus condiciones: sin hallazgos A abiertos (RN-PT-92), sin residuos (RN-PT-88), documento en Candidato (RN-PT-86), paquete de la declaraci\u00f3n vigente (RN-PT-81), informe maestro cubierto, notificaci\u00f3n completa, C-AM y C-EXT decididas y un socio distinto del documentador (RN-PT-93). La bit\u00e1cora deja dicho que aprob\u00f3 con el ajuste a la vista.",
   "152": "La calculadora muestra la sanci\u00f3n con su base, el retraso y los topes porque las tarifas y topes del art. 260-11 son par\u00e1metros del a\u00f1o. Es una estimaci\u00f3n de exposici\u00f3n, no una liquidaci\u00f3n: no incluye alivios temporales.",
   "154": "La versi\u00f3n publicada lleva huella y es inmutable porque RN-PT-89 lo exige; el aviso sale sin adjuntos porque RN-PT-96 proh\u00edbe archivos y cifras en correos.",
   "156": "Cada descarga sale con un enlace personal de 15 minutos porque RN-PT-97 exige enlaces firmados de corta vida y registro de cada descarga con usuario, fecha e IP.",
   "157": "El enlace vencido se rechaza y queda en la bit\u00e1cora porque RN-PT-97 audita toda descarga e intento: un enlace reenviado por correo no debe servir indefinidamente.",
   "158": "El cliente ve el resultado en el portal porque la cifra afecta su declaraci\u00f3n de renta y no deber\u00eda enterarse busc\u00e1ndola en un cap\u00edtulo del informe. Se muestra solo dentro del portal: RN-PT-96 proh\u00edbe cifras en los correos. Esta vista es una propuesta de la maqueta para validar con la firma.",
   "159": "\u00abEnterado\u00bb deja escrito qui\u00e9n lo vio y cu\u00e1ndo: si despu\u00e9s hay diferencias sobre el ajuste, la firma puede mostrar que el cliente lo conoci\u00f3 antes de presentar.",
   "160": "Los recordatorios de vencimiento (RN-PT-24; los d\u00edas se configuran en los par\u00e1metros del a\u00f1o) salen mientras el encargo est\u00e1 en curso en la firma. Entregado el estudio, lo que falta es del cliente: el sistema ya no empuja al equipo.",
   "161": "RN-PT-23 pide verificar el RUT y la firma electr\u00f3nica a m\u00e1s tardar tres d\u00edas h\u00e1biles antes del vencimiento, porque son los dos motivos por los que un cliente no logra presentar el \u00faltimo d\u00eda. El sistema crea la tarea ese d\u00eda, una sola vez, a nombre del gerente.",
   "162": "La tarea es del gerente porque es quien habla con el cliente: el RUT y la firma electr\u00f3nica son del cliente, y la firma deja constancia de que lo confirm\u00f3 antes del vencimiento.",
   "163": "El sistema no presenta ante la DIAN: el cliente lo hace con su firma electr\u00f3nica y despu\u00e9s carga el acuse. Presentar dos d\u00edas antes del vencimiento deja margen por si la DIAN rechaza el archivo.",
   "164": "El di\u00e1logo pide copiar los datos del acuse porque el acuse es la prueba de que el cliente present\u00f3 esa obligaci\u00f3n y no otra: n\u00famero del formulario, NIT, a\u00f1o y fecha se comparan con la obligaci\u00f3n.",
   "165": "El acuse se rechaza porque el NIT escrito no corresponde a la obligaci\u00f3n; aceptar cualquier dato dejar\u00eda como Presentada una obligaci\u00f3n sin prueba. El rechazo queda en la bit\u00e1cora.",
   "166": "La obligaci\u00f3n pasa a Presentada porque el acuse corresponde y queda ligado a la versi\u00f3n publicada. El pa\u00eds por pa\u00eds queda Notificado con ese acuse porque la notificaci\u00f3n va dentro de la declaraci\u00f3n.",
   "167": "Todas las obligaciones quedan Presentadas porque cada una tiene su acuse; ECOREX no presenta ante la DIAN, registra la prueba de que el cliente present\u00f3. El encargo sigue Entregado hasta que la socia lo cierre.",
   "169": "Las tarjetas terminan en la columna Presentado porque el estado del flujo BPMN mueve la columna del tablero; nadie las arrastr\u00f3 a mano.",
   "171": "La biblioteca cuenta hallazgos por tipo porque RN-PT-94 alerta un defecto del proceso cuando el mismo tipo aparece en tres encargos; con dos a\u00fan no se enciende.",
   "172": "La cartera cuenta el encargo en Terminados porque ya fue entregado y tiene todos sus acuses; por estado figura en Entregado, a la espera del cierre. Los dem\u00e1s encargos no se movieron mientras el reloj avanz\u00f3 seis meses: el sem\u00e1foro del encargo se recalcula con la holgura y los pendientes vencidos del cliente, y por eso todos los activos pasan a rojo.",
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
  "p": {
   "1": "La matriz de INDUSTRIAS MUESTRA est\u00e1 sin errores: sus tres operaciones vienen del archivo del cliente con la casilla 66 respondida.",
   "10": "El paquete queda en la lista con su n\u00famero, qui\u00e9n lo gener\u00f3 y el nombre del XML; la bit\u00e1cora guarda el mismo dato.",
   "2": "La fila nueva es un egreso (36, otros servicios) tecleado por la firma.",
   "3": "Se escribe el monto para que la fila sea una operaci\u00f3n completa.",
   "4": "La validaci\u00f3n marca la celda I5 porque el sistema no asume que el egreso fue deducible: con NO, el registro no lleva m\u00e9todo ni rango, as\u00ed que la respuesta cambia lo que se declara.",
   "5": "La matriz no se confirma porque la casilla 66 sin responder es un error: sin confirmar, el bot\u00f3n del paquete sigue apagado y la regla R1125-03 figura por corregir.",
   "6": "Diego responde SI con el dato del cliente; queda en la bit\u00e1cora qui\u00e9n lo respondi\u00f3.",
   "7": "Ya no hay errores, pero la fila nueva deja dos alertas: los egresos ya no cuadran con los estados financieros y el F1 declaraba una operaci\u00f3n menos. Con alertas abiertas la confirmaci\u00f3n pide una explicaci\u00f3n.",
   "8": "La matriz queda confirmada con la explicaci\u00f3n en la bit\u00e1cora: quien lea despu\u00e9s sabe por qu\u00e9 se acept\u00f3 con las alertas abiertas.",
   "9": "La ventana pide el concepto (inicial o reemplazo) y el n\u00famero de env\u00edo porque ese n\u00famero es un consecutivo del cliente ante la DIAN y va en el nombre del archivo."
  },
  "q": "Evitar que un egreso salga en la declaraci\u00f3n como deducible sin que nadie lo haya dicho.",
  "r": "Casilla 66 del formato 1125 (costo o deducci\u00f3n solicitado en renta: SI o NO; obligatoria en los tipos 30 a 58) y regla R1125-03; RN-PT-50 la hace bloqueante.",
  "s": "La matriz tiene la columna I para la casilla 66. Lo que viene en el archivo del cliente trae su respuesta; lo que teclea la firma no tiene respuesta por defecto. Mientras falte, la validaci\u00f3n marca la celda, R1125-03 incumple y el paquete no se genera."
 },
 "D07": {
  "q": "Declarar un pr\u00e9stamo con vinculados con sus tres datos: principal, saldo al cierre y tasa.",
  "r": "Casillas 67 (monto del principal) y 68 (saldo del principal a 31 de diciembre) del formato 1125 y regla R1125-05: en los tipos 13 y 42 son obligatorias y el monto de la operaci\u00f3n es el inter\u00e9s.",
  "s": "La matriz tiene la columna H para el saldo. Si falta, el sistema no repite el principal: nombra la celda y bloquea el paquete hasta que se escriba el dato.",
  "p": {
   "1": "La validaci\u00f3n marca la celda H5: el pr\u00e9stamo trae principal y tasa pero no el saldo a 31 de diciembre.",
   "2": "La validaci\u00f3n nombra la celda exacta, H5, para no buscarla en la tabla.",
   "3": "Diego escribe el saldo que inform\u00f3 el cliente: es menor que el principal porque hubo abonos en el a\u00f1o.",
   "4": "Sin errores en el pr\u00e9stamo: la casilla 67 lleva el principal y la 68 el saldo, cada una con su dato."
  }
 },
 "D08": {
  "p": {
   "1": "Los datos del encargo que van en cada registro est\u00e1n junto a la matriz, porque se declaran una vez y se repiten en todos los registros.",
   "10": "El paquete queda en la lista con su n\u00famero, qui\u00e9n lo gener\u00f3 y el nombre del XML; la bit\u00e1cora guarda el mismo dato.",
   "2": "La casilla 88 est\u00e1 sin responder y el sistema lo dice.",
   "3": "La matriz se confirma porque la casilla 88 no es una alerta de la matriz: es un dato del encargo que revisa la lista de reglas del formato.",
   "4": "La ventana pide el concepto (inicial o reemplazo) y el n\u00famero de env\u00edo porque ese n\u00famero es un consecutivo del cliente ante la DIAN y va en el nombre del archivo.",
   "5": "El paquete no se genera porque una regla del formato incumple: la ventana dice cu\u00e1l y qu\u00e9 falta, y no cambia nada.",
   "6": "Se cierra la ventana para responder la casilla en la misma pesta\u00f1a.",
   "7": "Diego responde NO con lo que confirm\u00f3 el cliente; queda en la bit\u00e1cora.",
   "8": "Hay que confirmar de nuevo porque la casilla 88 va en cada registro: al cambiarla, la matriz qued\u00f3 otra vez sin confirmar.",
   "9": "La ventana pide el concepto (inicial o reemplazo) y el n\u00famero de env\u00edo porque ese n\u00famero es un consecutivo del cliente ante la DIAN y va en el nombre del archivo."
  },
  "q": "No declarar por omisi\u00f3n que la empresa no tiene acuerdos de costos compartidos ni reestructuraciones.",
  "r": "Casillas 87 (reestructuraci\u00f3n empresarial) y 88 (acuerdo de costos compartidos) del formato 1125: SI o NO, obligatorias en cada registro. Que falte una bloquee el paquete es RN-PT-50 aplicada por la maqueta.",
  "s": "La casilla 87 se toma de la respuesta del cliente en su formulario F1 cuando ya la dio; la 88 la responde la firma en la pesta\u00f1a Matriz. El sistema no escribe NO por defecto: si falta una, el paquete no se genera."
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
  "p": {
   "1": "El ajuste aparece confirmado con la propuesta del sistema.",
   "2": "Rechazar un comparable pide motivo (RN-PT-65).",
   "3": "Con un comparable menos el rango y la mediana cambian.",
   "4": "El ajuste queda otra vez por confirmar: la cifra anterior era para otra mediana.",
   "5": "R1125-10 incumple porque el resultado sigue fuera del rango y no hay ajuste confirmado para el rango vigente.",
   "6": "Con R1125-10 en incumple el paquete no se genera: la lista de reglas lo dice y el bot\u00f3n pide adem\u00e1s confirmar la matriz."
  },
  "q": "Que un ajuste confirmado no siga valiendo cuando cambian los datos con los que se calcul\u00f3.",
  "r": "RN-PT-81 (un cambio en un dato de origen desactualiza lo que depende de \u00e9l), RN-PT-68 y R1125-10.",
  "s": "La confirmaci\u00f3n guarda con qu\u00e9 rango, indicador y cifras se dio. Si alguno cambia, la confirmaci\u00f3n deja de valer: el ajuste vuelve a quedar por confirmar con la nueva propuesta y el paquete se bloquea."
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
   "5": "El resumen muestra el hallazgo A autom\u00e1tico. El sem\u00e1foro no cambia: no cuenta hallazgos."
  }
 },
 "TP01": {
  "p": {
   "1": "El Programador de flujos muestra para cada flujo cu\u00e1ntos d\u00edas antes del vencimiento se dispara y en qu\u00e9 fecha cae: nada sale antes de ese d\u00eda.",
   "3": "Se adelantan 20 d\u00edas de una vez para ver qu\u00e9 hace el proceso diario cuando el salto cubre dos fechas de disparo distintas.",
   "4": "El proceso diario corre cada d\u00eda del salto, no una sola vez al final: cada flujo se dispara el d\u00eda que le tocaba y la tarea nace con esa fecha.",
   "6": "La bit\u00e1cora deja cada disparo con su propia fecha (18 de julio y 2 de agosto), no con la del d\u00eda al que salt\u00f3 el reloj, y dice la tarea que cre\u00f3. El disparo no le env\u00eda nada al cliente."
  },
  "q": "Que la bit\u00e1cora y el tablero cuenten lo que pas\u00f3 el d\u00eda en que pas\u00f3, aunque el reloj de la maqueta salte varias semanas.",
  "r": "Nota 10: el programador dispara cada flujo N d\u00edas antes del vencimiento de su obligaci\u00f3n (RN-PT-20 fija el vencimiento). Trazabilidad de la bit\u00e1cora: cada hecho con su fecha.",
  "s": "El sistema recorre los d\u00edas del salto, dispara cada flujo en su fecha y fecha la tarea y la bit\u00e1cora con ese d\u00eda. El disparo solo crea la tarea en el tablero."
 },
 "TP02": {
  "p": {
   "1": "Los cap\u00edtulos est\u00e1n aprobados, pero el documento no est\u00e1 verificado: el cambio del rango tumb\u00f3 la verificaci\u00f3n anterior (RN-PT-81).",
   "2": "El sistema se detiene antes de cotejar porque el paquete de la declaraci\u00f3n est\u00e1 Desactualizado: comparar el informe con cifras viejas dar\u00eda un \"sin diferencias\" que no es cierto.",
   "4": "El rango va en las casillas 79 a 84 del registro: al cambiar, el paquete dej\u00f3 de valer y la matriz qued\u00f3 sin confirmar.",
   "5": "Se propone el n.\u00ba 2 porque el n.\u00ba 1 ya se us\u00f3: un n\u00famero de env\u00edo no se repite en el cliente.",
   "6": "El paquete queda en la lista con su n\u00famero, qui\u00e9n lo gener\u00f3 y el nombre del XML; la bit\u00e1cora guarda el mismo dato.",
   "8": "Con el paquete vigente el cotejo s\u00ed corre (RN-PT-87): sin diferencias, sin marcas y sin residuos, el documento pasa a Candidato."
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
   "3": "La versi\u00f3n queda por aprobar porque metodolog\u00eda prepara y el socio aprueba (RF-MET-08). Mientras tanto la biblioteca vigente sigue siendo la 3 y los encargos que se activen hoy se fijan a ella.",
   "4": "Laura no ve los botones Aprobar y Devolver porque no decide lo que ella misma prepar\u00f3: si la misma persona prepara y aprueba, la aprobaci\u00f3n no controla nada. Tampoco puede preparar otra versi\u00f3n mientras esta espera.",
   "7": "Al aprobar la socia, la versi\u00f3n 4 pasa a regir y la lista de versiones guarda los dos nombres: qui\u00e9n la prepar\u00f3 y qui\u00e9n la decidi\u00f3."
  },
  "q": "Que una versi\u00f3n nueva de la biblioteca no empiece a regir con la sola mano de metodolog\u00eda.",
  "r": "Nota 10, P-02 y RF-MET-08: la biblioteca aprobada es de versi\u00f3n N; metodolog\u00eda prepara y publica, y el socio aprueba los cambios. RN-PT-04: los encargos se anclan a la versi\u00f3n vigente.",
  "s": "El sistema guarda la versi\u00f3n preparada como pendiente, sigue aplicando la vigente, no deja que metodolog\u00eda la apruebe ni que prepare otra mientras tanto, y la publica solo cuando un socio la aprueba, dejando ambos nombres en el historial."
 },
 "BB02": {
  "p": {
   "6": "Devolver abre una ventana con el cambio que se devuelve y un campo para el motivo: la decisi\u00f3n queda escrita junto a la versi\u00f3n.",
   "7": "Sin motivo no se devuelve porque metodolog\u00eda necesita saber qu\u00e9 corregir; una devoluci\u00f3n muda obliga a adivinar.",
   "8": "La v4 no se publica: el 2.9 sale del \u00e1rbol, sigue rigiendo la v3 y el historial guarda qui\u00e9n la devolvi\u00f3 y por qu\u00e9. Metodolog\u00eda puede preparar otra con la correcci\u00f3n.",
   "9": "La versi\u00f3n 4 no pasa a regir: el 2.9 sale de la lista, sigue rigiendo la 3 y la lista de versiones guarda qui\u00e9n la devolvi\u00f3 y por qu\u00e9. El n\u00famero 4 no se vuelve a usar: la siguiente que prepare metodolog\u00eda ser\u00e1 la 5."
  },
  "q": "Que la socia pueda decir que no a una versi\u00f3n de la biblioteca y que eso quede escrito.",
  "r": "RF-MET-08 (nota 10, P-02): el socio aprueba los cambios de la biblioteca; aprobar supone poder devolver. RN-PT-04: lo que no se publica no llega a ning\u00fan encargo.",
  "s": "El sistema exige el motivo de la devoluci\u00f3n, retira el cambio preparado, mantiene la versi\u00f3n vigente y deja la versi\u00f3n devuelta en la lista de versiones con el nombre de la socia y su nota."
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
  "r": "Nota 04: la traducci\u00f3n oficial se entrega dentro de los d\u00edas h\u00e1biles que fijan los par\u00e1metros del a\u00f1o (20 de entrada), contados desde la solicitud de la DIAN. El requerimiento se registra cuando la DIAN ya lo pidi\u00f3: no se admite una fecha futura.",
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
   "10": "Los hallazgos y las rondas de revisi\u00f3n viven en la pesta\u00f1a Calidad de la ficha, igual que en el sistema real.",
   "13": "Dos letras no bastan porque la motivaci\u00f3n va al informe de revisi\u00f3n y debe entenderse sola, por alguien que lo lea a\u00f1os despu\u00e9s.",
   "15": "El hallazgo deja de bloquear porque Aceptado con motivaci\u00f3n es un estado resuelto: la socia asumi\u00f3 el riesgo con su nombre y su fecha. El hallazgo no desaparece: queda en la matriz con el motivo."
  },
  "q": "Decidir qu\u00e9 pasa con un hallazgo A que no se pudo corregir del todo: dejarlo en Parcial o que la socia lo acepte con su motivaci\u00f3n.",
  "r": "Estados del hallazgo del requerimiento: Abierto, Parcial, Cerrado y Aceptado con motivaci\u00f3n. RN-PT-92: un hallazgo A sin resolver bloquea la emisi\u00f3n. Criterio de la maqueta, por confirmar con la firma: acepta solo la socia del encargo, con una motivaci\u00f3n de al menos 20 caracteres.",
  "s": "El sistema cuenta el hallazgo Parcial como sin resolver, no deja que Calidad lo acepte, exige a la socia una motivaci\u00f3n que explique la decisi\u00f3n y, aceptado, lo saca del bloqueo dejando su nombre, la fecha y el motivo en la bit\u00e1cora y en el informe de revisi\u00f3n."
 },
 "CA-03": {
  "p": {
   "2": "La ronda pide la conclusi\u00f3n porque el informe de revisi\u00f3n tiene que decir, en palabras de Calidad, qu\u00e9 encontr\u00f3: el sem\u00e1foro solo no lo explica.",
   "3": "La revisi\u00f3n 1 sale en amarillo porque hay un hallazgo B abierto: el informe no espera a que todo est\u00e9 limpio, deja constancia de lo que Calidad encontr\u00f3 en esta versi\u00f3n.",
   "4": "No se emite otra porque nada cambi\u00f3 desde la revisi\u00f3n 1: dos informes iguales no le dicen nada nuevo a la socia.",
   "8": "La revisi\u00f3n 1 queda sin efecto porque describe un hallazgo abierto que ya no lo est\u00e1: lo que diga el informe tiene que coincidir con el estado real.",
   "9": "La ronda pide la conclusi\u00f3n porque el informe de revisi\u00f3n tiene que decir, en palabras de Calidad, qu\u00e9 encontr\u00f3: el sem\u00e1foro solo no lo explica.",
   "10": "La revisi\u00f3n 2 trae el control de cierre porque la socia necesita ver, hallazgo por hallazgo, qu\u00e9 pas\u00f3 con lo que estaba sin resolver en la ronda anterior."
  },
  "q": "Dejar cada ronda de revisi\u00f3n de calidad cerrada con sus dos entregables y saber qu\u00e9 pas\u00f3 con los hallazgos de la ronda anterior.",
  "r": "Entregables de calidad del requerimiento: Informe_Revision_AL_{Cliente}_{AG}.docx y Matriz_Hallazgos_AL_{Cliente}_{AG}.xlsx, con control de cierre entre versiones. Criterio de la maqueta, por confirmar con la firma: una revisi\u00f3n vale mientras no cambien el documento ni el estado de un hallazgo.",
  "s": "El sistema emite la revisi\u00f3n con el sem\u00e1foro del momento y guarda el informe y la matriz en el expediente con su RI; no emite otra si nada cambi\u00f3; deja sin efecto la revisi\u00f3n cuando se cierra un hallazgo y, en la siguiente, compara con la anterior y dice qu\u00e9 pas\u00f3 con cada hallazgo."
 },
 "CA-04": {
  "p": {
   "2": "La socia no puede aprobar porque no hay informe de revisi\u00f3n: que no haya hallazgos registrados no prueba que alguien revis\u00f3.",
   "5": "La ronda pide la conclusi\u00f3n porque el informe de revisi\u00f3n tiene que decir, en palabras de Calidad, qu\u00e9 encontr\u00f3: el sem\u00e1foro solo no lo explica.",
   "6": "Sale en verde porque no hay hallazgos sin resolver; el informe deja escrito que Calidad revis\u00f3 esta versi\u00f3n del documento, y qui\u00e9n lo hizo.",
   "9": "Ahora la emisi\u00f3n pasa porque se cumple la condici\u00f3n que faltaba: una revisi\u00f3n de calidad vigente, hecha por alguien distinto de quien document\u00f3 y de quien aprueba."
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
   "7": "La ronda pide la conclusi\u00f3n porque el informe de revisi\u00f3n tiene que decir, en palabras de Calidad, qu\u00e9 encontr\u00f3: el sem\u00e1foro solo no lo explica.",
   "8": "La revisi\u00f3n sale en rojo porque el hallazgo A sigue abierto: clasificarlo no lo corrige."
  },
  "q": "Que un hallazgo que abre el sistema quede clasificado por Calidad antes de entrar al informe de revisi\u00f3n.",
  "r": "RN-PT-87 (cotejo entre el informe local y la declaraci\u00f3n), RN-PT-92 y el c\u00f3digo C{capa}-{n} del requerimiento. Criterio de la maqueta, por confirmar con la firma: el hallazgo autom\u00e1tico nace sin capa, porque la capa es un juicio de Calidad.",
  "s": "El sistema abre solo el hallazgo A cuando el cotejo encuentra la diferencia, lo deja sin capa, impide emitir el informe de revisi\u00f3n mientras quede alguno sin clasificar y le da su c\u00f3digo cuando Calidad elige la capa."
 },
 "ES-01": {
  "p": {
   "1": "Est\u00e1 en Emisi\u00f3n aprobada porque la socia ya aprob\u00f3 y falta publicar: el estado se deduce de lo que pas\u00f3 en el encargo, nadie lo escoge de una lista.",
   "2": "La publicaci\u00f3n est\u00e1 en la pesta\u00f1a Emisi\u00f3n y entregables, junto a la compuerta C-EMI que la habilita.",
   "3": "Antes de publicar, la ventana dice a qui\u00e9n le llega el aviso y la lista exacta de archivos: la versi\u00f3n queda inmutable, as\u00ed que se confirma a la vista.",
   "4": "La versi\u00f3n 1 se publica con su huella y no se puede cambiar (RN-PT-89).",
   "5": "El encargo pasa a Entregado porque el trabajo de la firma termin\u00f3. No dice Presentado: presentar es del cliente, y por eso cada obligaci\u00f3n queda Entregada al cliente.",
   "7": "El cliente ve que falta presentarla porque la presentaci\u00f3n ante la DIAN la hace \u00e9l con su firma electr\u00f3nica; despu\u00e9s carga el acuse."
  },
  "q": "Saber en qu\u00e9 estado quedan el encargo y cada obligaci\u00f3n cuando la firma entrega.",
  "r": "Estados del encargo del requerimiento (Borrador, Activo, En recolecci\u00f3n, En validaci\u00f3n, Arranque aprobado, En elaboraci\u00f3n, En revisi\u00f3n de calidad, Emisi\u00f3n aprobada, Entregado, Cerrado y Archivado) y estados de la obligaci\u00f3n (Pendiente, Documentada, Entregada al cliente, Presentada, Corregida). RN-PT-89: lo publicado es inmutable.",
  "s": "Al publicar, el sistema pasa el encargo de Emisi\u00f3n aprobada a Entregado y cada obligaci\u00f3n a Entregada al cliente; en el portal le muestra al cliente que falta presentarla."
 },
 "ES-02": {
  "p": {
   "2": "La ventana resume obligaciones, calidad y retenci\u00f3n porque cerrar es una decisi\u00f3n con consecuencias: desde ah\u00ed el encargo no se modifica.",
   "3": "Queda en solo consulta porque lo presentado ante la DIAN no se toca: un cambio posterior va por correcci\u00f3n o por requerimiento, con su propio rastro.",
   "5": "En un encargo cerrado la matriz queda en solo consulta: no hay bot\u00f3n para agregar operaciones y los campos no admiten cambios.",
   "6": "El reloj salta 30 d\u00edas porque ese es el plazo de archivo que fija el par\u00e1metro.",
   "7": "Lo archiv\u00f3 el proceso diario, no una persona. Se conserva 10 a\u00f1os contados desde el cierre; el plazo es un par\u00e1metro que fija la firma."
  },
  "q": "Cerrar formalmente un encargo terminado y dejarlo conservado sin que nadie tenga que acordarse.",
  "r": "Decisi\u00f3n del usuario: el encargo lo cierra la socia del encargo cuando todas las obligaciones tienen su acuse; se archiva solo, y los plazos (30 d\u00edas para archivar, 10 a\u00f1os de conservaci\u00f3n) son par\u00e1metros. Estados Cerrado y Archivado del requerimiento.",
  "s": "El sistema le muestra a la socia las obligaciones cumplidas, el resultado de calidad y las fechas de archivo y conservaci\u00f3n; al confirmar deja el encargo en solo consulta, rechaza cualquier cambio y, llegada la fecha, el proceso diario lo archiva."
 },
 "ES-03": {
  "p": {
   "2": "El gerente no cierra porque el cierre es de la socia del encargo: es quien responde por el informe que se entreg\u00f3. Por eso ni siquiera ve el bot\u00f3n, y la petici\u00f3n forzada se niega.",
   "5": "Sin los acuses no se cierra porque el acuse es la \u00fanica prueba de que el cliente present\u00f3: cerrar antes dejar\u00eda el encargo terminado con una obligaci\u00f3n en el aire. El bot\u00f3n queda apagado y el bloque dice qu\u00e9 falta.",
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
   "3": "Cada descarga pide su enlace de 15 minutos (RN-PT-97), que no sirve si alguien lo reenv\u00eda, y queda con su nombre porque la firma debe poder decir qui\u00e9n recibi\u00f3 el informe, tambi\u00e9n si fue un lector."
  },
  "q": "Que el lector descargue lo que la firma public\u00f3 y quede constancia.",
  "r": "Rol C-LEC del requerimiento: consulta lo que su empresa entreg\u00f3 y descarga lo publicado; no diligencia, no env\u00eda, no invita ni carga acuses. RN-PT-97: toda descarga o intento queda auditado. RN-PT-89: lo publicado es inmutable.",
  "s": "El sistema pide un enlace personal de 15 minutos, entrega el archivo y escribe en la bit\u00e1cora qui\u00e9n descarg\u00f3, qu\u00e9 archivo y desde d\u00f3nde."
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
   "2": "Solo aparece el F6 porque a ella solo le asignaron esa secci\u00f3n: los dem\u00e1s formularios de la empresa ni siquiera se le listan.",
   "4": "Escribe lo que le faltaba porque el formulario solo se env\u00eda completo; lo dem\u00e1s ya estaba guardado en su borrador.",
   "6": "Declara la veracidad porque lo que entrega va al informe igual que lo del cliente; queda con su nombre y su fecha."
  },
  "q": "Que alguien de fuera de la empresa (aqu\u00ed, de la casa matriz) entregue la parte que solo ella conoce.",
  "r": "Rol C-INV del requerimiento: invitado externo, por encargo y por secci\u00f3n, con vencimiento obligatorio (RN-PT-98). RN-PT-97: todo acceso o intento queda auditado. Criterio confirmado por el usuario: el invitado externo no ve los entregables que publica la firma.",
  "s": "El portal le muestra un solo encargo y, de \u00e9l, solo el formulario que le asignaron; no le ofrece el men\u00fa ni el paso de Entregables y le recibe el F6 con la misma declaraci\u00f3n de veracidad que a cualquier usuario del cliente."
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
   "1": "Ve Par\u00e1metros en consulta porque las cifras del a\u00f1o no son informaci\u00f3n de ning\u00fan cliente; no tiene botones de aprobar ni de reabrir porque no tiene rol en el m\u00f3dulo.",
   "2": "Tiene el bot\u00f3n Roles del equipo porque administra la empresa: decide qui\u00e9n cumple cada rol, sin tener \u00e9l uno.",
   "6": "El 403 le aplica aunque administre la empresa porque asignar roles no da derecho a leer: son permisos distintos."
  },
  "q": "Que quien administra la empresa pueda asignar los roles del equipo sin ver los datos de ning\u00fan cliente.",
  "r": "Quien no tiene uno de los cinco roles de Precios de Transferencia (metodolog\u00eda, gerente, socio, documentador, calidad) no lee el contenido de ning\u00fan encargo. RN-PT-97: todo intento queda auditado. Los roles del equipo los asigna un administrador de la empresa, en Par\u00e1metros.",
  "s": "El sistema le deja una sola pantalla del m\u00f3dulo, Par\u00e1metros del a\u00f1o gravable en consulta, con el bot\u00f3n Roles del equipo; le niega cualquier archivo con un 403 que queda en la bit\u00e1cora del encargo."
 },
 "RL-09": {
  "p": {
   "2": "La apertura forzada se rechaza y queda en la bit\u00e1cora del encargo porque un intento de leer contenido por parte de quien no tiene rol es justo lo que una auditor\u00eda quiere ver.",
   "4": "La Cartera lo devuelve a Par\u00e1metros porque ninguna vista con datos de encargos est\u00e1 a su alcance."
  },
  "q": "Comprobar que el l\u00edmite de quien no tiene rol en Precios de Transferencia no depende de que el men\u00fa esconda las opciones.",
  "r": "Quien no tiene uno de los cinco roles de Precios de Transferencia (metodolog\u00eda, gerente, socio, documentador, calidad) no lee el contenido de ning\u00fan encargo. RN-PT-97: todo intento queda auditado.",
  "s": "El sistema rechaza la apertura de un encargo y lo anota en la bit\u00e1cora de ese encargo; la petici\u00f3n de otra pantalla lo devuelve a Par\u00e1metros."
 },
 "RL-12": {
  "p": {
   "1": "Ve solo Par\u00e1metros, en consulta, y no tiene el bot\u00f3n Roles del equipo porque ni tiene rol en el m\u00f3dulo ni administra la empresa.",
   "4": "El 403 aplica igual que a un extra\u00f1o: ser de la firma no da acceso al expediente.",
   "7": "El intento queda registrado en el encargo, que es donde lo buscar\u00eda quien revise qui\u00e9n quiso ver esos datos."
  },
  "q": "Comprobar que para ayudar a entrar no hace falta ver los datos.",
  "r": "Quien no tiene uno de los cinco roles de Precios de Transferencia (metodolog\u00eda, gerente, socio, documentador, calidad) no lee el contenido de ning\u00fan encargo. RN-PT-97: todo intento queda auditado.",
  "s": "El sistema le niega a soporte el archivo por enlace directo y la apertura del encargo, y deja los dos intentos en la bit\u00e1cora de ese encargo."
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
   "3": "Responde el riesgo que le faltaba porque el F2 solo se env\u00eda con los 40 riesgos respondidos con S\u00ed o No.",
   "5": "El F2 deja de estar vencido porque ya no est\u00e1 en manos del cliente: desde el env\u00edo el tiempo corre para la firma, que debe revisarlo."
  },
  "q": "Que el cliente sepa qu\u00e9 tiene vencido sin que la firma tenga que llamarlo, y que entregar le quite el pendiente de inmediato.",
  "r": "Nota 13, secci\u00f3n 9 (sem\u00e1foro del encargo) y RF-RPT-05 (umbrales configurables). Pendiente del cliente es el formulario que aplica y sigue en sus manos: Pendiente, En diligenciamiento o Devuelto. RN-PT-95: el cliente no ve borradores, hallazgos ni compuertas. Declaraci\u00f3n de veracidad al enviar.",
  "s": "El portal muestra la fecha l\u00edmite y hace cu\u00e1nto venci\u00f3, y marca cada formulario vencido con sus d\u00edas; al enviar uno, pasa a manos de la firma y deja de contar como pendiente del cliente."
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
  "r": "Cambiar la fecha l\u00edmite de insumos es del gerente o del socio: el bot\u00f3n est\u00e1 a la vista de toda la firma, pero a los dem\u00e1s roles el sistema les responde con el motivo y deja el intento en la bit\u00e1cora.",
  "s": "El sistema no abre la ventana, avisa que solo el gerente o el socio cambian la fecha l\u00edmite y deja el intento en la bit\u00e1cora; la fecha no cambia."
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
   "1": "La lista muestra el avance del F3 y la fecha del \u00faltimo cambio del cliente porque saber cu\u00e1nto lleva le sirve a la firma para hacer seguimiento sin leer lo que todav\u00eda es un borrador.",
   "2": "La firma ve las preguntas pero no las respuestas porque un borrador no es una respuesta: el cliente a\u00fan puede cambiarlo y no ha declarado que sea veraz. El aviso dice el avance del borrador para que el gerente sepa cu\u00e1nto falta."
  },
  "q": "Comprobar que la firma no puede leer lo que el cliente escribi\u00f3 en un formulario que todav\u00eda no ha enviado.",
  "r": "Promesa del portal al cliente: \"La firma solo ve lo que usted env\u00eda\". La firma ve las preguntas del formulario, el avance del borrador y el \u00faltimo cambio; lo escrito, solo cuando el cliente lo env\u00eda.",
  "s": "El sistema le muestra a la firma el formulario con sus preguntas y lo que el sistema ya sab\u00eda, el porcentaje de avance del borrador y la fecha del \u00faltimo cambio, y no entrega nada de lo que el cliente escribi\u00f3 mientras no haya un env\u00edo."
 },
 "C13": {
  "p": {
   "2": "El cambio se guarda solo y el formulario pasa a En diligenciamiento porque el cliente ya empez\u00f3 a corregir, pero todav\u00eda no ha reenviado.",
   "5": "La firma ve el valor anterior porque es el que el cliente envi\u00f3 y declar\u00f3 veraz; el nuevo todav\u00eda es un borrador."
  },
  "q": "Ver qu\u00e9 le muestra el sistema a la firma cuando el cliente est\u00e1 corrigiendo un formulario devuelto.",
  "r": "La firma solo ve lo que el cliente envi\u00f3. Un formulario devuelto conserva su \u00faltima versi\u00f3n enviada; los cambios en curso llegan con el reenv\u00edo, que adem\u00e1s marca qu\u00e9 cambi\u00f3.",
  "s": "El sistema guarda la \u00faltima versi\u00f3n enviada, se la muestra a la firma con el aviso de que el cliente la est\u00e1 corrigiendo y con el n\u00famero de esa versi\u00f3n, y solo la reemplaza cuando el cliente reenv\u00eda."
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
   "2": "La opci\u00f3n queda en el borrador con el nombre de Laura porque los par\u00e1metros los propone metodolog\u00eda y los aprueba el socio: quien edita no aprueba.",
   "4": "La pantalla explica c\u00f3mo se combinan porque si los tipos 61 a 63 obligan a declarar, una entidad que no declaraba pasa a declarar y sus dem\u00e1s operaciones se miden con la primera opci\u00f3n.",
   "5": "El AG 2025 no se edita porque ya fue aprobado y con \u00e9l se calcularon obligaciones: para cambiarlo hay que reabrirlo."
  },
  "q": "Dejar escogida, por a\u00f1o, la lectura de dos puntos de la norma que la firma todav\u00eda no confirma.",
  "r": "Las cifras y criterios legales son par\u00e1metros del a\u00f1o con su fuente (RN-PT-01). Dos lecturas quedan como opci\u00f3n: el tope de quien declara solo por operaciones con jurisdicciones no cooperantes (ET 260-7; DUR 1.2.2.1.2) y si los tipos 61 a 63 con esas jurisdicciones obligan a declarar. Por validar con la firma.",
  "s": "El sistema ofrece cada lectura como opci\u00f3n del a\u00f1o con su valor inicial marcado, explica c\u00f3mo se combinan, registra qui\u00e9n la cambi\u00f3 y la deja en borrador hasta que el socio apruebe; un a\u00f1o aprobado no se edita."
 },
 "PA-02": {
  "p": {
   "1": "La ficha avisa y no recalcula porque cambiar las obligaciones de un encargo en curso sin que nadie lo decida podr\u00eda mover su alcance sin que el equipo se entere; por eso dice tambi\u00e9n qu\u00e9 efecto tendr\u00eda.",
   "2": "La l\u00ednea de criterio est\u00e1 en el Resumen porque quien revise la sujeci\u00f3n debe saber con qu\u00e9 opciones se calcul\u00f3, no con cu\u00e1les rige hoy el a\u00f1o.",
   "4": "Se pide motivo porque la decisi\u00f3n cambia con qu\u00e9 opciones se mide el encargo; quien revise despu\u00e9s debe saber por qu\u00e9.",
   "5": "La bit\u00e1cora guarda qu\u00e9 opci\u00f3n cambi\u00f3, de qu\u00e9 valor a cu\u00e1l, y el motivo: es la prueba de la decisi\u00f3n."
  },
  "q": "Aplicar a un encargo ya activado una opci\u00f3n que la firma cambi\u00f3 despu\u00e9s, dejando constancia.",
  "r": "Un encargo activado conserva las seis opciones con las que se activ\u00f3 (tope JNC, tipos 61 a 63, certificaci\u00f3n y relaci\u00f3n del art. 118-1, notificaci\u00f3n y UVT del pa\u00eds por pa\u00eds): un cambio de par\u00e1metros no recalcula encargos en silencio. Las aplica el gerente o el socio, encargo por encargo, con motivo y registro en la bit\u00e1cora.",
  "s": "El sistema avisa en la ficha que las opciones del a\u00f1o cambiaron y qu\u00e9 efecto tendr\u00edan, mantiene las del encargo hasta que alguien con autoridad las aplica, pide motivo, recalcula las obligaciones y lo registra en la bit\u00e1cora."
 },
 "PA-03": {
  "p": {
   "1": "Diego ve el aviso porque todo el equipo debe saber que el encargo va con opciones distintas de las del a\u00f1o; no tiene bot\u00f3n porque la decisi\u00f3n no es suya.",
   "2": "El sistema rechaza la petici\u00f3n directa y la anota porque las opciones definen qu\u00e9 obligaciones tiene el cliente: esa decisi\u00f3n es de quien responde por el encargo."
  },
  "q": "Comprobar que un documentador no puede cambiar las opciones con las que se mide un encargo.",
  "r": "Aplicar las opciones del a\u00f1o a un encargo es decisi\u00f3n del gerente o del socio; los dem\u00e1s roles ven el aviso y no la ejecutan. Todo intento bloqueado queda en la bit\u00e1cora.",
  "s": "El sistema muestra el aviso a todo el equipo con el texto \"Las aplica el gerente o el socio.\", rechaza la petici\u00f3n de quien no lo es, registra el intento y deja el encargo con sus opciones."
 },
 "PA-04": {
  "p": {
   "2": "La relaci\u00f3n deuda a patrimonio es una cifra del a\u00f1o porque el art. 118-1 puede cambiar y la firma debe poder ajustarla sin tocar el sistema.",
   "3": "Cu\u00e1ndo se pide la certificaci\u00f3n es una opci\u00f3n porque la norma no deja claro si basta superar la relaci\u00f3n o si se exige siempre que haya pr\u00e9stamos.",
   "5": "La lista de impacto se ve antes de aprobar porque el socio debe saber qu\u00e9 encargos quedan con opciones por aplicar.",
   "11": "EMPRESA DEMO sigue con 2 a 1 porque un encargo activado conserva sus opciones: el a\u00f1o cambi\u00f3, el encargo no.",
   "13": "Al aplicarlas con motivo, el encargo pasa a 3 a 1 y a certificaci\u00f3n siempre, y queda en la bit\u00e1cora qui\u00e9n lo decidi\u00f3.",
   "15": "Con 3 a 1, una relaci\u00f3n de 2,5 a 1 ya no supera el l\u00edmite: el aviso del bloque 7 desaparece.",
   "16": "La certificaci\u00f3n se exige de todos modos porque la opci\u00f3n del a\u00f1o la pide siempre que haya pr\u00e9stamos con vinculados."
  },
  "q": "Que la relaci\u00f3n del art. 118-1 y la exigencia de su certificaci\u00f3n se fijen por a\u00f1o, y que un encargo ya activado las tome solo cuando el gerente lo decide.",
  "r": "Las opciones del a\u00f1o viven en Par\u00e1metros del a\u00f1o gravable: las propone metodolog\u00eda con el a\u00f1o en Borrador y las aprueba el socio (RN-PT-01). Un a\u00f1o aprobado solo se cambia reabri\u00e9ndolo (RN-PT-111). Un encargo activado conserva las seis opciones con las que se activ\u00f3 (tope JNC, tipos 61 a 63, certificaci\u00f3n y relaci\u00f3n del art. 118-1, notificaci\u00f3n y UVT del pa\u00eds por pa\u00eds): un cambio de par\u00e1metros no recalcula encargos en silencio. Las aplica el gerente o el socio, encargo por encargo, con motivo y registro en la bit\u00e1cora. ET 118-1 y RN-PT-73 [Verificar con asesor].",
  "s": "El sistema guarda las dos opciones en el a\u00f1o, las deja en firme cuando el socio aprueba, avisa en la ficha del encargo activado que hay opciones por aplicar y, una vez aplicadas, mide el F4 con la relaci\u00f3n nueva y exige la certificaci\u00f3n seg\u00fan la opci\u00f3n."
 },
 "PA-05": {
  "p": {
   "2": "Avisar o impedir es una opci\u00f3n porque la firma a\u00fan no decide si una suma distinta de 100 % debe frenar al cliente o solo advertirle.",
   "3": "La diferencia aceptada por redondeo es una cifra del a\u00f1o: con 0 cualquier decimal suelto avisar\u00eda.",
   "12": "Con la opci\u00f3n nueva el 90 % ya no es un aviso: es un error que impide enviar el formulario.",
   "13": "Con 99,5 % la diferencia es de medio punto, dentro del punto aceptado: ni avisa ni impide."
  },
  "q": "Que la firma decida, por a\u00f1o, si las participaciones que no suman 100 % en el F1 y el F3 solo avisan o impiden enviar, y cu\u00e1nto redondeo acepta.",
  "r": "Las opciones del a\u00f1o viven en Par\u00e1metros del a\u00f1o gravable: las propone metodolog\u00eda con el a\u00f1o en Borrador y las aprueba el socio (RN-PT-01). Un a\u00f1o aprobado solo se cambia reabri\u00e9ndolo (RN-PT-111). RN-PT-46: las participaciones de ventas deben sumar 100 %. La opci\u00f3n y la diferencia aceptada rigen al guardarlas, para todos los encargos del a\u00f1o.",
  "s": "El sistema compara la suma con 100 % usando la diferencia aceptada del a\u00f1o; si no cuadra, avisa siempre y adem\u00e1s impide el env\u00edo cuando la opci\u00f3n lo exige."
 },
 "PA-06": {
  "p": {
   "2": "La tasa desde la que se sospecha un error de escala es una cifra del a\u00f1o: con 100 %, un 68 % escrito por 6,8 % pasar\u00eda sin aviso.",
   "3": "La diferencia aceptada entre la matriz y los estados financieros es una cifra del a\u00f1o porque la firma decide cu\u00e1nta diferencia considera normal.",
   "11": "V2 deja de se\u00f1alar la diferencia porque 3,1 % est\u00e1 dentro del 5 % aceptado.",
   "14": "La tasa de 68 % supera el umbral de 50 % y se marca como posible error de escala (RN-PT-51): el cliente debe corregirla antes de enviar."
  },
  "q": "Que los umbrales con que el sistema avisa (tasa sospechosa y diferencia con los estados financieros) los fije la firma por a\u00f1o.",
  "r": "Las opciones del a\u00f1o viven en Par\u00e1metros del a\u00f1o gravable: las propone metodolog\u00eda con el a\u00f1o en Borrador y las aprueba el socio (RN-PT-01). Un a\u00f1o aprobado solo se cambia reabri\u00e9ndolo (RN-PT-111). RN-PT-51 (escala de la tasa) y validaci\u00f3n V2 de la matriz (cuadre con los estados financieros). Los dos umbrales rigen al guardarlos.",
  "s": "El sistema lee los dos umbrales del a\u00f1o del encargo: con ellos decide si la matriz se\u00f1ala V2 y si la tasa del F4 se marca como posible error de escala."
 },
 "PA-07": {
  "p": {
   "2": "La lista de formularios fijos es una opci\u00f3n del a\u00f1o porque la firma decide cu\u00e1les considera indispensables; de entrada son el F1, el F6 y la MAT.",
   "11": "El bot\u00f3n queda deshabilitado con el motivo a la vista: dice qu\u00e9 obligaciones del encargo necesitan ese formulario.",
   "12": "La petici\u00f3n directa se rechaza con el mismo motivo porque la regla no depende de que la pantalla deshabilite el bot\u00f3n."
  },
  "q": "Que la firma decida, por a\u00f1o, qu\u00e9 formularios no se pueden marcar No aplica mientras el encargo tenga una obligaci\u00f3n que los necesite.",
  "r": "Las opciones del a\u00f1o viven en Par\u00e1metros del a\u00f1o gravable: las propone metodolog\u00eda con el a\u00f1o en Borrador y las aprueba el socio (RN-PT-01). Un a\u00f1o aprobado solo se cambia reabri\u00e9ndolo (RN-PT-111). Un formulario fijo no se marca No aplica mientras el encargo tenga una obligaci\u00f3n; el F6, solo si aplica el informe maestro o el pa\u00eds por pa\u00eds.",
  "s": "El sistema deshabilita Marcar No aplica en los formularios fijos del a\u00f1o, muestra el motivo con las obligaciones que lo necesitan y rechaza la petici\u00f3n directa con ese mismo motivo."
 },
 "PA-08": {
  "p": {
   "2": "Menos de 2 se rechaza porque con un solo comparable no hay rango.",
   "11": "Con 10 comparables aceptados y un m\u00ednimo de 12, el chequeo del an\u00e1lisis deja de pasar: el encargo no avanza hasta completar la muestra."
  },
  "q": "Que el m\u00ednimo de comparables aceptados por an\u00e1lisis lo fije la firma por a\u00f1o.",
  "r": "Las opciones del a\u00f1o viven en Par\u00e1metros del a\u00f1o gravable: las propone metodolog\u00eda con el a\u00f1o en Borrador y las aprueba el socio (RN-PT-01). Un a\u00f1o aprobado solo se cambia reabri\u00e9ndolo (RN-PT-111). El an\u00e1lisis econ\u00f3mico necesita comparables aceptados suficientes para calcular el rango (RN-PT-61 a RN-PT-65). El m\u00ednimo rige al guardarlo.",
  "s": "El sistema valida el m\u00ednimo entre 2 y 20 y lo usa en el chequeo del an\u00e1lisis econ\u00f3mico de los encargos del a\u00f1o."
 },
 "PA-09": {
  "p": {
   "2": "Los d\u00edas entre el cierre y el archivo son una opci\u00f3n del a\u00f1o: dejaron de ser un valor fijo del sistema.",
   "3": "Los a\u00f1os de conservaci\u00f3n tambi\u00e9n: la firma los fija seg\u00fan su pol\u00edtica y la norma que le aplique.",
   "11": "La ventana de cierre muestra los dos plazos del a\u00f1o para que el socio sepa qu\u00e9 pasa con el expediente antes de confirmar.",
   "12": "El encargo cerrado queda con su fecha de archivo y de conservaci\u00f3n calculadas con las opciones del a\u00f1o."
  },
  "q": "Que los plazos de archivo y de conservaci\u00f3n del expediente los fije la firma por a\u00f1o.",
  "r": "Las opciones del a\u00f1o viven en Par\u00e1metros del a\u00f1o gravable: las propone metodolog\u00eda con el a\u00f1o en Borrador y las aprueba el socio (RN-PT-01). Un a\u00f1o aprobado solo se cambia reabri\u00e9ndolo (RN-PT-111). Al cerrar, el encargo queda en solo consulta, se archiva solo y se conserva el tiempo que fije la firma.",
  "s": "El sistema calcula la fecha de archivo y la de conservaci\u00f3n con los d\u00edas y los a\u00f1os del a\u00f1o del encargo, y los muestra en la ventana de cierre y en el encargo cerrado."
 },
 "PA-10": {
  "p": {
   "2": "La reducci\u00f3n por subsanar a tiempo es una opci\u00f3n porque su lectura (ET 260-11 lit. B num. 6) est\u00e1 por validar con el asesor.",
   "3": "El umbral bajo el que rige el tope menor tambi\u00e9n: decide qu\u00e9 tope se le aplica a la omisi\u00f3n.",
   "12": "La calculadora vive en el Resumen, plegada: es una estimaci\u00f3n de apoyo, no un paso del encargo, y por eso no ocupa una pesta\u00f1a.",
   "14": "Con operaciones por 60.443 UVT y un umbral de 50.000, ahora rige el tope mayor; el c\u00e1lculo lo dice paso a paso.",
   "15": "Con la reducci\u00f3n del 30 % se paga el 70 % de la sanci\u00f3n plena."
  },
  "q": "Que la reducci\u00f3n por corregir a tiempo y el umbral del tope menor por omisi\u00f3n se fijen por a\u00f1o.",
  "r": "Las opciones del a\u00f1o viven en Par\u00e1metros del a\u00f1o gravable: las propone metodolog\u00eda con el a\u00f1o en Borrador y las aprueba el socio (RN-PT-01). Un a\u00f1o aprobado solo se cambia reabri\u00e9ndolo (RN-PT-111). ET 260-11 lit. B num. 3, 4 y 6 [Verificar con asesor]. La calculadora es de exposici\u00f3n, no una liquidaci\u00f3n.",
  "s": "El sistema toma la reducci\u00f3n y el umbral del a\u00f1o del encargo, elige el tope seg\u00fan las operaciones del a\u00f1o y aplica la reducci\u00f3n al elegirla."
 },
 "PA-11": {
  "p": {
   "2": "Los a\u00f1os para corregir son una opci\u00f3n del a\u00f1o porque el t\u00e9rmino del art. 588 puede cambiar.",
   "3": "Los meses para responder un requerimiento tambi\u00e9n (ET 707).",
   "11": "La ventana pregunta en qu\u00e9 momento se corrige porque de eso depende la sanci\u00f3n.",
   "13": "La correcci\u00f3n nace con su plazo: el vencimiento m\u00e1s los a\u00f1os para corregir que fija el a\u00f1o en Par\u00e1metros. Vencido ese plazo el sistema ya no la abre.",
   "14": "La ventana del requerimiento dice hasta cu\u00e1ndo se responde: la notificaci\u00f3n m\u00e1s los meses del a\u00f1o.",
   "15": "El encargo de respuesta nace con la fecha l\u00edmite calculada con los meses del a\u00f1o."
  },
  "q": "Que los plazos de despu\u00e9s de presentar (corregir y responder un requerimiento) se fijen por a\u00f1o.",
  "r": "Las opciones del a\u00f1o viven en Par\u00e1metros del a\u00f1o gravable: las propone metodolog\u00eda con el a\u00f1o en Borrador y las aprueba el socio (RN-PT-01). Un a\u00f1o aprobado solo se cambia reabri\u00e9ndolo (RN-PT-111). ET 588 y ET 707 [Verificar con asesor].",
  "s": "El sistema calcula el plazo para corregir con los a\u00f1os del a\u00f1o del encargo y la fecha l\u00edmite del requerimiento sumando los meses del a\u00f1o a la fecha de notificaci\u00f3n."
 },
 "PA-12": {
  "p": {
   "2": "Menos de 3 d\u00edas se rechaza porque RN-PT-23 pide verificar al menos 3 d\u00edas h\u00e1biles antes del vencimiento.",
   "12": "El hito del calendario se mueve a 5 d\u00edas h\u00e1biles antes porque se calcula con la cifra del a\u00f1o."
  },
  "q": "Que la firma pueda pedir la verificaci\u00f3n de RUT e IFE con m\u00e1s anticipaci\u00f3n que el m\u00ednimo de la norma.",
  "r": "Las opciones del a\u00f1o viven en Par\u00e1metros del a\u00f1o gravable: las propone metodolog\u00eda con el a\u00f1o en Borrador y las aprueba el socio (RN-PT-01). Un a\u00f1o aprobado solo se cambia reabri\u00e9ndolo (RN-PT-111). RN-PT-23: el RUT y la firma electr\u00f3nica del cliente se verifican antes del vencimiento, al menos 3 d\u00edas h\u00e1biles [Verificar con asesor].",
  "s": "El sistema valida que la cifra no baje de 3 y calcula con ella el hito RUT/IFE del calendario y la tarea del cliente."
 },
 "PA-13": {
  "p": {
   "2": "Si notifica quien no llega al umbral es una opci\u00f3n porque la lectura del art. 260-5 est\u00e1 por validar.",
   "4": "La lista de impacto marca \"Opci\u00f3n por aplicar\" en los encargos activados: conservan su opci\u00f3n y no se recalculan solos.",
   "10": "La ficha dice el efecto, no solo el cambio: con la opci\u00f3n del a\u00f1o, la ley ya no le exigir\u00eda el pa\u00eds por pa\u00eds.",
   "12": "Al aplicarla con motivo, el pa\u00eds por pa\u00eds deja de aplicarle y queda en la bit\u00e1cora."
  },
  "q": "Que la firma decida, por a\u00f1o, si el integrante de un grupo que no llega al umbral del pa\u00eds por pa\u00eds notifica, y ver su efecto en un encargo ya activado.",
  "r": "Las opciones del a\u00f1o viven en Par\u00e1metros del a\u00f1o gravable: las propone metodolog\u00eda con el a\u00f1o en Borrador y las aprueba el socio (RN-PT-01). Un a\u00f1o aprobado solo se cambia reabri\u00e9ndolo (RN-PT-111). Un encargo activado conserva las seis opciones con las que se activ\u00f3 (tope JNC, tipos 61 a 63, certificaci\u00f3n y relaci\u00f3n del art. 118-1, notificaci\u00f3n y UVT del pa\u00eds por pa\u00eds): un cambio de par\u00e1metros no recalcula encargos en silencio. Las aplica el gerente o el socio, encargo por encargo, con motivo y registro en la bit\u00e1cora. ET 260-5 num. 2 [Verificar con asesor].",
  "s": "El sistema guarda la opci\u00f3n en el a\u00f1o, muestra en el impacto qu\u00e9 encargos la tienen por aplicar, avisa en cada ficha el efecto que tendr\u00eda y recalcula la obligaci\u00f3n cuando el gerente la aplica."
 },
 "PA-22": {
  "p": {
   "12": "Mover se pulsa en la fila del archivo: el sistema valida el destino al confirmar, con la opci\u00f3n del a\u00f1o que rija.",
   "13": "El traslado a otra entidad del grupo se bloquea con el mensaje de los par\u00e1metros y el intento queda en la bit\u00e1cora: es un archivo que habr\u00eda cambiado de cliente.",
   "2": "Entre qu\u00e9 encargos se mueve un archivo es una opci\u00f3n porque la firma decide si el grupo cuenta como un solo cliente para este fin."
  },
  "q": "Que la firma decida, por a\u00f1o, si un archivo se puede mover a un encargo de otra entidad del mismo grupo o solo entre encargos del mismo cliente.",
  "r": "Las opciones del a\u00f1o viven en Par\u00e1metros del a\u00f1o gravable: las propone metodolog\u00eda con el a\u00f1o en Borrador y las aprueba el socio (RN-PT-01). La de mover archivos rige al guardarla; entre a\u00f1os con opci\u00f3n distinta manda la m\u00e1s estricta. RN-PT-97: todo intento bloqueado queda auditado.",
  "s": "El sistema lee la opci\u00f3n del a\u00f1o de los dos encargos, bloquea el traslado a otro cliente cuando rige la estricta y deja el intento en la bit\u00e1cora del encargo de origen."
 },
 "PA-23": {
  "p": {
   "2": "Exigir o no la autorizaci\u00f3n es una opci\u00f3n porque la firma decide cu\u00e1nto control quiere sobre las consultas a fuentes externas.",
   "11": "La consulta corre sin la compuerta C-EXT y la bit\u00e1cora lo deja dicho: no fue un salto del control, fue la opci\u00f3n del a\u00f1o."
  },
  "q": "Que la firma decida, por a\u00f1o, si cargar una b\u00fasqueda externa exige la autorizaci\u00f3n C-EXT.",
  "r": "Las opciones del a\u00f1o viven en Par\u00e1metros del a\u00f1o gravable: las propone metodolog\u00eda con el a\u00f1o en Borrador y las aprueba el socio (RN-PT-01). Compuerta C-EXT: las consultas a fuentes externas las autorizan el socio o el gerente; la opci\u00f3n inicial la exige.",
  "s": "El sistema lee la opci\u00f3n del a\u00f1o del encargo: si la exige, bloquea la consulta sin C-EXT aprobada; si no, la deja correr y anota en la bit\u00e1cora que los par\u00e1metros del a\u00f1o no la exigen."
 },
 "PA-14": {
  "p": {
   "2": "La ventana lista a cada persona de la empresa con su rol: es el \u00fanico lugar donde se asignan.",
   "3": "Cada persona tiene un solo rol: al elegir otro, reemplaza al anterior.",
   "5": "Con el rol Documentador, Sara deja de estar limitada a Par\u00e1metros y entra al m\u00f3dulo."
  },
  "q": "Dar a una persona de la empresa su rol en Precios de Transferencia.",
  "r": "Los cinco roles de Precios de Transferencia (metodolog\u00eda, gerente, socio, documentador, calidad) los asigna un administrador de la empresa en Par\u00e1metros, ventana Roles del equipo. Una persona tiene un solo rol.",
  "s": "El sistema muestra el bot\u00f3n Roles del equipo solo a quien administra la empresa, guarda el rol al elegirlo y desde ese momento la persona ve el m\u00f3dulo seg\u00fan su rol."
 },
 "PA-15": {
  "p": {
   "1": "No tiene el bot\u00f3n porque no administra la empresa.",
   "2": "La petici\u00f3n directa se rechaza porque el permiso se revisa en el sistema, no en la pantalla: nadie se asigna un rol a s\u00ed mismo."
  },
  "q": "Comprobar que solo un administrador de la empresa asigna los roles.",
  "r": "Los cinco roles de Precios de Transferencia (metodolog\u00eda, gerente, socio, documentador, calidad) los asigna un administrador de la empresa en Par\u00e1metros, ventana Roles del equipo. Una persona tiene un solo rol.",
  "s": "El sistema no le muestra la ventana a quien no administra la empresa y rechaza la petici\u00f3n directa; el rol queda como estaba."
 },
 "PA-16": {
  "p": {
   "1": "A la vista quedan los dos \u00faltimos a\u00f1os; con m\u00e1s de dos, los chips dejan mostrar u ocultar cada uno.",
   "2": "El a\u00f1o nuevo nace en Borrador con las cifras del \u00faltimo porque casi todas se repiten; as\u00ed metodolog\u00eda solo revisa lo que cambi\u00f3.",
   "3": "No copia las fechas de consulta porque cada bloque debe verificarse de nuevo contra su fuente antes de aprobar (RN-PT-02)."
  },
  "q": "Preparar un a\u00f1o gravable nuevo a partir del anterior y manejar qu\u00e9 a\u00f1os se ven en pantalla.",
  "r": "RN-PT-01 y RN-PT-02: cada a\u00f1o tiene sus par\u00e1metros, con fuente y fecha de consulta por bloque, y nace en Borrador. Solo metodolog\u00eda crea el a\u00f1o.",
  "s": "El sistema copia las cifras del \u00faltimo a\u00f1o, borra las fechas de consulta, carga los festivos del a\u00f1o en que vencen las obligaciones y deja el a\u00f1o en Borrador; los chips muestran u ocultan cada a\u00f1o."
 },
 "PA-17": {
  "p": {
   "1": "El gerente ve todo en consulta: las opciones aparecen, pero no las puede cambiar.",
   "2": "La petici\u00f3n directa se rechaza con el mensaje del rol porque el permiso se revisa en el sistema, no en la pantalla.",
   "5": "En un a\u00f1o aprobado las cifras no son campos: para cambiarlas hay que reabrirlo.",
   "6": "Ni metodolog\u00eda cambia un a\u00f1o aprobado: con \u00e9l ya se calcularon obligaciones."
  },
  "q": "Comprobar que los par\u00e1metros los edita solo metodolog\u00eda y solo con el a\u00f1o en Borrador.",
  "r": "RN-PT-01: los par\u00e1metros los propone metodolog\u00eda y los aprueba el socio. Un a\u00f1o aprobado solo se cambia reabri\u00e9ndolo (RN-PT-111).",
  "s": "El sistema muestra los par\u00e1metros en consulta a quien no es metodolog\u00eda, rechaza su petici\u00f3n directa con \"Esta acci\u00f3n es de metodolog\u00eda\", y a metodolog\u00eda le rechaza cualquier cambio sobre un a\u00f1o aprobado."
 },
 "PA-18": {
  "p": {
   "2": "La fuente no puede quedar vac\u00eda porque una cifra sin norma que la respalde no se puede defender.",
   "4": "Una fecha de consulta futura se rechaza: la consulta ya tuvo que hacerse.",
   "6": "Los recordatorios son d\u00edas antes del vencimiento, entre 1 y 365: otra cosa no se puede programar."
  },
  "q": "Mantener al d\u00eda la fuente y la fecha de consulta de cada bloque de par\u00e1metros, y los d\u00edas de aviso.",
  "r": "RN-PT-02: cada bloque de par\u00e1metros lleva su fuente normativa y la fecha en que se consult\u00f3; sin fecha no se aprueba el a\u00f1o. RN-PT-24: recordatorios antes de cada vencimiento.",
  "s": "El sistema valida la fuente, la fecha y los recordatorios, y deja cada cambio v\u00e1lido en la lista de cambios del borrador."
 },
 "PA-19": {
  "p": {
   "2": "Se muestran los cinco m\u00e1s recientes para que la pantalla no crezca con cada cambio.",
   "3": "El historial completo est\u00e1 a un clic porque el socio aprueba con todos los cambios a la vista."
  },
  "q": "Consultar el historial de cambios de un a\u00f1o sin que llene la pantalla.",
  "r": "Cada cambio de los par\u00e1metros queda registrado con qui\u00e9n y cu\u00e1ndo (RN-PT-02, RN-PT-111).",
  "s": "El sistema lista los cinco cambios m\u00e1s recientes y ofrece \"Ver los N cambios\" y \"Ver menos\" para desplegar o recoger el resto."
 },
 "PA-20": {
  "p": {
   "1": "A quien no es metodolog\u00eda la pantalla le dice qui\u00e9n carga los valores: no le ofrece el bot\u00f3n.",
   "4": "Los a\u00f1os nacen en Borrador porque los valores base traen fuentes por verificar: nada rige hasta que el socio apruebe."
  },
  "q": "Arrancar el m\u00f3dulo en una empresa que todav\u00eda no tiene par\u00e1metros.",
  "r": "RN-PT-01: sin par\u00e1metros aprobados no se calculan obligaciones. Los valores base son un punto de partida con fuentes marcadas [Verificar].",
  "s": "El sistema ofrece a metodolog\u00eda cargar los a\u00f1os 2024 a 2026 en Borrador, deja registrado qui\u00e9n los carg\u00f3 y espera la aprobaci\u00f3n del socio."
 },
 "PA-21": {
  "p": {
   "3": "Sin motivo no se pide porque reabrir un a\u00f1o aprobado mueve encargos: tiene que poder explicarse.",
   "5": "El bot\u00f3n de aprobar la reapertura est\u00e1 deshabilitado para quien no es socio, con el texto \"Lo aprueba el socio\".",
   "6": "La petici\u00f3n directa se rechaza porque quien pide la reapertura no la aprueba: la decide el socio."
  },
  "q": "Comprobar que reabrir un a\u00f1o aprobado exige motivo y la aprobaci\u00f3n del socio.",
  "r": "RN-PT-111: un a\u00f1o aprobado se reabre con motivo; la reapertura la pide metodolog\u00eda y la aprueba el socio, y el a\u00f1o sigue Aprobado hasta entonces.",
  "s": "El sistema exige el motivo, deja la reapertura pedida a la espera del socio, muestra el bot\u00f3n de aprobarla deshabilitado a los dem\u00e1s y rechaza la petici\u00f3n directa."
 },
 "FI-01": {
  "p": {
   "1": "Las once pesta\u00f1as est\u00e1n siempre, tenga o no obligaciones el encargo: as\u00ed cada cosa se busca en el mismo sitio y nadie se pregunta por qu\u00e9 en un encargo falta una pesta\u00f1a.",
   "2": "Los hallazgos y las rondas de revisi\u00f3n tienen pesta\u00f1a propia porque Calidad trabaja all\u00ed sin pasar por el Resumen.",
   "3": "La emisi\u00f3n re\u00fane en una sola pesta\u00f1a lo que antes estaba repartido en la cabecera: la compuerta C-EMI, lo publicado, la presentaci\u00f3n con sus acuses y el cierre, en el orden en que ocurren.",
   "4": "Este encargo no debe informe maestro ni pa\u00eds por pa\u00eds: la pesta\u00f1a lo dice con su motivo en vez de desaparecer."
  },
  "q": "Que la ficha del encargo tenga siempre la misma forma, sin pesta\u00f1as que aparecen y desaparecen.",
  "r": "Ficha del encargo del sistema: once pesta\u00f1as fijas y en orden; Calidad y Emisi\u00f3n y entregables con pesta\u00f1a propia.",
  "s": "El sistema muestra las once pesta\u00f1as en todos los encargos y, cuando una no tiene qu\u00e9 mostrar, explica por qu\u00e9 en lugar de ocultarla."
 },
 "FI-02": {
  "p": {
   "1": "Se parte de la compuerta Aprobada y sin aviso para que se vea que el aviso nace de la reapertura.",
   "2": "Antes de reabrir se muestra el impacto porque del F2 dependen c\u00e1lculos ya hechos (P4).",
   "3": "El aviso queda en la ficha, junto al estado, porque el arranque se aprob\u00f3 con un insumo que ya no es el mismo: la aprobaci\u00f3n anterior no cubre el F2 nuevo.",
   "4": "La grilla lo marca para que el gerente y la socia lo encuentren sin abrir encargo por encargo.",
   "6": "A la socia le vuelve el bot\u00f3n, deshabilitado y con el motivo al lado: no puede re-aprobar hasta que el cliente reenv\u00ede el F2 y la firma lo acepte."
  },
  "q": "Que nadie pase por alto que un encargo con el arranque aprobado volvi\u00f3 a necesitar esa aprobaci\u00f3n.",
  "r": "RN-PT-104 (reabrir un formulario aceptado) y RN-PT-40 (C-ARR revisa el contenido de los formularios): tocar un insumo esencial deja C-ARR en \u00abRequiere re-aprobaci\u00f3n\u00bb.",
  "s": "El sistema marca el encargo en la ficha (\u00abC-ARR requiere re-aprobaci\u00f3n\u00bb), en el bloque de la compuerta y en la grilla (\u00abRequiere re-aprobaci\u00f3n\u00bb), y le devuelve a la socia el bot\u00f3n de aprobar con lo que falta."
 },
 "FI-03": {
  "p": {
   "1": "El gerente no ve el bot\u00f3n porque aprobar el arranque no es una acci\u00f3n suya: no se le muestra algo que nunca podr\u00e1 pulsar.",
   "2": "El bloque de la compuerta le muestra el estado y lo que falta, sin bot\u00f3n.",
   "4": "Ricardo es socio y por eso ve el bot\u00f3n, pero C-ARR la decide el socio de este encargo: la suplencia cubre la emisi\u00f3n, no el arranque.",
   "5": "La regla no vive solo en el bot\u00f3n: una petici\u00f3n que llegue sin pasar por \u00e9l tambi\u00e9n se rechaza.",
   "8": "A Sof\u00eda el bot\u00f3n le dice qu\u00e9 falta en lugar de dejarla pulsar y fallar.",
   "9": "El mismo bot\u00f3n y el mismo motivo est\u00e1n en Formularios, que es donde se revisan los insumos."
  },
  "q": "Que el arranque del estudio lo apruebe quien responde por el encargo, y que cada quien vea por qu\u00e9 no puede.",
  "r": "C-ARR la decide el socio del encargo (RN-PT-40); la suplencia vigente cubre la aprobaci\u00f3n de la emisi\u00f3n, no la del arranque.",
  "s": "El sistema muestra \u00abAprobar C-ARR\u00bb solo a los socios, lo deshabilita con el motivo al lado (\u00abLa decide el socio de este encargo\u00bb o lo que falta aceptar) y rechaza la petici\u00f3n directa de quien no es el socio del encargo."
 },
 "FI-04": {
  "p": {
   "1": "El equipo trae un selector por rol para el gerente y el socio: asignar es decidir a qui\u00e9n se le avisa y qui\u00e9n responde.",
   "2": "El cambio queda en la bit\u00e1cora con el rol y el nombre.",
   "4": "Desde el cambio, Ricardo es el socio del encargo: a \u00e9l le toca C-ARR y el bot\u00f3n le dice qu\u00e9 falta.",
   "6": "Sof\u00eda deja de decidirla aunque siga siendo socia de la firma.",
   "8": "El documentador ve qui\u00e9n est\u00e1 en el equipo, pero no lo cambia."
  },
  "q": "Que el encargo tenga un responsable por rol y que las decisiones del socio sigan al socio asignado.",
  "r": "Equipo del encargo: lo asignan el gerente o el socio; C-ARR y el cierre los decide el socio asignado al encargo.",
  "s": "El sistema ofrece un selector por rol, registra el cambio en la bit\u00e1cora y aplica de inmediato la nueva asignaci\u00f3n a qui\u00e9n puede aprobar C-ARR."
 },
 "FI-05": {
  "p": {
   "1": "Las dos cifras est\u00e1n en el Resumen, junto a la sujeci\u00f3n que dependen de ellas, con su equivalente en UVT.",
   "2": "Un texto que no es un valor en pesos no cambia nada: la cifra anterior se conserva.",
   "3": "Con ingresos de 70.283 UVT se supera el tope de 61.000 UVT y, como hay operaciones con vinculados, la declaraci\u00f3n informativa pasa a exigirse (RN-PT-10).",
   "5": "El documentador ve las cifras pero no las cambia: de ellas depende qu\u00e9 obligaciones tiene el cliente."
  },
  "q": "Corregir el patrimonio o los ingresos brutos del cliente sin rehacer el encargo, viendo de inmediato el efecto en sus obligaciones.",
  "r": "ET 260-9 y RN-PT-10, RN-PT-16: los topes de patrimonio e ingresos, en UVT del a\u00f1o gravable, deciden si hay declaraci\u00f3n informativa. Las cifras las cambian el gerente o el socio.",
  "s": "El sistema valida que sea un valor en pesos, guarda el cambio en la bit\u00e1cora con el valor anterior y el nuevo, y recalcula la sujeci\u00f3n con los par\u00e1metros del a\u00f1o."
 },
 "FI-06": {
  "p": {
   "1": "La tabla trae la columna Persona porque el formato 1125 pide distinguir personas jur\u00eddicas y naturales.",
   "2": "El vinculado nuevo nace \u00abSin operaciones\u00bb: no cuenta en los cruces de la matriz ni sale en el informe local mientras no tenga ninguna.",
   "3": "Con el mismo nombre no se ofrece unir: dos sociedades distintas pueden llamarse igual (RN-PT-47).",
   "4": "El mismo Tax ID s\u00ed identifica a la misma sociedad: el sistema lo avisa y ofrece unir.",
   "5": "Al unir queda un solo vinculado y su operaci\u00f3n pasa al que se conserva; el registro que sobra no se borra, se guarda.",
   "6": "La bit\u00e1cora dice qui\u00e9n qued\u00f3, cu\u00e1ntas operaciones se reasignaron y que el registro original se conserva."
  },
  "q": "Que un vinculado registrado dos veces no parta en dos sus operaciones ni distorsione los cruces de la matriz.",
  "r": "RN-PT-47: los vinculados se identifican por su Tax ID, nunca por el nombre.",
  "s": "El sistema detecta dos vinculados con el mismo Tax ID, ofrece \u00abUnir\u00bb, reasigna las operaciones al que queda, conserva el registro original y lo deja en la bit\u00e1cora."
 },
 "FI-07": {
  "p": {
   "2": "Al elegir \u00abNatural\u00bb aparecen los cuatro campos porque el formato 1125 reporta a las personas naturales por apellidos y nombres, no por raz\u00f3n social.",
   "3": "Cada dato queda en el vinculado y en la bit\u00e1cora.",
   "5": "Al volver a \u00abJur\u00eddica\u00bb los apellidos y nombres se borran: una sociedad no los lleva y no deben salir en el formato."
  },
  "q": "Registrar correctamente a un vinculado que es persona natural.",
  "r": "Formato 1125 de la DIAN: las personas naturales se reportan con primer y segundo apellido, primer nombre y otros nombres.",
  "s": "El sistema muestra los apellidos y nombres solo cuando el vinculado es persona natural, los guarda con su registro en la bit\u00e1cora y los elimina si vuelve a ser persona jur\u00eddica."
 },
 "FI-08": {
  "p": {
   "2": "La calculadora vive en el Resumen, plegada: es una estimaci\u00f3n de apoyo, no una liquidaci\u00f3n oficial, y trae las trece conductas del art. 260-11.",
   "3": "No presentar la documentaci\u00f3n no admite reducci\u00f3n: por eso no aparece la pregunta de subsanar.",
   "4": "Cuando hay operaciones con jurisdicciones no cooperantes la conducta es otra, con tarifa y tope propios.",
   "5": "Omitir operaciones s\u00ed se puede subsanar: aparece la pregunta y la reducci\u00f3n es la del a\u00f1o.",
   "6": "Corregir por iniciativa propia cuesta menos que hacerlo despu\u00e9s de un requerimiento.",
   "7": "Despu\u00e9s del requerimiento o del pliego de cargos la tarifa y el tope suben.",
   "8": "No presentar la declaraci\u00f3n informativa tras el emplazamiento tiene su propia tarifa y su propio tope."
  },
  "q": "Estimar la exposici\u00f3n del cliente por cualquiera de las conductas sancionables, no solo por presentar tarde.",
  "r": "ET 260-11, literales A y B: cada conducta tiene su tarifa y su tope en UVT; tarifas, topes, sanci\u00f3n m\u00ednima y reducci\u00f3n salen de los Par\u00e1metros del a\u00f1o [Verificar con asesor].",
  "s": "El sistema calcula cada conducta con la tarifa y el tope del a\u00f1o del encargo, aplica la sanci\u00f3n m\u00ednima, ofrece la reducci\u00f3n solo donde la norma la admite y muestra el paso a paso."
 },
 "FI-09": {
  "p": {
   "1": "Al gerente la secci\u00f3n le lista las obligaciones exigidas y pendientes, con el bot\u00f3n para pedir que no apliquen.",
   "3": "El soporte es obligatorio: sacar una obligaci\u00f3n que el c\u00e1lculo exige necesita un documento que lo respalde.",
   "4": "El pedido queda \u00abPor decidir\u00bb: mientras la socia no decida, la obligaci\u00f3n se sigue trabajando.",
   "6": "La socia ve el motivo, el soporte y qui\u00e9n lo pidi\u00f3, con las dos salidas: aprobar o no aceptar.",
   "8": "No aceptar exige motivo porque el gerente tiene que saber por qu\u00e9 sigue la obligaci\u00f3n.",
   "9": "El pedido desaparece y nada cambi\u00f3: la obligaci\u00f3n sigue exigida y su programaci\u00f3n activa.",
   "11": "El gerente puede volver a pedirlo con un soporte mejor."
  },
  "q": "Que una obligaci\u00f3n exigida solo deje de trabajarse con un soporte que la socia acepte, y que rechazarlo no deje rastro a medias.",
  "r": "RN-PT-108: el gerente pide que una obligaci\u00f3n exigida no aplique, con motivo y soporte; el socio aprueba o no acepta, con motivo.",
  "s": "El sistema guarda el pedido con su soporte en el expediente, exige motivo para no aceptarlo, lo retira sin tocar la obligaci\u00f3n ni su programaci\u00f3n y lo deja en la bit\u00e1cora."
 },
 "FI-10": {
  "p": {
   "3": "Al registrar el requerimiento nace el encargo de respuesta y el expediente original queda congelado.",
   "5": "El encargo de respuesta no lleva Suspender ni Cancelar encargo en la cabecera, y el gerente no ve \u00abCancelar este encargo\u00bb: esa decisi\u00f3n es del socio.",
   "8": "Cancelar un derivado pide motivo porque deja sin efecto un requerimiento o una correcci\u00f3n registrados.",
   "9": "Sin motivo no se cancela.",
   "10": "La cancelaci\u00f3n es definitiva: no ofrece deshacer. Si hiciera falta, se registra de nuevo.",
   "11": "El encargo original deja de estar congelado y conserva el derivado en su lista, como Cancelado."
  },
  "q": "Deshacer un requerimiento o una correcci\u00f3n registrados por error sin dejar congelado el encargo original.",
  "r": "Los encargos derivados (correcci\u00f3n o respuesta a un requerimiento) los cancela el socio, con motivo y de forma definitiva; no pasan por Suspender, Cancelar encargo ni Deshacer cancelaci\u00f3n.",
  "s": "El sistema cancela el derivado, cierra su tarea, libera el encargo original y deja el derivado visible como Cancelado, con el motivo en la bit\u00e1cora."
 },
 "FI-11": {
  "p": {
   "1": "Mientras el cliente entrega, la fecha l\u00edmite cuenta los d\u00edas que faltan.",
   "2": "En validaci\u00f3n ya no corre el plazo del cliente: la firma est\u00e1 revisando lo recibido.",
   "3": "Con el arranque aprobado los insumos est\u00e1n recibidos y la fecha deja de ser una alerta.",
   "5": "El reloj se cierra para volver a la ficha.",
   "6": "El d\u00eda del vencimiento lo dice sin ambig\u00fcedad: \u00abVence hoy\u00bb."
  },
  "q": "Que la fecha l\u00edmite de insumos diga en qu\u00e9 va el encargo, no solo una fecha.",
  "r": "Fecha l\u00edmite de insumos del encargo: su aviso depende del estado (en recolecci\u00f3n, en validaci\u00f3n, arranque aprobado) y de los d\u00edas que faltan.",
  "s": "El sistema muestra \u00abFaltan N d\u00eda(s)\u00bb, \u00abVence hoy\u00bb, \u00abVencida\u00bb, \u00abEn revisi\u00f3n\u00bb o \u00abRecibidos\u00bb seg\u00fan el estado del encargo y la fecha de hoy."
 },
 "FT-01": {
  "p": {
   "1": "El tablero Precios de Transferencia tiene una tarjeta por flujo disparado.",
   "2": "Hacia adelante no se mueve y el mensaje nombra la compuerta que se quiso saltar: falta la aprobaci\u00f3n de la emisi\u00f3n.",
   "3": "Hacia atr\u00e1s tampoco: devolver es una salida del flujo, no un movimiento libre.",
   "4": "La tarea muestra el paso en que va y lo que se puede hacer con \u00e9l.",
   "5": "Cambiar el avance a mano es lo mismo que arrastrar: el sistema lo rechaza y lo anota.",
   "6": "Completar el paso s\u00ed la mueve: el flujo cierra \u00abValidar la matriz y calcular la sujeci\u00f3n\u00bb y abre el paso siguiente.",
   "7": "En el tablero la tarjeta qued\u00f3 en la columna de su nuevo paso, sin que nadie la arrastrara."
  },
  "q": "Que nadie adelante ni atrase a mano una tarjeta que sigue su flujo: la etapa debe decir lo que de verdad est\u00e1 hecho.",
  "r": "Decisi\u00f3n del producto: mientras el flujo corre, la tarjeta no se arrastra. La mueve el flujo cuando el paso se cumple; el tablero responde \u00abLa tarjeta la mueve el flujo: complete el paso o devu\u00e9lvalo desde la tarea\u00bb, o la compuerta que falta si se intenta saltarla.",
  "s": "El tablero rechaza el movimiento en cualquier sentido, explica por qu\u00e9 y lo deja en la bit\u00e1cora del encargo. La tarjeta cambia de columna solo cuando el paso se completa."
 },
 "FT-02": {
  "p": {
   "1": "Faltan por aceptar dos formularios: las tarjetas est\u00e1n en Insumos del cliente.",
   "10": "La aprobaci\u00f3n queda con su autora y su fecha.",
   "11": "Se cierra la ficha.",
   "12": "Las dos tarjetas pasaron solas a An\u00e1lisis.",
   "13": "El registro de la tarea dice qu\u00e9 la movi\u00f3: los insumos completos primero y la aprobaci\u00f3n de C-ARR despu\u00e9s.",
   "2": "Se abre el F1 para revisarlo.",
   "3": "Al aceptarlo todav\u00eda falta la MAT: la tarea no se mueve.",
   "4": "Se abre la MAT.",
   "5": "Con el \u00faltimo formulario aceptado los insumos quedan completos y el encargo llega a la compuerta.",
   "6": "Se cierra la ficha sin haber tocado el tablero.",
   "7": "Las tarjetas de la declaraci\u00f3n y del informe local ya est\u00e1n en Validaci\u00f3n (C-ARR): las movi\u00f3 el flujo.",
   "8": "La compuerta la decide la socia.",
   "9": "C-ARR se aprueba en la ficha del encargo, no en la tarea."
  },
  "q": "Que el equipo trabaje en la ficha del encargo y el tablero se actualice solo.",
  "r": "El flujo avanza cuando el paso se cumple en la ficha: los insumos se cierran cuando los formularios est\u00e1n completos y aceptados; la compuerta C-ARR, cuando el socio la aprueba (RN-PT-40). Nadie mueve la tarjeta.",
  "s": "Cada vez que algo cambia en el encargo, el sistema revisa sus tareas y cierra los pasos que ya se cumplieron; deja en el registro de la tarea qu\u00e9 la movi\u00f3."
 },
 "FT-03": {
  "p": {
   "1": "El tablero muestra las tarjetas de los flujos en marcha.",
   "2": "La tarea del informe local est\u00e1 en su primer paso: solicitar los insumos al cliente.",
   "3": "No se completa: el cliente no ha enviado sus formularios, y el mensaje dice cu\u00e1les.",
   "4": "Se cierra la tarea: sigue en Insumos del cliente.",
   "5": "La tarea de TECNOLOG\u00cdA SIMULADA est\u00e1 en la compuerta C-EMI, con sus dos salidas.",
   "6": "Aprobado no pasa: la emisi\u00f3n la aprueba el socio en Calidad y emisi\u00f3n, en la ficha del encargo, con la revisi\u00f3n de calidad a la vista.",
   "7": "Se cierra la tarea: sigue en la compuerta.",
   "8": "La bit\u00e1cora del encargo guarda el intento con el paso, la tarea y el motivo."
  },
  "q": "Que un paso no se pueda dar por hecho desde la tarea cuando el trabajo no est\u00e1 hecho, y que el mensaje diga qu\u00e9 falta.",
  "r": "El flujo no deja completar un paso que no se cumple en la ficha: los insumos dependen de los formularios del cliente y la compuerta C-EMI la decide el socio en Calidad y emisi\u00f3n (RN-PT-93). Cada intento queda en la bit\u00e1cora.",
  "s": "Al pulsar Completar paso o Aprobado, el sistema revisa el encargo; si falta algo no mueve la tarea, dice qu\u00e9 falta y d\u00f3nde se hace, y anota el intento."
 },
 "FT-04": {
  "p": {
   "1": "El tablero muestra las tareas del documentador y de su equipo.",
   "2": "La tarea de la declaraci\u00f3n trae el bot\u00f3n \u00abENC-25-001 \u00b7 Formularios\u00bb.",
   "3": "El bot\u00f3n abre la ficha del encargo en la pesta\u00f1a Formularios.",
   "4": "Se cierra la ficha.",
   "5": "En el informe maestro el bot\u00f3n dice \u00abFormulario F6\u00bb: el insumo de ese flujo es la informaci\u00f3n del grupo.",
   "6": "El bot\u00f3n abre directamente el F6 del encargo.",
   "7": "Se cierra la ficha.",
   "8": "La tarea terminada conserva el bot\u00f3n y ya no ofrece completar ni reabrir pasos."
  },
  "q": "Que desde cualquier tarea se llegue en un clic a los formularios de su encargo.",
  "r": "Toda tarea de un flujo de Precios de Transferencia trae un bot\u00f3n fijo con el c\u00f3digo del encargo: \u00abFormularios\u00bb, o \u00abFormulario F6\u00bb en el informe maestro y en el pa\u00eds por pa\u00eds. La tarea no guarda respuestas propias: el trabajo vive en la ficha.",
  "s": "El sistema pone el bot\u00f3n al crear la tarea y lo conserva cuando el flujo termina; al pulsarlo abre la ficha del encargo en la pesta\u00f1a Formularios o en el F6."
 },
 "FT-05": {
  "p": {
   "1": "El Programador de flujos muestra el bot\u00f3n al gerente y al socio.",
   "2": "Hoy no hay nada vencido: el sistema lo dice.",
   "3": "Se abre la programaci\u00f3n del pa\u00eds por pa\u00eds, que dispara el 26 de julio.",
   "4": "Con 56 d\u00edas antes la fecha de disparo pasa a ser hoy.",
   "5": "Ahora el proceso encuentra una programaci\u00f3n en su fecha: crea la tarea y lo informa.",
   "6": "Repetirlo no crea otra tarea.",
   "7": "Entra el documentador.",
   "8": "El documentador ve el Programador, pero no tiene el bot\u00f3n.",
   "9": "Aunque la petici\u00f3n llegue sin pasar por la pantalla, el sistema la rechaza: la regla est\u00e1 en el servidor."
  },
  "q": "Poder correr el proceso diario en el momento, sin esperar al d\u00eda siguiente, y que solo lo haga quien gestiona las programaciones.",
  "r": "Cada d\u00eda el sistema crea las tareas que llegaron a su fecha (nota 10, RN-PT-20). \u00abRevisar vencidas ahora\u00bb corre ese mismo proceso a mano; solo el gerente o el socio lo corren. Cada programaci\u00f3n dispara una sola vez (P7).",
  "s": "El bot\u00f3n revisa las programaciones vencidas, los recordatorios y los avisos de hoy; dispara lo que lleg\u00f3 a su fecha y responde con el resumen de lo que hizo, o \u00abProceso diario: nada pendiente\u00bb."
 },
 "FT-06": {
  "p": {
   "1": "El Programador lista una programaci\u00f3n por obligaci\u00f3n de cada encargo.",
   "10": "La de la declaraci\u00f3n ya cre\u00f3 su tarea: los d\u00edas quedan bloqueados y no hay Disparar ni Pausar; la ventana enlaza la tarea.",
   "11": "Se cierra la ventana.",
   "12": "Entra el documentador.",
   "13": "El documentador tambi\u00e9n ve el Programador.",
   "14": "La ventana le muestra todo, con los campos bloqueados y sin Guardar ni Pausar.",
   "15": "Aunque pida guardar sin tener el bot\u00f3n, el sistema responde que solo el gerente o el socio cambian las programaciones.",
   "2": "La ventana muestra el estado, la tarea si ya existe, los d\u00edas y el responsable.",
   "3": "400 d\u00edas se rechaza: el rango va de 0 a 365.",
   "4": "Se corrige el dato.",
   "5": "La programaci\u00f3n queda sin responsable: la grilla dice \u00abSin asignar\u00bb y la bit\u00e1cora lo registra con la nueva fecha de disparo.",
   "6": "Se abre otra vez para pausarla.",
   "7": "En pausa el proceso diario no la dispara.",
   "8": "Disparar ahora queda deshabilitado y dice por qu\u00e9: primero hay que reanudarla.",
   "9": "Al reanudar vuelve a Programada."
  },
  "q": "Ajustar cu\u00e1ndo sale un flujo y qui\u00e9n responde, sin poder da\u00f1ar uno que ya sali\u00f3.",
  "r": "Ventana Programaci\u00f3n: los d\u00edas antes del vencimiento van de 0 a 365; el responsable puede quedar sin asignar; una programaci\u00f3n en pausa no dispara; con la tarea creada los d\u00edas ya no cambian. Solo el gerente o el socio cambian las programaciones.",
  "s": "El sistema valida los d\u00edas, recalcula la fecha de disparo, deja el cambio en la bit\u00e1cora, deshabilita Disparar ahora mientras est\u00e1 en pausa y bloquea los d\u00edas cuando el flujo ya cre\u00f3 su tarea. A los dem\u00e1s roles les muestra la ventana sin botones de cambio."
 },
 "FT-07": {
  "p": {
   "1": "El encargo est\u00e1 en Borrador, listo para activar.",
   "2": "No se activa: faltan los flujos, y el mensaje dice d\u00f3nde se instalan.",
   "3": "Se cierra la ficha: el encargo sigue en Borrador.",
   "4": "El Programador muestra el aviso de que faltan los flujos. El gerente no tiene el bot\u00f3n: los instala un administrador o el socio.",
   "5": "Aunque el gerente lo pida sin tener el bot\u00f3n, el sistema lo rechaza."
  },
  "q": "Que una empresa que apenas empieza no active encargos sin tener d\u00f3nde caigan sus tareas.",
  "r": "Para activar encargos la empresa necesita el tablero Precios de Transferencia, los cuatro flujos, sus conceptos y los cargos. Los instala un administrador de la empresa o el socio, una sola vez.",
  "s": "Al activar, el sistema revisa primero que los flujos existan; si faltan no activa y manda al Programador, donde un aviso explica qu\u00e9 falta y qui\u00e9n lo instala."
 },
 "FT-08": {
  "p": {
   "1": "La socia ve el aviso con el bot\u00f3n para instalarlos.",
   "2": "Un clic instala el tablero, los cuatro flujos y sus conceptos; el aviso desaparece y aparece el bot\u00f3n del proceso diario.",
   "3": "El encargo segu\u00eda esperando en Borrador.",
   "4": "Ahora Activar abre la confirmaci\u00f3n: dice qu\u00e9 flujos salen de una vez y muestra el aviso al cliente, sin cifras.",
   "5": "El encargo queda activo y la bit\u00e1cora guarda la biblioteca anclada y la fecha l\u00edmite de insumos.",
   "6": "Las tarjetas del encargo est\u00e1n en el tablero."
  },
  "q": "Dejar lista la empresa para trabajar Precios de Transferencia con un solo bot\u00f3n.",
  "r": "\u00abInstalar los flujos\u00bb crea el tablero Precios de Transferencia, los cuatro flujos (uno por obligaci\u00f3n), sus conceptos y los cargos; despu\u00e9s se ajustan en sus propias pantallas. Lo hace un administrador de la empresa o el socio.",
  "s": "El sistema instala lo que falta, quita el aviso, muestra \u00abRevisar vencidas ahora\u00bb y desde ese momento deja activar encargos. Al activar muestra qu\u00e9 flujos salen y el aviso que recibe el cliente."
 },
 "FT-09": {
  "p": {
   "1": "El Programador tiene el bot\u00f3n que corre el proceso diario.",
   "2": "El proceso se pone al d\u00eda: entre sus avisos est\u00e1 el recordatorio de 3 d\u00edas de EMPRESA DEMO, y no el de 7.",
   "3": "En Flujos y tareas el de 7 d\u00edas figura como Fecha pasada, el de 3 como Enviado y el de 1 sigue Pendiente."
  },
  "q": "Que un aviso atrasado no confunda al equipo: si el proceso no corri\u00f3, debe salir solo el recordatorio que sirve hoy.",
  "r": "RN-PT-24: recordatorios 7, 3 y 1 d\u00eda antes del vencimiento (los d\u00edas son par\u00e1metro del a\u00f1o). En cada corrida sale solo el m\u00e1s cercano de los que ya llegaron; los anteriores quedan como \u00abFecha pasada\u00bb.",
  "s": "El proceso diario mira qu\u00e9 recordatorios ya llegaron a su fecha, env\u00eda \u00fanicamente el m\u00e1s cercano al vencimiento y no manda los que quedaron atr\u00e1s. La pesta\u00f1a Flujos y tareas muestra cada uno con su estado."
 },
 "FT-10": {
  "p": {
   "1": "La pesta\u00f1a muestra cuatro tarjetas, una por obligaci\u00f3n, y la fecha l\u00edmite de insumos.",
   "2": "La declaraci\u00f3n ya sali\u00f3: muestra su estado, la tarea y los pasos del flujo en texto.",
   "3": "El bot\u00f3n abre la tarea del tablero, sin salir de la ficha.",
   "4": "Se cierra la tarea.",
   "5": "El pa\u00eds por pa\u00eds a\u00fan no sale: su tarjeta dice cu\u00e1ndo dispara y qui\u00e9n responde, y abre la programaci\u00f3n.",
   "6": "Se cierra la ventana.",
   "7": "Abajo est\u00e1n los tres recordatorios y el aviso de RUT e IFE, cada uno con su fecha y su estado."
  },
  "q": "Ver en un solo lugar en qu\u00e9 va cada obligaci\u00f3n del encargo y llegar a su tarea o a su programaci\u00f3n.",
  "r": "Pesta\u00f1a Flujos y tareas de la ficha: una tarjeta por obligaci\u00f3n con su flujo, su estado y sus pasos; cada fecha sale del vencimiento menos los d\u00edas indicados. Debajo, los recordatorios (RN-PT-24) y el aviso de RUT e IFE (RN-PT-23).",
  "s": "El sistema arma una tarjeta por cada programaci\u00f3n del encargo: si ya sali\u00f3 muestra los pasos con el actual resaltado y el bot\u00f3n de la tarea; si no, la fecha de disparo y el responsable. Calcula los avisos desde el vencimiento."
 },
 "FT-11": {
  "p": {
   "1": "La cartera muestra sus indicadores; el \u00faltimo se llama Terminados.",
   "2": "La leyenda explica de d\u00f3nde sale cada color y avisa que los hallazgos de calidad todav\u00eda no cuentan.",
   "3": "SERVICIOS PRUEBA tiene un hallazgo A abierto y su sem\u00e1foro est\u00e1 verde: le sobra holgura y el cliente est\u00e1 al d\u00eda.",
   "4": "Se cierra la ficha.",
   "5": "Pasa la fecha l\u00edmite de insumos de EMPRESA DEMO sin que el cliente entregue.",
   "6": "Se cierra el reloj.",
   "7": "El cliente aparece con cada formulario pendiente, su fecha l\u00edmite y los d\u00edas de atraso.",
   "8": "\u00abAbrir\u00bb lleva a la ficha en Formularios, que es donde se resuelve el atraso."
  },
  "q": "Que la socia lea la cartera sin equ\u00edvocos: qu\u00e9 significa cada color y qu\u00e9 le falta entregar a cada cliente.",
  "r": "Sem\u00e1foro del encargo (nota 13, RF-RPT-05): rojo con holgura negativa o con un pendiente del cliente que pas\u00f3 los d\u00edas de atraso permitidos; amarillo con poca holgura o alg\u00fan pendiente vencido. La holgura son los d\u00edas que faltan para el vencimiento menos los que la firma se reserva para elaborar. Los hallazgos de calidad todav\u00eda no cuentan.",
  "s": "El sistema calcula el color con la holgura y los pendientes del cliente, cuenta como Terminados los encargos entregados, cerrados, archivados o cancelados, y lista cada cliente atrasado con sus formularios, la fecha l\u00edmite y los d\u00edas."
 },
 "FT-12": {
  "p": {
   "1": "El calendario abre en septiembre, el mes de los vencimientos.",
   "2": "El d\u00eda 9 tiene m\u00e1s de tres eventos: muestra tres y \u00ab+3 m\u00e1s\u00bb.",
   "3": "Al pulsarlo se ven todos y el bot\u00f3n cambia a \u00abver menos\u00bb.",
   "4": "\u00abver menos\u00bb los recoge otra vez.",
   "5": "Se retrocede un mes con la flecha.",
   "6": "\u00abHoy\u00bb devuelve el calendario al mes de la fecha actual."
  },
  "q": "Leer un d\u00eda cargado del calendario sin perder eventos y volver r\u00e1pido a la fecha de hoy.",
  "r": "Calendario de vencimientos de la firma: vencimientos por \u00faltimo d\u00edgito del NIT (RN-PT-20), flujos por salir y avisos. Cada d\u00eda muestra tres eventos; los dem\u00e1s quedan detr\u00e1s de \u00ab+N m\u00e1s\u00bb.",
  "s": "El sistema pinta los eventos de cada d\u00eda, recoge los que pasan de tres tras un \u00ab+N m\u00e1s\u00bb que los despliega y se vuelve \u00abver menos\u00bb, y con \u00abHoy\u00bb lleva al mes de la fecha actual."
 },
 "FT-13": {
  "p": {
   "1": "La secci\u00f3n muestra las ocho p\u00e1ginas: Encargos, Clientes de precios de transferencia, Programador de flujos, Calendario de vencimientos, Cartera de encargos, Equipo y suplencias, Biblioteca metodol\u00f3gica y Par\u00e1metros del a\u00f1o gravable.",
   "2": "El Programador de flujos abre con su t\u00edtulo y su descripci\u00f3n.",
   "3": "Equipo y suplencias muestra qui\u00e9n es socio, gerente y documentador."
  },
  "q": "Encontrar cada p\u00e1gina de Precios de Transferencia donde el sistema la tiene.",
  "r": "Men\u00fa del sistema: la secci\u00f3n Precios de Transferencia tiene ocho p\u00e1ginas en un orden fijo. El tablero, el dise\u00f1ador de flujos y el constructor de formularios son m\u00f3dulos generales de ECOREX y quedan en sus propias secciones.",
  "s": "El men\u00fa lista las ocho p\u00e1ginas en su orden y cada una abre con su t\u00edtulo y su descripci\u00f3n."
 },
 "FT-14": {
  "p": {
   "1": "La suplencia de Ricardo est\u00e1 Vigente y la socia que deleg\u00f3 tiene el bot\u00f3n Revocar.",
   "10": "Se rechaza porque ya habr\u00eda vencido; no queda registrada.",
   "2": "Revocar pregunta antes y dice qu\u00e9 cambia: desde hoy Ricardo deja de aprobar la emisi\u00f3n en su lugar.",
   "3": "Al cancelar no pasa nada: la suplencia sigue Vigente.",
   "4": "Se pulsa Revocar otra vez.",
   "5": "Al confirmar queda Revocada: desde hoy aprueba solo la socia.",
   "6": "Se abre el formulario de una suplencia nueva.",
   "7": "El suplente se elige de la lista de los otros socios.",
   "8": "La fecha inicial queda en el pasado.",
   "9": "La fecha final tambi\u00e9n: la suplencia terminar\u00eda antes de hoy."
  },
  "q": "Terminar antes una suplencia sin hacerlo por accidente, y no dejar registrar una que no servir\u00eda.",
  "r": "Suplencias de la aprobaci\u00f3n de la emisi\u00f3n (RN-PT-93): solo quien deleg\u00f3 revoca, con confirmaci\u00f3n; una suplencia que termina antes de hoy ya habr\u00eda vencido y no se registra.",
  "s": "El sistema pregunta antes de revocar y dice qu\u00e9 cambia; al confirmar deja la suplencia Revocada y lo anota en los encargos del socio. Al registrar valida suplente, fechas y motivo y rechaza las fechas vencidas."
 },
 "FT-15": {
  "p": {
   "1": "La secci\u00f3n \u00abDespu\u00e9s de presentar\u00bb ofrece corregir cada obligaci\u00f3n presentada.",
   "2": "Corregir abre la ventana con la situaci\u00f3n y la estimaci\u00f3n de la sanci\u00f3n.",
   "3": "La situaci\u00f3n define la sanci\u00f3n estimada.",
   "4": "Nace ENC-25-008-C1: el c\u00f3digo del original con -C y el consecutivo 1.",
   "5": "Se corrige tambi\u00e9n el informe local.",
   "6": "Se elige la misma situaci\u00f3n.",
   "7": "La segunda correcci\u00f3n toma el consecutivo siguiente: ENC-25-008-C2.",
   "8": "Se cierra la ficha.",
   "9": "La tarjeta de la primera correcci\u00f3n est\u00e1 en An\u00e1lisis: el flujo ya dej\u00f3 atr\u00e1s los insumos y la compuerta C-ARR, que conserva la aprobaci\u00f3n del original."
  },
  "q": "Que cada correcci\u00f3n posterior a la presentaci\u00f3n sea un encargo propio, reconocible por su c\u00f3digo, y que arranque donde de verdad empieza su trabajo.",
  "r": "RN-PT-107: la correcci\u00f3n es un encargo derivado; lo presentado no cambia. Su c\u00f3digo es el del original m\u00e1s -C (correcci\u00f3n) o -R (requerimiento) y un consecutivo. Nace con el arranque aprobado porque usa los mismos insumos, y su flujo sale de una vez.",
  "s": "El sistema crea el encargo derivado con su c\u00f3digo, conserva la aprobaci\u00f3n de C-ARR del original, dispara el flujo de la obligaci\u00f3n que se corrige y deja la tarea despu\u00e9s de la compuerta: no vuelve a pedirle insumos al cliente."
 },
 "FC-01": {
  "q": "Que el cliente no pueda enviar el F5 con la tabla de servicios recibidos vac\u00eda, a medias o con un monto mal escrito, y que el mensaje le diga exactamente d\u00f3nde est\u00e1 el problema.",
  "r": "RN-PT-72: los servicios recibidos del grupo se sustentan uno por uno (servicio, prestador y monto del a\u00f1o). En esa tabla el formulario pide filas completas; el monto solo admite n\u00fameros.",
  "s": "El sistema valida la tabla al guardar cada celda: sin filas pide al menos una completa; con una fila a medias dice la fila y las columnas que faltan; con una celda mal escrita dice la fila, la columna y el error. Mientras haya un error, el env\u00edo se bloquea nombrando el campo.",
  "p": {
   "1": "Se abre el F5 porque es el formulario donde el cliente declara los servicios que recibe del grupo; lo dem\u00e1s ya estaba guardado en su borrador.",
   "10": "El F5 queda Enviado con una fila completa; la firma ya puede revisarlo.",
   "2": "Sin filas no se env\u00eda porque decir que s\u00ed recibe servicios y no listar ninguno deja al an\u00e1lisis sin qu\u00e9 probar: el mensaje pide al menos una fila completa y nombra sus columnas.",
   "3": "Agregar la fila no basta: una fila en blanco es lo mismo que no tener filas.",
   "4": "Con solo el servicio la fila queda a medias y el mensaje dice la fila y lo que falta (prestador y monto del a\u00f1o): as\u00ed el cliente no tiene que adivinar.",
   "5": "Al escribir el prestador el mensaje se acorta a lo \u00fanico que sigue faltando.",
   "6": "El monto con letras se marca en la celda y el mensaje del campo dice fila, columna y error: solo n\u00fameros, porque esa cifra se cruza despu\u00e9s con la matriz de operaciones.",
   "7": "El env\u00edo se bloquea diciendo cu\u00e1ntos campos hay por completar o corregir y cu\u00e1l es, en lugar de un \"revise el formulario\" gen\u00e9rico.",
   "8": "Con el monto en n\u00fameros la fila queda completa y el error desaparece solo: la validaci\u00f3n corre en cada cambio.",
   "9": "Enviar abre la declaraci\u00f3n de veracidad porque quien env\u00eda responde por la informaci\u00f3n."
  }
 },
 "FC-02": {
  "q": "Que el porcentaje de avance de un formulario diga la verdad: un dato escrito pero equivocado no puede contar como entregado.",
  "r": "Regla de avance: de lo que el formulario pide, cuenta solo lo que est\u00e1 bien; con cualquier error el avance no pasa de 99 %. RN-PT-30: el DV debe corresponder al NIT (m\u00f3dulo 11 de la DIAN).",
  "s": "El sistema recalcula el avance en cada cambio contando solo los campos obligatorios sin error; muestra el mismo n\u00famero en el formulario y en la lista, y bloquea el env\u00edo diciendo cu\u00e1ntos campos hay por corregir y cu\u00e1les.",
  "p": {
   "1": "El F1 marca 100 % porque todo lo que pide est\u00e1 escrito y sin errores.",
   "2": "Con el DV errado el avance baja porque ese campo dej\u00f3 de contar: est\u00e1 lleno, pero mal. Si contara, el cliente y la firma ver\u00edan 100 % en un formulario que no se puede enviar.",
   "3": "El env\u00edo se bloquea diciendo que hay 1 campo por corregir y nombr\u00e1ndolo: el cliente sabe a d\u00f3nde ir.",
   "4": "La lista muestra el mismo porcentaje que el formulario porque las dos pantallas usan la misma cuenta; la firma hace seguimiento con ese n\u00famero.",
   "6": "Corregido el DV el formulario vuelve a 100 %: el avance se mueve con los datos, sin pasos manuales."
  }
 },
 "FC-03": {
  "q": "Que la firma pueda ver qu\u00e9 dec\u00eda un formulario en cada env\u00edo del cliente, sin confundir una versi\u00f3n vieja con la que est\u00e1 revisando.",
  "r": "Principio P2 de trazabilidad y RN-PT-42 (nada se sobrescribe): cada env\u00edo del cliente y cada reapertura de un formulario aceptado guardan su versi\u00f3n.",
  "s": "El sistema guarda una versi\u00f3n en cada env\u00edo y en cada reapertura, las lista numeradas al pie del formulario y abre cualquiera en solo consulta, con un aviso que dice cu\u00e1l es; las decisiones (aceptar o devolver) solo se ofrecen sobre la versi\u00f3n actual.",
  "p": {
   "1": "Formularios es donde el gerente revisa lo que el cliente envi\u00f3.",
   "2": "La MAT trae dos versiones guardadas porque el cliente la envi\u00f3 dos veces: la original y la corregida tras la devoluci\u00f3n.",
   "3": "La versi\u00f3n 1 muestra el total de costos original y no ofrece aceptar ni devolver: una versi\u00f3n vieja se consulta, no se decide sobre ella.",
   "4": "\"Ver la actual\" regresa a la versi\u00f3n en revisi\u00f3n, con el total corregido y los botones de decisi\u00f3n: as\u00ed no hay riesgo de aceptar creyendo que se mira otra cosa."
  }
 },
 "FC-04": {
  "q": "Que el cliente tenga un camino formal para pedir que se reabra un formulario ya aceptado, y que la respuesta de la firma, aunque sea negativa, le llegue con su motivo.",
  "r": "RN-PT-104: un formulario aceptado solo lo reabre la firma, con motivo. El administrador del cliente puede pedirla y el gerente responde (reabrir o no reabrir), los dos con motivo.",
  "s": "El sistema ofrece \"Pedir reapertura\" solo al administrador del cliente y solo en formularios aceptados; exige motivo, muestra el pedido al gerente en la lista de formularios y, si responde que no, deja el formulario aceptado, avisa al cliente y le muestra el motivo dentro del formulario.",
  "p": {
   "1": "El F3 aceptado se abre en consulta y ofrece \"Pedir reapertura\": el cliente no puede cambiarlo por su cuenta porque la firma ya trabaja con esos datos.",
   "10": "Al abrir el aviso llega al formulario, lee el motivo y el aviso queda le\u00eddo; puede pedir de nuevo si tiene un argumento distinto.",
   "2": "Pedir abre una ventana con el motivo porque la firma decide con \u00e9l.",
   "3": "Sin motivo el pedido no sale: un \"\u00e1branlo\" sin explicaci\u00f3n obligar\u00eda a la firma a llamar para preguntar.",
   "4": "El pedido queda anotado en el formulario y en la bit\u00e1cora; mientras la firma no responda no se puede pedir otra vez.",
   "5": "Entra Andr\u00e9s porque reabrir o no es decisi\u00f3n del gerente del encargo.",
   "6": "La lista de formularios muestra qui\u00e9n pide reabrir, cu\u00e1ndo y por qu\u00e9, junto al bot\u00f3n para responder.",
   "7": "\"No reabrir\" tambi\u00e9n pide motivo: el cliente tiene derecho a saber por qu\u00e9 su pedido no procede.",
   "8": "El pedido sale de los pendientes del gerente y el F3 sigue aceptado: no se movi\u00f3 ninguna compuerta.",
   "9": "Mario ve el aviso en su portal porque la respuesta de la firma no debe depender de un correo."
  }
 },
 "FC-05": {
  "q": "Que la firma, antes de reabrir un formulario aceptado a pedido del cliente, vea qu\u00e9 se afecta, y que quede constancia de qui\u00e9n lo pidi\u00f3.",
  "r": "RN-PT-104 (reapertura con motivo; la versi\u00f3n aceptada se conserva) y RN-PT-40 (C-ARR exige todos los formularios aceptados).",
  "s": "El sistema calcula con el estado del encargo lo que la reapertura afecta y lo lista antes de confirmar; exige motivo, guarda la versi\u00f3n aceptada, deja el formulario Devuelto, anota en la bit\u00e1cora a pedido de qui\u00e9n fue y avisa al cliente.",
  "p": {
   "1": "El pedido de Mario est\u00e1 en la lista de formularios porque es ah\u00ed donde el gerente decide.",
   "2": "Antes de reabrir, el sistema dice qu\u00e9 se afecta (aqu\u00ed, que C-ARR no se puede aprobar hasta aceptar el F3 otra vez): reabrir no es gratis y el gerente debe saberlo.",
   "3": "Sin motivo no se reabre: el cliente ver\u00e1 ese texto y la bit\u00e1cora lo conserva.",
   "4": "El F3 vuelve a Devuelto y su versi\u00f3n aceptada queda guardada; la bit\u00e1cora dice que fue a pedido de Mario.",
   "5": "Mario recibe el aviso en su portal: la firma reabri\u00f3 el F3.",
   "6": "Al abrirlo puede corregir y enviar de nuevo; el motivo de la reapertura est\u00e1 arriba del formulario."
  }
 },
 "FC-06": {
  "q": "Que cuando dos personas del cliente trabajan el mismo formulario, ninguna pise sin darse cuenta lo que la otra acaba de guardar.",
  "r": "Regla 8 de ECOREX (concurrencia optimista): cada guardado lleva la versi\u00f3n que ten\u00eda la pantalla; si otra persona guard\u00f3 despu\u00e9s, el cambio no entra.",
  "s": "El sistema compara la versi\u00f3n del formulario que ten\u00eda la pantalla con la guardada. Si no coinciden, rechaza el cambio, recarga la pantalla con lo \u00faltimo guardado y avisa para que la persona revise y repita.",
  "p": {
   "1": "Mario abre el F4: su pantalla queda con la versi\u00f3n del formulario de ese momento.",
   "2": "Paula guarda desde su propia sesi\u00f3n. Es una prueba t\u00e9cnica porque ocurre en otra pesta\u00f1a, fuera de la pantalla de Mario.",
   "3": "La pantalla de Mario no se entera sola: sigue mostrando el dato anterior.",
   "4": "El cambio de Mario no entra porque se hizo sobre una versi\u00f3n vieja; el sistema recarga con lo que guard\u00f3 Paula y se lo dice. Sin esto, el dato de Paula desaparecer\u00eda sin que nadie lo notara.",
   "5": "Sobre la pantalla recargada el cambio s\u00ed se guarda: Mario decide sabiendo lo que escribi\u00f3 Paula."
  }
 },
 "FC-07": {
  "q": "Que la firma no devuelva un formulario sin decir qu\u00e9 corregir, y que el cliente se entere por su portal.",
  "r": "Devoluci\u00f3n con observaci\u00f3n (RF-VAL-01): sin observaciones por campo, la observaci\u00f3n general es obligatoria. RN-PT-96: el aviso no lleva cifras ni adjuntos.",
  "s": "El sistema abre la ventana de devoluci\u00f3n diciendo qu\u00e9 podr\u00e1 cambiar el cliente; sin observaciones por campo exige el texto. Al devolver, el formulario queda Devuelto y el cliente ve un aviso sin leer en su portal, que lo lleva al formulario y queda le\u00eddo.",
  "p": {
   "2": "La MAT enviada ofrece aceptar o devolver porque est\u00e1 en revisi\u00f3n de la firma.",
   "3": "La ventana dice que el cliente podr\u00e1 cambiar todo el formulario: no hay observaciones por campo que limiten la correcci\u00f3n.",
   "4": "Sin texto no se devuelve: el cliente recibir\u00eda un formulario devuelto sin saber qu\u00e9 hacer.",
   "5": "Con la observaci\u00f3n la MAT queda Devuelta y el texto viaja con ella.",
   "6": "Mario ve el aviso sin leer en su portal: \"la firma devolvi\u00f3 el MAT\".",
   "7": "El aviso lo lleva directo al formulario, con la observaci\u00f3n arriba.",
   "8": "Al volver, el aviso ya figura le\u00eddo: el contador de sin leer baj\u00f3 en uno."
  }
 },
 "AR-01": {
  "q": "Que el cliente no pueda cargar tipos de archivo que la firma no recibe, y que el mensaje le diga cu\u00e1les s\u00ed.",
  "r": "RN-PT-43 y la opci\u00f3n del a\u00f1o \"Tipos de archivo que puede cargar el cliente\" (Par\u00e1metros del a\u00f1o gravable). Los programas y scripts no se reciben nunca.",
  "s": "Al cargar, el sistema mira la extensi\u00f3n contra la lista del a\u00f1o del encargo: rechaza lo que no est\u00e9 en ella y cualquier programa, con un mensaje que lista los tipos vigentes; lo que s\u00ed entra queda como versi\u00f3n 1 del campo.",
  "p": {
   "2": "El explorador de archivos es una herramienta de la maqueta (no hay disco): ofrece archivos de prueba y dice qu\u00e9 tipos y qu\u00e9 tama\u00f1o se reciben, le\u00eddos de los par\u00e1metros del a\u00f1o.",
   "3": "El video no se recibe porque .mp4 no est\u00e1 en la lista del a\u00f1o; el mensaje lista los tipos que s\u00ed.",
   "5": "El instalador tampoco: un programa no se recibe aunque alguien agregara .exe a la lista.",
   "7": "El PDF entra y queda como versi\u00f3n 1 del certificado, parte del borrador del cliente."
  }
 },
 "AR-02": {
  "q": "Que un archivo demasiado grande se rechace con un mensaje claro y no quede una carga a medias.",
  "r": "Tope del m\u00f3dulo: 250 MB por archivo. RN-PT-42: solo lo recibido tiene RI-nn y huella.",
  "s": "El sistema compara el tama\u00f1o con el tope antes de recibir; si lo supera no guarda nada, deja el campo vac\u00edo y dice cu\u00e1l es el tope.",
  "p": {
   "2": "El explorador de ejemplo muestra el tope por archivo junto a los tipos admitidos.",
   "3": "El comprimido de 310 MB no se recibe: el mensaje dice el tope (250 MB) para que el cliente lo parta o env\u00ede solo lo pedido."
  }
 },
 "AR-03": {
  "q": "Que un archivo vac\u00edo o una carga que se corta no dejen en el expediente un archivo que nadie puede abrir.",
  "r": "RN-PT-42: cada insumo recibido tiene su huella SHA-256; un archivo vac\u00edo o incompleto no es un insumo.",
  "s": "El sistema rechaza el archivo de 0 KB por vac\u00edo y, si la carga se interrumpe, descarta lo recibido y pide intentarlo de nuevo; en ninguno de los dos casos crea registro en el expediente.",
  "p": {
   "3": "El PDF de 0 KB no se recibe: el esc\u00e1ner no guard\u00f3 nada y aceptarlo dejar\u00eda un soporte que no soporta nada.",
   "5": "La carga que se corta no deja medio archivo: el mensaje pide intentarlo de nuevo y el campo sigue vac\u00edo."
  }
 },
 "AR-04": {
  "q": "Que un programa no entre al expediente escondido detr\u00e1s de un nombre de documento.",
  "r": "RN-PT-43 (seguridad de archivos): no se reciben programas ni scripts; el sistema revisa el contenido, no solo la extensi\u00f3n.",
  "s": "Despu\u00e9s de validar el nombre y el tama\u00f1o, el sistema lee el comienzo del archivo; si es el de un programa o un script lo rechaza aunque la extensi\u00f3n sea de un tipo admitido.",
  "p": {
   "3": "El supuesto PDF no se recibe porque por dentro es un programa: cambiarle el nombre no cambia lo que es."
  }
 },
 "AR-05": {
  "q": "Que el cliente pueda corregir un archivo antes de enviar sin que la firma reciba el equivocado, y que quede constancia de que hubo un reemplazo.",
  "r": "RN-PT-42 (cada carga es una versi\u00f3n nueva del mismo campo; nada se sobrescribe) y la promesa del portal: la firma solo ve lo que el cliente env\u00eda.",
  "s": "El sistema numera las cargas por formulario y campo. Al enviar, la firma recibe la \u00faltima versi\u00f3n de cada campo; las anteriores no le llegan y la fila enviada dice que hubo versiones intermedias no enviadas.",
  "p": {
   "2": "El primer archivo queda como versi\u00f3n 1 del certificado, dentro del borrador.",
   "3": "Quitarlo del campo no lo borra del registro: la carga ocurri\u00f3 y conserva su huella.",
   "5": "El archivo correcto queda como versi\u00f3n 2 del mismo campo: no reemplaza a la 1, la sigue.",
   "7": "Al enviar, el formulario sale con la versi\u00f3n 2: es la que el cliente declar\u00f3 veraz.",
   "9": "La firma ve solo la versi\u00f3n 2, con la nota de versiones intermedias no enviadas: sabe que hubo un reemplazo sin ver el archivo que el cliente descart\u00f3."
  }
 },
 "AR-06": {
  "q": "Que un archivo no salga de un formulario que la firma ya acept\u00f3 sin que antes se reabra el formulario.",
  "r": "RN-PT-104 (un formulario aceptado solo cambia reabri\u00e9ndolo) y RN-PT-34 (cada archivo en su entidad).",
  "s": "Al mover, el sistema comprueba primero que el destino sea del mismo cliente o grupo y despu\u00e9s que el archivo no sea el soporte vigente de un formulario aceptado; si lo es, bloquea y dice que hay que reabrir el formulario.",
  "p": {
   "1": "El expediente trae el certificado que lleg\u00f3 con el F1, con su bot\u00f3n Mover.",
   "3": "DEMO LOG\u00cdSTICA es del mismo grupo: por cliente, el traslado ser\u00eda v\u00e1lido.",
   "4": "Se bloquea porque el F1 est\u00e1 aceptado con ese archivo: moverlo dejar\u00eda un formulario aceptado sin su soporte. El camino es reabrir el F1 y que el cliente cargue el correcto."
  }
 },
 "PA-24": {
  "q": "Que la firma decida, por a\u00f1o, qu\u00e9 tipos de archivo puede cargar el cliente, y que el portal lo aplique desde que la decisi\u00f3n queda aprobada.",
  "r": "Las opciones del a\u00f1o viven en Par\u00e1metros del a\u00f1o gravable: las propone metodolog\u00eda con el a\u00f1o en Borrador y las aprueba el socio (RN-PT-01). RN-PT-43: tipos de archivo admitidos.",
  "s": "El sistema guarda la lista de tipos en los par\u00e1metros del a\u00f1o y la lee en cada carga del cliente: lo que no est\u00e9 en la lista vigente se rechaza con un mensaje que la muestra.",
  "p": {
   "11": "El .zip ya no se recibe y el mensaje lista los tipos vigentes: la opci\u00f3n aprobada gobierna la carga de inmediato.",
   "2": "La lista de tipos es un campo de los par\u00e1metros porque cada firma decide qu\u00e9 recibe; quitar zip obliga a que los contratos lleguen en PDF.",
   "9": "Entra Mario: para \u00e9l nada cambi\u00f3 en la pantalla, la regla vive en el servidor."
  }
 },
 "EQ-01": {
  "q": "Que el administrador del cliente reparta los formularios entre su gente y que cada persona solo abra y env\u00ede lo que le asignaron.",
  "r": "Acceso del cliente por encargo y por secci\u00f3n (nota 09) y RN-PT-97: todo intento bloqueado queda en la bit\u00e1cora.",
  "s": "El sistema guarda las secciones de cada persona por encargo. Un formulario que no le toca aparece como de otra persona de su empresa; si pide abrirlo por un enlace, responde \"Ese formulario lo llena otra persona de su empresa\" y anota el intento.",
  "p": {
   "1": "Mi equipo muestra a cada persona con su rol y sus formularios: Paula tiene la MAT y el F4.",
   "2": "Secciones abre la lista de formularios que Paula puede diligenciar.",
   "3": "Se desmarca el F4: lo llenar\u00e1 tesorer\u00eda.",
   "4": "Al guardar, la fila de Paula dice solo MAT y la bit\u00e1cora registra el cambio con el antes y el despu\u00e9s.",
   "5": "En el portal de Paula el F4 figura como de otra persona de su empresa: lo ve en la lista, pero no lo abre.",
   "6": "El enlace guardado tampoco le sirve: la regla se aplica en el servidor y el intento queda en la bit\u00e1cora."
  }
 },
 "EQ-02": {
  "q": "Que quitarle el acceso a una persona del cliente tenga efecto inmediato y que esa persona sepa a qui\u00e9n acudir.",
  "r": "Acceso del cliente por encargo (nota 09), RN-PT-97 (intentos en bit\u00e1cora) y P2: lo que la persona hizo queda a su nombre.",
  "s": "El sistema quita los encargos del acceso de la persona, la saca de la lista del equipo y anota qui\u00e9n lo hizo. Su portal queda sin encargos, con un mensaje que dice a qui\u00e9n escribir, y cualquier enlace guardado responde \"No tiene acceso a ese formulario\".",
  "p": {
   "1": "Luis aparece en Mi equipo como lector: consulta, no diligencia.",
   "2": "Quitar acceso pide confirmaci\u00f3n diciendo qu\u00e9 va a pasar: deja de ver los encargos de su empresa.",
   "3": "Luis sale de la lista y la bit\u00e1cora registra que Mario le quit\u00f3 el acceso.",
   "4": "El portal de Luis no muestra encargos y le dice a qui\u00e9n escribir: no lo deja frente a una pantalla vac\u00eda sin explicaci\u00f3n.",
   "5": "El enlace que ten\u00eda guardado no abre nada y el intento queda en la bit\u00e1cora del encargo."
  }
 },
 "EQ-03": {
  "q": "Que el administrador del cliente no duplique invitaciones por descuido y pueda anular una que ya no quiere.",
  "r": "Accesos del cliente: una persona tiene un solo acceso por encargo; la invitaci\u00f3n pendiente se puede anular.",
  "s": "Al invitar, el sistema busca el correo entre las invitaciones y los accesos de ese encargo y rechaza el repetido. Anular borra la invitaci\u00f3n pendiente, lo anota en la bit\u00e1cora y permite invitar de nuevo m\u00e1s adelante.",
  "p": {
   "1": "Invitar abre la ventana con el encargo al que entra la persona: el acceso es por encargo.",
   "2": "Se elige el F4 porque toda invitaci\u00f3n nace con al menos una secci\u00f3n.",
   "3": "La invitaci\u00f3n queda en Mi equipo como pendiente, con su fecha.",
   "6": "El mismo correo no se invita dos veces al mismo encargo: el mensaje lo dice y no se crea otra invitaci\u00f3n.",
   "8": "Anular pide confirmaci\u00f3n y aclara que se puede volver a invitar.",
   "9": "La invitaci\u00f3n sale de la lista y la bit\u00e1cora registra qui\u00e9n la anul\u00f3."
  }
 },
 "PO-01": {
  "q": "Que el portal le diga al cliente cu\u00e1nto le falta contando solo lo que de verdad debe entregar, y que se entere si la firma vuelve a exigir un formulario.",
  "r": "RN-PT-40: los formularios marcados No aplica no cuentan. Solo el gerente o el socio marcan o reactivan, con motivo visible para el cliente.",
  "s": "El sistema cuenta \"N de M formularios enviados\" sobre los que aplican al encargo; un formulario en No aplica sale de la cuenta y muestra su motivo. Si la firma lo reactiva vuelve a contar y el cliente recibe el aviso \"ahora aplica\".",
  "p": {
   "2": "Marcar No aplica pide motivo porque el cliente lo va a leer en su portal.",
   "3": "El F3 queda en No aplica: ya no cuenta para la compuerta C-ARR.",
   "4": "El portal de Mario pasa a \"1 de 6\": el F3 sali\u00f3 de la cuenta y muestra el motivo en su fila.",
   "7": "Al reactivarlo el F3 vuelve a Pendiente y a exigirse.",
   "8": "El portal vuelve a \"1 de 7\" y Mario recibe el aviso de que el F3 ahora aplica: un cambio de la firma que le crea trabajo no puede pasar en silencio."
  }
 },
 "CE08": {
  "p": {
   "1": "Todo est\u00e1 listo para aprobar: por eso la socia tiene a la vista las dos decisiones, Devolver y Aprobar la emisi\u00f3n.",
   "3": "Sin motivo no se devuelve porque el gerente y el documentador necesitan saber qu\u00e9 corregir: una devoluci\u00f3n muda no sirve.",
   "4": "La devoluci\u00f3n queda en el historial de la compuerta, no solo en la bit\u00e1cora, porque es una decisi\u00f3n del socio sobre la emisi\u00f3n, igual que aprobar.",
   "7": "Publicar sigue apagado porque devolver no es aprobar: sin la aprobaci\u00f3n del socio no hay nada que entregar."
  },
  "q": "Que el socio pueda devolver la emisi\u00f3n al equipo en vez de limitarse a no aprobarla, y que quede escrito por qu\u00e9.",
  "r": "RN-PT-93: la emisi\u00f3n la decide el socio del encargo; toda decisi\u00f3n de una compuerta queda con qui\u00e9n, cu\u00e1ndo y por qu\u00e9 (RN-PT-95).",
  "s": "El sistema exige el motivo, anota la devoluci\u00f3n en el historial de la compuerta C-EMI y en la bit\u00e1cora, avisa al gerente y a quien documenta, y deja la emisi\u00f3n Pendiente: Publicar sigue apagado."
 },
 "CE09": {
  "p": {
   "2": "Es una opci\u00f3n del a\u00f1o porque la norma no lo manda: cada firma decide qu\u00e9 tan estricta es con sus devoluciones. El valor inicial es No.",
   "12": "Queda apagado porque, con la opci\u00f3n, devolver compromete a corregir: se vuelve a aprobar cuando haya un cambio en el encargo o una ronda nueva de calidad."
  },
  "q": "Hay firmas que no quieren que una emisi\u00f3n devuelta se apruebe minutos despu\u00e9s sin que nadie haya corregido nada.",
  "r": "Opci\u00f3n del a\u00f1o \u00abAprobar una emisi\u00f3n devuelta exige un cambio o una ronda nueva\u00bb (por validar); RN-PT-93 y RN-PT-105.",
  "s": "Con la opci\u00f3n del a\u00f1o activa, despu\u00e9s de una devoluci\u00f3n el sistema compara el estado del encargo con el que ten\u00eda al devolver: si nada cambi\u00f3, apaga Aprobar la emisi\u00f3n y lo dice en la lista de lo que falta."
 },
 "CE10": {
  "p": {
   "2": "La ventana lista los archivos con el nombre que va a ver el cliente porque, una vez publicada, la versi\u00f3n no se edita: lo que se confirma es exactamente lo que se entrega.",
   "3": "Cancelar no deja rastro ni cambia el encargo: la publicaci\u00f3n solo ocurre al confirmar.",
   "6": "La huella SHA-256 la ve la firma, no el cliente: sirve para probar despu\u00e9s que el archivo entregado no cambi\u00f3."
  },
  "q": "Publicar es irreversible: el gerente necesita ver a qui\u00e9n le llega y qu\u00e9 archivos salen antes de confirmar.",
  "r": "RN-PT-89: lo publicado es inmutable; P-14: publica el gerente; RN-PT-97: integridad de los entregables.",
  "s": "El sistema muestra una ventana con el cliente, cu\u00e1ntas personas de su portal reciben el aviso y la lista de archivos con su nombre real; solo al confirmar crea la versi\u00f3n, calcula la huella SHA-256 de cada archivo y avisa al cliente."
 },
 "H16": {
  "p": {
   "2": "Es una opci\u00f3n del a\u00f1o, apagada de entrada, porque por regla el acuse lo carga quien present\u00f3: el cliente.",
   "10": "El bot\u00f3n aparece solo con la opci\u00f3n activa y solo para el gerente o el socio: son quienes responden por el encargo.",
   "14": "El NIT y el a\u00f1o se copian del acuse igual que lo har\u00eda el cliente: la validaci\u00f3n no cambia por ser de la firma.",
   "19": "El portal lo marca como Cargado por la firma para que el cliente sepa que ese acuse no lo subi\u00f3 nadie de su empresa."
  },
  "q": "A veces la firma presenta ante la DIAN por el cliente. Hace falta que pueda registrar ese acuse sin hacerse pasar por \u00e9l.",
  "r": "Opci\u00f3n del a\u00f1o \u00abLa firma puede cargar el acuse en nombre del cliente\u00bb (por validar); RN-PT-34 (el acuse debe corresponder a la obligaci\u00f3n); RN-PT-95 (trazabilidad de qui\u00e9n hizo qu\u00e9).",
  "s": "Con la opci\u00f3n del a\u00f1o activa, la ficha le ofrece Cargar acuse al gerente y al socio; el acuse pasa por las mismas validaciones, queda con el nombre de quien lo carg\u00f3 y marcado como de la firma, y el portal del cliente lo muestra como Cargado por la firma."
 },
 "H17": {
  "p": {
   "1": "Todo est\u00e1 en la tarjeta, sin abrir el encargo, porque para el cliente entregables y presentaci\u00f3n son el mismo momento.",
   "2": "No hay un paso aparte para pedir el enlace: Descargar lo pide y baja el archivo; queda en la bit\u00e1cora qui\u00e9n y cu\u00e1ndo.",
   "6": "El NIT y el a\u00f1o se copian tal como salen en el acuse: el sistema no lee el archivo, compara lo que la persona escribe con la obligaci\u00f3n.",
   "10": "Despu\u00e9s del primer acuse el bot\u00f3n cambia porque lo que sigue ya no es presentar, sino corregir lo presentado.",
   "17": "Queda Corregida, no Presentada otra vez, para que la firma sepa que la declaraci\u00f3n vigente ante la DIAN es la segunda."
  },
  "q": "El cliente quiere resolver todo desde una sola p\u00e1gina: bajar sus archivos y dejar constancia de que present\u00f3.",
  "r": "RN-PT-97: descargas con enlace que vence y auditor\u00eda; RN-PT-34: el acuse corresponde a la obligaci\u00f3n; RF-EXP-03.",
  "s": "La p\u00e1gina Entregables arma una tarjeta por encargo con la versi\u00f3n vigente, sus archivos y las obligaciones por presentar. Cada descarga usa un enlace personal de 15 minutos y queda en la bit\u00e1cora; el segundo acuse de una obligaci\u00f3n la deja Corregida y conserva el anterior en el expediente."
 },
 "NV-B09": {
  "p": {
   "2": "La ventana lo dice antes de confirmar: abrir una versi\u00f3n nueva no le quita nada al cliente.",
   "5": "El cliente conserva la versi\u00f3n 1 porque es lo \u00faltimo que la firma le entreg\u00f3 formalmente; la 2 todav\u00eda no existe para \u00e9l.",
   "6": "No se carga el acuse porque presentar ahora ser\u00eda hacerlo con un informe que la firma ya sabe que va a cambiar."
  },
  "q": "Mientras la firma corrige un informe ya entregado, el cliente no puede quedarse sin archivos ni presentar con la versi\u00f3n que se va a reemplazar.",
  "r": "RN-PT-106: una correcci\u00f3n sale en versi\u00f3n nueva y la anterior se conserva; RN-PT-89: lo publicado es inmutable.",
  "s": "Al abrir la versi\u00f3n 2 el sistema no retira la 1: el cliente la sigue viendo y descargando hasta que se publique la nueva. El portal le avisa que viene una versi\u00f3n nueva y no le deja cargar acuses mientras tanto."
 },
 "ES-05": {
  "p": {
   "2": "Es una opci\u00f3n del a\u00f1o, apagada de entrada: de base basta con que cada obligaci\u00f3n tenga su acuse.",
   "9": "Todas las obligaciones tienen acuse, pero el de la declaraci\u00f3n se carg\u00f3 cuando la vigente era la versi\u00f3n 1: con la opci\u00f3n, eso ya no alcanza.",
   "10": "La notificaci\u00f3n del pa\u00eds por pa\u00eds no se cuenta aparte porque va dentro del Formulario 120: la cubre el acuse de la declaraci\u00f3n.",
   "19": "El acuse nuevo queda ligado a la versi\u00f3n 2 porque se carga cuando esa es la vigente.",
   "23": "Con todos los acuses sobre la \u00faltima versi\u00f3n ya no hay nada pendiente: la socia cierra."
  },
  "q": "Si la firma public\u00f3 una versi\u00f3n nueva despu\u00e9s de que el cliente present\u00f3, hay firmas que no quieren cerrar hasta tener el acuse de lo \u00faltimo entregado.",
  "r": "Opci\u00f3n del a\u00f1o \u00abCerrar exige los acuses de la \u00faltima versi\u00f3n\u00bb (por validar); RN-PT-106; el cierre es del socio del encargo.",
  "s": "Con la opci\u00f3n del a\u00f1o activa, el sistema compara la versi\u00f3n de cada acuse con la \u00faltima publicada: si alguno es de una versi\u00f3n anterior, apaga Cerrar el encargo y dice cu\u00e1l. Al cargar el cliente la correcci\u00f3n, el acuse queda ligado a la versi\u00f3n vigente y el cierre se habilita."
 },
 "CE11": {
  "p": {
   "2": "La aprobaci\u00f3n anota la matriz \u00faltima y la directa porque eso es lo que la socia est\u00e1 dando por bueno.",
   "5": "Se cae sola, sin que nadie la devuelva, porque la decisi\u00f3n se tom\u00f3 sobre otro dato: el sistema no puede suponer que la socia aprobar\u00eda igual.",
   "6": "El aviso del pa\u00eds no bloquea: el informe usa el de la matriz \u00faltima y deja una marca por validar, pero le pide al equipo aclararlo con el cliente.",
   "10": "La socia vuelve a aprobar y el historial conserva las tres decisiones: aprobada, sin efecto y aprobada otra vez."
  },
  "q": "La socia aprob\u00f3 los insumos del grupo con una matriz \u00faltima; si ese dato cambia, su aprobaci\u00f3n ya no corresponde a lo que vio.",
  "r": "RN-PT-33: matriz \u00faltima y directa identificadas con soporte; compuerta C-AM (nota 09): cambiar la propiedad del grupo o reabrir el F6 deja la aprobaci\u00f3n sin efecto.",
  "s": "El sistema guarda con la aprobaci\u00f3n la matriz \u00faltima, la directa y el soporte. Cuando alguno cambia, deja la aprobaci\u00f3n sin efecto, lo anota en el historial de la compuerta y en la bit\u00e1cora y avisa a la socia; adem\u00e1s compara el pa\u00eds de la matriz \u00faltima con el que el cliente declar\u00f3 en el F6."
 },
 "CB06": {
  "p": {
   "2": "Est\u00e1 apagada de entrada porque un XML sin verificar puede confundirse con el archivo que se presenta.",
   "10": "El bot\u00f3n solo aparece con las tablas Completas: un archivo con datos por completar no se ofrece.",
   "11": "El r\u00f3tulo va en el bot\u00f3n, en el nombre del archivo y en la bit\u00e1cora para que nadie lo presente creyendo que es el oficial."
  },
  "q": "El formato oficial del XML del pa\u00eds por pa\u00eds no est\u00e1 verificado. Hay firmas que igual quieren tener un archivo de referencia.",
  "r": "Opci\u00f3n del a\u00f1o \u00ab\u00bfOfrecer el XML ilustrativo del pa\u00eds por pa\u00eds?\u00bb (inicial No; por validar): la estructura est\u00e1 por verificar con el esquema oficial y el archivo no sirve para presentar.",
  "s": "Con la opci\u00f3n del a\u00f1o activa y las tablas Completas, el sistema ofrece junto al Excel un XML rotulado como ilustrativo y anota en la bit\u00e1cora cada vez que se genera; sin la opci\u00f3n, el bot\u00f3n no existe."
 },
 "PA-27": {
  "p": {
   "2": "Es una opci\u00f3n del a\u00f1o porque el plazo es un dato por validar con el asesor: el valor inicial es 20 y se puede fijar entre 1 y 60.",
   "11": "El aviso ya habla de 30 d\u00edas porque lee el par\u00e1metro del a\u00f1o del encargo, no un n\u00famero fijo.",
   "13": "El vencimiento se cuenta en d\u00edas h\u00e1biles, sin s\u00e1bados, domingos ni festivos del a\u00f1o, desde la fecha en que la DIAN lo pidi\u00f3."
  },
  "q": "El plazo para entregar la traducci\u00f3n oficial del informe maestro no lo tiene confirmado la firma: debe poder cambiarlo sin tocar el programa.",
  "r": "Opci\u00f3n del a\u00f1o \u00abD\u00edas h\u00e1biles para entregar la traducci\u00f3n oficial del informe maestro\u00bb (inicial 20, de 1 a 60; por validar); DUR 1.2.2.2.2.1, par\u00e1grafo; RN-PT-22 (d\u00eda h\u00e1bil).",
  "s": "El sistema toma el plazo de los par\u00e1metros del a\u00f1o del encargo: lo muestra en el aviso del informe en ingl\u00e9s y con \u00e9l calcula, en d\u00edas h\u00e1biles, el vencimiento del requerimiento de la DIAN."
 },
 "PA-28": {
  "p": {
   "2": "El m\u00ednimo es 2 porque un hallazgo en un solo encargo no es una repetici\u00f3n; el m\u00e1ximo es 50.",
   "10": "La Biblioteca es de toda la firma, no de un a\u00f1o: por eso toma la opci\u00f3n del a\u00f1o aprobado m\u00e1s reciente.",
   "11": "Proponer no cambia la biblioteca: metodolog\u00eda acepta la propuesta y el socio aprueba la versi\u00f3n nueva."
  },
  "q": "Cada firma decide qu\u00e9 tan pronto un hallazgo repetido debe llevarla a revisar su protocolo; tres encargos es solo el valor inicial.",
  "r": "Opci\u00f3n del a\u00f1o \u00abEncargos con el mismo hallazgo que encienden la alerta de mejora continua\u00bb (inicial 3, de 2 a 50; por validar); RN-PT-94 (mejora continua de la biblioteca).",
  "s": "La Biblioteca cuenta en cu\u00e1ntos encargos aparece cada tipo de hallazgo y lo compara con la opci\u00f3n del a\u00f1o aprobado m\u00e1s reciente: desde ese n\u00famero marca la alerta y ofrece proponer el cambio del protocolo."
 },
 "FI-12": {
  "p": {
   "1": "El Resumen abre con el pulso del encargo: un vistazo de c\u00f3mo va, sin entrar a cada pesta\u00f1a.",
   "2": "El vencimiento es el de la obligaci\u00f3n m\u00e1s pr\u00f3xima, con los d\u00edas h\u00e1biles que faltan y el color del sem\u00e1foro.",
   "3": "El avance sale del estado del encargo, no de horas trabajadas: dice en qu\u00e9 estado va y cu\u00e1ntos formularios est\u00e1n aceptados.",
   "4": "La cadena muestra los estados por los que pasa un encargo y resalta el actual.",
   "5": "Son los cuatro puntos en que decide una persona: insumos completos (C-ARR), insumos del grupo (C-AM), consulta externa (C-EXT) y emisi\u00f3n (C-EMI). Cada uno dice su estado y por qu\u00e9.",
   "6": "En un encargo m\u00e1s avanzado, los puntos ya aprobados dicen qui\u00e9n los aprob\u00f3.",
   "7": "Un encargo en Borrador todav\u00eda no tiene vencimientos ni trabajo en curso: no muestra pulso."
  },
  "q": "Que el gerente vea de un vistazo c\u00f3mo va un encargo: cu\u00e1nto falta para el vencimiento, en qu\u00e9 estado est\u00e1 y qu\u00e9 aprobaciones faltan.",
  "r": "Pulso del encargo del sistema real: vencimiento, avance, tiempo para el vencimiento, cadena de estados y las compuertas C-ARR, C-AM, C-EXT y C-EMI con su motivo. No lleva horas del equipo.",
  "s": "El sistema arma el pulso con los datos del encargo: el vencimiento y los d\u00edas h\u00e1biles, el avance seg\u00fan el estado, los formularios aceptados y los archivos del expediente, y el estado de cada compuerta con el motivo. No lo muestra en Borrador."
 },
 "FI-13": {
  "p": {
   "1": "En Formularios, el gerente tiene el bot\u00f3n para recordarle al cliente lo que falta; la nota dice que a\u00fan no se ha enviado ninguno a mano.",
   "2": "El recordatorio sale para las personas del cliente que tienen acceso a los formularios que faltan. No es un correo: queda como aviso en su portal.",
   "3": "La bit\u00e1cora guarda qui\u00e9n lo envi\u00f3, qu\u00e9 formularios faltaban y para qui\u00e9n.",
   "4": "Se entra como el documentador para comprobar qui\u00e9n puede enviarlo.",
   "5": "El documentador no tiene el bot\u00f3n: recordar al cliente es del gerente o del socio.",
   "6": "Aunque lo pida sin el bot\u00f3n, el sistema lo rechaza y dice qui\u00e9n puede hacerlo.",
   "7": "Se entra como el administrador del cliente para ver lo que \u00e9l recibe.",
   "8": "El aviso aparece en su portal, con la fecha l\u00edmite, y lo lleva a ver qu\u00e9 formularios debe entregar."
  },
  "q": "Que el gerente pueda recordarle al cliente, cuando lo necesite, los formularios que todav\u00eda no entrega, y que quede constancia.",
  "r": "Recordatorio manual al cliente del sistema real: lo env\u00edan el gerente o el socio; el aviso queda en el portal del cliente y en la bit\u00e1cora del encargo, sin correo. Los d\u00edas de espera entre recordatorios son una opci\u00f3n del a\u00f1o (0 de entrada: sin espera).",
  "s": "El sistema revisa que el encargo est\u00e9 en curso, que falten formularios y que alguien del cliente tenga acceso a ellos; deja el aviso en el portal de esas personas y anota en la bit\u00e1cora qui\u00e9n lo envi\u00f3, qu\u00e9 faltaba y para qui\u00e9n."
 },
 "PA-29": {
  "p": {
   "1": "El AG 2025 est\u00e1 reabierto: solo as\u00ed se cambia una opci\u00f3n de un a\u00f1o ya aprobado.",
   "10": "Con la opci\u00f3n, el gerente ve Suspender. Cancelar encargo no aparece: sigue siendo del socio.",
   "11": "La ventana le muestra el mismo impacto que ver\u00eda la socia.",
   "12": "El gerente suspende con motivo; la bit\u00e1cora dice qui\u00e9n lo hizo.",
   "13": "Tambi\u00e9n puede reanudarlo: la opci\u00f3n cubre las dos acciones.",
   "14": "El encargo vuelve al estado que ten\u00eda.",
   "15": "Aunque lo pida sin el bot\u00f3n, cancelar se le niega: cancelar y deshacer una cancelaci\u00f3n los decide siempre el socio o su suplente.",
   "2": "La opci\u00f3n est\u00e1 en el bloque \u00abSuspender, cancelar y recordar\u00bb, marcado por validar con la firma. De entrada solo el socio o su suplente suspenden.",
   "3": "La fuente del cambio es obligatoria: un par\u00e1metro aprobado solo se cambia con su soporte.",
   "4": "Antes de aprobar se ve la lista de impacto: qu\u00e9 encargos del a\u00f1o se ven afectados.",
   "8": "La socia aprueba y el cambio empieza a regir para los encargos del AG 2025."
  },
  "q": "Que la firma decida, por a\u00f1o, si el gerente tambi\u00e9n puede suspender y reanudar un encargo, sin abrirle la cancelaci\u00f3n.",
  "r": "Opci\u00f3n del a\u00f1o \u00ab\u00bfQui\u00e9n puede suspender y reanudar un encargo?\u00bb (por validar con la firma): solo el socio o su suplente, de entrada; tambi\u00e9n el gerente. Cancelar (RN-PT-102) y deshacer (RN-PT-103) son siempre del socio o su suplente.",
  "s": "El sistema lee la opci\u00f3n del a\u00f1o del encargo: con \u00abTambi\u00e9n el gerente\u00bb le muestra Suspender y Reanudar y acepta su decisi\u00f3n; Cancelar encargo y Deshacer cancelaci\u00f3n no se le muestran y su petici\u00f3n se rechaza."
 },
 "PA-30": {
  "p": {
   "1": "El AG 2025 est\u00e1 reabierto: solo as\u00ed se cambia una opci\u00f3n de un a\u00f1o ya aprobado.",
   "10": "La ventana lo advierte antes de decidir: el expediente se conserva, pero no se puede deshacer.",
   "11": "El encargo queda Cancelado; la nota no ofrece fecha para deshacer y el bot\u00f3n Deshacer cancelaci\u00f3n no aparece.",
   "12": "Aunque alguien lo pida sin el bot\u00f3n, el sistema lo rechaza y dice c\u00f3mo seguir: con un encargo nuevo.",
   "2": "De entrada son 30 d\u00edas. Con 0, una cancelaci\u00f3n no se deshace.",
   "3": "La fuente del cambio es obligatoria: un par\u00e1metro aprobado solo se cambia con su soporte.",
   "4": "Antes de aprobar se ve la lista de impacto: qu\u00e9 encargos del a\u00f1o se ven afectados.",
   "8": "La socia aprueba y el cambio empieza a regir para los encargos del AG 2025.",
   "9": "La socia abre el encargo: Cancelar encargo sigue disponible."
  },
  "q": "Que la firma decida, por a\u00f1o, cu\u00e1ntos d\u00edas hay para deshacer una cancelaci\u00f3n, o que no se pueda deshacer.",
  "r": "Opci\u00f3n del a\u00f1o \u00abD\u00edas para deshacer una cancelaci\u00f3n\u00bb (por validar con la firma): 30 de entrada; 0 significa que no se deshace (RN-PT-103).",
  "s": "El sistema lee los d\u00edas del a\u00f1o del encargo: con 0 lo avisa en la ventana de cancelar, no calcula fecha para deshacer, no muestra el bot\u00f3n y rechaza la petici\u00f3n."
 },
 "PA-31": {
  "p": {
   "1": "El AG 2025 est\u00e1 reabierto: solo as\u00ed se cambia una opci\u00f3n de un a\u00f1o ya aprobado.",
   "10": "El gerente tiene el bot\u00f3n encendido: todav\u00eda no ha enviado ninguno.",
   "11": "Enviado el primero, el bot\u00f3n se apaga y la nota dice desde qu\u00e9 fecha se puede enviar otro: as\u00ed el cliente no recibe el mismo aviso varias veces seguidas.",
   "12": "Se adelantan los 3 d\u00edas de la espera.",
   "14": "Cumplida la espera, el bot\u00f3n vuelve a encenderse.",
   "15": "Sale el segundo recordatorio y la espera empieza de nuevo.",
   "2": "De entrada es 0: sin espera entre un recordatorio y el siguiente.",
   "3": "La fuente del cambio es obligatoria: un par\u00e1metro aprobado solo se cambia con su soporte.",
   "4": "Antes de aprobar se ve la lista de impacto: qu\u00e9 encargos del a\u00f1o se ven afectados.",
   "8": "La socia aprueba y el cambio empieza a regir para los encargos del AG 2025."
  },
  "q": "Que la firma decida, por a\u00f1o, cu\u00e1nto debe esperar entre un recordatorio manual al cliente y el siguiente.",
  "r": "Opci\u00f3n del a\u00f1o \u00abD\u00edas entre recordatorios manuales al cliente\u00bb (por validar con la firma): 0 de entrada, sin espera.",
  "s": "El sistema guarda la fecha de cada recordatorio; mientras no pasen los d\u00edas del a\u00f1o, apaga el bot\u00f3n y dice desde cu\u00e1ndo se puede enviar el siguiente."
 },
 "PA-32": {
  "p": {
   "1": "El AG 2025 est\u00e1 reabierto: solo as\u00ed se cambia una opci\u00f3n de un a\u00f1o ya aprobado.",
   "11": "El enlace nace con las horas del a\u00f1o del encargo y la bit\u00e1cora lo dice.",
   "12": "Pasa un d\u00eda: mucho m\u00e1s que las 2 horas.",
   "17": "La p\u00e1gina dice que venci\u00f3 y cu\u00e1nto val\u00eda, y manda a pedir uno nuevo al gerente: no aprueba nada.",
   "2": "De entrada el enlace vale 24 horas. La firma lo acorta a 2.",
   "3": "La fuente del cambio es obligatoria: un par\u00e1metro aprobado solo se cambia con su soporte.",
   "4": "Antes de aprobar se ve la lista de impacto: qu\u00e9 encargos del a\u00f1o se ven afectados.",
   "8": "La socia aprueba y el cambio empieza a regir para los encargos del AG 2025."
  },
  "q": "Que la firma decida, por a\u00f1o, cu\u00e1ntas horas vale el enlace para aprobar la emisi\u00f3n desde el celular.",
  "r": "Opci\u00f3n del a\u00f1o \u00abHoras que vale el enlace para aprobar la emisi\u00f3n desde el celular\u00bb (por validar con la firma): 24 de entrada. El sistema real todav\u00eda no tiene la aprobaci\u00f3n desde el celular.",
  "s": "El sistema guarda en el enlace las horas del a\u00f1o del encargo y hasta cu\u00e1ndo vale; al abrirlo compara con la fecha y la hora actuales y, si pas\u00f3, lo anula y deja el intento en la bit\u00e1cora."
 }
};
