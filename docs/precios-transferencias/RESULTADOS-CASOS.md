# Resultados de los casos - Modulo Precios de Transferencia (Capa 12)

> Variante "sin aplicacion" del metodo de manuales simulados: no hay PASA / FALLA. **MAQUETA** = el caso se recorre
> completo en la maqueta; **AMPLIADA** = se agrego un control a la maqueta para cubrirlo; **SOLO TEXTO** = se describe
> pero no se simula. Corrida del 22 dic 2026 sobre `maqueta/` (datos ficticios).

**Totales: 33 MAQUETA / 47 AMPLIADA / 0 SOLO TEXTO** (de 80 casos). Simulador automatico de la maqueta: 245 de 245 cumplen. Ningun caso queda SOLO TEXTO.

| CU | Caso | Estado | Capturas | Nota |
|---|---|---|---|---|
| CU-01 | Cargar los parametros del ano con su fuente | MAQUETA | h1-01, h1-01b, h1-01c, h1-01d | Decision E1 del usuario: festivos, lista JNC y tarifas de sancion son parametros del ano con su fuente; los aprueba la socia. Un ano aprobado ya no se edita. |
| CU-02 | Aprobar los parametros del ano | MAQUETA | h1-02, h1-05, h1-06 |  |
| CU-03 | Bloqueo por ano sin parametros aprobados (RN-PT-01) | MAQUETA | h1-03, h1-04 |  |
| CU-04 | Calcular la sujecion de una entidad | MAQUETA | h2-09, h2-10, h2-11 |  |
| CU-05 | Calcular el vencimiento por ultimo digito del NIT | MAQUETA | h1-07 |  |
| CU-06 | Registrar el cliente con NIT y DV validado | MAQUETA | h2-05, h2-06, h2-07 | El grupo (matriz ultima y directa) lo diligencia el cliente en el F6 (grupo / maestro); el asistente no lo pide. |
| CU-07 | Registrar vinculados del exterior, uno en jurisdiccion no cooperante | MAQUETA | h2-08 |  |
| CU-08 | Crear el encargo | MAQUETA | h2-04, h2-12, h2-13, h2-14 |  |
| CU-09 | Activar el encargo y avisar al cliente | AMPLIADA | h2-15, h2-16, h2-17, h2-18, h2-18b, h2-18c | Se agregaron a la maqueta el estado Borrador del encargo y el boton Activar encargo con su aviso (AMPLIADA). |
| CU-10 | Primer ingreso del cliente: invitacion, contrasena, segundo factor y que le falta | MAQUETA | h4-01, h4-01b, h4-01c, h4-02, h4-03, h4-04 |  |
| CU-11 | Invitar a colaboradores y externos con vencimiento | MAQUETA | h4-05, h4-06, h4-07, h4-08, h4-09, h5-16 |  |
| CU-12 | El cliente solo ve lo suyo | MAQUETA | h3-06, h4-10, h4-11, h4-12, h4-13 |  |
| CU-13 | Autogestion: la empresa se gestiona a si misma | MAQUETA | s04-mi-empresa |  |
| CU-14 | La grilla de encargos con todo su poder | MAQUETA | s03-grilla, h11-16 |  |
| CU-15 | Diligenciar el F1 y enviarlo con declaracion de veracidad | MAQUETA | h3-02, h3-03, h3-04, h3-05 |  |
| CU-16 | Descargar la MAT como plantilla de 10 hojas, diligenciarla fuera de linea y recargarla | AMPLIADA | h6-01, h6-02, h6-03, h6-04, h6-05, h6-06 | Se agregaron a la maqueta la plantilla de la MAT (10 hojas) y el resumen previo a confirmar (AMPLIADA). El Excel es simulado. |
| CU-17 | Cargar estados financieros grandes y un Excel con residuos | AMPLIADA | h6-07, h6-08, h6-11 | Se agrego a la maqueta el expediente con huella y version, y el detector de residuos en Excel (AMPLIADA). La carga, el antimalware y la huella son simulados. |
| CU-18 | Proponer una brecha (un anexo que no existe) | AMPLIADA | h6-09, h6-10 | Se agregaron a la maqueta la brecha, la decision de la firma sobre ella y su efecto en C-ARR (AMPLIADA). |
| CU-19 | Devolver un formulario con observacion por campo | MAQUETA | h5-01, h5-02, h5-03, h5-04, h5-05, h5-06, h5-10 |  |
| CU-20 | Tasa con error de escala en el F4 (RN-PT-51) | MAQUETA | h5-07, h5-08, h5-08b |  |
| CU-21 | El tablero no deja avanzar sin insumos completos | MAQUETA | h5-09, h5-09b |  |
| CU-22 | Aceptar los formularios y aprobar la compuerta C-ARR | MAQUETA | h5-11, h5-12, h5-13, h5-14, h5-15 | En la historia H5, el envio y la aceptacion del F1, el F3, el F5 y el F6 (y la aceptacion del F4) ocurren entre los pasos 12 y 13 y no se muestran. |
| CU-23 | Matriz de operaciones con validaciones | MAQUETA | h7-01, h7-02 |  |
| CU-24 | Detectar una tasa con error de escala en la matriz | MAQUETA | h7-03, h7-04 |  |
| CU-25 | Sujecion por tipo de operacion (prestamos por el principal) | MAQUETA | h7-05, h7-06 |  |
| CU-26 | Generar el paquete de soporte de la declaracion (formato 1125) | MAQUETA | h7-07, h7-08, h7-11, h7-12, h7-13 | Antes de generar, el sistema exige ademas la deducibilidad de cada egreso (casilla 66), el saldo de cada prestamo (casilla 68) y las casillas 87 y 88 respondidas: la 87 la trae el F1 del cliente y la 88 la responde la firma. Casos D06, D07 y D08; el vinculado sin identificacion fiscal, caso D05. |
| CU-27 | Generar el XML del formato 1125 | AMPLIADA | h7-14, h7-15 | Decision del usuario (2026-12-22): el XML entra al sistema, armado con la estructura del Anexo T6.3. Para un archivo real faltan la tabla de paises de la DIAN y la validacion con el prevalidador [Verificar]. |
| CU-28 | Justificar el metodo y descartar los demas (F-C3) | MAQUETA | h8-07, h8-08, h8-09 |  |
| CU-29 | Comparables con fuente y fecha; rechazar con motivo | MAQUETA | h8-01, h8-03, h8-10 |  |
| CU-30 | Calcular el rango intercuartil paso a paso | MAQUETA | h8-02 | Si alguien escribe un indicador distinto del que resulta de las cifras, el sistema pide el origen de ese numero o deja usar el calculado (caso E09). |
| CU-31 | Parte analizada fuera del rango: propuesta de ajuste a la mediana y confirmacion | MAQUETA | h8-04, h8-05, h8-06 | La formula depende del indicador: sobre ventas (MB, MO), sobre costos y gastos (MCG, MB2) o sobre activos (ROA). Es una propuesta del sistema que debe validar el asesor de la firma [Verificar con asesor]. Si el resultado queda por encima del rango no hay propuesta: se exige una decision escrita. Sin ajuste confirmado el paquete de la declaracion no se genera (R1125-10). |
| CU-32 | Cambio en el rango: entregables desactualizados | AMPLIADA | h9-15, h9-16, h9-17 | Se agrego a la maqueta la desactualizacion en cascada (AMPLIADA). |
| CU-33 | Crear un subtitulo nuevo en la biblioteca metodologica | AMPLIADA | h2-01, h2-02, h2-03, h2-03b, h2-03c | Se agrego a la maqueta la pestana Biblioteca (AMPLIADA). Metodologia prepara la version y la socia la aprueba o la devuelve con su motivo (RF-MET-08); mientras una version esta en aprobacion no se puede preparar otra. |
| CU-34 | Abrir una seccion del documento con su protocolo e insumos | AMPLIADA | h9-01, h9-02, h9-03 | Se agrego a la maqueta la pestana Documento (AMPLIADA). |
| CU-35 | Generar un borrador de la seccion con IA (simulado) | AMPLIADA | h9-04, h9-06, h9-08 | La IA es simulada: el texto sale de la plantilla de la biblioteca con los datos del encargo (AMPLIADA). |
| CU-36 | Aceptar el borrador y aprobar la seccion | AMPLIADA | h9-05, h9-07, h9-09 | En la historia H9 la revision de cada seccion del paso 9 no se muestra una a una. |
| CU-37 | Verificacion cruzada y cotejo informe local contra declaracion | AMPLIADA | h10-08, h10-09, h10-10 | Si el cotejo encuentra una diferencia y no hay un hallazgo AL-DI abierto, el sistema lo crea solo (caso automatico G06). |
| CU-38 | Detector de residuos en el texto | AMPLIADA | h9-10, h9-11, h9-12, h9-13 |  |
| CU-39 | Registrar un hallazgo: sin evidencia RI-nn no se guarda | MAQUETA | h10-01, h10-02, h10-03 | Decision del usuario: las capas se manejan por su codigo (C1 a C6); el nombre de cada una se define con la firma. La capa C6 (consultas externas) solo cabe si el encargo tuvo una consulta autorizada (caso CA-01). El hallazgo que abre el sistema nace sin capa y Calidad se la asigna (caso CA-05). |
| CU-40 | Hallazgos y semaforo; solo Calidad cierra, con evidencia | MAQUETA | h10-04, h10-07, h10-11, h10-12 | Decision del usuario: solo Calidad (T-QA) cierra un hallazgo, con evidencia de la correccion. |
| CU-41 | El documentador no puede aprobar la emision | MAQUETA | h10-05 |  |
| CU-42 | El socio aprueba la emision (C-EMI) | MAQUETA | h10-06, h10-13, h10-13b, h10-12b, h10-14, h10-15 |  |
| CU-43 | Publicar la version y que el cliente descargue | AMPLIADA | h11-02, h11-03, h11-04, h11-05, h11-06, h11-07 | Se agregaron a la maqueta la publicacion inmutable y los enlaces de 15 minutos (AMPLIADA). Los archivos son simulados. |
| CU-44 | Estado por obligacion y acuses | MAQUETA | h11-08, h11-09, h11-10 | ECOREX no presenta ante la DIAN: registra lo que el cliente presento (simulado). |
| CU-45 | Calcular la exposicion por presentar tarde | MAQUETA | h11-13 |  |
| CU-46 | Cartera: semaforos y vencimientos | MAQUETA | h11-14, h11-15, h11-16 |  |
| CU-47 | Bitacora de mejora continua | AMPLIADA | h12-01, h12-02, h12-03, h12-04, h12-05, h12-06, h12-07 | Se agrego a la maqueta la seccion Mejora continua de la Biblioteca (AMPLIADA). El cambio que nace de un hallazgo pasa por las mismas dos manos que cualquier otro (RF-MET-08). |
| CU-48 | Programar los flujos y dejarlos correr | AMPLIADA | s05-programacion, h11-11, h11-12, s10-disenador, s11-constructor | Para este caso se agrego a la maqueta el boton Correr worker en Programar actividad (AMPLIADA). |
| CU-49 | Calificar la matriz de riesgos del F2 (40 riesgos en 7 familias) | AMPLIADA | h13-01, h13-02 | Catalogo oficial (nota 09, 2.13). Las familias y los 40 riesgos son los del requerimiento; los factores de control (1 / 0,6 / 0,3) son una propuesta de la maqueta. |
| CU-50 | F3: competencia, mercado y segmentos que suman 100 % (RN-PT-46) | AMPLIADA | h13-03 | Catalogo oficial (nota 09). El F3 alimenta el nodo 2.2 del informe local. |
| CU-51 | F4: financiamiento en 10 bloques y subcapitalizacion (art. 118-1) | AMPLIADA | h13-04, h13-05, h13-06 | Catalogo oficial (nota 09, 10 bloques) con las mejoras 6.3.2: tasas especiales e indice, garantias, tabla de terminos / forma de pago / registro contable. Sin prestamos (caso N02) solo se envia el bloque 1. |
| CU-52 | F5 (PROPUESTA) y F6: marcar y reactivar No aplica | AMPLIADA | h13-07, h13-08, h13-09, h13-10 | El contenido del F5 es una PROPUESTA de la maqueta: el requerimiento lo deja sin definir (decision D1). El marcado automatico sigue las reglas RN-PT-72 (servicios) y RN-PT-14 (grupo). |
| CU-53 | F6: grupo multinacional y umbral del informe pais por pais | AMPLIADA | h13-11 | Catalogo oficial (nota 09). El F6 alimenta el nodo 2.1 del informe local y el informe maestro. |
| CU-54 | MAT: plantilla de 10 hojas y cuadre con los estados financieros | AMPLIADA | h13-12, h13-13 | Catalogo oficial (nota 09, MAT de 10 hojas). El Excel es simulado. |
| CU-55 | Constructor: codigo estable y destino de cada campo del catalogo | AMPLIADA | h13-14, h13-15, h13-16 | Trazabilidad del requerimiento (nota 09, 6.3 y RF-FRM). |
| CU-56 | Fecha de consulta de cada parametro y recordatorios del ano | AMPLIADA | h14-01, h14-02 | Nota 13: RN-PT-02, RN-PT-03 (la UVT es la del ano gravable declarado) y RN-PT-24 (recordatorios). |
| CU-57 | Sujecion trazable y alcance contratado | AMPLIADA | h14-03, h14-04 | Nota 13: RN-PT-13 (tipos 61 a 63 se declaran y no se documentan), RN-PT-16, RN-PT-17 y RN-PT-18 (lista JNC del ano). |
| CU-58 | Calendario: dia habil, hito RUT/IFE y avisos | AMPLIADA | h14-05 | Nota 13: RN-PT-22, RN-PT-23 y RN-PT-24. |
| CU-59 | Vinculados: direcciones por fuente y grupo documentado | AMPLIADA | h14-06, h14-07, h14-08, h14-09 | Nota 13: RN-PT-32 y RN-PT-33. |
| CU-60 | Portal: marcas de borrador, antimalware y texto con forma de instruccion | AMPLIADA | h14-10, h14-11, h14-12, h14-13 | Nota 13: RN-PT-41, RN-PT-43 y RN-PT-83. |
| CU-61 | Hoja de datos consolidada, OCR validado y lista de chequeo R1125 | AMPLIADA | h14-14, h14-15 | Nota 13: RN-PT-45, RN-PT-50 y RN-PT-80. La R1125-15 (cotejo con el informe) se muestra como Revisar y no bloquea: la resuelve la verificacion cruzada (RN-PT-81). |
| CU-62 | Analisis: commodities, pagos a JNC y EEFF segmentados | AMPLIADA | h14-16, h14-17, h14-18 | Nota 13: RN-PT-52 (conducta frente a contrato), RN-PT-60 (la IA sugiere, la persona decide), RN-PT-62 a 64, RN-PT-66 (plurianuales con justificacion), RN-PT-69 a 71 y RN-PT-74. |
| CU-63 | Documento: marca de agua y cobertura legal de los 30 numerales | AMPLIADA | h14-19, h14-20 | Nota 13: RN-PT-89, RN-PT-90 y RN-PT-94 (mejora continua). |
| CU-64 | Copiar la configuracion de un encargo a otro ano | AMPLIADA | h14-21, h14-22 | Nota 13: RN-PT-99. |
| CU-65 | Informe maestro: cinco bloques, cada uno con su insumo | AMPLIADA | h15-01, h15-02, h15-03, h15-04, h15-05, h15-06, h15-07, h15-08, h15-09, h15-10 | Nota 04, seccion 3, y RN-PT-85: sin el arranque aprobado (C-ARR) el informe maestro no se redacta, porque sus datos salen de formularios que todavia no estan aceptados. IM-3 pide los intangibles con su propietario (o que no hay, con motivo); IM-4, el F4 aceptado y la entidad que financia; IM-5, los EEFF consolidados y la lista de APA. |
| CU-66 | Informe maestro en ingles o del grupo | AMPLIADA | h15-11, h15-12, h15-27, h15-28, h15-29 | DUR 1.2.2.2.2.1, paragrafo. Con Un solo informe maestro del grupo marcado, el documentador adjunta el informe de la matriz y los cinco bloques quedan cubiertos. |
| CU-67 | Pais por pais: rol de la entidad, umbral y tabla por jurisdiccion | AMPLIADA | h15-13, h15-14, h15-15, h15-16, h15-17, h15-18, h15-19, h15-20, h15-21, h15-22, h15-23, h15-24, h15-25 | 260-5 num. 2 y DUR 1.2.2.2.3.x; contenido de OCDE Accion 13. La alerta B avisa si los ingresos de la tabla no cuadran con los consolidados. Que la tabla exija el pais de la matriz y mas de un pais es una regla de la maqueta, por confirmar con la firma. |
| CU-68 | Notificacion del pais por pais | AMPLIADA | h15-26, h15-30 | Res. 227 art. 1.6.4.5 y 1.6.4.6; sin DI, Res. 5744/2024. Si el rol cambia y la notificacion nombra a una entidad que ya no es la que presenta, el sistema la marca "No coincide" hasta que se corrija. El contenido exacto de cada casilla esta por verificar contra el F120 vigente. El correo es simulado: la maqueta no envia correos. |
| CU-69 | Chequear el XML 1125 antes de presentarlo | AMPLIADA | h16-01, h16-02, h16-03, h16-04, h16-05, h16-06 | Si la matriz cambia despues de descargar el XML, el chequeo X15 lo detecta y aparece "Regenerar y descargar desde la matriz" (caso OP02). Los chequeos cubren estructura, reglas del formato y cuadre con la matriz; no reemplazan al prevalidador de la DIAN. |
| CU-70 | Hora Colombia y UTC en la bitacora y en la presentacion | AMPLIADA | h16-07, h16-08 | Presentar a las 23:40 del dia del vencimiento es en plazo aunque en UTC ya sea el dia siguiente (caso OP05). El reloj de la maqueta tiene tambien la hora del dia. |
| CU-71 | Suplencia de la socia para aprobar la emision | AMPLIADA | h16-09, h16-10 | Solo un socio delega y solo en otro socio [PROPUESTA]; maximo 60 dias; quien delego la revoca. La aprobacion queda reservada al socio del encargo o a su suplente vigente, y nunca al documentador (RN-PT-93). Vencida la suplencia, el otro socio queda bloqueado (caso OP08). |
| CU-72 | Aprobar la emision desde el celular | AMPLIADA | h16-11, h16-12, h16-13, h16-14, h16-15, h16-16, h16-17 | El enlace es personal: otro usuario recibe acceso denegado y el intento queda en la bitacora (caso OP10). "Devolver con comentario" anula el enlace. |
| CU-73 | Informe de revision y matriz de hallazgos | AMPLIADA | h10-12b, cCA-03-03, cCA-03-08, cCA-05-05 | Criterio de la maqueta, por confirmar con la firma: una revision vale mientras no cambien el documento ni el estado de un hallazgo, y la emision (C-EMI) exige una revision vigente. Los archivos del informe y de la matriz son simulados. |
| CU-74 | Hallazgo parcial o aceptado con motivacion | AMPLIADA | cCA-02-05, cCA-02-06, cCA-02-12, cCA-02-14 | Criterio de la maqueta, por confirmar con la firma: acepta solo la socia del encargo (o su suplente vigente) y la motivacion debe tener al menos 20 caracteres. La severidad D (observacion) y la C no mueven el semaforo. |
| CU-75 | Cerrar el encargo; el archivo llega solo | AMPLIADA | h11-17, h11-18, h11-19, cES-02-07 | Decision del usuario: cierra la socia del encargo, y el archivo llega solo con la retencion como parametro (10 anos por defecto, por confirmar con la firma). No se cierra sin todos los acuses, con un hallazgo sin resolver ni por otro rol (caso ES-03). Un encargo cerrado admite descargas, una correccion o un requerimiento de la DIAN, que se tramitan aparte. |
| CU-76 | Estado del encargo y de cada obligacion | AMPLIADA | cES-04-01, cES-04-02, cES-01-04 | Los once estados: Borrador, Activo, En recoleccion, En validacion, Arranque aprobado, En elaboracion, En revision de calidad, Emision aprobada, Entregado, Cerrado y Archivado; ademas Suspendido y Cancelado (novedades). El tablero de tareas conserva sus columnas, que son las etapas de cada flujo. |
| CU-77 | Lector del cliente: consulta y descarga | AMPLIADA | cRL-01-01, cRL-01-02, cRL-02-04 | Rol C-LEC del requerimiento. Las peticiones directas de enviar un formulario, invitar a un usuario, cargar un acuse o cargar un archivo se rechazan por rol aunque el boton no este (casos RL-01 y RL-03). |
| CU-78 | Invitado externo: una seccion, un encargo y fecha de vencimiento | AMPLIADA | cRL-04-01, cRL-05-04, cRL-06-03, cRL-06-08 | Rol C-INV del requerimiento y RN-PT-98 (vencimiento obligatorio). El invitado no descarga entregables, no carga acuses ni archivos sueltos y solo abre lo que el mismo adjunto en su seccion. |
| CU-79 | Usuarios y accesos: administrador de plataforma y soporte | AMPLIADA | cRL-07-01, cRL-07-03, cRL-08-04, cRL-10-05, cRL-07-06 | Roles T-ADM y T-SOP del requerimiento. Criterio de la maqueta, por confirmar con la firma: el bloqueo exige motivo y solo lo hace el administrador de plataforma; a quien se invita lo sigue decidiendo el administrador de cada empresa. |
| CU-80 | Analisis del prestamo: la tasa pactada frente a tasas comparables | AMPLIADA | cPR-01-02, cPR-01-06, cPR-01-07, cPR-02-02, cPR-02-06, cPR-03-04, cPR-06-01 | Base: Estatuto Tributario, art. 260-4, num. 1, lit. a (principal, plazo, calificacion de riesgo, garantia, solvencia del deudor y tasa); el rango se calcula como el de los margenes (DUR 1.2.2.2.4.5). Decision del usuario: con la tasa fuera del rango el sistema solo avisa y no calcula ajuste. Propuesta de la maqueta, por validar con la firma: la fuente de las tasas comparables y la forma del sustento. |

## Cobertura del simulador por caso de uso

Temporada completa: 175 pasos. Historias: 16 con 253 pasos. Casos automaticos: 245 de 245 cumplen (3778 pasos con veredicto).

| CU | Pasos del manual en el simulador | Temporada (pasos) | Historias | Casos automaticos |
|---|---|---|---|---|
| CU-01 | 4 de 4 | - | H1 | A03 CUMPLE, A09 CUMPLE |
| CU-02 | 3 de 3 | 1 | H1 | A03 CUMPLE |
| CU-03 | 2 de 2 | - | H1 | A02 CUMPLE |
| CU-04 | 3 de 3 | 2 | H2 | A01 CUMPLE, B01 CUMPLE, B04 CUMPLE |
| CU-05 | 1 de 1 | 1 | H1 | B03 CUMPLE |
| CU-06 | 3 de 3 | 3 | H2 | A01 CUMPLE |
| CU-07 | 2 de 2 | 2 | H2 | A01 CUMPLE, B01 CUMPLE |
| CU-08 | 4 de 4 | 3 | H2 | A01 CUMPLE, A06 CUMPLE |
| CU-09 | 6 de 6 | 7 | H2 | A07 CUMPLE, F04 CUMPLE |
| CU-10 | 6 de 6 | 10 | H3, H4 | H03 CUMPLE, H04 CUMPLE, C01 CUMPLE, H01 CUMPLE |
| CU-11 | 6 de 6 | 2 | H4, H5 | H05 CUMPLE, C05 CUMPLE |
| CU-12 | 5 de 5 | 2 | H3, H4 | H01 CUMPLE, H06 CUMPLE, PC06 CUMPLE |
| CU-13 | 1 de 1 | - | - | A04 CUMPLE |
| CU-14 | 2 de 2 | 1 | - | A05 CUMPLE, H02 CUMPLE |
| CU-15 | 4 de 4 | 4 | H3 | C01 CUMPLE, PC07 CUMPLE |
| CU-16 | 6 de 6 | 2 | H6 | C08 CUMPLE |
| CU-17 | 3 de 3 | 5 | H6 | C09 CUMPLE |
| CU-18 | 2 de 2 | 3 | H6 | C06 CUMPLE, PC03 CUMPLE, PC04 CUMPLE, PC05 CUMPLE |
| CU-19 | 7 de 7 | 5 | H5 | C02 CUMPLE, C07 CUMPLE |
| CU-20 | 3 de 3 | 2 | H5 | C03 CUMPLE |
| CU-21 | 2 de 2 | 2 | H5 | F03 CUMPLE, F05 CUMPLE |
| CU-22 | 5 de 5 | 5 | H5 | C04 CUMPLE, C10 CUMPLE, PC01 CUMPLE, PC02 CUMPLE |
| CU-23 | 2 de 2 | 4 | H7 | D03 CUMPLE, D02 CUMPLE |
| CU-24 | 2 de 2 | 1 | H7 | D01 CUMPLE |
| CU-25 | 2 de 2 | 1 | H7 | B02 CUMPLE |
| CU-26 | 5 de 5 | 6 | H7, H9, H10 | D02 CUMPLE, D04 CUMPLE, D05 CUMPLE, D06 CUMPLE, D07 CUMPLE, D08 CUMPLE |
| CU-27 | 2 de 2 | 1 | H7 | D04 CUMPLE |
| CU-28 | 3 de 3 | 3 | H8, H9, H10 | E03 CUMPLE, E04 CUMPLE |
| CU-29 | 3 de 3 | 5 | H8 | E02 CUMPLE, E03 CUMPLE |
| CU-30 | 1 de 1 | 1 | H8 | E01 CUMPLE, E05 CUMPLE, E09 CUMPLE |
| CU-31 | 3 de 3 | 6 | H7, H8 | E01 CUMPLE, E02 CUMPLE, E05 CUMPLE, E07 CUMPLE, E08 CUMPLE |
| CU-32 | 3 de 3 | 1 | H9 | E06 CUMPLE |
| CU-33 | 5 de 5 | 1 | H2 | A08 CUMPLE, BB01 CUMPLE, BB02 CUMPLE |
| CU-34 | 3 de 3 | 1 | H9 | G05 CUMPLE |
| CU-35 | 3 de 3 | 3 | H9 | G05 CUMPLE |
| CU-36 | 3 de 3 | 5 | H9 | G05 CUMPLE |
| CU-37 | 3 de 3 | 4 | H9, H10 | G06 CUMPLE, G02 CUMPLE, TP02 CUMPLE |
| CU-38 | 4 de 4 | 1 | H9 | G07 CUMPLE |
| CU-39 | 3 de 3 | 2 | H10, H12 | G01 CUMPLE |
| CU-40 | 4 de 4 | 4 | H10 | G01 CUMPLE, G08 CUMPLE, H02 CUMPLE |
| CU-41 | 1 de 1 | 1 | H10 | G02 CUMPLE |
| CU-42 | 6 de 6 | 3 | H10, H11 | G02 CUMPLE, G03 CUMPLE, TP03 CUMPLE |
| CU-43 | 6 de 6 | 6 | H11 | G09 CUMPLE, H07 CUMPLE |
| CU-44 | 3 de 3 | 5 | H11 | H08 CUMPLE |
| CU-45 | 1 de 1 | 1 | H11 | G04 CUMPLE, H10 CUMPLE |
| CU-46 | 3 de 3 | 1 | H11 | H02 CUMPLE, H09 CUMPLE, B03 CUMPLE |
| CU-47 | 7 de 7 | 1 | H12 | G10 CUMPLE |
| CU-48 | 5 de 5 | 20 | H2, H11 | F01 CUMPLE, F02 CUMPLE, F06 CUMPLE, F07 CUMPLE, TP01 CUMPLE |
| CU-49 | 2 de 2 | 2 | H13 | R01 CUMPLE, R02 CUMPLE, R03 CUMPLE |
| CU-50 | 1 de 1 | 2 | H13 | M01 CUMPLE, M02 CUMPLE |
| CU-51 | 3 de 3 | 1 | H13 | N01 CUMPLE, N02 CUMPLE, N03 CUMPLE |
| CU-52 | 4 de 4 | - | H13 | P01 CUMPLE, P02 CUMPLE, Q01 CUMPLE |
| CU-53 | 1 de 1 | 1 | H13 | Q02 CUMPLE |
| CU-54 | 2 de 2 | - | H13 | T01 CUMPLE, C08 CUMPLE |
| CU-55 | 3 de 3 | - | H13 | U01 CUMPLE, F07 CUMPLE |
| CU-56 | 2 de 2 | - | H14 | S01 CUMPLE, S02 CUMPLE, S08 CUMPLE |
| CU-57 | 2 de 2 | - | H14 | S03 CUMPLE, S04 CUMPLE, S05 CUMPLE, S06 CUMPLE |
| CU-58 | 1 de 1 | 1 | H14 | S07 CUMPLE |
| CU-59 | 4 de 4 | 2 | H14 | S09 CUMPLE, S10 CUMPLE, TP04 CUMPLE |
| CU-60 | 4 de 4 | - | H14 | S11 CUMPLE, S12 CUMPLE, S22 CUMPLE |
| CU-61 | 2 de 2 | - | H14 | S13 CUMPLE, S14 CUMPLE |
| CU-62 | 3 de 3 | 2 | H14 | S15 CUMPLE, S16 CUMPLE, S17 CUMPLE, S18 CUMPLE, S19 CUMPLE, S20 CUMPLE, S21 CUMPLE |
| CU-63 | 2 de 2 | - | H14 | S23 CUMPLE, S24 CUMPLE |
| CU-64 | 2 de 2 | - | H14 | S25 CUMPLE |
| CU-65 | 10 de 10 | 4 | H15 | IM01 CUMPLE, IM02 CUMPLE, IM04 CUMPLE, MC01 CUMPLE |
| CU-66 | 5 de 5 | - | H15 | IM03 CUMPLE, IM05 CUMPLE, IM06 CUMPLE, MC04 CUMPLE |
| CU-67 | 13 de 13 | - | H15 | CB01 CUMPLE, CB02 CUMPLE, CB03 CUMPLE |
| CU-68 | 2 de 2 | 1 | H15 | CB03 CUMPLE, CB04 CUMPLE, CB05 CUMPLE, MC02 CUMPLE, MC03 CUMPLE, MC05 CUMPLE |
| CU-69 | 6 de 6 | - | H16 | OP01 CUMPLE, OP02 CUMPLE, OP03 CUMPLE |
| CU-70 | 2 de 2 | - | H16 | OP04 CUMPLE, OP05 CUMPLE |
| CU-71 | 2 de 2 | - | H16 | OP06 CUMPLE, OP07 CUMPLE, OP08 CUMPLE |
| CU-72 | 7 de 7 | - | H16 | OP09 CUMPLE, OP10 CUMPLE |
| CU-73 | 4 de 4 | 2 | H10 | CA-03 CUMPLE, CA-04 CUMPLE, CA-05 CUMPLE |
| CU-74 | 4 de 4 | - | - | CA-01 CUMPLE, CA-02 CUMPLE |
| CU-75 | 4 de 4 | 3 | H11 | ES-02 CUMPLE, ES-03 CUMPLE |
| CU-76 | 3 de 3 | - | - | ES-01 CUMPLE, ES-04 CUMPLE |
| CU-77 | 3 de 3 | - | - | RL-01 CUMPLE, RL-02 CUMPLE, RL-03 CUMPLE |
| CU-78 | 4 de 4 | - | - | RL-04 CUMPLE, RL-05 CUMPLE, RL-06 CUMPLE |
| CU-79 | 5 de 5 | - | - | RL-07 CUMPLE, RL-08 CUMPLE, RL-09 CUMPLE, RL-10 CUMPLE, RL-11 CUMPLE, RL-12 CUMPLE |
| CU-80 | 7 de 7 | 4 | - | PR-01 CUMPLE, PR-02 CUMPLE, PR-03 CUMPLE, PR-04 CUMPLE, PR-05 CUMPLE, PR-06 CUMPLE |

## Casos automaticos: esperado contra obtenido

| Caso | Grupo | Esperado | Obtenido | Pasos | Veredicto |
|---|---|---|---|---|---|
| A01 | Alta y configuracion | Encargo creado con DI, IL, IM y CbC (notifica) y 4 programaciones; DV erroneo bloqueado. | ENC-25-014: DI,IL,IM,CBC - 4 programaciones - vence 09/09/2026 | 17 | CUMPLE |
| A02 | Alta y configuracion | El asistente se detiene en el paso 3 con el aviso RN-PT-01. | Paso actual: 3 - bloqueo visible: true | 8 | CUMPLE |
| A03 | Alta y configuracion | Metodologia no aprueba; la socia aprueba y el ano queda Aprobado. | AG 2026: Aprobado por Sofia Socia | 5 | CUMPLE |
| A04 | Alta y configuracion | En autogestion la grilla muestra 5 encargos (EMPRESA DEMO con su ano anterior y su correccion, y dos entidades del grupo). | Modo propia - 5 encargos visibles | 4 | CUMPLE |
| A05 | Grilla | Quedan solo los encargos en rojo o amarillo agrupados por etapa; la fila marcada conserva su color. | 2 encargos (ENC-25-003 amarillo, ENC-25-004 rojo) | 8 | CUMPLE |
| B01 | Sujecion y obligaciones | Pasa a estar obligada a DI por ET 260-7, aunque no supere 100.000 / 61.000 UVT. | DI: true - Operaciones con jurisdiccion no cooperante | 5 | CUMPLE |
| B02 | Sujecion y obligaciones | El tipo 42 pasa de "Solo se declara" a "Documenta en IL" (50.202 UVT > 45.000). | Tipo 42: 50.202 UVT - documenta | 4 | CUMPLE |
| B03 | Sujecion y obligaciones | NIT terminado en 4 vence el 14/09/2026; en 1 el 09/09/2026; en 0 el 22/09/2026; el informe pais por pais de quien lo presenta, el 15/12/2026 (quien solo notifica lo hace con su declaracion). | digito 4: 14/09/2026 - 1: 09/09/2026 - 0: 22/09/2026 - CbC: 15/12/2026 | 5 | CUMPLE |
| B04 | Sujecion y obligaciones | CbC en modo Presenta (no solo notifica) e IM obligatorio. | CbC: Presenta - IM: true | 2 | CUMPLE |
| C01 | Formularios del cliente | F1 queda Enviado con la declaracion de veracidad; el certificado recibe RI-nn y huella; el DV erroneo se senalo en vivo. | F1: Enviado | 8 | CUMPLE |
| C02 | Formularios del cliente | MAT Devuelta con la observacion visible para el cliente. | MAT: Devuelto - Falta el contrato del prestamo con Grupo Demo Holdings | 5 | CUMPLE |
| C03 | Formularios del cliente | El campo se marca en rojo y no deja enviar; con 6,8 se envia. | F4: Enviado - tasa 6,8 | 6 | CUMPLE |
| C04 | Formularios del cliente | Con todos los que aplican aceptados el encargo pasa a Validacion (C-ARR); la socia aprueba la compuerta y pasa a Analisis. | C-ARR OK - etapa Analisis | 8 | CUMPLE |
| C05 | Formularios del cliente | La firma ve la invitacion con su vencimiento y no tiene boton para invitar; pasada la fecha el acceso figura vencido. | Boton de invitar en la firma: no - acceso del externo: vencido el 2026-07-31 | 5 | CUMPLE |
| D01 | Matriz de operaciones | Aparece la alerta RN-PT-51 en la celda de tasa; corregida a 7,2 desaparece. | Sin alertas de escala | 4 | CUMPLE |
| D02 | Matriz de operaciones | El paquete 1125 no se genera; con el Tax ID se genera (simulado). | Paquete 1125 generado (simulado): 5 registros y totales 27-33 | 5 | CUMPLE |
| E01 | Analisis economico | Q1 4,30 - mediana 7,15 - Q3 9,45; fuera del rango: el sistema propone el ajuste a la mediana con su formula y lo deja por confirmar (casilla 86). | Q1 4,30 - Med 7,15 - Q3 9,45 - propuesta $ 176.625.758, por confirmar | 4 | CUMPLE |
| E02 | Analisis economico | Con 9 valores la mediana pasa a 6,80 y el motivo queda en la bitacora. | 9 comparables - mediana 6,80 | 3 | CUMPLE |
| E03 | Analisis economico | Con la justificacion el chequeo automatico del analisis pasa; un comparable sin fuente lo vuelve a dejar incompleto (RN-PT-65). | Analisis economico: Comparables sin fuente o fecha (RN-PT-65) | 5 | CUMPLE |
| F01 | Programador y tablero | Se crean tareas nuevas en el tablero y las programaciones pasan a Disparada. | 5 flujo(s) disparado(s): FLW-PT-DI ENC-25-004, FLW-PT-DI ENC-25-006, FLW-PT-DI ENC-25-007, FLW-PT-DI ENC-25-009, FLW-PT-DI ENC-25-010 | 5 | CUMPLE |
| F02 | Programador y tablero | Nueva fecha de disparo; al disparar se crea la tarea CbC. | Dias antes 50 - Disparada - tarea T-PT-0029 | 5 | CUMPLE |
| F03 | Programador y tablero | Movimiento rechazado con el motivo (RN-PT-40 / C-ARR) y registrado en la bitacora. | Columna Insumos del cliente - Intento bloqueado de mover T-PT-0002 a Analisis: El cliente no ha enviado F1, F2, F3, F4, F5, F6 | 2 | CUMPLE |
| F04 | Programador y tablero | Tarjeta nueva en el tablero PRY-0071; la tarea muestra el flujo FLW-PT-CBC con la etapa actual y el formulario F6 grupo / maestro (FORX-206) del constructor. | T-PT-0029 en PRY-0071 - formularios vinculados: FORX-206 - Pendiente | 6 | CUMPLE |
| F05 | Programador y tablero | El sistema rechaza el cambio con el motivo de la compuerta (RN-PT-40 / C-ARR), la tarjeta no se mueve y queda en la bitacora. | Columna Insumos del cliente - Intento bloqueado de mover T-PT-0002 a Analisis: El cliente no ha enviado F1, F2, F3, F4, F5, F6 | 3 | CUMPLE |
| F06 | Programador y tablero | El panel Detalle de actividad muestra tipo Aprobacion (gateway), cargo T-SOC y las dos reglas de salida: Aprobado hacia el analisis y Devuelto hacia Solicitar insumos. | Nodo: Validar insumos (compuerta C-ARR) - salidas Aprobado / Devuelto | 3 | CUMPLE |
| F07 | Programador y tablero | El campo es condicional (visible si hay prestamos) y valida el rango de la tasa (RN-PT-51). | Tasa pactada: visible si hay prestamos con vinculados - validacion RN-PT-51 (alerta si es mayor que 100 o menor que 0,001) | 4 | CUMPLE |
| G01 | Calidad y emision | Sin RI-nn se rechaza (RN-PT-91); con su capa y la RI-07 se guarda con el codigo C2-1 y el semaforo pasa a rojo (RN-PT-92). | Semaforo rojo - 2 hallazgos - codigo C2-1 | 6 | CUMPLE |
| G02 | Calidad y emision | Documentador rechazado; socia bloqueada por el hallazgo; Diego corrige la DI, guarda el F-C3 y verifica (Candidato); Calidad cierra con evidencia y emite el informe de revision; la socia aprueba. | Aprobado por: Sofia Socia - estado Emision aprobada - revisiones de calidad: 1 | 25 | CUMPLE |
| G03 | Calidad y emision | La firma no presenta: la DI queda Presentada solo cuando el cliente carga el acuse con su archivo, numero y fecha, ligado a la version 1 publicada. | DI Presentada - Formulario 120 n.o 1200000012345 - version 1 - soporte RI-08 - el encargo sigue abierto hasta tener todos los acuses | 12 | CUMPLE |
| G04 | Calidad y emision | La bitacora marca EXTEMPORANEA con la fecha del acuse y la calculadora B1 muestra la exposicion con su tope y fuente. | Exposicion $ 1.505.000 (sin tope) - DI Presentada extemporanea | 16 | CUMPLE |
| H01 | Roles y portal | Ve solo los encargos de su empresa y de su grupo (4), cada uno en 3 pasos; menu solo del cliente y sin compuertas; no puede crear encargos (RN-PT-95). | 4 encargos - 3 pasos - 0 compuertas visibles - menu del cliente: 3 opciones - menu de la firma visible: no | 4 | CUMPLE |
| H11 | Roles y portal | Entregables por encargo; el calendario muestra el vencimiento en mes, semana y dia, y la lista tiene una fila por obligacion; nada de otros clientes. | 4 encargo(s) - 13 vencimiento(s) - de otros clientes: no | 8 | CUMPLE |
| H12 | Roles y portal | La franja muestra las fechas en orden y cada una abre su encargo; En curso tiene 3 encargos y Anos anteriores el 2024 presentado con sus entregables. | Fechas en la franja: 3 - en curso: 3 - anos anteriores: 1 - abierto: enc-11 en entregables | 4 | CUMPLE |
| H02 | Roles y portal | Solo queda SERVICIOS PRUEBA (hallazgo A abierto). | ENC-25-004 SERVICIOS PRUEBA LTDA | 3 | CUMPLE |
| A06 | Alta y configuracion | Encargo en Borrador, sin flujos disparados, con el arbol de la biblioteca vigente (provisional) y la lista de insumos que pide. | ENC-25-014 en Borrador - 11 secciones Pendientes - 0 tareas | 3 | CUMPLE |
| A07 | Alta y configuracion | Biblioteca anclada (RN-PT-04), aviso al cliente sin cifras ni vinculados (RN-PT-96) y los flujos vencidos en el tablero. | Biblioteca v3 - 3 tarjeta(s) - aviso sin cifras: true | 4 | CUMPLE |
| A08 | Alta y configuracion | Los encargos activos siguen con la v3 (sin 2.9); el encargo nuevo trae el 2.9 (RN-PT-04). | Biblioteca v4 - activo con 2.9: false - nuevo con 2.9: true | 27 | CUMPLE |
| BB01 | Alta y configuracion | La v4 queda en aprobacion y sigue rigiendo la v3; Laura no puede aprobarla; cuando Sofia la aprueba, el historial dice quien la preparo y quien la aprobo. | Biblioteca v4 - preparo Laura Metodologia - aprobo Sofia Socia | 7 | CUMPLE |
| BB02 | Alta y configuracion | Para devolver hay que escribir el motivo. La v4 no se publica: sigue rigiendo la v3, el 2.9 sale del arbol y el historial guarda quien la devolvio y por que. | Biblioteca v3 - v4 devuelta por Sofia Socia - 2.9 en el arbol: false | 8 | CUMPLE |
| A09 | Alta y configuracion | Festivo de otro ano, festivo en fin de semana y JNC repetida se rechazan; metodologia no aprueba; la socia aprueba y el AG 2026 usa el festivo (el vencimiento se corre un dia habil), la JNC nueva y la tarifa nueva; el AG 2025 aprobado no cambia. | AG 2026 Aprobado por Sofia Socia - 4 cambios - vencimiento digito 1: 09/09/2027 -> 10/09/2027 - JNC nueva solo en 2026: true - tarifa B1/mes 0,12 % | 11 | CUMPLE |
| C06 | Formularios del cliente | El campo queda como brecha propuesta con su motivo y deja enviar; la firma decide despues si la admite. | MAT Enviado - brecha propuesta: La compania no tiene contratos escritos con este vinculado | 5 | CUMPLE |
| C07 | Formularios del cliente | La observacion pasa Abierta, Respondida y Cerrada; la MAT queda Aceptada solo despues de cerrarla. | Antes de cerrar: Enviado - ahora Aceptado - observacion Cerrada | 17 | CUMPLE |
| C08 | Formularios del cliente | Antes de guardar ve vinculados, operaciones, totales y alertas; al confirmar queda en el expediente con RI-nn y las 10 hojas quedan marcadas como leidas. | plantilla-MAT-ENC-25-001-diligenciada.xlsx - RI-01 - 10 hojas leidas | 4 | CUMPLE |
| C09 | Formularios del cliente | Cada archivo recibe RI-nn y huella. Al cliente se le avisa, sin nombres, que el libro trae contenido que no parece suyo; el detalle con el nombre solo lo ve la firma (reserva profesional). | RI-01 60 MB - RI-02 con 2 alertas - el cliente no ve el nombre de otro cliente | 6 | CUMPLE |
| C10 | Formularios del cliente | Bloqueada (RN-PT-40); el gerente no puede aceptar un F2 vacio; tras calificarlo, la socia aprueba y el encargo pasa a Analisis. | Primer intento: nadie - C-ARR por Sofia Socia - etapa Analisis | 20 | CUMPLE |
| R01 | Formularios del cliente | Inherente = 4  5 = 20; residual = 20  0,6 = 12; el resumen cuenta 1 riesgo que aplica. | Inherente 20 - residual 12,0 - riesgos que aplican: 1 | 5 | CUMPLE |
| R02 | Formularios del cliente | El envio se bloquea y la fila queda senalada; al completar probabilidad e impacto el F2 se envia. | Primer intento: En diligenciamiento - ahora Enviado - incompletos 0 | 6 | CUMPLE |
| R03 | Formularios del cliente | El resumen calculado muestra 27 riesgos que aplican y la familia con mayor residual. | 27 riesgo(s) aplican - inherente promedio 8,7 - residual promedio 5,9 - familia con mayor residual: Inventario y producto | 2 | CUMPLE |
| M01 | Formularios del cliente | El aviso aparece sin bloquear; con 70 + 30 la suma es 100 % y el F3 se envia. | Aviso con 90 %: si - suma final 100 % - F3 Enviado | 4 | CUMPLE |
| M02 | Formularios del cliente | Queda una sola fila con el competidor escrito. | 1 fila(s): Envases Andinos | 5 | CUMPLE |
| N01 | Formularios del cliente | El bloque 7 calcula 2,5 a 1 y alerta; sin la certificacion del revisor fiscal (bloque 10) no se envia; con ella si. | Primer intento: En diligenciamiento - ahora Enviado - certificacion: soporte.pdf | 5 | CUMPLE |
| N02 | Formularios del cliente | Los bloques 2 a 10 no se muestran y el F4 se envia solo con el bloque 1. | F4 Enviado - prestamos: No - bloques visibles: 1 | 4 | CUMPLE |
| N03 | Formularios del cliente | Con "Si" aparece el campo Indice; el envio se bloquea hasta elegir SOFR. | Primer intento: En diligenciamiento - ahora Enviado - indice SOFR | 6 | CUMPLE |
| P01 | Formularios del cliente | El F5 figura No aplica con su motivo; la compuerta C-ARR no lo exige. | F5: No aplica - C-ARR: Faltan aceptar: F1, MAT | 2 | CUMPLE |
| P02 | Formularios del cliente | El envio se bloquea en el campo Prueba de la prestacion; con el adjunto se envia. | Primer intento: En diligenciamiento - ahora Enviado - prueba: evidencia-servicios.zip | 5 | CUMPLE |
| Q01 | Formularios del cliente | Reactivar lo deja Pendiente; marcarlo otra vez pide el motivo y lo deja No aplica. | Tras reactivar: Pendiente - ahora No aplica - F6 marcado No aplica por Andres Gerente: La entidad no pertenece a un grupo multinacional | 4 | CUMPLE |
| Q02 | Formularios del cliente | El campo calculado dice que supera el umbral de 81.000.000 UVT; al enviar queda el aviso en la bitacora. | F6 Enviado - F6: ingresos consolidados sobre el umbral de 81.000.000 UVT; hay informe pais por pais (RN-PT-15) | 4 | CUMPLE |
| T01 | Formularios del cliente | Al enviar, el dato de la hoja 10 pasa al encargo y V2 senala la diferencia con la celda. | EEFF egresos $ 2.000.000.000 - Egresos con vinculados de la matriz ($ 3.195.000.000) difieren de los EEFF ($ 2.000.000.000). | 5 | CUMPLE |
| U01 | Programador y tablero | El catalogo trae F1 a F6, MAT y F-C3; el campo muestra la clave F1.2.4.funciones y el destino nodo 2.5 del informe local. | 8 formularios en el catalogo - destino nodo 2.5 | 5 | CUMPLE |
| D03 | Matriz de operaciones | V1 senala la Hoja Operaciones, celda D3, con boton Ir; V3 compara el F1 con la matriz (RN-PT-49). | V1 D3 - RN-PT-31 C4 - V2 Total egresos - V3 F1 2.12 numero de vinculados | 2 | CUMPLE |
| D04 | Matriz de operaciones | Totales 27 a 33 sumados de la matriz; tabla con un registro por operacion y sus casillas; XML con registros item, nombre Dmuisca y el aviso de lo que falta para un archivo real. | Dmuisca_010112513202600000001.xml - 3 registros item - casilla 27 = 3 - casilla 29 = $ 6.300.000.000 | 6 | CUMPLE |
| D05 | Matriz de operaciones | Sin motivo no deja; con motivo el vinculado sale en el 1125 con documento 43 y el numero 444444001, y el error de la matriz desaparece. | Demo Envases Mexico: documento 43 numero 444444001 - errores RN-PT-31: 0 | 8 | CUMPLE |
| D06 | Matriz de operaciones | El sistema no asume SI: marca la celda I, bloquea el paquete y lo deja generar cuando Diego responde. | Sin respuesta: bloqueado - con SI: R1125-03 Cumple (3 con SI y 0 con NO) - paquete Generado | 7 | CUMPLE |
| D07 | Matriz de operaciones | El sistema no repite el principal como saldo: pide el dato, lleva a la celda y lo declara en la casilla 68. | Principal $ 1.800.000.000 - saldo $ 1.650.000.000 - errores R1125-05: 0 | 4 | CUMPLE |
| D08 | Matriz de operaciones | El sistema no escribe NO por su cuenta: bloquea el paquete hasta que una persona responda. | Sin respuesta: bloqueado - casilla 88 = NO en los 3 registros - paquete Generado | 5 | CUMPLE |
| E04 | Analisis economico | Dos bloqueos (RN-PT-61); con los motivos tipo revisados se guarda y el analisis economico queda completo. | Bloqueos previos: true - descartes PC,PR,CA,PU - analisis completo | 5 | CUMPLE |
| E05 | Analisis economico | Mientras no se confirme, R1125-10 incumple; confirmado, el valor va a la casilla 86 del registro analizado. | Antes: casilla 86 sin confirmar - despues: R1125-10 Cumple - casilla 86 = $ 176.625.758 en el registro del tipo 30 | 5 | CUMPLE |
| E06 | Analisis economico | RN-PT-81: las secciones que usan el rango y el paquete DI pasan a Desactualizado. | RE, 3.10, 4: Desactualizado, Desactualizado, Desactualizado - paquete Desactualizado | 6 | CUMPLE |
| E07 | Analisis economico | Sin soporte no se confirma; con la memoria de calculo queda confirmado y la bitacora guarda la cifra, la propuesta y el soporte. | Confirmado $ 150.000.000 (propuesta $ 176.625.758) con soporte - intentos sin soporte: 1 | 6 | CUMPLE |
| E08 | Analisis economico | La confirmacion era para la mediana anterior: el ajuste vuelve a quedar por confirmar, R1125-10 incumple y el paquete no se genera. | Antes: $ 176.625.758 confirmado - ahora: propuesta $ 162.250.936 por confirmar - R1125-10 Incumple | 6 | CUMPLE |
| E09 | Analisis economico | El sistema muestra que no coincide, pide de donde sale el valor escrito y no da el analisis por completo; al usar el calculado vuelve a 3,00 % y a proponer el ajuste. | Con 5,00 % escrito: no coincide y el analisis queda incompleto - con el calculado: 3,00 % y propuesta $ 176.625.758 | 5 | CUMPLE |
| G05 | Documento | RN-PT-85 bloquea sin insumo; RN-PT-82 bloquea aprobar con marca; con la fuente se aprueba y el avance sube por peso. | RE sin F-C3: Pendiente - 2.2 Aprobado - avance 8 % | 17 | CUMPLE |
| G06 | Documento | RN-PT-87: reporte de cotejo en el expediente, hallazgo A automatico, semaforo rojo y el documento no pasa a Candidato. | Cotejo AL-DI automatico: fila 2 metodo: la DI dice CA y el informe TU (RI-08) - Listo para verificar | 5 | CUMPLE |
| G07 | Documento | Aprobar el 2.5 sube el avance a 100 %; la verificacion y C-EMI se bloquean por el residuo (RN-PT-88); quitado, el documento pasa a Candidato. | C-EMI decia: 1 residuo(s) en el documento (RN-PT-88) - ahora Candidato | 14 | CUMPLE |
| G08 | Calidad y emision | Gerente rechazado; sin evidencia no cierra; con evidencia queda Cerrado y el semaforo pasa a verde; un hallazgo C no lo cambia. | Antes amarillo - cerrado por Carla Calidad - ahora verde | 14 | CUMPLE |
| G09 | Calidad y emision | Version 1 publicada con SHA-256 por archivo; un segundo intento no la sobrescribe. | v1 - 6 archivos - SHA-256 735d5162b044 | 7 | CUMPLE |
| G10 | Calidad y emision | La Biblioteca alerta 3 encargos y propone el cambio; metodologia lo acepta, la socia lo aprueba y sube la version. | Biblioteca v4 - 3 encargos | 13 | CUMPLE |
| G11 | Calidad y emision | Aprobar la emision es de la socia y publicar es del gerente: los dos intentos de Carla se bloquean y el encargo no cambia. | Emision: pendiente - publicado: no | 4 | CUMPLE |
| G12 | Calidad y emision | Sin evidencia no se cierra; con la evidencia y su RI-nn queda Cerrado a nombre de Carla y deja de bloquear la emision. | Sin evidencia: Abierto - despues: Cerrado por Carla Calidad | 5 | CUMPLE |
| G13 | Documento | RN-PT-87: el cotejo compara tambien el monto, la vinculacion, la deducibilidad y el rango; hallazgo A automatico y el documento no pasa a Candidato. | Cotejo AL-DI automatico: fila 2 monto del tipo analizado: la DI dice $ 5.900.000.000 y el informe $ 5.400.000.000 (RI-08) - Listo para verificar | 5 | CUMPLE |
| H03 | Roles y portal | Crea su contrasena (minimo 12 caracteres), registra su aplicacion de autenticacion con el codigo que ella genera y autoriza el tratamiento de datos (Ley 1581 de 2012); entonces ve "Que me falta". | Antes: Invitado - ahora Activo - segundo factor: aplicacion de autenticacion | 9 | CUMPLE |
| H04 | Roles y portal | El portal muestra Invitacion vencida; la firma ve el estado y puede reenviarla. | Invitacion del 2026-07-20 | 4 | CUMPLE |
| H05 | Roles y portal | Sin fecha de vencimiento se rechaza (RN-PT-98); con fecha queda invitado a ese encargo, con la seccion F2. | Elena Externa - Invitado externo - F2 - encargo enc-1 - hasta 2026-09-30 | 5 | CUMPLE |
| H06 | Roles y portal | F1, F2, F3, F5 y F6 aparecen como asignados a otro usuario; la URL ajena da 403 y queda en la bitacora de ese encargo. | Acceso denegado (403) a RI-02 para Paula Colaboradora (el archivo pertenece a otro cliente) desde IP 192.0.2.15 (simulada) | 4 | CUMPLE |
| H13 | Roles y portal | El F4 queda Enviado con la declaracion de veracidad a nombre de Paula; la relacion deuda / patrimonio se calcula sola; F1, F2, F3, F5 y F6 siguen siendo de Mario. | F4: Enviado - firmado por Paula Colaboradora | 6 | CUMPLE |
| H14 | Roles y portal | La observacion pasa a Respondida con la respuesta de Paula y la MAT vuelve a Enviada; Mario no tuvo que intervenir. | MAT: Enviado - observacion Respondida - respondio Paula Colaboradora | 5 | CUMPLE |
| H15 | Roles y portal | La peticion se rechaza y queda en la bitacora; el F1 no cambia; Paula no ve Mi equipo (solo el administrador invita). | F1: En diligenciamiento - Intento bloqueado: Paula Colaboradora quiso enviar el F1, asignado a otro usuario de su empresa | 3 | CUMPLE |
| H07 | Roles y portal | Cada descarga queda en la bitacora; a los 16 minutos el enlace vencio y hay que generar otro (RN-PT-97). | 2 descargas y 1 intento con enlace vencido en la bitacora | 7 | CUMPLE |
| H08 | Roles y portal | Sin el archivo el acuse no se registra; el pais por pais queda notificado con el acuse de la DI; con los acuses de DI, IL e IM el encargo pasa a Presentado. | Primer intento: Pendiente - etapa Presentado - DI Formulario 120 n.o 1200000012345 - CbC Notificada con el acuse de la DI | 18 | CUMPLE |
| H09 | Roles y portal | Barras por etapa, vencimientos de 6 semanas por semana y encargos en rojo por holgura negativa. | Rojos antes: 1 - con holgura negativa: ENC-25-001, ENC-25-007, ENC-25-010, ENC-24-012, ENC-25-013 | 4 | CUMPLE |
| H10 | Roles y portal | La fecha de presentacion se cuenta en dias habiles y la exposicion sale con su fuente. | Se presenta el 28/09/2026 - $ 3.010.000 | 3 | CUMPLE |
| NV-A01 | Novedades | Sin motivo no se suspende; con motivo el encargo queda Suspendido, las programaciones pausadas, el worker no dispara nada, el tablero no deja avanzar y el cliente ve "Encargo suspendido". Nada se borra. | Estado: Suspendido - sin motivo bloqueado: 1 - mover tarea: false - disparos del worker: 0 - programaciones activas: 0 - tareas 3 de 3 - cliente ve: "Encargo suspendido: comuniquese con la firma" | 11 | CUMPLE |
| NV-A02 | Novedades | Antes de reanudar, la socia ve las obligaciones que vencieron con el encargo suspendido, con los dias de retraso y la exposicion, y deja su decision escrita; vuelve a la misma etapa; lo vencido durante la suspension no se dispara solo: se decide una por una y no se duplican tareas. | Etapa: Insumos del cliente - tareas: 4 (antes de decidir 3, duplicadas 0) - omitidas: 0 - vencidas en la suspension: 1 - pendientes por decidir: 0 - ya vencidas al reanudar: DI (94 dias, $ 29.400.000), IL (94 dias, $ 40.400.000), IM (94 dias, $ 40.400.000), CbC (94 dias) - sin decision bloqueado: 1 | 6 | CUMPLE |
| NV-A03 | Novedades | Antes de confirmar se ve el impacto y el avance para facturar; despues el encargo queda Cancelado, las tareas se cierran como Cancelada sin borrarse, las programaciones se detienen y se revocan solo las invitaciones que daban acceso a este encargo: la del otro encargo del cliente se conserva. | Estado: Cancelado - tareas 3 de 3 (abiertas sin cancelar: 0) - programaciones vivas: 0 - invitacion de este encargo: Revocada, la del otro encargo: Invitado - impacto mostrado: si | 7 | CUMPLE |
| NV-A04 | Novedades | Vuelve a la etapa previa, las tareas se reabren y las programaciones quedan pausadas para revisar; pasados 30 dias ya no se puede deshacer. | Deshecha: si - tareas aun canceladas: 0 - programaciones pausadas para revisar: 1 - a los 31 dias sigue Cancelado (bloqueos: 1) | 7 | CUMPLE |
| NV-A05 | Novedades | El soporte es un archivo del expediente que carga el cliente; sin soporte no se pide; con soporte y aprobacion de la socia el IM queda No aplica y su programacion y tareas se cancelan; DI e IL no cambian; revertir exige motivo y deja la programacion pausada para revisar. | Sin soporte y sin motivo bloqueados: 2 - soporte: RI-01 (certificado-composicion-accionaria-2025.pdf) - aprobado: IM No aplica, programacion Cancelada, tareas IM abiertas 0 - DI Pendiente e IL Pendiente sin cambio - tras revertir: IM Pendiente, programacion pausada para revisar | 14 | CUMPLE |
| NV-A06 | Novedades | El paquete lleva entregables, acuses y bitacora de descargas, no los papeles internos; el encargo queda Cerrado sin botones de reapertura y el acceso del cliente vence en la fecha fijada. | Estado: Cerrado - paquete con acuses y sin papeles internos: si - botones de reapertura: no - acceso del cliente: true hoy, false a los 31 dias | 5 | CUMPLE |
| NV-B02 | Novedades | Sin motivo no revierte; con motivo C-ARR vuelve a Pendiente, la aprobacion original queda en el historial, las tareas salen por Devuelto a "Validacion (C-ARR)" y quedan marcadas. | Sin motivo bloqueado: 1 - C-ARR: pendiente - historial: aprobo Sofia Socia, revirtio Sofia Socia - etapa: Validacion (C-ARR) - tareas devueltas: 3 de 3 | 5 | CUMPLE |
| NV-B08 | Novedades | Al retroceder se pide motivo; sin motivo no se mueve; con motivo la tarea vuelve, el flujo sale por Devuelto y se avisa al responsable. El cliente no puede retroceder tarjetas. | T-PT-0007: pidio motivo si - sin motivo quedo en Analisis - con motivo paso de Analisis a Validacion (C-ARR) - cliente pudo retroceder: false | 6 | CUMPLE |
| NV-B07 | Novedades | Restaurar pide motivo; el rango vuelve al valor original; el comparable guarda los dos movimientos en su historial. | Mediana: 7,15 > 6,80 al rechazar > 7,15 al restaurar - sin motivo sigue: Rechazado - historial: Rechazado > Restaurado | 8 | CUMPLE |
| NV-B04 | Novedades | La version 1 no se edita ni se sobrescribe; se abre la 2 con motivo; no se puede aprobar igual a la 1: el documentador corrige, calidad revisa la correccion y la socia aprueba de nuevo; el cliente ve la 2 vigente y la 1 Reemplazada y descargable. | Vigente: v2 - v1 Reemplazada con su huella intacta: si - aprobar la v2 sin cambios bloqueado: true - sin motivo bloqueado: 1 - calidad reviso la correccion: Carla Calidad - entregables muestran la v1 Reemplazada: si | 26 | CUMPLE |
| NV-B01 | Novedades | Sin motivo no se reabre; con motivo el F2 vuelve a Devuelto, la version aceptada queda en el historial, lo que depende de el queda Desactualizado y C-ARR requiere re-aprobacion. El resto de la novedad (el cliente corrige y reenvia, la firma acepta) sigue el camino de los casos C07 y PC05. | Sin motivo bloqueado: 1 - F2: Devuelto - versiones guardadas: 1 - C-ARR: requiere re-aprobacion | 4 | CUMPLE |
| NV-B03 | Novedades | Al registrar el hallazgo A, C-EMI vuelve sola a Pendiente con su motivo y queda en el historial; publicar queda bloqueado. | Antes: C-EMI aprobada - despues del hallazgo: pendiente - historial: 1 - publicado: no | 10 | CUMPLE |
| NV-B05 | Novedades | Se crea un encargo de correccion enlazado; lo presentado queda intacto; el documentador agrega la operacion y el sistema calcula la sancion sobre lo omitido, reducida al 50 %; el XML sale con concepto 2; la socia aprueba, el gerente publica y la DI original queda Corregida solo cuando el cliente carga el acuse. | Correccion ENC-25-008-C1 enlazada - original al crear: Presentada - operaciones del original 2 de 2, de la correccion 3 - Sancion por lo omitido ($ 480.000.000): $ 3.120.000, ya con la reduccion del 50 % (260-11 B6) [Verificar con asesor] - XML concepto 2 - aprobo Sofia Socia - acuse cargado por Rosa Farma - DI original: Corregida | 22 | CUMPLE |
| NV-B06 | Novedades | Voluntaria: 1 % con tope 5.000 UVT; tras requerimiento: 4 % con tope 20.000 UVT; tras liquidacion oficial: bloqueado. | Voluntaria: - - tras requerimiento: - - tras liquidacion oficial: bloqueado (1) - correcciones creadas: 0 | 4 | CUMPLE |
| NV-C01 | Novedades | Se propone el mapeo por encabezado; por faltar una columna obligatoria se rechaza el archivo completo; ninguna fila queda a medio cargar. | Mapeo propuesto y falta Tax ID: si - filas 5 de 5 - resultado: Rechazado completo | 3 | CUMPLE |
| NV-C02 | Novedades | Se muestra como se leyo cada valor y nada se carga hasta confirmar; al confirmar, 1,234,567.89 entra como 1.234.567,89. | Vista previa correcta: si - sin confirmar: 0 filas - 1,234,567.89 entro como 1.234.567,89 | 7 | CUMPLE |
| NV-C03 | Novedades | Los tres quedan rechazados o en cuarentena con su motivo a la vista de quien los cargo; ninguno entra al expediente; el gerente recibe el mismo aviso. | Rechazado: protegido con clave: no se puede leer - En cuarentena: fallo el analisis de seguridad (firma EICAR) - Rechazado: archivo vacio (0 bytes) - en el expediente: 0 - el gerente ve el aviso con quien cargo: si | 12 | CUMPLE |
| NV-C04 | Novedades | El duplicado se detecta por la huella y no se agrega; la version nueva deja la anterior en Reemplazado y lo que depende de los EEFF queda Desactualizado. | Duplicado detectado: si - versiones: 2 (vigente 1, reemplazadas 1) - dependientes desactualizados: si | 10 | CUMPLE |
| NV-C05 | Novedades | Alerta de periodo a la vista del cliente; la firma no los acepta sin observacion firmada; con ella quedan aceptados y trazados. | Periodo detectado: 2024 - sin observacion bloqueado: 1 - estado: Aceptado con observacion - decidio: Andres Gerente | 9 | CUMPLE |
| NV-C06 | Novedades | Alerta por orden de magnitud frente a los EEFF; el sistema no trae una tasa propia: quien importa escribe la tasa, su fuente y su fecha, y la conversion queda trazada en cada fila. El criterio de conversion esta por definir con la firma. | Alerta de moneda: si - sin tasa bloqueado: 1 - filas convertidas: 2 - USD 650.000 x tasa 4.000 del 31/12/2025 (TRM certificada, Superintendencia Financiera; la escribio Diego Documentador) = $ 2.600.000.000 | 7 | CUMPLE |
| NV-C07 | Novedades | La carga se permite con una observacion; la matriz queda sin validar hasta cerrarla con explicacion. | Matriz con la observacion abierta: "Observacion de cuadre abierta: Las operaciones con vinculados superan en 12 % los ingresos de los EEFF (tolerancia 1 %)" - sin explicacion bloqueado: 1 - despues: 1 error(es) A en la matriz (V1/R1125) | 5 | CUMPLE |
| NV-C08 | Novedades | Se propone unir por Tax ID, no por nombre; al unir, las operaciones pasan al que queda y el registro original se conserva; el DV errado no se acepta. | Propuesta por Tax ID y DV rechazado: si - duplicado activo: false - operaciones sin reasignar: 0 - registro conservado: 1 | 4 | CUMPLE |
| NV-C09 | Novedades | Ambas aparecen como error A en la celda exacta. | A F7: Operacion fechada 2026-02-15, fuera del AG 2025. - A D8: Monto negativo ($ -8.000.000). | 5 | CUMPLE |
| NV-C10 | Novedades | Se detecta la version, se rechaza con el enlace a la plantilla vigente a la vista de Mario y no se lee ninguna fila. | Rechazo con enlace a la vigente: si - filas leidas: 0 | 3 | CUMPLE |
| NV-C11 | Novedades | Se mueve con su RI-nn y su huella; en el origen queda como Movido, no borrado; no se puede mover a otro cliente. | A otro cliente: bloqueado (1) - origen: Movido - destino con la misma huella: si | 5 | CUMPLE |
| NV-D01 | Novedades | Una sola accion, una sola entrada en la bitacora; el segundo envio se ignora sin error. | F3: Enviado (segundo envio ignorado: 1) - entradas "C-ARR aprobada": 1 | 9 | CUMPLE |
| NV-D02 | Novedades | Al guardar, Diego ve el conflicto con las dos versiones para comparar; lo de Andres no se pisa. | Conflicto mostrado: true - guardado: "Texto de Andres" - lo de Diego para comparar: "Texto de Diego" | 6 | CUMPLE |
| NV-D03 | Novedades | No se desactiva sin reasignar ni se reasigna a quien revisa la calidad del mismo encargo; al reasignar al gerente, tareas y encargos pasan completos y Diego pierde el acceso. | Bloqueos (sin reasignar y a calidad): 2 - tareas de Diego: 15 > 0 - encargos a su nombre: 0 - puede entrar: false | 7 | CUMPLE |
| NV-D04 | Novedades | No se revoca a Mario sin transferir antes; al transferir, Paula es C-ADM, Mario pierde el acceso, sus invitaciones siguen vigentes y nunca falta administrador. | Revocar primero: bloqueado (1) - Paula: C-ADM - Mario activo: false - invitacion de Mario: Invitado - administradores activos: 1 - entradas de Mario en la bitacora intactas: 0 | 3 | CUMPLE |
| NV-D05 | Novedades | Las tres acciones se bloquean con un mensaje que dice que falta y quien lo tiene. | Portal sin opcion de acuse: true - peticion forzada: bloqueada ("Aun no hay emision aprobada (C-EMI): la tiene Sofia Socia (socia). El acuse se carga despues de publicar y presentar") - DI: Pendiente - publicar sin C-EMI: bloqueado - arrastrar a Presentado: rechazado | 9 | CUMPLE |
| NV-D06 | Novedades | Se bloquea por segregacion; el hallazgo sigue Abierto y el intento queda registrado. | Hallazgo: Abierto - intento registrado: si | 2 | CUMPLE |
| NV-D07 | Novedades | El autoguardado conserva lo escrito y se recupera al volver; el formulario no se envia incompleto. | Recuperado: si - dato guardado: si - F3: En diligenciamiento | 6 | CUMPLE |
| NV-D08 | Novedades | La observacion queda Respondida (no Cerrada), el sistema marca que el dato no cambio y el gerente la reabre. | Marca "el dato no cambio": si - estado tras reabrir: Abierta | 13 | CUMPLE |
| NV-E01 | Novedades | La lista de impacto aparece antes de aprobar; se marcan los encargos que ganan o pierden una obligacion; los presentados no se tocan y solo reciben una alerta; todo queda trazado. | Sin ver impacto: bloqueado (1) - 11 encargo(s) del AG; 3 cambian. - DEMO LOGISTICA pierde: DI - presentado con alerta y sin cambios: true | 16 | CUMPLE |
| NV-E02 | Novedades | Los vencimientos se mueven; programaciones y tareas cambian de fecha sin duplicarse; se avisa a los gerentes. | EMPRESA DEMO: 2026-09-09 > 2026-09-16 - tareas 28 > 28 (sin duplicar) - programacion DI: 2026-09-16 - avisos a gerentes: 10 - presentado sin mover: 2026-09-18 | 15 | CUMPLE |
| NV-E03 | Novedades | Las cifras entran con su archivo (RI) y las acepta el gerente; las obligaciones afectadas pasan a No aplica con ese soporte; el trabajo hecho se conserva; la socia decide; la operacion con jurisdiccion no cooperante sigue obligando a la DI. | COMERCIAL EJEMPLO a No aplica: DI, IL, IM (con soporte RI-04 del expediente: true) - cargo el cliente y acepto el gerente: true - formularios intactos: true - EMPRESA DEMO sale de: nada (la DI sigue por la jurisdiccion no cooperante) | 22 | CUMPLE |
| NV-E04 | Novedades | Matriz, rango, nodos y paquete DI quedan Desactualizado y C-ARR requiere re-aprobacion; si nace una obligacion nueva, aparece con su programacion. | INDUSTRIAS MUESTRA: matriz Desactualizado, rango Desactualizado, C-ARR requiere re-aprobacion - DEMO LOGISTICA gana: IL, IM con programacion Programada | 10 | CUMPLE |
| NV-E05 | Novedades | Lo publicado conserva el nombre de su fecha; la version 2 sale con el nombre nuevo despues de que calidad revise el cambio y la socia apruebe; el historial muestra el cambio. | Version 1 a nombre de: TECNOLOGIA SIMULADA S.A.S. - version 2 a nombre de: TECNOLOGIA SIMULADA HOLDING S.A.S. - nombres anteriores: 1 | 16 | CUMPLE |
| NV-E06 | Novedades | Los vencimientos que contaban ese dia se corren un dia habil y la holgura se recalcula; los anteriores no cambian. | EMPRESA DEMO (9 sep): 2026-09-09 > 2026-09-09 - TECNOLOGIA SIMULADA: 2026-09-16 > 2026-09-17 - holgura 8 > 9 | 15 | CUMPLE |
| NV-F01 | Novedades | La respuesta la carga quien envia, el cliente; la DI no cambia de estado y el semaforo pasa a rojo; los errores salen por casilla y marcan la celda; el paquete no se genera hasta corregir el dato; el XML corregido sale en una version nueva, revisada por calidad y aprobada por la socia; cada intento queda con su respuesta. | Errores por casilla: si - semaforo tras el rechazo: rojo - paquete sin corregir bloqueado: si - celdas por corregir al final: 0 - intentos: RECHAZADO (v1, cargo Tatiana Cliente), EXITOSO (v2, cargo Tatiana Cliente) - calidad reviso: si - DI: Pendiente (falta el acuse del Formulario 120) | 30 | CUMPLE |
| NV-F02 | Novedades | La tarea "Verificar RUT e IFE" se crea 3 dias habiles antes; si no se marca, escala a la socia y la exposicion se ve en la cartera. | Tarea creada el 2026-09-04 (3 dias habiles antes del 2026-09-09) - escalada a: Sofia Socia - exposicion en la cartera: si | 5 | CUMPLE |
| NV-F03 | Novedades | El sistema lee del archivo NIT, ano y formulario, los compara con la obligacion y lo rechaza con el motivo; la DI no cambia de estado. | Motivo: NIT 999000077 (la obligacion es del 999000006); ano 2024 (la obligacion es del 2025); formulario 110 (se espera el 120) - DI: Pendiente | 6 | CUMPLE |
| NV-F04 | Novedades | Nace un encargo de atencion con plazo y tarea; el expediente original queda congelado; la correccion usa la tarifa posterior al requerimiento. | Encargo de atencion: ENC-25-008-R1 con plazo 2026-10-15 y 1 tarea - expediente congelado (cambio bloqueado: 1) - correccion con tarifa: req (voluntaria deshabilitada: true) | 7 | CUMPLE |
| NV-G01 | Novedades | Cada disparo vencido sale una sola vez, marcado tardio con su fecha; lo que ya no tiene sentido (la etapa paso) se ofrece para omitir; correrlo otra vez no duplica. | Disparos tardios: 3 de 3 (T-PT-0029 le tocaba 2026-07-19, T-PT-0030 le tocaba 2026-07-23, T-PT-0031 le tocaba 2026-07-24) - omitido: Omitida - ofrecido: Por revisar - segunda corrida: 0 tareas nuevas | 6 | CUMPLE |
| NV-G02 | Novedades | Sale una sola tarea; la llave es encargo + obligacion + programacion. | Tareas de la DI: 1 - reintentos absorbidos: 1 - llave: enc-9|DI|pg-enc-9-DI | 7 | CUMPLE |
| NV-G03 | Novedades | El encargo muestra la alerta de tarea archivada; restaurar la devuelve con su historial; nunca se borra. | En el tablero tras archivar: false - la tarea sigue existiendo: true - restaurada con historial: true - de vuelta en el tablero: true | 7 | CUMPLE |
| NV-G04 | Novedades | El error no deja el nodo a medias; la cifra queda marcada y bloquea aprobar; cada intento queda en AiUsageLog. | Tras el error el nodo quedo igual: true - AiUsageLog: Tiempo agotado, Borrador con cifra sin fuente - 2.2 En revision (aprobar bloqueado por la marca) | 12 | CUMPLE |
| NV-G05 | Novedades | No queda un archivo incompleto cargado; la subida se reanuda y la huella se verifica al final. | Con el corte: archivos 0, campo vacio - reanudada desde 30 MB - huella verificada: true - archivos al final: 1 | 3 | CUMPLE |
| S01 | Reglas de la nota 13 | Aprobacion bloqueada con RN-PT-02 mientras falte la fecha; con la fecha, el AG 2026 queda Aprobado. | AG 2026: Aprobado - UVT consultada el 2026-07-01 | 11 | CUMPLE |
| S02 | Reglas de la nota 13 | AG 2024 usa UVT 47.065 y AG 2025 usa 49.799; la vigente hoy (52.374) se ve pero no se usa. | UVT 2024 = 47.065 - UVT 2025 = 49.799 - vigente hoy 52.374 | 4 | CUMPLE |
| S03 | Reglas de la nota 13 | Fila del tipo 61 como "Se declara, no se documenta"; las obligaciones no cambian. | Tipo 61 por $ 500.000.000 fuera de la sujecion por tipo; IL sigue obligado | 5 | CUMPLE |
| S04 | Reglas de la nota 13 | Las 4 tarjetas muestran regla y cifra. | DI RN-PT-10 - IL RN-PT-11 y RN-PT-12 - IM RN-PT-14 - CbC RN-PT-15 | 4 | CUMPLE |
| S05 | Reglas de la nota 13 | IM queda en el alcance con la alerta RN-PT-17 y la anotacion en la bitacora; lo exigido por ley no se puede desmarcar. | IM contratado sin obligacion legal; alerta en pantalla y en la bitacora | 3 | CUMPLE |
| S06 | Reglas de la nota 13 | Marca JNC en la fila y parte JNC del tipo 33 mayor que cero frente al tope de 10.000 UVT. | Tipo 33: parte JNC 7.631 UVT (tope 10.000) | 4 | CUMPLE |
| S07 | Reglas de la nota 13 | Hito RUT/IFE de EMPRESA DEMO en la fecha de 3 dias habiles antes del vencimiento y aviso 7 dias antes; el 7 de agosto no es habil. | RUT/IFE el 04/09/2026 - aviso -7 el 02/09/2026 - 7 de agosto festivo | 4 | CUMPLE |
| S08 | Reglas de la nota 13 | Recordatorio de 7 dias marcado como enviado con fecha; bitacora con RN-PT-24. | Recordatorio -7 enviado el 02/09/2026 | 4 | CUMPLE |
| S09 | Reglas de la nota 13 | Vinculado con 2 direcciones (ficha y contrato) y la alerta RN-PT-32. | Ciudad de Panama, Panama (Ficha del vinculado) / Torre Global 12, piso 8, Ciudad de Panama (Contrato intercompania) | 4 | CUMPLE |
| S10 | Reglas de la nota 13 | C-AM no se puede aprobar mientras falte RN-PT-33; con los tres datos la socia la aprueba y queda su registro. | Primer intento: Pendiente - C-AM Aprobada - soporte organigrama-grupo.pdf - RI-01 | 11 | CUMPLE |
| S11 | Reglas de la nota 13 | Envio bloqueado con el campo marcado; luego F1 Enviado. | F1: Enviado - un envio bloqueado por marca de borrador | 9 | CUMPLE |
| S12 | Reglas de la nota 13 | Expediente con un registro en CUARENTENA; el F1 no tiene certificado cargado. | certificado-existencia.zip en cuarentena (RI-01); certificado del F1 vacio | 5 | CUMPLE |
| S13 | Reglas de la nota 13 | Patrimonio validado por persona entra a la HDC y la sujecion lo usa; antes no. | Patrimonio en la HDC: $ 9.270.000.000 (OCR validado por Diego Documentador el 15/07/2026) | 5 | CUMPLE |
| S14 | Reglas de la nota 13 | Paquete bloqueado con R1125-12; con pais Colombia (zona franca) y NIT queda Generado. | Paquete Generado - R1125 sin incumplimientos | 12 | CUMPLE |
| S15 | Reglas de la nota 13 | Borrador IA del 3.1 con [[validacion ... RN-PT-52]]. | 3.1 Borrador IA con marca de conducta frente a contrato | 5 | CUMPLE |
| S16 | Reglas de la nota 13 | Sugerencia registrada como consulta; F-C3 guardado por Diego con la nota RN-PT-60. | F-C3 TU decidido por Diego; sugerencia IA registrada como consulta | 6 | CUMPLE |
| S17 | Reglas de la nota 13 | Operacion en PC sin PLI, sin errores A; alerta B mientras la fuente sea un avaluo, ninguna con cotizacion publica. | Fila 2: PC sin PLI - 0 observaciones de commodity | 8 | CUMPLE |
| S18 | Reglas de la nota 13 | Alerta visible hasta escribir la justificacion; luego Justificado. | Justificado: Los margenes del sector quimico son ciclicos: tres anos suav | 3 | CUMPLE |
| S19 | Reglas de la nota 13 | Ajuste comparado con los egresos del tipo 30 y tabla de 5 filas rotuladas. | 5 filas fijas - Egresos con vinculados del tipo 30 (30 Compra neta de inventarios para produccion): $ 2.60 | 4 | CUMPLE |
| S20 | Reglas de la nota 13 | Analisis incompleto con RN-PT-71 y luego completo con certificacion, firma del RL y hojas de trabajo. | Analisis completo con segmentacion soportada | 8 | CUMPLE |
| S21 | Reglas de la nota 13 | Redaccion bloqueada con RN-PT-74; con los cuatro puntos y el adjunto, el 3.1 queda en Borrador IA. | 3.1 Borrador IA - Muestra Chemicals AG (JNC) documentada | 14 | CUMPLE |
| S22 | Reglas de la nota 13 | F1 aceptado con la marca RN-PT-83 en el campo y la anotacion en la bitacora. | F1 Aceptado - campo funciones tratado como dato | 11 | CUMPLE |
| S23 | Reglas de la nota 13 | Vista previa con marca de agua en el encargo en construccion y sin marca en el publicado. | INDUSTRIAS MUESTRA: En construccion con marca - FARMA: Publicado sin marca | 5 | CUMPLE |
| S24 | Reglas de la nota 13 | Verificacion detenida por RN-PT-90; con el No aplica, ningun numeral queda sin cubrir. | 29 cubiertos - 1 no aplica - 0 sin cubrir | 5 | CUMPLE |
| S25 | Reglas de la nota 13 | Encargo nuevo del AG 2026 en Borrador con montos en cero, formularios pendientes y expediente vacio. | ENC-26-014: AG 2026 - 5 tipos sin montos - 4 vinculados - expediente vacio | 8 | CUMPLE |
| IM01 | Informe maestro y pais por pais | IM-1 Aprobado; los demas bloques siguen pendientes. | IM-1 Aprobado - 1 de 5 aprobados | 4 | CUMPLE |
| IM02 | Informe maestro y pais por pais | Primer intento bloqueado; con 6 productos que suman 100 % el IM-2 queda en Borrador IA. | IM-2 Borrador IA con 6 productos | 4 | CUMPLE |
| IM03 | Informe maestro y pais por pais | Requerimiento registrado con vencimiento a 20 dias habiles de la fecha en que la DIAN lo pidio. | Traduccion pedida el 10/07/2026: vence el 11/08/2026 | 3 | CUMPLE |
| IM04 | Informe maestro y pais por pais | IM-3 e IM-5 en Borrador IA; IM-4 bloqueado: falta la entidad que financia al grupo. | IM-3 Borrador IA - IM-4 Pendiente - IM-5 Borrador IA | 8 | CUMPLE |
| IM05 | Informe maestro y pais por pais | IM-1 a IM-5 cubiertos por el informe del grupo, con su registro en el expediente. | Cubierto por el informe del grupo | 5 | CUMPLE |
| CB01 | Informe maestro y pais por pais | CbC Presenta por el num. 2, con vencimiento el 10.o dia habil de diciembre y la sancion del art. 651 ET. | CbC Presenta: Entidad designada como sustituta por la matriz extranjera (num. 2) con ingresos consolidados del ano anterior de 100.403.623 UVT (umbral 81.000.000): presenta el informe | 4 | CUMPLE |
| CB02 | Informe maestro y pais por pais | XML bloqueado mientras haya errores A (tabla vacia, un solo pais, falta el pais de la matriz); generado con Colombia y Panama y los ingresos cuadrados con los consolidados del grupo. | XML generado con 2 jurisdicciones, sin errores ni alertas | 11 | CUMPLE |
| CB03 | Informe maestro y pais por pais | IM Aprobado; CbC Presenta por el num. 1 con tabla sin errores. | IM Aprobado - CbC Presenta - 4 jurisdicciones | 4 | CUMPLE |
| CB04 | Informe maestro y pais por pais | Notificacion completa: la matriz suiza, su pais, su TIN y el cierre del periodo. | Presenta: Muestra Chemicals AG (Suiza, CHE-105.999.001) | 3 | CUMPLE |
| CB05 | Informe maestro y pais por pais | Borrador del correo listo con entidad, pais, TIN y cierre. | Borrador del correo listo; DI no obligada | 7 | CUMPLE |
| IM06 | Informe maestro y pais por pais | El idioma queda en ingles, con el aviso de que la DIAN puede pedir la traduccion oficial a 20 dias habiles, y queda en la bitacora. | Idioma: en - aviso de traduccion a la vista | 2 | CUMPLE |
| MC01 | Informe maestro y pais por pais | El IM-1 no se redacta: la compuerta C-ARR esta pendiente. La pantalla dice que el organigrama sale del F6 y que el F6 no esta aceptado. | IM-1 Pendiente - C-ARR Pendiente | 3 | CUMPLE |
| MC02 | Informe maestro y pais por pais | La notificacion queda con INDUSTRIAS MUESTRA, Colombia y su NIT, en el rol de sustituta. No se trae del F6 el nombre de la matriz. | Presenta: INDUSTRIAS MUESTRA S.A. (Colombia, NIT 999000003-7) como sustituta | 2 | CUMPLE |
| MC03 | Informe maestro y pais por pais | El sistema marca que la notificacion no coincide con el rol y no deja emitir asi; Diego la corrige con los datos de la propia entidad. | Antes: No coincide - ahora presenta INDUSTRIAS MUESTRA S.A. | 6 | CUMPLE |
| MC04 | Informe maestro y pais por pais | El sistema no lo registra: el requerimiento se anota cuando la DIAN ya lo pidio. El intento queda en la bitacora. | Requerimiento no registrado - hoy es 15/07/2026 | 3 | CUMPLE |
| MC05 | Informe maestro y pais por pais | El sistema no trae nada: el F6 no esta aceptado. La notificacion sigue incompleta. | F6 Pendiente - notificacion sin llenar | 2 | CUMPLE |
| OP01 | Entregables y operacion | Todos los chequeos sin errores (los que no aplican dicen por que). | 21 chequeos sin errores | 5 | CUMPLE |
| OP02 | Entregables y operacion | Primer chequeo: X15 incumple (4 operaciones en la matriz y 3 en el XML). Tras regenerar: sin errores. | 21 chequeos sin errores - XML con 4 registros | 9 | CUMPLE |
| OP03 | Entregables y operacion | 4 chequeos incumplen: codificacion UTF-8, un egreso con el monto en la casilla 66 en vez de SI o NO (R1125-03), un vinculado con identificacion fiscal puesto con documento 43 (R1125-11) y CantReg que no cuadra (R1125-14). | 4 de 21 chequeos incumplen | 7 | CUMPLE |
| OP04 | Entregables y operacion | 08:00 hora Colombia = 13:00 UTC del mismo dia. | 08:00 hora Colombia - en pantalla: 15/07/2026 - 13:00 UTCAndres Gerente - T-GER | 4 | CUMPLE |
| OP05 | Entregables y operacion | DI presentada en plazo el 16/09/2026; el registro queda a las 23:40 hora Colombia y la bitacora en UTC dice 17/09/2026 04:40. | 2026-09-16 23:40 hora Colombia = 2026-09-17 04:40 UTC - en plazo | 20 | CUMPLE |
| OP06 | Entregables y operacion | Suplencia Vigente de Sofia a Ricardo del 15/07/2026 al 31/07/2026; la tabla del equipo muestra a Ricardo como suplente. | Suplencia de Sofia Socia a Ricardo Socio hasta 2026-07-31 | 5 | CUMPLE |
| OP07 | Entregables y operacion | C-EMI aprobada; la bitacora dice "aprobada por Ricardo Socio en suplencia de Sofia Socia" con las fechas. | Emision aprobada por Ricardo Socio en suplencia de Sofia Socia (del 15/07/2026 al 31/07/2026) (C-EMI) | 3 | CUMPLE |
| OP08 | Entregables y operacion | Aprobacion bloqueada con el motivo (la suplencia vencio el 17/07/2026); en Equipo y suplencias figura Vencida. | aprobada: no - suplencia Vencida | 7 | CUMPLE |
| OP09 | Entregables y operacion | C-EMI aprobada desde el celular; el enlace ya no sirve; la ficha queda lista para publicar. | Emision aprobada por Sofia Socia desde el celular (C-EMI) | 9 | CUMPLE |
| OP10 | Entregables y operacion | Acceso denegado; el intento queda en la bitacora del encargo y el enlace sigue sirviendo a Sofia. | Acceso denegado al enlace de aprobacion del celular para Diego Documentador (es personal de Sofia Socia) | 5 | CUMPLE |
| CE01 | Controles de la emision | El IM-1 no se redacta sin C-AM; el documentador no la aprueba; la socia la aprueba dejando por escrito por que alcanzan los insumos, y entonces si se redacta. | C-AM Aprobada por Sofia Socia - IM-1 Borrador IA | 11 | CUMPLE |
| CE02 | Controles de la emision | El rechazo exige el motivo, queda en la bitacora con aviso al gerente y el informe maestro sigue sin poder redactarse. | C-AM Rechazada: Faltan los estados financieros consolidados y la lista de intangibles del grupo - IM-1 Pendiente | 7 | CUMPLE |
| CE03 | Controles de la emision | Sin C-EXT la consulta no corre; quien la pide no se autoriza a si mismo; con la autorizacion del gerente corre y queda registrado quien la autorizo. | C-EXT Aprobada por Andres Gerente - comparables: 10 a 20 | 11 | CUMPLE |
| CE04 | Controles de la emision | C-EMI bloqueada mientras C-EXT este pendiente; el rechazo pide motivo y queda en la bitacora; despues la emision se aprueba. | Primer intento de emision: bloqueado - C-EXT Rechazada - emision aprobada por Sofia Socia | 12 | CUMPLE |
| CE05 | Controles de la emision | La aprobacion queda sin efecto con su motivo en la bitacora y aviso a la socia; publicar se bloquea hasta que la socia vuelva a aprobar lo que realmente se va a entregar. | Aprobo Sofia Socia - ahora C-EMI Pendiente - motivo: cambio la matriz de operaciones y el paquete de la DI despues de la aprobacion - publicada: no | 9 | CUMPLE |
| CE06 | Controles de la emision | Ninguna de las dos acciones ocurre: el sistema dice de quien es la accion y deja el intento en la bitacora. | Matriz sin cambio: true - hallazgo no creado: true - intentos en la bitacora: 2 | 6 | CUMPLE |
| CE07 | Controles de la emision | El enlace ya no sirve: la pagina dice que vencio, la emision sigue sin aprobar y el intento queda en la bitacora. | Pagina de enlace vencido: si - emision sin aprobar | 11 | CUMPLE |
| NR01 | Norma: plazos, sanciones y sujecion | Vence el 09/09/2026, la misma fecha de la declaracion informativa, porque viaja en sus casillas 37 a 44; diciembre es solo para quien presenta el informe. | Notifica - vence 09/09/2026 (DI 09/09/2026) - programacion 2026-09-09 | 2 | CUMPLE |
| NR02 | Norma: plazos, sanciones y sujecion | El vencimiento del pais por pais pasa del 09/09/2026 al 15/12/2026, la programacion lo sigue y queda en la bitacora. | Presenta - vence 15/12/2026 - programacion 2026-12-15 (30 dias antes) | 4 | CUMPLE |
| NR03 | Norma: plazos, sanciones y sujecion | Notifica por correo a la DIAN el 15/09/2026 (su fecha por digito del NIT); el soporte que carga el cliente es la constancia del correo, no un acuse con numero de formulario. | Sin DI - soporte: Correo de notificacion del pais por pais (constancia de envio) - vence 15/09/2026 | 2 | CUMPLE |
| NR04 | Norma: plazos, sanciones y sujecion | La base es $ 7.350 millones: las operaciones, con el prestamo por su principal. Con los intereses habria sido $ 5.645 millones y la exposicion quedaria subestimada. | Base $ 7.350.000.000 (con intereses habria sido $ 5.645.000.000) - exposicion $ 7.350.000 | 2 | CUMPLE |
| NR05 | Norma: plazos, sanciones y sujecion | La tarifa da $ 42.000; reducida seria $ 21.000, pero el art. 639 fija el minimo tambien para las sanciones reducidas: queda en 10 UVT. | Tarifa $ 42.000 - reducida $ 21.000 - queda en el minimo $ 524.000 | 3 | CUMPLE |
| NR06 | Norma: plazos, sanciones y sujecion | En la extemporaneidad solo aparece la del art. 640; la del 260-11 (corregir antes del pliego) solo aparece en la omision. La omision se calcula sobre lo que se escribe como omitido, con la parte de jurisdiccion no cooperante a su propia tarifa. | Reducciones en extemporaneidad: 640-50,640-75 - omision: $ 11.700.000 (1,3 % y 2,6 %), reducida $ 5.850.000 | 5 | CUMPLE |
| NR07 | Norma: plazos, sanciones y sujecion | Sin principal el tipo 42 sale Incompleta (no se puede concluir). Con $ 4.400 millones (88.355 UVT) pasa a documentarse, y el cambio de alcance queda en la bitacora con aviso al gerente. | Antes: incompleta - ahora: 88.355 UVT, documenta - cambio de alcance en la bitacora | 4 | CUMPLE |
| NR08 | Norma: plazos, sanciones y sujecion | La firma ve la diferencia antes de aceptar; al aceptar la matriz mandan las cifras del cliente y queda el rastro; la sujecion sigue preliminar porque falta aceptar el F1. | Patrimonio $ 2.600.000.000 (firma) -> $ 2.900.000.000 (cliente) - falta: F1 (analisis funcional: vinculados y operaciones que reporta el cliente) | 5 | CUMPLE |
| NR09 | Norma: plazos, sanciones y sujecion | El resumen muestra lo que trae el archivo y la diferencia con el encargo; al confirmar, las filas del archivo pasan a ser la matriz, el tipo 42 pasa a documentarse y se avisa al gerente. | Principal $ 4.400.000.000 tomado del archivo - tipo 42: 88.355 UVT, documenta | 3 | CUMPLE |
| NR10 | Norma: plazos, sanciones y sujecion | En el encargo del ano gravable 2024 el vinculado queda marcado como jurisdiccion no cooperante; en el de 2025, no. | Lista 2024: 37 jurisdicciones (Hong Kong si) - lista 2025: 25 (Hong Kong no) | 4 | CUMPLE |
| PC01 | Portal del cliente: controles | No se acepta: llego sin nada diligenciado por el cliente. Queda el intento en la bitacora y lo que procede es devolverlo. | Al intentar aceptar: siguio Enviado - ahora Devuelto | 5 | CUMPLE |
| PC02 | Portal del cliente: controles | La compuerta dice cual formulario no sirve y no se deja aprobar: revisa el contenido, no solo el estado (criterio de aceptacion 3). | C-ARR Pendiente - Figuran aceptados sin lo obligatorio: F4 (RN-PT-40) | 3 | CUMPLE |
| PC03 | Portal del cliente: controles | Los contratos admiten brecha; los estados financieros no: son indispensables. Forzar la brecha desde la sesion se rechaza y queda en la bitacora. | Brecha en estados financieros: rechazada - en contratos: se ofrece | 4 | CUMPLE |
| PC04 | Portal del cliente: controles | La MAT no se acepta sin decidir la brecha. Admitida, queda a la vista: la socia ve el resumen de las brechas antes de aprobar y la aprobacion lo deja escrito. | Brecha admitida - C-ARR aprobada por Sofia Socia | 9 | CUMPLE |
| PC05 | Portal del cliente: controles | La MAT vuelve al cliente con un solo campo abierto; lo demas, ya revisado, no se puede tocar. Al reenviar, la firma ve que solo cambio Contratos. | MAT Enviado - cambio: contratos - los demas campos estaban cerrados | 15 | CUMPLE |
| PC06 | Portal del cliente: controles | En su portal aparece solo ese encargo: el acceso es por encargo y por seccion, no por empresa. | Ve 1 de los 4 encargos del grupo - secciones: MAT y F4 | 2 | CUMPLE |
| PC07 | Portal del cliente: controles | La identificacion viene del registro del cliente, pero el numero de vinculados y de operaciones llega en blanco y el avance en 0 %: lo que el cliente reporta es suyo, no un eco de lo que digito la firma. | Al abrir: en blanco y 0 % - despues: 3 vinculados escritos por el cliente, avance 13 % | 4 | CUMPLE |
| TP01 | Temporada: calendario y cierre | El proceso diario corre cada dia del salto: la tarea de la declaracion nace el 18 de julio y la de la notificacion el 2 de agosto, cada una con su fecha en la bitacora, y ninguna vuelve a pedirle al cliente formularios que ya tenia pedidos. | Hoy: 04/08/2026 - declaracion disparada el 18/07/2026 - notificacion el 02/08/2026 - volvio a pedir formularios?: no | 6 | CUMPLE |
| TP02 | Temporada: calendario y cierre | Al pulsar Verificar el sistema se detiene: el informe se coteja contra el paquete vigente, no contra uno viejo (RN-PT-81). Con el paquete generado de nuevo, la verificacion corre y el documento queda Candidato. | Primer intento: Listo para verificar (detenida, en la bitacora) - paquete: Generado - documento: Candidato | 6 | CUMPLE |
| TP03 | Temporada: calendario y cierre | El resumen del encargo, junto a las compuertas, le dice a la socia que el resultado esta fuera del rango: en rojo mientras el ajuste este sin confirmar y, una vez confirmado, con la cifra, quien la confirmo y cuando. (Vista propuesta por la maqueta: por validar con la firma.) | Antes: aviso en rojo, sin confirmar - despues: $ 176.625.758 confirmado por Diego Documentador | 7 | CUMPLE |
| TP04 | Temporada: calendario y cierre | El sistema no pide un organigrama que no existe ni deja adjuntar uno que llegue por fuera: ofrece usar el certificado de existencia del expediente y el soporte queda citado con su RI (RN-PT-33). | Soporte del grupo: certificado-existencia.pdf - RI-01 | 3 | CUMPLE |
| CA-01 | Calidad y emision | Sin capa no se guarda; la capa C6 se rechaza porque el encargo no tuvo consulta externa; con C1 nace el hallazgo C1-1 con severidad D, que no mueve el semaforo de calidad. | Sin capa: rechazado - C6 sin consulta externa: rechazado - hallazgo C1-1 severidad D - semaforo de calidad amarillo | 11 | CUMPLE |
| CA-02 | Calidad y emision | Parcial cuenta como sin resolver y la emision sigue bloqueada; Calidad no puede aceptarlo; la socia lo acepta con una motivacion que explique la decision, y el hallazgo deja de bloquear. | Hallazgo C2-1: Aceptado con motivacion por Sofia Socia - en Parcial la emision estaba bloqueada: si - motivacion corta: rechazada - hallazgos que bloquean ahora: 0 | 14 | CUMPLE |
| CA-03 | Calidad y emision | Cada ronda deja el informe de revision y la matriz de hallazgos en el expediente; si nada cambio no se emite otra; al cerrar el hallazgo la ronda 1 queda sin efecto y la ronda 2 trae el control de cierre. | 2 revisiones - ronda 1 amarillo, ronda 2 verde - control de cierre: de 1 hallazgo(s) sin resolver, 1 cerrado(s), 0 aceptado(s) con motivacion, 0 parcial(es) y 0 abierto(s); 0 nuevo(s) - informe y matriz en el expediente: si | 8 | CUMPLE |
| CA-04 | Calidad y emision | La socia no puede aprobar: C-EMI exige la revision de calidad cerrada. Calidad emite el informe y entonces la socia aprueba. | Sin revision: bloqueada - revision 1 por Carla Calidad - aprobo Sofia Socia - estado Emision aprobada | 8 | CUMPLE |
| CA-05 | Calidad y emision | El cotejo abre solo un hallazgo A, sin capa; Calidad no puede emitir su informe hasta asignarla; al elegirla el hallazgo recibe su codigo. | Hallazgo del sistema: C2-1 (A) - informe sin capa: rechazado - revision 1: rojo | 7 | CUMPLE |
| ES-01 | Estados y cierre | El encargo pasa de Emision aprobada a Entregado; cada obligacion queda Entregada al cliente, y el cliente ve que falta presentarla. | Antes: Emision aprobada - ahora: Entregado - obligaciones Entregada al cliente: 4 de 4 - el cliente ve que falta presentar: si | 6 | CUMPLE |
| ES-02 | Estados y cierre | La socia cierra el encargo; desde ahi no se modifica; a los 30 dias el sistema lo archiva solo y lo conserva 10 anos desde el cierre (los dos plazos son parametros). | Cerro Sofia Socia - operaciones tras el intento: 2 (antes 2) - estado Archivado - archivado el 2026-08-14 - se conserva hasta 2036-07-15 | 7 | CUMPLE |
| ES-03 | Estados y cierre | El gerente no cierra (lo cierra la socia del encargo); sin los acuses del cliente el encargo sigue Entregado; con un hallazgo de calidad sin resolver tampoco se cierra. | Gerente: rechazado - sin acuses: rechazado - con hallazgo sin resolver: rechazado - los dos siguen Entregado | 7 | CUMPLE |
| ES-04 | Estados y cierre | La grilla tiene la columna Estado con los estados del requerimiento, y la ficha muestra la cadena completa, de Borrador a Archivado, con el estado actual marcado. | 11 estados y 2 salidas laterales - encargos con un estado fuera de la lista: 0 - INDUSTRIAS MUESTRA: En elaboracion | 2 | CUMPLE |
| RL-01 | Roles y portal | Su portal lo anuncia como solo lectura; el formulario se abre sin campos editables ni boton de envio, y la peticion directa de enviarlo se rechaza y queda en la bitacora. | Campos editables y botones de envio: 0 - F1: En diligenciamiento - envio forzado: rechazado y registrado | 3 | CUMPLE |
| RL-02 | Roles y portal | Genera el enlace de 15 minutos y descarga; la bitacora guarda quien descargo, que archivo y desde donde. | Descarga de Informe local ENC-24-011 (Word) por Luis Lector desde IP 192.0.2.15 (simulada), SHA-256 d6676016 (RN-PT-97) | 4 | CUMPLE |
| RL-03 | Roles y portal | Su portal no tiene la seccion Mi equipo ni la de archivos para la firma; ve los acuses sin boton para cargarlos; las tres peticiones directas se rechazan. | Mi equipo en su portal: no - invitacion forzada: rechazada - botones de cargar acuse: 0 - carga forzada: rechazada y registrada - archivos para la firma: sin boton, peticion rechazada | 7 | CUMPLE |
| RL-04 | Roles y portal | Ve un solo encargo; los demas formularios aparecen con candado; diligencia y envia el F6 con la declaracion de veracidad. | F6: Enviado por Helga Holding - puede el F1: no - encargos que ve: 1 | 6 | CUMPLE |
| RL-05 | Roles y portal | Aunque el archivo es de la misma empresa, su acceso es por encargo: el servidor responde 403 y el intento queda en la bitacora de ese encargo. | Ve 1 de 4 encargos - Acceso denegado (403) a RI-02 para Helga Holding (su acceso no incluye este encargo) desde IP 192.0.2.15 (simulada) | 4 | CUMPLE |
| RL-06 | Roles y portal | Al pasar la fecha el portal de la invitada deja de abrir; el administrador de la empresa lo renueva, siempre con fecha de vencimiento (RN-PT-98), y ella vuelve a entrar. | Vencido el portal no abria: si - sin fecha: rechazado - acceso Activo hasta 2026-10-30 | 9 | CUMPLE |
| RL-07 | Roles y portal | Su unica pantalla es Usuarios y accesos: personas, rol, alcance y estado; de los encargos solo ve codigo, cliente, estado y responsables, sin cifras. Un archivo por enlace directo le responde 403 y queda en la bitacora. | Pantalla: admin - encargos listados: 11, con cifras: no - Acceso denegado (403) a RI-02 para Pablo Plataforma (el rol administrador de plataforma no lee el contenido de los encargos) desde IP 192.0.2.15 (simulada) | 6 | CUMPLE |
| RL-08 | Roles y portal | Sin motivo no se bloquea; bloqueada, Paula no entra a su portal; al reactivar vuelve a entrar. El bloqueo y la reactivacion quedan en la bitacora de los encargos de la empresa. | Sin motivo: rechazado - bloqueada no entraba: si - ahora Activo, ve 1 encargo | 8 | CUMPLE |
| RL-09 | Roles y portal | La peticion directa de abrir un encargo se rechaza y queda en la bitacora de ese encargo; la de abrir la Cartera lo devuelve a Usuarios y accesos. | Encargo abierto: no - intento registrado: si - pantalla: admin - otras opciones del modulo en su menu: 0 | 4 | CUMPLE |
| RL-10 | Roles y portal | Sara ve la invitacion vencida y la reenvia: vuelve a valer 72 horas y queda en la bitacora quien la reenvio. | Antes: Invitacion vencida - ahora: Invitado desde el 2026-07-19 - en la bitacora: si | 5 | CUMPLE |
| RL-11 | Roles y portal | Sara no tiene botones de bloqueo; la peticion directa de bloquear se rechaza por rol y el acceso sigue activo. | Botones de bloqueo en su pantalla: 0 - bloqueo forzado: rechazado por rol - acceso de Paula: Activo | 2 | CUMPLE |
| RL-12 | Roles y portal | Un archivo por enlace directo le responde 403; la peticion directa de abrir el encargo se rechaza. Los dos intentos quedan en la bitacora del encargo. | Archivo por enlace: 403 y registrado - abrir el encargo: rechazado y registrado - pantalla: admin | 7 | CUMPLE |
| PR-01 | Analisis del prestamo | El prestamo tiene su bloque con los seis factores de comparabilidad; sin tasas comparables no se confirma; con 8 tasas la tasa pactada (6,8 %) queda dentro del rango, Diego lo confirma y el chequeo del prestamo queda en verde. | Tasa 6,80 % dentro del rango [5,70 ; 7,00] de 8 tasas - confirmado por Diego Documentador | 9 | CUMPLE |
| PR-02 | Analisis del prestamo | El sistema avisa en rojo y no deja confirmar sin sustento; con el sustento escrito queda confirmado sin ningun ajuste calculado, y la socia lo ve en el panel de la emision antes de aprobar. | Tasa 9,50 % fuera del rango [5,70 ; 7,00] - sustento de Diego Documentador - sin ajuste calculado | 7 | CUMPLE |
| PR-03 | Analisis del prestamo | El analisis del prestamo y los capitulos 3.2, 3.10 y 4 quedan Desactualizados; con la tasa nueva fuera del rango hay que sustentarla y confirmar otra vez, y el 3.10 se redacta de nuevo con la tasa nueva y su sustento. | Analisis: Desactualizado tras el cambio - capitulos 3.2, 3.10 y 4 Desactualizados - reconfirmado con la tasa 7,40 % | 10 | CUMPLE |
| PR-04 | Analisis del prestamo | La tasa queda Rechazada con su motivo, el rango se recalcula con 7 tasas, el analisis queda Desactualizado y Diego lo confirma de nuevo. | Tasa rechazada: Plazo de 6 meses: no es comparable con un prestamo a 36 meses - rango nuevo [5,95 ; 7,10] con 7 tasas | 5 | CUMPLE |
| PR-05 | Analisis del prestamo | Sin C-EXT la consulta de tasas no corre; la calificacion de riesgo y la confirmacion son del documentador o del gerente, y a Carla el sistema se las bloquea a la vista. | Sin C-EXT: 0 tasas - calificacion: sin registrar - chequeo del prestamo: rojo | 6 | CUMPLE |
| PR-06 | Analisis del prestamo | Bajo el tope el sistema dice que el prestamo se declara sin documentar; al subir el principal a $ 4.400 millones aparece el bloque de analisis y el chequeo del prestamo, en rojo hasta que se analice. | Bajo el tope: sin analisis - con principal $ 4.400.000.000: chequeo del prestamo en rojo | 5 | CUMPLE |

## Ampliaciones hechas a la maqueta

- CU-09: Se agregaron a la maqueta el estado Borrador del encargo y el boton Activar encargo con su aviso (AMPLIADA).
- CU-16: Se agregaron a la maqueta la plantilla de la MAT (10 hojas) y el resumen previo a confirmar (AMPLIADA). El Excel es simulado.
- CU-17: Se agrego a la maqueta el expediente con huella y version, y el detector de residuos en Excel (AMPLIADA). La carga, el antimalware y la huella son simulados.
- CU-18: Se agregaron a la maqueta la brecha, la decision de la firma sobre ella y su efecto en C-ARR (AMPLIADA).
- CU-27: Decision del usuario (2026-12-22): el XML entra al sistema, armado con la estructura del Anexo T6.3. Para un archivo real faltan la tabla de paises de la DIAN y la validacion con el prevalidador [Verificar].
- CU-32: Se agrego a la maqueta la desactualizacion en cascada (AMPLIADA).
- CU-33: Se agrego a la maqueta la pestana Biblioteca (AMPLIADA). Metodologia prepara la version y la socia la aprueba o la devuelve con su motivo (RF-MET-08); mientras una version esta en aprobacion no se puede preparar otra.
- CU-34: Se agrego a la maqueta la pestana Documento (AMPLIADA).
- CU-35: La IA es simulada: el texto sale de la plantilla de la biblioteca con los datos del encargo (AMPLIADA).
- CU-36: En la historia H9 la revision de cada seccion del paso 9 no se muestra una a una.
- CU-37: Si el cotejo encuentra una diferencia y no hay un hallazgo AL-DI abierto, el sistema lo crea solo (caso automatico G06).
- CU-38: Detector de residuos en el texto
- CU-43: Se agregaron a la maqueta la publicacion inmutable y los enlaces de 15 minutos (AMPLIADA). Los archivos son simulados.
- CU-47: Se agrego a la maqueta la seccion Mejora continua de la Biblioteca (AMPLIADA). El cambio que nace de un hallazgo pasa por las mismas dos manos que cualquier otro (RF-MET-08).
- CU-48: Para este caso se agrego a la maqueta el boton Correr worker en Programar actividad (AMPLIADA).
- CU-49: Catalogo oficial (nota 09, 2.13). Las familias y los 40 riesgos son los del requerimiento; los factores de control (1 / 0,6 / 0,3) son una propuesta de la maqueta.
- CU-50: Catalogo oficial (nota 09). El F3 alimenta el nodo 2.2 del informe local.
- CU-51: Catalogo oficial (nota 09, 10 bloques) con las mejoras 6.3.2: tasas especiales e indice, garantias, tabla de terminos / forma de pago / registro contable. Sin prestamos (caso N02) solo se envia el bloque 1.
- CU-52: El contenido del F5 es una PROPUESTA de la maqueta: el requerimiento lo deja sin definir (decision D1). El marcado automatico sigue las reglas RN-PT-72 (servicios) y RN-PT-14 (grupo).
- CU-53: Catalogo oficial (nota 09). El F6 alimenta el nodo 2.1 del informe local y el informe maestro.
- CU-54: Catalogo oficial (nota 09, MAT de 10 hojas). El Excel es simulado.
- CU-55: Trazabilidad del requerimiento (nota 09, 6.3 y RF-FRM).
- CU-56: Nota 13: RN-PT-02, RN-PT-03 (la UVT es la del ano gravable declarado) y RN-PT-24 (recordatorios).
- CU-57: Nota 13: RN-PT-13 (tipos 61 a 63 se declaran y no se documentan), RN-PT-16, RN-PT-17 y RN-PT-18 (lista JNC del ano).
- CU-58: Nota 13: RN-PT-22, RN-PT-23 y RN-PT-24.
- CU-59: Nota 13: RN-PT-32 y RN-PT-33.
- CU-60: Nota 13: RN-PT-41, RN-PT-43 y RN-PT-83.
- CU-61: Nota 13: RN-PT-45, RN-PT-50 y RN-PT-80. La R1125-15 (cotejo con el informe) se muestra como Revisar y no bloquea: la resuelve la verificacion cruzada (RN-PT-81).
- CU-62: Nota 13: RN-PT-52 (conducta frente a contrato), RN-PT-60 (la IA sugiere, la persona decide), RN-PT-62 a 64, RN-PT-66 (plurianuales con justificacion), RN-PT-69 a 71 y RN-PT-74.
- CU-63: Nota 13: RN-PT-89, RN-PT-90 y RN-PT-94 (mejora continua).
- CU-64: Nota 13: RN-PT-99.
- CU-65: Nota 04, seccion 3, y RN-PT-85: sin el arranque aprobado (C-ARR) el informe maestro no se redacta, porque sus datos salen de formularios que todavia no estan aceptados. IM-3 pide los intangibles con su propietario (o que no hay, con motivo); IM-4, el F4 aceptado y la entidad que financia; IM-5, los EEFF consolidados y la lista de APA.
- CU-66: DUR 1.2.2.2.2.1, paragrafo. Con Un solo informe maestro del grupo marcado, el documentador adjunta el informe de la matriz y los cinco bloques quedan cubiertos.
- CU-67: 260-5 num. 2 y DUR 1.2.2.2.3.x; contenido de OCDE Accion 13. La alerta B avisa si los ingresos de la tabla no cuadran con los consolidados. Que la tabla exija el pais de la matriz y mas de un pais es una regla de la maqueta, por confirmar con la firma.
- CU-68: Res. 227 art. 1.6.4.5 y 1.6.4.6; sin DI, Res. 5744/2024. Si el rol cambia y la notificacion nombra a una entidad que ya no es la que presenta, el sistema la marca "No coincide" hasta que se corrija. El contenido exacto de cada casilla esta por verificar contra el F120 vigente. El correo es simulado: la maqueta no envia correos.
- CU-69: Si la matriz cambia despues de descargar el XML, el chequeo X15 lo detecta y aparece "Regenerar y descargar desde la matriz" (caso OP02). Los chequeos cubren estructura, reglas del formato y cuadre con la matriz; no reemplazan al prevalidador de la DIAN.
- CU-70: Presentar a las 23:40 del dia del vencimiento es en plazo aunque en UTC ya sea el dia siguiente (caso OP05). El reloj de la maqueta tiene tambien la hora del dia.
- CU-71: Solo un socio delega y solo en otro socio [PROPUESTA]; maximo 60 dias; quien delego la revoca. La aprobacion queda reservada al socio del encargo o a su suplente vigente, y nunca al documentador (RN-PT-93). Vencida la suplencia, el otro socio queda bloqueado (caso OP08).
- CU-72: El enlace es personal: otro usuario recibe acceso denegado y el intento queda en la bitacora (caso OP10). "Devolver con comentario" anula el enlace.
- CU-73: Criterio de la maqueta, por confirmar con la firma: una revision vale mientras no cambien el documento ni el estado de un hallazgo, y la emision (C-EMI) exige una revision vigente. Los archivos del informe y de la matriz son simulados.
- CU-74: Criterio de la maqueta, por confirmar con la firma: acepta solo la socia del encargo (o su suplente vigente) y la motivacion debe tener al menos 20 caracteres. La severidad D (observacion) y la C no mueven el semaforo.
- CU-75: Decision del usuario: cierra la socia del encargo, y el archivo llega solo con la retencion como parametro (10 anos por defecto, por confirmar con la firma). No se cierra sin todos los acuses, con un hallazgo sin resolver ni por otro rol (caso ES-03). Un encargo cerrado admite descargas, una correccion o un requerimiento de la DIAN, que se tramitan aparte.
- CU-76: Los once estados: Borrador, Activo, En recoleccion, En validacion, Arranque aprobado, En elaboracion, En revision de calidad, Emision aprobada, Entregado, Cerrado y Archivado; ademas Suspendido y Cancelado (novedades). El tablero de tareas conserva sus columnas, que son las etapas de cada flujo.
- CU-77: Rol C-LEC del requerimiento. Las peticiones directas de enviar un formulario, invitar a un usuario, cargar un acuse o cargar un archivo se rechazan por rol aunque el boton no este (casos RL-01 y RL-03).
- CU-78: Rol C-INV del requerimiento y RN-PT-98 (vencimiento obligatorio). El invitado no descarga entregables, no carga acuses ni archivos sueltos y solo abre lo que el mismo adjunto en su seccion.
- CU-79: Roles T-ADM y T-SOP del requerimiento. Criterio de la maqueta, por confirmar con la firma: el bloqueo exige motivo y solo lo hace el administrador de plataforma; a quien se invita lo sigue decidiendo el administrador de cada empresa.
- CU-80: Base: Estatuto Tributario, art. 260-4, num. 1, lit. a (principal, plazo, calificacion de riesgo, garantia, solvencia del deudor y tasa); el rango se calcula como el de los margenes (DUR 1.2.2.2.4.5). Decision del usuario: con la tasa fuera del rango el sistema solo avisa y no calcula ajuste. Propuesta de la maqueta, por validar con la firma: la fuente de las tasas comparables y la forma del sustento.

## Decisiones y pendientes (E#)

| Codigo | Casos | Estado | Decision o pendiente |
|---|---|---|---|
| E1 | CU-01 | Decidido por el usuario | Festivos, lista JNC y tarifas de sancion se editan por ano en Parametros, con su fuente, y los aprueba la socia (caso A09). |
| E2 | CU-09 | Resuelto en la maqueta (ficha B04) | La activacion es un paso aparte del socio; el aviso al cliente no lleva cifras, vinculados ni adjuntos (RN-PT-96). |
| E3 | CU-10 | Resuelto en la maqueta (ficha B05) | Invitacion de 72 h, contrasena propia, segundo factor (aplicacion de autenticacion o llave de acceso) y autorizacion de datos (Ley 1581 de 2012) en el primer ingreso. |
| E4 | CU-11 | Resuelto en la maqueta (ficha B06) | El administrador del cliente invita a colaboradores y externos por encargo y les asigna secciones; un externo exige vencimiento (RN-PT-98). |
| E5 | CU-12 | Resuelto en la maqueta (ficha B07) | Una URL de archivo de otro cliente devuelve 403 y registra usuario, hora e IP. En desarrollo se repite como prueba de seguridad real. |
| E6 | CU-15 | Resuelto en la maqueta (ficha C01) | Autoguardado y declaracion de veracidad al enviar cada formulario. |
| E7 | CU-16 | Resuelto en la maqueta (ficha C02) | Plantilla Excel de la MAT (10 hojas) y resumen de lo leido antes de confirmar. |
| E8 | CU-18 | Resuelto en la maqueta (ficha C04) | La brecha queda propuesta con motivo; la decide la firma y, admitida, la ve el socio antes de aprobar C-ARR. |
| E9 | CU-19 | Resuelto en la maqueta (ficha C05) | Observaciones por campo, con respuesta del cliente y cierre por la firma antes de aceptar. |
| E10 | CU-22 | Resuelto en la maqueta (ficha C07) | C-ARR la aprueba el socio con todos los formularios que aplican aceptados. |
| E11 | CU-43 | Resuelto en la maqueta (ficha G05) | Version publicada inmutable con SHA-256 y descarga con enlace de 15 minutos. |
| E12 | CU-44 | Resuelto en la maqueta (ficha H01) | Los acuses los carga el cliente. |
| E13 | CU-08, CU-33 a CU-38 | Resuelto en la maqueta (ficha F01 a F06) | Biblioteca metodologica, arbol de secciones, borradores con IA (simulada), cotejo y detector de residuos. |
| E14 | CU-27 | Decidido por el usuario | XML del formato 1125 armado con la estructura del Anexo T6.3; lo presenta el cliente. Para un archivo real faltan la tabla de pa&iacute;ses de la DIAN y el prevalidador. |
| E15 | CU-32 | Resuelto en la maqueta (ficha E05) | Desactualizacion en cascada de secciones y paquete al cambiar el rango. |
| E16 | CU-47 | Resuelto en la maqueta (ficha H04) | Mejora continua: alerta por el mismo tipo de hallazgo en tres encargos y propuesta a metodologia. |
| E17 | CU-17 | Resuelto en la maqueta (ficha C03) | Carga de archivos grandes con antimalware, huella SHA-256 y detector de residuos en Excel (simulados). |
| E18 | CU-40 | Decidido por el usuario | Solo Calidad (T-QA) cierra un hallazgo, y con evidencia de la correccion. |
| E19 | CU-39, CU-73, CU-74 | Decidido por el usuario | El hallazgo lleva su capa por codigo (C1 a C6); el nombre de cada capa se define con la firma. Severidad de A a D, estados Abierto, Parcial, Cerrado y Aceptado con motivacion, e informe de revision con su matriz por ronda. |
| E20 | CU-75, CU-76 | Decidido por el usuario | El encargo lo cierra la socia cuando todas las obligaciones tienen su acuse; el archivo llega solo y la retencion (10 anos) es un parametro. El encargo muestra los once estados del requerimiento. |
| E21 | CU-77, CU-78, CU-79 | Decidido por el usuario | Los cuatro roles que faltaban: lector del cliente (C-LEC), invitado externo (C-INV), administrador de plataforma (T-ADM) y soporte (T-SOP), cada uno con sus casos. |
| E22 | CU-80 | Decidido por el usuario | El prestamo que se documenta lleva su propio analisis de tasa. Con la tasa fuera del rango el sistema solo avisa: exige el sustento, lo muestra a quien aprueba la emision y no calcula ajuste. La fuente de las tasas y la forma del sustento quedan por validar con la firma. |

Lo resuelto en la maqueta sigue la ficha 17 del vault; E1, E14 y E18 los decidio el usuario.
