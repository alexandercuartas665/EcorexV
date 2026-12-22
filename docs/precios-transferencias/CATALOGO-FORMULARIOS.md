# Catalogo oficial de formularios de la maqueta (ola A)

Fuente: nota 09 del vault (RF-FRM-01..15, seccion "FRM - catalogo y motor de
formularios") y nota 13 (reglas RN-PT). Fecha: 2026-12-19.

Hasta la version 4 la maqueta traia cuatro formularios inventados por comodidad
(F1 informacion general, F2 vinculados y operaciones, F3 estados financieros,
F4 analisis funcional). El requerimiento define otro catalogo. Esta ola lo
alinea: los nombres, el contenido, los codigos estables por campo y el mapa de
destino al documento salen del requerimiento; lo que el requerimiento deja sin
definir queda rotulado PROPUESTA.

## 1. Catalogo

| Codigo | Nombre oficial | Quien lo llena | Codigo del sistema | Cuando queda "No aplica" |
|---|---|---|---|---|
| F1 | Analisis funcional (2.1-2.12) | Cliente | FORX-201 | Nunca |
| F2 | Riesgos (2.13): 40 riesgos en 7 familias, probabilidad x impacto, inherente y residual | Cliente | FORX-202 | Nunca |
| F3 | Competencia y mercado | Cliente | FORX-203 | Nunca |
| F4 | Financiamiento (10 bloques, art. 118-1 ET) | Cliente | FORX-204 | Nunca (sin prestamos se envia corto: bloque 1 = No) |
| F5 | PROPUESTA (decision D1 abierta): intangibles y servicios intragrupo | Cliente | FORX-205 | Si el encargo no tiene operaciones de servicios (04, 05, 33, 34, 36) ni de intangibles (25, 26, 54, 55) |
| F6 | Grupo / maestro | Cliente | FORX-206 | Si la entidad no pertenece a un grupo multinacional |
| MAT | Matriz de operaciones (10 hojas; prioridad "Reporte Operaciones") | Cliente | FORX-207 | Nunca |
| F-C3 | Analisis economico (interno: metodo, parte analizada, PLI, comparables, rango) | Firma (T-DOC) | FORX-208 | Nunca; el cliente no lo ve (RN-PT-95) |

Estados de una instancia (Anexo B del ERS): No iniciado (en la maqueta
"Pendiente"), En diligenciamiento, Enviado, En revision, Devuelto, Aceptado,
No aplica. "No aplica" lo fija el sistema al crear o activar el encargo con las
reglas de la tabla, lo puede cambiar la firma, y no cuenta para C-ARR
(RN-PT-40) ni para el "le faltan N formularios" del portal.

Tipos de campo del requerimiento que la maqueta implementa: texto, numero,
moneda, porcentaje, fecha, Si/No/No aplica, seleccion, seleccion multiple,
tabla repetible, matriz de calificacion, adjunto, calculado, bloque
informativo. Cada campo tiene codigo estable (`F4.7.ratio118`) y, cuando
alimenta el documento, su destino (nodo del arbol: 2.1, 2.2, 2.5, 2.8, 3.1, A).
El constructor del sistema (pestana Formularios) los muestra.

## 2. Contenido por formulario

Codigos: `<form>.<seccion>.<campo>`. Destino = nodo del informe local.

### F1 Analisis funcional
- 2.1 Identificacion: razon, nit, dv (RN-PT-30), actividad, contacto,
  certExist (certificado de existencia, adjunto; RN-PT-34). Destino 2.2 y HDC.
- 2.2 Negocio: negocio (texto largo), ventasCiudad (tabla ciudad / %, suma
  100 %, RN-PT-46). Destino 2.2.
- 2.4-2.5 Funciones y activos: funciones, activos. Destino 2.5.
- 2.6 Riesgos asumidos (resumen; el detalle va en el F2): riesgos (multiple).
  Destino 2.5.
- 2.10 Reestructuraciones: reestr (Si/No), reestrDesc. Destino 2.5.
- 2.12 Operaciones con vinculados (resumen): nVinc, nOps. Lo cruza V3 con la
  matriz (RN-PT-49). Sin destino (control).

### F2 Riesgos
- Matriz de calificacion `F2.13.matriz`: 40 riesgos en 7 familias (Mercado 6,
  Operativo 6, Financiero 6, Cambiario 4, Credito 5, Regulatorio y tributario
  5, Inventario y producto 8). Por riesgo: aplica (Si/No), probabilidad 1-5,
  impacto 1-5, inherente = probabilidad x impacto (calculado), control
  (Ninguno / Parcial / Fuerte = factor 1 / 0,6 / 0,3), residual = inherente x
  factor (calculado).
- Resumen calculado `F2.13.resumen`: riesgos que aplican, inherente y
  residual promedio, familia de mayor residual.
- Regla: un riesgo marcado "Si" sin probabilidad o impacto bloquea el envio.
  Destino 2.5.

### F3 Competencia y mercado
- 3.1 Mercado: mercado (texto largo), ciclo (Introduccion / Crecimiento /
  Madurez / Declive), barreras.
- 3.2 Competidores: competidores (tabla nombre / pais / participacion %),
  participacion propia (%).
- 3.3 Segmentos: ventasSegmento (tabla segmento / %, suma 100 %, RN-PT-46).
- 3.4 Precio: factoresPrecio (multiple: Costo, Competencia, Regulacion, Marca,
  Volumen). Destino 2.2.

### F4 Financiamiento (10 bloques)
1. prestamos: hay prestamos con vinculados (Si/No). Si es No, los bloques 2 a
   10 no se muestran y el F4 se envia corto.
2. Prestamo principal recibido: prestVinc, principal, tasaRef (% E.A.; RN-PT-51
   escala), plazo (meses).
3. Prestamos otorgados: otorgados (Si/No), otorgadosDesc.
4. Tasas especiales (mejora 6.3.2): tasaEspecial (Si/No), indice (SOFR, IBR,
   Euribor, Otro).
5. Garantias (mejora 6.3.2): garantias (tabla tipo / otorgante / monto).
6. Terminos, forma de pago y registro contable (mejora 6.3.2): terminos (tabla
   operacion / terminos / forma de pago / cuenta contable).
7. Subcapitalizacion art. 118-1: patrimonioLiq (patrimonio liquido del ano
   anterior), deudaProm (deuda promedio con vinculados), ratio118 (calculado =
   deuda / patrimonio; si es mayor que 2 alerta: intereses no deducibles por
   el exceso; RN-PT-73).
8. Intereses: interesesPag, interesesRec (moneda). Los cruza V2 con los tipos
   13 y 42 de la matriz (RN-PT-48).
9. Coberturas y derivados con vinculados: coberturas (Si/No), coberturasDesc.
   Destino 2.8.
10. Certificacion del revisor fiscal (art. 118-1): cert118 (adjunto;
    obligatorio si el ratio pasa de 2).
Destino 3.1 y A.

### F5 PROPUESTA: intangibles y servicios intragrupo
Rotulado "PROPUESTA (D1)" en el portal, el constructor y el manual: el
requerimiento deja el F5 sin definir. Se propone porque cubre RN-PT-72
(servicios intragrupo) y RN-PT-74 (pagos a JNC), que ningun otro formulario
recoge.
- 5.1 Servicios recibidos del grupo: servicios (Si/No), serviciosTabla (tabla
  servicio / prestador / monto), pruebaPrestacion (adjunto), beneficio (texto
  largo), noDuplicidad (Si/No), bajoValor (Si/No: servicios de bajo valor
  anadido, margen 5 %). Regla: servicios = Si sin prueba de prestacion ni
  beneficio no se envia (RN-PT-72).
- 5.2 Intangibles del grupo: intangibles (Si/No), tipoIntang (multiple: Marca,
  Patente, Know-how, Software), licencia (adjunto), dempe (texto largo: quien
  desarrolla, mejora, mantiene, protege y explota).
Destino 3.1.

### F6 Grupo / maestro
- 6.1 Grupo: grupo (Si/No, viene del encargo), matriz (matriz controlante),
  paisMatriz, organigrama (adjunto), reestrGrupo (Si/No).
- 6.2 Informe pais por pais: cbc (entidad que presenta), ingresosConsol
  (ingresos consolidados del grupo del ano anterior; si pasan el umbral de
  81.000.000 UVT el sistema avisa que hay CbC, RN-PT-15; con IL y grupo hay
  IM, RN-PT-14).
- 6.3 Politicas del grupo: politicaPT (adjunto), intangiblesGrupo, financGrupo
  (texto largo).
Destino 2.1 e informe maestro.

### MAT Matriz de operaciones
- Hoja prioritaria "Reporte Operaciones": matrizXls (plantilla Excel
  descargable y recargable; al recargar se validan V1, R1125 y escala de
  tasas; resumen antes de confirmar).
- Bloque informativo con las 10 hojas: 01 Vinculados, 02 Reporte Operaciones,
  03 Ingresos, 04 Egresos, 05 Otros ingresos, 06 Activos, 07 Pasivos, 08
  Terminos y registro contable, 09 Garantias, 10 Cuadre con EEFF. Al recargar
  la plantilla cada hoja queda marcada como leida.
- 05 Otros ingresos (mejora 6.3.2, base unica de ingresos): otrosIngresos
  (tabla concepto / monto).
- 10 Cuadre con EEFF (V2, RN-PT-48): ingresos, costos, patrimonio,
  egresosVinc. Con ingresos y costos se calcula el indicador de la parte
  analizada (MCG).
- Soportes: eeff (EEFF firmados), anexos (Excel; chequeo RN-PT-44),
  contratos (contratos intercompania).
Destino 3.1 y A.

### F-C3 (sin cambios de contenido)
Metodo, PLI, justificacion y descarte de los demas metodos (RN-PT-60, 61).

## 3. Mapeo de la version 4 al catalogo oficial

| Antes (v4) | Ahora |
|---|---|
| F1 razon, nit, dv, actividad, contacto | F1 2.1 (mismas claves) |
| F1 grupo, matriz, cbc, organigrama | F6 6.1 y 6.2 |
| F2 matrizXls, contratos | MAT |
| F2 nVinc, nOps | F1 2.12 (V3 los cruza con la matriz) |
| F2 prestamos, tasaRef | F4 bloques 1 y 2 |
| F3 ingresos, costos, patrimonio, egresosVinc, eeff, anexos | MAT hoja 10 y soportes |
| F4 funciones, activos, riesgos, reestr, reestrDesc | F1 2.4-2.10 |
| (no existia) | F2 riesgos, F3 competencia, F4 bloques 3-10, F5, F6 6.3 |
| Secciones de Paula (C-COL): F2, F3 | MAT y F4 (la contadora) |
| Nodos del documento: 2.1 [F1], 2.2 [F1, F4], 2.5 [F4], 2.8 [F4], 3.1 [F2, MTX], A [F2, F3] | 2.1 [F6], 2.2 [F1, F3], 2.5 [F1, F2], 2.8 [F4], 3.1 [MAT, MTX, F5], A [MAT, F4] |
| V3 lee F2 nVinc/nOps | V3 lee F1 2.12 |
| Portal "x de 4 formularios" | "x de N" con N = formularios que aplican |

## 4. Casos simulados nuevos (minimo)

| Caso | Formulario | Que prueba |
|---|---|---|
| R01 | F2 | Calificar un riesgo: inherente y residual se calculan |
| R02 | F2 | Riesgo "Si" sin probabilidad: no se envia |
| R03 | F2 | Resumen: familia con mayor residual |
| M01 | F3 | Segmentos que no suman 100 %: alerta RN-PT-46 |
| M02 | F3 | Tabla repetible: agregar y quitar competidor |
| N01 | F4 | Ratio 118-1 mayor que 2: alerta y certificacion obligatoria |
| N02 | F4 | Sin prestamos: bloques 2-10 ocultos, envio corto |
| N03 | F4 | Tasa especial indexada: pregunta e indice |
| P01 | F5 | Encargo sin servicios ni intangibles: F5 No aplica y no cuenta en C-ARR |
| P02 | F5 | Servicios sin prueba de prestacion: no se envia (RN-PT-72) |
| Q01 | F6 | Entidad sin grupo: F6 No aplica |
| Q02 | F6 | Ingresos consolidados sobre el umbral: aviso CbC e IM |
| T01 | MAT | Hoja 10 (cuadre con los EEFF) alimenta la validacion V2 de la matriz |
| U01 | Constructor | Cada campo muestra codigo estable y destino |

Resultado (2026-12-19): 14 casos nuevos en `maqueta/js/sim.js` (los de la tabla). Las dos
pruebas que la tabla preveia para la MAT quedaron repartidas: las 10 hojas leidas las verifica
C08 (remapeado) y V3 contra el F1 2.12 la verifica D03 (remapeado); por eso no hay T02.
Los 20 casos existentes que tocaban F1-F4 o la plantilla se remapearon al catalogo sin cambiar
lo que prueban (C01-C04, C06-C10, D03, F04, F07, G04, H06, H13-H15, NV-D01, NV-D08, NV-G05).
Auditor de pasos y roles: 129/129 en 0 fallas (1440x900). Semilla: todo formulario que la maqueta
trae Enviado o Aceptado viene diligenciado (`M.seedForms`); antes la MAT de EMPRESA DEMO estaba
Enviada y vacia.

## 5. Casos de uso del manual

CU-49 a CU-55 (historia H13 del simulador): F2 riesgos, F3 segmentos, F4 subcapitalizacion,
F5/F6 No aplica, F6 umbral CbC, MAT 10 hojas y constructor (clave estable y destino).
CU-15 a CU-22 se reescribieron al catalogo (certificado de existencia en el F1, MAT en vez de F2
para plantilla y contratos, tasa en el F4, C-ARR bloqueada por el F2).

## Reglas del portal sobre los formularios (2026-12-22)

Salen del bloque "portal del cliente" de `AUDITORIA-CABO-A-RABO.md` (seccion 10).

- **Que trae el sistema y que escribe el cliente.** Del registro del cliente llegan la razon
  social, el NIT, el DV, la actividad y el correo de contacto. Las preguntas de entrada del
  F4, F5 y F6 llegan sugeridas segun la matriz de la firma. Todo lo demas lo escribe el
  cliente; en particular llegan en blanco el numero de vinculados y de operaciones (F1), el
  patrimonio y los ingresos (MAT, hoja 10) y los ingresos consolidados del grupo (F6). Al
  revisar, la firma ve la diferencia con su estimado.
- **Avance y RN-PT-40.** El avance cuenta solo lo que escribe el cliente. Un formulario al
  que le falta algo obligatorio no se acepta, y C-ARR no se aprueba si un aceptado no tiene
  completo lo obligatorio.
- **Brecha.** Solo en: contratos intercompania (MAT), organigrama y politica de precios del
  grupo (F6) y contrato de licencia (F5). La propone el cliente con su motivo y la firma la
  admite o no. Admitida, se ve en la compuerta y en el resumen previo a aprobar C-ARR.
- **Devolucion.** Si la firma devuelve con observaciones por campo, el cliente solo puede
  cambiar esos campos. Al reenviar, la firma ve que cambio frente a la version devuelta.
- **Residuos (RN-PT-44).** El aviso al cliente no nombra a nadie; el detalle queda en el
  expediente de la firma.
