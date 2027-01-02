# Casos de uso - Modulo Precios de Transferencia (Capa 12)

> SIMULACION: maqueta de un modulo en construccion. Banco de casos del manual simulado (`manual/index.html`), tomado de la
> ficha `17 - Hand-off manual simulado Precios de Transferencia` del vault (olas 0 a 7) mas los casos propios de la maqueta.
> Datos ficticios. Los 351 casos automaticos del simulador de la maqueta estan en `CASOS-SIMULADOR-MAQUETA.md`.

## Actores

| Codigo | Lado | Que hace |
|---|---|---|
| T-MET | Firma | Prepara parametros del ano y catalogos |
| T-GER | Firma | Crea encargos, revisa y devuelve formularios, programa flujos |
| T-SOC | Firma | Aprueba parametros, las compuertas C-ARR y C-AM y la emision (C-EMI) |
| T-DOC | Firma | Matriz, vinculados, analisis economico, paquete 1125 |
| T-QA | Firma | Hallazgos con evidencia RI-nn y semaforo |
| C-ADM / C-COL | Cliente | Diligencian y envian formularios desde el portal |
| Sistema | - | Calcula sujecion, vencimientos, rango y sanciones; valida; dispara flujos; bitacora |

Perfiles: **Configuracion**, **Firma**, **Cliente**.

## A. Parametros del ano y sujecion (Ola 0)

| CU | Caso | Actor | Perfil | Resultado esperado | Ficha | Caso automatico |
|---|---|---|---|---|---|---|
| CU-01 | Cargar los parametros del ano con su fuente | Metodologia (T-MET) | Configuracion | el ano queda en Borrador con cada cifra, festivos, lista JNC y tarifas de sancion, todo con su fuente y cada cambio anotado. | A01 | A03, A09, PA-11, PA-16, PA-17, PA-18, PA-19, PA-20 |
| CU-02 | Aprobar los parametros del ano | Socio (T-SOC) | Configuracion | estado Aprobado, con quien y cuando; desde ahi se pueden crear encargos de ese ano. | A02 | A03, PA-21 |
| CU-03 | Bloqueo por ano sin parametros aprobados (RN-PT-01) | Gerente (T-GER) | Firma | el asistente se detiene con el motivo; no se calcula nada con cifras en borrador. | A03 | A02 |
| CU-04 | Calcular la sujecion de una entidad | Sistema | Firma | obligaciones DI, IL por tipo, IM y pais por pais, cada una con la regla, la cifra que la activo y su fuente. | A01 | B01, B04, NR08, NR10, FI-05 |
| CU-05 | Calcular el vencimiento por ultimo digito del NIT | Sistema | Firma | NIT terminado en 4, AG 2025: 14/09/2026; pais por pais: 15/12/2026. | A05 | B03 |
| CU-56 | Fecha de consulta de cada parametro y recordatorios del ano | Metodologia (T-MET) y Socia (T-SOC) | Configuracion | cada bloque de parametros guarda la fuente y la fecha en que se consulto; sin fecha el ano no se aprueba. Los dias de aviso antes del vencimiento (7, 3 y 1) tambien son parametro y el worker los envia. | - | S01, S02, S08 |
| CU-57 | Sujecion trazable y alcance contratado | Gerente (T-GER) | Firma | cada obligacion muestra la regla y la cifra que la activo; el alcance contratado puede ir mas alla de la sujecion, con alerta, pero nunca por debajo de lo que la ley exige. | - | S03, S04, S05, S06, PA-01, PA-02, PA-03 |

## B. Clientes, encargos y portal (Ola 1)

| CU | Caso | Actor | Perfil | Resultado esperado | Ficha | Caso automatico |
|---|---|---|---|---|---|---|
| CU-06 | Registrar el cliente con NIT y DV validado | Gerente (T-GER) | Firma | cliente creado; un DV que no cumple el modulo 11 de la DIAN no deja seguir. | B01 | A01 |
| CU-07 | Registrar vinculados del exterior, uno en jurisdiccion no cooperante | Gerente (T-GER) | Firma | el vinculado en JNC queda marcado y cambia los topes que aplican. | B02 | A01, B01, FI-06, FI-07 |
| CU-08 | Crear el encargo | Gerente (T-GER) | Firma | encargo ENC-AA-NNN en Borrador, con obligaciones, vencimiento, semaforo, flujos programados, el arbol provisional del documento y la lista de insumos. | B03 | A01, A06 |
| CU-09 | Activar el encargo y avisar al cliente | Socio (T-SOC) | Firma | biblioteca anclada (RN-PT-04), fecha limite de insumos del cliente, aviso al contacto del cliente sin cifras ni vinculados (RN-PT-96) y tarjetas en el tablero. | B04 | A07, F04 |
| CU-10 | Primer ingreso del cliente: invitacion, contrasena, segundo factor y que le falta | Administrador del cliente (C-ADM) | Cliente | con la invitacion vigente (72 h), su contrasena, un segundo factor registrado en su telefono y la autorizacion de datos entra al portal y ve cuantos formularios le faltan. | B05 | H03, H04, C01, H01 |
| CU-11 | Invitar a colaboradores y externos con vencimiento | Administrador del cliente (C-ADM) | Firma, Cliente | el administrador del cliente invita por encargo y por secciones; sin fecha de vencimiento un externo no se invita (RN-PT-98); la firma no invita, pero ve los accesos. | B06 | H05, C05, H13, H14, H15, EQ-01, EQ-02, EQ-03 |
| CU-12 | El cliente solo ve lo suyo | Colaborador del cliente (C-COL) | Cliente | solo los encargos que le asignaron, tres pestanas, solo sus secciones; una URL de otro cliente devuelve 403 y queda registrada. | B07 | H01, H06, PC06 |
| CU-13 | El cliente consulta sus entregables y sus vencimientos | Administrador del cliente (C-ADM) | Cliente | el cliente llega desde su menu a los entregables de cada encargo y al calendario de sus vencimientos; con varios encargos, cada fecha lo lleva al suyo. | - | H11, H12 |
| CU-14 | La grilla de encargos con todo su poder | Socio (T-SOC) | Firma | filtros guardados, agrupacion con subtotales, filas marcadas e indicadores que filtran. | - | A05, H02, FT-13 |
| CU-59 | Vinculados: direcciones por fuente y grupo documentado | Documentador (T-DOC) | Firma | un vinculado puede traer direcciones de varias fuentes; si no coinciden se muestran todas con su fuente. Un encargo de grupo exige matriz ultima, directa y soporte antes de que la socia pueda aprobar C-AM. | - | S09, S10, TP04 |
| CU-64 | Copiar la configuracion de un encargo a otro ano | Gerente (T-GER) | Firma | copiar un encargo lleva la configuracion (cliente, vinculados, tipos de operacion, metodo, alcance, programaciones) a un ano con parametros aprobados, nunca el contenido. | - | S25 |
| CU-76 | Estado del encargo y de cada obligacion | Gerente (T-GER) | Firma | el encargo muestra uno de los once estados del requerimiento, de Borrador a Archivado, y cada obligacion el suyo (Pendiente, Documentada, Entregada al cliente, Presentada). El estado no se escoge: se deduce de lo que paso. | - | ES-01, ES-04, PA-29, PA-30, FI-01, FI-09, FI-10, FI-12, FT-15 |
| CU-77 | Lector del cliente: consulta y descarga | Lector del cliente (C-LEC) | Cliente | el lector ve lo que su empresa entrego y descarga lo que la firma publico. No diligencia, no envia, no invita a nadie y no carga acuses ni archivos. | - | RL-01, RL-02, RL-03 |
| CU-78 | Invitado externo: una seccion, un encargo y fecha de vencimiento | Invitado externo (C-INV) | Cliente | una persona de fuera de la empresa (por ejemplo, de la casa matriz) diligencia solo la seccion que le asignaron, de un solo encargo y hasta una fecha. Vencida, su portal deja de abrir y solo el administrador de la empresa lo renueva. | - | RL-04, RL-05, RL-06 |
| CU-79 | Sin rol en el modulo: administrador de la empresa y soporte | Administrador de plataforma (T-ADM) y Soporte (T-SOP) | Configuracion | quien administra la empresa o da soporte, sin rol en Precios de Transferencia, solo ve los parametros del ano en consulta. El administrador asigna los roles del equipo; ninguno de los dos lee el contenido de los encargos. | - | RL-07, RL-09, RL-12, PA-14, PA-15 |

## C. Formularios del cliente (Ola 2)

| CU | Caso | Actor | Perfil | Resultado esperado | Ficha | Caso automatico |
|---|---|---|---|---|---|---|
| CU-15 | Diligenciar el F1 y enviarlo con declaracion de veracidad | Administrador del cliente (C-ADM) | Cliente | F1 Enviado con quien declaro y cuando; los errores se senalan al escribir y cada cambio se guarda solo. | C01 | C01, PC07, FC-02, FC-06 |
| CU-16 | Descargar la MAT como plantilla de 10 hojas, diligenciarla fuera de linea y recargarla | Colaborador del cliente (C-COL) | Firma, Cliente | resumen de lo leido (vinculados, operaciones, totales y alertas) antes de confirmar; al confirmar queda en el expediente. | C02 | C08 |
| CU-17 | Cargar estados financieros grandes y un Excel con residuos | Colaborador del cliente (C-COL) | Cliente | evidencia RI-nn con version y huella SHA-256; aviso al cliente, sin nombres, por contenido que no parece suyo y vinculos externos (RN-PT-44); el detalle queda para la firma. | C03 | C09, S12, AR-01, AR-02, AR-03, AR-04, AR-05, AR-06, PA-22, PA-24 |
| CU-18 | Proponer una brecha (un anexo que no existe) | Administrador del cliente (C-ADM) | Cliente | la brecha queda propuesta con su motivo y cuenta como respondida para enviar; la firma decide si la admite y, admitida, la socia la ve antes de aprobar C-ARR. Solo cabe en contratos, organigrama, politica del grupo y licencia. | C04 | C06, PC03, PC04, PC05 |
| CU-19 | Devolver un formulario con observacion por campo | Gerente (T-GER) | Firma, Cliente | la observacion queda en el campo; el cliente responde; la firma la cierra y solo entonces acepta. | C05 | C02, C07, C11, C12, C13, FC-03, FC-04, FC-05, FC-07 |
| CU-20 | Tasa con error de escala en el F4 (RN-PT-51) | Administrador del cliente (C-ADM) | Cliente | el campo se marca y no deja enviar; con 6,8 se envia. | - | C03, PA-06 |
| CU-21 | El tablero no deja avanzar sin insumos completos | Gerente (T-GER) | Firma | movimiento rechazado con el motivo (compuerta C-ARR) y registrado en la bitacora. | C06 | F03, F05, FT-01, FT-02, FT-03, FT-04 |
| CU-22 | Aceptar los formularios y aprobar la compuerta C-ARR | Gerente (T-GER) y Socio (T-SOC) | Firma, Cliente | el gerente acepta todos los formularios que aplican; el socio aprueba C-ARR y el encargo pasa a Analisis. Sin el F2 no hay arranque. | C07 | C04, C10, PC01, PC02, FI-02, FI-03, FI-04 |
| CU-49 | Calificar la matriz de riesgos del F2 (40 riesgos en 7 familias) | Administrador del cliente (C-ADM) | Cliente | por cada riesgo que aplica: probabilidad e impacto (1 a 5), inherente = probabilidad x impacto, residual = inherente x factor del control; el resumen cuenta cuantos aplican y la familia con mayor residual. | - | R01, R02, R03, R04 |
| CU-50 | F3: competencia, mercado y segmentos que suman 100 % (RN-PT-46) | Administrador del cliente (C-ADM) | Cliente | tablas repetibles de competidores y segmentos; si los segmentos no suman 100 % el sistema avisa sin bloquear. | - | M01, M02, PA-05 |
| CU-51 | F4: financiamiento en 10 bloques y subcapitalizacion (art. 118-1) | Administrador del cliente (C-ADM) | Cliente | sin prestamos el F4 se envia corto; con prestamos pide prestamista, principal, tasa, plazo, tasas especiales con su indice, garantias, terminos y la relacion deuda / patrimonio; sobre 2 a 1 exige la certificacion del revisor fiscal. | - | N01, N02, N03, PA-04 |
| CU-52 | F5 (PROPUESTA) y F6: marcar y reactivar No aplica | Gerente (T-GER) | Firma | al crear el encargo el sistema marca No aplica el F5 (sin servicios ni intangibles) y el F6 (sin grupo multinacional); el gerente o el socio pueden reactivarlos o volver a marcarlos con motivo; C-ARR solo exige los que aplican. | - | P01, P02, Q01, PA-07, FC-01, PO-01 |
| CU-53 | F6: grupo multinacional y umbral del informe pais por pais | Administrador del cliente (C-ADM) | Cliente | con grupo multinacional pide matriz, pais, organigrama, entidad que presenta el pais por pais e ingresos consolidados; el sistema compara con el umbral de 81.000.000 UVT (RN-PT-15). | - | Q02 |
| CU-54 | MAT: plantilla de 10 hojas y cuadre con los estados financieros | Administrador del cliente (C-ADM) | Cliente | la plantilla de la matriz tiene 10 hojas (la prioritaria es Reporte Operaciones); al confirmar quedan leidas y la hoja 10 alimenta la validacion V2 y el indicador de la parte analizada. | - | T01, C08, NR09 |
| CU-60 | Portal: marcas de borrador y texto con forma de instruccion | Administrador del cliente (C-ADM) y Gerente (T-GER) | Cliente, Firma | el envio se bloquea si quedan marcas de borrador; un texto con forma de instruccion para la IA se marca y se trata como dato. | - | S11, S22 |

## D. Matriz de operaciones y declaracion informativa (Ola 3)

| CU | Caso | Actor | Perfil | Resultado esperado | Ficha | Caso automatico |
|---|---|---|---|---|---|---|
| CU-23 | Matriz de operaciones con validaciones | Documentador (T-DOC) | Firma | cada hallazgo con su regla y su celda (hoja, columna y fila): vinculado sin Tax ID, descuadre contra estados financieros. | D01 | D03, D02, D11, D12 |
| CU-24 | Detectar una tasa con error de escala en la matriz | Sistema | Firma | alerta RN-PT-51 en la fila del prestamo; corregida, desaparece. | D02 | D01 |
| CU-25 | Sujecion por tipo de operacion (prestamos por el principal) | Sistema | Firma | los tipos a documentar en el informe local quedan marcados. | D03 | B02, NR07 |
| CU-26 | Generar el paquete de soporte de la declaracion (formato 1125) | Documentador (T-DOC) | Firma | con una regla del formato incumplida no se genera; sin errores queda Generado (simulado) con los totales de las casillas 27 a 33 y la tabla del formato casilla por casilla. | D04 | D02, D04, D05, D06, D07, D08, D09, D10 |
| CU-27 | Generar el XML del formato 1125 | Documentador (T-DOC) | Firma | archivo XML con la estructura del Anexo T6.3 y su nombre Dmuisca_...; la firma no lo presenta: lo presenta el cliente. | D05 | D04, PA-26 |
| CU-61 | Hoja de datos consolidada, OCR validado y lista de chequeo R1125 | Documentador (T-DOC) | Firma | la HDC es la unica fuente de cifras del encargo; una lectura OCR con confianza baja espera validacion humana; las reglas del formato 1125 se chequean antes de generar el paquete, cada una con un estado que dice si se pudo probar. | - | S13, S14, IA-04 |
| CU-69 | Chequear el XML 1125 antes de presentarlo | Documentador (T-DOC) | Firma | la lista R1125 revisa la matriz; este chequeo revisa el archivo que se presenta: que este bien formado, las reglas R1125 que se ven en el XML y que corresponda a la matriz vigente. Sirve tambien para un XML armado en otro sistema. | - | OP01, OP02, OP03 |

## E. Analisis economico (Ola 4)

| CU | Caso | Actor | Perfil | Resultado esperado | Ficha | Caso automatico |
|---|---|---|---|---|---|---|
| CU-28 | Justificar el metodo y descartar los demas (F-C3) | Documentador (T-DOC) | Firma | sin la justificacion con los cuatro criterios y el descarte de cada metodo no elegido, el F-C3 no se guarda y el chequeo del analisis queda incompleto (RN-PT-61). | E01 | E03, E04, IA-03, IA-05 |
| CU-29 | Comparables con fuente y fecha; rechazar con motivo | Documentador (T-DOC) | Firma | lista de aceptados y rechazados; un comparable sin fuente deja incompleto el chequeo del analisis (RN-PT-65). | E02 | E02, E03, E10, CE03, PA-08, PA-23 |
| CU-30 | Calcular el rango intercuartil paso a paso | Sistema | Firma | Q1 4,30; mediana 7,15; Q3 9,45 (calculo literal del DUR; da lo mismo que CUARTIL.INC de Excel, no use CUARTIL.EXC). El indicador de la parte analizada se calcula con sus cifras. | E03 | E01, E05, E09 |
| CU-31 | Parte analizada fuera del rango: propuesta de ajuste a la mediana y confirmacion | Documentador (T-DOC) | Firma | el sistema propone el ajuste segun el indicador, con la formula a la vista; va a la casilla 86 solo cuando una persona lo confirma. Si cambia el rango o una cifra, hay que confirmarlo de nuevo. | E04 | E01, E02, E05, E07, E08 |
| CU-32 | Cambio en el rango: entregables desactualizados | Documentador (T-DOC) | Firma | las secciones que usan el rango (resumen, 3.10 y 4) y el paquete DI quedan Desactualizados; el documento sale de Candidato (RN-PT-81). | E05 | E06 |
| CU-62 | Analisis: commodities, pagos a JNC y EEFF segmentados | Documentador (T-DOC) | Firma | una operacion de commodity exige PC con politica, formula, fecha y fuente; los pagos a una JNC exigen documentar la contraparte antes del 3.1; los EEFF segmentados exigen tres soportes para que el analisis quede completo. | - | S16, S17, S18, S19, S20, S21 |
| CU-80 | Analisis del prestamo: la tasa pactada frente a tasas comparables | Documentador (T-DOC) | Firma | el prestamo cuyo tipo supera el tope de documentacion tiene su propio analisis: seis factores de comparabilidad, tasas comparables con fuente y fecha, y el rango. Dentro del rango se confirma; fuera, el sistema solo avisa: exige el sustento y no calcula ajuste. Sin el analisis confirmado la emision no se aprueba. | - | PR-01, PR-02, PR-03, PR-04, PR-05, PR-06 |

## F. Biblioteca metodologica y documento (Ola 5)

| CU | Caso | Actor | Perfil | Resultado esperado | Ficha | Caso automatico |
|---|---|---|---|---|---|---|
| CU-33 | Crear una seccion nueva en la biblioteca metodologica | Metodologia (T-MET) y Socio (T-SOC) | Configuracion | version nueva de la biblioteca, preparada por metodologia y aprobada por la socia; la seccion aparece en los encargos nuevos, no en los activos (RN-PT-04). | F01 | A08, BB01, BB02, BB03 |
| CU-34 | Abrir una seccion del documento con su protocolo e insumos | Documentador (T-DOC) | Firma | panel con protocolo, normas, insumos con su estado y plantilla; sin insumo listo la seccion no se redacta (RN-PT-85). | F02 | G05 |
| CU-35 | Generar un borrador de la seccion con IA (simulado) | Sistema | Firma | borrador con marca de validacion donde falta fuente; la marca se resuelve con la fuente del expediente. | F03 | G05, IA-01, IA-02, G15, PA-25 |
| CU-36 | Aceptar el borrador y aprobar la seccion | Documentador (T-DOC) | Firma | nadie aprueba un borrador sin aceptarlo (RN-PT-84) ni con marcas (RN-PT-82); aprobada, el avance sube por peso. | F04 | G05, G14 |
| CU-37 | Verificacion cruzada y cotejo informe local contra declaracion | Sistema | Firma | si el metodo o el PLI difieren, reporte al expediente, hallazgo A y el documento no pasa a Candidato (RN-PT-87); sin diferencias, Candidato. | F05 | G06, G02, TP02, G13 |
| CU-38 | Detector de residuos en el texto | Sistema | Firma | un codigo interno olvidado impide Candidato y bloquea C-EMI (RN-PT-88). | F06 | G07 |
| CU-63 | Documento: marca de agua y cobertura legal de los 30 numerales | Documentador (T-DOC) | Firma | lo no aprobado lleva marca de agua BORRADOR y lo publicado es inmutable; cada numeral del informe local tiene un nodo o un No aplica con motivo. | - | S23 |
| CU-65 | Informe maestro: cinco bloques, cada uno con su insumo | Socio (T-SOC) y Documentador (T-DOC) | Firma | con el arranque del encargo aprobado, la socia decide la compuerta C-AM con la propiedad del grupo a la vista; despues el informe maestro se arma en la pestana Maestro y pais por pais con los bloques IM-1 a IM-5 del DUR 1.2.2.2.2; cada bloque se redacta solo con su insumo completo y se aprueba. | - | IM01, IM02, IM04, MC01, CE01, CE02, CE11 |
| CU-66 | Informe maestro en ingles o del grupo | Gerente (T-GER) | Firma | el informe maestro puede ir en ingles: la DIAN puede pedir la traduccion oficial, que vence a 20 dias habiles desde la fecha del requerimiento. Si el grupo presenta un solo informe, se adjunta y cubre los cinco bloques. | - | IM03, IM05, IM06, MC04, PA-27 |

## G. Calidad y emision (Ola 6)

| CU | Caso | Actor | Perfil | Resultado esperado | Ficha | Caso automatico |
|---|---|---|---|---|---|---|
| CU-39 | Registrar un hallazgo: sin evidencia RI-nn no se guarda | Calidad (T-QA) | Firma | sin RI-nn se rechaza (RN-PT-91); con severidad, capa, tipo y evidencia se guarda y recibe su codigo (C2-1). | G01 | G01 |
| CU-40 | Hallazgos y semaforo; solo Calidad cierra, con evidencia | Calidad (T-QA) | Firma | un A abierto pone el semaforo en rojo, un B en amarillo, un C o un D no lo cambian (RN-PT-92); solo Calidad cierra y con evidencia de la correccion. | G02 | G01, G08, H02, G12 |
| CU-41 | El documentador no puede aprobar la emision | Documentador (T-DOC) | Firma | bloqueado por segregacion: solo el socio aprueba C-EMI. | G03 | G02, G11, CE06 |
| CU-42 | El socio aprueba la emision (C-EMI) | Socio (T-SOC) | Firma | con un hallazgo A sin resolver, residuos, el documento fuera de Candidato o sin una revision de calidad vigente no se aprueba; con todo en orden (F-C3 guardado, paquete de la declaracion vigente, informe de revision emitido y compuertas C-AM y C-EXT decididas), si. Si algo cambia despues, la aprobacion se cae. | G04 | G02, G03, TP03, CE04, CE05, CE08, CE09 |
| CU-43 | Publicar la version y que el cliente descargue | Gerente (T-GER) y Administrador del cliente (C-ADM) | Firma, Cliente | version inmutable con huella SHA-256; enlace de 15 minutos; cada descarga e intento vencido quedan en la bitacora (RN-PT-97). | G05 | G09, H07, CE10 |
| CU-71 | Suplencia de la socia para aprobar la emision | Socia (T-SOC) | Firma | cuando la socia no esta, delega su aprobacion de la emision (C-EMI) en otro socio por fechas. La suplencia vence sola y queda en la bitacora de cada aprobacion. | - | OP06, OP07, OP08, FT-14 |
| CU-72 | Aprobar la emision desde el celular | Socio (T-SOC) | Firma | el gerente pide la aprobacion al celular del socio del encargo (o de su suplente vigente) con un enlace personal; el socio revisa y aprueba en el telefono. | - | OP09, OP10, CE07, PA-32 |
| CU-73 | Informe de revision y matriz de hallazgos | Calidad (T-QA) | Firma | cada ronda de revision deja en el expediente el informe de revision y la matriz de hallazgos, con el semaforo de calidad del momento; la siguiente ronda dice que paso con cada hallazgo de la anterior. Sin una revision vigente la socia no puede aprobar la emision. | - | CA-03, CA-04, CA-05 |
| CU-74 | Hallazgo parcial o aceptado con motivacion | Calidad (T-QA) y Socia (T-SOC) | Firma | un hallazgo corregido a medias queda Parcial y sigue bloqueando; si no se va a corregir, la socia del encargo lo acepta con una motivacion escrita y deja de bloquear. Los cuatro estados del requerimiento: Abierto, Parcial, Cerrado y Aceptado con motivacion. | - | CA-01, CA-02 |

## H. Presentacion, seguimiento y flujos programados (Ola 7)

| CU | Caso | Actor | Perfil | Resultado esperado | Ficha | Caso automatico |
|---|---|---|---|---|---|---|
| CU-44 | Estado por obligacion y acuses | Administrador del cliente (C-ADM) | Cliente | el cliente carga el archivo del acuse de cada obligacion, con su numero y su fecha; el sistema verifica que corresponda (formulario, NIT, ano y version publicada). Con todos, cada obligacion queda Presentada y el pais por pais Notificado con el acuse de la declaracion; el encargo sigue Entregado hasta que la socia lo cierre (CU-75). | H01 | H08, H16, H17 |
| CU-45 | Calcular la exposicion por presentar tarde | Socio (T-SOC) | Firma | sancion con fechas, base, tarifa, minimo, tope que limito, reduccion del art. 640 del ET y norma; los dias pueden contarse calendario o habiles. Es una estimacion de exposicion, no una liquidacion. | H02 | G04, H10, NR04, NR05, NR06, PA-10, FI-08 |
| CU-46 | Cartera: semaforos y vencimientos | Socio (T-SOC) | Firma | cartera con encargos por color, barras por etapa, vencimientos de 6 semanas, rojos con su motivo y pendientes vencidos del cliente; el encargo en riesgo se encuentra con un clic. | H03 | H02, H09, B03, FT-11 |
| CU-47 | Bitacora de mejora continua | Calidad (T-QA), Metodologia (T-MET) y Socio (T-SOC) | Configuracion | el mismo tipo de hallazgo en tres encargos genera una alerta y una propuesta de cambio; metodologia la acepta, la socia la aprueba y sube la version de la biblioteca. | H04 | G10, PA-28 |
| CU-48 | Programar los flujos y dejarlos correr | Gerente (T-GER) | Firma | cada obligacion dispara su flujo N dias antes del vencimiento y crea la tarjeta en el tablero. | - | F01, F02, F06, F07, TP01, FT-05, FT-06, FT-07, FT-08, FT-09, FT-10 |
| CU-55 | Constructor: codigo estable y destino de cada campo del catalogo | Gerente (T-GER) | Firma | los ocho formularios (F1 a F6, MAT y F-C3) viven en el constructor con codigo FORX-201 a FORX-208; cada campo tiene clave estable formulario.seccion.campo y su destino en el documento. | - | U01, F07 |
| CU-58 | Calendario: dia habil, hito RUT/IFE y avisos | Gerente (T-GER) | Firma | el calendario trabaja con el dia habil del parametro de festivos, muestra el hito RUT/IFE tres dias habiles antes de cada vencimiento y los avisos de 7, 3 y 1 dia. | - | S07, PA-12, FT-12 |
| CU-67 | Pais por pais: rol de la entidad, umbral y tablas por jurisdiccion | Gerente (T-GER) y Documentador (T-DOC) | Firma | la entidad presenta el informe pais por pais si es matriz residente, sustituta designada o entidad por falla sistemica, y el grupo supera 81.000.000 UVT; las tablas piden nueve cifras por jurisdiccion y sus entidades con su actividad principal, y dicen que falta mientras esten incompletas. | - | CB01, CB02, CB03, CB06 |
| CU-68 | Notificacion del pais por pais | Documentador (T-DOC) | Firma | toda entidad del grupo notifica quien presenta el pais por pais: en las casillas 37 a 44 del F120 si declara, o por correo a la DIAN si no. Si la que presenta es la propia entidad, la notificacion lleva sus datos. | - | CB03, CB04, CB05, MC02, MC03, MC05, NR01, NR02, NR03, PA-13 |
| CU-70 | Hora Colombia y UTC en la bitacora y en la presentacion | Gerente (T-GER) | Firma | cada evento guarda la hora; se muestra en hora Colombia (UTC-5) o en UTC. El vencimiento legal es una fecha del calendario colombiano, sin hora. | - | OP04, OP05 |
| CU-75 | Cerrar el encargo; el archivo llega solo | Socia (T-SOC) | Firma | con el acuse de todas las obligaciones y sin hallazgos por resolver, la socia del encargo lo cierra: queda en solo consulta, el sistema lo archiva a los 30 dias y lo conserva 10 anos desde el cierre. Los dos plazos son parametros. | - | ES-02, ES-03, PA-09, ES-05 |
| CU-81 | Fecha limite de insumos y pendientes vencidos del cliente | Gerente (T-GER) | Firma, Cliente | cada encargo tiene una fecha limite para que el cliente entregue su informacion. Pasada esa fecha, lo que siga en manos del cliente cuenta como pendiente vencido y cambia el semaforo: amarillo con alguno vencido, rojo con mas de cinco dias de atraso. | - | IN-01, IN-02, IN-03, IN-04, IN-05, IN-06, IN-07, IN-08, IN-09, IN-10, FI-11, FI-13, PA-31 |

## Simulaciones del manual (temporada completa e historias)

| Id | Tipo | Titulo | Perfil | Pasos |
|---|---|---|---|---|
| T1 | temporada | Temporada completa: un encargo nuevo de punta a punta | Configuracion, Firma, Cliente | 175 |
| H1 | historia | Nueva temporada: parametros del ano gravable | Configuracion | 10 |
| H2 | historia | Encargo nuevo: de la biblioteca a la activacion por la socia | Firma | 22 |
| H3 | historia | Primer dia del cliente en el portal | Cliente | 6 |
| H4 | historia | Primer ingreso seguro, equipo del cliente y permisos | Cliente | 15 |
| H5 | historia | Insumos con problemas hasta pasar la compuerta C-ARR | Firma, Cliente | 19 |
| H6 | historia | Insumos dificiles: plantilla de la MAT, archivos grandes y brecha | Firma, Cliente | 11 |
| H7 | historia | Matriz de operaciones y paquete del formato 1125 | Firma | 17 |
| H8 | historia | Analisis economico: rango, ajuste a la mediana y F-C3 | Firma | 10 |
| H9 | historia | Documento del informe local: de la plantilla a Candidato | Firma | 17 |
| H10 | historia | De la revision de calidad a la emision | Firma | 17 |
| H11 | historia | Publicar, descargar, cargar acuses y vigilar la cartera | Firma, Cliente | 20 |
| H12 | historia | Mejora continua: el mismo hallazgo en tres encargos | Configuracion | 7 |
| H13 | historia | El catalogo oficial de formularios: F2 riesgos, F3, F4, F5, F6 y la MAT | Firma, Cliente | 16 |
| H14 | historia | Las reglas de la nota 13 en pantalla | Configuracion, Firma, Cliente | 21 |
| H15 | historia | Informe maestro y pais por pais | Firma | 22 |
| H16 | historia | Entregables y operacion | Firma | 17 |

Ademas, los 351 casos automaticos de la maqueta tienen su simulacion paso a paso con veredicto (ver `RESULTADOS-CASOS.md`).
