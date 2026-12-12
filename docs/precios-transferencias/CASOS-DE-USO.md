# Casos de uso - Modulo Precios de Transferencia (Capa 12)

> SIMULACION: modulo en diseno, no construido. Banco de casos del manual simulado (`manual/index.html`), tomado de la
> ficha `17 - Hand-off manual simulado Precios de Transferencia` del vault (olas 0 a 7) mas los casos propios de la maqueta.
> Datos ficticios. Los 28 casos automaticos del simulador de la maqueta estan en `CASOS-SIMULADOR-MAQUETA.md`.

## Actores

| Codigo | Lado | Que hace |
|---|---|---|
| T-MET | Firma | Prepara parametros del ano y catalogos |
| T-GER | Firma | Crea encargos, revisa y devuelve formularios, programa flujos |
| T-SOC | Firma | Aprueba parametros y emision (C-EMI); registra la presentacion |
| T-DOC | Firma | Matriz, vinculados, analisis economico, paquete 1125 |
| T-QA | Firma | Hallazgos con evidencia RI-nn y semaforo |
| C-ADM / C-COL | Cliente | Diligencian y envian formularios desde el portal |
| Sistema | - | Calcula sujecion, vencimientos, rango y sanciones; valida; dispara flujos; bitacora |

Perfiles: **Configuracion**, **Firma**, **Cliente**.

## A. Parametros del ano y sujecion (Ola 0)

| CU | Caso | Actor | Perfil | Resultado esperado | Ficha | Caso automatico |
|---|---|---|---|---|---|---|
| CU-01 | Cargar los parametros del ano con su fuente | Metodologia (T-MET) | Configuracion | el ano queda en Borrador con cada cifra y su fuente. | A01 | A03 |
| CU-02 | Aprobar los parametros del ano | Socio (T-SOC) | Configuracion | estado Aprobado, con quien y cuando; desde ahi se pueden crear encargos de ese ano. | A02 | A03 |
| CU-03 | Bloqueo por ano sin parametros aprobados (RN-PT-01) | Gerente (T-GER) | Firma | el asistente se detiene con el motivo; no se calcula nada con cifras en borrador. | A03 | A02 |
| CU-04 | Calcular la sujecion de una entidad | Sistema | Firma | obligaciones DI, IL por tipo, IM y pais por pais, cada una con la regla, la cifra que la activo y su fuente. | A04 | A01, B01, B04 |
| CU-05 | Calcular el vencimiento por ultimo digito del NIT | Sistema | Firma | NIT terminado en 4, AG 2025: 14/09/2026; pais por pais: 15/12/2026. | A05 | B03 |

## B. Clientes, encargos y portal (Ola 1)

| CU | Caso | Actor | Perfil | Resultado esperado | Ficha | Caso automatico |
|---|---|---|---|---|---|---|
| CU-06 | Registrar el cliente con NIT y DV validado | Gerente (T-GER) | Firma | cliente creado; un DV que no cumple el modulo 11 de la DIAN no deja seguir. | B01 | A01 |
| CU-07 | Registrar vinculados del exterior, uno en jurisdiccion no cooperante | Gerente (T-GER) | Firma | el vinculado en JNC queda marcado y cambia los topes que aplican. | B02 | A01, B01 |
| CU-08 | Crear el encargo | Gerente (T-GER) | Firma | encargo ENC-AA-NNN con obligaciones, vencimiento, semaforo y flujos programados. | B03 | A01 |
| CU-09 | Activar el encargo y avisar al cliente | Socio (T-SOC) | Firma | aviso al contacto del cliente sin datos confidenciales; tarjeta en el tablero. | B04 | - |
| CU-10 | Primer ingreso del cliente: que le falta | Administrador del cliente (C-ADM) | Cliente | el cliente ve cuantos formularios le faltan, el vencimiento y el avance. | B05 | C01, H01 |
| CU-11 | Invitar a un colaborador externo con vencimiento | Gerente (T-GER) | Firma | sin fecha de vencimiento la invitacion no se guarda; con fecha se envia (simulado). | B06 | C05 |
| CU-12 | El cliente solo ve lo suyo | Administrador del cliente (C-ADM) | Cliente | un encargo visible, tres pestanas, ninguna compuerta ni borrador de la firma. | B07 | H01 |
| CU-13 | Autogestion: la empresa se gestiona a si misma | Gerente (T-GER) | Firma | en modo Mi empresa solo se ven las entidades del propio grupo. | - | A04 |
| CU-14 | La grilla de encargos con todo su poder | Socio (T-SOC) | Firma | filtros guardados, agrupacion con subtotales, filas marcadas e indicadores que filtran. | - | A05, H02 |

## C. Formularios del cliente (Ola 2)

| CU | Caso | Actor | Perfil | Resultado esperado | Ficha | Caso automatico |
|---|---|---|---|---|---|---|
| CU-15 | Diligenciar el F1 y enviarlo | Administrador del cliente (C-ADM) | Cliente | F1 Enviado; los errores se senalan al escribir. | C01 | C01 |
| CU-16 | Descargar el F2 como plantilla, diligenciarlo fuera de linea y recargarlo | Colaborador del cliente (C-COL) | Cliente | resumen de lo leido antes de confirmar. | C02 | - |
| CU-17 | Cargar estados financieros grandes y un Excel con residuos | Colaborador del cliente (C-COL) | Cliente | evidencia RI-nn con huella SHA-256; alerta por hojas de otra empresa y vinculos externos. | C03 | - |
| CU-18 | Declarar una brecha (un anexo que no existe) | Administrador del cliente (C-ADM) | Cliente | estado Brecha declarada con motivo; cuenta para C-ARR. | C04 | - |
| CU-19 | Devolver un formulario con observacion | Gerente (T-GER) | Firma, Cliente | el formulario queda Devuelto y el cliente ve la observacion en su portal. | C05 | C02 |
| CU-20 | Tasa con error de escala en el F2 (RN-PT-51) | Administrador del cliente (C-ADM) | Cliente | el campo se marca y no deja enviar; con 6,8 se envia. | - | C03 |
| CU-21 | El tablero no deja avanzar sin insumos completos | Gerente (T-GER) | Firma | movimiento rechazado con el motivo (RN-PT-40) y registrado en la bitacora. | C06 | F03 |
| CU-22 | Aceptar los formularios y pasar la compuerta C-ARR | Gerente (T-GER) | Firma | C-ARR en verde y el encargo en Validacion. | C07 | C04 |

## D. Matriz de operaciones y declaracion informativa (Ola 3)

| CU | Caso | Actor | Perfil | Resultado esperado | Ficha | Caso automatico |
|---|---|---|---|---|---|---|
| CU-23 | Matriz de operaciones con validaciones | Documentador (T-DOC) | Firma | cada hallazgo con su regla: vinculado sin Tax ID, descuadre contra estados financieros. | D01 | D02 |
| CU-24 | Detectar una tasa con error de escala en la matriz | Sistema | Firma | alerta RN-PT-51 en la fila del prestamo; corregida, desaparece. | D02 | D01 |
| CU-25 | Sujecion por tipo de operacion (prestamos por el principal) | Sistema | Firma | los tipos a documentar en el informe local quedan marcados. | D03 | B02 |
| CU-26 | Generar el paquete de soporte de la declaracion (formato 1125) | Documentador (T-DOC) | Firma | con errores A en la matriz no se genera; sin errores se genera (simulado). | D04 | D02 |
| CU-27 | Generar el XML del formato 1125 | Gerente (T-GER) | Firma | archivo XML de ejemplo; nunca se presenta. | D05 | - |

## E. Analisis economico (Ola 4)

| CU | Caso | Actor | Perfil | Resultado esperado | Ficha | Caso automatico |
|---|---|---|---|---|---|---|
| CU-28 | Justificar el metodo (F-C3) | Documentador (T-DOC) | Firma | sin justificacion con los cuatro criterios C-EXT no pasa (RN-PT-61). | E01 | E03 |
| CU-29 | Comparables con fuente y fecha; rechazar con motivo | Documentador (T-DOC) | Firma | lista de aceptados y rechazados; un comparable sin fuente bloquea C-EXT (RN-PT-65). | E02 | E02, E03 |
| CU-30 | Calcular el rango intercuartil paso a paso | Sistema | Firma | Q1 4,30; mediana 7,15; Q3 9,45 (calculo literal del DUR, no el CUARTIL de Excel). | E03 | E01 |
| CU-31 | Parte analizada fuera del rango: ajuste a la mediana | Sistema | Firma | ajuste calculado hacia la mediana, para la casilla 86. | E04 | E01, E02 |
| CU-32 | Cambio en el rango: entregables desactualizados | Documentador (T-DOC) | Firma | capitulos 3 y 4, resumen y paquete DI quedan Desactualizados. | E05 | - |

## F. Biblioteca metodologica y documento (Ola 5)

| CU | Caso | Actor | Perfil | Resultado esperado | Ficha | Caso automatico |
|---|---|---|---|---|---|---|
| CU-33 | Crear un subtitulo nuevo en la biblioteca metodologica | Metodologia (T-MET) | Configuracion | aparece en encargos nuevos, no en los activos. | F01 | - |
| CU-34 | Abrir un nodo del documento con su protocolo e insumos | Documentador (T-DOC) | Firma | panel con protocolo, insumos, plantilla y normas. | F02 | - |
| CU-35 | Generar un borrador del nodo con IA (simulado) | Sistema | Firma | borrador con marca de validacion donde falta fuente. | F03 | - |
| CU-36 | Aceptar el borrador y aprobar el nodo | Documentador (T-DOC) | Firma | nodo Aprobado; el avance del documento sube por peso. | F04 | - |
| CU-37 | Verificacion cruzada y cotejo informe local contra declaracion | Sistema | Firma | hallazgo de severidad A si el metodo difiere. | F05 | - |
| CU-38 | Detector de residuos en el texto | Sistema | Firma | un codigo interno olvidado bloquea el paso a C-EMI. | F06 | - |

## G. Calidad y emision (Ola 6)

| CU | Caso | Actor | Perfil | Resultado esperado | Ficha | Caso automatico |
|---|---|---|---|---|---|---|
| CU-39 | Registrar un hallazgo: sin evidencia RI-nn no se guarda | Calidad (T-QA) | Firma | sin RI-nn se rechaza (RN-PT-91); con evidencia se guarda. | G01 | G01 |
| CU-40 | Hallazgos y semaforo del encargo | Sistema | Firma | un hallazgo A abierto pone el semaforo en rojo (RN-PT-92); al cerrarlo, vuelve. | G02 | G01, H02 |
| CU-41 | El documentador no puede aprobar la emision | Documentador (T-DOC) | Firma | bloqueado por segregacion: solo el socio aprueba C-EMI. | G03 | G02 |
| CU-42 | El socio aprueba la emision (C-EMI) | Socio (T-SOC) | Firma | con un hallazgo A abierto no se aprueba; cerrado y con el metodo justificado, si. | G04 | G02, G03 |
| CU-43 | El cliente descarga los productos | Administrador del cliente (C-ADM) | Cliente | enlace de 15 minutos; la descarga queda en la bitacora. | G05 | - |

## H. Presentacion, seguimiento y flujos programados (Ola 7)

| CU | Caso | Actor | Perfil | Resultado esperado | Ficha | Caso automatico |
|---|---|---|---|---|---|---|
| CU-44 | Estado por obligacion y acuses | Socio (T-SOC) | Firma | DI, IL e IM Presentadas y pais por pais Notificado, cada una con su acuse (simulado). | H01 | G03 |
| CU-45 | Calcular la exposicion por presentar tarde | Socio (T-SOC) | Firma | sancion con base, tarifa, tope que limito, reduccion y norma. | H02 | G04 |
| CU-46 | Cartera: semaforos y vencimientos | Socio (T-SOC) | Firma | el encargo en riesgo se encuentra con un clic. | H03 | H02, B03 |
| CU-47 | Bitacora de mejora continua | Sistema | Configuracion | el mismo hallazgo en tres encargos genera una alerta y una propuesta de cambio de plantilla. | H04 | - |
| CU-48 | Programar los flujos y dejarlos correr | Gerente (T-GER) | Firma | cada obligacion dispara su flujo N dias antes del vencimiento y crea la tarjeta en el tablero. | - | F01, F02 |

## Historias del simulador del manual

| Historia | Titulo | Perfil | Pasos |
|---|---|---|---|
| H1 | Nueva temporada: parametros del ano gravable | Configuracion | 7 |
| H2 | Encargo nuevo: de los datos del cliente a los flujos programados | Firma | 10 |
| H3 | Primer dia del cliente en el portal | Cliente | 5 |
| H4 | Insumos con problemas hasta pasar la compuerta C-ARR | Firma, Cliente | 10 |
| H5 | Matriz de operaciones y paquete del formato 1125 | Firma | 8 |
| H6 | Analisis economico: rango, ajuste y compuerta C-EXT | Firma | 6 |
| H7 | De la revision de calidad a la emision | Firma | 8 |
| H8 | Presentar, vigilar los flujos y medir la exposicion | Firma | 6 |
