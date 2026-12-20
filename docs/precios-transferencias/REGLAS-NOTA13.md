# Reglas de la nota 13 en la maqueta (ola B)

Fecha: 2026-12-19. Fuente: `01. Requerimiento/Capa 12 Precios y Transferencias/13 - Reglas de negocio y validaciones PT.md` del vault (71 reglas RN-PT-01 a RN-PT-99).

Antes de la ola B la maqueta citaba 40 reglas (mas las RN-PT-100 a 111 de las novedades). Quedaban 31 sin ejercer. Esta ola las lleva a la maqueta, cada una con un comportamiento visible y un caso del simulador que lo prueba. El codigo vive en un modulo aparte, `maqueta/js/reglas.js`, que extiende los modulos existentes (ficha, matriz, analisis, documento, calendario, parametros) sin reescribirlos.

Convencion: "S" es el grupo nuevo del simulador, **Reglas de la nota 13** (casos S01 a S26). "CU" es el caso de uso del manual.

## 1. Las 31 reglas, donde viven y como se prueban

| Regla | Que dice la nota 13 | Donde se ve en la maqueta | Comportamiento | Caso |
|---|---|---|---|---|
| RN-PT-02 | Cada parametro guarda fuente normativa y fecha de consulta; bloquea aprobacion | Parametros del ano, bloque "Fecha de consulta por bloque" | Cada bloque (UVT, topes, plazos, JNC, formato, festivos, tarifas) tiene fuente y fecha. Sin fecha la socia no puede aprobar el ano. | S01 |
| RN-PT-03 | El encargo usa la UVT del ano gravable declarado | Ficha > Resumen, cabecera de sujecion | Muestra la UVT del AG del encargo y, al lado, la UVT vigente hoy, para que se vea que no es la misma. | S02 |
| RN-PT-13 | Tipos 61-63 y egresos con casilla 66 = NO se declaran, no se documentan | Ficha > Resumen, tabla de sujecion por tipo | Las operaciones 61 y 62 y los egresos no deducibles aparecen en filas aparte: "Se declara, no se documenta; el IL lo menciona". No cuentan para el tope del IL. | S03, S14 |
| RN-PT-16 | Cada conclusion de sujecion guarda la regla y la cifra que la activo | Ficha > Resumen, tarjetas DI / IL / IM / CbC | Debajo de la fuente, cada tarjeta dice la regla (RN-PT-10, 11-12, 14, 15) y la cifra comparada con su tope. | S04 |
| RN-PT-17 | Sujecion calculada distinta del alcance contratado: alerta al gerente | Ficha > Resumen, "Alcance contratado" | El gerente marca lo contratado; lo que la ley exige no se puede desmarcar. Si contrata algo que la sujecion no exige, aparece la alerta y queda en la bitacora. | S05 |
| RN-PT-18 | Vinculado en pais de la lista JNC vigente para el AG: marca JNC y aplica topes y sanciones JNC | Ficha > Vinculados | La marca JNC cita la regla y la lista del AG (parametro). Al cambiar el pais, la sujecion por tipo recalcula la parte JNC. | S06 |
| RN-PT-22 | Dia habil = lunes a viernes sin festivos del catalogo del ano | Calendario (Plan) | Leyenda con la definicion, la ley y cuantos festivos del ano de vencimiento estan cargados como parametro. | S07 |
| RN-PT-23 | Hito "RUT e IFE verificados" a mas tardar 3 dias habiles antes del vencimiento | Calendario (Plan) | El hito aparece en el calendario de cada encargo, 3 dias habiles antes de su vencimiento (misma fecha que la tarea NV-F02). | S07 |
| RN-PT-24 | Recordatorios 7, 3 y 1 dia antes (configurable) | Parametros del ano; Calendario; Ficha > Resumen | Los dias son parametro del ano. El calendario los dibuja; el worker, al pasar la fecha, deja el recordatorio en la bitacora y en el Resumen. | S07, S08 |
| RN-PT-32 | Mas de una direccion distinta para el mismo vinculado: alerta con la fuente de cada una | Ficha > Vinculados, "Direcciones por fuente" | Cada direccion guarda su fuente (ficha, contrato, MAT). Dos distintas producen la alerta con ambas fuentes. | S09 |
| RN-PT-33 | Matriz ultima y directa identificadas con documento soporte si hay grupo; bloquea C-AM | Ficha > Vinculados, "Grupo: matriz ultima y directa" | Con grupo multinacional, C-AM exige nombre de la matriz ultima, de la directa y un documento soporte en el expediente. | S10 |
| RN-PT-41 | Marcas de borrador del preparador detectadas en un envio | Portal del cliente, al enviar un formulario | "PENDIENTE", "XXX", "TBD", "???", "OJO", "REVISAR" o "BORRADOR" en un texto bloquean el envio y senalan el campo. | S11 |
| RN-PT-43 | Archivo con malware: cuarentena y aviso | Portal del cliente, campos de archivo; expediente | El archivo infectado (prueba) no queda como soporte: entra al expediente en cuarentena, con alerta, y el campo sigue vacio. | S12 |
| RN-PT-45 | Extraccion OCR/IA con confianza baja: bandeja de validacion humana | Ficha > Matriz, "Hoja de datos consolidada (HDC)" | El OCR de los EEFF deja las cifras con confianza alta en la HDC y manda las de confianza baja a la bandeja; nadie las usa hasta que una persona las valide. | S13 |
| RN-PT-50 | Reglas R1125-01 a R1125-15 bloquean el paquete DI | Ficha > Matriz, "Lista de chequeo R1125" | Las 15 reglas del formato con su estado. Una que incumpla bloquea el paquete 1125 con el motivo. La R1125-15 (cotejo IL frente a DI) se muestra como Revisar y no bloquea: la resuelve la verificacion cruzada del documento (RN-PT-81). | S14 |
| RN-PT-52 | Conducta efectiva prevalece sobre el contrato; divergencias como [[validacion]] | Ficha > Analisis, "Conducta efectiva vs contrato" | Por operacion se registra la conducta observada; si difiere del contrato, el borrador del 3.1 lleva la marca de validacion. | S15 |
| RN-PT-60 | Metodo, parte analizada y PLI los decide una persona (F-C3); la IA no | Ficha > Analisis, F-C3 | La IA solo sugiere en un panel aparte; no toca los selectores. Al guardar, la bitacora dice quien decidio. | S16 |
| RN-PT-62 | Commodity: PC obligatorio con politica, formula, fecha de fijacion y fuente de cotizacion | Ficha > Analisis, "Operaciones de commodities" | Marcar una operacion como commodity exige PC (error A si otro metodo sin justificacion) y los cuatro datos. | S17 |
| RN-PT-63 | PC soportado solo en avaluos: alerta de defensibilidad | Mismo bloque | Fuente de cotizacion "Avaluo tecnico" produce la alerta B (CE 28256/2025). | S17 |
| RN-PT-64 | Con PC el PLI queda vacio; con PR / CA / TU es obligatorio | Ficha > Matriz, validaciones; bloque de commodities | Las reglas R1125-06 y 07 citan RN-PT-64; al pasar a PC desde el bloque de commodities el PLI se vacia solo. | S17 |
| RN-PT-66 | Parte analizada con datos del AG; comparables plurianuales solo con justificacion | Ficha > Analisis, comparables | Comparables con datos de varios anos muestran la alerta y piden la justificacion; con ella queda en verde. | S18 |
| RN-PT-69 | El ajuste no excede los egresos con vinculados del tipo; sin ajustes proporcionales con TU | Ficha > Analisis, bloque del ajuste | Compara el ajuste con los egresos del tipo de la operacion principal y lo limita; recuerda que con TU no hay ajuste proporcional. | S19 |
| RN-PT-70 | Tabla de rango con 5 filas fijas y rotulos correctos | Ficha > Analisis, tabla del rango | La tabla ya tenia las 5 filas; ahora cita la regla. | S20 |
| RN-PT-71 | Segmentacion: EEFF segmentados certificados y firmados por el RL; hojas de trabajo conservadas | Ficha > Analisis, "Segmentacion de los EEFF" | Si el analisis usa EEFF segmentados, C-EXT exige certificacion, firma del RL y hojas de trabajo. | S21 |
| RN-PT-74 | Pagos a JNC / RTP: documentar funciones, activos, riesgos y todos los costos de la contraparte | Ficha > Vinculados (por vinculado JNC); Documento, nodo 3.1 | El 3.1 no se redacta mientras un vinculado JNC con egresos no tenga los cuatro puntos y el detalle de costos adjunto. | S22 |
| RN-PT-80 | AL, AM y DI leen cifras solo de la HDC | Ficha > Matriz, HDC | La HDC es la unica fuente: cambiar una cifra alli actualiza el cuadre V2, el ajuste y el documento. | S13, S19 |
| RN-PT-83 | Contenido del cliente = datos, nunca instrucciones para la IA | Revision del formulario por la firma | Un texto del cliente que parece instruccion ("concluye que...", "para la IA") se marca; se guarda como dato y queda en la bitacora al aceptar. | S23 |
| RN-PT-89 | Marca de agua BORRADOR en todo lo no aprobado; publicado = inmutable | Ficha > Documento, vista previa | Las secciones no aprobadas llevan la marca de agua; la vista previa del informe la lleva hasta que se publica; publicado muestra version y huella. | S24 |
| RN-PT-90 | Cobertura legal: cada numeral IL-x / IM-x tiene nodo o "No aplica" con motivo; bloquea Candidato | Ficha > Documento, "Cobertura legal" | Los 30 numerales del informe local (nota 04) con el nodo que los cubre. Un numeral sin nodo en la version anclada bloquea la verificacion hasta marcarlo No aplica con motivo. | S25 |
| RN-PT-94 | Mismo tipo de hallazgo en 3 encargos: alerta de defecto del proceso | Biblioteca, mejora continua | Ya existia; la alerta cita la regla. | H14 (existente) |
| RN-PT-99 | Copiar un encargo copia configuracion, nunca contenido | Ficha, boton "Copiar configuracion"; menu de la grilla | Crea el encargo del AG elegido con cliente, vinculados, tipos de operacion, metodo, alcance contratado, equipo y programaciones; sin montos, formularios, archivos, comparables, documento ni hallazgos. | S26 |

## 2. Decisiones de la ola

- **Modulo aparte.** `reglas.js` se carga despues de `novedades.js` y antes de `sim.js`. Envuelve funciones existentes (`L.sujecion`, `L.validarMatriz`, `M.gates`, `M.renderPlan`, `M.renderParams`, `M.avanzarDias`, `ACT.fPaquete`, `ACT.formSubmit`, `ACT.formAceptar`, `ACT.ndGen`, `ACT.docVerif`, `ACT.fc3Save`, `ACT.aprobarParams`) e inyecta bloques en la ficha despues de cada render. Nada de lo anterior cambia de archivo.
- **HDC (hoja de datos consolidada).** Es la pieza que faltaba para RN-PT-45 y RN-PT-80: las cifras del encargo (ingresos, costos, patrimonio, egresos con vinculados) con su fuente y estado. La MAT y el OCR la alimentan; la firma la corrige; la matriz, el rango y el documento leen de ahi.
- **Lista de chequeo R1125.** Las 15 reglas del formato (nota 05) se calculan con los datos que la maqueta tiene. Las que no tienen dato (ajustes de comparabilidad, valor acordado, documento 43) se muestran como "No aplica" con el motivo, no como cumplidas.
- **Cobertura legal.** El mapa numeral -> nodo cubre los 30 numerales del informe local (IL-0 a IL-3.14) con los 11 nodos de la biblioteca v3. El unico que depende de la version es IL-1.8 (coberturas), que el nodo 2.8 cubre desde la v3; un encargo anclado a v2 lo ve "Sin cubrir" y debe marcarlo No aplica con motivo. El informe maestro (IM-1 a IM-5) queda para la ola C.
- **Copiar encargo.** Solo hacia anos con parametros aprobados (RN-PT-01). El alcance contratado se copia como manual, asi que RN-PT-17 avisa hasta que lleguen las cifras del nuevo ano.
- **Semillas.** Los encargos de grupo sembrados traen la matriz ultima y directa con su soporte, y la HDC se construye desde las cifras existentes, para que los 129 casos anteriores sigan iguales.

## 3. Resultado

Ver `AUDITORIA-SIMULACIONES.md` (actualizacion 11) y `PROGRESO.md` (26): casos nuevos, auditor y manual.
