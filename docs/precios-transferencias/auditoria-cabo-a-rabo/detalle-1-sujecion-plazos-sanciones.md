# Auditoria 2 - Auditor 1: parametros, sujecion, vinculados/JNC, vencimientos, sanciones, alta

Alcance: parametros del ano, sujecion, vinculados y jurisdicciones no cooperantes (JNC), vencimientos y calendario, sanciones, alta del cliente y del encargo. Solo lectura; nada se modifico en el repo ni en el vault.

Metodo: lei el codigo de la maqueta, las notas 02, 06, 07, 13 y 16 del vault y el texto literal del Marco Legal (ET 260-11, 639, 640; DUR 1.2.2.1.2 y 1.2.2.2.3.3; D. 2229/2023 art. 1.6.1.13.2.27 a 29; Res. 227 art. 1.6.4.5 y 1.6.4.10). Recalcule las cifras cargando `legal.js` en node (copia en memoria, scripts en el scratchpad) y a mano.

Abreviaturas de ruta:
- MAQ = `docs/precios-transferencias/maqueta/js/`
- MAN = `docs/precios-transferencias/manual/` (index.html, js/historias.js, capturas/)
- DOC = `docs/precios-transferencias/` (CASOS-DE-USO.md, CASOS-SIMULADOR-MAQUETA.md)
- VAULT = `Capa 12 Precios y Transferencias/`; ML = `VAULT/Marco Legal/`

Nota sobre lo ya reconocido: `AUDITORIA-SIMULACIONES.md` ya declara que DIAN, correos, IA, antivirus y OCR son simulados y que el contenido de las casillas 37-44 esta por verificar. Ninguno de los hallazgos de abajo aparece reconocido alli, salvo la etiqueta "(simulado)" de la presentacion, que toco en S1-08.

## 1. Tabla resumen

| ID | Clase | Sev | Titulo | Correccion sugerida (corta) |
|---|---|---|---|---|
| S1-01 | H2 + H3 | A | La notificacion del pais por pais se fecha y se programa contra diciembre; la norma la pone en septiembre | Modo "Notifica": vence con la DI (o en la fecha del IL si no hay DI); diciembre solo para "Presenta" |
| S1-02 | H2 | A | La base de la sancion suma los intereses del prestamo, no el principal | Base de sancion con `montoBase` (principal en tipos 13 y 42) |
| S1-03 | H2 + H1 | A | La reduccion del 50 % se aplica despues del minimo (queda bajo 10 UVT) y el manual le inventa la causa | Minimo despues de la reduccion; reduccion segun conducta y condicion real |
| S1-04 | H2 | A | Un prestamo sin principal cuenta 0 UVT sin aviso: el asistente concluye "Solo declara" para un prestamo con JNC que si se documenta | Exigir principal en tipos 13 y 42 o marcar la sujecion como incompleta |
| S1-05 | H2 | B | Bases de A1, B3 y correccion del IL no son las de la norma | A1 sobre tipos que documentan; B3/B4 sobre lo realmente omitido y solo la parte JNC al 2,6 % |
| S1-06 | H1 + H2 | B | La calculadora cubre 4 de las conductas y omite el +30 % y el calculo por obligacion que la nota 07 pide | Completar o decir en pantalla y en el manual que no calcula |
| S1-07 | H2 + H3 | B | Umbral del pais por pais: se compara el ingreso del ano del encargo y con su UVT; la norma dice ano inmediatamente anterior | Pedir el ingreso consolidado del ano anterior y resolver V-06 |
| S1-08 | H3 + H2 | B | Quien presenta ante la DIAN: cuatro versiones, y un boton de la firma que fabrica el acuse | Un solo actor (el cliente); la firma solo registra |
| S1-09 | H1 + H3 | B | "Toda cifra legal es parametro con fuente": seis constantes no se ven ni se editan, y una tarifa cambia sin fuente nueva | Mostrarlas en Parametros; exigir fuente al cambiar un valor |
| S1-10 | H2 | B | El alta exige patrimonio e ingresos de cierre tecleados por el gerente, sin origen ni marca de preliminar (y para un ano que no ha cerrado) | Sujecion preliminar hasta que lleguen los EEFF del cliente |
| S1-11 | H2 + H3 | B | Caso de zona franca armado al reves | Declarante en territorio aduanero nacional; vinculado en zona franca |
| S1-12 | H1 + H3 | B | El manual llama "aporte de capital" al tipo 61; en la maqueta y en la norma el 61 es un prestamo no reflejado en resultados | Corregir el texto; los aportes son 59 y 60 y si estan sujetos |
| S1-13 | H3 | C | IL cuando la DI nace solo por JNC: la maqueta no exige tamano; el arbol de la nota 02 si | Decidir la regla con el asesor y alinear nota 02, nota 13 y codigo |
| S1-14 | H3 | C | Tres articulos distintos para los mismos topes (260-2, 260-5, 260-9) | Citar 260-9 (DI) y 260-5 (documentacion) con el DUR 1.2.2.1.2 |
| S1-15 | H1 | C | El manual dice que el semaforo usa "pendientes vencidos"; el codigo no | Implementar o quitar la frase |
| S1-16 | H1 | C | Grilla: "null.o habil" en la correccion y "vencido 309 d" en un encargo Presentado | Ocultar ordinal en correcciones y la mora en Presentado |
| S1-17 | H2 | C | "Un acuse de la DIAN tiene de 9 a 14 digitos" se presenta como hecho; no tiene fuente | Decir que es validacion de la maqueta o confirmar el formato |
| S1-18 | H3 | C | Menores: "F1-F4", tabla del calendario fija en AG 2025, segregacion que solo mira al ultimo editor | Ver detalle |

## 2. Detalle de cada hallazgo

### S1-01 (H2 + H3, A) La notificacion del pais por pais se fecha y se programa contra diciembre

**Lo que hace la maqueta**
- `MAQ/wizard.js:99`: cada tarjeta de obligacion muestra `' - vence ' + M.fd(k === 'CBC' ? vc.fecha : v.fecha)`, sin distinguir si la entidad presenta o solo notifica.
- `MAQ/wizard.js:166`, `MAQ/data.js:263` y `:270`: `DISPARO = { DI: 60, IL: 90, IM: 75, CBC: 30 }` y `vence = k === 'CBC' ? e.venceCbc : e.vence`. El flujo del CbC se dispara 30 dias antes del 10.o habil de diciembre.
- `MAQ/ficha.js:69`, `MAQ/prog.js:144`, `MAQ/cliente.js:59` (titulo `'Vence: ' + M.OBL_TXT[k]`): la misma fecha va a la ficha, al calendario de la firma y al calendario del cliente.
- Captura `MAN/capturas/t1-011.html`: "CbC Pais por pais - vence 15/12/2026 Integrante de grupo ... notifica quien (F120 casillas 37-44)". Captura `t1-012.html`: "CbC Pais por pais FLW-PT-CBC [30] 15/11/2026". En ese mismo encargo la DI vence el 10/09/2026.

**Lo que dicen el manual y los casos**
- `MAN/js/historias.js`, temporada t1 paso 11: "cada obligacion con su motivo, su fuente legal y su vencimiento ... y la notificacion del informe pais por pais".
- `DOC/CASOS-SIMULADOR-MAQUETA.md`, A01: "Encargo creado con DI, IL, IM y CbC (notifica) y 4 programaciones".
- `MAN/capturas/t1-119.html`: el cliente carga un acuse aparte para el CbC ("Notificada"); `MAQ/doc.js:420-421` exige numero de acuse tambien para esa fila.

**Lo que dice la norma**
- `ML/04 .../Res227 1.6.4.5 Notificacion - informe pais por pais.md:42` (par. 1): los obligados a la DI notifican "diligenciando las casillas de la 37 a la 44 de la Declaracion Informativa ... Formulario 120". Es decir, la notificacion viaja dentro del F120 y vence con el.
- Misma nota, linea 46 (par. 2): los no obligados a DI la envian por correo "en las mismas fechas establecidas en el numeral 1 del articulo 1.6.1.13.2.29", que es el plazo del informe local por digito del NIT (septiembre).
- `VAULT/06 - Plazos conservacion y correccion PT.md:40`: "Notificacion pais por pais: con la DI (casillas 37-44)". El 10.o habil de diciembre (numeral 2 del 1.6.1.13.2.29, RN-PT-21) es solo para quien presenta el informe.
- La propia maqueta se contradice: `MAQ/data.js:255` llama al paso del flujo "Notificar (casillas 37-44 del F120)" y `MAQ/maestro.js:287` solo muestra "Vence el ..." cuando el modo es Presenta.

**Por que es hueco**: quien planea con la maqueta cree que la notificacion tiene plazo hasta el 15/12/2026. En la temporada el flujo nace el 15/11/2026, 66 dias despues de presentado el F120 donde debia ir. Para una entidad de grupo no obligada a DI (caso CB05) el correo quedaria programado unos tres meses tarde. Ademas se pide un acuse propio de algo que, en el F120, no tiene acuse separado.

**Correccion**: en modo "Notifica", vencimiento = el de la DI (o el del informe local por NIT si no hay DI), sin acuse propio cuando va en el F120. Reservar el 10.o habil de diciembre y la programacion de 30 dias para el modo "Presenta". En el calendario del cliente, rotular "Notificacion" y no "Vence: Pais por pais".

### S1-02 (H2, A) La base de la sancion suma intereses, no el principal

**Maqueta**
- `MAQ/grids.js:21`: `opsTotal` suma `o.monto` (en un prestamo, los intereses).
- `MAQ/ficha.js:361`: `base = ... M.opsTotal(e)`; `MAQ/novedades.js:284`: `base = M.opsTotal(e)`.
- Captura `MAN/capturas/t1-111.html`: "Base: valor total de operaciones con vinculados $ 5.800.000.000 ... 1 mes(es) o fraccion x 0,1 % ... = $ 5.800.000 ... Exposicion estimada (sin tope) $ 2.900.000".
- En esa temporada las operaciones son 3.000 + 2.500 millones de inventarios y 300 millones de intereses; el principal del prestamo (4.400 millones) se escribio en el paso 72 (`t1-072.html`).

**Norma**
- `ML/01 Estatuto Tributario/ET 260-11 ...md:180` (par. 2): "la base para el calculo de la sancion sera el monto del principal y no el de los intereses".
- `VAULT/07 - Regimen sancionatorio PT.md:50` y `:74`: "Para prestamos usar principal como base".

**Recalculado**: con la base correcta (3.000 + 2.500 + 4.400 = 9.900 millones) la misma funcion da $ 9.900.000, y $ 4.950.000 con la reduccion. La pantalla muestra $ 2.900.000: 41 % menos. La maqueta si usa el principal para la sujecion (`MAQ/legal.js:110`), asi que el dato existe y no se usa.

**Por que es hueco**: la socia decide con una exposicion subestimada, justo en el caso (prestamos) que la norma trata aparte.

**Correccion**: calcular la base de sancion con `L.montoBase` (principal en tipos 13 y 42) y decirlo en el rotulo de la base.

### S1-03 (H2 + H1, A) Reduccion aplicada despues del minimo y causa de la reduccion inventada

**Maqueta**
- `MAQ/legal.js:197`: aplica el minimo ("Se aplica la sancion minima de 10 UVT (ET 639)"). `MAQ/legal.js:198`: despues, `if (o.reduccion) { s = s * 0.5; ...'Reduccion al 50 % (ET 640 o 260-11 A6/B6; no se combinan).' }`.
- El interruptor "Reduccion 50 %" (`MAQ/ficha.js:367`) aparece igual para B1, A1, B3 y B5 y no pregunta nada.

**Recalculado con la funcion de la maqueta**: base $ 210.000.000, 3 dias habiles tarde. 0,02 % = $ 42.000; sube al minimo $ 524.000; con la reduccion queda en $ 262.000. Diez UVT de 2026 son $ 523.740.

**Norma**
- `ML/01 Estatuto Tributario/ET 639 ...md:30`: "El valor minimo de cualquier sancion, incluidas las sanciones reducidas ...". La reducida no puede bajar de 10 UVT.
- `ET 260-11 ...md:108` (A6): reduce solo los numerales 2, 4 y 5 del literal A. Linea 170 (B6): reduce solo los numerales 2, 3 y 4 del literal B. Ninguno cubre la extemporaneidad (A1, B1) ni el no presentar (B5).
- `ET 640 ...md:34-40`: la reduccion al 50 % o al 75 % depende de no haber cometido la misma conducta en los 2 anos o en el ano anterior, y de que no haya pliego, requerimiento o emplazamiento. No depende de "aceptar" ni de "subsanar antes".

**Manual y porques**
- `MAN/index.html:2513` y `MAQ/porque.js:2354`: "el art. 260-11 fija la extemporaneidad por mes con topes en UVT y la reduccion del 50 % si se subsana antes".
- `MAQ/porque.js:2614` (temporada, paso 111): "la reduccion del 50 % aplica si se subsana antes de la sancion". `MAN/js/historias.js` t1 paso 111: "con la reduccion por aceptacion".
- `MAQ/porque.js:649` (caso G04): "(articulo 640 del ET y literal B6)".

**Por que es hueco**: la cifra mostrada viola el art. 639 y el texto atribuye al 260-11 una reduccion que, para B1, ese articulo no trae. Para B1 solo cabe el art. 640, con condiciones de antecedentes que la calculadora no pide y con un 75 % que no ofrece.

**Correccion**: aplicar el minimo despues de la reduccion. Hacer que la reduccion dependa de la conducta: A6/B6 solo en las conductas que cubren; art. 640 con la pregunta de antecedentes (50 % o 75 %). Reescribir los tres porques.

### S1-04 (H2, A) Prestamo sin principal = 0 UVT, sin aviso

**Maqueta**
- `MAQ/legal.js:110`: `L.montoBase = esPrestamo ? (op.principal || 0) : (op.monto || 0)`.
- `MAQ/wizard.js:146`: el paso de operaciones solo exige `o.monto > 0`; el principal es opcional.
- Captura `MAN/capturas/t1-010.html`: "42 Intereses sobre prestamos 0 0 Solo declara". Captura `t1-014.html` (ficha): "principal $ 0 0 0 Solo se declara". El prestamo es con la vinculada de Bahamas (JNC), con $ 300 millones de intereses.

**Manual**
- `MAN/js/historias.js` t1 paso 11: "informe local (la venta y la compra de inventarios superan el tope por tipo)". Se presenta como conclusion de obligaciones, no como calculo incompleto.
- Sesenta pasos despues (paso 72) el documentador escribe el principal y la captura `t1-096.html` ya dice "tipo(s) superan el tope: 01, 30, 42 ... tipo 42: 88.355 UVT (JNC 88.355)". El texto del paso 72 no avisa que el alcance del informe local cambio. Entre tanto el encargo se activo y se aviso al cliente.

**Norma / requerimiento**: `VAULT/13 - Reglas de negocio y validaciones PT.md:30`, RN-PT-12: "Prestamos (13 y 42): el tope se mide con el principal". Un prestamo con JNC de 88.355 UVT supera los 10.000 UVT y se documenta.

**Por que es hueco**: un control que deja pasar lo que debia frenar. El sistema afirma "Solo declara" con el dato que decide la regla en blanco, y el cero es indistinguible de un prestamo pequeno.

**Correccion**: en tipos 13 y 42, exigir el principal en el asistente; si falta, mostrar "sujecion incompleta: falta el principal" en vez de "Solo declara". Anadir al paso 72 de la temporada la frase de que el tipo 42 pasa a documentarse.

### S1-05 (H2, B) Bases de A1, B3 y de la correccion del informe local

- `MAQ/ficha.js:361-363`: A1 usa `M.opsTotal(e)` con el rotulo "valor total de operaciones con vinculados". `ET 260-11 ...md:44`: A1 es sobre "el valor total de las operaciones sujetas a documentar". Deberian ser solo los tipos que documentan.
- `MAQ/ficha.js:361`: en B3 la base es `Math.round(M.opsTotal(e) * 0.2)`, rotulada "operaciones omitidas (ejemplo 20 %)". Es un supuesto fijo, no un dato.
- `MAQ/ficha.js:363`: `jnc: (e.vinculados || []).some(...)`. Si cualquier vinculado es JNC, `MAQ/legal.js:189-191` aplica 2,6 % y tope 6.000 UVT a toda la base omitida. En la norma esa tarifa es la conducta B4 y recae solo en operaciones con JNC (`VAULT/07 ...md`, tabla B3/B4).
- `MAQ/novedades.js:284-288`: la sancion por corregir el informe local (1 % o 4 %) se calcula sobre todas las operaciones, no sobre las corregidas.
- `DOC/CASOS-SIMULADOR-MAQUETA.md`, H10, "El sistema": "aplica la tarifa B1 ... sobre las operaciones sujetas"; la pantalla dice "valor total de operaciones con vinculados".

**Por que es hueco**: la cifra sale con norma y fuente al lado, pero la base no es la que esa norma define. **Correccion**: ver tabla.

### S1-06 (H1 + H2, B) La calculadora cubre 4 conductas; la nota 07 y el CU-45 prometen mas

- `MAQ/legal.js:170-175`: solo B1, A1, B3 y B5. A1 se llama "Documentacion (IL/IM) extemporanea": un solo calculo para dos informes.
- `VAULT/07 - Regimen sancionatorio PT.md:15`: "DI, informe local e informe maestro se sancionan por separado". Lineas 51-52 y 81: "+30 %" si la DIAN liquida por no autoliquidar el literal B. Lineas 74-81: pseudocodigo de la calculadora con las conductas A1-A7 y B1-B6.
- `DOC/CASOS-DE-USO.md:123` (CU-45): "sancion con fechas, base, tarifa, tope que limito, reduccion y norma".

**Por que es hueco**: faltan inconsistencias (A2, B2), omision en documentacion (A4, A5), no presentar documentacion, el +30 % y el calculo separado de IL e IM. El manual no dice que es parcial. **Correccion**: completar, o declarar en pantalla y en el CU-45 que conductas calcula.

### S1-07 (H2 + H3, B) Umbral del pais por pais: ano y UVT

- `MAQ/wizard.js:61`: campo "Ingresos consolidados del grupo (COP)", ayuda "Presenta CbC si es matriz y supera 81.000.000 UVT". No dice de que ano.
- `MAQ/legal.js:140`: `L.uvt(enc.ingresosConsolidados, ag) >= p.topeCbc` (UVT del ano del encargo). `MAQ/forms.js:41`: `umbralCbc = 81000000 * p.uvt`.
- `MAQ/maestro.js:283`: en otra pantalla el rotulo si dice "Ingresos consolidados del grupo, ano anterior (millones)".
- `ML/02 .../DUR 1.2.2.2.3.3 ...md:58`: "haya obtenido en el ano o periodo gravable inmediatamente anterior ingresos consolidados ... iguales o superiores a ochenta y u[n millones]".
- `VAULT/02 ...md:89` y `VAULT/16 ...md:36` (V-06): la UVT de conversion esta abierta, "confirmar con el asesor".

**Por que es hueco**: la misma cifra tiene dos definiciones en la maqueta, y el alta la toma como del ano del encargo. El caso B04 (ingresos de 4,4 billones = 88.355.188 UVT de 2025) no lo revela porque supera el umbral con cualquier UVT. **Correccion**: pedir el consolidado del ano anterior, con su ano, y cerrar V-06.

### S1-08 (H3 + H2, B) Quien presenta ante la DIAN

- `DOC/CASOS-DE-USO.md:13`: T-SOC "registra la presentacion".
- `MAQ/data.js:240`, `:247`, `:252`: paso del flujo "Presentar (simulado) y cargar acuse", rol T-GER.
- `DOC/CASOS-SIMULADOR-MAQUETA.md`, G03: la socia pulsa "Presentar (simulado)" y el resultado es "DI Presentada - Acuse DIAN 91175478 (simulado)". OP05: "Andres presenta" a las 23:40 y queda "en plazo".
- `MAQ/ficha.js:195-199`: `fPresentar` no revisa rol y genera el numero: `'Acuse DIAN ' + (91000000 + M.ri(0, 899999)) + ' (simulado)'`.
- `MAN/index.html:2494` y `:2503`: "ECOREX no presenta, registra la prueba de que el cliente presento".
- `VAULT/06 ...md:97`: "Presentacion DI + IL + IM (lo hace el cliente)".

**Por que es hueco**: el manual afirma una cosa y dos casos automaticos muestran la contraria: la firma pulsa un boton y aparece un acuse que nadie cargo. La etiqueta "(simulado)" esta reconocida en la auditoria anterior, pero no resuelve quien es el actor ni que el sistema real no puede obtener ese acuse. **Correccion**: un solo camino (el cliente presenta y carga el acuse; la firma, si acaso, lo registra en su nombre con soporte) y quitar el acuse autogenerado.

### S1-09 (H1 + H3, B) Parametros que no se ven y tarifa que cambia sin fuente

- `MAN/index.html:384` (CU-01): "el ano queda en Borrador con cada cifra, festivos, lista JNC y tarifas de sancion, todo con su fuente".
- `MAQ/prog.js:163` (`PCAMPOS`): solo se ven y editan UVT, topes de patrimonio, ingresos, tipo y JNC, dia habil inicial y version del 1125.
- `MAQ/legal.js:18-29`: tambien son valores legales `uvtSancion`, `topeCbc` (81.000.000), `topeOmision` (80.000), `sancionMin` (10), `mesVence` (9) y `cbcDia` (10). No aparecen en Parametros.
- `MAQ/legal.js:26`: en el AG 2026 `uvtSancion: 52374`, igual a su propia UVT; en 2024 y 2025 es la del ano siguiente (`:18`, `:22`). La sancion de un AG 2026 se liquidaria en 2027, con una UVT que aun no existe; el valor es un relleno que nadie puede ver ni corregir.
- `MAQ/prog.js:196-201`: cambiar una tarifa solo exige valor mayor que cero; la fuente sigue siendo "ET 260-11 y ET 639". En la historia h1 paso 3 y en `MAN/index.html:407` ("Tarifa editada (aqui, B1 por mes: 0,12 %)") la socia aprueba una tarifa que la ley no trae, con la fuente de la ley. La reapertura (caso NV-E01) si exige escribir la fuente: dos criterios.
- `MAN/index.html:404`: "el art. 260-11 fija porcentajes y topes en UVT que cambian". Los porcentajes y los topes en UVT los fija la ley; lo que cambia cada ano es el valor de la UVT.

**Por que es hueco**: contradice RN-PT-01 y RN-PT-02 (`VAULT/13 ...md:19-20`) y la promesa del CU-01. **Correccion**: ver tabla.

### S1-10 (H2, B) Cifras de cierre exigidas en el alta, sin origen

- `MAQ/wizard.js:73` y `:145`: "Patrimonio bruto a 31-dic (COP) *" e "Ingresos brutos del ano (COP) *" son obligatorios para crear el encargo. Los teclea el gerente; no se pide soporte ni se marca como preliminar (no hay texto "preliminar" ni "estimado" en el asistente).
- `MAQ/wizard.js:46`: el asistente ofrece el AG 2026. Historia h1 paso 8: "Desde ahora se pueden crear encargos de ese ano", con la fecha de la maqueta en julio de 2026 (`MAQ/core.js:11`). El patrimonio a 31-dic-2026 no existe en esa fecha.
- La pantalla de obligaciones cita regla y fuente legal de cada conclusion (RN-PT-16), pero no de donde salio la cifra que la activo.

**Por que es hueco**: en la vida real esos datos llegan con los estados financieros del cliente, despues del alta. La maqueta presenta como conclusion con fuente legal algo que depende de un dato sin fuente. **Correccion**: sujecion "preliminar" hasta recibir los EEFF; guardar el origen de cada cifra; para un ano sin cerrar, permitir estimado rotulado.

### S1-11 (H2 + H3, B) Zona franca al reves

- `MAQ/data.js:149`: el encargo es de "DEMO ZONA FRANCA S.A.S." y su vinculado es `'EMPRESA DEMO S.A.S. (TAN)', 'Colombia (zona franca)', 6`. El declarante esta en zona franca y al vinculado del territorio aduanero nacional se le pone pais "Colombia (zona franca)".
- `VAULT/02 - Obligados vinculacion y umbrales PT.md:27` (codigo 6): "Contribuyente en el territorio aduanero nacional que opera con vinculado ubicado en zona franca".

**Por que es hueco**: el unico ejemplo del criterio 6 ilustra el caso contrario al que describe la nota. **Correccion**: ver tabla. Si la doctrina tambien obliga al usuario de zona franca, decirlo con fuente (ver Dudas).

### S1-12 (H1 + H3, B) Tipo 61 descrito como "aporte de capital"

- `MAQ/sim.js:1747` y `:1751`, `MAQ/porque.js:2001`, `MAN/index.html:553`, caso S03: "un aporte de capital (tipo 61)".
- `MAQ/legal.js:66`: `'61': ['Prestamos no reflejados en resultados', 'X']`.
- `VAULT/05 - Declaracion informativa F120 y formato 1125 PT.md:128`: "61 prestamos con vinculados no reflejados en el estado de resultados". Lineas 125-126: los aportes son 59 y 60, "Otras operaciones", que si estan sometidos al regimen (DUR 1.2.2.3.2, par. 1).

**Por que es hueco**: el lector aprende que un aporte de capital "se declara y no se documenta", que es lo contrario de lo que dice la norma para los aportes. **Correccion**: cambiar el texto a "prestamo no reflejado en resultados".

### S1-13 (H3, C) Informe local cuando la DI nace solo por JNC

- `MAQ/legal.js:132` (funcion `L.sujecion`): `t.documenta = di && (tu > p.topeTipo || ju > p.topeJnc)`. No exige tamano.
- `VAULT/02 ...md:145`: `documentar_IL[tipo] = (tamano AND base_vinculados >= 45.000 UVT) OR (base_JNC_RTP[tipo] >= 10.000 UVT)`.
- Recalculado: empresa bajo los topes, con una operacion JNC minima y compras tipo 30 por 50.202 UVT a un vinculado no JNC. La maqueta marca IL para el tipo 30; el arbol de la nota 02 diria que no.
- Ademas la nota 02 usa ">=" y la nota 13 (`:29`) y el DUR (`DUR 1.2.2.1.2 ...md:58`, "no supere") usan ">". La maqueta usa ">".

**Por que es hueco**: misma regla con dos formulaciones. No pude confirmar cual quiere el DUR en el caso borde; va tambien a Dudas.

### S1-14 (H3, C) Articulo de los topes

- `MAQ/porque.js:22`, `:25`, `:110`, `:2008`, `:2682` y `MAN/index.html:584`: "topes en UVT del art. 260-2".
- `MAN/js/historias.js` t1 paso 9: "los topes del art. 260-5 del ET". La maqueta cita "ET 260-9; DUR 1.2.2.1.2".
- En el vault, el texto "cien mil (100.000) UVT ... sesenta y un mil" esta en ET 260-5 y ET 260-9; no aparece en ET 260-2.

### S1-15 (H1, C) Semaforo

- `MAN/index.html:2532` y `MAQ/porque.js:2355`: "el semaforo del encargo combina holgura, pendientes vencidos y hallazgos A (nota 13, seccion 9)".
- `MAQ/legal.js:235-243`: solo holgura y hallazgos A/B.
- `VAULT/13 ...md:130-131`: rojo tambien por "pendiente obligatorio con > 5 dias de atraso"; amarillo por "algun pendiente vencido".

### S1-16 (H1, C) Grilla de encargos

- `MAQ/data.js:201`: en una correccion `e.vence = correccion.objetivo; e.venceOrd = null`. `MAQ/grids.js:67` imprime `e.venceOrd + '.o habil'`.
- Captura `MAN/capturas/cA01-00.html`: "14/08/2026 ... null.o habil" con la ayuda "Dia habil null de septiembre por ultimo digito del NIT (D. 2229/2023)". Una fecha interna de la firma sale bajo la columna "Vence DI/IL" con cita del decreto. El texto esta en 1.183 capturas.
- Misma captura: encargo del AG 2024 con DI, IL e IM "Presentada" y "09/09/2025 vencido 309 d". Esta en 1.064 capturas.

### S1-17 (H2, C) Longitud del acuse

- `MAN/index.html:2488` y `MAQ/porque.js:2362`: "de 9 a 14 digitos, longitud propia de los acuses de la DIAN". `MAN/js/historias.js` t1 paso 117: "un acuse de la DIAN tiene de 9 a 14 digitos".
- `MAQ/doc.js:420`: `/^\d{9,14}$/`. En el vault no hay ninguna fuente de esa longitud (busque "9 a 14" en toda la capa). El "Regla" del CU-44 si dice "Regla de la maqueta"; los porques lo convierten en hecho.

### S1-18 (H3, C) Menores

- `MAQ/wizard.js:107`: "envia los formularios F1-F4 al cliente"; en el resto son F1 a F6 y MAT.
- `MAQ/prog.js:155`: la tabla lateral del calendario fija `var ag = 2025`; no cambia con el ano que se mira.
- `MAQ/prog.js:233-239`: la segregacion al aprobar parametros solo compara con `p.editadoPor` (el ultimo editor). Si la socia edito antes y otra persona edito despues, la socia aprueba sus propios cambios.

## 3. Dudas (no confirmadas; no son hallazgos)

1. **Zona franca**: no pude confirmar con el vault si el usuario de zona franca tambien queda sujeto al regimen como declarante. S1-11 se sostiene frente a la nota 02; la doctrina hay que preguntarla.
2. **UVT de la sancion**: la nota 07 dice "UVT del ano en que se liquida" con [Verificar con asesor]. La maqueta lo rotula igual. No lo cuento como hueco; si el relleno del AG 2026 (S1-09).
3. **Entidad con solo operaciones 61 a 63**: `L.sujecion` excluye esos tipos de `hayVinc`, asi que una empresa de tamano cuyo unico vinculo con el exterior es un prestamo tipo 61 sale "No obligada a DI". Verifique el comportamiento; no pude confirmar en la norma si esas operaciones bastan para obligar.
4. **IL con DI solo por JNC** (S1-13): falta lectura del asesor sobre el par. 2 del DUR 1.2.2.1.2.
5. **Holgura**: resta dias calendario al vencimiento contra "dias restantes" de trabajo sin decir la unidad. La nota 13 tampoco la define.
6. **Res. 5744/2024**: la maqueta y la nota 13 la citan para el correo de notificacion; no la encontre como nota propia en el Marco Legal y no verifique su texto.

## 4. Revisado y sin hueco (con el numero recalculado)

1. **Vencimientos AG 2025 por digito** (1 a 0): 09, 10, 11, 14, 15, 16, 17, 18, 21 y 22 de septiembre de 2026. Coinciden con la nota 06 y el D. 2229. CU-05 y caso B03: digito 4 = 14/09/2026, 1 = 09/09/2026, 0 = 22/09/2026.
2. **Pais por pais (quien presenta)**: 10.o habil de diciembre de 2026 = 15/12/2026 (el 8 es festivo). AG 2026 = 15/12/2027.
3. **AG 2026**: digito 1 = 09/09/2027; con el festivo ficticio del 01/09/2027 pasa a 10/09/2027 (caso A09).
4. **NV-E02** (dia inicial 12): digito 1 = 16/09/2026. **NV-E06** (festivo ficticio 15/09/2026): digito 6 pasa de 16/09 a 17/09; digito 1 no cambia.
5. **Digito de verificacion**: 999000011-6, 999000022-7, 999000001-2, 999000002-1; el algoritmo da bien dos NIT de control.
6. **Topes en pesos AG 2025**: $ 4.979.900.000 (100.000 UVT), $ 3.037.739.000 (61.000), $ 2.240.955.000 (45.000), $ 497.990.000 (10.000), $ 4.033.719.000.000 (81.000.000). Coinciden con la nota 02.
7. **Conversiones a UVT 2025**: 6.000 millones = 120.484; 4.000 = 80.323; 3.000 = 60.242; 2.500 = 50.202; 1.800 = 36.145; 4.400 = 88.355; 380 = 7.631 (caso S06); 4,4 billones = 88.355.188 (caso B04).
8. **Aritmetica de la sancion B1**: vence 10/09/2026, 12 dias habiles = 28/09/2026; 1 mes x 0,1 % x $ 3.010.000.000 = $ 3.010.000 (caso H10). Caso G04: 15 dias calendario = 11 habiles, $ 3.010.000, al 50 % $ 1.505.000. La cuenta es correcta; la base y la reduccion son los hallazgos S1-02 y S1-03.
9. **Festivos 2025, 2026 y 2027**: las tres listas estan bien (Ley 51 de 1983). 7 de agosto de 2026 es festivo. Caso S07: hito RUT/IFE el 04/09/2026 (3 habiles antes del 09/09) y aviso de 7 dias el 02/09/2026.
10. **Lista JNC**: 25 jurisdicciones, igual a la nota 02 (D. 1496/2024); Bahamas y Qatar estan.
11. **Tarifas y topes de sancion**: B1 0,02 % / 313 UVT y 0,1 % / 1.250 / 15.000; A1 0,05 % / 417 y 0,2 % / 1.667 / 20.000; B3 1,3 % / 1.000 o 3.000; JNC 2,6 % / 6.000; B5 4 % / 20.000. Iguales al texto del ET 260-11.
12. **Borde de los topes**: exactamente en el tope, DI si (igual o superior) e IL no (debe superar). Coincide con el DUR.
13. **NV-E01** (UVT mal digitada 55.000): $ 3.150 millones = 57.273 UVT, bajo 61.000; DEMO LOGISTICA pierde la DI, como dice el caso.
14. **Bloqueo RN-PT-01 y RN-PT-02**: con el AG 2026 en Borrador el asistente se detiene en cifras (caso A02) y sin fecha de consulta la socia no aprueba (caso S01). Coincide con la nota 13.
15. **UVT del ano gravable** (RN-PT-03): 47.065 en 2024, 49.799 en 2025, 52.374 en 2026; el caso S02 muestra las que son.
