# Casos de uso simulados - Modulo Precios de Transferencia (Capa 12)

> SIMULACION: modulo en diseno, no construido. Datos ficticios (FIRMA DEMO PT, EMPRESA DEMO S.A.S., NIT 999.000.0xx). Presentar ante la DIAN, correos, IA y publicaciones son simulados. Cifras legales con su fuente; las marcadas [Verificar] deben confirmarse con la norma vigente.

Maqueta: `maqueta/index.html` (abrir en el navegador; pestana **Simulador de casos**). Cada caso restaura el estado base, mueve la interfaz real con un cursor simulado y verifica el resultado esperado. Enlace directo a un caso: `index.html#caso=A01`.

Fecha simulada base: 15/07/2026 (AG 2025, UVT 2025 = 49.799). Resultado de la ultima corrida automatica: **60 de 60 cumplen**.

## Indice

| Caso | Grupo | Titulo | Actor | Resultado |
|---|---|---|---|---|
| A01 | Alta y configuraci\xf3n | Crear un encargo para un cliente nuevo | T-GER | CUMPLE |
| A02 | Alta y configuraci\xf3n | Bloqueo por par\xe1metros del a\xf1o sin aprobar (RN-PT-01) | T-GER | CUMPLE |
| A03 | Alta y configuraci\xf3n | Aprobar par\xe1metros AG 2026 con segregaci\xf3n | T-MET | CUMPLE |
| A04 | Alta y configuraci\xf3n | Autogesti\xf3n: la empresa se gestiona a s\xed misma | T-GER | CUMPLE |
| A05 | Grilla | Todo el poder de la grilla: filtro guardado, agrupar, ordenar y marcar | T-SOC | CUMPLE |
| B01 | Sujeci\xf3n y obligaciones | Una empresa peque\xf1a con operaci\xf3n JNC queda obligada a declarar | T-MET | CUMPLE |
| B02 | Sujeci\xf3n y obligaciones | El pr\xe9stamo se mide por el principal, no por los intereses | T-DOC | CUMPLE |
| B03 | Sujeci\xf3n y obligaciones | Vencimiento por \xfaltimo d\xedgito del NIT | T-GER | CUMPLE |
| B04 | Sujeci\xf3n y obligaciones | Matriz colombiana grande: presenta el informe pa\xeds por pa\xeds | T-MET | CUMPLE |
| C01 | Formularios del cliente | El cliente diligencia F1 y lo env\xeda | C-ADM | CUMPLE |
| C02 | Formularios del cliente | La firma devuelve F2 con observaci\xf3n | T-GER | CUMPLE |
| C03 | Formularios del cliente | Tasa del pr\xe9stamo con error de escala x1.000 (RN-PT-51) | C-ADM | CUMPLE |
| C04 | Formularios del cliente | La firma acepta los 4 formularios: pasa la compuerta C-ARR | T-GER | CUMPLE |
| C05 | Formularios del cliente | Invitado externo sin vencimiento no se crea (RN-PT-98) | T-GER | CUMPLE |
| D01 | Matriz de operaciones | Importar Excel con tasa x1.000 y corregirla | T-DOC | CUMPLE |
| D02 | Matriz de operaciones | Vinculado sin Tax ID bloquea el paquete 1125 | T-DOC | CUMPLE |
| E01 | An\xe1lisis econ\xf3mico | Rango intercuartil literal y ajuste a la mediana | T-DOC | CUMPLE |
| E02 | An\xe1lisis econ\xf3mico | Rechazar un comparable con motivo recalcula el rango | T-DOC | CUMPLE |
| E03 | An\xe1lisis econ\xf3mico | Compuerta C-EXT: justificaci\xf3n del m\xe9todo y fuente de comparables | T-DOC | CUMPLE |
| F01 | Programador y tablero | El worker dispara los flujos al llegar la fecha | T-GER | CUMPLE |
| F02 | Programador y tablero | Cambiar los d\xedas antes, pausar y disparar ahora | T-GER | CUMPLE |
| F03 | Programador y tablero | El tablero bloquea avanzar sin compuerta | T-GER | CUMPLE |
| F04 | Programador y tablero | El flujo crea la tarea en el tablero del sistema y se abre con su flujo | T-GER | CUMPLE |
| F05 | Programador y tablero | El avance de la tarea respeta la compuerta del flujo | T-GER | CUMPLE |
| F06 | Programador y tablero | Dise\xf1ador de flujos: la compuerta C-ARR sale por Aprobado o Devuelto | T-GER | CUMPLE |
| F07 | Programador y tablero | Constructor de formularios: el F2 trae la regla de la tasa | T-GER | CUMPLE |
| G01 | Calidad y emisi\xf3n | Hallazgo sin RI-nn no se guarda; con RI pone el sem\xe1foro en rojo | T-QA | CUMPLE |
| G02 | Calidad y emisi\xf3n | C-EMI: solo el socio aprueba y nunca con hallazgo A abierto | T-DOC | CUMPLE |
| G03 | Calidad y emisi\xf3n | Presentar ante la DIAN (simulado) y cargar acuses | T-SOC | CUMPLE |
| G04 | Calidad y emisi\xf3n | Presentaci\xf3n extempor\xe1nea y exposici\xf3n a sanci\xf3n | T-SOC | CUMPLE |
| H01 | Roles y portal | El cliente solo ve lo suyo y no ve borradores ni compuertas | C-ADM | CUMPLE |
| H02 | Roles y portal | KPIs y sem\xe1foro de la cartera | T-SOC | CUMPLE |
| A06 | Alta y configuraci\xf3n | El encargo nuevo nace en Borrador con su \xe1rbol de secciones e insumos | T-GER | CUMPLE |
| A07 | Alta y configuraci\xf3n | La socia activa el encargo: aviso sin cifras y tarjetas en el tablero | T-SOC | CUMPLE |
| A08 | Alta y configuraci\xf3n | Biblioteca v4: el subt\xedtulo nuevo solo llega a los encargos nuevos | T-MET | CUMPLE |
| A09 | Alta y configuraci\xf3n | Festivos, JNC y tarifas de sanci\xf3n por a\xf1o (E1) | T-MET | CUMPLE |
| C06 | Formularios del cliente | Brecha declarada: el documento no existe y se dice por qu\xe9 | C-ADM | CUMPLE |
| C07 | Formularios del cliente | Observaci\xf3n por campo: abierta, respondida y cerrada | T-GER | CUMPLE |
| C08 | Formularios del cliente | F2 por plantilla Excel: resumen de lo le\xeddo antes de confirmar | C-ADM | CUMPLE |
| C09 | Formularios del cliente | EEFF de 60 MB y anexos con hoja de otro cliente: RI-nn, SHA-256 y alerta | C-ADM | CUMPLE |
| C10 | Formularios del cliente | C-ARR: la socia no aprueba con un F4 vac\xedo; con todo aceptado s\xed | T-SOC | CUMPLE |
| D03 | Matriz de operaciones | Validaciones V1 a V3 con la celda exacta | T-DOC | CUMPLE |
| D04 | Matriz de operaciones | Paquete 1125: totales de las casillas 27 a 33 y XML de ejemplo | T-DOC | CUMPLE |
| E04 | An\xe1lisis econ\xf3mico | F-C3 sin justificaci\xf3n o sin descarte no se guarda | T-DOC | CUMPLE |
| E05 | An\xe1lisis econ\xf3mico | El ajuste va a la casilla 86 del formato 1125 | T-DOC | CUMPLE |
| E06 | An\xe1lisis econ\xf3mico | Cambia el rango: el 3.10, el 4, el resumen y el paquete DI quedan Desactualizados | T-DOC | CUMPLE |
| G05 | Documento | Panel de la secci\xf3n y borrador IA con una cifra sin fuente marcada | T-DOC | CUMPLE |
| G06 | Documento | Verificaci\xf3n cruzada: el cotejo AL-DI encuentra otro m\xe9todo en la DI | T-DOC | CUMPLE |
| G07 | Documento | Un residuo "F3.1" bloquea C-EMI hasta quitarlo | T-DOC | CUMPLE |
| G08 | Calidad y emisi\xf3n | Solo Calidad cierra un hallazgo y con evidencia; sem\xe1foro A rojo, B amarillo, C verde | T-GER | CUMPLE |
| G09 | Calidad y emisi\xf3n | La socia aprueba C-EMI y el gerente publica una versi\xf3n inmutable | T-SOC | CUMPLE |
| G10 | Calidad y emisi\xf3n | El mismo hallazgo en 3 encargos propone cambiar la plantilla | T-QA | CUMPLE |
| H03 | Roles y portal | Primer ingreso: invitaci\xf3n de 72 h, MFA y autorizaci\xf3n de datos | C-ADM | CUMPLE |
| H04 | Roles y portal | La invitaci\xf3n vence a las 72 horas | C-ADM | CUMPLE |
| H05 | Roles y portal | La administradora invita a su equipo por secciones; un externo sin fecha se rechaza | C-ADM | CUMPLE |
| H06 | Roles y portal | La colaboradora solo ve sus secciones y no abre archivos de otro cliente | C-COL | CUMPLE |
| H07 | Roles y portal | Entregables: enlace de 15 minutos y descarga en la bit\xe1cora | C-ADM | CUMPLE |
| H08 | Roles y portal | El cliente ve el estado por obligaci\xf3n y carga los acuses | C-ADM | CUMPLE |
| H09 | Roles y portal | Cartera de la socia: etapas, vencimientos y rojo por holgura negativa | T-SOC | CUMPLE |
| H10 | Roles y portal | Exposici\xf3n por presentar la DI 12 d\xedas h\xe1biles tarde | T-GER | CUMPLE |

## Alta y configuraci\xf3n

### A01 - Crear un encargo para un cliente nuevo

- **Actor:** Andr\xe9s Gerente (T-GER)
- **Contexto:** El gerente registra un cliente con NIT y DV, sus vinculados, cifras y operaciones; el sistema calcula las obligaciones y programa los flujos.
- **Esperado:** Encargo creado con DI, IL, IM y CbC (notifica) y 4 programaciones; DV err\xf3neo bloqueado.

**Pasos:**

1. Abrir el asistente Nuevo encargo
2. Escribir la raz\xf3n social
3. Escribir el NIT 999000011: el DV se calcula solo
4. Digitar un DV equivocado (0) y pulsar Siguiente: se bloquea
5. Corregir el DV con el valor del m\xf3dulo 11
6. Agregar un vinculado en Estados Unidos con Tax ID
7. Pasar a cifras del a\xf1o
8. Patrimonio $ 6.000 millones e ingresos $ 4.000 millones: se convierten a UVT
9. Siguiente y registrar compra de inventarios por $ 2.500 millones
10. Ver las obligaciones calculadas con su fuente
11. Ver la programaci\xf3n de flujos (d\xedas antes y responsables)
12. Crear el encargo

**Resultado obtenido:** CUMPLE - ENC-25-011: DI,IL,IM,CBC \xb7 4 programaciones \xb7 vence 09/09/2026

### A02 - Bloqueo por par\xe1metros del a\xf1o sin aprobar (RN-PT-01)

- **Actor:** Andr\xe9s Gerente (T-GER)
- **Contexto:** Se intenta crear un encargo del AG 2026 cuyos par\xe1metros est\xe1n en borrador.
- **Esperado:** El asistente se detiene en el paso 3 con el aviso RN-PT-01.

**Pasos:**

1. Abrir el asistente
2. Elegir el cliente COMERCIAL EJEMPLO
3. Cambiar el a\xf1o gravable a 2026 (borrador)
4. Siguiente: vinculados
5. El paso 3 muestra el bloqueo
6. Intentar seguir

**Resultado obtenido:** CUMPLE - Paso actual: 3 \xb7 bloqueo visible: true

### A03 - Aprobar par\xe1metros AG 2026 con segregaci\xf3n

- **Actor:** Laura Metodolog\xeda (T-MET)
- **Contexto:** La responsable de metodolog\xeda ajusta la UVT 2026 e intenta aprobar; solo el socio puede hacerlo.
- **Esperado:** Metodolog\xeda no aprueba; la socia aprueba y el a\xf1o queda Aprobado.

**Pasos:**

1. Ir a Par\xe1metros del a\xf1o
2. Editar la UVT 2026
3. Intentar aprobar como metodolog\xeda: bloqueado
4. Entrar como la socia (T-SOC)
5. Aprobar los par\xe1metros

**Resultado obtenido:** CUMPLE - AG 2026: Aprobado por Sof\xeda Socia

### A04 - Autogesti\xf3n: la empresa se gestiona a s\xed misma

- **Actor:** Andr\xe9s Gerente (T-GER)
- **Contexto:** Se cambia del modo firma (varios clientes) al modo empresa: solo se ven las entidades propias.
- **Esperado:** En autogesti\xf3n la grilla muestra 3 encargos (EMPRESA DEMO y dos entidades del grupo).

**Pasos:**

1. Modo firma: la grilla muestra todos los clientes
2. Cambiar a Mi empresa \xb7 autogesti\xf3n
3. Ver las entidades del grupo
4. Volver a encargos

**Resultado obtenido:** CUMPLE - Modo propia \xb7 3 encargos visibles

## Grilla

### A05 - Todo el poder de la grilla: filtro guardado, agrupar, ordenar y marcar

- **Actor:** Sof\xeda Socia (T-SOC)
- **Contexto:** La socia aplica el filtro guardado "Rojos y amarillos", agrupa por etapa y marca una fila.
- **Esperado:** Quedan solo los encargos en rojo o amarillo agrupados por etapa; la fila marcada conserva su color.

**Pasos:**

1. Abrir el men\xfa de filtros guardados
2. Aplicar "Rojos y amarillos" (condici\xf3n O)
3. Agrupar por etapa
4. Marcar en rojo la fila de SERVICIOS PRUEBA
5. Ver el conteo y subtotales del grupo

**Resultado obtenido:** CUMPLE - 2 encargos (ENC-25-003 amarillo, ENC-25-004 rojo)

## Sujeci\xf3n y obligaciones

### B01 - Una empresa peque\xf1a con operaci\xf3n JNC queda obligada a declarar

- **Actor:** Laura Metodolog\xeda (T-MET)
- **Contexto:** AGRO FICTICIO no supera topes. Se cambia el pa\xeds del vinculado a Bahamas (lista JNC).
- **Esperado:** Pasa a estar obligada a DI por ET 260-7, aunque no supere 100.000 / 61.000 UVT.

**Pasos:**

1. Abrir el encargo de AGRO FICTICIO
2. Ver que hoy no tiene obligaciones
3. Ir a Vinculados
4. Cambiar el pa\xeds a Bahamas
5. Volver al resumen: DI obligatoria por JNC

**Resultado obtenido:** CUMPLE - DI: true \xb7 Operaciones con jurisdicci\xf3n no cooperante

### B02 - El pr\xe9stamo se mide por el principal, no por los intereses

- **Actor:** Diego Documentador (T-DOC)
- **Contexto:** EMPRESA DEMO paga intereses por $ 95 millones sobre un principal de $ 1.800 millones (36.145 UVT). Se corrige el principal a $ 2.500 millones.
- **Esperado:** El tipo 42 pasa de "Solo se declara" a "Documenta en IL" (50.202 UVT > 45.000).

**Pasos:**

1. Abrir EMPRESA DEMO \xb7 Resumen
2. Ir a la matriz de operaciones
3. Cambiar el principal del pr\xe9stamo a $ 2.500 millones
4. Ver la sujeci\xf3n por tipo en el resumen

**Resultado obtenido:** CUMPLE - Tipo 42: 50.202 UVT \xb7 documenta

### B03 - Vencimiento por \xfaltimo d\xedgito del NIT

- **Actor:** Andr\xe9s Gerente (T-GER)
- **Contexto:** El calendario calcula el d\xeda h\xe1bil de septiembre de 2026 seg\xfan el \xfaltimo d\xedgito (1 = 7.\xba h\xe1bil ... 0 = 16.\xba).
- **Esperado:** NIT terminado en 4 vence el 14/09/2026; en 1 el 09/09/2026; en 0 el 22/09/2026; CbC el 15/12/2026.

**Pasos:**

1. Abrir el calendario
2. Ver la tabla de plazos por d\xedgito
3. Saltar a diciembre: pa\xeds por pa\xeds

**Resultado obtenido:** CUMPLE - d\xedgito 4: 14/09/2026 \xb7 1: 09/09/2026 \xb7 0: 22/09/2026 \xb7 CbC: 15/12/2026

### B04 - Matriz colombiana grande: presenta el informe pa\xeds por pa\xeds

- **Actor:** Laura Metodolog\xeda (T-MET)
- **Contexto:** FARMA DEMOSTRATIVA es matriz colombiana con ingresos consolidados de $ 4,4 billones (> 81.000.000 UVT).
- **Esperado:** CbC en modo Presenta (no solo notifica) e IM obligatorio.

**Pasos:**

1. Abrir FARMA DEMOSTRATIVA
2. Leer la tarjeta CbC y su fuente

**Resultado obtenido:** CUMPLE - CbC: Presenta \xb7 IM: true

## Formularios del cliente

### C01 - El cliente diligencia F1 y lo env\xeda

- **Actor:** Mario Cliente (C-ADM)
- **Contexto:** Mario (cliente) entra a su portal, abre F1, digita un DV equivocado, lo corrige, adjunta el organigrama y env\xeda.
- **Esperado:** F1 queda Enviado con la declaraci\xf3n de veracidad; el organigrama recibe RI-nn y huella; el DV err\xf3neo se se\xf1al\xf3 en vivo.

**Pasos:**

1. El cliente ve su portal "Le faltan..."
2. Abrir F1
3. Digitar DV 9 (incorrecto)
4. Corregir el DV
5. Adjuntar el organigrama (simulado)
6. Enviar a la firma
7. Marcar la declaraci\xf3n de veracidad y confirmar

**Resultado obtenido:** CUMPLE - F1: Enviado

### C02 - La firma devuelve F2 con observaci\xf3n

- **Actor:** Andr\xe9s Gerente (T-GER)
- **Contexto:** El gerente revisa F2 enviado y lo devuelve; el cliente ve la observaci\xf3n en su portal.
- **Esperado:** F2 Devuelto con la observaci\xf3n visible para el cliente.

**Pasos:**

1. Abrir EMPRESA DEMO \xb7 Formularios
2. Abrir F2 (Enviado)
3. Devolver con observaci\xf3n
4. Escribir la observaci\xf3n y guardar
5. Entrar como el cliente y ver su portal

**Resultado obtenido:** CUMPLE - F2: Devuelto \xb7 Falta el contrato del pr\xe9stamo con Grupo Demo Holdings

### C03 - Tasa del pr\xe9stamo con error de escala x1.000 (RN-PT-51)

- **Actor:** Mario Cliente (C-ADM)
- **Contexto:** Con F2 devuelto, el cliente escribe la tasa 6800 (quiso decir 6,8 %).
- **Esperado:** El campo se marca en rojo y no deja enviar; con 6,8 se env\xeda.

**Pasos:**

1. Abrir F2 devuelto
2. La matriz y los contratos ya est\xe1n en el expediente (RI-nn y huella)
3. Escribir la tasa 6800
4. Intentar enviar: bloqueado
5. Corregir a 6,8 y enviar
6. Confirmar con la declaraci\xf3n de veracidad

**Resultado obtenido:** CUMPLE - F2: Enviado \xb7 tasa 6,8

### C04 - La firma acepta los 4 formularios: pasa la compuerta C-ARR

- **Actor:** Andr\xe9s Gerente (T-GER)
- **Contexto:** El cliente envi\xf3 todo; el gerente acepta F1 a F4.
- **Esperado:** Con los 4 aceptados el encargo pasa a Validaci\xf3n (C-ARR); la socia aprueba la compuerta y pasa a An\xe1lisis.

**Pasos:**

1. Abrir EMPRESA DEMO \xb7 Formularios
2. Aceptar F1
3. Aceptar F2
4. Aceptar F3
5. Aceptar F4 y ver la compuerta
6. La socia aprueba C-ARR

**Resultado obtenido:** CUMPLE - C-ARR OK \xb7 etapa An\xe1lisis

### C05 - Invitado externo sin vencimiento no se crea (RN-PT-98)

- **Actor:** Andr\xe9s Gerente (T-GER)
- **Contexto:** Se invita a un auditor externo a ver los formularios.
- **Esperado:** Sin fecha de vencimiento se bloquea; con fecha se env\xeda la invitaci\xf3n (simulada).

**Pasos:**

1. Abrir EMPRESA DEMO \xb7 Formularios
2. Invitar colaborador externo
3. Guardar sin fecha: bloqueado
4. Poner vencimiento 30/09/2026 y guardar

**Resultado obtenido:** CUMPLE - Invitado externo auditor@externo.test hasta 2026-09-30

## Matriz de operaciones

### D01 - Importar Excel con tasa x1.000 y corregirla

- **Actor:** Diego Documentador (T-DOC)
- **Contexto:** Se importa la matriz desde Excel; trae un pr\xe9stamo con tasa 720 %.
- **Esperado:** Aparece la alerta RN-PT-51 en la celda de tasa; corregida a 7,2 desaparece.

**Pasos:**

1. Abrir EMPRESA DEMO \xb7 Matriz
2. Importar Excel (simulado)
3. Ver la validaci\xf3n RN-PT-51
4. Corregir la tasa a 7,2

**Resultado obtenido:** CUMPLE - Sin alertas de escala

### D02 - Vinculado sin Tax ID bloquea el paquete 1125

- **Actor:** Diego Documentador (T-DOC)
- **Contexto:** Demo Envases M\xe9xico no tiene Tax ID: es error A de la matriz.
- **Esperado:** El paquete 1125 no se genera; con el Tax ID se genera (simulado).

**Pasos:**

1. Abrir EMPRESA DEMO \xb7 Matriz
2. Intentar generar el paquete 1125
3. Ir a Vinculados y escribir el Tax ID
4. Generar el paquete 1125

**Resultado obtenido:** CUMPLE - Paquete 1125 generado (simulado): 5 registros y totales 27-33

## An\xe1lisis econ\xf3mico

### E01 - Rango intercuartil literal y ajuste a la mediana

- **Actor:** Diego Documentador (T-DOC)
- **Contexto:** 10 comparables aceptados (uno rechazado). La parte analizada obtuvo 3,00 %.
- **Esperado:** Q1 4,30 \xb7 mediana 7,15 \xb7 Q3 9,45; fuera del rango: ajuste a la mediana (casilla 86).

**Pasos:**

1. Abrir EMPRESA DEMO \xb7 An\xe1lisis econ\xf3mico
2. Ver el rango con los pasos del DUR
3. Ver el ajuste calculado

**Resultado obtenido:** CUMPLE - Q1 4,30 \xb7 Med 7,15 \xb7 Q3 9,45

### E02 - Rechazar un comparable con motivo recalcula el rango

- **Actor:** Diego Documentador (T-DOC)
- **Contexto:** Se rechaza "Comparable Diez Inc." (14,00 %) por funciones distintas.
- **Esperado:** Con 9 valores la mediana pasa a 6,80 y el motivo queda en la bit\xe1cora.

**Pasos:**

1. Abrir el an\xe1lisis econ\xf3mico
2. Rechazar Comparable Diez Inc.
3. Escribir el motivo

**Resultado obtenido:** CUMPLE - 9 comparables \xb7 mediana 6,80

### E03 - Compuerta C-EXT: justificaci\xf3n del m\xe9todo y fuente de comparables

- **Actor:** Diego Documentador (T-DOC)
- **Contexto:** INDUSTRIAS MUESTRA tiene comparables pero falta justificar el m\xe9todo (RN-PT-61).
- **Esperado:** Con la justificaci\xf3n C-EXT pasa; un comparable sin fuente la vuelve a bloquear (RN-PT-65).

**Pasos:**

1. Abrir INDUSTRIAS MUESTRA \xb7 An\xe1lisis
2. Escribir la justificaci\xf3n con los 4 criterios
3. Descartar los dem\xe1s m\xe9todos (motivos tipo) y guardar el F-C3
4. C-EXT en verde
5. Agregar un comparable sin fuente

**Resultado obtenido:** CUMPLE - C-EXT: Comparables sin fuente o fecha (RN-PT-65)

## Programador y tablero

### F01 - El worker dispara los flujos al llegar la fecha

- **Actor:** Andr\xe9s Gerente (T-GER)
- **Contexto:** Se adelanta el reloj simulado 10 d\xedas: las programaciones de DI que vencen en septiembre se disparan 60 d\xedas antes.
- **Esperado:** Se crean tareas nuevas en el tablero y las programaciones pasan a Disparada.

**Pasos:**

1. Ir al programador
2. Ver las que esperan disparo
3. Adelantar el reloj 10 d\xedas (worker diario)
4. Ver las tarjetas nuevas en el tablero

**Resultado obtenido:** CUMPLE - 5 flujo(s) disparado(s): FLW-PT-DI ENC-25-004, FLW-PT-DI ENC-25-006, FLW-PT-DI ENC-25-007, FLW-PT-DI ENC-25-009, FLW-PT-DI ENC-25-010

### F02 - Cambiar los d\xedas antes, pausar y disparar ahora

- **Actor:** Andr\xe9s Gerente (T-GER)
- **Contexto:** La programaci\xf3n CbC de EMPRESA DEMO dispara 30 d\xedas antes; se cambia a 150 y se dispara manualmente.
- **Esperado:** Nueva fecha de disparo; al disparar se crea la tarea CbC.

**Pasos:**

1. Abrir la programaci\xf3n CbC de EMPRESA DEMO
2. Cambiar a 150 d\xedas antes y guardar
3. Disparar ahora desde el men\xfa contextual

**Resultado obtenido:** CUMPLE - D\xedas antes 150 \xb7 Disparada \xb7 tarea T-PT-0021

### F03 - El tablero bloquea avanzar sin compuerta

- **Actor:** Andr\xe9s Gerente (T-GER)
- **Contexto:** Se intenta arrastrar la tarea IL de EMPRESA DEMO de "Insumos del cliente" a "An\xe1lisis" sin que el cliente haya enviado todo.
- **Esperado:** Movimiento rechazado con el motivo (RN-PT-40 / C-ARR) y registrado en la bit\xe1cora.

**Pasos:**

1. Ir al tablero de tareas
2. Arrastrar la tarjeta IL de EMPRESA DEMO a An\xe1lisis

**Resultado obtenido:** CUMPLE - Columna Insumos del cliente \xb7 Intento bloqueado de mover T-PT-0002 a An\xe1lisis: El cliente no ha enviado F1, F3, F4 (RN-PT-40)

### F04 - El flujo crea la tarea en el tablero del sistema y se abre con su flujo

- **Actor:** Andr\xe9s Gerente (T-GER)
- **Contexto:** Se dispara la programaci\xf3n CbC de EMPRESA DEMO. La tarea cae en el tablero del sistema (Administrar actividades) y se abre en el modal de tarea con el diagrama BPMN y sus formularios vinculados.
- **Esperado:** Tarjeta nueva en el tablero PRY-0071; la tarea muestra el flujo FLW-PT-CBC con la etapa actual y el formulario F1 (FORX-201) del constructor.

**Pasos:**

1. Disparar la programaci\xf3n CbC de EMPRESA DEMO
2. Ver la tarjeta nueva en el tablero del sistema
3. Abrir la tarea: diagrama del flujo con la etapa actual
4. Pesta\xf1a Aplicaciones: formularios vinculados del constructor

**Resultado obtenido:** CUMPLE - T-PT-0021 en PRY-0071 \xb7 formularios vinculados: FORX-201 \xb7 En diligenciamiento

### F05 - El avance de la tarea respeta la compuerta del flujo

- **Actor:** Andr\xe9s Gerente (T-GER)
- **Contexto:** Desde el modal de la tarea IL de EMPRESA DEMO se intenta poner el Avance en "An\xe1lisis" sin que el cliente haya enviado todo.
- **Esperado:** El sistema rechaza el cambio con el motivo de la compuerta (RN-PT-40 / C-ARR), la tarjeta no se mueve y queda en la bit\xe1cora.

**Pasos:**

1. Abrir la tarea IL de EMPRESA DEMO
2. Cambiar el Avance a An\xe1lisis

**Resultado obtenido:** CUMPLE - Columna Insumos del cliente \xb7 Intento bloqueado de mover T-PT-0002 a An\xe1lisis: El cliente no ha enviado F1, F3, F4 (RN-PT-40)

### F06 - Dise\xf1ador de flujos: la compuerta C-ARR sale por Aprobado o Devuelto

- **Actor:** Andr\xe9s Gerente (T-GER)
- **Contexto:** Se abre el flujo FLW-PT-IL en el dise\xf1ador BPMN del sistema (m\xf3dulo 000291) y se toca el nodo de la compuerta C-ARR.
- **Esperado:** El panel Detalle de actividad muestra tipo Aprobaci\xf3n (gateway), cargo T-SOC y las dos reglas de salida: Aprobado hacia el an\xe1lisis y Devuelto hacia Solicitar insumos.

**Pasos:**

1. Ir a Flujos del proceso
2. Abrir FLW-PT-IL en el dise\xf1ador
3. Tocar la compuerta C-ARR

**Resultado obtenido:** CUMPLE - Nodo: Validar insumos (compuerta C-ARR) \xb7 salidas Aprobado / Devuelto

### F07 - Constructor de formularios: el F2 trae la regla de la tasa

- **Actor:** Andr\xe9s Gerente (T-GER)
- **Contexto:** Se abre el F2 en el constructor de formularios del sistema (motor EAV, m\xf3dulo 000131) y se revisan las reglas del campo de la tasa del pr\xe9stamo.
- **Esperado:** El campo es condicional (visible si hay pr\xe9stamos) y valida el rango de la tasa (RN-PT-51).

**Pasos:**

1. Ir a Formularios
2. Abrir F2 en el constructor
3. Seleccionar el campo Tasa pactada
4. Ver la pesta\xf1a Reglas

**Resultado obtenido:** CUMPLE - Tasa pactada: visible si hay pr\xe9stamos con vinculados \xb7 validaci\xf3n RN-PT-51 (alerta si es mayor que 100 o menor que 0,001)

## Calidad y emisi\xf3n

### G01 - Hallazgo sin RI-nn no se guarda; con RI pone el sem\xe1foro en rojo

- **Actor:** Carla Calidad (T-QA)
- **Contexto:** La revisora de calidad registra un hallazgo A sobre INDUSTRIAS MUESTRA.
- **Esperado:** Sin RI-nn se rechaza (RN-PT-91); con RI-07 se guarda y el sem\xe1foro pasa a rojo (RN-PT-92).

**Pasos:**

1. Abrir INDUSTRIAS MUESTRA
2. Nuevo hallazgo
3. Escribir la descripci\xf3n sin RI y guardar: rechazado
4. Elegir el tipo AL-DI y la evidencia RI-07, y guardar

**Resultado obtenido:** CUMPLE - Sem\xe1foro rojo \xb7 2 hallazgos

### G02 - C-EMI: solo el socio aprueba y nunca con hallazgo A abierto

- **Actor:** Diego Documentador (T-DOC)
- **Contexto:** SERVICIOS PRUEBA tiene un hallazgo A abierto. El documentador intenta aprobar; luego la socia.
- **Esperado:** Documentador rechazado; socia bloqueada por el hallazgo; Diego corrige la DI y verifica (Candidato); Calidad cierra con evidencia; con el F-C3 guardado la socia aprueba.

**Pasos:**

1. Abrir SERVICIOS PRUEBA como documentador
2. Intentar aprobar la emisi\xf3n
3. Entrar como la socia e intentar aprobar
4. La socia intenta cerrar el hallazgo: solo Calidad
5. Diego corrige la fila 2 de la matriz a CA
6. Verificaci\xf3n cruzada: documento en Candidato
7. Carla (Calidad) cierra el hallazgo con evidencia
8. La socia guarda el F-C3 (justificaci\xf3n y descarte)
9. Aprobar la emisi\xf3n

**Resultado obtenido:** CUMPLE - Aprobado por: Sof\xeda Socia \xb7 etapa Aprobaci\xf3n (C-EMI)

### G03 - Presentar ante la DIAN (simulado) y cargar acuses

- **Actor:** Sof\xeda Socia (T-SOC)
- **Contexto:** TECNOLOG\xcdA SIMULADA est\xe1 lista: la socia aprueba y presenta.
- **Esperado:** DI, IL e IM Presentadas y CbC Notificada con acuse simulado; tareas en Presentado.

**Pasos:**

1. Abrir TECNOLOG\xcdA SIMULADA
2. Aprobar la emisi\xf3n (C-EMI)
3. Presentar (simulado)
4. Ver los acuses en el panel lateral

**Resultado obtenido:** CUMPLE - DI Presentada \xb7 Acuse DIAN 91175478 (simulado)

### G04 - Presentaci\xf3n extempor\xe1nea y exposici\xf3n a sanci\xf3n

- **Actor:** Sof\xeda Socia (T-SOC)
- **Contexto:** El reloj llega al 25/09/2026 y COMERCIAL EJEMPLO (vence 10/09) se presenta tarde.
- **Esperado:** La bit\xe1cora marca EXTEMPOR\xc1NEA y la calculadora B1 muestra la exposici\xf3n con su tope y fuente.

**Pasos:**

1. Abrir COMERCIAL EJEMPLO (vencido)
2. Aprobar y presentar tarde (simulado)
3. Ir a Sanciones: B1 con 15 d\xedas de retraso
4. Activar la reducci\xf3n del 50 %

**Resultado obtenido:** CUMPLE - Exposici\xf3n $ 1.505.000 (sin tope)

## Roles y portal

### H01 - El cliente solo ve lo suyo y no ve borradores ni compuertas

- **Actor:** Mario Cliente (C-ADM)
- **Contexto:** Mario (cliente de EMPRESA DEMO) entra: portal con su encargo; la ficha muestra solo Resumen, Formularios y Flujos.
- **Esperado:** 1 encargo visible, 3 pesta\xf1as, sin compuertas; no puede crear encargos (RN-PT-95).

**Pasos:**

1. Portal del cliente
2. Abrir el encargo
3. Ver pesta\xf1as disponibles
4. Intentar crear un encargo

**Resultado obtenido:** CUMPLE - 1 encargo \xb7 3 pesta\xf1as \xb7 0 compuertas visibles

### H02 - KPIs y sem\xe1foro de la cartera

- **Actor:** Sof\xeda Socia (T-SOC)
- **Contexto:** La socia revisa la cartera: clic en el KPI "Sem\xe1foro rojo".
- **Esperado:** Solo queda SERVICIOS PRUEBA (hallazgo A abierto).

**Pasos:**

1. Ver los KPIs de la cartera
2. Clic en Sem\xe1foro rojo
3. Abrir el encargo en rojo

**Resultado obtenido:** CUMPLE - ENC-25-004 SERVICIOS PRUEBA LTDA

## Alta y configuraci\xf3n

### A06 - El encargo nuevo nace en Borrador con su \xe1rbol de secciones e insumos

- **Actor:** Andr\xe9s Gerente (T-GER)
- **Contexto:** El gerente crea un encargo con el asistente (como en A01) y abre la pesta\xf1a Documento.
- **Esperado:** Encargo en Borrador, sin flujos disparados, con el \xe1rbol de la biblioteca vigente (provisional) y la lista de insumos que pide.

**Pasos:**

1. Abrir el encargo reci\xe9n creado
2. Ir a Documento: \xe1rbol provisional y secciones Pendientes
3. Ver los insumos que pide el \xe1rbol

**Resultado obtenido:** CUMPLE - ENC-25-011 en Borrador \xb7 11 secciones Pendientes \xb7 0 tareas

### A07 - La socia activa el encargo: aviso sin cifras y tarjetas en el tablero

- **Actor:** Sof\xeda Socia (T-SOC)
- **Contexto:** El gerente cre\xf3 el encargo en Borrador; la socia lo revisa y lo activa.
- **Esperado:** Biblioteca anclada (RN-PT-04), aviso al cliente sin cifras ni vinculados (RN-PT-96) y los flujos vencidos en el tablero.

**Pasos:**

1. Abrir el encargo en Borrador
2. Activar: ver el aviso que recibe el cliente
3. Confirmar la activaci\xf3n
4. Ver las tarjetas en el tablero

**Resultado obtenido:** CUMPLE - Biblioteca v3 \xb7 3 tarjeta(s) \xb7 aviso sin cifras: true

### A08 - Biblioteca v4: el subt\xedtulo nuevo solo llega a los encargos nuevos

- **Actor:** Laura Metodolog\xeda (T-MET)
- **Contexto:** Laura (metodolog\xeda) agrega el subt\xedtulo 2.9 Reestructuraciones. Despu\xe9s el gerente crea un encargo.
- **Esperado:** Los encargos activos siguen con la v3 (sin 2.9); el encargo nuevo trae el 2.9 (RN-PT-04).

**Pasos:**

1. Ir a la Biblioteca
2. Nuevo subt\xedtulo 2.9
3. Publicar la v4
4. INDUSTRIAS MUESTRA (anclado a v3) no cambia
5. El gerente crea un encargo nuevo y abre su \xe1rbol

**Resultado obtenido:** CUMPLE - Biblioteca v4 \xb7 activo con 2.9: false \xb7 nuevo con 2.9: true

### A09 - Festivos, JNC y tarifas de sanci\xf3n por a\xf1o (E1)

- **Actor:** Laura Metodolog\xeda (T-MET)
- **Contexto:** Laura (metodolog\xeda) prepara el AG 2026 en Borrador: agrega un festivo de septiembre de 2027 (simulado), una jurisdicci\xf3n a la lista JNC y ajusta una tarifa de sanci\xf3n. El sistema rechaza lo que no cuadra y solo la socia aprueba.
- **Esperado:** Festivo de otro a\xf1o, festivo en fin de semana y JNC repetida se rechazan; metodolog\xeda no aprueba; la socia aprueba y el AG 2026 usa el festivo (el vencimiento se corre un d\xeda h\xe1bil), la JNC nueva y la tarifa nueva; el AG 2025 aprobado no cambia.

**Pasos:**

1. Ir a Par\xe1metros del a\xf1o: AG 2026 en Borrador
2. Agregar un festivo de 2026 al AG 2026: rechazado (sus festivos son de 2027)
3. Agregar el s\xe1bado 04/09/2027: rechazado (fin de semana)
4. Agregar el mi\xe9rcoles 01/09/2027 como festivo (simulado)
5. Agregar "Jurisdicci\xf3n Demo" a la lista JNC
6. Agregarla otra vez: rechazado (ya est\xe1)
7. Ajustar la tarifa B1 por mes de 0,1 % a 0,12 % (simulado)
8. Intentar aprobar como metodolog\xeda: bloqueado (segregaci\xf3n)
9. Entrar como la socia y revisar los cambios del borrador
10. Aprobar los par\xe1metros del AG 2026

**Resultado obtenido:** CUMPLE - AG 2026 Aprobado por Sof\xeda Socia \xb7 3 cambios \xb7 vencimiento d\xedgito 1: 09/09/2027 -> 10/09/2027 \xb7 JNC nueva solo en 2026: true \xb7 tarifa B1/mes 0,12 %

## Formularios del cliente

### C06 - Brecha declarada: el documento no existe y se dice por qu\xe9

- **Actor:** Mario Cliente (C-ADM)
- **Contexto:** El F2 fue devuelto y no hay contratos escritos con el vinculado. Mario declara la brecha con su motivo.
- **Esperado:** El campo queda como Brecha declarada, cuenta para enviar y la socia la ve al aprobar C-ARR.

**Pasos:**

1. Abrir el F2 devuelto
2. No existe: declarar brecha en Contratos
3. Escribir el motivo
4. Enviar con la declaraci\xf3n de veracidad

**Resultado obtenido:** CUMPLE - F2 Enviado \xb7 brecha: La compa\xf1\xeda no tiene contratos escritos con este vinculado

### C07 - Observaci\xf3n por campo: abierta, respondida y cerrada

- **Actor:** Andr\xe9s Gerente (T-GER)
- **Contexto:** El gerente observa el campo Contratos del F2; Mario responde y reenv\xeda; el gerente cierra y acepta.
- **Esperado:** La observaci\xf3n pasa Abierta, Respondida y Cerrada; el F2 queda Aceptado solo despu\xe9s de cerrarla.

**Pasos:**

1. Abrir EMPRESA DEMO \xb7 F2 enviado
2. Observar el campo Contratos
3. Devolver: viaja la observaci\xf3n del campo
4. Mario responde en su portal
5. Mario reenv\xeda con veracidad
6. El gerente intenta aceptar con la observaci\xf3n sin cerrar: bloqueado
7. Cerrar la observaci\xf3n y aceptar

**Resultado obtenido:** CUMPLE - Antes de cerrar: Enviado \xb7 ahora Aceptado \xb7 observaci\xf3n Cerrada

### C08 - F2 por plantilla Excel: resumen de lo le\xeddo antes de confirmar

- **Actor:** Mario Cliente (C-ADM)
- **Contexto:** Mario descarga la plantilla del F2, la diligencia fuera de l\xednea y la carga.
- **Esperado:** Antes de guardar ve vinculados, operaciones, totales y alertas; al confirmar queda en el expediente con RI-nn.

**Pasos:**

1. Abrir el F2
2. Descargar la plantilla
3. Cargar la plantilla diligenciada: resumen
4. Confirmar la carga

**Resultado obtenido:** CUMPLE - plantilla-F2-ENC-25-001-diligenciada.xlsx \xb7 RI-03 \xb7 4 vinculados

### C09 - EEFF de 60 MB y anexos con hoja de otro cliente: RI-nn, SHA-256 y alerta

- **Actor:** Mario Cliente (C-ADM)
- **Contexto:** Mario carga los estados financieros (60 MB) y un Excel de anexos que trae una hoja de otra empresa y v\xednculos externos.
- **Esperado:** Cada archivo recibe RI-nn y huella; el Excel muestra las alertas RN-PT-44.

**Pasos:**

1. Abrir el F3
2. Adjuntar los estados financieros (60 MB)
3. Adjuntar los anexos en Excel
4. Ver las alertas y el expediente

**Resultado obtenido:** CUMPLE - RI-03 60 MB \xb7 RI-04 con 2 alertas

### C10 - C-ARR: la socia no aprueba con un F4 vac\xedo; con todo aceptado s\xed

- **Actor:** Sof\xeda Socia (T-SOC)
- **Contexto:** EMPRESA DEMO tiene F1 a F3 aceptados y un F4 que lleg\xf3 vac\xedo.
- **Esperado:** Bloqueada (RN-PT-40); el gerente no puede aceptar un F4 vac\xedo; tras completarlo, la socia aprueba y el encargo pasa a An\xe1lisis.

**Pasos:**

1. Abrir EMPRESA DEMO e intentar aprobar C-ARR: bloqueada
2. El gerente intenta aceptar el F4 vac\xedo: bloqueado
3. Lo devuelve al cliente
4. Mario lo completa y lo env\xeda
5. El gerente acepta el F4
6. La socia aprueba C-ARR

**Resultado obtenido:** CUMPLE - Primer intento: nadie \xb7 C-ARR por Sof\xeda Socia \xb7 etapa An\xe1lisis

## Matriz de operaciones

### D03 - Validaciones V1 a V3 con la celda exacta

- **Actor:** Diego Documentador (T-DOC)
- **Contexto:** La matriz de EMPRESA DEMO trae un monto en cero y el F2 declara 3 vinculados cuando la matriz tiene 4.
- **Esperado:** V1 se\xf1ala la Hoja Operaciones, celda D3, con bot\xf3n Ir; V3 compara el F2 con la matriz.

**Pasos:**

1. Abrir EMPRESA DEMO \xb7 Matriz
2. Ir a la celda D3

**Resultado obtenido:** CUMPLE - V1 D3 \xb7 RN-PT-31 C4 \xb7 V2 Total egresos \xb7 V3 F2 n\xfamero de vinculados

### D04 - Paquete 1125: totales de las casillas 27 a 33 y XML de ejemplo

- **Actor:** Diego Documentador (T-DOC)
- **Contexto:** Se genera el paquete de INDUSTRIAS MUESTRA y se abre el XML ilustrativo.
- **Esperado:** Totales 27 a 33 cuadrados (R1125-14); XML con el nombre Dmuisca, marcado SIMULACI\xd3N y "no se presenta".

**Pasos:**

1. Abrir INDUSTRIAS MUESTRA \xb7 Matriz
2. Generar el paquete 1125 (simulado)
3. Abrir el XML de ejemplo
4. Descargar (simulado)

**Resultado obtenido:** CUMPLE - Dmuisca_010112513202600000001.xml \xb7 casilla 27 = 3 \xb7 casilla 29 = $ 6.300.000.000

## An\xe1lisis econ\xf3mico

### E04 - F-C3 sin justificaci\xf3n o sin descarte no se guarda

- **Actor:** Diego Documentador (T-DOC)
- **Contexto:** Diego intenta guardar el F-C3 de INDUSTRIAS MUESTRA vac\xedo y luego sin descartar los otros m\xe9todos.
- **Esperado:** Dos bloqueos (RN-PT-61); con los motivos tipo revisados se guarda y C-EXT pasa a verde.

**Pasos:**

1. Abrir el an\xe1lisis
2. Guardar vac\xedo: bloqueado
3. Escribir la justificaci\xf3n y guardar sin descarte: bloqueado
4. Cargar los motivos tipo de la biblioteca
5. Guardar el F-C3

**Resultado obtenido:** CUMPLE - Bloqueos previos: true \xb7 descartes PC,PR,CA,PU \xb7 C-EXT verde

### E05 - El ajuste va a la casilla 86 del formato 1125

- **Actor:** Diego Documentador (T-DOC)
- **Contexto:** EMPRESA DEMO queda fuera del rango (3,00 %).
- **Esperado:** El c\xe1lculo del ajuste dice que el valor va a la casilla 86 (R1125-10).

**Pasos:**

1. Abrir el an\xe1lisis econ\xf3mico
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
3. Ver el \xe1rbol del documento

**Resultado obtenido:** CUMPLE - RE, 3.10, 4: Desactualizado, Desactualizado, Desactualizado \xb7 paquete Desactualizado

## Documento

### G05 - Panel de la secci\xf3n y borrador IA con una cifra sin fuente marcada

- **Actor:** Diego Documentador (T-DOC)
- **Contexto:** Diego trabaja INDUSTRIAS MUESTRA: el resumen ejecutivo no se redacta sin F-C3; el 2.2 sale con una marca [[validaci\xf3n]].
- **Esperado:** RN-PT-85 bloquea sin insumo; RN-PT-82 bloquea aprobar con marca; con la fuente se aprueba y el avance sube por peso.

**Pasos:**

1. Abrir Documento: el panel muestra protocolo, insumos, plantilla y normas
2. Redactar el resumen ejecutivo sin F-C3: bloqueado
3. Guardar el F-C3
4. Elegir el 2.2 y redactarlo (IA simulada)
5. Aceptar el borrador e intentar aprobar: la marca lo impide
6. Validar la cifra con su fuente
7. Aprobar la secci\xf3n

**Resultado obtenido:** CUMPLE - RE sin F-C3: Pendiente \xb7 2.2 Aprobado \xb7 avance 8 %

### G06 - Verificaci\xf3n cruzada: el cotejo AL-DI encuentra otro m\xe9todo en la DI

- **Actor:** Diego Documentador (T-DOC)
- **Contexto:** INDUSTRIAS MUESTRA tiene el documento aprobado con TU. En la matriz de la DI alguien dej\xf3 CA en la fila 2.
- **Esperado:** RN-PT-87: reporte de cotejo en el expediente, hallazgo A autom\xe1tico, sem\xe1foro rojo y el documento no pasa a Candidato.

**Pasos:**

1. Matriz: la fila 2 cambia a CA
2. Documento: correr la verificaci\xf3n cruzada
3. Ver el hallazgo en el resumen

**Resultado obtenido:** CUMPLE - Cotejo AL-DI autom\xe1tico: fila 2 m\xe9todo: la DI dice CA y el informe TU (RI-08) \xb7 Listo para verificar

### G07 - Un residuo "F3.1" bloquea C-EMI hasta quitarlo

- **Actor:** Diego Documentador (T-DOC)
- **Contexto:** Todo est\xe1 aprobado menos el 2.5. Su borrador trae "(respuesta F3.1 del cuestionario)".
- **Esperado:** Aprobar el 2.5 sube el avance a 100 %; la verificaci\xf3n y C-EMI se bloquean por el residuo (RN-PT-88); quitado, el documento pasa a Candidato.

**Pasos:**

1. Documento \xb7 2.5: redactar, aceptar y aprobar
2. Verificaci\xf3n cruzada: residuo
3. La socia intenta aprobar la emisi\xf3n: bloqueada
4. Diego quita el residuo y verifica

**Resultado obtenido:** CUMPLE - C-EMI dec\xeda: 1 residuo(s) en el documento (RN-PT-88) \xb7 ahora Candidato

## Calidad y emisi\xf3n

### G08 - Solo Calidad cierra un hallazgo y con evidencia; sem\xe1foro A rojo, B amarillo, C verde

- **Actor:** Andr\xe9s Gerente (T-GER)
- **Contexto:** INDUSTRIAS MUESTRA tiene un hallazgo B abierto (amarillo). El gerente intenta cerrarlo; luego Carla (Calidad).
- **Esperado:** Gerente rechazado; sin evidencia no cierra; con evidencia queda Cerrado y el sem\xe1foro pasa a verde; un hallazgo C no lo cambia.

**Pasos:**

1. Abrir INDUSTRIAS MUESTRA: sem\xe1foro amarillo
2. El gerente intenta cerrar el hallazgo: rechazado
3. Carla abre el cierre y guarda sin evidencia: bloqueado
4. Escribe la evidencia y cierra
5. Registra un hallazgo C de formato

**Resultado obtenido:** CUMPLE - Antes amarillo \xb7 cerrado por Carla Calidad \xb7 ahora verde

### G09 - La socia aprueba C-EMI y el gerente publica una versi\xf3n inmutable

- **Actor:** Sof\xeda Socia (T-SOC)
- **Contexto:** TECNOLOG\xcdA SIMULADA tiene el documento en Candidato.
- **Esperado:** Versi\xf3n 1 publicada con SHA-256 por archivo; un segundo intento no la sobrescribe.

**Pasos:**

1. Aprobar la emisi\xf3n
2. La socia intenta publicar: solo el gerente
3. El gerente publica
4. Publicar otra vez: no se sobrescribe

**Resultado obtenido:** CUMPLE - v1 \xb7 4 archivos \xb7 SHA-256 735d5162b044\u2026

### G10 - El mismo hallazgo en 3 encargos propone cambiar la plantilla

- **Actor:** Carla Calidad (T-QA)
- **Contexto:** Ya hay hallazgos AL-DI en SERVICIOS PRUEBA y FARMA DEMOSTRATIVA. Carla registra uno en INDUSTRIAS MUESTRA.
- **Esperado:** La Biblioteca alerta 3 encargos y propone el cambio; metodolog\xeda lo acepta y sube la versi\xf3n.

**Pasos:**

1. Registrar el hallazgo AL-DI
2. Ver la alerta en Biblioteca \xb7 Mejora continua
3. Proponer el cambio en el 3.2
4. Laura (metodolog\xeda) acepta la propuesta

**Resultado obtenido:** CUMPLE - Biblioteca v4 \xb7 3 encargos

## Roles y portal

### H03 - Primer ingreso: invitaci\xf3n de 72 h, MFA y autorizaci\xf3n de datos

- **Actor:** Elena Comercial (C-ADM)
- **Contexto:** Elena (COMERCIAL EJEMPLO) fue invitada el 14/07 y entra por primera vez.
- **Esperado:** C\xf3digo errado rechazado; con el correcto y la autorizaci\xf3n (Ley 1581 de 2012) ve "Qu\xe9 me falta".

**Pasos:**

1. Pantalla de primer ingreso
2. C\xf3digo equivocado
3. C\xf3digo correcto (simulado)
4. Entrar sin autorizar: bloqueado
5. Autorizar el tratamiento de datos y entrar

**Resultado obtenido:** CUMPLE - Antes: Invitado \xb7 ahora Activo

### H04 - La invitaci\xf3n vence a las 72 horas

- **Actor:** Elena Comercial (C-ADM)
- **Contexto:** Elena no entr\xf3 a tiempo: el reloj va en el 20/07.
- **Esperado:** El portal muestra Invitaci\xf3n vencida; la firma ve el estado y puede reenviarla.

**Pasos:**

1. Pantalla de invitaci\xf3n vencida
2. La firma ve el acceso vencido y la reenv\xeda

**Resultado obtenido:** CUMPLE - Invitaci\xf3n del 2026-07-20

### H05 - La administradora invita a su equipo por secciones; un externo sin fecha se rechaza

- **Actor:** Mario Cliente (C-ADM)
- **Contexto:** Mario invita a un asesor externo para el F2.
- **Esperado:** Sin fecha de vencimiento se rechaza (RN-PT-98); con fecha queda invitado con la secci\xf3n F2.

**Pasos:**

1. Equipo de su empresa \xb7 Invitar
2. Externo con la secci\xf3n F2 y sin fecha: rechazado
3. Poner vencimiento 30/09/2026 y enviar

**Resultado obtenido:** CUMPLE - Tom\xe1s Tesorer\xeda \xb7 Invitado externo \xb7 F2 \xb7 hasta 2026-09-30

### H06 - La colaboradora solo ve sus secciones y no abre archivos de otro cliente

- **Actor:** Paula Colaboradora (C-COL)
- **Contexto:** Paula tiene asignados F2 y F3. Pega la URL de un archivo de COMERCIAL EJEMPLO.
- **Esperado:** F1 y F4 aparecen como asignados a otro usuario; la URL ajena da 403 y queda en la bit\xe1cora de ese encargo.

**Pasos:**

1. Portal: F1 y F4 asignados a otro usuario
2. Pegar la URL de un archivo de otro cliente
3. Abrir: acceso denegado

**Resultado obtenido:** CUMPLE - Acceso denegado (403) a RI-02 para Paula Colaboradora (el archivo pertenece a otro cliente) desde IP 192.0.2.15 (simulada)

### H07 - Entregables: enlace de 15 minutos y descarga en la bit\xe1cora

- **Actor:** Tatiana Cliente (C-ADM)
- **Contexto:** TECNOLOG\xcdA SIMULADA ya tiene la versi\xf3n 1 publicada. Tatiana descarga el informe.
- **Esperado:** Cada descarga queda en la bit\xe1cora; a los 16 minutos el enlace venci\xf3 y hay que generar otro (RN-PT-97).

**Pasos:**

1. Abrir el encargo: Entregables
2. Generar el enlace y descargar
3. Esperar 16 minutos y volver a descargar: vencido
4. Generar uno nuevo y descargar

**Resultado obtenido:** CUMPLE - 2 descargas y 1 intento con enlace vencido en la bit\xe1cora

### H08 - El cliente ve el estado por obligaci\xf3n y carga los acuses

- **Actor:** Tatiana Cliente (C-ADM)
- **Contexto:** Con la emisi\xf3n aprobada, Tatiana carga los n\xfameros de acuse que le dio la DIAN.
- **Esperado:** Un n\xfamero corto se rechaza; con todos los acuses el encargo pasa a Presentado.

**Pasos:**

1. Abrir el encargo: estado por obligaci\xf3n
2. Acuse con 5 d\xedgitos: rechazado
3. Cargar los acuses de cada obligaci\xf3n

**Resultado obtenido:** CUMPLE - Primer intento: Pendiente \xb7 etapa Presentado \xb7 DI Acuse DIAN 91000001234 (cargado por Tatiana Cliente)

### H09 - Cartera de la socia: etapas, vencimientos y rojo por holgura negativa

- **Actor:** Sof\xeda Socia (T-SOC)
- **Contexto:** La socia mira la cartera y adelanta el reloj 40 d\xedas.
- **Esperado:** Barras por etapa, vencimientos de 6 semanas por semana y encargos en rojo por holgura negativa.

**Pasos:**

1. Ir a Cartera
2. Adelantar el reloj 40 d\xedas
3. Ver los encargos en rojo

**Resultado obtenido:** CUMPLE - Rojos antes: 1 \xb7 con holgura negativa: ENC-25-001, ENC-25-007, ENC-25-010

### H10 - Exposici\xf3n por presentar la DI 12 d\xedas h\xe1biles tarde

- **Actor:** Andr\xe9s Gerente (T-GER)
- **Contexto:** El gerente calcula la sanci\xf3n B1 de COMERCIAL EJEMPLO contando d\xedas h\xe1biles.
- **Esperado:** La fecha de presentaci\xf3n se cuenta en d\xedas h\xe1biles y la exposici\xf3n sale con su fuente.

**Pasos:**

1. Abrir Sanciones
2. Contar en d\xedas h\xe1biles, 12 d\xedas

**Resultado obtenido:** CUMPLE - Se presenta el 28/09/2026 \xb7 $ 3.010.000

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
