# Auditoria 3 - Matriz, declaracion informativa (F120 / formato 1125) y analisis economico

Alcance: matriz de operaciones con vinculados, Formulario 120 y Formato 1125 (registros, catalogos, validaciones R1125, paquete y XML) y analisis economico (metodo, parte analizada, comparables, rango, mediana, ajuste, segmentacion, F-C3).

Convenciones de cita:
- `REPO/` = `docs/precios-transferencias/` del worktree. Las lineas de `maqueta/js/*.js` son las del archivo fuente (texto con escapes `\uXXXX`; aqui se cita ya decodificado). Las lineas de `manual/index.html` son las del HTML fuente.
- `VAULT nota NN:linea` = nota NN de la carpeta "Capa 12 Precios y Transferencias". `Instructivo` = "Instructivo Formulario 120 (2024)"; `Anexo` = "Anexo T6.3 Formato 1125 v13 especificacion tecnica" (ambos en Marco Legal/05).
- "Reconocido" = si el hueco ya figura en `REPO/AUDITORIA-SIMULACIONES.md`.
- Solo lectura: no se modifico nada del repo ni del vault. Los recalculos estan en `calc3.js` de esta misma carpeta.

## 1. Resumen de hallazgos

| ID | Clase | Sev. | Titulo | Reconocido |
|---|---|---|---|---|
| S3-01 | H2 + H3 | A | El tipo de documento del vinculado del exterior esta invertido: el XML nunca usa el 42 y el chequeo castiga el ID tributario real | No (la auditoria anterior lo "corrigio" en la direccion equivocada) |
| S3-02 | H2 | A | El XML 1125 contradice el Anexo T6.3 que ya esta en el vault, y el chequeo "15 de 15 sin errores" valida contra la estructura inventada | Parcial ("estructura por verificar") |
| S3-03 | H2 | A | Las compuertas C-AM y C-EXT significan otra cosa que en el requerimiento; desaparece la autorizacion de consultas externas | No (la auditoria anterior afirma que coinciden) |
| S3-04 | H1 | A | "Las 15 reglas R1125 se chequean": solo 7 pueden incumplir; 8 son constantes y 3 dicen "Cumple" sin dato | Solo R1125-15 |
| S3-05 | H2 | B | R1125-01 cita una casilla que no existe ("89") y exige un dato que la maqueta no permite capturar; R1125-09 rotula mal `vaco` | No |
| S3-06 | H2 + H1 | A | El ajuste a la mediana usa siempre la formula de MCG sobre los totales de la compania, no depende del indicador digitado y el caso E05 describe otra formula | No |
| S3-07 | H2 | B | Un solo analisis por encargo: parte analizada fija "Compania colombiana", columna fija "MCG %" y los mismos 10 comparables para cualquier metodo | No |
| S3-08 | H2 | B | "Importar de la base": la maqueta aparenta una conexion a bases de comparables que el requerimiento deja fuera de alcance; cada comparable es un numero sin estados financieros | Parcial (rotulado "simulado") |
| S3-09 | H1 + H2 | B | El cotejo informe local-declaracion solo compara metodo y PLI de una operacion; el manual dice "metodo, PLI, rango y montos" y "campo por campo" | Parcial (R1125-15 queda en Revisar) |
| S3-10 | H1 + H2 | B | "El paquete" es una bandera de estado: no hay tabla de campos del 1125, editar la matriz no lo desactualiza y nadie lo exige para emitir o presentar | No |
| S3-11 | H2 | B | "No es el CUARTIL de Excel" es falso: el algoritmo del DUR da exactamente lo mismo que CUARTIL / CUARTIL.INC | No (nace en el propio requerimiento) |
| S3-12 | H2 | B | Catalogos recortados: faltan MB2 y Otros en indicadores, 44 de 63 tipos de operacion dan "invalido", y CA se siembra con MCG | No |
| S3-13 | H2 | B | "La IA solo sugiere el metodo" se atribuye a RN-PT-60, que dice lo contrario; la sugerencia es un eco de la matriz | Parcial (IA rotulada simulada) |
| S3-14 | H2 | B | El indicador de la parte analizada es un campo libre que se desacopla de las cifras de la hoja 10 | No |
| S3-15 | H2 | B | Moneda: la matriz no tiene moneda por operacion; la unica conversion es una TRM anual fija de prueba y una heuristica "x1.000 = USD" | Parcial ("[Verificar con asesor]") |
| S3-16 | H2 + H3 | B | "Presentar (simulado)": la socia genera acuses de las cuatro obligaciones con un clic, sin paquete; en el requerimiento presenta y carga el acuse el cliente | Parcial (rotulado simulado) |
| S3-17 | H1 | C | Textos del manual que no corresponden a lo que hace el codigo (pais y ciudad validados, documento 31 chequeado, bloques "por que" de otro caso) | No |

## 2. Detalle de los hallazgos

### S3-01 - Tipo de documento 42/43 invertido (H2 + H3, A)

**Norma / requerimiento**
- `Instructivo:309-310`: "42 Documento de identificacion extranjero." / "43 Sin identificacion del exterior o para uso definido por la DIAN."; `Instructivo:323`: la serie arranca en "444444001 para el primer registro" (solo para el 43).
- `VAULT nota 05:68`: "**42** documento extranjero; **43** sin identificacion (usar nid 444444001, 444444002... consecutivo); **31** NIT (zona franca o nacional)". El ejemplo de la nota (`:154`) es `<item tdoc="42" nid="..." ...>`.

**Maqueta**
- `REPO/maqueta/js/doc.js:449`: `tdoc: v.tipoVinc === 6 ? '31' : '43', nid: v.tipoVinc === 6 ? v.taxId : String(444444001 + ...)`. Todo vinculado del exterior sale con 43 y serie 444444001 aunque tenga Tax ID; el 42 no se emite nunca y el Tax ID capturado se descarta.
- `REPO/maqueta/js/operacion.js:90`: "Extranjeros (documento 43) con NIT de la serie 444444001"; `:176` el ejemplo de "XML de otro sistema" inyecta como **error** un extranjero con su ID tributario real.
- `REPO/maqueta/js/reglas.js:410`: la regla se titula "Vinculado sin identificacion fiscal usa la serie 444444001 en adelante (tdoc 43)" pero, si falta el Tax ID, el estado es `'Incumple'` ("sin Tax ID: no se asigna la serie"). Es decir, el caso que la norma resuelve con la serie es justo el que la maqueta bloquea.

**Manual (se contradice a si mismo)**
- `REPO/manual/index.html:1510` y `:1580`, `REPO/CASOS-SIMULADOR-MAQUETA.md:523`, `REPO/maqueta/js/porque.js:423`: "documento 43 solo con la serie 444444001; con Tax ID va documento 42" (correcto).
- `REPO/manual/index.html:1701`, `REPO/OPERACION.md:29` y `:43`, `REPO/CASOS-SIMULADOR-MAQUETA.md:3771`, `REPO/maqueta/js/porque.js:1786`: "R1125-11 falla porque con tipo de documento 43 el NIT debe ser un consecutivo de la serie 444444001, no el ID tributario del pais del vinculado".

**Por que es hueco.** El generador y el chequeo aplican la regla al reves que el Instructivo y que la nota 05; el manual ensena las dos versiones en capitulos distintos. Quien decida con el caso OP03 concluira que un XML con el ID tributario real del vinculado "no se presenta asi", cuando es lo que pide el formato.

**Reconocido.** `REPO/AUDITORIA-SIMULACIONES.md` registra que el generador ponia 43 a todos y que se "corrigio" a 31 para zona franca y serie 444444001 para extranjeros; solo deja `[Verificar]`. No reconoce que la correccion quedo invertida.

**Correccion sugerida.** Con Tax ID: `tdoc=42` y `nid`=Tax ID. Sin Tax ID: `tdoc=43` y serie 444444001+ (decidir si RN-PT-31 lo bloquea o si se admite con brecha declarada; hoy la nota 13 y el Instructivo tiran en sentidos distintos y hay que zanjarlo). Rehacer R1125-11 en la lista, en `xmlCheck`, en OP03 y en `OPERACION.md`.

### S3-02 - El XML contradice el Anexo T6.3 y el chequeo valida contra si mismo (H2, A)

**Norma / requerimiento**
- `Anexo:159`: "El contenido del archivo viene en el elemento "item""; `Anexo:189`: `<xs:element name="item">`; decimales con `fractionDigits value="3"` (`Anexo:424` y siguientes).
- `VAULT nota 05:77` `cosdedren` "SI/NO"; `:85` `globseg` "1 segmentado, 2 global"; `:87` `tiprang` "1 total, 2 intercuartil, 3 otros"; `:90` `paranlz` "1 Colombia, 2 exterior".

**Maqueta** (`REPO/maqueta/js/doc.js:449-452`)
- Elemento `<opvin .../>` en vez de `<item .../>`.
- `cosdedren` = el monto del egreso (debe ser SI/NO).
- `globseg: 'NO'` fijo (debe ser 1 o 2) y no lee la casilla de segmentacion de RN-PT-71 (`REPO/maqueta/js/reglas.js:214`).
- `tiprang` = `'IC'` (debe ser 2).
- `paranlz` = el margen de la parte analizada con 2 decimales (debe ser 1 o 2: quien es la parte analizada).
- `spos`, `sneg`, `apos`, `aneg` siempre 0; rango con `toFixed(2)`.
- El mismo rango, mediana y ajuste se estampan en **todos** los registros cuyo metodo no es PC, sean o no la operacion analizada.
- `REPO/maqueta/js/operacion.js:106` lee `getElementsByTagName('opvin')` y `:130` resume "15 de 15 sin errores"; `REPO/maqueta/js/porque.js:1758`: "Pasa 15 de 15 porque el archivo salio de la matriz vigente".
- `REPO/maqueta/js/porque.js:439`: "El XML de ejemplo muestra la estructura del Anexo T6.3 (cabecera e items) para que la firma la compare con el prevalidador".

**Por que es hueco.** El aviso en pantalla (`doc.js:459`) dice que la estructura "esta por verificar contra el Anexo T6.3", pero el Anexo ya esta transcrito en el vault y la contradice en el nombre del elemento y en al menos cinco atributos (`cosdedren`, `globseg`, `tiprang`, `paranlz`, decimales), ademas del `tdoc` de S3-01. Sobre ese XML la maqueta monta un chequeo que da "15 de 15" y el caso de uso CU-69 lo vende para "un XML armado en otro sistema" (`REPO/CASOS-DE-USO.md:79`): un archivo real con `<item>` seria leido con cero registros, y uno con la estructura inventada sale aprobado. Es una garantia falsa justo en el paso previo a presentar.

**Reconocido.** Parcial: "La estructura exacta del XML queda [Verificar]" y `REPO/OPERACION.md:93` lo lista entre lo simulado. No se reconoce que el chequeo certifica contra la estructura propia ni las diferencias concretas.

**Correccion sugerida.** Alinear generador y chequeo con el Anexo (elemento, enumeraciones, 3 decimales, rango solo en la operacion analizada) o, si el XML sigue fuera de alcance (decision D3), quitar el resumen "15 de 15 sin errores" y el uso "sirve para un XML de otro sistema" hasta que exista validacion contra el XSD.

### S3-03 - C-AM y C-EXT redefinidas (H2, A)

**Requerimiento**
- `VAULT nota 09:86`: "**C-AM** archivo maestro | Socio | Insumos del grupo suficientes para el AM".
- `VAULT nota 09:87`: "**C-EXT** consultas externas | Socio o gerente | Autoriza que la IA consulte fuentes externas (capa C6 de la revision)".
- `VAULT nota 10:53` y `:69`: "C-AM si alcance incluye IM: insumos del grupo suficientes" / "C-EXT si se requieren consultas externas: socio o gerente autoriza".

**Maqueta y manual**
- `REPO/maqueta/js/ficha.js:22`: `{ id: 'C-AM', n: 'Matriz y sujecion', ok: !mA.length && ...}`; `:23`: `{ id: 'C-EXT', n: 'Analisis economico', ok: ... comps.length >= 3 && !sinFuente.length && !!e.justMetodo && !!e.descarte }`.
- `REPO/manual/index.html:187` y `:214`: "C-AM matriz sin errores A, C-EXT metodo justificado y comparables con fuente"; `REPO/CASOS-DE-USO.md:85-86`.
- De ahi cuelgan reglas con efecto distinto al de la nota 13: RN-PT-65 dice "Bloquea nodo IL-3.4" (`VAULT nota 13:85`) y en la maqueta bloquea C-EXT; RN-PT-71 (`VAULT nota 13:91`) no nombra compuerta y en la maqueta "la compuerta C-EXT exige los tres soportes" (`REPO/maqueta/js/reglas.js:216`).

**Por que es hueco.** Se conservan los codigos y se cambia el contenido. El control que el requerimiento pone sobre la IA (autorizar consultas externas) no existe en la maqueta, y la compuerta del archivo maestro quedo convertida en una validacion de matriz. Quien apruebe el diseno creera que las cuatro compuertas del requerimiento estan simuladas.

**Reconocido.** No. `REPO/AUDITORIA-SIMULACIONES.md:341` afirma que la maqueta cubre "las 5 compuertas de la nota 10 (C-ADM, C-ARR, C-COL, C-EMI, C-EXT)"; C-ADM y C-COL son roles del cliente, no compuertas, y C-AM no aparece.

**Correccion sugerida.** Dar otros nombres a los controles de la maqueta (por ejemplo "control de matriz" y "control de analisis") y simular C-AM y C-EXT como las define la nota 09, o cambiar el requerimiento de forma expresa y dejar la decision escrita.

### S3-04 - "Las 15 reglas se chequean": 8 no pueden fallar (H1, A)

**Lo que afirma el manual**
- `REPO/CASOS-DE-USO.md:78`: "las 15 reglas del formato 1125 se chequean antes de generar el paquete".
- `REPO/CASOS-SIMULADOR-MAQUETA.md:3261`: "El sistema evalua las 15 reglas R1125 con los datos de la matriz y los vinculados."
- `REPO/maqueta/js/porque.js:420`: "El paquete se genera porque las 15 reglas pasan"; `:2124`: "las 15 reglas se recalculan con cada cambio".
- `REPO/manual/index.html:1688`: "un cumple sin datos seria enganoso".

**Lo que hace el codigo** (`REPO/maqueta/js/reglas.js:395-416`)

| Regla | Comportamiento real |
|---|---|
| 01, 02, 05, 06, 07, 11, 12 | Evaluan algo (7 de 15) |
| 03 | `eg.length ? 'Cumple' : 'No aplica'` con el texto "n egreso(s) marcados deducibles": la matriz no captura `cosdedren`, nadie los marco |
| 04 | Constante "No aplica - No hay egresos no deducibles" |
| 08 | Constante "No aplica - La matriz no captura ajustes de comparabilidad" |
| 09 | Constante "No aplica" |
| 10 | `!aj ? 'No aplica' : 'Cumple'`: nunca incumple |
| 13 | Constante "Cumple" |
| 14 | Constante "Cumple - Calculados de la matriz" |
| 15 | "Revisar", no bloquea (ya reconocido) |

Ademas, dentro de las 7 que si evaluan: R1125-05 se titula "con principal, saldo y tasa en 71 a 74" pero solo mira el principal (la nota 05:172 exige principal, saldo, que el monto sea el interes y la tasa en 71-74); R1125-12 se titula "con documento 31 y pais Colombia" y solo mira el pais (`:411`).

**Por que es hueco.** El lector ve 15 filas verdes y concluye que el paquete paso 15 controles. Tres de esos verdes (03, 13, 14) son un "cumple sin datos", lo que el propio manual llama enganoso. La maqueta no tiene columnas para naturaleza, deducibilidad, saldo, ajustes ni global/segmentado (`REPO/maqueta/js/ficha.js:235-260`), asi que no puede evaluarlas.

**Correccion sugerida.** Mostrar 03, 04, 08, 09, 13 y 14 como "No evaluada en la maqueta (dato no capturado)" y decir en el manual "7 de las 15 reglas se evaluan"; o capturar los campos que faltan.

### S3-05 - R1125-01 con casilla inexistente y dato incapturable; R1125-09 mal rotulada (H2, B)

- `REPO/maqueta/js/reglas.js:395`: "Tipos 61 a 63 con naturaleza de la operacion (casilla 89) y sin casillas 66 a 88". La naturaleza es la casilla 64 (`VAULT nota 05:75`: "| 64 | `natdeope` | Naturaleza | Solo tipos 61-63: 1 credito, 2 debito"); el formulario termina en la 88.
- `REPO/maqueta/js/reglas.js:394`: la regla mira `o.nat`. Ninguna pantalla asigna esa propiedad, y el generador de XML usa otra distinta: `natdeope: ... (o.natdeope || '1')` (`REPO/maqueta/js/doc.js:449`). Consecuencia: una fila de tipo 61 o 62 (ambos estan en el catalogo de la maqueta) deja el paquete bloqueado sin forma de cumplir, mientras el XML la declara "credito" por defecto sin que nadie lo haya decidido.
- `REPO/maqueta/js/reglas.js:405`: "Valor acordado (vaco) excluye el rango". `VAULT nota 05:84`: "| 75 | `vaco` | Valor del comparable | Solo si hay un unico comparable altamente comparable".

**Correccion sugerida.** Casilla 64; una sola propiedad para la naturaleza, capturable en la fila; sin valor por defecto en el XML; rotular `vaco` como "valor del comparable".

### S3-06 - Formula del ajuste a la mediana (H2 + H1, A)

**Codigo**
- `REPO/maqueta/js/legal.js:161-166`: `dentro = pli >= q1 && pli <= q3`; si esta fuera, `costosPc = ventas / (1 + r.med / 100)`, `aj = Math.max(0, Math.round(costos - costosPc))`. El comentario de la funcion dice "para PLI MCG en una operacion de egreso".
- `REPO/maqueta/js/ficha.js:302` y `:323`: el indicador de la parte analizada es un campo editable; solo decide dentro/fuera.

**Recalculado** (EMPRESA DEMO: ventas 4.700 MM, costos 4.563 MM, mediana 7,15)
- Costos de plena competencia = 4.700.000.000 / 1,0715 = 4.386.374.242; ajuste = **$ 176.625.758**.
- Con el indicador digitado en 1,00, 4,00 o 12,00 (por encima del Q3) el ajuste es el mismo: $ 176.625.758. El monto no depende del indicador.
- La formula que describe el caso E05 daria otra cifra: (7,15 - 3,00) % x costos = $ 189.364.500, o sobre las compras del tipo 30 (2.600 MM) = $ 107.900.000.

**Lo que dice el manual**
- `REPO/CASOS-SIMULADOR-MAQUETA.md:1482` y `REPO/maqueta/js/porque.js:497`: "Calcula el ajuste como la diferencia entre el indicador de la parte analizada y la mediana, lo expresa en pesos sobre la base del tipo de operacion".
- `REPO/CASOS-SIMULADOR-MAQUETA.md:3369`: "compara el ajuste con los egresos con vinculados del tipo principal y lo limita". En el codigo el limite es solo un texto (`REPO/maqueta/js/reglas.js:589`: "se limita a ..."); el valor que va al XML no se limita (`REPO/maqueta/js/doc.js:451`: `ajuste: ... Math.round(aj.ajuste)`).
- El manual nunca muestra la cifra del ajuste (no aparece en CU-30, E01, E05 ni en la historia H8), asi que el lector no puede comprobarla.

**Por que es hueco.**
1. La formula es la de MCG aunque el encargo use MO, MB o ROA (hay encargos sembrados con PR/MB y TU/MO).
2. Se aplica a las ventas y costos totales de la compania, no al tipo de operacion analizado.
3. Un resultado por encima del Q3 tambien produce "Fuera del rango... Ajuste" con el mismo monto de aumento de costos; no hay distincion de sentido. No pude confirmar en el marco legal del vault como debe tratarse ese caso: lo dejo en Dudas, pero la maqueta no lo plantea.
4. El texto del caso E05 describe una formula distinta de la programada.
5. El "limite" de RN-PT-69 no modifica la cifra.

**Correccion sugerida.** Calcular el ajuste a partir del indicador y de la base del tipo de operacion analizado, con una formula por indicador; aplicar de verdad el tope; mostrar la cifra en el manual; y que un experto de la firma valide la formula antes de mostrarla como "la casilla 86".

### S3-07 - Un solo analisis por encargo (H2, B)

- `VAULT nota 12:44-50`: el modelo preve `TipoOperacionAnalizado (agrupa operaciones, metodo, PLI, parte analizada, global/seg)` con sus comparables y su `ResultadoRango`; `VAULT nota 04:18`: "El informe local se elabora **por tipo de operacion**". `VAULT nota 03:102`: la parte analizada puede ser la del exterior (casilla 85 = 2).
- `REPO/maqueta/js/ficha.js:288`: `Parte analizada</label><select class="in"><option>Compania colombiana</option></select>` (una sola opcion).
- `REPO/maqueta/js/ficha.js:292`: encabezado fijo `MCG %` en la tabla de comparables.
- `REPO/maqueta/js/data.js:77-80`: los mismos 10 valores para todos los encargos, incluidos los sembrados con PR/MB (`:184`) y TU/MO (`:185`).
- `REPO/maqueta/js/doc.js:46`: la "operacion principal" es la de mayor monto que no sea prestamo; solo esa tiene analisis.

**Por que es hueco.** El F-C3 de la maqueta "decide la parte analizada" sin alternativa, y un encargo con varios tipos de operacion sobre el umbral muestra un unico rango que luego se copia a todos los registros del XML (ver S3-02). La historia H8 se presenta como "Analisis economico: rango, ajuste, F-C3" sin advertir que es un atajo de la maqueta.

**Correccion sugerida.** Un analisis por tipo de operacion documentado, con parte analizada seleccionable y el encabezado segun el indicador; o declarar el atajo en el manual ("la maqueta analiza solo la operacion principal").

### S3-08 - Comparables: "Importar de la base" (H2, B)

- `VAULT nota 09:46-47`: "**Fuera de alcance**: presentar ante la DIAN, facturacion del despacho, conexion a bases de datos de comparables"; `VAULT nota 14:47-49` lo lista tambien entre lo fuera de alcance.
- `VAULT nota 03:92`: por comparable se conservan los "estados financieros de cada ano usado (y promedio si es plurianual)"; `VAULT nota 12`: `ValorComparable (ano, indicador, valor)` y `AjusteComparabilidad`.
- `REPO/maqueta/js/ficha.js:292`: boton "Importar de la base (simulado)"; `:330` carga los 10 valores fijos. `REPO/maqueta/js/data.js:79`: `fuente: 'Base comercial simulada', consulta: '2026-05-20', anios: '2023-2025'` y un solo `valor` por comparable.
- Historia de temporada, paso 77: "Importar de la base (simulado)"; paso 78: llegan 10 comparables.

**Por que es hueco.** El boton representa una funcion (traer comparables de una base comercial) que el requerimiento excluye; el sistema real solo recibira lo que el analista cargue. Ademas cada comparable es un porcentaje suelto: no hay estados financieros por ano, ni promedio plurianual, ni ajustes de comparabilidad, que es lo que el requerimiento pide conservar y lo que la DIAN revisa. La alerta de RN-PT-66 sobre datos "2023-2025" existe, pero el valor es uno solo, asi que no hay nada que promediar.

**Correccion sugerida.** Cambiar el boton por "Cargar la busqueda exportada (archivo del analista)" y mostrar por comparable los valores por ano con su promedio; o dejar escrito en el manual que la importacion automatica no es funcion del sistema.

### S3-09 - Cotejo informe local-declaracion (H1 + H2, B)

- `VAULT nota 13:107`: "RN-PT-87 | Cotejo AL-DI campo por campo con severidad"; `VAULT nota 05:182`: R1125-15 "cada registro documentado coincide con el AL (metodo, PLI, rango, monto, tipo de vinculacion, deducibilidad)".
- `REPO/maqueta/js/doc.js:109-116` (`M.cotejo`): compara unicamente metodo y PLI de la operacion principal contra el nodo 3.2.
- `REPO/CASOS-SIMULADOR-MAQUETA.md:1552` y `REPO/manual/index.html:2031`: "el sistema compara metodo, PLI, rango y montos de la matriz 1125 contra el informe".
- Historia de temporada, paso 93: "cruza el documento con la matriz, el rango y la declaracion (cotejo AL-DI)". `REPO/maqueta/js/porque.js:2344`: "RN-PT-87 coteja AL y DI campo por campo".
- El resumen del caso de uso si es fiel: `REPO/CASOS-DE-USO.md:100`: "si el metodo o el PLI difieren".

**Por que es hueco.** Dos campos de una operacion no son "campo por campo" ni "rango y montos". Como el informe y el XML leen el mismo objeto, en la maqueta el rango y los montos no pueden diferir: el control parece mas amplio de lo que es.

**Correccion sugerida.** Decir en todos los textos "metodo y PLI de la operacion principal" o ampliar el cotejo a los seis campos de R1125-15 por cada registro documentado.

### S3-10 - "El paquete" es una bandera (H1 + H2, B)

- `VAULT nota 05:12`: el aplicativo genera el "paquete de soporte de la DI (tabla con todos los campos del 1125)"; `VAULT nota 14:21`: "La matriz de ejemplo produce la tabla 1125 completa con totales de casillas 27-33 cuadrados".
- `REPO/maqueta/js/ficha.js:207-214` (`ACT.fPaquete`): asigna `e.paquete = { estado: 'Generado', ... }` y muestra el aviso "Paquete 1125 generado (simulado): tabla 1125 con n registros y totales de las casillas 27 a 33". No se construye ninguna tabla de campos; lo unico visible son los siete totales.
- `REPO/maqueta/js/ficha.js:235-260`: la matriz tiene siete columnas (tipo, vinculado, monto, principal, tasa, metodo, PLI). Faltan naturaleza, deducibilidad, saldo, parte analizada, ajustes, global/segmentado, tipo de rango.
- `REPO/maqueta/js/doc.js:117-128`: el paquete pasa a "Desactualizado" solo cuando cambia el rango (`tag === 'rango'`). Editar una fila de la matriz solo pone `doc.verificado = false` (`REPO/maqueta/js/ficha.js:266-271`).
- `REPO/maqueta/js/ficha.js:12-26` y `:195-206`: ninguna compuerta ni el boton de presentar consultan `e.paquete`.
- `REPO/manual/index.html:1841`: "el 1125 lleva rango y ajuste; si no se regenera, la DI contradiria al informe"; `REPO/maqueta/js/porque.js:420`: "trae 5 registros y los totales".

**Por que es hueco.** El manual da a entender que existe una tabla 1125 lista para llevar al prevalidador y que el sistema impide emitir con un paquete viejo. En la maqueta se puede cambiar un monto despues de "Generado", el paquete sigue "Generado", y se puede aprobar la emision y presentar sin haberlo generado nunca.

**Correccion sugerida.** Mostrar la tabla hoja 2 con todas las casillas (aunque vacias las no capturadas), desactualizar el paquete ante cualquier cambio de matriz o vinculados, y exigir paquete vigente en C-EMI.

### S3-11 - "No es el CUARTIL de Excel" (H2, B)

- `VAULT nota 03:126`: "Este calculo **no es** el CUARTIL de Excel ni el percentil de Python por defecto"; `VAULT nota 13:87` (RN-PT-67): "algoritmo literal del DUR (no CUARTIL de Excel)".
- Propagado a `REPO/CASOS-DE-USO.md:87`, `REPO/manual/index.html:1786`, `:1787`, `:1805` y `REPO/maqueta/js/porque.js:449` ("puede diferir del CUARTIL de Excel; verlo evita discusiones con la DIAN"), `:453`, `:2573`.

**Verificacion.** Con m = (n+1)/2, la posicion del percentil 25 del DUR es (m+1)/2 = (n+3)/4 y la del 75 es (m-1) + p25 = (3n+1)/4. Las posiciones de CUARTIL / CUARTIL.INC de Excel son 1 + (n-1)-0,25 = (n+3)/4 y 1 + (n-1)-0,75 = (3n+1)/4, con la misma interpolacion lineal. Son identicas. Lo comprobe en 2.000 muestras aleatorias de 2 a 60 valores: diferencia maxima 0. Para los 10 comparables del ejemplo, CUARTIL.INC da 4,30 y 9,45; la que si difiere es CUARTIL.EXC (3,85 y 10,25).

**Por que es hueco.** Es una afirmacion tecnica falsa repetida como regla y como "por que" de la simulacion. Lleva a pensar que los papeles de trabajo hechos en Excel estan mal calculados. El requisito valido es otro: mostrar el paso a paso y no usar CUARTIL.EXC ni rotular los cuartiles como minimo y maximo.

**Correccion sugerida.** Cambiar el texto a "equivale a CUARTIL.INC; no usar CUARTIL.EXC" en la nota 03, en RN-PT-67 y en el manual. Nota: es una comprobacion matematica mia; conviene que la firma la confirme con un caso propio.

### S3-12 - Catalogos recortados (H2, B)

- Indicadores. `VAULT nota 05:81`: "MB, MB2, MO, MCG, ROA, Otros". `REPO/maqueta/js/legal.js:71`: `L.PLI = { MB, MO, MCG, ROA }`. El glosario del manual repite cuatro (`REPO/manual/index.html:238`).
- Metodo con indicador. `VAULT nota 03:29`: CA usa "MB2 = utilidad bruta / costo de ventas". `REPO/maqueta/js/data.js:150` y `:182` siembran `metodo: 'CA', pli: 'MCG'`; la historia H10 (CU-37) hace corregir la fila 2 "a CA" en ese encargo, cuyo informe usa CA con MCG.
- Tipos de operacion. `REPO/maqueta/js/legal.js:59-60`: "subconjunto del formato 1125": 19 codigos de 63. Un codigo oficial fuera del subconjunto (por ejemplo 03, 59, 60 o 63) sale como "Tipo de operacion invalido" en la validacion V1. Las descripciones estan resumidas (por ejemplo "Venta de inventarios producidos" frente a "Netos por venta de inventarios producidos" del Instructivo).
- Tipo de vinculacion. `REPO/maqueta/js/legal.js:57`: etiquetas reescritas ("Subordinada (filial)", "Operacion con JNC (sin vinculacion)") frente a las del Instructivo.
- Metodos: los cinco coinciden con la nota 03 (sin hueco).

**Por que es hueco.** En pantalla el subconjunto no se anuncia: el usuario ve "invalido" para un codigo que la DIAN acepta, y no puede elegir el indicador que la nota 03 asocia a CA.

**Correccion sugerida.** Cargar el catalogo completo de 63 tipos con el texto oficial, los seis indicadores, y sembrar CA con MB2.

### S3-13 - "La IA solo sugiere" (H2, B)

- `VAULT nota 13:80`: "RN-PT-60 | Metodo, parte analizada y PLI los decide **una persona** (F-C3); la IA no". `VAULT nota 03:12`: "el aplicativo **no decide** el metodo ni la parte analizada". La nota 09 lista entre lo que la IA no hace "decidir metodo, parte analizada o PLI".
- `REPO/CASOS-SIMULADOR-MAQUETA.md:3306` y `REPO/maqueta/js/porque.js:2162`: "RN-PT-60 de la nota 13 (ERS 6.9.1): ... los decide una persona en el F-C3; la IA solo sugiere."
- `REPO/maqueta/js/reglas.js:576`: boton "Pedir sugerencia a la IA (solo consulta)"; `:377` (`ACT.rgIaSug`): devuelve el metodo y el indicador que ya tiene la operacion principal de la matriz, con un texto fijo.

**Por que es hueco.** La regla citada no habla de sugerencias: la funcion se anadio y se presenta como si viniera de la nota 13. Ademas, la "sugerencia" repite lo que el documentador ya escribio, de modo que la simulacion siempre confirma al usuario; un sistema real no tendria como sugerir metodo sin analisis funcional ni busqueda de comparables.

**Correccion sugerida.** Retirar el boton o marcar la funcion como propuesta nueva `[PROPUESTA]` pendiente de decision, sin atribuirla a RN-PT-60.

### S3-14 - Indicador de la parte analizada como campo libre (H2, B)

- `VAULT nota 13:100`: "RN-PT-80 | AL, AM y DI leen cifras **solo** de la HDC".
- `REPO/maqueta/js/forms.js:379`: el indicador se calcula de la hoja 10 ("MCG = (ingresos - costos) / costos") **solo si esta vacio** (`if (e.pliParte == null)`).
- `REPO/maqueta/js/ficha.js:302` y `:323`: campo "Indicador de la parte analizada (%)" editable; el valor digitado va al informe y al XML.
- `REPO/CASOS-DE-USO.md` CU-54 y la historia de temporada (paso 80) dicen que "sale de la hoja 10 de la MAT".

**Por que es hueco.** Si el cliente corrige la hoja 10 despues del primer calculo, el indicador no se recalcula; y cualquiera puede escribir otro valor sin motivo ni rastro de origen. Queda un 3,00 % en el informe que puede no corresponder a los 4.700 / 4.563 MM con que se calcula el ajuste (ver S3-06). En los datos sembrados ya hay un caso: un encargo TU/MO con indicador 7,0 cuando sus cifras dan MCG 7,14 y MO 6,67.

**Correccion sugerida.** Indicador siempre derivado (segun el PLI elegido) de las cifras de la HDC; si se permite sobrescribir, con motivo, autor y marca visible.

### S3-15 - Moneda y tasa de cambio (H2, B)

- `VAULT nota 12:40`: `Operacion (..., naturaleza, cosdedren, moneda)`; `VAULT nota 12:88`: "Dinero: decimal exacto, con **moneda** (COP por defecto) y **unidad**".
- La matriz de la maqueta no tiene moneda ni unidad por fila (`REPO/maqueta/js/ficha.js:235-260`).
- Unica conversion: `REPO/maqueta/js/novedades.js:326`: `var TRM = 4000; // valor de prueba`; `:396-399`: si las operaciones suman mucho menos que los ingresos, "Parece estar en USD"; `:440`: `monto: o.monto * TRM`. Caso NV-C06 (`REPO/manual/index.html:3205-3220`): "USD 650.000 x TRM 4.000 = $ 2.600.000.000".
- `REPO/maqueta/js/porque.js:1346`: "convierte con la TRM del parametro del ano ... porque la tasa aprobada tiene fuente y fecha (RN-PT-02)".

**Por que es hueco.** La conversion se presenta como regla ("RN-PT-51 extendida") con una sola tasa anual y una sola moneda supuesta. La operacion real de un grupo trae varias monedas y fechas. No encontre en el marco legal del vault que tasa debe usarse para el 1125 (de la fecha de la operacion, promedio o de cierre), asi que no puedo decir cual es la correcta; la maqueta tampoco puede, y por eso marca "[Verificar con asesor]", pero el manual lo cuenta como funcion resuelta. Suponer USD por un orden de magnitud es un atajo: la relacion real seria cercana a 4.000, no a 1.000, y un error de "miles de pesos" daria la misma senal.

**Correccion sugerida.** Moneda y unidad por fila en la matriz; la tasa como dato con fuente, fecha y criterio aprobado por la firma; la alerta de magnitud solo como alerta, sin proponer la moneda.

### S3-16 - "Presentar (simulado)" (H2 + H3, B)

- `VAULT nota 05:15`: presentar "esta **fuera de alcance**: lo hace el contribuyente con su firma electronica"; `VAULT nota 10:101-107`: "El cliente carga el acuse al expediente"; `VAULT nota 12:68`: "El cliente carga el acuse (EXITOSO, numero de formulario)".
- `REPO/maqueta/js/ficha.js:96`: boton "Presentar (simulado)" para la socia; `:195-206`: marca DI, IL e IM Presentadas y CbC Notificada con "Acuse DIAN 91xxxxxx (simulado)". Solo exige la aprobacion de emision.
- `REPO/CASOS-SIMULADOR-MAQUETA.md` G03: "Lo hace: Sofia Socia"; "simula la presentacion generando un acuse por obligacion". Resultado: "Acuse DIAN 91175478 (simulado)" (8 digitos).
- Historia de temporada, pasos 116-119: lo hace el cliente; un acuse de 8 digitos se rechaza porque "tiene de 9 a 14 digitos".

**Por que es hueco.** Hay dos caminos para el mismo hecho con actores distintos (H3): en uno la firma "presenta" las cuatro obligaciones con un clic y en el otro el cliente carga cada acuse. El primero no existe en el requerimiento y, aunque rotulado "simulado", ensena una funcion que el sistema no tendra. Ademas el acuse que genera el propio boton (8 digitos) no pasaria la validacion que la maqueta aplica al cliente (9 a 14). Y el orden real (XML 1125 "EXITOSO" antes del F120, segun el Manual DIAN del vault) no se refleja: la DI queda Presentada sin paquete ni XML.

**Correccion sugerida.** Quitar el boton de la socia y dejar un unico camino: el cliente registra el acuse por obligacion; para la DI, primero el resultado del cargue del XML.

### S3-17 - Textos sueltos que no corresponden al codigo (H1, C)

- `REPO/manual/index.html:1583`: "RN-PT-31 exige Tax ID, pais y ciudad del vinculado del exterior". La validacion solo revisa el Tax ID (`REPO/maqueta/js/legal.js`, `validarMatriz`: `!v.taxId`).
- `REPO/CASOS-SIMULADOR-MAQUETA.md` S14: el vinculado tipo 6 "debe tener documento NIT (31) y pais Colombia". El codigo solo mira el pais (`REPO/maqueta/js/reglas.js:411`).
- `REPO/manual/index.html:1510`: el caso de uso CU-23 (validaciones de la matriz) lleva el bloque "Por que" del caso D02 (paquete bloqueado por R1125-11); `:1855`: el CU-62 lleva el bloque generico de la historia H14.

## 3. Dudas (no confirmadas; no cuentan como hallazgo)

1. Tipo de vinculacion de un vinculado en jurisdiccion no cooperante: la maqueta siembra a "Demo Trading Ltd." (Bahamas) con tipo 5 (`REPO/maqueta/js/data.js:106`). La nota 02:28 reserva el 7 para cuando **no** hay vinculacion; si hay vinculacion y ademas JNC, no pude confirmar que codigo prevalece.
2. Resultado por encima del rango: no encontre en el vault como se trata (si hay ajuste y en que sentido). La maqueta calcula el mismo ajuste que por debajo.
3. Concepto DIAN 16119 de 2025 (tope del ajuste y ajustes proporcionales con TU): la nota 08 lo marca "fuera de la carpeta - Verificar texto completo". La maqueta lo aplica como regla; sigue sin fuente primaria.
4. `ValorTotal` de la cabecera: el Anexo (`:122`) dice literalmente "sumatoria de la casilla..." y el vault lo tiene pendiente; la maqueta suma los montos. No lo pude confirmar.
5. Codigo de pais: la maqueta usa ISO numerico y lo advierte en pantalla; la tabla de paises de la DIAN no esta en el vault.
6. "Un acuse de la DIAN tiene de 9 a 14 digitos" (`REPO/maqueta/js/doc.js:417-426`): no encontre respaldo en el vault.
7. Caso D03: el contexto habla de "fila 2" y el esperado de "celda D3"; no revise el script del simulador para saber cual es.
8. Estado de la historia de temporada tras rechazar dos comparables: con los 8 restantes el rango recalculado es Q1 3,85, mediana 6,00, Q3 7,65. No localice en el manual la cifra que muestra ese paso para compararla.
9. Caso NV-F01 (la DIAN rechaza el XML y "los errores salen por casilla"): no verifique que formato tiene la respuesta real de la DIAN.

## 4. Revisado y sin hueco

- **Rango intercuartil con 10 comparables**: posiciones 5,5 / 3,25 / 7,75; Q1 **4,30**, mediana **7,15**, Q3 **9,45**, minimo 2,10, maximo 14,00. Coincide el codigo (`legal.js:146`), CU-30, el caso E01 y el ejemplo de la nota 03. El algoritmo es el literal del DUR 1.2.2.2.4.5.
- **Con 9 comparables** (sin el de 14,00): Q1 4,00, mediana **6,80**, Q3 8,10. Coincide con E02 y la historia H8.
- **Restaurar el comparable**: la mediana vuelve a 7,15 (7,15 > 6,80 > 7,15), como dice el caso de novedades.
- **Parte analizada 3,00 %**: (4.700 - 4.563) / 4.563 = 3,0024 %; fuera del rango por debajo del Q1. Coherente con el indicador sembrado.
- **Totales del F120, EMPRESA DEMO**: casilla 27 = 5 registros; 28 = $ 2.450 MM; 29 = $ 3.195 MM; 32 = $ 1.800 MM. El caso D02 dice "5 registros": coincide.
- **Totales, INDUSTRIAS MUESTRA**: casilla 27 = 3 y casilla 29 = $ 6.300.000.000. Coincide con D04.
- **Casillas 32 y 33**: la maqueta suma el principal de los tipos 42 y 13; el Instructivo (`:158-163`) las define como "Monto total del principal recibido / prestado". Es correcto (la advertencia en pantalla sobre "saldo al cierre" sobra para estas dos casillas; si aplica a `saldoprin`).
- **Mapeo de las casillas 27 a 31** (items; ingresos 01-29; egresos 30-58; aportes 59-60; informacion adicional 61-63): coincide con el Instructivo.
- **Umbral por tipo**: 45.000 UVT x 49.799 = $ 2.240.955.000; principal de 2.500 MM = 50.202 UVT. Coincide con CU-25.
- **Conversion del caso NV-C06**: 650.000 x 4.000 = $ 2.600.000.000. Aritmetica correcta.
- **Nombre del XML**: `Dmuisca_010112513202600000001.xml` cumple el patron cc + 01125 + version 13 + ano + consecutivo de 8.
- **Metodos**: PC, PR, CA, PU, TU, los cinco del art. 260-3 segun la nota 03.
- **R1125-06 y R1125-07**: si se evaluan (PC sin indicador; PR, CA, TU con indicador) y bloquean el paquete, como dicen CU-26 y la historia de temporada (paso 73).
- **Cambio de rango desactualiza nodos y paquete** (RN-PT-81): comprobado en `doc.js:117-128` y `ficha.js:323`, `:338` al agregar un comparable o cambiar el indicador (solo si el encargo ya tiene documento sin publicar).
- **F-C3 sin descarte no se guarda** (RN-PT-61) y **comparable sin fuente bloquea** (RN-PT-65): el codigo lo hace.
- **Avisos de simulacion**: el manual (`index.html:12`), el boton "Presentar (simulado)", el XML ("no se presenta ante la DIAN") y la base de comparables ("simulado") estan rotulados; ningun texto dice que el sistema firme o presente de verdad.
