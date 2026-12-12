# Casos de uso simulados - Modulo Precios de Transferencia (Capa 12)

> SIMULACION: modulo en diseno, no construido. Datos ficticios (FIRMA DEMO PT, EMPRESA DEMO S.A.S., NIT 999.000.0xx). Presentar ante la DIAN, correos, IA y publicaciones son simulados. Cifras legales con su fuente; las marcadas [Verificar] deben confirmarse con la norma vigente.

Maqueta: `maqueta/index.html` (abrir en el navegador; pestana **Simulador de casos**). Cada caso restaura el estado base, mueve la interfaz real con un cursor simulado y verifica el resultado esperado. Enlace directo a un caso: `index.html#caso=A01`.

Fecha simulada base: 15/07/2026 (AG 2025, UVT 2025 = 49.799). Resultado de la ultima corrida automatica: **28 de 28 cumplen**.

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
| G01 | Calidad y emision | Hallazgo sin RI-nn no se guarda; con RI pone el semaforo en rojo | T-QA | CUMPLE |
| G02 | Calidad y emision | C-EMI: solo el socio aprueba y nunca con hallazgo A abierto | T-DOC | CUMPLE |
| G03 | Calidad y emision | Presentar ante la DIAN (simulado) y cargar acuses | T-SOC | CUMPLE |
| G04 | Calidad y emision | Presentacion extemporanea y exposicion a sancion | T-SOC | CUMPLE |
| H01 | Roles y portal | El cliente solo ve lo suyo y no ve borradores ni compuertas | C-ADM | CUMPLE |
| H02 | Roles y portal | KPIs y semaforo de la cartera | T-SOC | CUMPLE |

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
- **Contexto:** El calendario calcula el dia habil de septiembre de 2026 segun el ultimo digito (1 = 7.o habil ... 0 = 16.o).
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
- **Esperado:** F1 queda Enviado; el DV erroneo se senalo en vivo.

**Pasos:**

1. El cliente ve su portal "Le faltan..."
2. Abrir F1
3. Digitar DV 9 (incorrecto)
4. Corregir el DV
5. Adjuntar el organigrama (simulado)
6. Enviar a la firma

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
2. Adjuntar matriz y contratos
3. Escribir la tasa 6800
4. Intentar enviar: bloqueado
5. Corregir a 6,8 y enviar

**Resultado obtenido:** CUMPLE - F2: Enviado - tasa 6,8

### C04 - La firma acepta los 4 formularios: pasa la compuerta C-ARR

- **Actor:** Andres Gerente (T-GER)
- **Contexto:** El cliente envio todo; el gerente acepta F1 a F4.
- **Esperado:** C-ARR en verde y el encargo pasa a Validacion (C-ARR).

**Pasos:**

1. Abrir EMPRESA DEMO - Formularios
2. Aceptar F1
3. Aceptar F2
4. Aceptar F3
5. Aceptar F4 y ver la compuerta

**Resultado obtenido:** CUMPLE - C-ARR OK - etapa Validacion (C-ARR)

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

**Resultado obtenido:** CUMPLE - Paquete 1125 generado (simulado)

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
3. C-EXT en verde
4. Agregar un comparable sin fuente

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

1. Ir al tablero PT
2. Arrastrar la tarjeta IL de EMPRESA DEMO a Analisis

**Resultado obtenido:** CUMPLE - Columna Insumos del cliente - Intento bloqueado de mover T-PT-0002 a Analisis: El cliente no ha enviado F1, F3, F4 (RN-PT-40)

## Calidad y emision

### G01 - Hallazgo sin RI-nn no se guarda; con RI pone el semaforo en rojo

- **Actor:** Carla Calidad (T-QA)
- **Contexto:** La revisora de calidad registra un hallazgo A sobre INDUSTRIAS MUESTRA.
- **Esperado:** Sin RI-nn se rechaza (RN-PT-91); con RI-07 se guarda y el semaforo pasa a rojo (RN-PT-92).

**Pasos:**

1. Abrir INDUSTRIAS MUESTRA
2. Nuevo hallazgo
3. Escribir la descripcion sin RI y guardar: rechazado
4. Elegir RI-07 y guardar

**Resultado obtenido:** CUMPLE - Semaforo rojo - 2 hallazgos

### G02 - C-EMI: solo el socio aprueba y nunca con hallazgo A abierto

- **Actor:** Diego Documentador (T-DOC)
- **Contexto:** SERVICIOS PRUEBA tiene un hallazgo A abierto. El documentador intenta aprobar; luego la socia.
- **Esperado:** Documentador rechazado; socia bloqueada por el hallazgo; tras cerrarlo y justificar el metodo, aprueba.

**Pasos:**

1. Abrir SERVICIOS PRUEBA como documentador
2. Intentar aprobar la emision
3. Entrar como la socia e intentar aprobar
4. Cerrar el hallazgo A
5. Justificar el metodo (C-EXT)
6. Aprobar la emision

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

**Resultado obtenido:** CUMPLE - DI Presentada - Acuse DIAN 91461950 (simulado)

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

## Actores

| Codigo | Persona (ficticia) | Que hace |
|---|---|---|
| T-MET | Laura Metodologia | Responsable de metodologia: propone parametros del ano, define sujecion |
| T-GER | Andres Gerente | Gerente del encargo: crea encargos, revisa formularios, programa flujos |
| T-SOC | Sofia Socia | Socia: aprueba parametros y emision (C-EMI); unica que firma |
| T-DOC | Diego Documentador | Arma matriz, vinculados, analisis economico y paquete 1125 |
| T-QA | Carla Calidad | Revisora de calidad: registra hallazgos con RI-nn |
| C-ADM | Mario Cliente / Elena Comercial | Administrador del cliente: diligencia y envia F1 a F4 desde su portal |
| C-COL | Paula Colaboradora | Colaboradora del cliente: diligencia formularios asignados |
