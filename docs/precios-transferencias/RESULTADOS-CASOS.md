# Resultados de los casos - Modulo Precios de Transferencia (Capa 12)

> Variante "sin aplicacion" del metodo de manuales simulados: no hay PASA / FALLA. **MAQUETA** = el caso se recorre
> completo en la maqueta; **AMPLIADA** = se agrego un control a la maqueta para cubrirlo; **SOLO TEXTO** = se describe
> pero no se simula. Corrida del 12 dic 2026 sobre `maqueta/` (datos ficticios).

**Totales: 33 MAQUETA / 1 AMPLIADA / 14 SOLO TEXTO** (de 48 casos). Simulador automatico de la maqueta: 28 de 28 cumplen.

| CU | Caso | Estado | Capturas | Nota |
|---|---|---|---|---|
| CU-01 | Cargar los parametros del ano con su fuente | MAQUETA | h1-01 | Los festivos, la lista de jurisdicciones no cooperantes y las tarifas de sancion estan fijos en la maqueta; no se editan desde esta pantalla (E1). |
| CU-02 | Aprobar los parametros del ano | MAQUETA | h1-02, h1-05, h1-06 |  |
| CU-03 | Bloqueo por ano sin parametros aprobados (RN-PT-01) | MAQUETA | h1-03, h1-04 |  |
| CU-04 | Calcular la sujecion de una entidad | MAQUETA | h2-06, h2-07, h2-08 |  |
| CU-05 | Calcular el vencimiento por ultimo digito del NIT | MAQUETA | h1-07 |  |
| CU-06 | Registrar el cliente con NIT y DV validado | MAQUETA | h2-02, h2-03, h2-04 | El grupo (matriz ultima y directa) lo diligencia el cliente en el F1; el asistente no lo pide. |
| CU-07 | Registrar vinculados del exterior, uno en jurisdiccion no cooperante | MAQUETA | h2-05 |  |
| CU-08 | Crear el encargo | MAQUETA | h2-01, h2-09, h2-10 | El arbol de nodos del documento se vera en la ola 5; la maqueta no lo crea (E13). |
| CU-09 | Activar el encargo y avisar al cliente | SOLO TEXTO | - | En la maqueta el encargo queda activo al crearse y el cliente se entera por su portal. Falta decidir si la activacion es un paso aparte del socio y que dice el aviso (E2). |
| CU-10 | Primer ingreso del cliente: que le falta | MAQUETA | h3-01 | La invitacion con vigencia de 72 horas, el doble factor (MFA) y la autorizacion de tratamiento de datos no se simulan (E3). |
| CU-11 | Invitar a un colaborador externo con vencimiento | MAQUETA | h4-09, h4-10 | En la maqueta invita la firma. Que el administrador del cliente invite a sus colaboradores y les asigne secciones queda por construir (E4). |
| CU-12 | El cliente solo ve lo suyo | MAQUETA | h3-05 | Intentar abrir por URL un archivo de otro cliente es una prueba de seguridad que se hara en desarrollo; la maqueta no maneja archivos reales (E5). |
| CU-13 | Autogestion: la empresa se gestiona a si misma | MAQUETA | s04-mi-empresa |  |
| CU-14 | La grilla de encargos con todo su poder | MAQUETA | s03-grilla, h8-06 |  |
| CU-15 | Diligenciar el F1 y enviarlo | MAQUETA | h3-02, h3-03, h3-04 | El autoguardado y la declaracion de veracidad al enviar no estan en la maqueta (E6). |
| CU-16 | Descargar el F2 como plantilla, diligenciarlo fuera de linea y recargarlo | SOLO TEXTO | - | La maqueta solo simula adjuntar la matriz. Falta definir la plantilla Excel y el resumen previo a confirmar (E7). |
| CU-17 | Cargar estados financieros grandes y un Excel con residuos | SOLO TEXTO | - | Requiere carga real de archivos, antimalware, huella y detector de residuos; no se simula (E17). |
| CU-18 | Declarar una brecha (un anexo que no existe) | SOLO TEXTO | - | La maqueta no tiene el estado Brecha declarada ni su efecto en la compuerta C-ARR (E8). |
| CU-19 | Devolver un formulario con observacion | MAQUETA | h4-01, h4-02, h4-03 | La observacion es por formulario; por campo, como pide la ficha, queda por construir (E9). |
| CU-20 | Tasa con error de escala en el F2 (RN-PT-51) | MAQUETA | h4-04, h4-05 |  |
| CU-21 | El tablero no deja avanzar sin insumos completos | MAQUETA | h4-06 |  |
| CU-22 | Aceptar los formularios y pasar la compuerta C-ARR | MAQUETA | h4-07, h4-08 | En la ficha C-ARR la aprueba el socio; en la maqueta pasa sola al aceptar los cuatro formularios (E10). En la historia H4, el envio de F1, F3 y F4 por el cliente y la aceptacion de F1 a F3 ocurren entre el paso 6 y el 7 y no se muestran. |
| CU-23 | Matriz de operaciones con validaciones | MAQUETA | h5-01 | La validacion V3 y la referencia exacta a la celda del Excel quedan para desarrollo. |
| CU-24 | Detectar una tasa con error de escala en la matriz | MAQUETA | h5-02, h5-03 |  |
| CU-25 | Sujecion por tipo de operacion (prestamos por el principal) | MAQUETA | h5-04, h5-05 |  |
| CU-26 | Generar el paquete de soporte de la declaracion (formato 1125) | MAQUETA | h5-06, h5-07, h5-08 |  |
| CU-27 | Generar el XML del formato 1125 | SOLO TEXTO | - | Depende de la decision D-PT-03 (E14). El paquete del CU-26 solo muestra el nombre que tendria el archivo (Dmuisca_..._1125_2025.xml) y el numero de registros: no se genera ningun XML. |
| CU-28 | Justificar el metodo (F-C3) | MAQUETA | h6-05 | El descarte explicito de los demas metodos y el resto del F-C3 quedan para desarrollo. |
| CU-29 | Comparables con fuente y fecha; rechazar con motivo | MAQUETA | h6-01, h6-03, h6-06 |  |
| CU-30 | Calcular el rango intercuartil paso a paso | MAQUETA | h6-02 |  |
| CU-31 | Parte analizada fuera del rango: ajuste a la mediana | MAQUETA | h6-04 |  |
| CU-32 | Cambio en el rango: entregables desactualizados | SOLO TEXTO | - | La maqueta recalcula el rango y el ajuste, pero no tiene entregables que marcar como desactualizados (E15). |
| CU-33 | Crear un subtitulo nuevo en la biblioteca metodologica | SOLO TEXTO | - | La biblioteca metodologica y la construccion del documento (ola 5) no estan en la maqueta (E13). |
| CU-34 | Abrir un nodo del documento con su protocolo e insumos | SOLO TEXTO | - | La biblioteca metodologica y la construccion del documento (ola 5) no estan en la maqueta (E13). |
| CU-35 | Generar un borrador del nodo con IA (simulado) | SOLO TEXTO | - | La biblioteca metodologica y la construccion del documento (ola 5) no estan en la maqueta (E13). |
| CU-36 | Aceptar el borrador y aprobar el nodo | SOLO TEXTO | - | La biblioteca metodologica y la construccion del documento (ola 5) no estan en la maqueta (E13). |
| CU-37 | Verificacion cruzada y cotejo informe local contra declaracion | SOLO TEXTO | - | La biblioteca metodologica y la construccion del documento (ola 5) no estan en la maqueta (E13). |
| CU-38 | Detector de residuos en el texto | SOLO TEXTO | - | La biblioteca metodologica y la construccion del documento (ola 5) no estan en la maqueta (E13). |
| CU-39 | Registrar un hallazgo: sin evidencia RI-nn no se guarda | MAQUETA | h7-01, h7-02, h7-03 |  |
| CU-40 | Hallazgos y semaforo del encargo | MAQUETA | h7-04 |  |
| CU-41 | El documentador no puede aprobar la emision | MAQUETA | h7-05 |  |
| CU-42 | El socio aprueba la emision (C-EMI) | MAQUETA | h7-06, h7-07, h7-08 | El hallazgo que bloquea es uno que SERVICIOS PRUEBA ya tenia abierto, no el registrado en el CU-39. En la maqueta lo cierra la socia; quien puede cerrar un hallazgo esta por decidir (E18). La version publicada inmutable con huella SHA-256 no se simula (E11). |
| CU-43 | El cliente descarga los productos | SOLO TEXTO | - | La maqueta no publica archivos ni genera enlaces de descarga (E11). |
| CU-44 | Estado por obligacion y acuses | MAQUETA | h8-01, h8-02 | En la ficha los acuses los carga el cliente; en la maqueta los registra la firma (E12). |
| CU-45 | Calcular la exposicion por presentar tarde | MAQUETA | h8-05 |  |
| CU-46 | Cartera: semaforos y vencimientos | MAQUETA | h8-06 |  |
| CU-47 | Bitacora de mejora continua | SOLO TEXTO | - | No esta en la maqueta (E16). |
| CU-48 | Programar los flujos y dejarlos correr | AMPLIADA | s05-programacion, h8-03, h8-04 | Para este caso se agrego a la maqueta el boton Correr worker en el Programador (AMPLIADA). |

## Ampliaciones hechas a la maqueta

- CU-48: boton **Correr worker +10 dias (simulado)** en el Programador (`ACT.workerRun`), para ver en pantalla el disparo de flujos.

## Vacios por decidir (E#)

| Codigo | Casos | Pregunta o pendiente |
|---|---|---|
| E1 | CU-01 | Festivos, lista JNC y tarifas de sancion: se editan por ano en Parametros, con fuente y aprobacion del socio? |
| E2 | CU-09 | La activacion del encargo es un paso aparte del socio? Que dice el aviso al cliente (sin datos confidenciales)? |
| E3 | CU-10 | Invitacion de 72 h, MFA y autorizacion de datos del primer ingreso: se disenan con el nucleo de identidad de ECOREX. |
| E4 | CU-11 | El administrador del cliente invita a sus colaboradores y les asigna secciones de los formularios. |
| E5 | CU-12 | Prueba de seguridad: abrir por URL un archivo de otro cliente debe negar el acceso y dejar evento. |
| E6 | CU-15 | Autoguardado y declaracion de veracidad al enviar un formulario. |
| E7 | CU-16 | Plantilla Excel del F2 para diligenciar fuera de linea y resumen de lo leido antes de confirmar. |
| E8 | CU-18 | Estado Brecha declarada (anexo que no existe) y como cuenta para C-ARR. |
| E9 | CU-19 | Observaciones por campo, con respuesta del cliente y cierre. |
| E10 | CU-22 | C-ARR la aprueba el socio (ficha) o pasa sola al aceptar los cuatro formularios (maqueta)? |
| E11 | CU-42, CU-43 | Version publicada inmutable con SHA-256 y descarga con enlace de 15 minutos. |
| E12 | CU-44 | Quien carga los acuses de presentacion: el cliente (ficha) o la firma (maqueta)? |
| E13 | CU-08, CU-33 a CU-38 | Biblioteca metodologica, arbol de nodos, borradores con IA, cotejo y detector de residuos (ola 5). |
| E14 | CU-27 | XML del formato 1125: depende de la decision D-PT-03. |
| E15 | CU-32 | Desactualizacion en cascada de capitulos y paquete al cambiar el rango. |
| E16 | CU-47 | Bitacora de mejora continua con alertas por hallazgos repetidos. |
| E18 | CU-42 | Quien puede cerrar un hallazgo: calidad (T-QA), el socio o ambos? Se exige evidencia de la correccion? |
| E17 | CU-17 | Carga de archivos grandes con antimalware, huella SHA-256 y detector de residuos en Excel. |

Ninguna brecha se cerro por iniciativa propia: cada E# se pregunta al usuario o pasa a desarrollo.
