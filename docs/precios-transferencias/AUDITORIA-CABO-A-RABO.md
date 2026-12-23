# Auditoria de cabo a rabo: manual, simulacion y requerimiento (Precios de Transferencia)

Fecha: 2026-12-21. Version auditada: maqueta v5 (commit 9327e037), la misma que esta
publicada en la empresa de pruebas.

Nota del 2026-12-22: la publicada ya es la v6, con las correcciones de la seccion 10.

Alcance: la maqueta (`maqueta/`), el manual y su simulador de pasos (`manual/`), los 174
casos automaticos, la temporada t1 (124 pasos) y las 16 historias (220 pasos), contra el
requerimiento del vault (Capa 12, notas 02 a 22 y Marco Legal) y contra fuentes publicas
de la norma.

Tres preguntas:

- **H1**: donde el manual no es la simulacion (el texto afirma algo que la pantalla no hace).
- **H2**: donde la simulacion inventa una solucion que no corresponde al proposito o a la
  realidad del sistema (o a la norma).
- **H3**: donde el conjunto se contradice a si mismo.

Severidad: **A** engana a quien decide o contradice el requerimiento o la norma; **B**
incoherencia que confunde; **C** menor.

**Esta auditoria no corrige nada.** Es el inventario de huecos para decidir que se
arregla. No se modifico la maqueta, el manual ni el vault.

> Actualizacion 2026-12-22: ya se corrigieron en la maqueta los pasos 2 a 7 del orden
> sugerido (temas 3.1 a 3.10 y 3.12 a 3.14), el informe maestro, el pais por pais y la
> biblioteca (S6-18 y S6-19), el tema 3.11 (calidad, estados y roles), los restos del
> manual con el analisis propio del prestamo (S6-06), los menores (severidad C y los B
> sueltos) y, en el ultimo bloque, el semaforo completo (S1-15: cuenta los pendientes
> vencidos del cliente). El manual se regenero con todo eso. El detalle esta en la
> seccion 10. De los 14 temas de la seccion 3 no queda ninguno abierto. Quedan las
> diferencias declaradas frente al requerimiento, lo que hay que validar con la firma y
> el vault.

## 1. Veredicto

1. **Lo aritmetico y lo normativo de base esta bien.** Vencimientos por digito del NIT,
   UVT 2024 a 2026, topes, tarifas del art. 260-11, rango intercuartil, digito de
   verificacion, lista de jurisdicciones 2025, aislamiento entre clientes y las compuertas
   C-ARR y C-EMI en el acto de aprobar coinciden con la norma y con el requerimiento.
2. **Fallan los controles.** Muchos parecen existir y se saltan: publicar despues de
   aprobado sin revalidar, quedar "Presentado" arrastrando una tarjeta, brecha libre sobre
   cualquier adjunto, formulario con solo encabezado aceptado, roles que no se validan.
3. **La simulacion inventa.** Dos compuertas cambiaron de significado; la firma "presenta
   ante la DIAN"; varias novedades se resuelven con un boton sin que nadie corrija nada;
   la sujecion se decide con datos que la firma teclea; la notificacion del pais por pais
   aparece tres meses tarde; la calculadora de sanciones da cifras que la norma no da.
4. **El manual afirma mas de lo que la pantalla hace.** "Las 15 reglas se chequean", "campo
   por campo", "exige cifra y RI", "solo lo observado", "vence en 24 horas", "72 casos
   cubiertos". Y la temporada completa transcurre en una manana de sabado.
5. **La auditoria del 2026-12-14 midio la forma** (un paso = una accion visible, cursor,
   actor) **y no el fondo**. Seis cosas que dio por buenas no lo estan (seccion 5).

**Conclusion**: la maqueta v5 sirve para mostrar el recorrido, pero no debe usarse como
especificacion para construir sin corregir antes, como minimo, los temas 3.1 a 3.9.

Volumen: 135 anotaciones de siete auditores (44 de severidad A); cruzando las que se
repiten entre dominios quedan mas de 100 huecos distintos, agrupados aqui en 14 temas.

## 2. Como se hizo

- Siete auditores en paralelo, solo lectura, cada uno con su dominio:
  1. Parametros, sujecion, vencimientos y sanciones.
  2. Formularios y portal del cliente.
  3. Matriz, declaracion (F120 / formato 1125) y analisis economico.
  4. Documento, calidad, compuertas, emision, presentacion, maestro y pais por pais.
  5. Operacion diaria, roles, novedades y atajos de la maqueta.
  6. Temporada, historias, "por que" y secciones generales del manual.
  7. Contraste de 59 afirmaciones legales contra fuentes publicas (normograma de la
     DIAN, Funcion Publica y prensa especializada).
- Los auditores 1 y 2 ejecutaron la logica de la maqueta sin navegador (los mismos .js,
  en el mismo orden) para confirmar comportamientos y recalcular cifras.
- Cada hallazgo trae evidencia de los dos lados: archivo y linea de la maqueta o del
  manual, y nota y linea del requerimiento o articulo de la norma.
- Quien firma este informe verifico en el codigo, uno por uno, los hallazgos A de los
  temas 3.1 a 3.14 antes de incluirlos.

Limites:

- No se uso navegador. Las rutas de 3.3 (publicar desactualizado) y de 3.13 (arrastrar a
  Presentado) estan trazadas en el codigo, no reproducidas en pantalla.
- Diez de las 48 novedades no se cruzaron paso a paso.
- Algunas cifras legales se contrastaron con fuente secundaria; las que no se pudieron
  confirmar estan en la seccion 7 y no cuentan como hueco.
- El festivo nuevo (Ley 2578 de 2026) es posterior a la lista de la maqueta y solo se
  confirmo en prensa.

## 3. Los huecos que cambian decisiones

Agrupados por tema. Entre parentesis van los ID del detalle (anexos de la carpeta
`auditoria-cabo-a-rabo/`). Todos fueron comprobados en el codigo por quien firma este
informe, ademas del auditor que los encontro.

### 3.1 Dos de las cuatro compuertas significan otra cosa (H2, A)

- **Requerimiento** (notas 09 y 10): C-AM = el socio decide si los insumos del grupo
  alcanzan para el informe maestro. C-EXT = socio o gerente autoriza que la IA consulte
  fuentes externas.
- **Maqueta** (`maqueta/js/ficha.js:22-23`): C-AM es "Matriz y sujecion" (matriz sin
  errores A) y C-EXT es "Analisis economico" (3 comparables con fuente y metodo
  justificado). Se calculan solas: nadie las aprueba. El minimo de 3 comparables no tiene
  fuente en el requerimiento ni en la norma.
- **Efecto**: se conservan los codigos y se cambia el contenido. Desaparecen los dos
  controles reales: el del informe maestro y el que pone limite a la IA. El manual repite
  la version de la maqueta en mas de 50 lugares.
- **Correccion**: devolver a C-AM y C-EXT su significado, con aprobador y registro, y dar
  otro nombre (sin codigo de compuerta) a los chequeos automaticos de matriz y analisis.
- ID: M-1, S3-03, S4-01, S4-20.

### 3.2 La firma "presenta ante la DIAN" y el acuse no prueba nada (H2 + H3, A)

- **Requerimiento**: presentar esta fuera de alcance; lo hace el cliente con su firma
  electronica y el carga el acuse (notas 09, 10, 14).
- **Maqueta**: boton "Presentar (simulado)" del lado de la firma, sin control de rol, que
  fabrica de un clic el acuse de las cuatro obligaciones (`maqueta/js/ficha.js:195-204`).
  Hay tres actores para el mismo acto: la socia (casos G03, G04, OP05), el gerente (paso
  final de los flujos, `maqueta/js/data.js:240`) y el cliente (CU-44 y la temporada).
- El acuse que fabrica ese boton tiene 8 digitos; la regla que se le aplica al cliente
  exige de 9 a 14 (`maqueta/js/doc.js:420`) y el manual la presenta como "longitud propia
  de los acuses de la DIAN", sin fuente.
- El camino del cliente acepta cualquier numero de 9 a 14 digitos: sin archivo, sin NIT,
  sin ano, sin formulario y sin fecha de presentacion. El caso NV-F03 afirma que "el
  sistema lee del acuse el NIT, el ano y el numero de formulario"; el codigo compara contra
  un acuse fijo y siempre rechaza.
- El encargo puede quedar "Presentado" sin que se haya publicado nada al cliente: los
  acuses solo piden que C-EMI este aprobada (`maqueta/js/forms.js:415`,
  `maqueta/js/prog.js:87`).
- **Correccion**: un solo camino (el cliente presenta y carga el soporte con fecha; la
  firma, si acaso, lo registra en su nombre con el soporte), exigir version publicada
  antes del acuse y ligar cada acuse a esa version. Quitar el boton y rehacer G03, G04 y
  OP05.
- ID: M-3, S1-08, S1-17, S3-16, S4-03, S4-04, S4-05.

### 3.3 Despues de aprobada la emision se puede publicar cualquier cosa (H2, A)

- `fPublicar` (`maqueta/js/doc.js:252-261`) solo revisa tres cosas: que sea el gerente,
  que C-EMI se haya aprobado alguna vez y que no haya version publicada.
- Ruta trazada: la socia aprueba; el documentador rechaza un comparable o cambia el
  metodo en la matriz; las secciones y el paquete quedan "Desactualizado"; el gerente
  publica la version 1 "inmutable". La compuerta se ve en rojo y aun asi deja publicar.
- "El paquete 1125" es una bandera de estado: no hay tabla de campos, editar una fila de
  la matriz no lo desactualiza y nada lo exige para emitir ni para presentar
  (`maqueta/js/ficha.js:207-214`).
- **Correccion**: publicar debe exigir la compuerta vigente y el paquete vigente; todo
  cambio de dato o hallazgo A posterior a la aprobacion devuelve C-EMI a Pendiente.
- ID: S4-02, S3-10.

### 3.4 El informe maestro y el pais por pais pasan sin control (H2, A)

- Ninguna compuerta mira el informe maestro ni el pais por pais
  (`maqueta/js/ficha.js:12-26`). Un encargo con el maestro en el alcance y los cinco
  bloques pendientes se aprueba, se publica y llega a "IM Presentada". El maestro no esta
  entre los archivos publicados.
- Aprobar un bloque del maestro convierte la marca `[[validacion: ...]]` en "(validado con
  su fuente)" sin que nadie valide (`maqueta/js/maestro.js:85`). En el informe local la
  misma maqueta lo impide.
- En el informe local, "Validar con fuente" acepta cualquier texto y llega precargado con
  "8 % segun los estados financieros" (`maqueta/js/doc.js:50-54`, `:205-207`). El manual
  dice que exige cifra y RI.
- **Correccion**: llevar el maestro (y el pais por pais cuando se presenta) a calidad, a
  C-EMI y a la publicacion; bloquear con marcas abiertas; pedir cifra y RI por separado y
  sin valor precargado.
- ID: S4-07, S4-08, S4-09.

### 3.5 La notificacion del pais por pais vence tres meses antes de lo que se muestra (H2, A)

- **Norma** (Res. 227 art. 1.6.4.5; Res. 5744 de 2024; nota 06): quien solo notifica lo
  hace en las casillas 37 a 44 del Formulario 120, es decir con la declaracion, en
  septiembre. Quien no declara, por correo en las mismas fechas de septiembre. El decimo
  dia habil de diciembre es solo para quien presenta el informe.
- **Maqueta**: muestra "vence 15/12/2026" y dispara el flujo el 15/11/2026 tambien en modo
  "Notifica" (`maqueta/js/wizard.js:99`, `maqueta/js/data.js:263-271`,
  `maqueta/js/ficha.js:69`). En la temporada el flujo nace 66 dias despues del F120 donde
  debia ir, y se pide un acuse propio que en el F120 no existe.
- Ademas: la regla de quien presenta, en el caso de matriz extranjera, omite la
  participacion conjunta del 20 % y las excepciones: la maqueta puede decir "Presenta" sin
  que haya obligacion (el hueco nace en la nota 04).
- Tension de alcance: la nota 14 deja el "informe pais por pais completo" fuera de alcance
  (solo notificacion y seguimiento) y la maqueta simula tabla por jurisdiccion,
  validaciones y XML (ola C). Hay que decidir cual de los dos manda.
- ID: S1-01, S4-06, S7-16, S7-10, S4-17, M-2.

### 3.6 La calculadora de sanciones da cifras que la norma no da (H2, A)

- **Base**: suma los intereses del prestamo y no el principal, contra el ET 260-11 par. 2
  (`maqueta/js/grids.js:21`, `maqueta/js/ficha.js:361`). En la temporada la pantalla
  muestra $ 2.900.000; con el principal serian $ 4.950.000.
- **Minimo**: aplica las 10 UVT y despues reduce al 50 %, y queda en 5 UVT
  (`maqueta/js/legal.js:197-198`). El art. 639 fija el minimo tambien para las reducidas.
- **Reduccion**: un interruptor unico del 50 % para cualquier conducta. Los literales A6 y
  B6 del 260-11 no cubren la extemporaneidad; el art. 640 depende de antecedentes y tiene
  tambien un 75 %. El manual dice "si se subsana antes" y "por aceptacion".
- **Otras bases**: A1 sobre todas las operaciones y no sobre las que documentan; B3 con
  un 20 % fijo "de ejemplo"; la tarifa de jurisdiccion no cooperante aplicada a toda la
  base si cualquier vinculado lo es.
- **Cobertura**: 4 conductas de las 13 de la nota 07, sin el +30 % ni el calculo separado
  de informe local y maestro; el manual no lo dice.
- ID: S1-02, S1-03, S1-05, S1-06, S7-29, S7-30.

### 3.7 La sujecion se decide con datos que nadie ha entregado (H2, A)

- Para crear el encargo el gerente teclea vinculados, operaciones, patrimonio e ingresos
  de cierre (`maqueta/js/wizard.js:144-147`). En el requerimiento el encargo se crea con
  entidad, ano y alcance, y la sujecion corre sobre la matriz validada del cliente.
- La "lectura" de la plantilla del cliente es un eco: el resumen se arma con lo que tecleo
  el gerente y confirmar no guarda ninguna operacion (`maqueta/js/forms.js:338-347`). El
  manual lo presenta como lectura del Excel (CU-16) y el cruce V3 compara el dato de la
  firma consigo mismo.
- Un prestamo sin principal cuenta 0 UVT y el asistente concluye "Solo declara" para un
  prestamo con Bahamas; 60 pasos despues, al escribir el principal (88.355 UVT), el tipo
  pasa a documentarse con el encargo ya activado y sin que la historia lo diga.
- El ano gravable 2024 usa la lista de 25 jurisdicciones del Decreto 1496 de 2024, que
  rige desde 2025; en 2024 habia 12 mas (Hong Kong y Mauricio entre ellas).
- Al enviar la matriz el sistema calcula solo el indicador de la parte analizada (MCG),
  antes de que alguien elija metodo o indicador (RN-PT-60 dice que lo decide una persona).
- ID: S2-03, S1-04, S1-10, S7-33, S2-14, S3-14.

### 3.8 Los controles del portal del cliente se saltan con un clic (H2, A)

- RN-PT-40 ("formulario vacio no se acepta") solo atrapa F2 y F3: "vacio" es avance 0 % y
  los campos prellenados cuentan como llenos (`maqueta/js/forms.js:186`, `:389`). Un F4
  con solo el encabezado se acepta y pasa C-ARR: es justo el criterio de aceptacion 3 del
  requerimiento, y el caso C10 lo "demuestra" con el F2.
- El cliente puede declarar "brecha" sobre cualquier adjunto, incluida la propia matriz,
  los estados financieros y la certificacion del 118-1; la brecha apaga la obligatoriedad
  y la firma no puede admitirla ni rechazarla (`maqueta/js/forms.js:165`, `:257`).
- La alerta de residuos le muestra al cliente el nombre de otro cliente de la firma
  (`maqueta/js/doc.js:293-296`), contra la reserva profesional que la regla protege.
- La firma invita a un "colaborador externo" a los 7 formularios del cliente; la
  invitacion es solo una linea de bitacora (`maqueta/js/forms.js:400-408`). En el
  requerimiento invita el administrador del cliente.
- El "doble factor" es un codigo al mismo correo de la invitacion, una sola vez y sin
  contrasena; el requerimiento pide TOTP o passkey.
- La semilla trae F2 y F3 "Aceptados" vacios con C-ARR aprobada en 5 encargos, y dos
  documentos dicen que eso se corrigio.
- ID: S2-01, S2-02, S2-04, S2-05, S2-06, S2-07.

### 3.9 El XML 1125 y sus "15 reglas" certifican contra si mismos (H2 + H1, A)

- **Tipo de documento invertido**: todo vinculado del exterior sale con documento 43 y la
  serie 444444001 aunque tenga ID tributario (`maqueta/js/doc.js:449`). El Instructivo y la
  nota 05 dicen 42 con ID y 43 solo sin identificacion. El caso OP03 ensena el ID real
  como error. El manual trae las dos versiones (CU-26 la correcta, CU-69 la invertida). La
  auditoria anterior lo "corrigio" al reves.
- **Estructura**: `<opvin>` en vez de `<item>`, `cosdedren` con el monto en vez de SI/NO,
  `globseg`, `tiprang` y `paranlz` con valores propios; el mismo rango y ajuste en todos
  los registros. El Anexo T6.3 ya esta en el vault y lo contradice. Sobre esa estructura
  el chequeo da "15 de 15 sin errores" y se ofrece para "un XML de otro sistema".
- **15 reglas R1125**: solo 7 pueden incumplir; 03, 13 y 14 dicen "Cumple" sin dato y 04,
  08 y 09 son "No aplica" fijo (`maqueta/js/reglas.js:395-416`). La 01 cita una "casilla
  89" que no existe (es la 64).
- **Cotejo informe local - declaracion**: compara metodo e indicador de una sola operacion
  (`maqueta/js/doc.js:109-116`); el manual dice "metodo, PLI, rango y montos" y "campo por
  campo".
- **Ajuste a la mediana**: siempre la formula de MCG sobre ventas y costos totales; el
  monto ($ 176.625.758) no cambia con el indicador digitado; el caso E05 describe otra
  formula; el tope de RN-PT-69 es solo texto.
- ID: S3-01, S3-02, S3-04, S3-05, S3-06, S3-09, S4-10.

### 3.10 Afirmaciones tecnicas falsas que el manual ensena como regla (H2, B)

- "No es el CUARTIL de Excel": el algoritmo del DUR da exactamente lo mismo que
  CUARTIL.INC (posiciones (n+3)/4 y (3n+1)/4, misma interpolacion); la que difiere es
  CUARTIL.EXC. El error nace en la nota 03 y en RN-PT-67.
- "Aporte de capital (tipo 61)": el 61 es un prestamo no reflejado en resultados; los
  aportes son 59 y 60 y si estan sujetos.
- "Certificacion del revisor fiscal (art. 118-1)": la norma pide certificacion de la
  entidad acreedora y no depende de pasar de 2 a 1.
- "DUR 1.2.2.5.3 (contenido del informe local)": ese articulo trata la remocion de la
  lista de jurisdicciones; el contenido esta en 1.2.2.2.1.1 a 1.2.2.2.1.5.
- "La IA solo sugiere el metodo (RN-PT-60)": la regla dice que la IA no decide y no habla
  de sugerencias; la "sugerencia" es un eco de lo que ya escribio el documentador.
- "Importar de la base" de comparables: la conexion a bases comerciales esta fuera de
  alcance; cada comparable es un porcentaje suelto, sin estados financieros por ano.
- Zona franca: el unico ejemplo del criterio 6 esta armado al reves.
- Formato 1125 del ano 2024 rotulado "v12": es version 13 desde la Res. 1210 de 2022.
- ID: S3-11, S1-12, S7-51, S4-12, S7-46, S3-13, S3-08, S1-11, S7-35.

### 3.11 Calidad, estados y roles recortados frente al requerimiento (H2 + H3, B)

- Hallazgos: severidad A a C (falta D), sin capas C1 a C6, solo Abierto y Cerrado (faltan
  Parcial y Aceptado con motivacion); cualquier usuario de la firma registra hallazgos.
- Aceptar y devolver formularios no revisa el rol: calidad y metodologia tambien aceptan.
- La biblioteca se publica sin la aprobacion del socio que pide RF-MET-08.
- El encargo tiene 7 columnas frente a los 11 estados del requerimiento: no existe
  "Entregado", que es el tramo donde corre el plazo legal del cliente.
- No existen los roles C-LEC, C-INV, T-ADM ni T-SOP.
- Las secciones del colaborador del cliente son por usuario y no por encargo: valen en los
  4 encargos del grupo.
- ID: M-4, M-5, S4-13, S4-14, S4-19, S2-10, S2-11.

### 3.12 Varias novedades "resuelven" el problema sin que nadie lo resuelva (H2, A)

- **NV-F01** (la DIAN rechaza el XML): el boton "Regenerar y reintentar" devuelve EXITOSO
  sin mirar la matriz; el paso "Ir a la celda" solo navega. Y es la firma la que
  "reenvia" el XML (`maqueta/js/novedades.js:769-791`).
- **NV-B05** (error en una declaracion ya presentada): queda "Corregida" con un boton de
  la firma, sin XML de reemplazo, sin C-EMI y sin sancion calculada
  (`maqueta/js/novedades.js:318-321`). El "por que" dice que si se calcula y se genera.
- **NV-B04 y NV-E05** (error en lo publicado): la version 2 se publica sin corregir nada
  y sin pasar por calidad; es la version 1 con otro numero.
- **NV-E03** (el cliente deja de estar obligado): los "EEFF corregidos" son dos cifras que
  teclea el gerente, sin archivo ni RI. Es la decision mas delicada del modulo.
- **NV-C03, C04, C10, G05** (archivos malos del cliente): los sube el gerente en un panel
  "Archivos recibidos del cliente". Es el canal de correo que el portal venia a eliminar,
  y el cliente nunca ve por que su archivo no entro.
- **NV-A02** (el cliente paga y se reanuda): se reanuda 5 meses despues, con declaracion
  e informes ya vencidos, y la historia termina en "vuelve a su etapa".
- **NV-C06** (matriz en dolares): convierte con una TRM fija de prueba que el "por que"
  llama "tasa aprobada con fuente y fecha"; la matriz no tiene moneda por operacion.
- **NV-A05 frente a IM05**: el mismo hecho (el maestro lo prepara la casa matriz) tiene
  dos tratamientos opuestos: en uno se cumple adjuntandolo y en el otro pasa a "No aplica".
- ID: S5-02, S5-03, S5-07, S5-13, S5-17, S5-16, S5-14, S3-15, S5-12, S4-18.

### 3.13 La segregacion de funciones vive en el guion, no en la pantalla (H1, A)

- Una docena de acciones sensibles no validan el rol: editar parametros, crear encargo,
  programaciones, registrar hallazgo, devolver tarjeta, "No aplica", aceptar o devolver
  formularios, cargar acuse. El "Auditor de pasos y roles: 0 fallas" usa una tabla aparte
  (`maqueta/js/sim.js:2364-2389`) que solo comprueba los casos, no la aplicacion.
- Arrastrando las tarjetas a "Presentado" el encargo queda Presentado y en verde sin
  publicacion ni acuses: la unica condicion es que C-EMI este aprobada
  (`maqueta/js/prog.js:87`, `:99-102`; `maqueta/js/legal.js:239`).
- "Solo la socia del encargo": el codigo acepta a cualquier socio para suspender,
  cancelar, revertir y aprobar el arranque; la suplencia solo cubre C-EMI.
- El enlace de aprobacion por celular "vence en 24 horas", pero el vencimiento nunca se
  comprueba; "Devolver con comentario" no avisa a nadie.
- Activar el encargo: el requerimiento dice socio o gerente; la maqueta solo socio y lo
  llama "practica de la firma".
- Al reasignar la documentacion se puede elegir al revisor de calidad o a la socia del
  mismo encargo (contra RN-PT-93).
- ID: S5-05, S5-04, S5-09, S5-10, S5-08, S5-19, S2-10.

### 3.14 La temporada "de punta a punta" no es el ano de un encargo (H2 + H1, A)

- Todo lo que ocurre despues del paso 23 pasa el sabado 25/07/2026, entre las 08:00 y
  las 12:52: seis formularios, revision, analisis, documento, hallazgo, emision,
  publicacion, presentacion ante la DIAN y cuatro acuses. El propio manual, en "El ano de
  un encargo", lo reparte de marzo a septiembre. Los recordatorios 7/3/1 y el hito de RUT
  e IFE nunca llegan a ocurrir.
- El encargo nace despues de las fechas de disparo de sus propios flujos, y el worker de
  "10 dias" no dispara nada suyo.
- El informe maestro queda "Presentado" sin haberse elaborado ni publicado: ningun paso
  abre la pestana y el cliente carga su acuse.
- El organigrama que el cliente declaro inexistente (brecha) aparece nueve minutos despues
  de aprobado el arranque, "por correo", y lo sube la firma.
- El prestamo tiene dos prestamistas: uno en el F4 y otro (Bahamas) en la matriz. El
  gerente acepta los dos formularios y acepta la matriz con un error A (prestamo sin
  principal). La operacion de mayor riesgo sale en el informe con un metodo (PC) que el
  F-C3 del encargo declara descartado.
- El resultado queda fuera del rango con un ajuste de $ 126 millones y nadie lo decide ni
  se lo dice al cliente; la cifra baja $ 40 millones por dos rechazos de comparables
  hechos por quien redacta.
- Historia h10: la socia llena el F-C3 y enseguida aprueba la emision (la auditoria
  anterior declaro corregido ese defecto en el caso G02).
- Historia h11: el reloj va y vuelve (15/07, 25/07, 15/07, 24/08, 15/07), el encargo
  recien presentado reaparece sin presentar y tres conteos del texto no son los de la
  pantalla.
- Reglas citadas con el numero equivocado (RN-PT-85 por 82; RN-PT-40, 15, 73, 31 y 97); la
  tabla de reglas del manual trae 21 de las 71 y el glosario dice "estan todas".
- El manual marca los 72 casos de uso como "Cubierto"; 14 etapas o entregables de la nota
  10 no los recorre de verdad ninguna simulacion (anexo 6, seccion 5).
- El recuadro "Por que el sistema hace esto" de CU-10, CU-11, CU-23 y CU-62 es de otro
  caso: el generador toma el primer caso automatico ligado, no el que lo demuestra.
- ID: S6-01 a S6-22, S2-13, S3-17.

## 4. Tabla completa de hallazgos

Una linea por hallazgo. La evidencia (archivo y linea de los dos lados), el porque y la
correccion sugerida de cada uno estan en el anexo de su dominio, carpeta
`auditoria-cabo-a-rabo/`. Los que se repiten entre dominios se dejaron: cada auditor los
vio desde su lado.

### Verificacion propia (transversal) (5: 2 A, 2 B, 1 C)

| ID | Clase | Sev. | Hallazgo |
|---|---|---|---|
| M-1 | H2 | A | C-AM y C-EXT redefinidas y sin aprobador (verificacion propia) |
| M-2 | H2 | B | Pais por pais completo simulado aunque la nota 14 lo deja fuera de alcance |
| M-3 | H2+H3 | A | Presentacion por la firma con acuse fabricado de 8 digitos |
| M-4 | H2 | B | Modelo de calidad recortado frente al requerimiento |
| M-5 | H3 | C | HDC "consolidada" (es Canonica), estados sobrantes de otra maqueta, roles ausentes |

### Parametros, sujecion, vencimientos y sanciones (18: 4 A, 8 B, 6 C)

Detalle: `auditoria-cabo-a-rabo/detalle-1-sujecion-plazos-sanciones.md`

| ID | Clase | Sev. | Hallazgo |
|---|---|---|---|
| S1-01 | H2+H3 | A | La notificacion del pais por pais se fecha y se programa contra diciembre; la norma la pone en septiembre |
| S1-02 | H2 | A | La base de la sancion suma los intereses del prestamo, no el principal |
| S1-03 | H2+H1 | A | La reduccion del 50 % se aplica despues del minimo (queda bajo 10 UVT) y el manual le inventa la causa |
| S1-04 | H2 | A | Un prestamo sin principal cuenta 0 UVT sin aviso: el asistente concluye "Solo declara" para un prestamo con JNC que si se documenta |
| S1-05 | H2 | B | Bases de A1, B3 y correccion del IL no son las de la norma |
| S1-06 | H1+H2 | B | La calculadora cubre 4 de las conductas y omite el +30 % y el calculo por obligacion que la nota 07 pide |
| S1-07 | H2+H3 | B | Umbral del pais por pais: se compara el ingreso del ano del encargo y con su UVT; la norma dice ano inmediatamente anterior |
| S1-08 | H3+H2 | B | Quien presenta ante la DIAN: cuatro versiones, y un boton de la firma que fabrica el acuse |
| S1-09 | H1+H3 | B | "Toda cifra legal es parametro con fuente": seis constantes no se ven ni se editan, y una tarifa cambia sin fuente nueva |
| S1-10 | H2 | B | El alta exige patrimonio e ingresos de cierre tecleados por el gerente, sin origen ni marca de preliminar (y para un ano que no ha cerrado) |
| S1-11 | H2+H3 | B | Caso de zona franca armado al reves |
| S1-12 | H1+H3 | B | El manual llama "aporte de capital" al tipo 61; en la maqueta y en la norma el 61 es un prestamo no reflejado en resultados |
| S1-13 | H3 | C | IL cuando la DI nace solo por JNC: la maqueta no exige tamano; el arbol de la nota 02 si |
| S1-14 | H3 | C | Tres articulos distintos para los mismos topes (260-2, 260-5, 260-9) |
| S1-15 | H1 | C | El manual dice que el semaforo usa "pendientes vencidos"; el codigo no |
| S1-16 | H1 | C | Grilla: "null.o habil" en la correccion y "vencido 309 d" en un encargo Presentado |
| S1-17 | H2 | C | "Un acuse de la DIAN tiene de 9 a 14 digitos" se presenta como hecho; no tiene fuente |
| S1-18 | H3 | C | Menores: "F1-F4", tabla del calendario fija en AG 2025, segregacion que solo mira al ultimo editor |

### Formularios y portal del cliente (15: 5 A, 9 B, 1 C)

Detalle: `auditoria-cabo-a-rabo/detalle-2-formularios-portal.md`

| ID | Clase | Sev. | Hallazgo |
|---|---|---|---|
| S2-01 | H2 | A | RN-PT-40 ("formulario vacio no se acepta") solo funciona con F2 y F3: un F4 con solo el encabezado se acepta y pasa C-ARR |
| S2-02 | H2 | A | El cliente puede declarar "brecha" sobre cualquier adjunto, incluida la propia matriz, los EEFF firmados y las pruebas que la maqueta dice exigir |
| S2-03 | H2 | A | Origen del dato invertido: la firma teclea vinculados y operaciones al crear el encargo; la "lectura" de la plantilla del cliente repite esos datos y no guarda nada |
| S2-04 | H2 | A | La alerta RN-PT-44 le muestra al cliente el nombre de otro cliente de la firma |
| S2-05 | H2 | A | La firma invita a un "colaborador externo" a ver los 7 formularios del cliente; la invitacion no queda en ninguna parte ni se hace cumplir |
| S2-06 | H3 | B | La semilla trae F2 y F3 "Aceptados" vacios (0 %) con C-ARR aprobada en 6 encargos; la documentacion afirma lo contrario |
| S2-07 | H2 | B | El "doble factor" es un codigo que llega al mismo correo de la invitacion, una sola vez y sin contrasena |
| S2-08 | H1 | B | "La socia ve la brecha al aprobar C-ARR": la aprobacion no muestra nada antes; la brecha tampoco tiene efecto aguas abajo |
| S2-09 | H1 | B | "La devolucion abre solo el campo observado": al devolver queda editable todo el formulario |
| S2-10 | H2 | B | Aceptar y devolver formularios no tiene control de rol: calidad y metodologia tambien aceptan |
| S2-11 | H2 | B | Las secciones del colaborador son por usuario y no por encargo: valen en los 4 encargos, incluido el de otra sociedad del grupo |
| S2-12 | H1 | B | CU-12 dice "un encargo visible"; la colaboradora ve 4 |
| S2-13 | H1 | B | Bloques "Por que el sistema hace esto" de CU-10 y CU-11 pegados de otro caso |
| S2-14 | H2 | B | Al enviar la MAT el sistema calcula solo el indicador de la parte analizada (MCG), sin que nadie haya elegido metodo ni indicador |
| S2-15 | H3 | C | Residuos: "los cuatro formularios", "F1-F4", quien registra la presentacion, externo con correo de la empresa, organigrama "por correo" |

### Matriz, declaracion (F120 / 1125) y analisis economico (17: 5 A, 11 B, 1 C)

Detalle: `auditoria-cabo-a-rabo/detalle-3-matriz-1125-analisis.md`

| ID | Clase | Sev. | Hallazgo |
|---|---|---|---|
| S3-01 | H2+H3 | A | El tipo de documento del vinculado del exterior esta invertido: el XML nunca usa el 42 y el chequeo castiga el ID tributario real |
| S3-02 | H2 | A | El XML 1125 contradice el Anexo T6.3 que ya esta en el vault, y el chequeo "15 de 15 sin errores" valida contra la estructura inventada |
| S3-03 | H2 | A | Las compuertas C-AM y C-EXT significan otra cosa que en el requerimiento; desaparece la autorizacion de consultas externas |
| S3-04 | H1 | A | "Las 15 reglas R1125 se chequean": solo 7 pueden incumplir; 8 son constantes y 3 dicen "Cumple" sin dato |
| S3-05 | H2 | B | R1125-01 cita una casilla que no existe ("89") y exige un dato que la maqueta no permite capturar; R1125-09 rotula mal `vaco` |
| S3-06 | H2+H1 | A | El ajuste a la mediana usa siempre la formula de MCG sobre los totales de la compania, no depende del indicador digitado y el caso E05 describe otra formula |
| S3-07 | H2 | B | Un solo analisis por encargo: parte analizada fija "Compania colombiana", columna fija "MCG %" y los mismos 10 comparables para cualquier metodo |
| S3-08 | H2 | B | "Importar de la base": la maqueta aparenta una conexion a bases de comparables que el requerimiento deja fuera de alcance; cada comparable es un numero sin estados financieros |
| S3-09 | H1+H2 | B | El cotejo informe local-declaracion solo compara metodo y PLI de una operacion; el manual dice "metodo, PLI, rango y montos" y "campo por campo" |
| S3-10 | H1+H2 | B | "El paquete" es una bandera de estado: no hay tabla de campos del 1125, editar la matriz no lo desactualiza y nadie lo exige para emitir o presentar |
| S3-11 | H2 | B | "No es el CUARTIL de Excel" es falso: el algoritmo del DUR da exactamente lo mismo que CUARTIL / CUARTIL.INC |
| S3-12 | H2 | B | Catalogos recortados: faltan MB2 y Otros en indicadores, 44 de 63 tipos de operacion dan "invalido", y CA se siembra con MCG |
| S3-13 | H2 | B | "La IA solo sugiere el metodo" se atribuye a RN-PT-60, que dice lo contrario; la sugerencia es un eco de la matriz |
| S3-14 | H2 | B | El indicador de la parte analizada es un campo libre que se desacopla de las cifras de la hoja 10 |
| S3-15 | H2 | B | Moneda: la matriz no tiene moneda por operacion; la unica conversion es una TRM anual fija de prueba y una heuristica "x1.000 = USD" |
| S3-16 | H2+H3 | B | "Presentar (simulado)": la socia genera acuses de las cuatro obligaciones con un clic, sin paquete; en el requerimiento presenta y carga el acuse el cliente |
| S3-17 | H1 | C | Textos del manual que no corresponden a lo que hace el codigo (pais y ciudad validados, documento 31 chequeado, bloques "por que" de otro caso) |

### Documento, calidad, compuertas, emision, maestro y pais por pais (23: 10 A, 10 B, 3 C)

Detalle: `auditoria-cabo-a-rabo/detalle-4-documento-calidad-emision.md`

| ID | Clase | Sev. | Hallazgo |
|---|---|---|---|
| S4-01 | H2 | A | C-AM y C-EXT cambiaron de significado y nadie las aprueba |
| S4-02 | H2 | A | Publicar no revalida nada: se publica con el documento desactualizado o con un hallazgo A abierto |
| S4-03 | H2+H3 | A | La firma "presenta ante la DIAN" con un boton y el sistema fabrica los acuses; tres actores distintos para el mismo acto |
| S4-04 | H2 | A | El encargo llega a "Presentado" sin que se haya publicado nada al cliente |
| S4-05 | H2+H3 | A | Acuse: regla de 9 a 14 digitos sin fuente, la propia maqueta genera acuses de 8, y el "acuse valido" no se valida |
| S4-06 | H2 | A | La notificacion del pais por pais se programa con el plazo del informe (diciembre), no con el suyo (septiembre) |
| S4-07 | H2 | A | El informe maestro y el pais por pais quedan fuera de la calidad, de C-EMI y de la publicacion |
| S4-08 | H2 | A | Aprobar un bloque del informe maestro "valida" sola la cifra marcada |
| S4-09 | H1+H2 | A | "Validar con fuente" no exige cifra ni RI y trae precargado un "8 %" fijo |
| S4-10 | H1 | A | El cotejo AL-DI solo compara metodo e indicador de una operacion; el manual dice metodo, PLI, rango y montos |
| S4-11 | H2+H3 | B | Cobertura legal nominal: 30 numerales "cubiertos" por un mapa fijo a 11 nodos de una o dos frases |
| S4-12 | H3 | B | Articulo citado que no existe en el marco legal: "DUR 1.2.2.5.3" |
| S4-13 | H2 | B | La biblioteca se publica sin la aprobacion del socio que pide el requerimiento |
| S4-14 | H2+H1 | B | Modelo de calidad recortado: sin severidad D, sin capas, sin "aceptacion motivada"; cualquiera registra hallazgos |
| S4-15 | H1 | B | El detector de residuos busca menos de lo que el manual dice |
| S4-16 | H2 | B | IM-2: los productos del grupo "se traen de la MAT", que no tiene ventas por producto |
| S4-17 | H2+H3 | B | Pais por pais: la regla del num. 3 omite la participacion del 20 % y un "por que" atribuye el umbral a otra norma |
| S4-18 | H2 | B | "Un solo informe maestro del grupo: lo presenta el grupo" sugiere que la entidad colombiana no presenta |
| S4-19 | H3 | B | Estados del encargo y de la obligacion distintos de la nota 10; la auditoria previa dice que se usan |
| S4-20 | H3 | B | La auditoria previa lista "5 compuertas" y dos de ellas son roles del cliente |
| S4-21 | H3 | C | Semilla de FARMA DEMOSTRATIVA: fechas futuras, estado y jurisdicciones que no casan |
| S4-22 | H3+H1 | C | Traduccion oficial: articulo citado y "queda en el calendario" |
| S4-23 | H3 | C | La historia de temporada cita RN-PT-85 donde la regla es RN-PT-82 |

### Operacion, roles, novedades y atajos (21: 6 A, 13 B, 2 C)

Detalle: `auditoria-cabo-a-rabo/detalle-5-operacion-roles-novedades.md`

| ID | Clase | Sev. | Hallazgo |
|---|---|---|---|
| S5-01 | H2+H3 | A | La firma "presenta ante la DIAN" con un boton y la maqueta fabrica los acuses; la via real (el cliente carga el acuse) no mide si fue en plazo |
| S5-02 | H2+H3 | A | NV-F01: "Regenerar y reintentar" devuelve EXITOSO sin que nadie corrija nada, y es la firma la que "reenvia" el XML |
| S5-03 | H2+H1 | A | NV-B05: una DI ya presentada queda "Corregida" con un boton de la firma, sin XML de reemplazo, sin C-EMI y sin sancion calculada |
| S5-04 | H1+H3 | A | Arrastrando las tarjetas a la columna "Presentado" el encargo queda Presentado y en verde sin publicacion ni acuses |
| S5-05 | H1 | A | La segregacion se cumple en el guion, no en la pantalla: una docena de acciones sensibles no validan rol |
| S5-06 | H2 | A | Las compuertas C-AM y C-EXT significan otra cosa que en el requerimiento y nadie las aprueba |
| S5-07 | H1 | B | NV-B04 (y NV-E05): la version 2 se publica sin corregir nada y sin pasar por calidad |
| S5-08 | H3+H2 | B | Activar el encargo: el requerimiento dice socio o gerente; la maqueta solo socio y lo presenta como practica de la firma |
| S5-09 | H1 | B | "Solo la socia del encargo": el codigo acepta a cualquier socio, y la suplencia solo cubre C-EMI |
| S5-10 | H1 | B | El enlace de aprobacion por celular "vence en 24 horas" pero nunca se comprueba; "Devolver con comentario" no avisa a nadie |
| S5-11 | H1+H2 | B | Los "dias de anticipacion" de los flujos se apoyan en RN-PT-24, que habla de otra cosa; los valores por defecto no salen del requerimiento |
| S5-12 | H3+H2 | B | El mismo hecho (el informe maestro lo prepara la casa matriz) tiene dos tratamientos opuestos |
| S5-13 | H2 | B | NV-E03: los "EEFF corregidos" son dos cifras que teclea el gerente |
| S5-14 | H1 | B | NV-C06: la TRM "aprobada con fuente y fecha" no existe en Parametros del ano |
| S5-15 | H1+H3 | B | NV-D07: el manual dice que el sistema cierra la sesion a los 40 minutos; el requerimiento dice 15 |
| S5-16 | H2+H3 | B | NV-A02: el encargo se reanuda cinco meses despues, con DI, IL e IM ya vencidos, y la historia no lo muestra |
| S5-17 | H2 | B | Las cargas del cliente las hace el gerente ("Archivos recibidos del cliente") |
| S5-18 | H2 | B | El informe pais por pais completo se muestra como parte de la ola 7; la nota 14 lo deja fuera de alcance |
| S5-19 | H2 | B | NV-D03 permite reasignar la documentacion al revisor de calidad o al socio del mismo encargo; NV-D06 depende de un usuario con un solo rol |
| S5-20 | H2 | C | Mecanismos de simulacion dentro de la ficha, fuera de "Herramientas de la maqueta" |
| S5-21 | H1+H3 | C | Textos que no coinciden con la pantalla o con la regla citada |

### Temporada, historias y manual general (22: 8 A, 13 B, 1 C)

Detalle: `auditoria-cabo-a-rabo/detalle-6-temporada-historias-manual.md`

| ID | Clase | Sev. | Hallazgo |
|---|---|---|---|
| S6-01 | H2 | A | Toda la temporada despues del paso 23 ocurre un sabado, en menos de cinco horas |
| S6-02 | H2 | A | El informe maestro queda "Presentado" sin haberse elaborado ni publicado |
| S6-03 | H2/H3 | A | Pais por pais: una entidad que solo notifica tiene vencimiento, flujo y acuse propios, cargado cinco meses antes |
| S6-04 | H1/H2 | A | Las compuertas C-AM y C-EXT no son las de la nota 10 y nadie las aprueba; los "por que" afirman lo contrario |
| S6-05 | H2 | A | El organigrama que el cliente declaro inexistente aparece "por correo" y lo sube la firma |
| S6-06 | H2/H3 | A | El prestamo: prestamista distinto en el F4 y en la matriz, sujecion que cambia sin decirlo y operacion que nadie analiza |
| S6-07 | H2 | A | h10: la socia llena el F-C3 del encargo y enseguida aprueba la emision; el documento ya era Candidato sin F-C3 |
| S6-08 | H2/H3 | A | h11: el reloj retrocede, la cartera pierde el encargo recien presentado y el texto no coincide con la pantalla |
| S6-09 | H2 | B | El encargo nace despues de las fechas de disparo de la propia firma y el worker de "10 dias" no dispara nada suyo |
| S6-10 | H2 | B | El hallazgo A de calidad se evidencia con un soporte que no tiene que ver |
| S6-11 | H2 | B | El documento llega a Candidato dos veces con el paquete de la declaracion Desactualizado |
| S6-12 | H1 | B | Diez secciones "aprobadas una por una" que la bitacora no registra |
| S6-13 | H3 | B | "Cuatro formularios" en el texto, seis en la pantalla, "6 de 4" en el pulso |
| S6-14 | H1 | B | Reglas citadas con el numero equivocado, en pasos y en la tabla de reglas del manual |
| S6-15 | H1/H3 | B | h2: codigo de encargo, conteos, codigos de formulario, motivo de la sujecion y actor no coinciden con la pantalla |
| S6-16 | H2 | B | h5: el gerente cierra la observacion y acepta la MAT aunque el dato no cambio |
| S6-17 | H2 | B | h6: el estado inicial (MAT "Enviado" con un obligatorio vacio) no se puede alcanzar |
| S6-18 | H2 | B | Metodologia publica sola una version de la biblioteca; la nota 10 exige aprobacion del socio |
| S6-19 | H2/H3 | B | h15: informe maestro redactado y aprobado sin arranque, y una notificacion que contradice quien presenta |
| S6-20 | H2 | B | El resultado queda fuera del rango con un ajuste de $ 126 millones y nadie lo decide ni se lo dice al cliente |
| S6-21 | H1/H3 | B | Manual general: calendario, actores, severidades y lista por rol que no cuadran con el vault ni con la simulacion |
| S6-22 | H3 | C | Menores: "null.o habil", orden de la bitacora, F5 "enviado", narraciones duplicadas, README desfasado |

### Contraste legal con fuentes publicas (solo los errores) (14: 4 A, 5 B, 5 C)

Detalle: `auditoria-cabo-a-rabo/detalle-7-contraste-legal.md`

| ID | Clase | Sev. | Hallazgo |
|---|---|---|---|
| S7-16 | H2 | A | La notificacion del pais por pais vence en septiembre, no en diciembre |
| S7-10 | H2 | A | Pais por pais, matriz extranjera: falta el 20 %, cual entidad presenta y las excepciones |
| S7-33 | H2 | A | El ano 2024 usa la lista de jurisdicciones que rige desde 2025 (faltan 12) |
| S7-29 | H2 | A | La reduccion al 50 % se aplica despues del minimo y deja 5 UVT (ET 639) |
| S7-21 | H3 | B | Falta el festivo nuevo de julio (Ley 2578 de 2026): 13-jul-2026 y 12-jul-2027 |
| S7-35 | H2 | B | Formato 1125 del ano 2024 rotulado "v12"; es version 13 |
| S7-51 | H2 | B | Certificacion del 118-1: es de la entidad acreedora, no del revisor fiscal |
| S7-30 | H2 | B | Reduccion unica del 50 %: falta el 75 % del art. 640 y el limite de A6/B6 |
| S7-04 | H3 | B | UVT de sancion del ano 2026 repite la de 2026; debe ser la de 2027 |
| S7-17 | H3 | C | Traduccion del maestro: el plazo esta en el paragrafo del DUR 1.2.2.2.2.1 |
| S7-46 | H3 | C | DUR 1.2.2.5.3 no es el contenido del informe local |
| S7-40 | H3 | C | Naturaleza de la operacion: casilla 64, no 89 |
| S7-52 | H2 | C | Paises con convenio: sobra Emiratos y falta Republica Checa (probable) |
| S7-37 | H2 | C | Indicadores: faltan MB2 y Otros |

## 5. Lo que la auditoria anterior dio por bueno y no lo estaba

`AUDITORIA-SIMULACIONES.md` (2026-12-14 y actualizaciones) midio la forma de cada paso.
Estas afirmaciones suyas no se sostienen:

| Lo que dice | Lo que hay |
|---|---|
| "las 5 compuertas de la nota 10 (C-ADM, C-ARR, C-COL, C-EMI, C-EXT)" | Las compuertas son cuatro: C-ARR, C-AM, C-EXT y C-EMI. C-ADM y C-COL son roles del cliente. Por eso no se detecto el tema 3.1 |
| El tipo de documento del XML "se corrigio" | Quedo invertido: 43 con serie para todo extranjero, nunca 42 (tema 3.9) |
| "lo que la maqueta trae Enviado o Aceptado viene diligenciado (M.seedForms)" | F1, F2 y F3 siguen aceptados y vacios en 5 encargos, con C-ARR aprobada (S2-06) |
| "la socia llenaba el F-C3: ahora lo guarda el documentador" (caso G02) | Sigue igual en la historia h10 (S6-07) |
| "Auditor de pasos y roles: 0 fallas" | Usa una tabla aparte del simulador; la aplicacion no valida el rol en una docena de acciones (tema 3.13) |
| "los estados del Anexo B se usan en entregables, hallazgos y compuertas" | Hallazgos sin Parcial ni Aceptado con motivacion; obligacion sin Documentada ni Entregada; encargo sin Entregado (tema 3.11) |
| La temporada y las historias "no pasan por este auditor" (pendiente menor) | Alli estan 22 hallazgos, 8 de severidad A (tema 3.14) |

## 6. Huecos que nacen en el requerimiento (vault)

El vault es la fuente de verdad y no se toco. Estos puntos hay que resolverlos alli, porque
la maqueta solo los copio:

| Nota | Punto | Por que |
|---|---|---|
| 03 y 13 (RN-PT-67) | "No es el CUARTIL de Excel" | El algoritmo del DUR equivale a CUARTIL.INC; la que difiere es CUARTIL.EXC |
| 04 | Pais por pais, caso de matriz extranjera (num. 3) | Falta la participacion conjunta del 20 %, cual entidad presenta y las dos excepciones del DUR 1.2.2.2.3.3 |
| 04 | "Un solo informe maestro del grupo" | La frase no esta en el texto del DUR copiado en el Marco Legal; la obligacion de presentar sigue siendo de la entidad colombiana |
| 04 | Traduccion oficial en 20 dias habiles | El encabezado cita DUR 1.2.2.2.1.1; el plazo esta en el paragrafo del 1.2.2.2.2.1 |
| 02 frente a 13 | Tope por tipo de operacion | La nota 02 usa ">=" y exige tamano; la nota 13 y el DUR usan ">" ("no supere"); falta decidir si hay informe local cuando la declaracion nace solo por jurisdiccion no cooperante |
| 05 y 13 (RN-PT-31) | Vinculado sin identificacion fiscal | El Instructivo lo resuelve con documento 43 y la serie 444444001; RN-PT-31 lo bloquea. Una de las dos debe ceder |
| 06 | Conservacion de la documentacion | Cita el "par. 1" del 260-5; es el par. 2 |
| 10 | Quien acepta formularios y quien aprueba una seccion | Dice "Analista valida" y "En revision -> Aprobado" sin nombrar el rol |
| 11 | "formularios F1-F4" | Resto del catalogo anterior; hoy son F1 a F6 y MAT |
| 14 frente a la ola C | Informe pais por pais completo | La nota 14 lo deja fuera de alcance; la maqueta lo simula entero |
| 13 (RN-PT-24) | Recordatorios 7, 3 y 1 | No dice respecto de que fecha (vencimiento legal o plazo interno) |
| Parametros | Festivos 2026 y 2027 | Segun prensa, la Ley 2578 de 2026 creo un festivo en julio (13-jul-2026); no mueve septiembre ni diciembre. Verificar |
| Parametros | Jurisdicciones no cooperantes del ano 2024 | La lista de 25 rige desde 2025; para 2024 aplicaba la anterior, con 12 mas |

## 7. Decisiones que le tocan al dueno o a la firma

Sin estas respuestas no se puede corregir bien; ninguna es tecnica.

1. **Pais por pais completo**: dentro o fuera del alcance (nota 14 frente a la ola C).
2. **XML 1125**: si sigue fuera de alcance (decision D3), se retira el chequeo "15 de 15"
   y el uso "para un XML de otro sistema"; si entra, se alinea con el Anexo T6.3.
   *Decidido por el usuario el 2026-12-22: entra, alineado al anexo (ver seccion 10).*
3. **Sujecion inicial**: de donde sale el dato al crear el encargo. Propuesta: el alta
   pide solo entidad, ano y alcance contratado; la sujecion es "preliminar" hasta que
   llegan la matriz y los estados financieros del cliente.
4. **Brecha**: quien la declara y quien la admite; que anexos nunca la admiten.
5. **Roles**: quien acepta formularios, quien aprueba una seccion del informe, quien activa
   el encargo (socio o gerente), si la biblioteca necesita al socio.
6. **Vinculado sin identificacion fiscal**: se bloquea o se admite con la serie.
   *Resuelto de forma provisional el 2026-12-22 (decision propia, revisable): se admite
   con la serie solo si el gerente o la socia lo declaran con motivo.*
7. **Acuse**: que soporte se pide (PDF, numero, fecha) y que se valida. El "9 a 14
   digitos" no tiene fuente.
8. **Ajuste a la mediana**: que un experto de la firma valide la formula por indicador y
   el tratamiento del resultado por encima del rango, antes de mostrar una cifra como "la
   casilla 86". *Decidido por el usuario el 2026-12-22: propuesta por indicador que una
   persona confirma; la validacion del asesor sigue pendiente.* *Y el mismo dia, en el
   bloque de la temporada: la socia ve la cifra del ajuste al aprobar la emision y el
   cliente la ve en su portal junto a los entregables, nunca por correo. Es una propuesta
   de la maqueta: falta validarla con la firma.*
9. **Moneda**: tasa de conversion para el 1125 (fecha de la operacion, promedio o cierre).
10. **UVT**: con cual se convierte el umbral del pais por pais y con cual se liquida la
    sancion (el requerimiento ya lo tenia abierto como V-06).
11. **Modo "Mi empresa"**: quien hace de socio, de calidad y de cliente cuando la empresa
    se gestiona sola.
12. **Requerimiento de la DIAN (NV-F04)**: plazo y tarifa segun el tipo de acto; el caso
    mezcla requerimiento ordinario y especial. Confirmar con el asesor.

## 8. Revisado y sin hueco

Lo que se comprobo y esta bien (el detalle, con cifras recalculadas, va en cada anexo):

- **Fechas**: vencimientos del 9 al 22 de septiembre de 2026 por digito del NIT; informe
  local y maestro el mismo dia que la declaracion; pais por pais (quien presenta) el
  15/12/2026; traduccion del maestro a 20 dias habiles bien contada; festivos 2025 a 2027
  correctos salvo el nuevo de julio.
- **Cifras**: UVT 47.065, 49.799 y 52.374; topes de 100.000, 61.000, 45.000 y 10.000 UVT;
  umbral de 81.000.000 UVT; tarifas y topes del art. 260-11 que usa la calculadora; digito
  de verificacion.
- **Rango**: 4,30 / 7,15 / 9,45 con 10 comparables y mediana 6,80 con 9; el algoritmo es
  el literal del DUR 1.2.2.2.4.5.
- **Totales del F120** (casillas 27 a 33) de los encargos de ejemplo.
- **C-ARR**: solo el socio y con todos los formularios que aplican aceptados.
- **C-EMI en el acto de aprobar**: solo el socio del encargo o su suplente vigente, nunca
  el documentador; bloquea con hallazgo A abierto, residuos o documento fuera de
  Candidato. Un hallazgo A registrado a mano despues la revoca.
- **Hallazgos**: evidencia RI obligatoria; solo calidad cierra, y no sobre su propio
  trabajo.
- **Documento local**: no se redacta sin insumo, no se aprueba con marcas, la version
  publicada no se sobrescribe y solo el gerente publica.
- **Portal del cliente**: aislamiento (403 con registro), invitacion de 72 horas,
  autorizacion de datos, declaracion de veracidad, enlaces de 15 minutos, ciclo de la
  observacion.
- **Parametros**: quien edito no aprueba; la reapertura exige fuente, impacto y socia.
- **Suspender, cancelar, reanudar, worker caido e idempotencia**: coherentes.
- **Herramientas de la maqueta** (reloj, cambio de usuario, simulador): rotuladas como
  "no son producto", como pide la nota 11.
- **Rotulos de simulacion**: IA, XML "ilustrativo", correos y huella estan dichos en
  pantalla y en el manual.
- **Coherencia de la temporada**: identidad del encargo y cifras cuadran entre pasos; el
  actor declarado coincide con la captura en todos los pasos salvo tres.

## 9. Orden sugerido de correccion

Hecho hasta ahora: los pasos 2, 3, 4, 5, 6 y 7; de lo que el 7 dejo pendiente, el
informe maestro, el pais por pais y la biblioteca; el tema 3.11 (calidad, estados y
roles); los restos del manual con el analisis propio del prestamo; los menores; y el
semaforo completo (ver seccion 10). Lo demas sigue siendo la propuesta.

1. **Decidir** los 12 puntos de la seccion 7 (una conversacion con la firma).
2. **Controles que protegen la emision** (temas 3.1 a 3.4 y 3.13): compuertas con su
   significado, publicar revalida, un solo camino para los acuses, maestro dentro de
   calidad y C-EMI, validacion de rol en la aplicacion.
3. **Norma** (temas 3.5 a 3.7 y 3.10): notificacion del pais por pais, sanciones, sujecion
   y origen del dato, lista de jurisdicciones 2024, textos tecnicos falsos.
4. **Portal del cliente** (tema 3.8): formulario vacio, brecha, reserva, invitaciones,
   doble factor, semilla.
5. **Declaracion y analisis** (tema 3.9): tipo de documento, reglas R1125, cotejo, ajuste;
   el XML segun la decision 2.
6. **Novedades** (tema 3.12): que cada una muestre a alguien corrigiendo, con el actor
   que corresponde.
7. **Temporada y manual** (tema 3.14): reloj entre etapas, maestro dentro del recorrido,
   historias h2, h5, h6, h10, h11 y h15, numeros de regla, recuadros "por que", cobertura
   honesta, README.
8. **Vault** (seccion 6), con autorizacion expresa: notas 03, 04, 02/13, 05/13, 06, 10,
   11 y 14.

Despues de corregir: volver a correr esta misma auditoria y recien entonces subir una
version nueva de la maqueta.

## 10. Estado de las correcciones

### 2026-12-22 - Paso 2: controles que protegen la emision (commit 04fce178)

Solo la maqueta y sus casos. El manual (capturas, temporada e historias) NO se ha
regenerado: lleva un aviso de vigencia arriba y se regenera al cerrar las correcciones.

| Tema | Que se corrigio en la maqueta | Casos que lo prueban |
|---|---|---|
| 3.1 Compuertas | C-AM: la socia del encargo decide si los insumos del grupo alcanzan para el informe maestro, con lista de insumos, nota y registro; RN-PT-33 la bloquea. C-EXT: el documentador o calidad piden la consulta externa con fuente y motivo; el socio o el gerente la autorizan o la rechazan; quien pide no decide; sin autorizacion la consulta a la base externa no corre. Los dos chequeos automaticos se llaman "Matriz validada" y "Analisis economico completo" y ya no usan codigo de compuerta. | CE01, CE02, CE03, CE04, S10, E03, E04, S20, NV-C07 |
| 3.2 Acuses | Se quito "Presentar (simulado)". Presenta el cliente; el acuse lo carga solo el cliente (o la propia empresa en modo autogestion) con archivo, numero y fecha, sobre una version publicada; se leen NIT, ano y formulario del archivo; el acuse queda en el expediente ligado a la version; la extemporaneidad se mide con la fecha del acuse. La columna Presentado solo se alcanza asi. | G03, G04, H08, NV-F03, NV-D05, OP05 |
| 3.3 Publicar revalida | Al aprobar se guarda la huella de lo aprobado (matriz, vinculados, analisis, documento, maestro, pais por pais, paquete). Cualquier cambio o faltante posterior devuelve C-EMI a Pendiente (RN-PT-105), con motivo en la bitacora y aviso a la socia. Publicar exige C-EMI vigente y el paquete 1125 al dia. | CE05, G02 |
| 3.4 Maestro y pais por pais | Entran en la lista de lo que C-EMI exige y en lo que se publica. Un bloque del maestro con marcas de validacion abiertas no se aprueba. "Validar con fuente" pide el dato y el soporte (RI) por separado, sin valor precargado. | G05, CE01, IM01, IM02, IM04 |
| 3.13 Roles | Una sola tabla de cargos (controles.js) que consulta el despachador de acciones: lo que no es del rol no corre, se avisa y queda en la bitacora. "Socia del encargo" = su socia o la suplente vigente. El enlace al celular vence de verdad a las 24 horas. "Devolver con comentario" deja aviso al gerente. Activar = socio o gerente. La reasignacion por retiro no puede caer en quien revisa la calidad o aprueba la emision del mismo encargo. | CE06, CE07, NV-D03 |

Resultado: 181 de 181 casos cumplen; auditor de pasos y roles sin observaciones.

Lo que NO cubre este bloque (sigue abierto):

- El acuse de una correccion lo sigue cargando la firma con un clic (hallazgo S5-03); va
  con el bloque de novedades (tema 3.12).
- La conexion real con bases de comparables esta fuera de alcance: la consulta externa
  sigue simulada; lo que se corrigio es quien la autoriza y que quede registro.
- Los 12 puntos de la seccion 7 siguen sin decidir.
- La maqueta publicada en la empresa de pruebas sigue siendo la v5 (sin estas correcciones).

### 2026-12-22 - Paso 3: norma (commit be588d27)

Solo la maqueta y sus casos; el manual sigue sin regenerar.

| Tema | Que se corrigio en la maqueta | Casos que lo prueban |
|---|---|---|
| 3.5 Pais por pais | Quien solo notifica lo hace dentro de la declaracion informativa (casillas 37 a 44 del F120), con su misma fecha de septiembre y sin acuse aparte: queda Notificada con el acuse de la DI. Quien no declara notifica por correo en su fecha de septiembre y carga la constancia del correo. El decimo dia habil de diciembre queda solo para quien presenta el informe; si la entidad cambia de notificar a presentar, la fecha y la programacion cambian y queda en la bitacora. El umbral se rotula "ano anterior". | NR01, NR02, NR03, H08, F02, B03, CB01 |
| 3.6 Sanciones | Base con el principal de los prestamos (ET 260-11 par. 2). El minimo de 10 UVT se aplica despues de la reduccion (ET 639). La reduccion ya no es un interruptor: en la extemporaneidad y en el no presentar solo cabe la del art. 640 (50 % o 75 %, segun antecedentes); la del 260-11 B6 solo en la omision. A1 sobre las operaciones que documentan. La omision se calcula sobre el valor omitido que se escribe (se quito el "20 % de ejemplo") y la tarifa de jurisdiccion no cooperante solo sobre esa parte. La pantalla dice que conductas no calcula. | NR04, NR05, NR06, G04, H10 |
| 3.7 Sujecion | Un prestamo sin principal deja la sujecion "Incompleta" en vez de "Solo se declara", y el asistente no deja crear el encargo sin ese dato. La sujecion se rotula "preliminar" hasta que el F1 y la matriz del cliente esten aceptados; al aceptar el F1 mandan el patrimonio y los ingresos del cliente y queda la diferencia en la bitacora. La plantilla del cliente guarda sus propias filas en la matriz y muestra las diferencias antes de confirmar. Si cambia que tipos se documentan, queda en la bitacora con aviso al gerente. El ano gravable 2024 usa la lista de 37 jurisdicciones (Hong Kong y Mauricio entre ellas); 2025, la de 25. | NR07, NR08, NR09, NR10, B02, C08 |
| 3.10 Textos | El cuartil del DUR da lo mismo que CUARTIL.INC (difiere de CUARTIL.EXC). Tipo 61 = prestamo no reflejado en resultados. Art. 118-1 = certificacion de la entidad acreedora. Contenido del informe local = DUR 1.2.2.2.1.1 a 1.2.2.2.1.5. La IA no decide el metodo y su "sugerencia" se rotula como revision de lo ya elegido. Zona franca: declarante en territorio aduanero nacional y vinculado en zona franca. Topes: art. 260-9. | S03, S16, N01, NV-G02 |

Resultado: 191 de 191 casos cumplen; auditor de pasos y roles sin observaciones.

Decisiones que tome para poder avanzar (confirmar con la firma; ninguna toca el vault):

- Punto 3 de la seccion 7 (sujecion inicial): se mantiene que el gerente digite cifras al
  crear el encargo, pero rotuladas como estimado y con la sujecion "preliminar" hasta
  tener el F1 y la matriz del cliente. No se quito el paso del asistente.
- Punto 10 (UVT del umbral del pais por pais): se dejo la conversion actual con la marca
  "[Verificar]"; solo se aclaro que el ingreso es del ano anterior.
- La notificacion se programa 45 dias antes de la declaracion (valor inicial editable).
- En el art. 118-1 la maqueta sigue exigiendo la certificacion cuando la relacion pasa de
  2 a 1, con la marca "[Verificar con asesor en que casos aplica]".

Lo que NO cubre este bloque (sigue abierto):

- Tema 3.5: la regla de quien presenta en el caso de matriz extranjera (participacion
  conjunta del 20 % y excepciones) solo quedo con una marca de verificar; y sigue sin
  decidir si el informe pais por pais completo entra al alcance (punto 1 de la seccion 7).
- Tema 3.6: no se agregaron las conductas que faltan (A2, A4, A5, B2, el 30 % adicional);
  se declara en pantalla que no se calculan. La UVT de la sancion del ano 2026 sigue
  siendo un valor provisional.
- Tema 3.7: el F1 del cliente sigue llegando con las cifras de la firma precargadas (va con
  el bloque del portal, tema 3.8); la formula del ajuste a la mediana y el tope de RN-PT-69
  van con el bloque de declaracion y analisis (tema 3.9, punto 8 de la seccion 7).
- Hallazgos menores del anexo 1 sin tocar: S1-09 (parametros que no se ven), S1-13, S1-15,
  S1-16 y S1-18.

### 2026-12-22 - Paso 4: portal del cliente (commit 6962dba8)

Solo la maqueta y sus casos; el manual sigue sin regenerar.

| Hallazgo | Que se corrigio en la maqueta | Casos que lo prueban |
|---|---|---|
| S2-01 RN-PT-40 solo atrapaba F2 y F3 | "Vacio" es lo que no escribio el cliente: los datos que el sistema trae del registro o sugiere no cuentan, ni para el avance ni para aceptar. Un formulario al que le falta lo obligatorio no se acepta, y C-ARR revisa el contenido de los aceptados, no solo el estado. | PC01, PC02, C10 |
| S2-02 Brecha sobre cualquier adjunto | Solo admiten brecha contratos, organigrama, politica del grupo y contrato de licencia. Nunca la matriz, los estados financieros, el certificado de existencia, la certificacion del 118-1 ni la prueba de la prestacion. La propone el cliente y la firma la admite o no; no admitida, vuelve como observacion de ese campo. | PC03, PC04, PC05, C06 |
| S2-03 y tema 3.7 (origen del dato) | Numero de vinculados y de operaciones (F1), patrimonio e ingresos (MAT hoja 10) e ingresos consolidados (F6) ya no llegan con el dato de la firma: los escribe el cliente y la firma ve la diferencia con su estimado. | PC07, NR08 |
| S2-04 Alerta que revelaba otro cliente | Al cliente se le avisa, sin nombres, que el libro trae contenido que no parece suyo. El detalle con el nombre queda en el expediente que ve la firma. | C09 |
| S2-05 La firma invitaba terceros | Se quito el boton de la firma. Invita el administrador del cliente, por encargo y seccion; la firma ve la invitacion en los accesos del encargo, y el vencimiento del externo se evalua (figura "Acceso vencido"). | C05, H05 |
| S2-06 Semilla con aceptados vacios | Todo formulario que viene Enviado o Aceptado trae contenido completo, y C-ARR solo viene aprobada si todos los que aplican estan aceptados (ENC-24-012 ya no la trae). | corrida completa |
| S2-07 Doble factor al mismo correo | Primer ingreso en tres pasos: contrasena de 12 caracteres o mas, segundo factor propio (aplicacion de autenticacion o llave de acceso) y autorizacion de datos. | H03 |
| S2-08 La socia aprobaba a ciegas | La brecha admitida se ve en la lista de formularios y en la compuerta; al aprobar C-ARR con brechas se abre antes un resumen (documento, motivo, quien la admitio) y la aprobacion lo deja escrito. El insumo del nodo del documento dice "con brecha admitida". | PC04 |
| S2-09 La devolucion abria todo | Con observaciones por campo el cliente solo puede tocar esos campos. Al reenviar, la firma ve que campos cambiaron frente a la version devuelta. | PC05, H14 |
| S2-10 Aceptar sin control de rol | Ya venia corregido en el paso 2 (tabla unica de roles). Admitir o no una brecha usa el mismo permiso. | PC04, PC05 |
| S2-11 y S2-12 Secciones por usuario | La asignacion es por encargo y seccion: la colaboradora ve un encargo, no los cuatro del grupo; la invitacion pide el encargo. | PC06, H05, H06 |

Resultado: 198 de 198 casos cumplen; auditor de pasos y roles sin observaciones.

Correccion sobre el paso 3: el caso NR08 decia que al aceptar el F1 mandaban el patrimonio
y los ingresos del cliente, pero el F1 no tiene esos campos (el caso los ponia a mano). Esos
datos estan en la hoja 10 de la matriz; ahora la sujecion los toma al aceptar la matriz y el
caso lo muestra con el formulario real.

Decisiones que tome para poder avanzar (confirmar con la firma; ninguna toca el vault):

- Las preguntas de entrada ("hay prestamos?", "recibe servicios?", "pertenece a un grupo?")
  siguen llegando sugeridas segun la matriz de la firma, porque abren o cierran bloques; no
  cuentan como contenido del cliente.
- Lista de adjuntos que admiten brecha: contratos, organigrama, politica de precios del
  grupo y contrato de licencia. Los demas no.
- Quien admite una brecha: el mismo cargo que acepta el formulario (documentador, gerente
  o socia). La nota 10 dice "analista"; conviene que la firma lo fije.
- El resumen de brechas al aprobar C-ARR solo se abre cuando hay brechas; sin ellas la
  aprobacion sigue siendo de un clic.

Lo que NO cubre este bloque (sigue abierto):

- El segundo factor se registra en el primer ingreso y la pantalla dice que se pedira en
  cada ingreso, pero la maqueta no simula el ingreso diario (se cambia de usuario con un
  selector). El vencimiento de sesion sigue como en el caso NV-D07.
- Las personas invitadas por el administrador siguen siendo una lista: no se vuelven
  usuarios que puedan entrar (en la temporada, a quien invitan no es quien diligencia). Va
  con el bloque de temporada (tema 3.14).
- S2-14 (al enviar la matriz el sistema calcula solo el indicador MCG): va con el bloque de
  declaracion y analisis (tema 3.9).
- S2-13 y S2-15 son textos del manual: se corrigen al regenerarlo.

### 2026-12-22 - Manual regenerado con los pasos 2, 3 y 4

A pedido del usuario se pararon las correcciones y se regenero el manual con lo corregido
hasta hoy. No se toco la logica de la maqueta (solo `porque.js` y el numero de version de
los archivos).

Que se rehizo:

- **Temporada t1**: de 124 a 136 pasos. Nuevos o reescritos: principal del prestamo y
  sujecion preliminar en el alta; primer ingreso con contrasena y segundo factor propio;
  brecha propuesta por el cliente, admitida por la firma y vista por la socia antes de
  C-ARR; devolucion acotada al campo observado; cifras de la hoja 10 escritas por el
  cliente; consulta externa pedida por el documentador y autorizada por el gerente
  (C-EXT); validacion de cifras sin nada precargado; informe maestro del grupo,
  notificacion del pais por pais y decision de la socia en C-AM; acuses con archivo,
  numero y fecha (uno equivocado se rechaza). Termina en Presentado.
- **Historias**: h2, h4, h5, h6, h8, h9, h10, h11, h14 y h15 ajustadas (224 pasos en las
  16). En h10 el F-C3 lo guarda el documentador y se regenera el paquete antes de emitir;
  en h5 la firma ya no invita terceros; en h11 el acuse rechazado es el que no corresponde.
- **Casos**: los 198, recapturados paso a paso; 198 de 198 cumplen.
- **Capturas**: 2.075 pantallas a 1440x900 (antes 1.803). Hoja de estilos de las capturas
  reconstruida desde la maqueta.
- **"Por que"**: renumerado y reescrito para la temporada y las 10 historias que cambiaron.
- **Textos del manual**: 18 casos de uso reescritos (CU-04, 10, 11, 12, 16 a 19, 28, 29,
  35, 38, 42, 44, 45, 59, 62 y 65), glosario (brecha y compuertas), calendario del ano (la
  notificacion del pais por pais va en septiembre, con la declaracion), problemas
  frecuentes, tabla de reglas y roles. `CASOS-DE-USO.md` y `RESULTADOS-CASOS.md`
  regenerados.

Hallazgos de texto que quedan cerrados con esto: S2-13 (el recuadro "por que" de CU-10 y
CU-11 ya sale de H03 y H05) y, de S2-15, "quien registra la presentacion" y el paso
duplicado de la temporada.

Comprobaciones: recaptura sin fallos (una captura de h13 se repitio por un corte del
servidor local); cada paso de caso de uso tiene tantas leyendas como marcas (0
desajustes) y, en los pasos que cambiaron, cada leyenda se cotejo contra su marca; manual
y simulador abiertos en el navegador (CU-10, CU-11, CU-44, temporada paso 30, h11 paso 9);
archivos en ASCII y sin datos sensibles.

Lo que el manual regenerado NO arregla (sigue abierto):

- Tema 3.9 (declaracion y analisis), 3.11 y 3.12 (novedades): el manual muestra la maqueta
  como esta hoy en esos puntos.
- Tema 3.14 (temporada): siguen los pasos que resumen varias acciones en una (aprobar los
  demas subtitulos, aceptar varios formularios seguidos) y el salto del reloj entre etapas.
- De S2-15: en la temporada la firma adjunta un "organigrama" como soporte del grupo
  despues de admitir la brecha de que no existe; el invitado externo de h4 usa un correo
  del dominio del cliente. Son del guion y de la pantalla, no solo del texto.
- El recuadro "por que" de CU-23 sigue tomando el caso D02 (paquete 1125); va con 3.9.
- La maqueta publicada en la empresa de pruebas sigue en la v5: no tiene nada de esto.

### 2026-12-22 - Paso 6: novedades (commit c4ee0f98) y manual regenerado

A pedido del usuario ("Novedades") se corrigio el tema 3.12 en la maqueta y se regenero el
manual. Criterio: cada novedad muestra a la persona que de verdad resuelve el problema, y
el sistema no da por resuelto lo que nadie resolvio. No hubo decisiones de la firma.

Cerrado en la maqueta:

- **Cargas del cliente (S5-17; NV-C03, C04, C05, C10, G05)**: el cliente carga desde su
  portal ("Archivos para la firma"). Ve por que un archivo no entro y a la firma le llega
  el mismo aviso con el nombre de quien cargo. La firma ya no sube archivos del cliente:
  solo importa a la matriz el Excel que el cliente adjunto y decide sobre los que quedan
  con alerta. La tabla de roles lo impide en la aplicacion.
- **NV-E03 (S5-13)**: los EEFF corregidos llegan como archivo del cliente, con cifras y
  motivo, y entran al expediente con su RI. El gerente revisa y acepta; la socia reduce el
  alcance. La firma ya no teclea las cifras.
- **NV-F01 (S5-02)**: la respuesta de la DIAN la carga el cliente, que es quien envia el
  XML. El rechazo marca las celdas, bloquea el paquete mientras el dato no cambie y exige
  una version nueva. El EXITOSO llega solo despues de corregir, y sobre la version 2. Se
  retiraron los botones "Respuesta RECHAZADO / EXITOSO" y "Regenerar y reintentar".
- **NV-B04 y NV-E05 (S5-07)**: una version nueva no se aprueba si es igual a la anterior.
  Exige un cambio, la revision de calidad de ese cambio (no la hace quien corrigio) y otra
  vez C-EMI. Editar una seccion la devuelve a revision y quita la verificacion del
  documento.
- **NV-B05 (S5-03)**: la correccion de una DI presentada recorre matriz, sancion calculada
  sobre la operacion omitida (con la reduccion del 50 %), XML con concepto 2, C-EMI,
  publicacion y acuse cargado por el cliente. La DI original pasa a Corregida solo con ese
  acuse. Se retiro el boton con el que la firma la marcaba.
- **NV-A02 (S5-16)**: antes de reanudar se muestran las obligaciones que vencieron con el
  encargo suspendido, con dias de retraso y exposicion, y la socia deja su decision
  escrita. Queda el aviso en la cabecera.
- **NV-C06 (S5-14)**: se quito la tasa fija. Quien importa escribe tasa, fuente y fecha;
  sin eso no convierte. La pantalla dice que el criterio de conversion esta por definir.
- **NV-A05 frente a IM05 (S5-12)**: el ejemplo paso a ser un cliente que deja de
  pertenecer a un grupo multinacional. El soporte es un archivo del expediente que carga
  el cliente; revertir pide motivo. La ventana advierte que, si el maestro lo prepara la
  casa matriz, la obligacion sigue y se cumple adjuntando el del grupo.
- **Menores**: la sesion vence a los 15 minutos (el usuario vuelve a los 40) y el
  autoguardado se cita como requisito (S5-15); cancelar revoca solo las invitaciones de
  ese encargo (S5-21.6); omitir una programacion vencida pide motivo (S5-21.7); columna
  "Presentado" (S5-21.1); la cita de regla de NV-A06 (S5-21.2) y la UVT de NV-B06
  (S5-21.3) en el "por que".

Decisiones propias de este bloque (interpretacion mia, no de la firma; revisables):

- La revision de calidad de una version nueva es un paso nuevo, con su boton y su
  conclusion escrita. El requerimiento dice "pasa otra vez por calidad" sin decir como.
- La correccion de la DI responde solo por la DI: tocar su matriz no le devuelve el
  informe local. Si la operacion omitida tambien falta en el informe, se abre su propia
  correccion.
- El acuse de una correccion no se marca extemporaneo: la correccion no tiene vencimiento
  propio.
- El ejemplo de NV-A05 (salir del grupo multinacional) lleva [Verificar con asesor].

Casos: 198 (los mismos; 17 reescritos o ajustados). 198 de 198 cumplen y el auditor de
pasos y roles da 0 fallas. Un usuario nuevo en la semilla: la administradora del cliente
FARMA DEMOSTRATIVA.

Manual regenerado: recaptura completa (temporada 136 de 136, historias 224 de 224, 198 de
198 casos; 2.160 pantallas, antes 2.075). "Por que" reescrito en 14 casos y ajustado en
otros 10. `HISTORIAS-NOVEDADES.md`, `CASOS-SIMULADOR-MAQUETA.md`, `CASOS-DE-USO.md` y
`RESULTADOS-CASOS.md` al dia. 0 desajustes entre leyendas y marcas.

Lo que NO cubre este bloque (sigue abierto):

- **S3-15**: la matriz sigue sin moneda por operacion y la alerta de dolares sigue siendo
  una heuristica de orden de magnitud. Va con la decision 9 (tasa de conversion).
- **S5-20**: el boton "La IA no responde" sigue en la ficha (ahora rotulado como
  herramienta de la maqueta); el archivo de acuse de NV-F03 sigue sin camino valido; la
  tarea de RUT e IFE escala a un usuario fijo.
- **S5-09 y S5-10**: que cubre la suplencia fuera de C-EMI; el enlace del celular no
  comprueba sus 24 horas y la devolucion no crea tarea.
- **S5-19**: el relevo del documentador no excluye al revisor ni al socio del encargo.
- **S5-21**: quedan el 4 ("cuatro formularios"), el 5 (nombre del tablero), el 8 (NV-B01
  simula media historia), el 9 (devolver una tarjeta no revierte compuertas) y el 10 (UTC).
- **Tema 3.11** (calidad, estados y roles recortados), **3.9** (declaracion y analisis) y
  **3.14** (temporada): sin tocar.
- La maqueta publicada en la empresa de pruebas sigue en la v5: no tiene nada de esto.

### 2026-12-22 - Paso 5: declaracion y analisis (commit c53fcad4) y manual regenerado

A pedido del usuario ("Declaracion y analisis") se corrigio el tema 3.9 en la maqueta y se
regenero el manual. Hubo dos decisiones del usuario antes de tocar nada:

- **XML 1125 (decision 2 de la seccion 7)**: "Entra, alineado al anexo". El XML pasa a ser
  parte del sistema, armado con la estructura del Anexo T6.3, y quedan solo las reglas que
  de verdad pueden fallar.
- **Ajuste a la mediana**: "Propuesta por indicador". El sistema calcula el ajuste segun el
  indicador, lo muestra como propuesta con la formula a la vista y el documentador lo
  confirma o lo cambia con soporte. Marcado para validar con el asesor.

Cerrado en la maqueta (modulo nuevo `maqueta/js/decl.js`):

- **Tipo de documento (S3-01)**: con identificacion fiscal el vinculado del exterior sale
  con documento 42 y el nacional o de zona franca con 31. El 43 con la serie 444444001 es
  solo para quien no tiene identificacion, y lo declara el gerente o la socia con su
  motivo. El chequeo ya no castiga el ID real: castiga el 43 puesto a quien si lo tiene.
- **Estructura del XML (S3-02)**: cabecera y un registro `item` por vinculado y tipo de
  operacion, con los atributos del anexo. `cosdedren` lleva SI o NO. El rango, el indicador
  y el ajuste van solo en el registro del tipo analizado. La pantalla dice lo que falta
  para un archivo real: la tabla de paises de la DIAN y el prevalidador.
- **Tabla del formato (S3-10)**: boton "Tabla 1125" con los registros casilla por casilla
  (53 a 88), los mismos datos del XML. Avisa que registros salen sin rango y por que.
- **Datos que la matriz no capturaba (S3-05)**: columnas H (saldo del prestamo a 31 de
  diciembre, casilla 68) e I (deducibilidad del egreso, casilla 66; naturaleza de los tipos
  61 a 63, casilla 64). Las casillas 87 y 88 se ven debajo de la matriz: la 87 viene del F1
  del cliente y la 88 la responde la firma. Sin esos datos el paquete no se genera.
- **Reglas R1125 (S3-04, S3-05)**: cada regla tiene un estado honesto. Cumple o Incumple
  cuando hay dato que probar; "No aplica" dice por que; "No evaluada" (08 y 09) es un dato
  que la maqueta no captura; "Informativa" (13 y 14) no puede fallar en la matriz. La 01
  cita la casilla 64. La 10 incumple mientras el ajuste no este confirmado; la 11 revisa la
  identificacion de cada vinculado; la 12 revisa pais y NIT de los de zona franca.
- **Chequeo del archivo XML**: 21 chequeos contra la estructura del anexo (X01 a X06, X15,
  X16 y las reglas R1125 que se ven en el archivo). El XML "de otro sistema" del ejemplo
  falla por cuatro razones reales: codificacion, un monto en la casilla 66, documento 43 a
  quien tiene identificacion y CantReg.
- **Cotejo informe local - declaracion (S3-09)**: compara metodo, indicador, tipo de
  operacion analizado, monto, vinculacion, deducibilidad y rango contra lo que quedo
  escrito en el 3.2 del informe. Un cambio de monto en la matriz ya se detecta (caso G13).
- **Ajuste a la mediana (S3-06, S4-10)**: formula por indicador (sobre ventas, sobre costos
  y gastos, sobre activos), con el calculo a la vista. Solo se ajusta el registro del tipo
  analizado; el tope de RN-PT-69 se calcula y limita la cifra. El ajuste va a la casilla 86
  cuando una persona lo confirma; cambiar la cifra exige soporte; si cambia el rango, el
  indicador o una cifra, la confirmacion cae y hay que darla de nuevo.
- **Indicador de la parte analizada (S3-14)**: se calcula con las cifras de la hoja 10. Si
  alguien escribe otro numero, el sistema pide el origen o deja usar el calculado; sin eso
  el chequeo del analisis queda incompleto.
- **Catalogos (S3-12)**: los 63 tipos de operacion con su texto oficial; seis indicadores
  (se agregan MB2 y Otros); el ejemplo de costo adicionado usa MB2.
- **Cuartiles (S3-11)**: el manual ya no dice que el calculo "no es el CUARTIL de Excel":
  dice que da lo mismo que CUARTIL.INC y que no se use CUARTIL.EXC.
- **Un solo analisis por encargo (S3-07)**: no se construyo el analisis por tipo, pero la
  pantalla lo dice, deja elegir la parte analizada y la tabla 1125 avisa que registros
  salen sin rango.

Decisiones propias de este bloque (interpretacion mia, no de la firma; revisables):

- El vinculado sin identificacion fiscal se admite solo con una declaracion del gerente o
  la socia, con motivo. El requerimiento dice cuando usar el 43, no quien lo decide.
- La casilla 88 la responde la firma en la matriz y en blanco bloquea el paquete. El
  sistema no pone "NO" por defecto en deducibilidad, naturaleza, saldo ni tasa de las filas
  que digita la firma; las filas del archivo del cliente los traen.
- Si el resultado queda por encima del rango no hay propuesta de ajuste: se exige una
  decision escrita [Verificar con asesor].
- Las formulas del ajuste por indicador son una propuesta [Verificar con asesor].
- Las reglas 08 y 09 quedan "No evaluada" y las casillas 75 y 77 salen vacias: la maqueta
  no captura el valor del comparable ni el tipo de ajuste de comparabilidad.
- Los codigos de pais del XML son ilustrativos.

Casos: 206 (antes 198). Nuevos: D05 (vinculado sin identificacion, documento 43), D06
(egreso sin casilla 66), D07 (prestamo sin saldo), D08 (casilla 88 sin responder), E07
(cambiar la cifra exige soporte), E08 (cambia el rango y la confirmacion cae), E09
(indicador escrito frente al calculado) y G13 (el cotejo detecta un cambio de monto).
Reescritos o ajustados: D02, D04, E01, E05, S14, OP01, OP02, OP03 y NV-B05. 206 de 206
cumplen y el auditor de pasos y roles da 0 fallas.

Manual regenerado: recaptura completa (temporada 143 de 143, antes 136; historias 230 de
230; 206 de 206 casos; 2.245 pantallas, antes 2.160). La temporada gana siete pasos:
casillas 87 y 88, tabla del formato, confirmacion del ajuste y su segunda confirmacion
cuando cambia el rango. Las historias H7 y H8 muestran la confirmacion del ajuste y la H16
el chequeo nuevo. "Por que" reescrito en la temporada, tres historias y trece casos; ocho
casos nuevos con el suyo. CU-26, CU-27, CU-30, CU-31 y CU-69 reescritos. 0 desajustes
entre leyendas y marcas. De paso se corrigio un desborde de la ficha: la tabla de la
matriz y la de vinculados cabian mal con las columnas nuevas.

Lo que NO cubre este bloque (sigue abierto):

- **S3-07**: el analisis sigue siendo uno por encargo. Los demas tipos que superan el tope
  salen en el 1125 con metodo e indicador y sin rango.
- **S3-08**: "Importar de la base" sigue aparentando una conexion a bases de comparables y
  cada comparable sigue siendo un numero sin estados financieros.
- **S3-13**: la cita de RN-PT-60 sobre la sugerencia de metodo de la IA.
- **S3-15**: moneda por operacion y tasa de conversion (decision 9).
- **Tabla de paises de la DIAN** y **prevalidador**: no estan en la maqueta.
- **Etiquetas del tipo de vinculacion**: no usan todavia el texto de la nota 02.
- **Tema 3.11** (calidad, estados y roles recortados), **3.14** (temporada) y los menores
  S5-09, S5-10, S5-19, S5-20 y S5-21: sin tocar.
- **Vault**: sin tocar. La nota 05 y el anexo T6.3 fueron la referencia.
- La maqueta publicada en la empresa de pruebas sigue en la v5: no tiene nada de esto.

### 2026-12-22 - Paso 7: temporada (commit e6e8e700) y manual regenerado

A pedido del usuario ("Temporada") se corrigio el tema 3.14: la temporada de punta a punta
ahora recorre el ano de un encargo. Hubo dos decisiones del usuario antes de tocar nada:

- **Calendario**: "Ano normal". El encargo se crea en marzo y el reloj avanza etapa por
  etapa: los flujos se disparan en sus fechas de junio y julio, el cliente llena en junio,
  la firma elabora en julio y agosto y se presenta en septiembre. Coincide con "El ano de
  un encargo" del manual.
- **Ajuste a la mediana a la vista**: "Socia y portal". La socia ve la cifra en la pantalla
  de aprobar la emision y el cliente la ve en su portal junto a los entregables, nunca por
  correo. Queda marcado como propuesta para validar con la firma.

Cerrado en la maqueta:

- **El reloj entre etapas (S6-01, S6-09)**: la temporada arranca el 2 de marzo de 2026 y
  activar el encargo no dispara nada. El proceso diario dispara cada flujo el dia que le
  toca (informe local 12/06, maestro 27/06, declaracion 12/07, notificacion del pais por
  pais 27/07) y la tarea y la bitacora quedan con la fecha de ese dia aunque el reloj salte
  varias semanas. Los recordatorios de 7 y 3 dias y la tarea "Verificar RUT e IFE" ocurren
  dentro del recorrido (3 y 7 de septiembre) y el cliente presenta el 8, dos dias antes del
  vencimiento. La ventana del reloj dice que recordatorios salieron y que tareas se
  crearon; el proceso diario corre a las 05:00 y el dia de trabajo empieza a las 08:00.
- **Formularios pedidos una sola vez (S6-22)**: el flujo pide solo los formularios que
  aplican al encargo (el F5 en No aplica ya no figura como enviado) y no repite los que
  otro flujo ya pidio; la bitacora lo dice.
- **Orden de la bitacora al activar (S6-22)**: primero "Encargo activado", despues la
  invitacion y los flujos.
- **El ajuste a la vista (S6-20)**: el resumen del encargo muestra, antes de las
  compuertas, que el resultado quedo por debajo del rango: en rojo si el ajuste esta sin
  confirmar y con cifra, responsable y fecha cuando ya se confirmo. La aprobacion de la
  emision deja escrito que se dio con el ajuste a la vista. En el portal, debajo de los
  entregables, el cliente ve el resultado del estudio y pulsa "Enterado": queda quien lo
  vio y cuando.
- **El hallazgo cita el soporte que corresponde (S6-10)**: la consulta de la base de
  comparables queda en el expediente con su RI y el hallazgo de calidad y su cierre la
  citan (antes citaban el informe maestro del grupo).
- **Verificar no corre contra un paquete viejo (S6-11)**: si el paquete de la declaracion
  esta Desactualizado, la verificacion cruzada se detiene y pide generarlo de nuevo.
- **Cada capitulo se aprueba a la vista (S6-12)**: en la temporada cada subtitulo se
  acepta, se validan sus cifras contra el expediente y se aprueba con clics reales; la
  bitacora registra cada uno.
- **El organigrama que no existe (S6-05)**: con la brecha del F6 admitida, el soporte de
  la matriz ultima y la directa es un documento que ya esta en el expediente (el
  certificado de existencia, con su RI). Ya no aparece un organigrama "por correo".
- **Un solo prestamista (S6-06)**: el F4 y la matriz nombran al mismo vinculado. El
  analisis propio del prestamo sigue sin existir en la maqueta y la temporada lo dice.
- **Adjunto reemplazado**: cargar una version nueva de un archivo cuenta como cambio
  aunque conserve el nombre; antes la revision decia "no cambio ningun dato".
- **Menores**: el pulso del encargo cuenta "X de N formularios" con los que aplican
  (S6-13); se quito el "null.o habil" de la grilla (S6-22); la regla RN-PT-40 se cita solo
  donde aplica (formulario vacio) y lo demas se llama compuerta C-ARR; en el asistente, el
  flujo de la notificacion del pais por pais muestra su fecha real (45 dias antes del
  vencimiento de la declaracion); "informe maestro y pais por pais" en el portal.
- **Un icono sin tamano**: en la ventana del reloj, en la lista de entregables del portal
  y en el soporte del grupo, el icono que acompana al texto no tenia tamano y ocupaba todo
  el ancho (venia de bloques anteriores: unas 270 capturas del manual lo mostraban asi).
  Se le dio tamano en `maqueta/css/pt.css` y se revisaron las 2.298 capturas: no queda
  ninguno.

Temporada: de 143 a 166 pasos. Gana 18 saltos de reloj con su fecha y lo que el proceso
diario hizo en cada uno, el paquete del 1125 con el ajuste, la verificacion detenida, la
socia viendo el ajuste, el resultado en el portal con su constancia y la tarea de RUT e
IFE. Termina el 8 de septiembre en "Presentado".

Historias: h2 (codigo del encargo, 13 encargos anclados, FORX-201 a 208, motivo de la
sujecion y el gerente como actor, S6-15); h5 (la compuerta C-ARR en vez de RN-PT-40); h11
(el reloj solo avanza: 15/07, 25/07 y 03/09; TECNOLOGIA SIMULADA sigue Presentada y los
conteos son los de la pantalla, S6-08); h14 (dice quien repuso la fecha y aprobo el ano).
La h6 ya partia de un estado alcanzable (S6-17) y la h7 ya tenia el actor correcto.

Casos: 210 (antes 206). Nuevos, grupo "Temporada: calendario y cierre": TP01 (cada flujo
con la fecha del dia que le tocaba y sin repetir formularios), TP02 (la verificacion no
corre contra un paquete desactualizado), TP03 (la socia ve el ajuste antes de aprobar) y
TP04 (sin organigrama, el soporte del grupo sale del expediente). 210 de 210 cumplen y el
auditor de pasos y roles da 0 fallas.

Manual regenerado: recaptura completa (temporada 166 de 166; historias 230 de 230; 210 de
210 casos; 2.298 pantallas). "Por que": 227 entradas; la temporada se reubico paso por
paso y gano 27 explicaciones; se corrigieron las reglas mal citadas (RN-PT-15, 40 y 24).
Tabla de reglas con el texto de la nota 13 (RN-PT-23, 24, 31, 33, 40, 50, 82, 85 a 87,
89, 92, 95, 97 y 98); calendario del ano con el ajuste y los recordatorios; glosario
(severidades, biblioteca) y lista por rol con los casos del sistema (S6-14, S6-21 en
parte). 0 desajustes entre leyendas y marcas.

Decisiones propias de este bloque (interpretacion mia, no de la firma; revisables):

- El soporte del grupo cuando no hay organigrama es el certificado de existencia que ya
  esta en el expediente. La nota 13 pide "documento soporte" sin decir cual.
- "Enterado" en el portal es una constancia de lectura, no una aceptacion del ajuste.
- El flujo de la notificacion del pais por pais se dispara 45 dias antes del vencimiento de
  la declaracion.
- El proceso diario corre todos los dias, tambien sabados y domingos.

Queda pendiente del tema 3.14:

- **Historia h15 (S6-19)**: el informe maestro se redacta con el F6 sin aceptar; al elegir
  "sustituta" la notificacion se llena con otra entidad; la tabla por jurisdiccion acepta
  dejar fuera el pais de la matriz; se registra un requerimiento de traduccion con fecha
  futura. Son reglas del modulo Maestro y pais por pais, no del recorrido.
- **Biblioteca (S6-18)**: Metodologia publica sola una version; el requerimiento pide la
  aprobacion del socio. El glosario del manual ya lo dice como pendiente.
- **Manual (S6-21)**: severidad D, etapas posteriores a Presentado (entrega, cierre,
  archivo) y el recuadro "por que" de CU-10, CU-11, CU-23 y CU-62, que toma el primer caso
  ligado.
- El analisis propio del prestamo (un solo analisis por encargo) y la etapa que se queda
  en "Aprobacion (C-EMI)" despues de publicar.

### 2026-12-22 - Informe maestro, pais por pais y biblioteca (commit 28887f71) y manual regenerado

A pedido del usuario ("Maestro y pais por pais") se cerro lo que el paso 7 dejo pendiente
del tema 3.14: los hallazgos S6-19 (historia h15) y S6-18 (biblioteca). No hubo preguntas
previas: el requerimiento es explicito en los dos puntos (RN-PT-85 y RF-MET-08).

Cerrado en la maqueta:

- **El informe maestro no se redacta sin el arranque (S6-19, RN-PT-85)**: redactar un
  bloque exige primero la compuerta C-ARR aprobada y despues la C-AM. La pestana lo avisa.
  El organigrama del IM-1 solo cuenta como insumo si el F6 del grupo esta aceptado: antes
  bastaba con que alguien hubiera escrito el nombre de la matriz en Vinculados.
- **La notificacion dice quien presenta de verdad (S6-19)**: si la entidad presenta el
  pais por pais (matriz residente, sustituta o num. 3 sobre el umbral), el boton deja de
  traer a la matriz del F6 y llena la notificacion con la propia entidad, Colombia y su
  NIT. Si la entidad no presenta, trae del F6 a la que presenta, y solo si el F6 esta
  aceptado. Si el rol cambia y la notificacion guardada nombra a otra entidad, la pestana
  la marca "No coincide" y cuenta como pendiente del pais por pais.
- **La tabla por jurisdiccion (S6-19)**: dos errores A nuevos. Quien presenta como
  sustituta o por el num. 3 debe traer la jurisdiccion de la matriz ultima, y la tabla de
  un grupo multinacional no puede tener un solo pais.
- **La traduccion (S6-19)**: el requerimiento de traduccion no admite una fecha posterior
  a hoy; el intento queda en la bitacora. El ejemplo de la traduccion paso al encargo del
  ano 2024 de EMPRESA DEMO, que ya se presento en ingles, con una fecha pasada.
- **La biblioteca en dos manos (S6-18, RF-MET-08)**: Metodologia prepara la version y la
  envia a aprobacion; no rige hasta que un socio la aprueba. El socio puede devolverla con
  su motivo, y la version devuelta queda en el historial. Mientras hay una version en
  aprobacion no se prepara otra. Lo mismo para el cambio que nace de un hallazgo repetido.
- **Semillas incoherentes que se corrigieron**: el F6 de INDUSTRIAS MUESTRA decia que la
  matriz era de Panama cuando el encargo dice Suiza; el informe maestro del ano 2024 estaba
  aprobado con una fecha futura; la notificacion de FARMA DEMOSTRATIVA nombraba a una
  entidad con otra razon social.

Simulaciones:

- **Historia h15** reescrita sobre INDUSTRIAS MUESTRA (arranque aprobado, F6 aceptado,
  matriz suiza): de 16 a 30 pasos, una accion por paso. Ya no redacta sobre un F6 vacio,
  la tabla trae Colombia y Suiza, la notificacion lleva a la propia entidad y la traduccion
  se registra con una fecha pasada en el encargo del ano anterior.
- **Historias h2 y h12**: la version de la biblioteca pasa por la socia (2 pasos mas cada
  una).
- **Temporada**: sin cambios de pasos (166). Se corrigio su guion: el F6 que llena el
  cliente conserva la entidad que el mismo escribio (Exportadora Demo Inc., Estados
  Unidos); antes la notificacion salia con el nombre del ejemplo y el TIN de otra.
- **Casos ajustados (11)**: IM01, IM02, IM04, CE01 y CE02 pasan a INDUSTRIAS MUESTRA; IM03,
  CB02, CB04 y CB05 reescritos; A08 y G10 con la aprobacion de la socia.
- **Casos nuevos (8)**: BB01 y BB02 (biblioteca: aprobar y devolver), IM06 (idioma), MC01
  (sin arranque no se redacta), MC02 (quien presenta se notifica a si misma), MC03 (el
  cambio de rol invalida la notificacion), MC04 (traduccion con fecha futura) y MC05 (sin
  F6 aceptado no hay de donde traer).

Manual regenerado: recaptura completa (temporada 166 de 166; historias 248 de 248; 218 de
218 casos; 2.376 pantallas). "Por que": 235 entradas. Casos de uso CU-33, CU-47 y CU-65 a
CU-68 reescritos; el glosario ya no dice que la biblioteca esta pendiente. 0 desajustes
entre leyendas y marcas; 0 iconos fuera de tamano en las capturas.

Decisiones propias de este bloque (interpretacion mia, no de la firma; revisables):

- La tabla exige el pais de la matriz y mas de un pais. La nota 04 pide "tabla por
  jurisdiccion" y lista de entidades, sin decir cuales son obligatorias.
- Cuando la entidad presenta, la notificacion lleva sus propios datos. La nota 04 dice
  "si es matriz o sustituta, nombre de la entidad que presenta", que admite esa lectura.
- El requerimiento de traduccion no admite fecha futura.
- Cualquier socio (T-SOC) aprueba la version de la biblioteca; no se pide que sea uno en
  particular ni que sea distinto de quien la preparo (Metodologia es otro rol).
- CB05: una entidad que no figuraba como grupo no tiene F6, asi que la notificacion por
  correo se escribe a mano con lo que informo el cliente.

Queda pendiente:

- **Manual (S6-21)**: severidad D, etapas posteriores a Presentado (entrega, cierre,
  archivo) y el recuadro "por que" de CU-10, CU-11, CU-23 y CU-62.
- El analisis propio del prestamo y la etapa que se queda en "Aprobacion (C-EMI)" despues
  de publicar.
- El tema 3.11 (calidad, estados y roles), los menores y el vault.
- PROYECTOS sigue en la v5: no tiene ninguna de las correcciones de la auditoria.

### 2026-12-22 - Calidad, estados y roles (commit b41eb959) y manual regenerado

A pedido del usuario ("Calidad, estados y roles") se cerro el tema 3.11, el ultimo de los
grandes: hallazgos M-4, M-5, S4-14 y S4-19 (S4-13, S2-10 y S2-11 ya venian cerrados). El
usuario decidio tres cosas antes de empezar:

- **Capas del hallazgo: solo el codigo.** El hallazgo lleva C1 a C6. Solo C4 (unidad de
  entidad) y C6 (consultas externas) muestran nombre; las otras dicen "por definir con la
  firma". No se invento ningun nombre.
- **Cierre: lo firma la socia del encargo**, cuando todas las obligaciones tienen su acuse.
  El archivo llega solo y la retencion de 10 anos es un parametro.
- **Los cuatro roles que faltaban**, con una persona de ejemplo y tres casos cada uno:
  C-LEC, C-INV, T-ADM y T-SOP.

Cerrado en la maqueta:

- **Hallazgos (S4-14, M-4)**: cada uno lleva codigo (capa y consecutivo, por ejemplo C2-1),
  severidad de A a D y uno de cuatro estados: Abierto, Parcial, Cerrado o Aceptado con
  motivacion. Solo Calidad los registra y les cambia el estado; quien documento el encargo
  no es su revisor (RN-PT-93) y sin evidencia del expediente no se guarda (RN-PT-91). Un
  Parcial sigue bloqueando como un Abierto. "Aceptado con motivacion" lo decide solo la
  socia del encargo, con su motivo escrito, y queda en la bitacora y en el informe. El
  semaforo (RN-PT-92): rojo con un A sin resolver, amarillo con un B, verde con solo C o D.
- **Informe de revision por ronda**: Calidad emite un informe numerado con la matriz de
  hallazgos y el semaforo del momento; queda en el expediente. La ronda siguiente dice que
  paso con cada hallazgo de la anterior. Sin una revision vigente la socia no puede aprobar
  la emision.
- **El hallazgo que abre el sistema** (cotejo entre la declaracion y el informe) nace sin
  capa: Calidad se la asigna antes de cerrarlo.
- **Estados del encargo (S4-19, M-5)**: los once del requerimiento (Borrador, Activo, En
  recoleccion, En validacion, Arranque aprobado, En elaboracion, En revision de calidad,
  Emision aprobada, Entregado, Cerrado, Archivado) mas Suspendido y Cancelado. La ficha
  muestra la cadena y la grilla tiene la columna Estado. Al publicar, el encargo pasa a
  Entregado y cada obligacion a "Entregada al cliente"; con el acuse pasa a Presentada.
- **Cierre y archivo**: el boton "Cerrar el encargo" solo le sale a la socia del encargo.
  Exige el acuse de todas las obligaciones y ningun hallazgo sin resolver. Cerrado queda en
  solo consulta; a los 30 dias pasa solo al archivo, con la fecha hasta la que se conserva.
- **Roles nuevos**: el lector del cliente (C-LEC) consulta formularios y descarga lo
  publicado, sin diligenciar ni cargar nada. La invitada externa (C-INV) entra solo al
  encargo y a la seccion que le asignaron, hasta la fecha de vencimiento (RN-PT-98); el
  administrador de la empresa se lo renueva con otra fecha. El administrador de plataforma
  (T-ADM) ve usuarios y accesos, reenvia invitaciones y bloquea o reactiva un acceso con
  motivo; soporte (T-SOP) solo reenvia invitaciones. Ninguno de los dos lee el contenido de
  un encargo: un archivo por enlace directo responde 403 y el intento queda en la bitacora.
- **Encontrado de paso y corregido**: cualquier usuario del cliente podia abrir la carga de
  "Archivos para la firma" (ahora respeta el rol); la grilla decia "vencido 309 d" en rojo
  sobre un encargo ya presentado (ahora dice "presentado"); el encargo de ejemplo del ano
  2024 figuraba entregado y publicado con la emision sin aprobar y un vinculado sin
  identificacion fiscal (semilla corregida); el enlace del simulador del manual no abria
  los casos cuyo codigo lleva guion y numero.

Simulaciones:

- **Temporada**: de 166 a 171 pasos. Entran los dos informes de revision (antes y despues
  de corregir el hallazgo) y el cierre que firma la socia. Ya no termina en "Presentado":
  termina en Cerrado.
- **Historia h10** (de la revision de calidad a la emision): reordenada y con el informe de
  revision (17 pasos). Antes terminaba sin la emision aprobada aunque el guion decia que si.
- **Historia h11**: tres pasos nuevos, la socia cierra el encargo (19 pasos). 252 pasos en
  las 16 historias (antes 248).
- **Casos ajustados (7)**: G01, G02, G08, G10, H08, NV-B03 y NV-B04 (capa del hallazgo e
  informe de revision antes de aprobar).
- **Casos nuevos (21)**: CA-01 a CA-05 (calidad), ES-01 a ES-04 (estados y cierre) y RL-01
  a RL-12 (tres por cada rol nuevo). Total 239.

Manual regenerado: recaptura completa (temporada 171 de 171; historias 252 de 252; 239 de
239 casos; 2.567 pantallas). "Por que": 256 entradas. Casos de uso nuevos CU-73 a CU-79
(informe de revision; hallazgo parcial o aceptado; cierre; estados; lector; invitado
externo; usuarios y accesos); CU-39, CU-40, CU-42, CU-44 y CU-47 ajustados; glosario y lista
por rol al dia. Son 79 casos de uso. 0 desajustes entre leyendas y marcas; 0 iconos fuera
de tamano en las 2.567 capturas de la pasada final.

Decisiones propias de este bloque (interpretacion mia, no de la firma; revisables):

- Una revision de calidad vale mientras no cambie el documento ni el estado de un hallazgo.
  La correccion que genera una version 2 tambien pide su ronda.
- "Aceptado con motivacion" exige un motivo de al menos 20 caracteres.
- El cierre exige que no quede ningun hallazgo sin resolver, de cualquier severidad, y
  acuse (o "No aplica" aprobado) en todas las obligaciones.
- El archivo llega a los 30 dias del cierre; ese plazo y los 10 anos son parametros.
- Cerrado o archivado solo admite descargas, una correccion, un requerimiento de la DIAN y
  la traduccion del informe maestro, que se tramitan aparte.
- La capa C6 solo se puede elegir si el encargo tuvo una consulta externa autorizada.
- La invitada externa no descarga entregables, no carga acuses ni archivos sueltos.
- El lector no carga nada: ni acuses ni archivos.
- T-ADM bloquea y reactiva accesos de clientes con motivo; T-SOP solo reenvia invitaciones.
- "Notificada" se conserva para el pais por pais que va en el Formulario 120.
- El tablero de tareas conserva sus columnas; el encargo muestra los once estados.

Queda pendiente:

- **Por validar con la firma**: el nombre de las capas C1, C2, C3 y C5, las reglas del
  cierre y del archivo, y lo que puede hacer cada rol nuevo.
- **Manual (S6-21)**: el recuadro "por que" de CU-10, CU-11, CU-23 y CU-62.
- El analisis propio del prestamo, los menores y el vault.
- PROYECTOS sigue en la v5: no tiene ninguna de las correcciones de la auditoria.

### 2026-12-22 - Restos del manual: recuadros "por que" y analisis propio del prestamo (commit 16553034)

A pedido del usuario ("Restos del manual") se cerraron los dos restos que quedaban.

**1. Recuadro "por que" de los casos de uso (S6-21).** El generador tomaba el primer caso
automatico ligado, no el que demuestra el caso de uso. Revisados los cuatro que marco la
auditoria:

- CU-10 y CU-11 ya mostraban su propio recuadro desde el bloque del portal del cliente.
- CU-23 (matriz con validaciones) mostraba el del paquete 1125 bloqueado por un vinculado
  sin identificacion. Ahora muestra el del caso D03: cada validacion con su regla y su celda.
- CU-62 (commodities, pagos a JNC y EEFF segmentados) mostraba el de una historia general
  ("ver las 31 reglas que faltaban"). Como cubre tres situaciones, ahora tiene un recuadro
  propio, y sus siete casos (S15 a S21) quedan enlazados uno por uno.

**2. Analisis propio del prestamo (S6-06).** La maqueta tenia un solo analisis por encargo
(el F-C3, sobre el margen de la operacion principal). El prestamo salia en la matriz con el
metodo PC, que ese mismo F-C3 declaraba descartado, y nadie contrastaba su tasa. El usuario
decidio una cosa antes de empezar:

- **Tasa fuera del rango: el sistema solo avisa.** Lo marca en rojo, exige que una persona
  escriba el sustento, lo muestra a quien aprueba la emision y no calcula ningun ajuste.

Cerrado en la maqueta (archivo nuevo `maqueta/js/prestamo.js`):

- **Cuando aplica**: el prestamo (tipos 13 y 42) lleva analisis si su tipo supera el tope de
  documentacion, que en los prestamos se mide por el principal (RN-PT-12). Bajo el tope, la
  pestana Analisis lo dice con la cifra en UVT y no pide nada.
- **Factores de comparabilidad** (ET 260-4, num. 1, lit. a): principal y tasa salen de la
  matriz; plazo y garantia, del F4 del cliente; calificacion de riesgo y solvencia del deudor
  las registra el documentador. Si la tasa de la matriz no coincide con la del F4, se marca.
- **Tasas comparables**: se traen de una fuente externa simulada, solo con la autorizacion
  C-EXT del encargo; cada una con fuente y fecha de consulta, y el resultado queda en el
  expediente. Una tasa se rechaza o se restaura con motivo.
- **Rango y veredicto**: el mismo calculo literal del rango intercuartil; el sistema dice si
  la tasa pactada esta dentro o fuera.
- **Confirmacion de una persona** (documentador o gerente). Fuera del rango no se confirma
  sin sustento. Si despues cambian la tasa, el principal, un factor o una tasa comparable, el
  analisis queda Desactualizado y hay que confirmarlo de nuevo.
- **Emision**: chequeo automatico nuevo "Analisis del prestamo" (solo existe si hay un
  prestamo que se documenta). Sin el analisis confirmado, la emision no se aprueba. Con la
  tasa fuera del rango, el panel de la emision muestra el aviso y el sustento con el nombre
  de quien lo escribio.
- **Informe local**: el capitulo 3.2 dice que el metodo y el descarte del F-C3 corresponden
  a la operacion principal y que el prestamo se analiza aparte con PC sobre la tasa; el 3.10
  trae la tasa, el rango de tasas y, si aplica, el sustento; el 4 lo concluye. Los tres
  quedan Desactualizados si cambia el analisis del prestamo (RN-PT-81).

Simulaciones: 6 casos nuevos (PR-01 a PR-06); la temporada pasa de 171 a 175 pasos (el
prestamo de $ 4.400 millones se analiza despues del F-C3 y queda dentro del rango); el paso
que decia "su analisis propio no esta en la maqueta" se corrigio. Manual: caso de uso nuevo
CU-80 y decision E22. Total: 245 casos, todos cumplen; 80 casos de uso; 2.625 capturas.

Decisiones propias de este bloque (interpretacion mia, no de la firma; revisables):

- La fuente de las tasas comparables es una "base de tasas" simulada y usa la misma
  autorizacion C-EXT que los comparables de margen.
- La calificacion de riesgo es una lista corta (AAA a A, BBB, BB, B o inferior, sin
  calificacion) y la solvencia es texto libre. Los dos son obligatorios para confirmar.
- El plazo y la garantia que falten en el F4 se muestran en rojo pero no bloquean: se
  corrigen en el F4.
- Las tasas con fuente y fecha se piden por analogia con RN-PT-65. No se creo ninguna regla
  RN-PT nueva: el analisis del prestamo no tiene regla propia en la nota 13.
- El texto que el informe dice del prestamo es una propuesta de redaccion.

Queda pendiente:

- **Por validar con la firma**: la fuente de las tasas del prestamo, la forma del sustento y
  si la tasa fuera del rango debe tener alguna consecuencia calculada; el nombre de las
  capas C1, C2, C3 y C5; las reglas del cierre y del archivo; lo que puede cada rol nuevo.
- La maqueta sigue analizando con el F-C3 un solo tipo de operacion (el de mayor monto):
  los demas tipos que superen el tope no tienen analisis propio. Solo el prestamo lo tiene.
- Menores y el vault.
- PROYECTOS sigue en la v5: no tiene ninguna de las correcciones de la auditoria.

### 2026-12-22 - Menores de la auditoria (commit 570ca4ee) y manual regenerado

A pedido del usuario ("Seguir con los menores") se repasaron los 20 hallazgos de severidad
C de la tabla y los B que los bloques anteriores dejaron anotados como "sin tocar" (S1-09,
S5-09, S5-10 y S5-19). Primero se comprobo en el codigo cuales seguian vivos.

Ya estaban cerrados por bloques anteriores (comprobado, sin cambios ahora):

- S1-14 (articulo de los topes), S1-16 (grilla: "null.o habil" y "vencido" en un encargo
  presentado), S1-17 (longitud del acuse), S4-23 (cita de RN-PT-82), S7-37 (indicadores MB2
  y Otros), S7-40 (casilla de la naturaleza), S7-46 (cita del contenido del informe local) y
  M-5 (estados y roles).
- S5-09: las acciones de la socia miran a la socia del encargo o a su suplente.
- S5-10: el enlace de aprobacion por celular vence de verdad y la devolucion avisa al
  gerente.
- S5-19 (primera parte): la reasignacion por retiro no deja escoger al revisor ni a la
  socia del mismo encargo.
- S5-20 (primera parte): ya no hay laboratorio dentro de la ficha ni acuse por archivo sin
  camino valido.
- De S2-15: "los cuatro formularios", "F1-F4", quien registra la presentacion, el
  organigrama "por correo" y el paso duplicado. De S5-21: puntos 1, 2, 3, 4, 6 y 7.

Corregido en este bloque:

- **Parametros que no se veian (S1-09)**: la pantalla de Parametros muestra ahora, con su
  fuente, el dia habil del pais por pais, el umbral del pais por pais, la UVT con la que se
  liquidan las sanciones y la sancion minima. En el AG 2026 la UVT de sanciones dice que es
  provisional (la del ano en que se liquide aun no se conoce).
- **Tarifa sin fuente (S1-09)**: cambiar una tarifa de sancion deja la fuente anterior sin
  valor. El sistema pide la norma que trae la tarifa nueva y, sin ella, la socia no puede
  aprobar los parametros. El caso A09 y la historia h1 tienen el paso nuevo.
- **Calendario (S1-18)**: la tabla de plazos por digito sigue al ano que se esta mirando.
- **Segregacion en parametros (S1-18)**: el bloqueo mira a todos los que editaron el
  borrador, no solo al ultimo.
- **Invitado externo (S2-15)**: al escoger "Invitado externo", el ejemplo deja de ser un
  empleado con correo de la empresa y pasa a ser una asesora con correo de tercero.
- **Pais por pais de FARMA DEMOSTRATIVA (S4-21)**: las jurisdicciones del informe incluyen
  ahora a Espana, donde el grupo tiene un vinculado; los ingresos siguen cuadrando con el
  consolidado.
- **Traduccion del informe maestro (S4-22, S7-17)**: el plazo de 20 dias habiles se cita
  del paragrafo del DUR 1.2.2.2.2.1 en la pantalla, la bitacora y el manual.
- **Caso NV-D06 (S5-19)**: el caso decia que Diego tenia dos roles a la vez. Ahora dice lo
  que la prueba hace: Diego paso de documentador a Calidad e intenta cerrar un hallazgo de
  un encargo que el documento. El "por que" describe el control que existe (se compara con
  el documentador del encargo).
- **Tarea de RUT e IFE (S5-20)**: si el cliente no la marca, escala a la socia del encargo
  o a su suplente, no a una persona fija.
- **Pulso del encargo (S5-20)**: dice que las horas del equipo son cifras de ejemplo.
- **Nombre del tablero (S5-21.5)**: las programaciones, el asistente y el tablero usan el
  mismo nombre, "Precios de Transferencia".
- **Devolver una tarjeta (S5-21.9)**: la ventana dice que devolver la tarjeta no revierte
  las compuertas ya aprobadas; eso lo decide la socia con "Revertir C-ARR".
- **Hora Colombia y UTC (S5-21.10)**: la pantalla dice lo que la maqueta hace: cada evento
  se registra con su hora de Colombia y se puede ver en UTC.
- **Paises con convenio (S7-52)**: sale Emiratos Arabes Unidos y entra Republica Checa. La
  lista es de referencia y la pantalla lo dice.
- **Textos (S1-15, S3-17, S1-09)**: el "por que" del semaforo, el de la regla RN-PT-31 y el
  de las tarifas dicen lo que la maqueta hace (ver las diferencias declaradas abajo).

Diferencias declaradas (no se corrigen en la maqueta; quedan dichas para quien desarrolle):

- **Semaforo (S1-15)**: la nota 13 (seccion 9) pide rojo tambien por un pendiente
  obligatorio con mas de 5 dias de atraso y amarillo por cualquier pendiente vencido. La
  maqueta solo usa la holgura y los hallazgos A o B sin resolver. Agregarlo cambia el color
  de casi todos los encargos de ejemplo; se dejo el texto fiel a lo que hay.
- **RN-PT-31 (S3-17)**: la regla pide Tax ID, pais y ciudad del vinculado del exterior. La
  maqueta solo bloquea por el Tax ID; la ciudad no se pide al crear un vinculado.
- **Informe local cuando la DI nace solo por JNC (S1-13)**: el requerimiento trae dos
  formulaciones (la nota 02 exige tamano; la nota 13 y el DUR no). La maqueta sigue la nota
  13. Por validar con la firma.
- **NV-B01 (S5-21.8)**: el caso termina en la reapertura; la correccion del cliente y la
  nueva aceptacion se ven en los casos C07 y PC05, y el caso lo dice.
- **Cifras sin uso (S1-09)**: el tope de omision y el mes de vencimiento estan en los datos
  del ano pero ninguna pantalla ni calculo los usa; no se muestran.

Decisiones propias de este bloque (interpretacion mia, no de la firma; revisables):

- La fuente del umbral del pais por pais (ET 260-5 num. 2) y de la sancion minima (ET 639)
  se muestran con la marca "Verificar con asesor".
- La lista de paises con convenio se ajusto con fuentes publicas consultadas el 2026-12-22
  (una guia tributaria de 2025 y una publicacion de un despacho de abogados); no hubo una
  lista oficial a la mano. Sigue siendo de referencia.
- El ejemplo del invitado externo ("Elena Externa", correo de un dominio ficticio de
  asesores) es inventado.
- En el pais por pais de FARMA se repartieron los ingresos de Mexico entre Mexico y Espana
  para que el total siga igual al consolidado. Cifras ficticias.

Queda pendiente:

- **Por validar con la firma**: lo ya listado en los bloques anteriores (fuente de las
  tasas del prestamo y forma del sustento, capas C1, C2, C3 y C5, reglas del cierre y del
  archivo, alcance de los roles nuevos) y la regla del informe local por JNC (S1-13).
- La maqueta sigue analizando con el F-C3 un solo tipo de operacion por encargo.
- El vault no se toco.
- PROYECTOS sigue en la v5: no tiene ninguna de las correcciones de la auditoria.

### 2026-12-22 - Semaforo completo: pendientes vencidos del cliente (commit 348cfd66) y manual regenerado

A pedido del usuario ("Hacer el semaforo completo") se cerro la diferencia declarada
S1-15: el semaforo del encargo cuenta ahora los pendientes vencidos del cliente, como pide
la nota 13 (seccion 9). El requerimiento no dice de donde sale la fecha de cada pendiente;
el usuario decidio: "Una fecha por encargo".

Como quedo:

- **Fecha limite de insumos**: al activar el encargo el sistema propone una sola fecha
  para que el cliente entregue su informacion, dice como la calculo y la escribe en el
  aviso al cliente (sin cifras). Queda en el panel del encargo, en la bitacora y en el
  portal del cliente.
- **Pendiente vencido**: un formulario que aplica y sigue en manos del cliente (Pendiente,
  En diligenciamiento o Devuelto) despues de esa fecha. Lo enviado deja de contar: desde
  ahi el tiempo es de la firma.
- **Semaforo**: amarillo si hay algun pendiente vencido; rojo si alguno lleva mas de 5
  dias de atraso. Se suman a la holgura y a los hallazgos A o B. El color siempre dice su
  motivo.
- **Cartera**: lista nueva "Pendientes vencidos del cliente", por cliente, con cuantos
  formularios y cuantos dias.
- **Proceso diario**: el dia siguiente a la fecha registra en la bitacora que el cliente no
  entrego y avisa al cliente y al gerente (correo simulado, sin cifras). Una sola vez.
- **Cambiar la fecha**: el gerente o la socia, con motivo obligatorio. Queda el historial y
  el cliente ve la fecha nueva con el porque. Otro rol queda bloqueado y el intento va a la
  bitacora.
- **Formulario devuelto**: si la firma devuelve o reactiva un formulario, ese formulario
  tiene su propio plazo para corregirse y no nace vencido.
- **Parametros**: los cuatro valores (plazo de insumos, plazo de correccion, dias de atraso
  para rojo y holgura para amarillo) son parametros del ano, con su fuente (RF-RPT-05).
- **Encargos de ejemplo**: cada uno tiene su fecha limite (entre el 21 de julio y el 6 de
  agosto de 2026). En reposo los colores no cambian; al adelantar el reloj, los encargos
  cuyo cliente no entrega pasan a amarillo y luego a rojo.
- **Casos nuevos**: IN-01 a IN-09 (43 pasos) y el caso de uso CU-81. Se ajustaron la
  temporada (la activacion, dos saltos de reloj y la cartera final), las historias h2, h3
  y h11 y el caso H09.

Decisiones propias de este bloque (interpretacion mia, no de la firma; revisables):

- **Plazo propuesto**: 30 dias habiles contados desde el dia en que se le piden los
  formularios al cliente (hoy, si algun flujo ya llego a su fecha; si no, el dia en que
  sale el primero). Si esos 30 dias se pasan, la propuesta es el ultimo dia habil que deja
  los dias estimados de elaboracion antes del vencimiento legal. Si el encargo ya va
  tarde, 5 dias habiles.
- **Tope**: la fecha no puede ser anterior a hoy ni llegar al vencimiento legal.
- **Plazo de correccion**: 5 dias habiles para un formulario que la firma devuelve o
  reactiva.
- **Unidades**: el atraso se cuenta en dias calendario; los plazos, en dias habiles.
- **Encargos sin fecha limite** (los ya presentados y las correcciones): no tienen
  pendientes vencidos.
- **Hallazgo B en amarillo**: se conserva. Es un agregado de la maqueta: la nota 13 solo
  nombra el hallazgo A.
- **Recordatorios de RN-PT-24**: siguen mirando solo el vencimiento legal. El aviso de la
  fecha limite de insumos es aparte.
- Los cuatro valores (30, 5, 5 y 5) son de ejemplo.

Queda pendiente:

- **Por validar con la firma**: los cuatro plazos y umbrales del semaforo y la regla de la
  propuesta, ademas de lo listado en los bloques anteriores.
- **Diferencias declaradas que siguen**: RN-PT-31 (solo bloquea por el Tax ID), el informe
  local cuando la DI nace solo por JNC (S1-13) y el caso NV-B01.
- El vault no se toco.
- PROYECTOS quedo en la v6 el 2026-12-22 (subida con OK del usuario, 2.732 archivos): trae todas las
  correcciones de esta seccion y el semaforo completo. Falta que el usuario la abra y la revise.
