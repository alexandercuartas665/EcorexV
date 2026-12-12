# Resultados de los casos - Modulo Precios de Transferencia (Capa 12)

> Variante "sin aplicacion" del metodo de manuales simulados: no hay PASA / FALLA. **MAQUETA** = el caso se recorre
> completo en la maqueta; **AMPLIADA** = se agrego un control a la maqueta para cubrirlo; **SOLO TEXTO** = se describe
> pero no se simula. Corrida del 12 dic 2026 sobre `maqueta/` (datos ficticios).

**Totales: 33 MAQUETA / 15 AMPLIADA / 0 SOLO TEXTO** (de 48 casos). Simulador automatico de la maqueta: 55 de 55 cumplen. Ningun caso queda SOLO TEXTO.

| CU | Caso | Estado | Capturas | Nota |
|---|---|---|---|---|
| CU-01 | Cargar los parametros del ano con su fuente | MAQUETA | h1-01 | Los festivos, la lista de jurisdicciones no cooperantes y las tarifas de sancion estan fijos en la maqueta; no se editan desde esta pantalla (E1). |
| CU-02 | Aprobar los parametros del ano | MAQUETA | h1-02, h1-05, h1-06 |  |
| CU-03 | Bloqueo por ano sin parametros aprobados (RN-PT-01) | MAQUETA | h1-03, h1-04 |  |
| CU-04 | Calcular la sujecion de una entidad | MAQUETA | h2-09, h2-10, h2-11 |  |
| CU-05 | Calcular el vencimiento por ultimo digito del NIT | MAQUETA | h1-07 |  |
| CU-06 | Registrar el cliente con NIT y DV validado | MAQUETA | h2-05, h2-06, h2-07 | El grupo (matriz ultima y directa) lo diligencia el cliente en el F1; el asistente no lo pide. |
| CU-07 | Registrar vinculados del exterior, uno en jurisdiccion no cooperante | MAQUETA | h2-08 |  |
| CU-08 | Crear el encargo | MAQUETA | h2-04, h2-12, h2-13, h2-14 |  |
| CU-09 | Activar el encargo y avisar al cliente | AMPLIADA | h2-15, h2-16, h2-17, h2-18 | Se agregaron a la maqueta el estado Borrador del encargo y el boton Activar encargo con su aviso (AMPLIADA). |
| CU-10 | Primer ingreso del cliente: invitacion, doble factor y que le falta | MAQUETA | h4-01, h4-02, h4-03, h4-04 |  |
| CU-11 | Invitar a colaboradores y externos con vencimiento | MAQUETA | h4-05, h4-06, h4-07, h4-08, h4-09, h5-16, h5-17 |  |
| CU-12 | El cliente solo ve lo suyo | MAQUETA | h3-06, h4-10, h4-11, h4-12, h4-13 |  |
| CU-13 | Autogestion: la empresa se gestiona a si misma | MAQUETA | s04-mi-empresa |  |
| CU-14 | La grilla de encargos con todo su poder | MAQUETA | s03-grilla, h11-16 |  |
| CU-15 | Diligenciar el F1 y enviarlo con declaracion de veracidad | MAQUETA | h3-02, h3-03, h3-04, h3-05 |  |
| CU-16 | Descargar el F2 como plantilla, diligenciarlo fuera de linea y recargarlo | AMPLIADA | h6-01, h6-02, h6-03, h6-04, h6-05, h6-06 | Se agregaron a la maqueta la plantilla del F2 y el resumen previo a confirmar (AMPLIADA). El Excel es simulado. |
| CU-17 | Cargar estados financieros grandes y un Excel con residuos | AMPLIADA | h6-07, h6-08, h6-11 | Se agrego a la maqueta el expediente con huella y version, y el detector de residuos en Excel (AMPLIADA). La carga, el antimalware y la huella son simulados. |
| CU-18 | Declarar una brecha (un anexo que no existe) | AMPLIADA | h6-09, h6-10 | Se agrego a la maqueta el estado Brecha declarada y su efecto en C-ARR (AMPLIADA). |
| CU-19 | Devolver un formulario con observacion por campo | MAQUETA | h5-01, h5-02, h5-03, h5-04, h5-05, h5-10 |  |
| CU-20 | Tasa con error de escala en el F2 (RN-PT-51) | MAQUETA | h5-06, h5-07, h5-08 |  |
| CU-21 | El tablero no deja avanzar sin insumos completos | MAQUETA | h5-09 |  |
| CU-22 | Aceptar los formularios y aprobar la compuerta C-ARR | MAQUETA | h5-11, h5-12, h5-13, h5-14, h5-15 | En la historia H5, el envio y la aceptacion del F1 y el F3 ocurren entre los pasos 10 y 11 y no se muestran. |
| CU-23 | Matriz de operaciones con validaciones | MAQUETA | h7-01, h7-02 |  |
| CU-24 | Detectar una tasa con error de escala en la matriz | MAQUETA | h7-03, h7-04 |  |
| CU-25 | Sujecion por tipo de operacion (prestamos por el principal) | MAQUETA | h7-05, h7-06 |  |
| CU-26 | Generar el paquete de soporte de la declaracion (formato 1125) | MAQUETA | h7-07, h7-08, h7-09 |  |
| CU-27 | Generar el XML del formato 1125 (ejemplo) | AMPLIADA | h7-10, h7-11 | Decision del usuario: XML ilustrativo, marcado &laquo;no se presenta&raquo; y con la estructura por verificar contra el Anexo T6.3 (AMPLIADA). |
| CU-28 | Justificar el metodo y descartar los demas (F-C3) | MAQUETA | h8-05, h8-06, h8-07 |  |
| CU-29 | Comparables con fuente y fecha; rechazar con motivo | MAQUETA | h8-01, h8-03, h8-08 |  |
| CU-30 | Calcular el rango intercuartil paso a paso | MAQUETA | h8-02 |  |
| CU-31 | Parte analizada fuera del rango: ajuste a la mediana | MAQUETA | h8-04 |  |
| CU-32 | Cambio en el rango: entregables desactualizados | AMPLIADA | h9-15, h9-16, h9-17 | Se agrego a la maqueta la desactualizacion en cascada (AMPLIADA). |
| CU-33 | Crear un subtitulo nuevo en la biblioteca metodologica | AMPLIADA | h2-01, h2-02, h2-03 | Se agrego a la maqueta la pestana Biblioteca (AMPLIADA). Solo metodologia edita. |
| CU-34 | Abrir una seccion del documento con su protocolo e insumos | AMPLIADA | h9-01, h9-02, h9-03 | Se agrego a la maqueta la pestana Documento (AMPLIADA). |
| CU-35 | Generar un borrador de la seccion con IA (simulado) | AMPLIADA | h9-04, h9-06, h9-08 | La IA es simulada: el texto sale de la plantilla de la biblioteca con los datos del encargo (AMPLIADA). |
| CU-36 | Aceptar el borrador y aprobar la seccion | AMPLIADA | h9-05, h9-07, h9-09 | En la historia H9 la revision de cada seccion del paso 9 no se muestra una a una. |
| CU-37 | Verificacion cruzada y cotejo informe local contra declaracion | AMPLIADA | h10-08, h10-09, h10-10 | Si el cotejo encuentra una diferencia y no hay un hallazgo AL-DI abierto, el sistema lo crea solo (caso automatico G06). |
| CU-38 | Detector de residuos en el texto | AMPLIADA | h9-10, h9-11, h9-12, h9-13 |  |
| CU-39 | Registrar un hallazgo: sin evidencia RI-nn no se guarda | MAQUETA | h10-01, h10-02, h10-03 |  |
| CU-40 | Hallazgos y semaforo; solo Calidad cierra, con evidencia | MAQUETA | h10-04, h10-07, h10-11, h10-12 | Decision del usuario: solo Calidad (T-QA) cierra un hallazgo, con evidencia de la correccion. |
| CU-41 | El documentador no puede aprobar la emision | MAQUETA | h10-05 |  |
| CU-42 | El socio aprueba la emision (C-EMI) | MAQUETA | h10-06, h10-13, h10-14, h10-15 |  |
| CU-43 | Publicar la version y que el cliente descargue | AMPLIADA | h11-02, h11-03, h11-04, h11-05, h11-06, h11-07 | Se agregaron a la maqueta la publicacion inmutable y los enlaces de 15 minutos (AMPLIADA). Los archivos son simulados. |
| CU-44 | Estado por obligacion y acuses | MAQUETA | h11-08, h11-09, h11-10 | ECOREX no presenta ante la DIAN: registra lo que el cliente presento (simulado). |
| CU-45 | Calcular la exposicion por presentar tarde | MAQUETA | h11-13 |  |
| CU-46 | Cartera: semaforos y vencimientos | MAQUETA | h11-14, h11-15, h11-16 |  |
| CU-47 | Bitacora de mejora continua | AMPLIADA | h12-01, h12-02, h12-03, h12-04, h12-05 | Se agrego a la maqueta la seccion Mejora continua de la Biblioteca (AMPLIADA). |
| CU-48 | Programar los flujos y dejarlos correr | AMPLIADA | s05-programacion, h11-11, h11-12 | Para este caso se agrego a la maqueta el boton Correr worker en el Programador (AMPLIADA). |

## Ampliaciones hechas a la maqueta

- CU-09: Se agregaron a la maqueta el estado Borrador del encargo y el boton Activar encargo con su aviso (AMPLIADA).
- CU-16: Se agregaron a la maqueta la plantilla del F2 y el resumen previo a confirmar (AMPLIADA). El Excel es simulado.
- CU-17: Se agrego a la maqueta el expediente con huella y version, y el detector de residuos en Excel (AMPLIADA). La carga, el antimalware y la huella son simulados.
- CU-18: Se agrego a la maqueta el estado Brecha declarada y su efecto en C-ARR (AMPLIADA).
- CU-27: Decision del usuario: XML ilustrativo, marcado &laquo;no se presenta&raquo; y con la estructura por verificar contra el Anexo T6.3 (AMPLIADA).
- CU-32: Se agrego a la maqueta la desactualizacion en cascada (AMPLIADA).
- CU-33: Se agrego a la maqueta la pestana Biblioteca (AMPLIADA). Solo metodologia edita.
- CU-34: Se agrego a la maqueta la pestana Documento (AMPLIADA).
- CU-35: La IA es simulada: el texto sale de la plantilla de la biblioteca con los datos del encargo (AMPLIADA).
- CU-36: En la historia H9 la revision de cada seccion del paso 9 no se muestra una a una.
- CU-37: Si el cotejo encuentra una diferencia y no hay un hallazgo AL-DI abierto, el sistema lo crea solo (caso automatico G06).
- CU-38: Detector de residuos en el texto
- CU-43: Se agregaron a la maqueta la publicacion inmutable y los enlaces de 15 minutos (AMPLIADA). Los archivos son simulados.
- CU-47: Se agrego a la maqueta la seccion Mejora continua de la Biblioteca (AMPLIADA).
- CU-48: Para este caso se agrego a la maqueta el boton Correr worker en el Programador (AMPLIADA).

## Decisiones y pendientes (E#)

| Codigo | Casos | Estado | Decision o pendiente |
|---|---|---|---|
| E1 | CU-01 | Abierto | Festivos, lista JNC y tarifas de sancion: se editan por ano en Parametros, con fuente y aprobacion del socio? En la maqueta siguen fijos. |
| E2 | CU-09 | Resuelto en la maqueta (ficha B04) | La activacion es un paso aparte del socio; el aviso al cliente no lleva cifras, vinculados ni adjuntos (RN-PT-96). |
| E3 | CU-10 | Resuelto en la maqueta (ficha B05) | Invitacion de 72 h, codigo de doble factor y autorizacion de datos (Ley 1581 de 2012) en el primer ingreso. |
| E4 | CU-11 | Resuelto en la maqueta (ficha B06) | El administrador del cliente invita a colaboradores y externos y les asigna secciones; un externo exige vencimiento (RN-PT-98). |
| E5 | CU-12 | Resuelto en la maqueta (ficha B07) | Una URL de archivo de otro cliente devuelve 403 y registra usuario, hora e IP. En desarrollo se repite como prueba de seguridad real. |
| E6 | CU-15 | Resuelto en la maqueta (ficha C01) | Autoguardado y declaracion de veracidad al enviar cada formulario. |
| E7 | CU-16 | Resuelto en la maqueta (ficha C02) | Plantilla Excel del F2 y resumen de lo leido antes de confirmar. |
| E8 | CU-18 | Resuelto en la maqueta (ficha C04) | Estado Brecha declarada con motivo; cuenta como respondido y la ve el socio al aprobar C-ARR. |
| E9 | CU-19 | Resuelto en la maqueta (ficha C05) | Observaciones por campo, con respuesta del cliente y cierre por la firma antes de aceptar. |
| E10 | CU-22 | Resuelto en la maqueta (ficha C07) | C-ARR la aprueba el socio con los cuatro formularios aceptados. |
| E11 | CU-43 | Resuelto en la maqueta (ficha G05) | Version publicada inmutable con SHA-256 y descarga con enlace de 15 minutos. |
| E12 | CU-44 | Resuelto en la maqueta (ficha H01) | Los acuses los carga el cliente. |
| E13 | CU-08, CU-33 a CU-38 | Resuelto en la maqueta (ficha F01 a F06) | Biblioteca metodologica, arbol de secciones, borradores con IA (simulada), cotejo y detector de residuos. |
| E14 | CU-27 | Decidido por el usuario | XML del formato 1125 ilustrativo, marcado &laquo;no se presenta&raquo; y con la estructura por verificar contra el Anexo T6.3. |
| E15 | CU-32 | Resuelto en la maqueta (ficha E05) | Desactualizacion en cascada de secciones y paquete al cambiar el rango. |
| E16 | CU-47 | Resuelto en la maqueta (ficha H04) | Mejora continua: alerta por el mismo tipo de hallazgo en tres encargos y propuesta a metodologia. |
| E17 | CU-17 | Resuelto en la maqueta (ficha C03) | Carga de archivos grandes con antimalware, huella SHA-256 y detector de residuos en Excel (simulados). |
| E18 | CU-40 | Decidido por el usuario | Solo Calidad (T-QA) cierra un hallazgo, y con evidencia de la correccion. |

Lo resuelto en la maqueta sigue la ficha 17 del vault; E14 y E18 los decidio el usuario; E1 sigue abierto.
