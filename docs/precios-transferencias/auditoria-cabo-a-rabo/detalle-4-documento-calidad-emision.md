# Auditoria S4 - documento, calidad, compuertas, emision, presentacion, maestro y CbC

Auditor S4. Solo lectura: no se modifico nada del repositorio ni del vault, no se uso git ni navegador.
Todo lo de la tabla se verifico **leyendo el codigo o el texto**; las rutas de fallo se trazaron sobre el
codigo (no se ejecuto la maqueta). Lo no confirmado va en "Dudas".

**Abreviaturas de ruta**

- `MQ/` = `docs/precios-transferencias/maqueta/js/` (worktree `precios-transferencias-docs-49923c`)
- `MAN` = `docs/precios-transferencias/manual/index.html` (lineas del archivo)
- `CU` = `docs/precios-transferencias/CASOS-DE-USO.md`
- `CAS` = `docs/precios-transferencias/CASOS-SIMULADOR-MAQUETA.md`
- `HIS` = `docs/precios-transferencias/manual/js/historias.js`
- `PQ` = `docs/precios-transferencias/maqueta/js/porque.js`
- `AUD` = `docs/precios-transferencias/AUDITORIA-SIMULACIONES.md`
- `N04`, `N06`, `N09`, `N10`, `N13` = notas 04, 06, 09, 10 y 13 del vault (Capa 12)
- `ML/` = carpeta `Marco Legal` del vault (texto literal de las normas)

**Severidad**: A = induce a error a quien decide o contradice norma/requerimiento; B = incoherencia que
confunde; C = menor. **Clase**: H1 el manual no es la simulacion; H2 la simulacion inventa; H3 incoherencia interna.

## 1. Indice de hallazgos

| ID | Clase | Sev | Titulo |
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

## 2. Detalle

### S4-01 (H2, A) C-AM y C-EXT cambiaron de significado y nadie las aprueba

- **Requerimiento**: N09 L86-87: "**C-AM** archivo maestro | Socio | Insumos del grupo suficientes para el AM" y
  "**C-EXT** consultas externas | Socio o gerente | Autoriza que la IA consulte fuentes externas". N10 L53:
  "C-AM si alcance incluye IM"; N10 L69: "C-EXT si se requieren consultas externas: socio o gerente autoriza".
- **Maqueta**: `MQ/ficha.js` L22: `id: 'C-AM', n: 'Matriz y sujecion'` (ok si la matriz no tiene errores A);
  L23: `id: 'C-EXT', n: 'Analisis economico'` con `comps.length >= 3 && !sinFuente.length && !!e.justMetodo`.
  `MQ/sistema.js` L40: "'C-AM': 'Aprobado si la matriz no tiene errores A...'". `MQ/data.js` L237 pone C-AM en el
  flujo de la **DI** ("Matriz y sujecion (compuerta C-AM)", rol T-GER) y el flujo del informe maestro (L248-252) no la tiene.
- **Manual**: CU L85 "C-EXT no pasa (RN-PT-61)"; CU L86 "un comparable sin fuente bloquea C-EXT (RN-PT-65)";
  MAN L2316 "C-EXT queda en verde porque el F-C3 guardado... es su condicion; sin C-EXT no hay C-EMI".
- **Por que es hueco**: son dos compuertas con dueno (socio / socio o gerente) convertidas en chequeos automaticos de
  otra cosa. Se pierden los dos controles reales: (a) que un socio decida si los insumos del grupo alcanzan para el
  informe maestro, y (b) que alguien autorice que la IA salga a fuentes externas. N13 amarra RN-PT-61 y RN-PT-65 a
  los **nodos** IL-3.2 e IL-3.4 (L81, L85), no a C-EXT. El minimo de "3 comparables" no tiene fuente en N13 ni en el marco legal.
  No esta reconocido en AUD.
- **Correccion**: devolver a C-AM y C-EXT el significado de N09/N10 (con aprobador y registro), y renombrar los
  chequeos automaticos (p. ej. "Matriz validada" y "Analisis economico completo") sin codigo de compuerta; quitar o
  marcar [PROPUESTA] el minimo de 3 comparables.

### S4-02 (H2, A) Publicar no revalida nada

- **Maqueta**: `MQ/doc.js` L252-261, `fPublicar` solo mira tres cosas: rol T-GER, `if (!e.aprobadoPor)` y que no
  haya version publicada. No consulta la compuerta, el estado del documento, los hallazgos, los residuos ni el paquete DI.
  `M.marcarDesact` (`MQ/doc.js` L117-129) pone secciones y paquete en Desactualizado y `e.doc.verificado = false`, pero
  no toca `e.aprobadoPor`. El hallazgo A automatico del cotejo (`MQ/doc.js` L237) se agrega sin pasar por
  `novHallazgoPost`, que es lo unico que revoca C-EMI (`MQ/novedades.js` L273-276, solo para hallazgos registrados a mano).
  `aprobadoPor` solo se limpia en `MQ/novedades.js` L236 y L276.
- **Rutas (trazadas en el codigo, no ejecutadas)**: (1) socia aprueba C-EMI; el documentador rechaza un comparable
  (`MQ/ficha.js` L326, sin bloqueo posterior a la aprobacion); RE, 3.10 y 4 quedan Desactualizados; el gerente pulsa
  "Publicar version" y sale la version 1 "inmutable". (2) socia aprueba; se cambia el metodo en la matriz de la DI;
  se publica: el paquete DI y el informe local dicen metodos distintos; si alguien corre la verificacion se crea el
  hallazgo A y aun asi se puede publicar. (3) el paquete 1125 Desactualizado nunca bloquea (su estado solo se lee en
  `MQ/doc.js` L121-122 y en la pastilla de `MQ/ficha.js` L239).
- **Manual / requerimiento**: MAN L2337 "la garantia de que nadie podra alterarla"; N13 L101 (RN-PT-81), L106
  (RN-PT-86 "antes de Candidato"), L107 (RN-PT-87 "Bloquea C-EMI si hay A"); N10 L88-90.
- **Por que es hueco**: la version que el cliente presentara puede salir con cifras viejas o con la diferencia AL-DI
  que el art. 260-11 sanciona como inconsistencia, y la maqueta muestra la compuerta C-EMI en rojo mientras deja publicar.
- **Correccion**: `fPublicar` debe exigir `M.gate(e,'C-EMI').ok` y paquete vigente; cualquier cambio de dato canonico
  o hallazgo A (manual o automatico) despues de la aprobacion debe devolver C-EMI a Pendiente; agregar el caso al manual.

### S4-03 (H2+H3, A) La firma "presenta ante la DIAN" y el sistema fabrica los acuses

- **Requerimiento**: N09 L46 "**Fuera de alcance**: presentar ante la DIAN"; N10 L101-103 "El cliente carga el acuse
  al expediente", "Cliente carga los acuses"; N06 L97 "(lo hace el cliente)".
- **Maqueta**: `MQ/ficha.js` L96, boton "Presentar (simulado)" siempre visible en la cabecera de la firma;
  `MQ/ficha.js` L199 genera `'Acuse DIAN ' + (91000000 + M.ri(0, 899999)) + ' (simulado)'` para cada obligacion y
  L200 deja el encargo en Presentado. `MQ/data.js` L240, L247 y L252: ultimo paso de los flujos DI, IL e IM
  "Presentar (simulado) y cargar acuse", `rol: 'T-GER'`.
- **Manual**: CAS L789-797 (caso G03, "Lo hace: Sofia Socia (T-SOC)"): "simula la presentacion generando un acuse por
  obligacion"; CU L13 "T-SOC ... registra la presentacion"; pero CU L122 (CU-44) dice que lo hace el Administrador del
  cliente y MAN L2503 "ECOREX no presenta ante la DIAN: registra lo que el cliente presento".
- **Por que es hueco**: tres actores para el mismo acto (socia en G03/G04/OP05, gerente en los flujos, cliente en
  CU-44 y la temporada). Un lector del caso G03 concluye que el sistema presenta y obtiene acuse, lo que el producto
  real no puede hacer y la presentacion exige la firma electronica de quien representa al contribuyente
  (`ML/` Res227 1.6.4.9). La palabra "simulado" no dice que la funcion no existira.
- **Correccion**: quitar el boton y el paso del flujo; dejar un solo camino (el cliente carga el acuse, o la firma lo
  registra en su nombre con el soporte); rehacer G03, G04 y OP05 con ese camino; corregir CU L13.

### S4-04 (H2, A) "Presentado" sin publicacion

- **Maqueta**: `MQ/forms.js` L415: paso 2 del portal `!pub ? 'lock'` y paso 3 `!emi ? 'lock'`: el paso 3 (acuses) se
  abre con C-EMI aunque el paso 2 (entregables) siga bloqueado. `cargarAcuse` (`MQ/doc.js` L417-426) y `fPresentar`
  (`MQ/ficha.js` L197) solo piden `aprobadoPor`; ninguna exige `e.doc.pub`. `MQ/prog.js` L87: arrastrar la tarjeta a
  "Presentado" solo pide `aprobadoPor`.
- **Requerimiento**: N10 L89-92: C-EMI, luego P-14 "Gerente publica", luego P-15 "Cliente descarga", y solo despues
  los pasos legales del cliente (N10 sec. 6).
- **Por que es hueco**: el expediente puede decir que se presento un informe que el cliente nunca recibio por el
  portal; se rompe la prueba de que version se presento (el fin de la version inmutable con huella).
- **Correccion**: exigir version publicada (y descargada, si se quiere) antes de aceptar acuses; ligar cada acuse a
  la version publicada.

### S4-05 (H2+H3, A) Acuse: regla sin fuente, acuses propios de 8 digitos y validacion que no existe

- **Regla sin fuente presentada como hecho**: `MQ/doc.js` L420 `if (!/^\d{9,14}$/.test(v))`; MAN L2488 "longitud
  propia de los acuses de la DIAN" (`PQ` L2362); HIS L2279 "un acuse de la DIAN tiene de 9 a 14 digitos". En el vault
  no hay ninguna norma ni nota con ese largo (`ML/` Res227 1.6.4.2 y 1.6.4.6 solo hablan de estado "EXITOSO",
  "exitoso" o "recibido"). CAS L1876 si la rotula "Regla de la maqueta".
- **Incoherencia**: el boton de la firma genera acuses de **8** digitos (`MQ/ficha.js` L199; CAS L806 "Acuse DIAN
  91175478 (simulado)"), que la misma regla rechazaria, y la temporada rechaza justo "uno de 8 digitos" (HIS L2258).
  La semilla genera de 9 (`MQ/data.js` L206).
- **Validacion que el manual afirma y el codigo no hace**: CAS L2847-2848 (NV-F03): "el estado Presentada solo nace
  con un acuse valido" y "El sistema lee del acuse el NIT, el ano y el numero de formulario". En el codigo,
  `novAcuseArch` (`MQ/novedades.js` L866-873) compara contra un acuse fijo `{ nit: '999000077', ag: e.ag - 1, form:
  '110' }` y siempre rechaza; el camino normal (`MQ/doc.js` L417-426) acepta cualquier numero, sin archivo, sin NIT,
  sin ano, sin formulario y sin fecha. No hay control de rol en `cargarAcuse` (la tabla de roles de `MQ/sim.js`
  L2369-2389 solo la usa el auditor de simulaciones).
- **Fecha de presentacion**: la oportunidad solo se calcula en el boton de la firma, con la fecha del clic
  (`MQ/ficha.js` L202; `MQ/operacion.js` L66-75). El camino del cliente no pide fecha: un acuse cargado el 30 de
  septiembre de una presentacion del 14 queda sin fecha, y una extemporanea no se marca. Ademas usa `e.vence`
  (septiembre) para todas las obligaciones, incluido el pais por pais.
- **Por que es hueco**: el estado "Presentada" es la prueba de cumplimiento que ve la socia; hoy nace de teclear
  9 digitos cualesquiera.
- **Correccion**: pedir el soporte (PDF del acuse o del formulario presentado) con fecha de presentacion; leer NIT,
  ano y formulario y compararlos; quitar la regla 9-14 o marcarla [Verificar]; calcular la oportunidad con la fecha
  del acuse y el vencimiento de cada obligacion.

### S4-06 (H2, A) La notificacion del pais por pais queda con el plazo del informe

- **Norma (texto del vault)**: `ML/` Res227 1.6.4.5 L42 (par. 1): los obligados a la DI notifican "diligenciando las
  casillas de la 37 a la 44" del Formulario 120; L46 (par. 2): los no obligados envian el formato por correo "en las
  mismas fechas establecidas en el numeral 1 del articulo 1.6.1.13.2.29" (septiembre, por NIT). El 10.o dia habil de
  diciembre es solo del **informe** (num. 2; N04 L118; N13 L43 RN-PT-21).
- **Maqueta**: `MQ/data.js` L253-256, flujo `'FLW-PT-CBC'` "Informe pais por pais (notificacion)" con paso "Notificar
  (casillas 37-44 del F120)", y L270 `var vence = k === 'CBC' ? e.venceCbc : e.vence` con disparo 30 dias antes
  (L263). `MQ/ficha.js` L69 usa la misma fecha en el panel de obligaciones y L72 remata "CbC: 10.o habil de diciembre".
- **Manual**: CU-68 (MAN L2757-2778) explica la notificacion y **no dice cuando vence**; CU-67 solo da el plazo del informe.
- **Por que es hueco**: para la entidad que solo notifica (la mayoria), la tarea aparece unos tres meses despues del
  F120 en el que van las casillas; para la que no declara DI (caso CB05), el sistema avisaria en noviembre de una
  notificacion que vencio en septiembre. El mismo flujo no tiene pasos para quien si **presenta** el informe (tabla,
  XML, presentacion en diciembre) y pone a "Notificar" al gerente de la firma.
- **Otros efectos**: el estado de la obligacion CbC es siempre `'Notificada'`, incluso si el modo es "Presenta"
  (`MQ/doc.js` L421; `MQ/ficha.js` L199), y se exige un acuse aparte para el CbC (CAS L1869-1877, "Cargar el acuse de
  CbC") aunque la notificacion en casillas va dentro del F120.
- **Correccion**: separar dos obligaciones: "Notificacion CbC" (vence con la DI o en las fechas del num. 1; sin acuse
  propio cuando va en el F120) e "Informe CbC" (solo si presenta; 10.o habil de diciembre; estado Presentada). Decir el
  plazo de la notificacion en CU-68.

### S4-07 (H2, A) Informe maestro y pais por pais fuera de calidad, C-EMI y publicacion

- **Maqueta**: `M.imEstado`, `M.cbcVal` y `M.cbcNotifFalta` solo se usan dentro de `MQ/maestro.js` y en los chequeos
  de `MQ/sim.js`; no aparecen en `M.gates` (`MQ/ficha.js` L12-26), `fAprobar` (L182-194), `fPublicar` ni
  `cargarAcuse`. La compuerta C-EMI solo mira el informe local (`docOk = !needIL || ...`, L19). Los archivos
  publicados (`MQ/doc.js` L249-250) son informe local, matriz y rango y paquete DI: **no hay informe maestro**.
- **Consecuencia trazada**: un encargo con IM en el alcance y los cinco bloques en Pendiente se aprueba, se publica y
  llega a "IM Presentada" con solo teclear un numero.
- **Documentos**: `MQ/data.js` L250-251 promete "Redaccion IM-1 a IM-5 y QA" y luego C-EMI. N13 L110 (RN-PT-90) pide
  cobertura "IL-x / IM-x"; `REGLAS-NOTA13.md` L50 dice "El informe maestro (IM-1 a IM-5) queda para la ola C" y
  `MAESTRO-CBC.md` (la ola C) no trae esa cobertura. N13 L100 (RN-PT-80): "AL, AM y DI leen cifras solo de la HDC".
- **Por que es hueco**: el informe maestro es documentacion comprobatoria con la misma sancion que el local; hoy no
  pasa por revisor, cotejo, residuos, marca de agua ni socio.
- **Correccion**: meter el estado del IM (y del CbC cuando presenta) en C-EMI y en la publicacion; publicar el PDF del
  IM; aplicar al IM las mismas reglas del documento (marcas, residuos, cobertura IM-x, revision de calidad).

### S4-08 (H2, A) Aprobar un bloque del maestro "valida" sola la cifra marcada

- **Maqueta**: `MQ/maestro.js` L85, dentro de `imApr`: `n.texto = n.texto.replace(/\[\[validacion: ([^\]]+)\]\]/g,
  '$1 (validado con su fuente)')`. La marca que el propio borrador pone en el IM-2 (L66, "factores clave de beneficio
  segun el F1 y el F6") se convierte en "(validado con su fuente)" sin que nadie valide nada. Quien redacta y quien
  aprueba pueden ser la misma persona (`R_DOC` en L73 y L83) y no hay paso de "aceptar" ni revision.
- **Requerimiento / manual**: N13 L102 (RN-PT-82), L104 (RN-PT-84), L106 (RN-PT-86, "[[validacion]] = 0"). En el
  informe local la regla si se cumple (`MQ/doc.js` L213 bloquea aprobar con marcas). `MAESTRO-CBC.md` L21 y MAN L2144:
  "la aprueba el documentador o el gerente".
- **Por que es hueco**: es exactamente el riesgo que la marca existe para evitar: texto de IA que queda con sello de
  "validado" sin fuente. Ademas contradice el comportamiento del informe local en la misma maqueta.
- **Correccion**: `imApr` debe bloquear con marcas abiertas igual que `ndApr`, exigir aceptacion previa y un aprobador
  distinto de quien redacto.

### S4-09 (H1+H2, A) "Validar con fuente" no exige cifra ni RI

- **Manual**: MAN L1977 (`PQ` L2594): "Validar con fuente exige cifra y RI porque la trazabilidad de cada numero al
  expediente es lo que sostiene el informe".
- **Maqueta**: `MQ/doc.js` L205-207: `M.promptModal('Validar la cifra con su fuente', ..., sugFuente(...), function
  (v) {...})` reemplaza la marca por **cualquier** texto; `MQ/grid.js` L564 solo exige que no este vacio. El campo llega
  precargado con `'8 % segun los estados financieros 2025 y 2024 (' + RI + ')'` (`MQ/doc.js` L50-54), un valor fijo que
  no sale de los datos del encargo; basta pulsar Guardar. La bitacora anota "Marca de validacion ... resuelta".
- **Por que es hueco**: el manual afirma un control (cifra + RI) que no existe, y la pantalla ensena que el sistema
  propone la cifra "validada". En la realidad eso es una IA entregando una cifra que nadie cotejo: el caso que N13 L102
  prohibe. HIS L1794 ("Diego valida cada cifra con su fuente del expediente") describe lo que deberia pasar, no lo que la pantalla exige.
- **Correccion**: pedir por separado la cifra y el RI-nn (selector del expediente), no precargar valor, y guardar
  quien valido; o decir en el manual que la validacion es texto libre.

### S4-10 (H1, A) El cotejo AL-DI es mas angosto de lo que dice el manual

- **Manual**: MAN L2031, CAS L1552 y `PQ` L686: "el sistema compara metodo, PLI, rango y montos de la matriz 1125
  contra el informe"; MAN L2034 "RN-PT-87 coteja AL y DI campo por campo".
- **Maqueta**: `MQ/doc.js` L109-116: `M.cotejo` toma **una** operacion (`M.opPrincipal`, L46: la de mayor monto que
  no sea prestamo) y compara `o.metodo !== n.met` y el indicador. Ni rango, ni montos, ni las demas operaciones.
  CU L100 lo dice bien: "si el metodo o el PLI difieren" (incoherencia entre CU y manual).
- **Requerimiento**: N04 L138 "Operaciones, montos, metodo, PLI, rango, tipo de vinculacion y deducibilidad"; N10
  L76-78: la verificacion global incluye "cifras entre capitulos", "operaciones matriz = operaciones analizadas" y
  "unidad de entidad". Nada de eso se revisa y aun asi la bitacora dice "Verificacion cruzada sin diferencias ...
  (RN-PT-86)" (`MQ/doc.js` L243). AUD reconoce solo que no se simula la "unidad de entidad".
- **Por que es hueco**: una diferencia de monto o de rango entre el informe y la declaracion pasa como "sin
  diferencias"; el lector cree que el control cubre lo que el art. 260-11 castiga.
- **Correccion**: ampliar el cotejo a todas las operaciones y campos de N04 L138, o reescribir MAN L2031, CAS L1552 y
  `PQ` L686 con lo que de verdad se compara y rotular el resto como pendiente.

### S4-11 (H2+H3, B) Cobertura legal nominal

- **Maqueta**: `MQ/reglas.js` L479-481: mapa fijo `NUMS` de los 30 numerales a 11 nodos; L484: "Cubierto" si el nodo
  existe en la version anclada, sin mirar su contenido. Ejemplos: IL-2.1 a IL-2.5 (analisis de mercado) y IL-1.3
  (competidores) van al nodo 2.2 "Actividad y negocio", cuya plantilla son dos frases y cuya norma declarada es solo
  "(IL-1.2)" (`MQ/doc.js` L26); IL-3.4 a IL-3.9 van al 3.10 "Rango y resultado", una frase con el rango (L31).
- **Manual**: MAN L2111 "El mapa de cobertura cruza los 30 numerales del informe local con los nodos"; CAS L3485.
- **Requerimiento**: N04 L87-88: la correspondencia nodo-numeral "se guarda en la ficha de construccion del nodo
  (campo 'Normas citadas')"; N04 L84-86: la estructura de la firma tiene numerales 2.1 a 2.13 y 3.1 a 3.10.
- **Por que es hueco**: el mapa da 29 de 30 en verde aunque el documento no tenga analisis de mercado, comparables
  ni ajustes; el control dice "cubierto" de algo que no esta escrito. Y el mapa contradice la norma que cada nodo declara.
- **Correccion**: derivar la cobertura del campo de normas de cada nodo de la biblioteca; avisar en pantalla y en el
  manual que la biblioteca de la maqueta es reducida; no dar por cubierto un numeral con un nodo que no lo cita.

### S4-12 (H3, B) Articulo que no existe en el marco legal

- **Maqueta**: `MQ/doc.js` L23: `'Decreto 1625 de 2016, art. 1.2.2.5.3 (contenido del informe local)'`;
  `MQ/reglas.js` L489: "30 numerales del DUR 1.2.2.5.3 (RN-PT-90)".
- **Vault**: en `ML/02 Decreto 1625 de 2016 DUR` el contenido del informe local esta en 1.2.2.2.1.1 a 1.2.2.2.1.5; no
  hay ningun 1.2.2.5.3. CAS L3485 cita "DUR 1.2.2.2.1.1 (nota 04)" para lo mismo.
- **Por que es hueco**: la pantalla muestra como norma citada del resumen ejecutivo un articulo que no esta en la
  base normativa del proyecto, justo en el campo que el requerimiento pide llenar "de la biblioteca, no de memoria".
- **Dentro del vault**: N04 L32 ubica el resumen ejecutivo en "(1.2.2.2.1.3 encabezado)", pero el texto literal lo
  trae el art. 1.2.2.2.1.2 "RESUMEN EJECUTIVO" (`ML/` DUR 1.2.2.2.1.2 L30); el 1.2.2.2.1.3 es el analisis funcional.
- **Correccion**: reemplazar por 1.2.2.2.1.1 a 1.2.2.2.1.5 (1.2.2.2.1.2 para el resumen ejecutivo) en los dos
  sitios y corregir N04 L32.

### S4-13 (H2, B) Biblioteca publicada sin aprobacion del socio

- **Requerimiento**: N10 L32: "RF-MET-08: solo T-MET publica; socio aprueba cambios".
- **Maqueta**: `MQ/doc.js` L510-517 (`bibSave`): Metodologia guarda y sale "Biblioteca v... publicada"; L524-529
  (`aceptarProp`): aceptar una propuesta sube la version. No hay paso del socio.
- **Manual**: MAN L1894 y CAS L957 "Metodologia agrega el subtitulo y publica la v4"; CAS L1652 cita "RF-MET-08: solo
  Metodologia publica" y omite la segunda mitad de la regla.
- **Por que es hueco**: la biblioteca define que dice cada informe nuevo; el requerimiento puso ahi un segundo par de
  ojos y la simulacion lo quito citando la misma regla.
- **Correccion**: estado "Propuesta" hasta que un socio apruebe; ajustar CU-33, A08 y G10.

### S4-14 (H2+H1, B) Modelo de calidad recortado

- **Requerimiento**: N10 L86 "hallazgos C1..C6, severidad A-D"; N10 L121 "Hallazgo | Abierto, Cerrado, Parcial,
  Aceptado con motivacion"; N09 L88: C-EMI con "sin hallazgos A abiertos, o aceptacion motivada".
- **Maqueta**: `MQ/ficha.js` L143: severidad `<option>A</option><option>B</option><option>C</option>`; estados solo
  Abierto y Cerrado (L151, L168); `fAprobar` (L186-187) no tiene salida de aceptacion motivada; no hay capas. El boton
  "Hallazgo" (L133) y `saveHallazgo` (L146-155) no revisan el rol: cualquier usuario de la firma registra un hallazgo.
- **Manual**: MAN L2241 "B da amarillo y C o D no lo cambian" (no hay D que elegir); MAN L2249 cita "PRO-RAL-01";
  CU-39 y CU-40 ponen como actor a Calidad. AUD L343-344 afirma que "los estados del Anexo B ... se usan en ...
  entregables, hallazgos y compuertas".
- **Por que es hueco**: quien decida con esta maqueta no ve que existe la salida "aceptado con motivacion" (una
  decision del socio con rastro) ni la revision por capas; y la auditoria previa da el punto por cubierto.
- **Correccion**: agregar D, Parcial y Aceptado con motivacion (con motivo y socio), restringir el registro a Calidad
  o decir que es abierto, y corregir la frase de AUD.

### S4-15 (H1, B) Detector de residuos

- **Manual**: MAN L2063/L2066 y CAS L1571: "(nombres de otros clientes, resaltados, codigos internos tipo F3.1, notas)".
- **Maqueta**: `MQ/doc.js` L99-108: solo la expresion `/\bF\d\.\d+\b/` y nombres de otros clientes; no hay
  resaltados ni notas. Solo recorre los nodos del informe local (no el maestro). "Quitar residuos" (L217-220) los borra
  de un clic.
- **Por que es hueco**: el manual copia el texto de N13 L108 como si la maqueta lo hiciera completo.
- **Correccion**: alinear el texto del manual con lo que se detecta o ampliar el detector.

### S4-16 (H2, B) IM-2: productos del grupo "traidos de la MAT"

- **Norma**: `ML/` DUR 1.2.2.2.2.3 L34: "los cinco (5) principales productos y/o servicios **del grupo** en terminos de
  ventas" y los que superen el 5 % "de las ventas del grupo".
- **Maqueta**: `MQ/maestro.js` L124-125: seis productos fijos y la bitacora "traidos de la MAT (ventas por producto,
  simulado)". La MAT tiene diez hojas y ninguna de ventas por producto (`MQ/forms.js` L135); es la matriz de
  operaciones de la entidad local con sus vinculados.
- **Manual**: MAN L2158 (`PQ` L2436): "los productos y su participacion ya estan en la matriz"; CAS L3550.
- **Por que es hueco**: se presenta como reutilizacion de un dato que la MAT no tiene y que ademas es del grupo, no
  de la entidad colombiana; en la realidad lo entrega la matriz del grupo (F6 o el propio informe maestro).
- **Correccion**: pedir la lista en el F6 (o un anexo del grupo) y decirlo asi; quitar "de la MAT".

### S4-17 (H2+H3, B) Pais por pais: regla del num. 3 y fuente del umbral

- **Norma**: `ML/` DUR 1.2.2.2.3.3 L48: "3.1. Que de manera conjunta tengan una participacion en los ingresos
  consolidados ... igual o mayor al veinte por ciento (20%)"; L58: umbral de 81.000.000 UVT.
- **Maqueta**: `MQ/maestro.js` L199-211: con el rol "falla" (num. 3) basta superar el umbral; no se pregunta la
  participacion del 20 % ni las excepciones. N04 L109-111 tambien lo omite (el hueco nace en la nota).
- **Manual**: MAN L2710-2711. Y MAN L2714 (`PQ` L2439): "la Res. 227 exige presentar unicamente si los ingresos
  consolidados llegan a 81.000.000 UVT": en el vault el umbral esta en el ET 260-5 y el DUR 1.2.2.2.3.3, no en la Res. 227.
- **Por que es hueco**: la conclusion "Presenta" del num. 3 puede ser falsa; y un "por que" cita la norma equivocada.
- **Correccion**: agregar la condicion 3.1 (y dejar [Verificar] las demas); corregir la cita del paso.

### S4-18 (H2, B) "Un solo informe maestro del grupo: lo presenta el grupo"

- **Maqueta**: `MQ/maestro.js` L158 "Un solo informe maestro del grupo (lo prepara la matriz)"; L74 "El informe
  maestro lo presenta el grupo: no se redacta aqui"; L111. Adjuntar un PDF da por cubiertos los cinco bloques (L118),
  sin revisar contenido ni idioma.
- **Manual**: CU L104 "Si el grupo presenta un solo informe, se adjunta y cubre los cinco bloques"; CAS L3610 cita "DUR
  1.2.2.2.2.1 (nota 04)".
- **Vault**: la frase solo esta en N04 L92-93; el texto literal de `ML/` DUR 1.2.2.2.2.1 no la trae. La obligacion de
  presentar el IM sigue siendo del contribuyente colombiano (N10 L103, N06 L97).
- **Por que es hueco**: "lo presenta el grupo" se lee como que la entidad local no presenta; y la base citada no
  contiene la regla.
- **Correccion**: redactar "el grupo lo prepara; la entidad colombiana lo presenta"; citar N04 como fuente o marcar
  [Verificar]; exigir idioma y verificacion de cobertura del PDF adjunto.

### S4-19 (H3, B) Estados del encargo y de la obligacion

- **Requerimiento**: N10 L113: "... Emision aprobada, Entregado, Cerrado, Archivado"; N10 L123: obligacion "No
  aplica, Pendiente, Documentada, Entregada al cliente, Presentada (acuse), Corregida".
- **Maqueta**: `MQ/data.js` L232: siete columnas que terminan en "Aprobacion (C-EMI)" y "Presentado". Publicar no
  cambia la etapa (`MQ/doc.js` L252-261): no hay "Entregado". La obligacion salta de Pendiente a Presentada/Notificada
  (`MQ/doc.js` L421), sin Documentada ni Entregada al cliente. "Cerrado" solo existe como salida lateral del cliente que
  se retira (`MQ/novedades.js` L179).
- **Auditoria previa**: AUD L343-344 reconoce "7 columnas" pero afirma que los estados del Anexo B se usan en entregables.
- **Por que es hueco**: no se puede ver en la cartera que encargos ya se entregaron y esperan presentacion del
  cliente, que es el tramo donde corre el plazo legal.
- **Correccion**: agregar Entregado (al publicar) y los estados de obligacion de N10 L123, o declarar el recorte.

### S4-20 (H3, B) "5 compuertas" en la auditoria previa

- **Texto**: AUD L341: "las 5 compuertas de la nota 10 (C-ADM, C-ARR, C-COL, C-EMI, C-EXT)".
- **Vault**: N10 L131: "compuertas C-ARR, C-AM, C-EXT, C-EMI". C-ADM y C-COL son roles del cliente (CU L122).
  `MQ/sistema.js` L250 dice "las compuertas C-ARR, C-AM y C-EMI son gateways" (omite C-EXT).
- **Por que es hueco**: la auditoria que debia verificar el proceso conto roles como compuertas y dejo fuera C-AM;
  por eso S4-01 no se detecto.
- **Correccion**: corregir la linea y repetir esa verificacion contra N09 L83-88.

### S4-21 (H3, C) Semilla de FARMA DEMOSTRATIVA

- `MQ/core.js` L11: hoy es 15-jul-2026. `MQ/maestro.js` L331: bloques del IM aprobados el `'2026-08-20'`; L338: XML del
  CbC generado el `'2026-11-30'`; el encargo ya esta "Presentado" (`MQ/data.js` L140-145).
- `MQ/data.js` L206 deja el CbC sembrado como "Presentada"; los caminos vivos lo dejan "Notificada" (`MQ/doc.js` L421).
- Vinculados de la semilla: Peru y Espana (`MQ/data.js` L142); jurisdicciones del CbC: Colombia, Mexico y Peru
  (`MQ/maestro.js` L334-336). Razon social "S.A." (`MQ/data.js` L141) y "S.A.S." (`MQ/maestro.js` L329-334).
- MAN L2769 lo presenta como "una matriz colombiana con todo presentado": el informe pais por pais figura presentado
  cinco meses antes de su plazo y con un XML fechado despues de hoy.
- **Correccion**: fechas anteriores a hoy, mismas entidades en vinculados y jurisdicciones, y el estado que corresponda.

### S4-22 (H3+H1, C) Traduccion oficial del informe maestro

- `MQ/maestro.js` L102 y L162 y MAN L2192 citan "DUR 1.2.2.2.1.1". El texto de los 20 dias habiles esta en el
  PARAGRAFO de `ML/` DUR 1.2.2.2.2.1 (L34); el error viene del encabezado de N04 L16-23.
- CAS L3569 y `PQ` L989: "lo deja en el calendario del encargo". En el codigo la fecha solo se guarda en `im.trad`
  y se pinta como pastilla en la pestana (`MQ/maestro.js` L101, L163); no llega a programaciones ni al calendario.
- El calculo si es correcto: 20 dias habiles desde el 01/10/2026 dan 30/10/2026 (12 de octubre festivo).
- **Correccion**: citar 1.2.2.2.2.1 par.; crear la tarea con vencimiento o quitar la frase.

### S4-23 (H3, C) RN-PT-85 por RN-PT-82

- HIS L1726: "no se puede con marcas pendientes (RN-PT-85)". La regla de las marcas es RN-PT-82 (N13 L102;
  `MQ/doc.js` L213 "RN-PT-82: ..."); RN-PT-85 es la de insumos (N13 L105).
- **Correccion**: cambiar la cita en el paso de la temporada.

## 3. Dudas (sospechas sin confirmar)

1. **Largo real de un acuse de la DIAN**: no hay norma ni nota en el vault; no puedo confirmar ni negar "9 a 14 digitos".
2. **UVT del umbral de 81.000.000**: la maqueta convierte los ingresos consolidados del ano anterior con la UVT del
   ano gravable del encargo (`MQ/maestro.js` L207, `MQ/legal.js` L140). El DUR 1.2.2.2.3.3 (L42, L58) no dice que UVT; sin confirmar.
3. **Quien aprueba una seccion del informe local**: en la maqueta el mismo documentador redacta, acepta y aprueba
   (`MQ/doc.js` L201, L211-216, sin control de rol; CU L99). N10 L73 dice "En edicion (documentador) -> En revision ->
   Aprobado" sin nombrar al aprobador; no puedo afirmar que deba ser otra persona.
4. **Que entrega la DIAN al notificar por correo** (par. 2 del 1.6.4.5): la maqueta pide un "acuse" numerico tambien en
   ese caso; el vault no dice si existe radicado.
5. **Citar "Res. 227 art. 1.6.4.5 y 1.6.4.6" para las casillas 37-44** (`MQ/maestro.js` L302, MAN L2778, N04 L128): en
   el vault el 1.6.4.6 es el procedimiento del informe local y maestro; parece sobrar, no lo confirme contra la resolucion completa.
6. **Tolerancia del 1 % y "errores A" del pais por pais** (`MQ/maestro.js` L214-220): la maqueta los rotula "de la
   maqueta" (MAN L2729; `MAESTRO-CBC.md` L38), asi que no enganan, pero no tienen fuente; al construir habria que
   reemplazarlos por las validaciones del formato de la DIAN.
7. **Rutas de S4-02**: estan trazadas en el codigo; no se ejecutaron en el navegador (prohibido en esta auditoria).
8. **"Un solo informe maestro del grupo"**: no encontre la base en el texto del DUR del vault; puede estar en otra
   norma no copiada.

## 4. Revisado y sin hueco

- **C-EMI**: solo T-SOC, nunca el documentador (`MQ/ficha.js` L184-185), y solo el socio del encargo o su suplente
  vigente (`MQ/operacion.js` L199-207); la aprobacion desde el celular llama a la misma funcion (L298). Coincide con
  N13 L118 y con CU-41, CU-42, CU-71 y CU-72.
- **Bloqueos de C-EMI al aprobar**: hallazgo A abierto, residuos y documento fuera de Candidato (`MQ/ficha.js`
  L186-191). El hueco esta despues de aprobar (S4-02), no en el acto de aprobar.
- **Hallazgo A registrado a mano tras aprobar** revoca C-EMI antes de publicar (`MQ/novedades.js` L273-276).
- **Hallazgos**: RI-nn obligatorio (`MQ/ficha.js` L148; N13 L116); solo Calidad cierra y con evidencia (L157-168);
  semaforo A rojo, B amarillo (N13 L117).
- **Documento local**: no se redacta sin insumo (`MQ/doc.js` L190, RN-PT-85); no se aprueba con marcas (L213,
  RN-PT-82); la verificacion exige todo aprobado y cero marcas (L229-231); un residuo impide Candidato (L242).
- **Version publicada**: no se sobrescribe (`MQ/doc.js` L257); una version nueva limpia la aprobacion (`MQ/novedades.js` L236).
- **Solo el gerente publica** (`MQ/doc.js` L254), como P-14 de N10 L90.
- **Plazos**: DI, IL e IM el mismo dia de septiembre por NIT; informe CbC el 10.o dia habil de diciembre (15/12/2026
  para AG 2025, N04 L118-120; CU-05); sancion del CbC por art. 651 (`MQ/maestro.js` L287; N04 L122).
- **Sujecion al informe maestro**: informe local + grupo multinacional (N04 L92; N13 L32).
- **Traduccion**: 20 dias habiles bien contados (ver S4-22).
- **Rotulos de simulacion**: IA simulada, XML "ilustrativo", correo "no se envia" y contenido de casillas [Verificar]
  estan dichos en pantalla y en el manual (MAN L1992, L2744, L2778); AUD ya lo reconoce.
- **Portal del cliente**: el texto del paso 3 dice que quien presenta es el cliente (`MQ/ficha.js` L116), coherente
  con N10 sec. 6 (el problema es el boton de la firma, S4-03).
- **Hito RUT e IFE** (N13 L45, RN-PT-23): existe como tarea del cliente en las novedades (`MQ/novedades.js` L860).
