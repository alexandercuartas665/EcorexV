# Casos de uso simulados - Modulo Precios de Transferencia (Capa 12)

> SIMULACION: modulo en diseno, no construido. Datos ficticios (FIRMA DEMO PT, EMPRESA DEMO S.A.S., NIT 999.000.0xx). Presentar ante la DIAN, correos, IA y publicaciones son simulados. Cifras legales con su fuente; las marcadas [Verificar] deben confirmarse con la norma vigente.

Maqueta: `maqueta/index.html` (abrir en el navegador; pestana **Simulador de casos**). Cada caso restaura el estado base, mueve la interfaz real con un cursor simulado y verifica el resultado esperado. Enlace directo a un caso: `index.html#caso=A01`.

Fecha simulada base: 15/07/2026 (AG 2025, UVT 2025 = 49.799). Resultado de la ultima corrida automatica: **108 de 108 cumplen**.

## Indice

| Caso | Grupo | Titulo | Actor | Resultado |
|---|---|---|---|---|
| A01 | Alta y configuracion | Crear un encargo para un cliente nuevo | T-GER | CUMPLE |
| A02 | Alta y configuracion | Bloqueo por parametros del ano sin aprobar (RN-PT-01) | T-GER | CUMPLE |
| A03 | Alta y configuracion | Aprobar parametros AG 2026 con segregacion | T-MET | CUMPLE |
| A04 | Alta y configuracion | Autogestion: la empresa se gestiona a si misma | T-GER | CUMPLE |
| A05 | Grilla | Todo el poder de la grilla: filtro guardado, agrupar, ordenar y marcar | T-SOC | CUMPLE |
| B01 | Sujecion y obligaciones | Una empresa pequena con operacion JNC queda obligada a declarar | T-MET | CUMPLE |
| B02 | Sujecion y obligaciones | El prestamo se mide por el principal, no por los intereses | T-DOC | CUMPLE |
| B03 | Sujecion y obligaciones | Vencimiento por ultimo digito del NIT | T-GER | CUMPLE |
| B04 | Sujecion y obligaciones | Matriz colombiana grande: presenta el informe pais por pais | T-MET | CUMPLE |
| C01 | Formularios del cliente | El cliente diligencia F1 y lo envia | C-ADM | CUMPLE |
| C02 | Formularios del cliente | La firma devuelve F2 con observacion | T-GER | CUMPLE |
| C03 | Formularios del cliente | Tasa del prestamo con error de escala x1.000 (RN-PT-51) | C-ADM | CUMPLE |
| C04 | Formularios del cliente | La firma acepta los 4 formularios: pasa la compuerta C-ARR | T-GER | CUMPLE |
| C05 | Formularios del cliente | Invitado externo sin vencimiento no se crea (RN-PT-98) | T-GER | CUMPLE |
| D01 | Matriz de operaciones | Importar Excel con tasa x1.000 y corregirla | T-DOC | CUMPLE |
| D02 | Matriz de operaciones | Vinculado sin Tax ID bloquea el paquete 1125 | T-DOC | CUMPLE |
| E01 | Analisis economico | Rango intercuartil literal y ajuste a la mediana | T-DOC | CUMPLE |
| E02 | Analisis economico | Rechazar un comparable con motivo recalcula el rango | T-DOC | CUMPLE |
| E03 | Analisis economico | Compuerta C-EXT: justificacion del metodo y fuente de comparables | T-DOC | CUMPLE |
| F01 | Programador y tablero | El worker dispara los flujos al llegar la fecha | T-GER | CUMPLE |
| F02 | Programador y tablero | Cambiar los dias antes, pausar y disparar ahora | T-GER | CUMPLE |
| F03 | Programador y tablero | El tablero bloquea avanzar sin compuerta | T-GER | CUMPLE |
| F04 | Programador y tablero | El flujo crea la tarea en el tablero del sistema y se abre con su flujo | T-GER | CUMPLE |
| F05 | Programador y tablero | El avance de la tarea respeta la compuerta del flujo | T-GER | CUMPLE |
| F06 | Programador y tablero | Disenador de flujos: la compuerta C-ARR sale por Aprobado o Devuelto | T-GER | CUMPLE |
| F07 | Programador y tablero | Constructor de formularios: el F2 trae la regla de la tasa | T-GER | CUMPLE |
| G01 | Calidad y emision | Hallazgo sin RI-nn no se guarda; con RI pone el semaforo en rojo | T-QA | CUMPLE |
| G02 | Calidad y emision | C-EMI: solo el socio aprueba y nunca con hallazgo A abierto | T-DOC | CUMPLE |
| G03 | Calidad y emision | Presentar ante la DIAN (simulado) y cargar acuses | T-SOC | CUMPLE |
| G04 | Calidad y emision | Presentacion extemporanea y exposicion a sancion | T-SOC | CUMPLE |
| H01 | Roles y portal | El cliente solo ve lo suyo y no ve borradores ni compuertas | C-ADM | CUMPLE |
| H02 | Roles y portal | KPIs y semaforo de la cartera | T-SOC | CUMPLE |
| A06 | Alta y configuracion | El encargo nuevo nace en Borrador con su arbol de secciones e insumos | T-GER | CUMPLE |
| A07 | Alta y configuracion | La socia activa el encargo: aviso sin cifras y tarjetas en el tablero | T-SOC | CUMPLE |
| A08 | Alta y configuracion | Biblioteca v4: el subtitulo nuevo solo llega a los encargos nuevos | T-MET | CUMPLE |
| A09 | Alta y configuracion | Festivos, JNC y tarifas de sancion por ano (E1) | T-MET | CUMPLE |
| C06 | Formularios del cliente | Brecha declarada: el documento no existe y se dice por que | C-ADM | CUMPLE |
| C07 | Formularios del cliente | Observacion por campo: abierta, respondida y cerrada | T-GER | CUMPLE |
| C08 | Formularios del cliente | F2 por plantilla Excel: resumen de lo leido antes de confirmar | C-ADM | CUMPLE |
| C09 | Formularios del cliente | EEFF de 60 MB y anexos con hoja de otro cliente: RI-nn, SHA-256 y alerta | C-ADM | CUMPLE |
| C10 | Formularios del cliente | C-ARR: la socia no aprueba con un F4 vacio; con todo aceptado si | T-SOC | CUMPLE |
| D03 | Matriz de operaciones | Validaciones V1 a V3 con la celda exacta | T-DOC | CUMPLE |
| D04 | Matriz de operaciones | Paquete 1125: totales de las casillas 27 a 33 y XML de ejemplo | T-DOC | CUMPLE |
| E04 | Analisis economico | F-C3 sin justificacion o sin descarte no se guarda | T-DOC | CUMPLE |
| E05 | Analisis economico | El ajuste va a la casilla 86 del formato 1125 | T-DOC | CUMPLE |
| E06 | Analisis economico | Cambia el rango: el 3.10, el 4, el resumen y el paquete DI quedan Desactualizados | T-DOC | CUMPLE |
| G05 | Documento | Panel de la seccion y borrador IA con una cifra sin fuente marcada | T-DOC | CUMPLE |
| G06 | Documento | Verificacion cruzada: el cotejo AL-DI encuentra otro metodo en la DI | T-DOC | CUMPLE |
| G07 | Documento | Un residuo "F3.1" bloquea C-EMI hasta quitarlo | T-DOC | CUMPLE |
| G08 | Calidad y emision | Solo Calidad cierra un hallazgo y con evidencia; semaforo A rojo, B amarillo, C verde | T-GER | CUMPLE |
| G09 | Calidad y emision | La socia aprueba C-EMI y el gerente publica una version inmutable | T-SOC | CUMPLE |
| G10 | Calidad y emision | El mismo hallazgo en 3 encargos propone cambiar la plantilla | T-QA | CUMPLE |
| H03 | Roles y portal | Primer ingreso: invitacion de 72 h, MFA y autorizacion de datos | C-ADM | CUMPLE |
| H04 | Roles y portal | La invitacion vence a las 72 horas | C-ADM | CUMPLE |
| H05 | Roles y portal | La administradora invita a su equipo por secciones; un externo sin fecha se rechaza | C-ADM | CUMPLE |
| H06 | Roles y portal | La colaboradora solo ve sus secciones y no abre archivos de otro cliente | C-COL | CUMPLE |
| H07 | Roles y portal | Entregables: enlace de 15 minutos y descarga en la bitacora | C-ADM | CUMPLE |
| H08 | Roles y portal | El cliente ve el estado por obligacion y carga los acuses | C-ADM | CUMPLE |
| H09 | Roles y portal | Cartera de la socia: etapas, vencimientos y rojo por holgura negativa | T-SOC | CUMPLE |
| H10 | Roles y portal | Exposicion por presentar la DI 12 dias habiles tarde | T-GER | CUMPLE |
| NV-A01 | Novedades | El cliente no paga: la socia suspende el encargo | T-SOC | CUMPLE |
| NV-A02 | Novedades | El cliente paga y el encargo se reanuda sin rafaga | T-SOC | CUMPLE |
| NV-A03 | Novedades | El cliente cancela la orden a mitad del trabajo | T-SOC | CUMPLE |
| NV-A04 | Novedades | Se cancelo el encargo equivocado: deshacer dentro de 30 dias | T-SOC | CUMPLE |
| NV-A05 | Novedades | Se cancela una sola obligacion: el IM lo presenta la matriz | T-GER | CUMPLE |
| NV-A06 | Novedades | El cliente se va a otra firma: cerrar y entregar el expediente | T-SOC | CUMPLE |
| NV-B02 | Novedades | La socia aprobo C-ARR por error y la revierte | T-SOC | CUMPLE |
| NV-B08 | Novedades | Devolver una tarjeta a la etapa anterior exige motivo | T-GER | CUMPLE |
| NV-B07 | Novedades | Se rechaza un comparable por error y se restaura con motivo | T-DOC | CUMPLE |
| NV-B04 | Novedades | La version publicada tiene un error: nace la version 2 | T-GER | CUMPLE |
| NV-B01 | Novedades | El cliente necesita corregir un formulario ya aceptado | T-GER | CUMPLE |
| NV-B03 | Novedades | Aparece un hallazgo A despues de aprobada la emision | T-QA | CUMPLE |
| NV-B05 | Novedades | Ya presentada, se descubre un error en la declaracion informativa | T-SOC | CUMPLE |
| NV-B06 | Novedades | Corregir el informe local presentado: cuanto cuesta y cuando ya no se puede | T-SOC | CUMPLE |
| NV-C01 | Novedades | Matriz con las columnas en otro orden y sin Tax ID | T-DOC | CUMPLE |
| NV-C02 | Novedades | Numeros con formato de otro pais | T-DOC | CUMPLE |
| NV-C03 | Novedades | Archivo vacio, protegido o con virus | T-GER | CUMPLE |
| NV-C04 | Novedades | El mismo archivo dos veces y una version nueva | C-ADM | CUMPLE |
| NV-C05 | Novedades | EEFF de otro ano | T-GER | CUMPLE |
| NV-C06 | Novedades | Montos en otra moneda | T-DOC | CUMPLE |
| NV-C07 | Novedades | La matriz no cuadra con los EEFF | T-DOC | CUMPLE |
| NV-C08 | Novedades | Vinculado duplicado y DV errado | T-GER | CUMPLE |
| NV-C09 | Novedades | Operacion fuera del ano y monto negativo | T-DOC | CUMPLE |
| NV-C10 | Novedades | Plantilla vieja | C-ADM | CUMPLE |
| NV-C11 | Novedades | Un insumo cargado en la entidad equivocada del grupo | T-GER | CUMPLE |
| NV-D01 | Novedades | Doble clic en Enviar y en Aprobar | T-SOC | CUMPLE |
| NV-D02 | Novedades | Dos personas editan la misma seccion a la vez | T-DOC | CUMPLE |
| NV-D03 | Novedades | El documentador se va con tareas abiertas | T-SOC | CUMPLE |
| NV-D04 | Novedades | Cambia la administradora del cliente | T-GER | CUMPLE |
| NV-D05 | Novedades | Saltarse el orden de los pasos | C-ADM | CUMPLE |
| NV-D06 | Novedades | Aprobar el propio trabajo | T-DOC | CUMPLE |
| NV-D07 | Novedades | La sesion vence mientras se diligencia | C-ADM | CUMPLE |
| NV-D08 | Novedades | Responder la observacion sin corregir el dato | T-GER | CUMPLE |
| NV-E01 | Novedades | Los parametros del ano estaban mal y hay que reabrirlos | T-MET | CUMPLE |
| NV-E02 | Novedades | Un decreto corre el vencimiento de la DI | T-MET | CUMPLE |
| NV-E03 | Novedades | El cliente deja de estar obligado | T-GER | CUMPLE |
| NV-E04 | Novedades | Aparece tarde un vinculado no informado | T-GER | CUMPLE |
| NV-E05 | Novedades | El cliente cambia de razon social | T-GER | CUMPLE |
| NV-E06 | Novedades | Un festivo nuevo mueve un vencimiento | T-MET | CUMPLE |
| NV-F01 | Novedades | La DIAN rechaza el XML 1125 | T-DOC | CUMPLE |
| NV-F02 | Novedades | La firma electronica del cliente esta vencida | T-GER | CUMPLE |
| NV-F03 | Novedades | Acuse que no corresponde | C-ADM | CUMPLE |
| NV-F04 | Novedades | Llega un requerimiento de la DIAN despues de presentado | T-SOC | CUMPLE |
| NV-G01 | Novedades | El worker estuvo caido diez dias | T-GER | CUMPLE |
| NV-G02 | Novedades | Un flujo se dispara dos veces | T-GER | CUMPLE |
| NV-G03 | Novedades | Alguien archiva la tarea que creo el flujo | T-GER | CUMPLE |
| NV-G04 | Novedades | La IA no responde o inventa una cifra | T-DOC | CUMPLE |
| NV-G05 | Novedades | Una subida grande falla a la mitad | C-ADM | CUMPLE |

## Alta y configuracion

### A01 - Crear un encargo para un cliente nuevo

- **Actor:** Andres Gerente (T-GER)
- **Contexto:** El gerente registra un cliente con NIT y DV, sus vinculados, cifras y operaciones; el sistema calcula las obligaciones y programa los flujos.
- **Esperado:** Encargo creado con DI, IL, IM y CbC (notifica) y 4 programaciones; DV erroneo bloqueado.

**Pasos:**

1. Abrir el asistente Nuevo encargo
2. Escribir la razon social
3. Escribir el NIT 999000011: el DV se calcula solo
4. Digitar un DV equivocado (0) y pulsar Siguiente: se bloquea
5. Corregir el DV con el valor del modulo 11
6. Agregar un vinculado en Estados Unidos con Tax ID
7. Pasar a cifras del ano
8. Patrimonio $ 6.000 millones e ingresos $ 4.000 millones: se convierten a UVT
9. Siguiente y registrar compra de inventarios por $ 2.500 millones
10. Ver las obligaciones calculadas con su fuente
11. Ver la programacion de flujos (dias antes y responsables)
12. Crear el encargo

**Resultado obtenido:** CUMPLE - ENC-25-011: DI,IL,IM,CBC - 4 programaciones - vence 09/09/2026

### A02 - Bloqueo por parametros del ano sin aprobar (RN-PT-01)

- **Actor:** Andres Gerente (T-GER)
- **Contexto:** Se intenta crear un encargo del AG 2026 cuyos parametros estan en borrador.
- **Esperado:** El asistente se detiene en el paso 3 con el aviso RN-PT-01.

**Pasos:**

1. Abrir el asistente
2. Elegir el cliente COMERCIAL EJEMPLO
3. Cambiar el ano gravable a 2026 (borrador)
4. Siguiente: vinculados
5. El paso 3 muestra el bloqueo
6. Intentar seguir

**Resultado obtenido:** CUMPLE - Paso actual: 3 - bloqueo visible: true

### A03 - Aprobar parametros AG 2026 con segregacion

- **Actor:** Laura Metodologia (T-MET)
- **Contexto:** La responsable de metodologia ajusta la UVT 2026 e intenta aprobar; solo el socio puede hacerlo.
- **Esperado:** Metodologia no aprueba; la socia aprueba y el ano queda Aprobado.

**Pasos:**

1. Ir a Parametros del ano
2. Editar la UVT 2026
3. Intentar aprobar como metodologia: bloqueado
4. Entrar como la socia (T-SOC)
5. Aprobar los parametros

**Resultado obtenido:** CUMPLE - AG 2026: Aprobado por Sofia Socia

### A04 - Autogestion: la empresa se gestiona a si misma

- **Actor:** Andres Gerente (T-GER)
- **Contexto:** Se cambia del modo firma (varios clientes) al modo empresa: solo se ven las entidades propias.
- **Esperado:** En autogestion la grilla muestra 3 encargos (EMPRESA DEMO y dos entidades del grupo).

**Pasos:**

1. Modo firma: la grilla muestra todos los clientes
2. Cambiar a Mi empresa - autogestion
3. Ver las entidades del grupo
4. Volver a encargos

**Resultado obtenido:** CUMPLE - Modo propia - 3 encargos visibles

## Grilla

### A05 - Todo el poder de la grilla: filtro guardado, agrupar, ordenar y marcar

- **Actor:** Sofia Socia (T-SOC)
- **Contexto:** La socia aplica el filtro guardado "Rojos y amarillos", agrupa por etapa y marca una fila.
- **Esperado:** Quedan solo los encargos en rojo o amarillo agrupados por etapa; la fila marcada conserva su color.

**Pasos:**

1. Abrir el menu de filtros guardados
2. Aplicar "Rojos y amarillos" (condicion O)
3. Agrupar por etapa
4. Marcar en rojo la fila de SERVICIOS PRUEBA
5. Ver el conteo y subtotales del grupo

**Resultado obtenido:** CUMPLE - 2 encargos (ENC-25-003 amarillo, ENC-25-004 rojo)

## Sujecion y obligaciones

### B01 - Una empresa pequena con operacion JNC queda obligada a declarar

- **Actor:** Laura Metodologia (T-MET)
- **Contexto:** AGRO FICTICIO no supera topes. Se cambia el pais del vinculado a Bahamas (lista JNC).
- **Esperado:** Pasa a estar obligada a DI por ET 260-7, aunque no supere 100.000 / 61.000 UVT.

**Pasos:**

1. Abrir el encargo de AGRO FICTICIO
2. Ver que hoy no tiene obligaciones
3. Ir a Vinculados
4. Cambiar el pais a Bahamas
5. Volver al resumen: DI obligatoria por JNC

**Resultado obtenido:** CUMPLE - DI: true - Operaciones con jurisdiccion no cooperante

### B02 - El prestamo se mide por el principal, no por los intereses

- **Actor:** Diego Documentador (T-DOC)
- **Contexto:** EMPRESA DEMO paga intereses por $ 95 millones sobre un principal de $ 1.800 millones (36.145 UVT). Se corrige el principal a $ 2.500 millones.
- **Esperado:** El tipo 42 pasa de "Solo se declara" a "Documenta en IL" (50.202 UVT > 45.000).

**Pasos:**

1. Abrir EMPRESA DEMO - Resumen
2. Ir a la matriz de operaciones
3. Cambiar el principal del prestamo a $ 2.500 millones
4. Ver la sujecion por tipo en el resumen

**Resultado obtenido:** CUMPLE - Tipo 42: 50.202 UVT - documenta

### B03 - Vencimiento por ultimo digito del NIT

- **Actor:** Andres Gerente (T-GER)
- **Contexto:** El calendario calcula el dia habil de septiembre de 2026 segun el ultimo digito (1 = 7. habil ... 0 = 16.).
- **Esperado:** NIT terminado en 4 vence el 14/09/2026; en 1 el 09/09/2026; en 0 el 22/09/2026; CbC el 15/12/2026.

**Pasos:**

1. Abrir el calendario
2. Ver la tabla de plazos por digito
3. Saltar a diciembre: pais por pais

**Resultado obtenido:** CUMPLE - digito 4: 14/09/2026 - 1: 09/09/2026 - 0: 22/09/2026 - CbC: 15/12/2026

### B04 - Matriz colombiana grande: presenta el informe pais por pais

- **Actor:** Laura Metodologia (T-MET)
- **Contexto:** FARMA DEMOSTRATIVA es matriz colombiana con ingresos consolidados de $ 4,4 billones (> 81.000.000 UVT).
- **Esperado:** CbC en modo Presenta (no solo notifica) e IM obligatorio.

**Pasos:**

1. Abrir FARMA DEMOSTRATIVA
2. Leer la tarjeta CbC y su fuente

**Resultado obtenido:** CUMPLE - CbC: Presenta - IM: true

## Formularios del cliente

### C01 - El cliente diligencia F1 y lo envia

- **Actor:** Mario Cliente (C-ADM)
- **Contexto:** Mario (cliente) entra a su portal, abre F1, digita un DV equivocado, lo corrige, adjunta el organigrama y envia.
- **Esperado:** F1 queda Enviado con la declaracion de veracidad; el organigrama recibe RI-nn y huella; el DV erroneo se senalo en vivo.

**Pasos:**

1. El cliente ve su portal "Le faltan..."
2. Abrir F1
3. Digitar DV 9 (incorrecto)
4. Corregir el DV
5. Adjuntar el organigrama (simulado)
6. Enviar a la firma
7. Marcar la declaracion de veracidad y confirmar

**Resultado obtenido:** CUMPLE - F1: Enviado

### C02 - La firma devuelve F2 con observacion

- **Actor:** Andres Gerente (T-GER)
- **Contexto:** El gerente revisa F2 enviado y lo devuelve; el cliente ve la observacion en su portal.
- **Esperado:** F2 Devuelto con la observacion visible para el cliente.

**Pasos:**

1. Abrir EMPRESA DEMO - Formularios
2. Abrir F2 (Enviado)
3. Devolver con observacion
4. Escribir la observacion y guardar
5. Entrar como el cliente y ver su portal

**Resultado obtenido:** CUMPLE - F2: Devuelto - Falta el contrato del prestamo con Grupo Demo Holdings

### C03 - Tasa del prestamo con error de escala x1.000 (RN-PT-51)

- **Actor:** Mario Cliente (C-ADM)
- **Contexto:** Con F2 devuelto, el cliente escribe la tasa 6800 (quiso decir 6,8 %).
- **Esperado:** El campo se marca en rojo y no deja enviar; con 6,8 se envia.

**Pasos:**

1. Abrir F2 devuelto
2. La matriz y los contratos ya estan en el expediente (RI-nn y huella)
3. Escribir la tasa 6800
4. Intentar enviar: bloqueado
5. Corregir a 6,8 y enviar
6. Confirmar con la declaracion de veracidad

**Resultado obtenido:** CUMPLE - F2: Enviado - tasa 6,8

### C04 - La firma acepta los 4 formularios: pasa la compuerta C-ARR

- **Actor:** Andres Gerente (T-GER)
- **Contexto:** El cliente envio todo; el gerente acepta F1 a F4.
- **Esperado:** Con los 4 aceptados el encargo pasa a Validacion (C-ARR); la socia aprueba la compuerta y pasa a Analisis.

**Pasos:**

1. Abrir EMPRESA DEMO - Formularios
2. Aceptar F1
3. Aceptar F2
4. Aceptar F3
5. Aceptar F4 y ver la compuerta
6. La socia aprueba C-ARR

**Resultado obtenido:** CUMPLE - C-ARR OK - etapa Analisis

### C05 - Invitado externo sin vencimiento no se crea (RN-PT-98)

- **Actor:** Andres Gerente (T-GER)
- **Contexto:** Se invita a un auditor externo a ver los formularios.
- **Esperado:** Sin fecha de vencimiento se bloquea; con fecha se envia la invitacion (simulada).

**Pasos:**

1. Abrir EMPRESA DEMO - Formularios
2. Invitar colaborador externo
3. Guardar sin fecha: bloqueado
4. Poner vencimiento 30/09/2026 y guardar

**Resultado obtenido:** CUMPLE - Invitado externo auditor@externo.test hasta 2026-09-30

## Matriz de operaciones

### D01 - Importar Excel con tasa x1.000 y corregirla

- **Actor:** Diego Documentador (T-DOC)
- **Contexto:** Se importa la matriz desde Excel; trae un prestamo con tasa 720 %.
- **Esperado:** Aparece la alerta RN-PT-51 en la celda de tasa; corregida a 7,2 desaparece.

**Pasos:**

1. Abrir EMPRESA DEMO - Matriz
2. Importar Excel (simulado)
3. Ver la validacion RN-PT-51
4. Corregir la tasa a 7,2

**Resultado obtenido:** CUMPLE - Sin alertas de escala

### D02 - Vinculado sin Tax ID bloquea el paquete 1125

- **Actor:** Diego Documentador (T-DOC)
- **Contexto:** Demo Envases Mexico no tiene Tax ID: es error A de la matriz.
- **Esperado:** El paquete 1125 no se genera; con el Tax ID se genera (simulado).

**Pasos:**

1. Abrir EMPRESA DEMO - Matriz
2. Intentar generar el paquete 1125
3. Ir a Vinculados y escribir el Tax ID
4. Generar el paquete 1125

**Resultado obtenido:** CUMPLE - Paquete 1125 generado (simulado): 5 registros y totales 27-33

## Analisis economico

### E01 - Rango intercuartil literal y ajuste a la mediana

- **Actor:** Diego Documentador (T-DOC)
- **Contexto:** 10 comparables aceptados (uno rechazado). La parte analizada obtuvo 3,00 %.
- **Esperado:** Q1 4,30 - mediana 7,15 - Q3 9,45; fuera del rango: ajuste a la mediana (casilla 86).

**Pasos:**

1. Abrir EMPRESA DEMO - Analisis economico
2. Ver el rango con los pasos del DUR
3. Ver el ajuste calculado

**Resultado obtenido:** CUMPLE - Q1 4,30 - Med 7,15 - Q3 9,45

### E02 - Rechazar un comparable con motivo recalcula el rango

- **Actor:** Diego Documentador (T-DOC)
- **Contexto:** Se rechaza "Comparable Diez Inc." (14,00 %) por funciones distintas.
- **Esperado:** Con 9 valores la mediana pasa a 6,80 y el motivo queda en la bitacora.

**Pasos:**

1. Abrir el analisis economico
2. Rechazar Comparable Diez Inc.
3. Escribir el motivo

**Resultado obtenido:** CUMPLE - 9 comparables - mediana 6,80

### E03 - Compuerta C-EXT: justificacion del metodo y fuente de comparables

- **Actor:** Diego Documentador (T-DOC)
- **Contexto:** INDUSTRIAS MUESTRA tiene comparables pero falta justificar el metodo (RN-PT-61).
- **Esperado:** Con la justificacion C-EXT pasa; un comparable sin fuente la vuelve a bloquear (RN-PT-65).

**Pasos:**

1. Abrir INDUSTRIAS MUESTRA - Analisis
2. Escribir la justificacion con los 4 criterios
3. Descartar los demas metodos (motivos tipo) y guardar el F-C3
4. C-EXT en verde
5. Agregar un comparable sin fuente

**Resultado obtenido:** CUMPLE - C-EXT: Comparables sin fuente o fecha (RN-PT-65)

## Programador y tablero

### F01 - El worker dispara los flujos al llegar la fecha

- **Actor:** Andres Gerente (T-GER)
- **Contexto:** Se adelanta el reloj simulado 10 dias: las programaciones de DI que vencen en septiembre se disparan 60 dias antes.
- **Esperado:** Se crean tareas nuevas en el tablero y las programaciones pasan a Disparada.

**Pasos:**

1. Ir al programador
2. Ver las que esperan disparo
3. Adelantar el reloj 10 dias (worker diario)
4. Ver las tarjetas nuevas en el tablero

**Resultado obtenido:** CUMPLE - 5 flujo(s) disparado(s): FLW-PT-DI ENC-25-004, FLW-PT-DI ENC-25-006, FLW-PT-DI ENC-25-007, FLW-PT-DI ENC-25-009, FLW-PT-DI ENC-25-010

### F02 - Cambiar los dias antes, pausar y disparar ahora

- **Actor:** Andres Gerente (T-GER)
- **Contexto:** La programacion CbC de EMPRESA DEMO dispara 30 dias antes; se cambia a 150 y se dispara manualmente.
- **Esperado:** Nueva fecha de disparo; al disparar se crea la tarea CbC.

**Pasos:**

1. Abrir la programacion CbC de EMPRESA DEMO
2. Cambiar a 150 dias antes y guardar
3. Disparar ahora desde el menu contextual

**Resultado obtenido:** CUMPLE - Dias antes 150 - Disparada - tarea T-PT-0021

### F03 - El tablero bloquea avanzar sin compuerta

- **Actor:** Andres Gerente (T-GER)
- **Contexto:** Se intenta arrastrar la tarea IL de EMPRESA DEMO de "Insumos del cliente" a "Analisis" sin que el cliente haya enviado todo.
- **Esperado:** Movimiento rechazado con el motivo (RN-PT-40 / C-ARR) y registrado en la bitacora.

**Pasos:**

1. Ir al tablero de tareas
2. Arrastrar la tarjeta IL de EMPRESA DEMO a Analisis

**Resultado obtenido:** CUMPLE - Columna Insumos del cliente - Intento bloqueado de mover T-PT-0002 a Analisis: El cliente no ha enviado F1, F3, F4 (RN-PT-40)

### F04 - El flujo crea la tarea en el tablero del sistema y se abre con su flujo

- **Actor:** Andres Gerente (T-GER)
- **Contexto:** Se dispara la programacion CbC de EMPRESA DEMO. La tarea cae en el tablero del sistema (Administrar actividades) y se abre en el modal de tarea con el diagrama BPMN y sus formularios vinculados.
- **Esperado:** Tarjeta nueva en el tablero PRY-0071; la tarea muestra el flujo FLW-PT-CBC con la etapa actual y el formulario F1 (FORX-201) del constructor.

**Pasos:**

1. Disparar la programacion CbC de EMPRESA DEMO
2. Ver la tarjeta nueva en el tablero del sistema
3. Abrir la tarea: diagrama del flujo con la etapa actual
4. Pestana Aplicaciones: formularios vinculados del constructor

**Resultado obtenido:** CUMPLE - T-PT-0021 en PRY-0071 - formularios vinculados: FORX-201 - En diligenciamiento

### F05 - El avance de la tarea respeta la compuerta del flujo

- **Actor:** Andres Gerente (T-GER)
- **Contexto:** Desde el modal de la tarea IL de EMPRESA DEMO se intenta poner el Avance en "Analisis" sin que el cliente haya enviado todo.
- **Esperado:** El sistema rechaza el cambio con el motivo de la compuerta (RN-PT-40 / C-ARR), la tarjeta no se mueve y queda en la bitacora.

**Pasos:**

1. Abrir la tarea IL de EMPRESA DEMO
2. Cambiar el Avance a Analisis

**Resultado obtenido:** CUMPLE - Columna Insumos del cliente - Intento bloqueado de mover T-PT-0002 a Analisis: El cliente no ha enviado F1, F3, F4 (RN-PT-40)

### F06 - Disenador de flujos: la compuerta C-ARR sale por Aprobado o Devuelto

- **Actor:** Andres Gerente (T-GER)
- **Contexto:** Se abre el flujo FLW-PT-IL en el disenador BPMN del sistema (modulo 000291) y se toca el nodo de la compuerta C-ARR.
- **Esperado:** El panel Detalle de actividad muestra tipo Aprobacion (gateway), cargo T-SOC y las dos reglas de salida: Aprobado hacia el analisis y Devuelto hacia Solicitar insumos.

**Pasos:**

1. Ir a Flujos del proceso
2. Abrir FLW-PT-IL en el disenador
3. Tocar la compuerta C-ARR

**Resultado obtenido:** CUMPLE - Nodo: Validar insumos (compuerta C-ARR) - salidas Aprobado / Devuelto

### F07 - Constructor de formularios: el F2 trae la regla de la tasa

- **Actor:** Andres Gerente (T-GER)
- **Contexto:** Se abre el F2 en el constructor de formularios del sistema (motor EAV, modulo 000131) y se revisan las reglas del campo de la tasa del prestamo.
- **Esperado:** El campo es condicional (visible si hay prestamos) y valida el rango de la tasa (RN-PT-51).

**Pasos:**

1. Ir a Formularios
2. Abrir F2 en el constructor
3. Seleccionar el campo Tasa pactada
4. Ver la pestana Reglas

**Resultado obtenido:** CUMPLE - Tasa pactada: visible si hay prestamos con vinculados - validacion RN-PT-51 (alerta si es mayor que 100 o menor que 0,001)

## Calidad y emision

### G01 - Hallazgo sin RI-nn no se guarda; con RI pone el semaforo en rojo

- **Actor:** Carla Calidad (T-QA)
- **Contexto:** La revisora de calidad registra un hallazgo A sobre INDUSTRIAS MUESTRA.
- **Esperado:** Sin RI-nn se rechaza (RN-PT-91); con RI-07 se guarda y el semaforo pasa a rojo (RN-PT-92).

**Pasos:**

1. Abrir INDUSTRIAS MUESTRA
2. Nuevo hallazgo
3. Escribir la descripcion sin RI y guardar: rechazado
4. Elegir el tipo AL-DI y la evidencia RI-07, y guardar

**Resultado obtenido:** CUMPLE - Semaforo rojo - 2 hallazgos

### G02 - C-EMI: solo el socio aprueba y nunca con hallazgo A abierto

- **Actor:** Diego Documentador (T-DOC)
- **Contexto:** SERVICIOS PRUEBA tiene un hallazgo A abierto. El documentador intenta aprobar; luego la socia.
- **Esperado:** Documentador rechazado; socia bloqueada por el hallazgo; Diego corrige la DI y verifica (Candidato); Calidad cierra con evidencia; con el F-C3 guardado la socia aprueba.

**Pasos:**

1. Abrir SERVICIOS PRUEBA como documentador
2. Intentar aprobar la emision
3. Entrar como la socia e intentar aprobar
4. La socia intenta cerrar el hallazgo: solo Calidad
5. Diego corrige la fila 2 de la matriz a CA
6. Verificacion cruzada: documento en Candidato
7. Carla (Calidad) cierra el hallazgo con evidencia
8. La socia guarda el F-C3 (justificacion y descarte)
9. Aprobar la emision

**Resultado obtenido:** CUMPLE - Aprobado por: Sofia Socia - etapa Aprobacion (C-EMI)

### G03 - Presentar ante la DIAN (simulado) y cargar acuses

- **Actor:** Sofia Socia (T-SOC)
- **Contexto:** TECNOLOGIA SIMULADA esta lista: la socia aprueba y presenta.
- **Esperado:** DI, IL e IM Presentadas y CbC Notificada con acuse simulado; tareas en Presentado.

**Pasos:**

1. Abrir TECNOLOGIA SIMULADA
2. Aprobar la emision (C-EMI)
3. Presentar (simulado)
4. Ver los acuses en el panel lateral

**Resultado obtenido:** CUMPLE - DI Presentada - Acuse DIAN 91175478 (simulado)

### G04 - Presentacion extemporanea y exposicion a sancion

- **Actor:** Sofia Socia (T-SOC)
- **Contexto:** El reloj llega al 25/09/2026 y COMERCIAL EJEMPLO (vence 10/09) se presenta tarde.
- **Esperado:** La bitacora marca EXTEMPORANEA y la calculadora B1 muestra la exposicion con su tope y fuente.

**Pasos:**

1. Abrir COMERCIAL EJEMPLO (vencido)
2. Aprobar y presentar tarde (simulado)
3. Ir a Sanciones: B1 con 15 dias de retraso
4. Activar la reduccion del 50 %

**Resultado obtenido:** CUMPLE - Exposicion $ 1.505.000 (sin tope)

## Roles y portal

### H01 - El cliente solo ve lo suyo y no ve borradores ni compuertas

- **Actor:** Mario Cliente (C-ADM)
- **Contexto:** Mario (cliente de EMPRESA DEMO) entra: portal con su encargo; la ficha muestra solo Resumen, Formularios y Flujos.
- **Esperado:** 1 encargo visible, 3 pestanas, sin compuertas; no puede crear encargos (RN-PT-95).

**Pasos:**

1. Portal del cliente
2. Abrir el encargo
3. Ver pestanas disponibles
4. Intentar crear un encargo

**Resultado obtenido:** CUMPLE - 1 encargo - 3 pestanas - 0 compuertas visibles

### H02 - KPIs y semaforo de la cartera

- **Actor:** Sofia Socia (T-SOC)
- **Contexto:** La socia revisa la cartera: clic en el KPI "Semaforo rojo".
- **Esperado:** Solo queda SERVICIOS PRUEBA (hallazgo A abierto).

**Pasos:**

1. Ver los KPIs de la cartera
2. Clic en Semaforo rojo
3. Abrir el encargo en rojo

**Resultado obtenido:** CUMPLE - ENC-25-004 SERVICIOS PRUEBA LTDA

## Alta y configuracion

### A06 - El encargo nuevo nace en Borrador con su arbol de secciones e insumos

- **Actor:** Andres Gerente (T-GER)
- **Contexto:** El gerente crea un encargo con el asistente (como en A01) y abre la pestana Documento.
- **Esperado:** Encargo en Borrador, sin flujos disparados, con el arbol de la biblioteca vigente (provisional) y la lista de insumos que pide.

**Pasos:**

1. Abrir el encargo recien creado
2. Ir a Documento: arbol provisional y secciones Pendientes
3. Ver los insumos que pide el arbol

**Resultado obtenido:** CUMPLE - ENC-25-011 en Borrador - 11 secciones Pendientes - 0 tareas

### A07 - La socia activa el encargo: aviso sin cifras y tarjetas en el tablero

- **Actor:** Sofia Socia (T-SOC)
- **Contexto:** El gerente creo el encargo en Borrador; la socia lo revisa y lo activa.
- **Esperado:** Biblioteca anclada (RN-PT-04), aviso al cliente sin cifras ni vinculados (RN-PT-96) y los flujos vencidos en el tablero.

**Pasos:**

1. Abrir el encargo en Borrador
2. Activar: ver el aviso que recibe el cliente
3. Confirmar la activacion
4. Ver las tarjetas en el tablero

**Resultado obtenido:** CUMPLE - Biblioteca v3 - 3 tarjeta(s) - aviso sin cifras: true

### A08 - Biblioteca v4: el subtitulo nuevo solo llega a los encargos nuevos

- **Actor:** Laura Metodologia (T-MET)
- **Contexto:** Laura (metodologia) agrega el subtitulo 2.9 Reestructuraciones. Despues el gerente crea un encargo.
- **Esperado:** Los encargos activos siguen con la v3 (sin 2.9); el encargo nuevo trae el 2.9 (RN-PT-04).

**Pasos:**

1. Ir a la Biblioteca
2. Nuevo subtitulo 2.9
3. Publicar la v4
4. INDUSTRIAS MUESTRA (anclado a v3) no cambia
5. El gerente crea un encargo nuevo y abre su arbol

**Resultado obtenido:** CUMPLE - Biblioteca v4 - activo con 2.9: false - nuevo con 2.9: true

### A09 - Festivos, JNC y tarifas de sancion por ano (E1)

- **Actor:** Laura Metodologia (T-MET)
- **Contexto:** Laura (metodologia) prepara el AG 2026 en Borrador: agrega un festivo de septiembre de 2027 (simulado), una jurisdiccion a la lista JNC y ajusta una tarifa de sancion. El sistema rechaza lo que no cuadra y solo la socia aprueba.
- **Esperado:** Festivo de otro ano, festivo en fin de semana y JNC repetida se rechazan; metodologia no aprueba; la socia aprueba y el AG 2026 usa el festivo (el vencimiento se corre un dia habil), la JNC nueva y la tarifa nueva; el AG 2025 aprobado no cambia.

**Pasos:**

1. Ir a Parametros del ano: AG 2026 en Borrador
2. Agregar un festivo de 2026 al AG 2026: rechazado (sus festivos son de 2027)
3. Agregar el sabado 04/09/2027: rechazado (fin de semana)
4. Agregar el miercoles 01/09/2027 como festivo (simulado)
5. Agregar "Jurisdiccion Demo" a la lista JNC
6. Agregarla otra vez: rechazado (ya esta)
7. Ajustar la tarifa B1 por mes de 0,1 % a 0,12 % (simulado)
8. Intentar aprobar como metodologia: bloqueado (segregacion)
9. Entrar como la socia y revisar los cambios del borrador
10. Aprobar los parametros del AG 2026

**Resultado obtenido:** CUMPLE - AG 2026 Aprobado por Sofia Socia - 3 cambios - vencimiento digito 1: 09/09/2027 -> 10/09/2027 - JNC nueva solo en 2026: true - tarifa B1/mes 0,12 %

## Formularios del cliente

### C06 - Brecha declarada: el documento no existe y se dice por que

- **Actor:** Mario Cliente (C-ADM)
- **Contexto:** El F2 fue devuelto y no hay contratos escritos con el vinculado. Mario declara la brecha con su motivo.
- **Esperado:** El campo queda como Brecha declarada, cuenta para enviar y la socia la ve al aprobar C-ARR.

**Pasos:**

1. Abrir el F2 devuelto
2. No existe: declarar brecha en Contratos
3. Escribir el motivo
4. Enviar con la declaracion de veracidad

**Resultado obtenido:** CUMPLE - F2 Enviado - brecha: La compania no tiene contratos escritos con este vinculado

### C07 - Observacion por campo: abierta, respondida y cerrada

- **Actor:** Andres Gerente (T-GER)
- **Contexto:** El gerente observa el campo Contratos del F2; Mario responde y reenvia; el gerente cierra y acepta.
- **Esperado:** La observacion pasa Abierta, Respondida y Cerrada; el F2 queda Aceptado solo despues de cerrarla.

**Pasos:**

1. Abrir EMPRESA DEMO - F2 enviado
2. Observar el campo Contratos
3. Devolver: viaja la observacion del campo
4. Mario responde en su portal
5. Mario reenvia con veracidad
6. El gerente intenta aceptar con la observacion sin cerrar: bloqueado
7. Cerrar la observacion y aceptar

**Resultado obtenido:** CUMPLE - Antes de cerrar: Enviado - ahora Aceptado - observacion Cerrada

### C08 - F2 por plantilla Excel: resumen de lo leido antes de confirmar

- **Actor:** Mario Cliente (C-ADM)
- **Contexto:** Mario descarga la plantilla del F2, la diligencia fuera de linea y la carga.
- **Esperado:** Antes de guardar ve vinculados, operaciones, totales y alertas; al confirmar queda en el expediente con RI-nn.

**Pasos:**

1. Abrir el F2
2. Descargar la plantilla
3. Cargar la plantilla diligenciada: resumen
4. Confirmar la carga

**Resultado obtenido:** CUMPLE - plantilla-F2-ENC-25-001-diligenciada.xlsx - RI-03 - 4 vinculados

### C09 - EEFF de 60 MB y anexos con hoja de otro cliente: RI-nn, SHA-256 y alerta

- **Actor:** Mario Cliente (C-ADM)
- **Contexto:** Mario carga los estados financieros (60 MB) y un Excel de anexos que trae una hoja de otra empresa y vinculos externos.
- **Esperado:** Cada archivo recibe RI-nn y huella; el Excel muestra las alertas RN-PT-44.

**Pasos:**

1. Abrir el F3
2. Adjuntar los estados financieros (60 MB)
3. Adjuntar los anexos en Excel
4. Ver las alertas y el expediente

**Resultado obtenido:** CUMPLE - RI-03 60 MB - RI-04 con 2 alertas

### C10 - C-ARR: la socia no aprueba con un F4 vacio; con todo aceptado si

- **Actor:** Sofia Socia (T-SOC)
- **Contexto:** EMPRESA DEMO tiene F1 a F3 aceptados y un F4 que llego vacio.
- **Esperado:** Bloqueada (RN-PT-40); el gerente no puede aceptar un F4 vacio; tras completarlo, la socia aprueba y el encargo pasa a Analisis.

**Pasos:**

1. Abrir EMPRESA DEMO e intentar aprobar C-ARR: bloqueada
2. El gerente intenta aceptar el F4 vacio: bloqueado
3. Lo devuelve al cliente
4. Mario lo completa y lo envia
5. El gerente acepta el F4
6. La socia aprueba C-ARR

**Resultado obtenido:** CUMPLE - Primer intento: nadie - C-ARR por Sofia Socia - etapa Analisis

## Matriz de operaciones

### D03 - Validaciones V1 a V3 con la celda exacta

- **Actor:** Diego Documentador (T-DOC)
- **Contexto:** La matriz de EMPRESA DEMO trae un monto en cero y el F2 declara 3 vinculados cuando la matriz tiene 4.
- **Esperado:** V1 senala la Hoja Operaciones, celda D3, con boton Ir; V3 compara el F2 con la matriz.

**Pasos:**

1. Abrir EMPRESA DEMO - Matriz
2. Ir a la celda D3

**Resultado obtenido:** CUMPLE - V1 D3 - RN-PT-31 C4 - V2 Total egresos - V3 F2 numero de vinculados

### D04 - Paquete 1125: totales de las casillas 27 a 33 y XML de ejemplo

- **Actor:** Diego Documentador (T-DOC)
- **Contexto:** Se genera el paquete de INDUSTRIAS MUESTRA y se abre el XML ilustrativo.
- **Esperado:** Totales 27 a 33 cuadrados (R1125-14); XML con el nombre Dmuisca, marcado SIMULACION y "no se presenta".

**Pasos:**

1. Abrir INDUSTRIAS MUESTRA - Matriz
2. Generar el paquete 1125 (simulado)
3. Abrir el XML de ejemplo
4. Descargar (simulado)

**Resultado obtenido:** CUMPLE - Dmuisca_010112513202600000001.xml - casilla 27 = 3 - casilla 29 = $ 6.300.000.000

## Analisis economico

### E04 - F-C3 sin justificacion o sin descarte no se guarda

- **Actor:** Diego Documentador (T-DOC)
- **Contexto:** Diego intenta guardar el F-C3 de INDUSTRIAS MUESTRA vacio y luego sin descartar los otros metodos.
- **Esperado:** Dos bloqueos (RN-PT-61); con los motivos tipo revisados se guarda y C-EXT pasa a verde.

**Pasos:**

1. Abrir el analisis
2. Guardar vacio: bloqueado
3. Escribir la justificacion y guardar sin descarte: bloqueado
4. Cargar los motivos tipo de la biblioteca
5. Guardar el F-C3

**Resultado obtenido:** CUMPLE - Bloqueos previos: true - descartes PC,PR,CA,PU - C-EXT verde

### E05 - El ajuste va a la casilla 86 del formato 1125

- **Actor:** Diego Documentador (T-DOC)
- **Contexto:** EMPRESA DEMO queda fuera del rango (3,00 %).
- **Esperado:** El calculo del ajuste dice que el valor va a la casilla 86 (R1125-10).

**Pasos:**

1. Abrir el analisis economico
2. Ver la casilla 86

**Resultado obtenido:** CUMPLE - Este ajuste va a la casilla 86 del formato 1125 (atributo ajuste; regla R1125-10)
Casilla 86

### E06 - Cambia el rango: el 3.10, el 4, el resumen y el paquete DI quedan Desactualizados

- **Actor:** Diego Documentador (T-DOC)
- **Contexto:** SERVICIOS PRUEBA tiene el documento aprobado y el paquete generado. Diego rechaza un comparable.
- **Esperado:** RN-PT-81: las secciones que usan el rango y el paquete DI pasan a Desactualizado.

**Pasos:**

1. Generar el paquete 1125
2. Rechazar Comparable Diez Inc. con motivo
3. Ver el arbol del documento

**Resultado obtenido:** CUMPLE - RE, 3.10, 4: Desactualizado, Desactualizado, Desactualizado - paquete Desactualizado

## Documento

### G05 - Panel de la seccion y borrador IA con una cifra sin fuente marcada

- **Actor:** Diego Documentador (T-DOC)
- **Contexto:** Diego trabaja INDUSTRIAS MUESTRA: el resumen ejecutivo no se redacta sin F-C3; el 2.2 sale con una marca [[validacion]].
- **Esperado:** RN-PT-85 bloquea sin insumo; RN-PT-82 bloquea aprobar con marca; con la fuente se aprueba y el avance sube por peso.

**Pasos:**

1. Abrir Documento: el panel muestra protocolo, insumos, plantilla y normas
2. Redactar el resumen ejecutivo sin F-C3: bloqueado
3. Guardar el F-C3
4. Elegir el 2.2 y redactarlo (IA simulada)
5. Aceptar el borrador e intentar aprobar: la marca lo impide
6. Validar la cifra con su fuente
7. Aprobar la seccion

**Resultado obtenido:** CUMPLE - RE sin F-C3: Pendiente - 2.2 Aprobado - avance 8 %

### G06 - Verificacion cruzada: el cotejo AL-DI encuentra otro metodo en la DI

- **Actor:** Diego Documentador (T-DOC)
- **Contexto:** INDUSTRIAS MUESTRA tiene el documento aprobado con TU. En la matriz de la DI alguien dejo CA en la fila 2.
- **Esperado:** RN-PT-87: reporte de cotejo en el expediente, hallazgo A automatico, semaforo rojo y el documento no pasa a Candidato.

**Pasos:**

1. Matriz: la fila 2 cambia a CA
2. Documento: correr la verificacion cruzada
3. Ver el hallazgo en el resumen

**Resultado obtenido:** CUMPLE - Cotejo AL-DI automatico: fila 2 metodo: la DI dice CA y el informe TU (RI-08) - Listo para verificar

### G07 - Un residuo "F3.1" bloquea C-EMI hasta quitarlo

- **Actor:** Diego Documentador (T-DOC)
- **Contexto:** Todo esta aprobado menos el 2.5. Su borrador trae "(respuesta F3.1 del cuestionario)".
- **Esperado:** Aprobar el 2.5 sube el avance a 100 %; la verificacion y C-EMI se bloquean por el residuo (RN-PT-88); quitado, el documento pasa a Candidato.

**Pasos:**

1. Documento - 2.5: redactar, aceptar y aprobar
2. Verificacion cruzada: residuo
3. La socia intenta aprobar la emision: bloqueada
4. Diego quita el residuo y verifica

**Resultado obtenido:** CUMPLE - C-EMI decia: 1 residuo(s) en el documento (RN-PT-88) - ahora Candidato

## Calidad y emision

### G08 - Solo Calidad cierra un hallazgo y con evidencia; semaforo A rojo, B amarillo, C verde

- **Actor:** Andres Gerente (T-GER)
- **Contexto:** INDUSTRIAS MUESTRA tiene un hallazgo B abierto (amarillo). El gerente intenta cerrarlo; luego Carla (Calidad).
- **Esperado:** Gerente rechazado; sin evidencia no cierra; con evidencia queda Cerrado y el semaforo pasa a verde; un hallazgo C no lo cambia.

**Pasos:**

1. Abrir INDUSTRIAS MUESTRA: semaforo amarillo
2. El gerente intenta cerrar el hallazgo: rechazado
3. Carla abre el cierre y guarda sin evidencia: bloqueado
4. Escribe la evidencia y cierra
5. Registra un hallazgo C de formato

**Resultado obtenido:** CUMPLE - Antes amarillo - cerrado por Carla Calidad - ahora verde

### G09 - La socia aprueba C-EMI y el gerente publica una version inmutable

- **Actor:** Sofia Socia (T-SOC)
- **Contexto:** TECNOLOGIA SIMULADA tiene el documento en Candidato.
- **Esperado:** Version 1 publicada con SHA-256 por archivo; un segundo intento no la sobrescribe.

**Pasos:**

1. Aprobar la emision
2. La socia intenta publicar: solo el gerente
3. El gerente publica
4. Publicar otra vez: no se sobrescribe

**Resultado obtenido:** CUMPLE - v1 - 4 archivos - SHA-256 735d5162b044...

### G10 - El mismo hallazgo en 3 encargos propone cambiar la plantilla

- **Actor:** Carla Calidad (T-QA)
- **Contexto:** Ya hay hallazgos AL-DI en SERVICIOS PRUEBA y FARMA DEMOSTRATIVA. Carla registra uno en INDUSTRIAS MUESTRA.
- **Esperado:** La Biblioteca alerta 3 encargos y propone el cambio; metodologia lo acepta y sube la version.

**Pasos:**

1. Registrar el hallazgo AL-DI
2. Ver la alerta en Biblioteca - Mejora continua
3. Proponer el cambio en el 3.2
4. Laura (metodologia) acepta la propuesta

**Resultado obtenido:** CUMPLE - Biblioteca v4 - 3 encargos

## Roles y portal

### H03 - Primer ingreso: invitacion de 72 h, MFA y autorizacion de datos

- **Actor:** Elena Comercial (C-ADM)
- **Contexto:** Elena (COMERCIAL EJEMPLO) fue invitada el 14/07 y entra por primera vez.
- **Esperado:** Codigo errado rechazado; con el correcto y la autorizacion (Ley 1581 de 2012) ve "Que me falta".

**Pasos:**

1. Pantalla de primer ingreso
2. Codigo equivocado
3. Codigo correcto (simulado)
4. Entrar sin autorizar: bloqueado
5. Autorizar el tratamiento de datos y entrar

**Resultado obtenido:** CUMPLE - Antes: Invitado - ahora Activo

### H04 - La invitacion vence a las 72 horas

- **Actor:** Elena Comercial (C-ADM)
- **Contexto:** Elena no entro a tiempo: el reloj va en el 20/07.
- **Esperado:** El portal muestra Invitacion vencida; la firma ve el estado y puede reenviarla.

**Pasos:**

1. Pantalla de invitacion vencida
2. La firma ve el acceso vencido y la reenvia

**Resultado obtenido:** CUMPLE - Invitacion del 2026-07-20

### H05 - La administradora invita a su equipo por secciones; un externo sin fecha se rechaza

- **Actor:** Mario Cliente (C-ADM)
- **Contexto:** Mario invita a un asesor externo para el F2.
- **Esperado:** Sin fecha de vencimiento se rechaza (RN-PT-98); con fecha queda invitado con la seccion F2.

**Pasos:**

1. Equipo de su empresa - Invitar
2. Externo con la seccion F2 y sin fecha: rechazado
3. Poner vencimiento 30/09/2026 y enviar

**Resultado obtenido:** CUMPLE - Tomas Tesoreria - Invitado externo - F2 - hasta 2026-09-30

### H06 - La colaboradora solo ve sus secciones y no abre archivos de otro cliente

- **Actor:** Paula Colaboradora (C-COL)
- **Contexto:** Paula tiene asignados F2 y F3. Pega la URL de un archivo de COMERCIAL EJEMPLO.
- **Esperado:** F1 y F4 aparecen como asignados a otro usuario; la URL ajena da 403 y queda en la bitacora de ese encargo.

**Pasos:**

1. Portal: F1 y F4 asignados a otro usuario
2. Pegar la URL de un archivo de otro cliente
3. Abrir: acceso denegado

**Resultado obtenido:** CUMPLE - Acceso denegado (403) a RI-02 para Paula Colaboradora (el archivo pertenece a otro cliente) desde IP 192.0.2.15 (simulada)

### H07 - Entregables: enlace de 15 minutos y descarga en la bitacora

- **Actor:** Tatiana Cliente (C-ADM)
- **Contexto:** TECNOLOGIA SIMULADA ya tiene la version 1 publicada. Tatiana descarga el informe.
- **Esperado:** Cada descarga queda en la bitacora; a los 16 minutos el enlace vencio y hay que generar otro (RN-PT-97).

**Pasos:**

1. Abrir el encargo: Entregables
2. Generar el enlace y descargar
3. Esperar 16 minutos y volver a descargar: vencido
4. Generar uno nuevo y descargar

**Resultado obtenido:** CUMPLE - 2 descargas y 1 intento con enlace vencido en la bitacora

### H08 - El cliente ve el estado por obligacion y carga los acuses

- **Actor:** Tatiana Cliente (C-ADM)
- **Contexto:** Con la emision aprobada, Tatiana carga los numeros de acuse que le dio la DIAN.
- **Esperado:** Un numero corto se rechaza; con todos los acuses el encargo pasa a Presentado.

**Pasos:**

1. Abrir el encargo: estado por obligacion
2. Acuse con 5 digitos: rechazado
3. Cargar los acuses de cada obligacion

**Resultado obtenido:** CUMPLE - Primer intento: Pendiente - etapa Presentado - DI Acuse DIAN 91000001234 (cargado por Tatiana Cliente)

### H09 - Cartera de la socia: etapas, vencimientos y rojo por holgura negativa

- **Actor:** Sofia Socia (T-SOC)
- **Contexto:** La socia mira la cartera y adelanta el reloj 40 dias.
- **Esperado:** Barras por etapa, vencimientos de 6 semanas por semana y encargos en rojo por holgura negativa.

**Pasos:**

1. Ir a Cartera
2. Adelantar el reloj 40 dias
3. Ver los encargos en rojo

**Resultado obtenido:** CUMPLE - Rojos antes: 1 - con holgura negativa: ENC-25-001, ENC-25-007, ENC-25-010

### H10 - Exposicion por presentar la DI 12 dias habiles tarde

- **Actor:** Andres Gerente (T-GER)
- **Contexto:** El gerente calcula la sancion B1 de COMERCIAL EJEMPLO contando dias habiles.
- **Esperado:** La fecha de presentacion se cuenta en dias habiles y la exposicion sale con su fuente.

**Pasos:**

1. Abrir Sanciones
2. Contar en dias habiles, 12 dias

**Resultado obtenido:** CUMPLE - Se presenta el 28/09/2026 - $ 3.010.000

## Novedades

### NV-A01 - El cliente no paga: la socia suspende el encargo

- **Actor:** Sofia Socia (T-SOC)
- **Contexto:** EMPRESA DEMO tiene la factura vencida a 60 dias. La socia suspende el encargo sin perder lo hecho.
- **Esperado:** Sin motivo no se suspende; con motivo el encargo queda Suspendido, las programaciones pausadas, el worker no dispara nada, el tablero no deja avanzar y el cliente ve "Encargo suspendido". Nada se borra.

**Pasos:**

1. Abrir el encargo de EMPRESA DEMO
2. Pulsar Suspender: ver el impacto
3. Confirmar sin motivo: bloqueado
4. Escribir el motivo y confirmar
5. Intentar avanzar una tarea del tablero: bloqueado
6. Correr el worker 20 dias: no dispara nada del encargo
7. Entrar como el cliente: ve el encargo suspendido

**Resultado obtenido:** CUMPLE - Estado: Suspendido - sin motivo bloqueado: 1 - mover tarea: false - disparos del worker: 0 - programaciones activas: 0 - tareas 3 de 3 - cliente ve: "Encargo suspendido: comuniquese con la firma"

### NV-A02 - El cliente paga y el encargo se reanuda sin rafaga

- **Actor:** Sofia Socia (T-SOC)
- **Contexto:** Tras NV-A01 pasan 40 dias mas. El cliente paga y la socia reanuda.
- **Esperado:** Vuelve a la misma etapa; lo vencido durante la suspension no se dispara solo: se decide una por una (disparar u omitir) y no se duplican tareas.

**Pasos:**

1. Abrir el encargo suspendido
2. Reanudar
3. Ver las programaciones vencidas en la suspension
4. Disparar la primera
5. Omitir las demas

**Resultado obtenido:** CUMPLE - Etapa: Insumos del cliente - tareas: 4 (antes de decidir 3, duplicadas 0) - omitidas: 0 - vencidas en la suspension: 1 - pendientes por decidir: 0

### NV-A03 - El cliente cancela la orden a mitad del trabajo

- **Actor:** Sofia Socia (T-SOC)
- **Contexto:** EMPRESA DEMO cancela el encargo con el trabajo en curso.
- **Esperado:** Antes de confirmar se ve el impacto y el avance para facturar; despues el encargo queda Cancelado, las tareas se cierran como Cancelada sin borrarse, las programaciones se detienen y las invitaciones se revocan.

**Pasos:**

1. Abrir el encargo
2. Pulsar Cancelar encargo: ver lo que se afectara
3. Escribir el motivo y confirmar
4. Ver el tablero: tarjetas en Cancelada
5. Entrar como el cliente

**Resultado obtenido:** CUMPLE - Estado: Cancelado - tareas 3 de 3 (abiertas sin cancelar: 0) - programaciones vivas: 0 - invitaciones vigentes: 0 - impacto mostrado: si

### NV-A04 - Se cancelo el encargo equivocado: deshacer dentro de 30 dias

- **Actor:** Sofia Socia (T-SOC)
- **Contexto:** Tras NV-A03 la socia nota que cancelo el encargo equivocado y lo deshace. Luego se prueba el limite de 30 dias.
- **Esperado:** Vuelve a la etapa previa, las tareas se reabren y las programaciones quedan pausadas para revisar; pasados 30 dias ya no se puede deshacer.

**Pasos:**

1. Abrir el encargo cancelado
2. Deshacer la cancelacion
3. Variante: cancelar otra vez
4. Pasan 31 dias e intentar deshacer: bloqueado

**Resultado obtenido:** CUMPLE - Deshecha: si - tareas aun canceladas: 0 - programaciones pausadas para revisar: 1 - a los 31 dias sigue Cancelado (bloqueos: 1)

### NV-A05 - Se cancela una sola obligacion: el IM lo presenta la matriz

- **Actor:** Andres Gerente (T-GER)
- **Contexto:** El cliente informa que el informe maestro lo presenta la casa matriz. El gerente lo marca No aplica con soporte, la socia aprueba y luego se revierte.
- **Esperado:** Sin soporte no se pide; con soporte y aprobacion de la socia el IM queda No aplica y su programacion y tareas se cancelan; DI e IL no cambian; al revertir vuelve a Pendiente con la programacion pausada para revisar.

**Pasos:**

1. Abrir el encargo y pulsar No aplica en el IM
2. Pedir sin soporte: bloqueado
3. Adjuntar la carta del grupo y pedir aprobacion
4. Entrar como la socia y aprobar
5. Revertir a Pendiente

**Resultado obtenido:** CUMPLE - Sin soporte bloqueado: 1 - aprobado: IM No aplica, programacion Cancelada, tareas IM abiertas 0 - DI Pendiente e IL Pendiente sin cambio - tras revertir: IM Pendiente, programacion pausada para revisar

### NV-A06 - El cliente se va a otra firma: cerrar y entregar el expediente

- **Actor:** Sofia Socia (T-SOC)
- **Contexto:** Un cliente con todo presentado cambia de firma. La socia cierra el encargo, genera el paquete y fija el fin del acceso al portal.
- **Esperado:** El paquete lleva entregables, acuses y bitacora de descargas, no los papeles internos; el encargo queda Cerrado sin botones de reapertura y el acceso del cliente vence en la fecha fijada.

**Pasos:**

1. Abrir el encargo presentado
2. Pulsar Cerrar y entregar: ver el contenido del paquete
3. Confirmar con el fin de acceso a 30 dias
4. Pasan 31 dias: el acceso del cliente vencio

**Resultado obtenido:** CUMPLE - Estado: Cerrado - paquete con acuses y sin papeles internos: si - botones de reapertura: no - acceso del cliente: true hoy, false a los 31 dias

### NV-B02 - La socia aprobo C-ARR por error y la revierte

- **Actor:** Sofia Socia (T-SOC)
- **Contexto:** COMERCIAL ANALISIS tiene C-ARR aprobada y esta en Analisis. La socia nota que aprobo el encargo equivocado y revierte la compuerta.
- **Esperado:** Sin motivo no revierte; con motivo C-ARR vuelve a Pendiente, la aprobacion original queda en el historial, las tareas salen por Devuelto a "Validacion (C-ARR)" y quedan marcadas.

**Pasos:**

1. Abrir el encargo en Analisis
2. Pulsar Revertir C-ARR: ver el impacto
3. Confirmar sin motivo: bloqueado
4. Escribir el motivo y revertir
5. Ver la compuerta en Pendiente

**Resultado obtenido:** CUMPLE - Sin motivo bloqueado: 1 - C-ARR: pendiente - historial: aprobo Sofia Socia, revirtio Sofia Socia - etapa: Validacion (C-ARR) - tareas devueltas: 3 de 3

### NV-B08 - Devolver una tarjeta a la etapa anterior exige motivo

- **Actor:** Andres Gerente (T-GER)
- **Contexto:** El borrador de una tarea de COMERCIAL ANALISIS se hizo con el rango viejo. El gerente la devuelve una columna.
- **Esperado:** Al retroceder se pide motivo; sin motivo no se mueve; con motivo la tarea vuelve, el flujo sale por Devuelto y se avisa al responsable. El cliente no puede retroceder tarjetas.

**Pasos:**

1. Ir al tablero
2. Arrastrar la tarjeta a la columna anterior: pide motivo
3. Devolver sin motivo: bloqueado
4. Escribir el motivo y devolver
5. El cliente intenta retroceder: no puede

**Resultado obtenido:** CUMPLE - T-PT-0007: pidio motivo si - sin motivo quedo en Analisis - con motivo paso de Analisis a Validacion (C-ARR) - cliente pudo retroceder: false

### NV-B07 - Se rechaza un comparable por error y se restaura con motivo

- **Actor:** Diego Documentador (T-DOC)
- **Contexto:** Diego rechaza "Comparable Diez Inc." y luego ve que el motivo era equivocado.
- **Esperado:** Restaurar pide motivo; el rango vuelve al valor original; el comparable guarda los dos movimientos en su historial.

**Pasos:**

1. Abrir el analisis economico
2. Rechazar Comparable Diez Inc.
3. Restaurar sin motivo: bloqueado
4. Restaurar con motivo

**Resultado obtenido:** CUMPLE - Mediana: 7,15 > 6,80 al rechazar > 7,15 al restaurar - sin motivo sigue: Rechazado - historial: Rechazado > Restaurado

### NV-B04 - La version publicada tiene un error: nace la version 2

- **Actor:** Andres Gerente (T-GER)
- **Contexto:** Tras publicar la version 1 de TECNOLOGIA SIMULADA, el cliente detecta un error de digitacion.
- **Esperado:** La version 1 no se edita ni se sobrescribe; se abre la 2 con motivo; vuelve a necesitar C-EMI; el cliente ve la 2 vigente y la 1 Reemplazada y descargable.

**Pasos:**

1. Abrir el encargo publicado
2. Pulsar Nueva version sin motivo: bloqueado
3. Escribir el motivo y abrir la version 2
4. Publicar sin C-EMI: bloqueado
5. La socia aprueba de nuevo la emision
6. El gerente publica la version 2
7. Ver los entregables que ve el cliente

**Resultado obtenido:** CUMPLE - Vigente: v2 - v1 Reemplazada con su huella intacta: si - publicar sin C-EMI bloqueado: true - sin motivo bloqueado: 1 - entregables muestran la v1 Reemplazada: si

### NV-B01 - El cliente necesita corregir un formulario ya aceptado

- **Actor:** Andres Gerente (T-GER)
- **Contexto:** En INDUSTRIAS MUESTRA el contrato del prestamo cambio despues de aceptado el F2. El gerente lo reabre a pedido del cliente.
- **Esperado:** Sin motivo no se reabre; con motivo el F2 vuelve a Devuelto, la version aceptada queda en el historial, lo que depende de el queda Desactualizado y C-ARR requiere re-aprobacion.

**Pasos:**

1. Abrir los formularios
2. Reabrir el F2: ver el impacto
3. Confirmar sin motivo: bloqueado
4. Escribir el motivo y reabrir

**Resultado obtenido:** CUMPLE - Sin motivo bloqueado: 1 - F2: Devuelto - versiones guardadas: 1 - C-ARR: requiere re-aprobacion

### NV-B03 - Aparece un hallazgo A despues de aprobada la emision

- **Actor:** Carla Calidad (T-QA)
- **Contexto:** La socia aprobo C-EMI de TECNOLOGIA SIMULADA; antes de publicar, Calidad encuentra un error de calculo.
- **Esperado:** Al registrar el hallazgo A, C-EMI vuelve sola a Pendiente con su motivo y queda en el historial; publicar queda bloqueado.

**Pasos:**

1. Abrir el encargo con la emision aprobada
2. Registrar el hallazgo A
3. El gerente intenta publicar: bloqueado

**Resultado obtenido:** CUMPLE - Antes: C-EMI aprobada - despues del hallazgo: pendiente - historial: 1 - publicado: no

### NV-B05 - Ya presentada, se descubre un error en la declaracion informativa

- **Actor:** Sofia Socia (T-SOC)
- **Contexto:** En un encargo presentado se omitio una operacion. La socia corrige la DI.
- **Esperado:** Se crea un encargo de correccion enlazado con la sancion reducida al 50 %; lo presentado queda intacto; al cargar el acuse, la DI original queda Corregida.

**Pasos:**

1. Abrir el encargo presentado
2. Pulsar Corregir en la DI: ver la sancion
3. Crear el encargo de correccion
4. Agregar la operacion omitida en la correccion
5. Cargar el acuse de la correccion

**Resultado obtenido:** CUMPLE - Correccion ENC-25-008-C1 enlazada - sancion reducida al 50 %: si - original al crear: Presentada - operaciones del original 2 de 2 - al cargar el acuse: Corregida

### NV-B06 - Corregir el informe local presentado: cuanto cuesta y cuando ya no se puede

- **Actor:** Sofia Socia (T-SOC)
- **Contexto:** Hay que cambiar el metodo de una operacion del IL presentado.
- **Esperado:** Voluntaria: 1 % con tope 5.000 UVT; tras requerimiento: 4 % con tope 20.000 UVT; tras liquidacion oficial: bloqueado.

**Pasos:**

1. Abrir el encargo y pulsar Corregir en el IL
2. Cambiar a "despues de requerimiento"
3. Cambiar a "despues de liquidacion oficial" e intentar: bloqueado

**Resultado obtenido:** CUMPLE - Voluntaria: = $ 88.000.000  - tras requerimiento: = $ 352.000.000  - tras liquidacion oficial: bloqueado (1) - correcciones creadas: 0

### NV-C01 - Matriz con las columnas en otro orden y sin Tax ID

- **Actor:** Diego Documentador (T-DOC)
- **Contexto:** El cliente cambio el orden de las columnas y borro la de Tax ID (KDM-01).
- **Esperado:** Se propone el mapeo por encabezado; por faltar una columna obligatoria se rechaza el archivo completo; ninguna fila queda a medio cargar.

**Pasos:**

1. Abrir el laboratorio de datos
2. Importar KDM-01

**Resultado obtenido:** CUMPLE - Mapeo propuesto y falta Tax ID: si - filas 5 de 5 - resultado: Rechazado completo

### NV-C02 - Numeros con formato de otro pais

- **Actor:** Diego Documentador (T-DOC)
- **Contexto:** La matriz viene con separadores de EE. UU. (KDM-02).
- **Esperado:** Se muestra como se leyo cada valor y nada se carga hasta confirmar; al confirmar, 1,234,567.89 entra como 1.234.567,89.

**Pasos:**

1. Abrir el laboratorio
2. Importar KDM-02: vista previa
3. Cerrar sin confirmar: no se carga nada
4. Importar otra vez y confirmar el formato

**Resultado obtenido:** CUMPLE - Vista previa correcta: si - sin confirmar: 0 filas - 1,234,567.89 entro como 1.234.567,89

### NV-C03 - Archivo vacio, protegido o con virus

- **Actor:** Andres Gerente (T-GER)
- **Contexto:** Se cargan KDM-03 (protegido), KDM-04 (EICAR) y KDM-05 (0 bytes).
- **Esperado:** Los tres quedan rechazados o en cuarentena con su motivo; ninguno entra al expediente; se avisa al cliente y al gerente.

**Pasos:**

1. Abrir el laboratorio
2. Cargar el PDF protegido
3. Cargar el archivo con EICAR
4. Cargar el archivo vacio

**Resultado obtenido:** CUMPLE - Rechazado: protegido con clave: no se puede leer - En cuarentena: fallo el analisis de seguridad (firma EICAR) - Rechazado: archivo vacio (0 bytes) - en el expediente: 0

### NV-C04 - El mismo archivo dos veces y una version nueva

- **Actor:** Mario Cliente (C-ADM)
- **Contexto:** Se suben los EEFF dos veces (KDM-06) y luego una version corregida (KDM-06b).
- **Esperado:** El duplicado se detecta por la huella y no se agrega; la version nueva deja la anterior en Reemplazado y lo que depende de los EEFF queda Desactualizado.

**Pasos:**

1. Abrir el laboratorio
2. Subir los EEFF
3. Subirlos otra vez
4. Subir la version corregida

**Resultado obtenido:** CUMPLE - Duplicado detectado: si - versiones: 2 (vigente 1, reemplazadas 1) - dependientes desactualizados: si

### NV-C05 - EEFF de otro ano

- **Actor:** Andres Gerente (T-GER)
- **Contexto:** Llegan los EEFF de 2024 para el AG 2025 (KDM-07).
- **Esperado:** Alerta de periodo; no se aceptan sin observacion firmada; con ella quedan aceptados y trazados.

**Pasos:**

1. Abrir el laboratorio
2. Cargar KDM-07
3. Aceptar sin observacion: bloqueado
4. Aceptar con observacion firmada

**Resultado obtenido:** CUMPLE - Periodo detectado: 2024 - sin observacion bloqueado: 1 - estado: Aceptado con observacion

### NV-C06 - Montos en otra moneda

- **Actor:** Diego Documentador (T-DOC)
- **Contexto:** La matriz viene en USD marcada como COP (KDM-08).
- **Esperado:** Alerta por orden de magnitud frente a los EEFF; se convierte con la TRM de los parametros y la conversion queda trazada en cada fila.

**Pasos:**

1. Abrir el laboratorio
2. Importar KDM-08: alerta
3. Convertir con la TRM

**Resultado obtenido:** CUMPLE - Alerta de moneda: si - filas convertidas: 2 - USD 650.000 x TRM 4.000 = $ 2.600.000.000

### NV-C07 - La matriz no cuadra con los EEFF

- **Actor:** Diego Documentador (T-DOC)
- **Contexto:** Las operaciones con vinculados superan en 12 % los ingresos de los EEFF (KDM-10).
- **Esperado:** La carga se permite con una observacion; C-AM queda bloqueada hasta cerrarla con explicacion.

**Pasos:**

1. Abrir el laboratorio
2. Importar KDM-10
3. Cerrar sin explicacion: bloqueado
4. Cerrar con explicacion

**Resultado obtenido:** CUMPLE - C-AM con la observacion abierta: "Observacion de cuadre abierta: Las operaciones con vinculados superan en 12 % los ingresos de los EEFF (tolerancia 1 %)" - sin explicacion bloqueado: 1 - despues: 1 error(es) A en la matriz (V1/R1125)

### NV-C08 - Vinculado duplicado y DV errado

- **Actor:** Andres Gerente (T-GER)
- **Contexto:** Llegan dos vinculados con el mismo Tax ID y un NIT con DV errado (KDM-09).
- **Esperado:** Se propone unir por Tax ID, no por nombre; al unir, las operaciones pasan al que queda y el registro original se conserva; el DV errado no se acepta.

**Pasos:**

1. Abrir el laboratorio
2. Importar KDM-09
3. Unir los vinculados

**Resultado obtenido:** CUMPLE - Propuesta por Tax ID y DV rechazado: si - duplicado activo: false - operaciones sin reasignar: 0 - registro conservado: 1

### NV-C09 - Operacion fuera del ano y monto negativo

- **Actor:** Diego Documentador (T-DOC)
- **Contexto:** La matriz trae una operacion de 2026 y un monto negativo (KDM-11).
- **Esperado:** Ambas aparecen como error A en la celda exacta.

**Pasos:**

1. Abrir el laboratorio
2. Importar KDM-11
3. Ver la validacion de la matriz

**Resultado obtenido:** CUMPLE - A F7: Operacion fechada 2026-02-15, fuera del AG 2025. - A D8: Monto negativo ($ -8.000.000).

### NV-C10 - Plantilla vieja

- **Actor:** Mario Cliente (C-ADM)
- **Contexto:** El cliente usa la plantilla F2 de la version anterior (KDM-14).
- **Esperado:** Se detecta la version, se rechaza con el enlace a la vigente y no se lee ninguna fila.

**Pasos:**

1. Abrir el laboratorio
2. Cargar KDM-14

**Resultado obtenido:** CUMPLE - Rechazo con enlace a la vigente: si - filas leidas: 0

### NV-C11 - Un insumo cargado en la entidad equivocada del grupo

- **Actor:** Andres Gerente (T-GER)
- **Contexto:** Un archivo de EMPRESA DEMO era de otra entidad del grupo.
- **Esperado:** Se mueve con su RI-nn y su huella; en el origen queda como Movido, no borrado; no se puede mover a otro cliente.

**Pasos:**

1. Abrir los formularios
2. Intentar moverlo a otro cliente: bloqueado
3. Moverlo a la entidad del grupo

**Resultado obtenido:** CUMPLE - A otro cliente: bloqueado (1) - origen: Movido - destino con la misma huella: si

### NV-D01 - Doble clic en Enviar y en Aprobar

- **Actor:** Sofia Socia (T-SOC)
- **Contexto:** Con la red lenta llega dos veces el clic de Enviar del F3 y dos veces el de Aprobar C-ARR.
- **Esperado:** Una sola accion, una sola entrada en la bitacora; el segundo envio se ignora sin error.

**Pasos:**

1. Mario envia el F3 con doble clic
2. La socia aprueba C-ARR con doble clic

**Resultado obtenido:** CUMPLE - F3: Enviado (segundo envio ignorado: 1) - entradas "C-ARR aprobada": 1

### NV-D02 - Dos personas editan la misma seccion a la vez

- **Actor:** Diego Documentador (T-DOC)
- **Contexto:** Diego abre una seccion del documento; mientras la edita, Andres guarda la suya.
- **Esperado:** Al guardar, Diego ve el conflicto con las dos versiones para comparar; lo de Andres no se pisa.

**Pasos:**

1. Abrir la seccion en el documento
2. Diego abre el editor
3. Mientras tanto Andres guarda su version
4. Diego guarda: conflicto

**Resultado obtenido:** CUMPLE - Conflicto mostrado: true - guardado: "Texto de Andres" - lo de Diego para comparar: "Texto de Diego"

### NV-D03 - El documentador se va con tareas abiertas

- **Actor:** Sofia Socia (T-SOC)
- **Contexto:** Diego se retira de la firma con tareas y encargos a su cargo.
- **Esperado:** No se desactiva sin reasignar; al reasignar, tareas y encargos pasan completos y Diego pierde el acceso.

**Pasos:**

1. Abrir un encargo y pulsar Retiro
2. Desactivar sin reasignar: bloqueado
3. Reasignar al gerente y desactivar

**Resultado obtenido:** CUMPLE - Sin reasignar bloqueado: 1 - tareas de Diego: 13 > 0 - encargos a su nombre: 0 - puede entrar: false

### NV-D04 - Cambia la administradora del cliente

- **Actor:** Andres Gerente (T-GER)
- **Contexto:** Mario (C-ADM de EMPRESA DEMO) renuncia; Paula toma el rol.
- **Esperado:** No se revoca a Mario sin transferir antes; al transferir, Paula es C-ADM, Mario pierde el acceso, sus invitaciones siguen vigentes y nunca falta administrador.

**Pasos:**

1. Abrir los accesos del cliente
2. Revocar a Mario primero: bloqueado
3. Transferir el rol a Paula

**Resultado obtenido:** CUMPLE - Revocar primero: bloqueado (1) - Paula: C-ADM - Mario activo: false - invitacion de Mario: Invitado - administradores activos: 1 - entradas de Mario en la bitacora intactas: 0

### NV-D05 - Saltarse el orden de los pasos

- **Actor:** Mario Cliente (C-ADM)
- **Contexto:** Mario carga el acuse de la DI antes de que la firma emita; el gerente intenta presentar sin C-EMI.
- **Esperado:** Ambas acciones se bloquean con un mensaje que dice que falta y quien lo tiene.

**Pasos:**

1. El portal de Mario no ofrece cargar acuses antes de la emision
2. Aunque la peticion llegue igual, se bloquea
3. El gerente intenta presentar sin C-EMI

**Resultado obtenido:** CUMPLE - Portal sin opcion de acuse: true - peticion forzada: bloqueada ("Aun no hay emision aprobada (C-EMI): la tiene Sofia Socia (socia). El acuse se carga despues de presentar") - DI: Pendiente - presentar sin C-EMI: bloqueado

### NV-D06 - Aprobar el propio trabajo

- **Actor:** Diego Documentador (T-DOC)
- **Contexto:** Diego tambien tiene rol de Calidad e intenta cerrar un hallazgo sobre su propio encargo.
- **Esperado:** Se bloquea por segregacion; el hallazgo sigue Abierto y el intento queda registrado.

**Pasos:**

1. Abrir el encargo con el hallazgo
2. Intentar cerrarlo

**Resultado obtenido:** CUMPLE - Hallazgo: Abierto - intento registrado: si

### NV-D07 - La sesion vence mientras se diligencia

- **Actor:** Mario Cliente (C-ADM)
- **Contexto:** Mario escribe parte del F3 y se va 40 minutos; la sesion vence.
- **Esperado:** Lo escrito queda guardado y se recupera al volver; el formulario no se envia incompleto.

**Pasos:**

1. Abrir el F3 y escribir un dato
2. Pasan 40 minutos: la sesion vence
3. Volver a entrar y abrir el F3

**Resultado obtenido:** CUMPLE - Recuperado: si - dato guardado: si - F3: En diligenciamiento

### NV-D08 - Responder la observacion sin corregir el dato

- **Actor:** Andres Gerente (T-GER)
- **Contexto:** El gerente observa el campo Contratos del F2; Mario responde "ya esta" sin cambiar nada.
- **Esperado:** La observacion queda Respondida (no Cerrada), el sistema marca que el dato no cambio y el gerente la reabre.

**Pasos:**

1. Observar el campo Contratos y devolver
2. Mario responde sin cambiar el dato
3. El gerente ve la marca y reabre

**Resultado obtenido:** CUMPLE - Marca "el dato no cambio": si - estado tras reabrir: Abierta

### NV-E01 - Los parametros del ano estaban mal y hay que reabrirlos

- **Actor:** Laura Metodologia (T-MET)
- **Contexto:** La UVT 2025 se aprobo mal digitada; Laura pide la reapertura y la corrige.
- **Esperado:** La lista de impacto aparece antes de aprobar; se marcan los encargos que ganan o pierden una obligacion; los presentados no se tocan y solo reciben una alerta; todo queda trazado.

**Pasos:**

1. Laura pide la reapertura y la socia la aprueba
2. Laura corrige la UVT
3. La socia aprueba sin ver el impacto: bloqueado
4. Ver el impacto y aprobar

**Resultado obtenido:** CUMPLE - Sin ver impacto: bloqueado (1) - 10 encargo(s) del AG; 2 cambian. - DEMO LOGISTICA pierde: DI - presentado con alerta y sin cambios: true

### NV-E02 - Un decreto corre el vencimiento de la DI

- **Actor:** Laura Metodologia (T-MET)
- **Contexto:** Un decreto [ficticio para la prueba] corre una semana el vencimiento de la DI.
- **Esperado:** Los vencimientos se mueven; programaciones y tareas cambian de fecha sin duplicarse; se avisa a los gerentes.

**Pasos:**

1. Reabrir el AG 2025
2. Cargar el nuevo calendario (primer dia habil 12)
3. Ver el impacto y aprobar

**Resultado obtenido:** CUMPLE - EMPRESA DEMO: 2026-09-09 > 2026-09-16 - tareas 20 > 20 (sin duplicar) - programacion DI: 2026-09-16 - avisos a gerentes: 9 - presentado sin mover: 2026-09-18

### NV-E03 - El cliente deja de estar obligado

- **Actor:** Andres Gerente (T-GER)
- **Contexto:** Con los EEFF corregidos, COMERCIAL EJEMPLO queda por debajo del tope; EMPRESA DEMO tambien, pero opera con una JNC.
- **Esperado:** Las obligaciones afectadas pasan a No aplica con soporte; el trabajo hecho se conserva; la socia decide; la operacion JNC sigue obligando a la DI.

**Pasos:**

1. Cargar los EEFF corregidos de COMERCIAL EJEMPLO
2. La socia reduce el alcance
3. Lo mismo en EMPRESA DEMO, que opera con JNC

**Resultado obtenido:** CUMPLE - COMERCIAL EJEMPLO a No aplica: DI, IL, IM (con soporte: true) - formularios intactos: true - EMPRESA DEMO sale de: nada (la DI sigue por la JNC)

### NV-E04 - Aparece tarde un vinculado no informado

- **Actor:** Andres Gerente (T-GER)
- **Contexto:** Se descubre un prestamo con una vinculada en Qatar (JNC) despues del arranque.
- **Esperado:** Matriz, rango, nodos y paquete DI quedan Desactualizado y C-ARR requiere re-aprobacion; si nace una obligacion nueva, aparece con su programacion.

**Pasos:**

1. Agregar el vinculado en INDUSTRIAS MUESTRA
2. Lo mismo en DEMO LOGISTICA, que no tenia IL

**Resultado obtenido:** CUMPLE - INDUSTRIAS MUESTRA: matriz Desactualizado, rango Desactualizado, C-ARR requiere re-aprobacion - DEMO LOGISTICA gana: IL, IM con programacion Programada

### NV-E05 - El cliente cambia de razon social

- **Actor:** Andres Gerente (T-GER)
- **Contexto:** TECNOLOGIA SIMULADA S.A.S. pasa a llamarse TECNOLOGIA SIMULADA HOLDING S.A.S. con el mismo NIT, despues de publicar la version 1.
- **Esperado:** Lo publicado conserva el nombre de su fecha; lo nuevo usa el nombre nuevo; el historial muestra el cambio.

**Pasos:**

1. Cambiar la razon social
2. Abrir la version 2
3. La socia aprueba y el gerente publica

**Resultado obtenido:** CUMPLE - Version 1 a nombre de: TECNOLOGIA SIMULADA S.A.S. - version 2 a nombre de: TECNOLOGIA SIMULADA HOLDING S.A.S. - nombres anteriores: 1

### NV-E06 - Un festivo nuevo mueve un vencimiento

- **Actor:** Laura Metodologia (T-MET)
- **Contexto:** Se declara dia civico el 15 de septiembre de 2026 [ficticio para la prueba].
- **Esperado:** Los vencimientos que contaban ese dia se corren un dia habil y la holgura se recalcula; los anteriores no cambian.

**Pasos:**

1. Reabrir el AG 2025
2. Agregar el festivo
3. Ver el impacto y aprobar

**Resultado obtenido:** CUMPLE - EMPRESA DEMO (9 sep): 2026-09-09 > 2026-09-09 - TECNOLOGIA SIMULADA: 2026-09-16 > 2026-09-17 - holgura 8 > 9

### NV-F01 - La DIAN rechaza el XML 1125

- **Actor:** Diego Documentador (T-DOC)
- **Contexto:** A cuatro dias habiles del vencimiento, la DIAN rechaza el XML de TECNOLOGIA SIMULADA (KDM-12).
- **Esperado:** La DI no pasa a Presentada; los errores salen por casilla con enlace a la celda; se cuentan los intentos y cada XML queda con su respuesta; el semaforo pasa a rojo.

**Pasos:**

1. Cargar la respuesta RECHAZADO
2. Ir a la celda del primer error
3. Corregir, regenerar y reintentar

**Resultado obtenido:** CUMPLE - Errores por casilla: si - enlace a la celda D2 - semaforo tras el rechazo: rojo - intentos: RECHAZADO, EXITOSO - DI: Pendiente

### NV-F02 - La firma electronica del cliente esta vencida

- **Actor:** Andres Gerente (T-GER)
- **Contexto:** El worker corre tres dias habiles antes del vencimiento de EMPRESA DEMO; Mario no marca la tarea.
- **Esperado:** La tarea "Verificar RUT e IFE" se crea 3 dias habiles antes; si no se marca, escala a la socia y la exposicion se ve en la cartera.

**Pasos:**

1. Correr el worker el dia de la tarea
2. Nadie la marca: avanza un dia
3. Ver la cartera

**Resultado obtenido:** CUMPLE - Tarea creada el 2026-09-04 (3 dias habiles antes del 2026-09-09) - escalada a: Sofia Socia - exposicion en la cartera: si

### NV-F03 - Acuse que no corresponde

- **Actor:** Mario Cliente (C-ADM)
- **Contexto:** Mario carga como acuse del F120 un archivo de otro NIT, otro ano y otro formulario (KDM-13).
- **Esperado:** Se comparan NIT, ano y formulario con la obligacion; se rechaza con el motivo y la DI no cambia de estado.

**Pasos:**

1. Abrir el encargo
2. Cargar el archivo de acuse

**Resultado obtenido:** CUMPLE - Motivo: NIT 999000077 (la obligacion es del 999000001); ano 2024 (la obligacion es del 2025); formulario 110 (se espera el 120) - DI: Pendiente

### NV-F04 - Llega un requerimiento de la DIAN despues de presentado

- **Actor:** Sofia Socia (T-SOC)
- **Contexto:** La DIAN notifica a FARMA DEMOSTRATIVA un requerimiento ordinario sobre el IL ya presentado.
- **Esperado:** Nace un encargo de atencion con plazo y tarea; el expediente original queda congelado; la correccion usa la tarifa posterior al requerimiento.

**Pasos:**

1. Registrar el requerimiento sobre el IL
2. Intentar cambiar el expediente: bloqueado
3. Abrir la correccion del IL

**Resultado obtenido:** CUMPLE - Encargo de atencion: ENC-25-008-R1 con plazo 2026-10-15 y 1 tarea - expediente congelado (cambio bloqueado: 1) - correccion con tarifa: req (voluntaria deshabilitada: true)

### NV-G01 - El worker estuvo caido diez dias

- **Actor:** Andres Gerente (T-GER)
- **Contexto:** El worker no corrio del 15 al 25 de julio; al volver, varias programaciones estan vencidas.
- **Esperado:** Cada disparo vencido sale una sola vez, marcado tardio con su fecha; lo que ya no tiene sentido (la etapa paso) se ofrece para omitir; correrlo otra vez no duplica.

**Pasos:**

1. Correr el worker al volver
2. Omitir el disparo que ya no aplica
3. Correr el worker otra vez

**Resultado obtenido:** CUMPLE - Disparos tardios: 3 de 3 (T-PT-0021 le tocaba 2026-07-19, T-PT-0022 le tocaba 2026-07-23, T-PT-0023 le tocaba 2026-07-24) - omitido: Omitida - ofrecido: Por revisar - segunda corrida: 0 tareas nuevas

### NV-G02 - Un flujo se dispara dos veces

- **Actor:** Andres Gerente (T-GER)
- **Contexto:** Tras un error de red, el disparo del flujo de DEMO ZONA FRANCA se reintenta sin saber que el primero si llego.
- **Esperado:** Sale una sola tarea; la llave es encargo + obligacion + programacion.

**Pasos:**

1. Disparar la programacion
2. Se pierde la respuesta y el disparo se reintenta

**Resultado obtenido:** CUMPLE - Tareas de la DI: 1 - reintentos absorbidos: 1 - llave: enc-9|DI|pg-enc-9-DI

### NV-G03 - Alguien archiva la tarea que creo el flujo

- **Actor:** Andres Gerente (T-GER)
- **Contexto:** Un usuario archiva en el tablero la tarjeta de EMPRESA DEMO.
- **Esperado:** El encargo muestra la alerta de tarea archivada; restaurar la devuelve con su historial; nunca se borra.

**Pasos:**

1. Abrir la tarea en el tablero y archivarla
2. Abrir el encargo: alerta
3. Restaurarla

**Resultado obtenido:** CUMPLE - En el tablero tras archivar: false - la tarea sigue existiendo: true - restaurada con historial: true - de vuelta en el tablero: true

### NV-G04 - La IA no responde o inventa una cifra

- **Actor:** Diego Documentador (T-DOC)
- **Contexto:** El proveedor de IA agota el tiempo; en el segundo intento el borrador del 2.2 trae una cifra sin fuente.
- **Esperado:** El error no deja el nodo a medias; la cifra queda marcada y bloquea aprobar; cada intento queda en AiUsageLog.

**Pasos:**

1. Guardar el F-C3
2. El proveedor de IA va a fallar
3. Pedir el borrador del 2.2: error
4. Reintentar, aceptar e intentar aprobar

**Resultado obtenido:** CUMPLE - Tras el error el nodo quedo igual: true - AiUsageLog: Tiempo agotado, Borrador con cifra sin fuente - 2.2 En revision (aprobar bloqueado por la marca)

### NV-G05 - Una subida grande falla a la mitad

- **Actor:** Mario Cliente (C-ADM)
- **Contexto:** La conexion se cae al 50 % de los EEFF de 60 MB.
- **Esperado:** No queda un archivo incompleto cargado; la subida se reanuda y la huella se verifica al final.

**Pasos:**

1. Subir el archivo y cortar la conexion
2. Reanudar

**Resultado obtenido:** CUMPLE - Con el corte: archivos 0, campo vacio - reanudada desde 30 MB - huella verificada: true - archivos al final: 1

## Actores

| Codigo | Persona (ficticia) | Que hace |
|---|---|---|
| T-MET | Laura Metodologia | Responsable de metodologia: propone parametros del ano, define sujecion |
| T-GER | Andres Gerente | Gerente del encargo: crea encargos, revisa formularios, programa flujos |
| T-SOC | Sofia Socia | Socia: aprueba parametros y emision (C-EMI); unica que firma |
| T-DOC | Diego Documentador | Arma matriz, vinculados, analisis economico y paquete 1125 |
| T-QA | Carla Calidad | Revisora de calidad: registra hallazgos con RI-nn |
| C-ADM | Mario Cliente / Elena Comercial / Tatiana Cliente | Administrador del cliente: diligencia y envia F1 a F4 desde su portal |
| C-COL | Paula Colaboradora | Colaboradora del cliente: diligencia formularios asignados |
