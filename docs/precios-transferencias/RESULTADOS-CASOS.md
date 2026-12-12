# Resultados de los casos - Modulo Precios de Transferencia (Capa 12)

> Variante "sin aplicacion" del metodo de manuales simulados: no hay PASA / FALLA. **MAQUETA** = el caso se recorre
> completo en la maqueta; **AMPLIADA** = se agrego un control a la maqueta para cubrirlo; **SOLO TEXTO** = se describe
> pero no se simula. Corrida del 12 dic 2026 sobre `maqueta/` (datos ficticios).

**Totales: 33 MAQUETA / 15 AMPLIADA / 0 SOLO TEXTO** (de 48 casos). Simulador automatico de la maqueta: 60 de 60 cumplen. Ningun caso queda SOLO TEXTO.

| CU | Caso | Estado | Capturas | Nota |
|---|---|---|---|---|
| CU-01 | Cargar los parametros del ano con su fuente | MAQUETA | h1-01, h1-01b, h1-01c | Decision E1 del usuario: festivos, lista JNC y tarifas de sancion son parametros del ano con su fuente; los aprueba la socia. Un ano aprobado ya no se edita. |
| CU-02 | Aprobar los parametros del ano | MAQUETA | h1-02, h1-05, h1-06 |  |
| CU-03 | Bloqueo por ano sin parametros aprobados (RN-PT-01) | MAQUETA | h1-03, h1-04 |  |
| CU-04 | Calcular la sujecion de una entidad | MAQUETA | h2-09, h2-10, h2-11 |  |
| CU-05 | Calcular el vencimiento por ultimo digito del NIT | MAQUETA | h1-07 |  |
| CU-06 | Registrar el cliente con NIT y DV validado | MAQUETA | h2-05, h2-06, h2-07 | El grupo (matriz ultima y directa) lo diligencia el cliente en el F1; el asistente no lo pide. |
| CU-07 | Registrar vinculados del exterior, uno en jurisdiccion no cooperante | MAQUETA | h2-08 |  |
| CU-08 | Crear el encargo | MAQUETA | h2-04, h2-12, h2-13, h2-14 |  |
| CU-09 | Activar el encargo y avisar al cliente | AMPLIADA | h2-15, h2-16, h2-17, h2-18, h2-18b, h2-18c | Se agregaron a la maqueta el estado Borrador del encargo y el boton Activar encargo con su aviso (AMPLIADA). |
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
| CU-21 | El tablero no deja avanzar sin insumos completos | MAQUETA | h5-09, h5-09b |  |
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
| CU-48 | Programar los flujos y dejarlos correr | AMPLIADA | s05-programacion, h11-11, h11-12, s10-disenador, s11-constructor | Para este caso se agrego a la maqueta el boton Correr worker en el Programador (AMPLIADA). |

## Cobertura del simulador por caso de uso

Temporada completa: 116 pasos. Historias: 12 con 149 pasos. Casos automaticos: 60 de 60 cumplen (318 pasos con veredicto).

| CU | Pasos del manual en el simulador | Temporada (pasos) | Historias | Casos automaticos |
|---|---|---|---|---|
| CU-01 | 3 de 3 | - | H1 | A03 CUMPLE, A09 CUMPLE |
| CU-02 | 3 de 3 | 1 | H1 | A03 CUMPLE |
| CU-03 | 2 de 2 | - | H1 | A02 CUMPLE |
| CU-04 | 3 de 3 | 2 | H2 | A01 CUMPLE, B01 CUMPLE, B04 CUMPLE |
| CU-05 | 1 de 1 | 1 | H1 | B03 CUMPLE |
| CU-06 | 3 de 3 | 3 | H2 | A01 CUMPLE |
| CU-07 | 2 de 2 | 2 | H2 | A01 CUMPLE, B01 CUMPLE |
| CU-08 | 4 de 4 | 3 | H2 | A01 CUMPLE, A06 CUMPLE |
| CU-09 | 6 de 6 | 7 | H2 | A07 CUMPLE, F04 CUMPLE |
| CU-10 | 4 de 4 | 7 | H3, H4 | C01 CUMPLE, H01 CUMPLE, H03 CUMPLE, H04 CUMPLE |
| CU-11 | 7 de 7 | 2 | H4, H5 | C05 CUMPLE, H05 CUMPLE |
| CU-12 | 5 de 5 | 2 | H3, H4 | H01 CUMPLE, H06 CUMPLE |
| CU-13 | 1 de 1 | - | - | A04 CUMPLE |
| CU-14 | 2 de 2 | 1 | - | A05 CUMPLE, H02 CUMPLE |
| CU-15 | 4 de 4 | 5 | H3 | C01 CUMPLE |
| CU-16 | 6 de 6 | 3 | H6 | C08 CUMPLE |
| CU-17 | 3 de 3 | 5 | H6 | C09 CUMPLE |
| CU-18 | 2 de 2 | 2 | H6 | C06 CUMPLE |
| CU-19 | 6 de 6 | 5 | H5 | C02 CUMPLE, C07 CUMPLE |
| CU-20 | 3 de 3 | 2 | H5 | C03 CUMPLE |
| CU-21 | 2 de 2 | 2 | H5 | F03 CUMPLE, F05 CUMPLE |
| CU-22 | 5 de 5 | 4 | H5 | C04 CUMPLE, C10 CUMPLE |
| CU-23 | 2 de 2 | 4 | H7 | D02 CUMPLE, D03 CUMPLE |
| CU-24 | 2 de 2 | 1 | H7 | D01 CUMPLE |
| CU-25 | 2 de 2 | 1 | H7 | B02 CUMPLE |
| CU-26 | 3 de 3 | 3 | H7, H9 | D02 CUMPLE, D04 CUMPLE |
| CU-27 | 2 de 2 | 1 | H7 | D04 CUMPLE |
| CU-28 | 3 de 3 | 3 | H8, H9, H10 | E03 CUMPLE, E04 CUMPLE |
| CU-29 | 3 de 3 | 3 | H8 | E02 CUMPLE, E03 CUMPLE |
| CU-30 | 1 de 1 | 1 | H8 | E01 CUMPLE, E05 CUMPLE |
| CU-31 | 1 de 1 | 1 | H8 | E01 CUMPLE, E02 CUMPLE |
| CU-32 | 3 de 3 | 1 | H9 | E06 CUMPLE |
| CU-33 | 3 de 3 | 1 | H2 | A08 CUMPLE |
| CU-34 | 3 de 3 | 1 | H9 | G05 CUMPLE |
| CU-35 | 3 de 3 | 3 | H9 | G05 CUMPLE |
| CU-36 | 3 de 3 | 5 | H9 | G05 CUMPLE |
| CU-37 | 3 de 3 | 3 | H9, H10 | G06 CUMPLE, G02 CUMPLE |
| CU-38 | 4 de 4 | 1 | H9 | G07 CUMPLE |
| CU-39 | 3 de 3 | 2 | H10, H12 | G01 CUMPLE |
| CU-40 | 4 de 4 | 4 | H10 | G01 CUMPLE, G08 CUMPLE, H02 CUMPLE |
| CU-41 | 1 de 1 | 1 | H10 | G02 CUMPLE |
| CU-42 | 4 de 4 | 2 | H10, H11 | G02 CUMPLE, G03 CUMPLE |
| CU-43 | 6 de 6 | 4 | H11 | G09 CUMPLE, H07 CUMPLE |
| CU-44 | 3 de 3 | 5 | H11 | H08 CUMPLE |
| CU-45 | 1 de 1 | 1 | H11 | G04 CUMPLE, H10 CUMPLE |
| CU-46 | 3 de 3 | 1 | H11 | H02 CUMPLE, H09 CUMPLE, B03 CUMPLE |
| CU-47 | 5 de 5 | 1 | H12 | G10 CUMPLE |
| CU-48 | 5 de 5 | 3 | H2, H11 | F01 CUMPLE, F02 CUMPLE, F06 CUMPLE, F07 CUMPLE |

## Casos automaticos: esperado contra obtenido

| Caso | Grupo | Esperado | Obtenido | Pasos | Veredicto |
|---|---|---|---|---|---|
| A01 | Alta y configuracion | Encargo creado con DI, IL, IM y CbC (notifica) y 4 programaciones; DV erroneo bloqueado. | ENC-25-011: DI,IL,IM,CBC - 4 programaciones - vence 09/09/2026 | 13 | CUMPLE |
| A02 | Alta y configuracion | El asistente se detiene en el paso 3 con el aviso RN-PT-01. | Paso actual: 3 - bloqueo visible: true | 7 | CUMPLE |
| A03 | Alta y configuracion | Metodologia no aprueba; la socia aprueba y el ano queda Aprobado. | AG 2026: Aprobado por Sofia Socia | 6 | CUMPLE |
| A04 | Alta y configuracion | En autogestion la grilla muestra 3 encargos (EMPRESA DEMO y dos entidades del grupo). | Modo propia - 3 encargos visibles | 5 | CUMPLE |
| A05 | Grilla | Quedan solo los encargos en rojo o amarillo agrupados por etapa; la fila marcada conserva su color. | 2 encargos (ENC-25-003 amarillo, ENC-25-004 rojo) | 6 | CUMPLE |
| B01 | Sujecion y obligaciones | Pasa a estar obligada a DI por ET 260-7, aunque no supere 100.000 / 61.000 UVT. | DI: true - Operaciones con jurisdiccion no cooperante | 6 | CUMPLE |
| B02 | Sujecion y obligaciones | El tipo 42 pasa de "Solo se declara" a "Documenta en IL" (50.202 UVT > 45.000). | Tipo 42: 50.202 UVT - documenta | 5 | CUMPLE |
| B03 | Sujecion y obligaciones | NIT terminado en 4 vence el 14/09/2026; en 1 el 09/09/2026; en 0 el 22/09/2026; CbC el 15/12/2026. | digito 4: 14/09/2026 - 1: 09/09/2026 - 0: 22/09/2026 - CbC: 15/12/2026 | 4 | CUMPLE |
| B04 | Sujecion y obligaciones | CbC en modo Presenta (no solo notifica) e IM obligatorio. | CbC: Presenta - IM: true | 3 | CUMPLE |
| C01 | Formularios del cliente | F1 queda Enviado con la declaracion de veracidad; el organigrama recibe RI-nn y huella; el DV erroneo se senalo en vivo. | F1: Enviado | 8 | CUMPLE |
| C02 | Formularios del cliente | F2 Devuelto con la observacion visible para el cliente. | F2: Devuelto - Falta el contrato del prestamo con Grupo Demo Holdings | 6 | CUMPLE |
| C03 | Formularios del cliente | El campo se marca en rojo y no deja enviar; con 6,8 se envia. | F2: Enviado - tasa 6,8 | 7 | CUMPLE |
| C04 | Formularios del cliente | Con los 4 aceptados el encargo pasa a Validacion (C-ARR); la socia aprueba la compuerta y pasa a Analisis. | C-ARR OK - etapa Analisis | 7 | CUMPLE |
| C05 | Formularios del cliente | Sin fecha de vencimiento se bloquea; con fecha se envia la invitacion (simulada). | Invitado externo auditor@externo.test hasta 2026-09-30 | 5 | CUMPLE |
| D01 | Matriz de operaciones | Aparece la alerta RN-PT-51 en la celda de tasa; corregida a 7,2 desaparece. | Sin alertas de escala | 5 | CUMPLE |
| D02 | Matriz de operaciones | El paquete 1125 no se genera; con el Tax ID se genera (simulado). | Paquete 1125 generado (simulado): 5 registros y totales 27-33 | 5 | CUMPLE |
| E01 | Analisis economico | Q1 4,30 - mediana 7,15 - Q3 9,45; fuera del rango: ajuste a la mediana (casilla 86). | Q1 4,30 - Med 7,15 - Q3 9,45 | 4 | CUMPLE |
| E02 | Analisis economico | Con 9 valores la mediana pasa a 6,80 y el motivo queda en la bitacora. | 9 comparables - mediana 6,80 | 4 | CUMPLE |
| E03 | Analisis economico | Con la justificacion C-EXT pasa; un comparable sin fuente la vuelve a bloquear (RN-PT-65). | C-EXT: Comparables sin fuente o fecha (RN-PT-65) | 6 | CUMPLE |
| F01 | Programador y tablero | Se crean tareas nuevas en el tablero y las programaciones pasan a Disparada. | 5 flujo(s) disparado(s): FLW-PT-DI ENC-25-004, FLW-PT-DI ENC-25-006, FLW-PT-DI ENC-25-007, FLW-PT-DI ENC-25-009, FLW-PT-DI ENC-25-010 | 5 | CUMPLE |
| F02 | Programador y tablero | Nueva fecha de disparo; al disparar se crea la tarea CbC. | Dias antes 150 - Disparada - tarea T-PT-0021 | 4 | CUMPLE |
| F03 | Programador y tablero | Movimiento rechazado con el motivo (RN-PT-40 / C-ARR) y registrado en la bitacora. | Columna Insumos del cliente - Intento bloqueado de mover T-PT-0002 a Analisis: El cliente no ha enviado F1, F3, F4 (RN-PT-40) | 3 | CUMPLE |
| F04 | Programador y tablero | Tarjeta nueva en el tablero PRY-0071; la tarea muestra el flujo FLW-PT-CBC con la etapa actual y el formulario F1 (FORX-201) del constructor. | T-PT-0021 en PRY-0071 - formularios vinculados: FORX-201 - En diligenciamiento | 5 | CUMPLE |
| F05 | Programador y tablero | El sistema rechaza el cambio con el motivo de la compuerta (RN-PT-40 / C-ARR), la tarjeta no se mueve y queda en la bitacora. | Columna Insumos del cliente - Intento bloqueado de mover T-PT-0002 a Analisis: El cliente no ha enviado F1, F3, F4 (RN-PT-40) | 3 | CUMPLE |
| F06 | Programador y tablero | El panel Detalle de actividad muestra tipo Aprobacion (gateway), cargo T-SOC y las dos reglas de salida: Aprobado hacia el analisis y Devuelto hacia Solicitar insumos. | Nodo: Validar insumos (compuerta C-ARR) - salidas Aprobado / Devuelto | 4 | CUMPLE |
| F07 | Programador y tablero | El campo es condicional (visible si hay prestamos) y valida el rango de la tasa (RN-PT-51). | Tasa pactada: visible si hay prestamos con vinculados - validacion RN-PT-51 (alerta si es mayor que 100 o menor que 0,001) | 5 | CUMPLE |
| G01 | Calidad y emision | Sin RI-nn se rechaza (RN-PT-91); con RI-07 se guarda y el semaforo pasa a rojo (RN-PT-92). | Semaforo rojo - 2 hallazgos | 5 | CUMPLE |
| G02 | Calidad y emision | Documentador rechazado; socia bloqueada por el hallazgo; Diego corrige la DI y verifica (Candidato); Calidad cierra con evidencia; con el F-C3 guardado la socia aprueba. | Aprobado por: Sofia Socia - etapa Aprobacion (C-EMI) | 10 | CUMPLE |
| G03 | Calidad y emision | DI, IL e IM Presentadas y CbC Notificada con acuse simulado; tareas en Presentado. | DI Presentada - Acuse DIAN 91175478 (simulado) | 5 | CUMPLE |
| G04 | Calidad y emision | La bitacora marca EXTEMPORANEA y la calculadora B1 muestra la exposicion con su tope y fuente. | Exposicion $ 1.505.000 (sin tope) | 5 | CUMPLE |
| H01 | Roles y portal | 1 encargo visible, 3 pestanas, sin compuertas; no puede crear encargos (RN-PT-95). | 1 encargo - 3 pestanas - 0 compuertas visibles | 5 | CUMPLE |
| H02 | Roles y portal | Solo queda SERVICIOS PRUEBA (hallazgo A abierto). | ENC-25-004 SERVICIOS PRUEBA LTDA | 4 | CUMPLE |
| A06 | Alta y configuracion | Encargo en Borrador, sin flujos disparados, con el arbol de la biblioteca vigente (provisional) y la lista de insumos que pide. | ENC-25-011 en Borrador - 11 secciones Pendientes - 0 tareas | 4 | CUMPLE |
| A07 | Alta y configuracion | Biblioteca anclada (RN-PT-04), aviso al cliente sin cifras ni vinculados (RN-PT-96) y los flujos vencidos en el tablero. | Biblioteca v3 - 3 tarjeta(s) - aviso sin cifras: true | 5 | CUMPLE |
| A08 | Alta y configuracion | Los encargos activos siguen con la v3 (sin 2.9); el encargo nuevo trae el 2.9 (RN-PT-04). | Biblioteca v4 - activo con 2.9: false - nuevo con 2.9: true | 6 | CUMPLE |
| A09 | Alta y configuracion | Festivo de otro ano, festivo en fin de semana y JNC repetida se rechazan; metodologia no aprueba; la socia aprueba y el AG 2026 usa el festivo (el vencimiento se corre un dia habil), la JNC nueva y la tarifa nueva; el AG 2025 aprobado no cambia. | AG 2026 Aprobado por Sofia Socia - 3 cambios - vencimiento digito 1: 09/09/2027 -> 10/09/2027 - JNC nueva solo en 2026: true - tarifa B1/mes 0,12 % | 11 | CUMPLE |
| C06 | Formularios del cliente | El campo queda como Brecha declarada, cuenta para enviar y la socia la ve al aprobar C-ARR. | F2 Enviado - brecha: La compania no tiene contratos escritos con este vinculado | 5 | CUMPLE |
| C07 | Formularios del cliente | La observacion pasa Abierta, Respondida y Cerrada; el F2 queda Aceptado solo despues de cerrarla. | Antes de cerrar: Enviado - ahora Aceptado - observacion Cerrada | 8 | CUMPLE |
| C08 | Formularios del cliente | Antes de guardar ve vinculados, operaciones, totales y alertas; al confirmar queda en el expediente con RI-nn. | plantilla-F2-ENC-25-001-diligenciada.xlsx - RI-03 - 4 vinculados | 5 | CUMPLE |
| C09 | Formularios del cliente | Cada archivo recibe RI-nn y huella; el Excel muestra las alertas RN-PT-44. | RI-03 60 MB - RI-04 con 2 alertas | 5 | CUMPLE |
| C10 | Formularios del cliente | Bloqueada (RN-PT-40); el gerente no puede aceptar un F4 vacio; tras completarlo, la socia aprueba y el encargo pasa a Analisis. | Primer intento: nadie - C-ARR por Sofia Socia - etapa Analisis | 7 | CUMPLE |
| D03 | Matriz de operaciones | V1 senala la Hoja Operaciones, celda D3, con boton Ir; V3 compara el F2 con la matriz. | V1 D3 - RN-PT-31 C4 - V2 Total egresos - V3 F2 numero de vinculados | 3 | CUMPLE |
| D04 | Matriz de operaciones | Totales 27 a 33 cuadrados (R1125-14); XML con el nombre Dmuisca, marcado SIMULACION y "no se presenta". | Dmuisca_010112513202600000001.xml - casilla 27 = 3 - casilla 29 = $ 6.300.000.000 | 5 | CUMPLE |
| E04 | Analisis economico | Dos bloqueos (RN-PT-61); con los motivos tipo revisados se guarda y C-EXT pasa a verde. | Bloqueos previos: true - descartes PC,PR,CA,PU - C-EXT verde | 6 | CUMPLE |
| E05 | Analisis economico | El calculo del ajuste dice que el valor va a la casilla 86 (R1125-10). | Este ajuste va a la casilla 86 del formato 1125 (atributo ajuste; regla R1125-10)
Casilla 86 | 3 | CUMPLE |
| E06 | Analisis economico | RN-PT-81: las secciones que usan el rango y el paquete DI pasan a Desactualizado. | RE, 3.10, 4: Desactualizado, Desactualizado, Desactualizado - paquete Desactualizado | 4 | CUMPLE |
| G05 | Documento | RN-PT-85 bloquea sin insumo; RN-PT-82 bloquea aprobar con marca; con la fuente se aprueba y el avance sube por peso. | RE sin F-C3: Pendiente - 2.2 Aprobado - avance 8 % | 8 | CUMPLE |
| G06 | Documento | RN-PT-87: reporte de cotejo en el expediente, hallazgo A automatico, semaforo rojo y el documento no pasa a Candidato. | Cotejo AL-DI automatico: fila 2 metodo: la DI dice CA y el informe TU (RI-08) - Listo para verificar | 4 | CUMPLE |
| G07 | Documento | Aprobar el 2.5 sube el avance a 100 %; la verificacion y C-EMI se bloquean por el residuo (RN-PT-88); quitado, el documento pasa a Candidato. | C-EMI decia: 1 residuo(s) en el documento (RN-PT-88) - ahora Candidato | 5 | CUMPLE |
| G08 | Calidad y emision | Gerente rechazado; sin evidencia no cierra; con evidencia queda Cerrado y el semaforo pasa a verde; un hallazgo C no lo cambia. | Antes amarillo - cerrado por Carla Calidad - ahora verde | 6 | CUMPLE |
| G09 | Calidad y emision | Version 1 publicada con SHA-256 por archivo; un segundo intento no la sobrescribe. | v1 - 4 archivos - SHA-256 735d5162b044 | 5 | CUMPLE |
| G10 | Calidad y emision | La Biblioteca alerta 3 encargos y propone el cambio; metodologia lo acepta y sube la version. | Biblioteca v4 - 3 encargos | 5 | CUMPLE |
| H03 | Roles y portal | Codigo errado rechazado; con el correcto y la autorizacion (Ley 1581 de 2012) ve "Que me falta". | Antes: Invitado - ahora Activo | 6 | CUMPLE |
| H04 | Roles y portal | El portal muestra Invitacion vencida; la firma ve el estado y puede reenviarla. | Invitacion del 2026-07-20 | 3 | CUMPLE |
| H05 | Roles y portal | Sin fecha de vencimiento se rechaza (RN-PT-98); con fecha queda invitado con la seccion F2. | Tomas Tesoreria - Invitado externo - F2 - hasta 2026-09-30 | 4 | CUMPLE |
| H06 | Roles y portal | F1 y F4 aparecen como asignados a otro usuario; la URL ajena da 403 y queda en la bitacora de ese encargo. | Acceso denegado (403) a RI-02 para Paula Colaboradora (el archivo pertenece a otro cliente) desde IP 192.0.2.15 (simulada) | 4 | CUMPLE |
| H07 | Roles y portal | Cada descarga queda en la bitacora; a los 16 minutos el enlace vencio y hay que generar otro (RN-PT-97). | 2 descargas y 1 intento con enlace vencido en la bitacora | 5 | CUMPLE |
| H08 | Roles y portal | Un numero corto se rechaza; con todos los acuses el encargo pasa a Presentado. | Primer intento: Pendiente - etapa Presentado - DI Acuse DIAN 91000001234 (cargado por Tatiana Cliente) | 4 | CUMPLE |
| H09 | Roles y portal | Barras por etapa, vencimientos de 6 semanas por semana y encargos en rojo por holgura negativa. | Rojos antes: 1 - con holgura negativa: ENC-25-001, ENC-25-007, ENC-25-010 | 4 | CUMPLE |
| H10 | Roles y portal | La fecha de presentacion se cuenta en dias habiles y la exposicion sale con su fuente. | Se presenta el 28/09/2026 - $ 3.010.000 | 3 | CUMPLE |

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
| E1 | CU-01 | Decidido por el usuario | Festivos, lista JNC y tarifas de sancion se editan por ano en Parametros, con su fuente, y los aprueba la socia (caso A09). |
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

Lo resuelto en la maqueta sigue la ficha 17 del vault; E1, E14 y E18 los decidio el usuario.
