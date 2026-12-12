# Validacion en la aplicacion real - olas 1 a 7

> 2026-12-11. Rama `feat/pronosticos` (ola 6 = 316b3665), puerto local 5294, EMPRESA_DEMOSTRACION, datos de prueba
> inventados. Se repitieron las 8 historias del manual simulado (`manual/simulador.html`) sobre la aplicacion, no
> sobre la maqueta. Sin despliegue.
>
> **Segunda corrida, 2026-12-11, con la ola 7 completa (74aa9091).** Se repitieron las 8 historias: todas siguen OK.
> Para no ensuciar la BD compartida no se volvio a crear un modelo (el asistente se recorrio hasta "Crear y calcular")
> ni a enviar compras (se verifico lo enviado en la primera corrida). Nuevo: CU-36 a CU-39 (ola 7).

Estados: **OK** = se hizo en pantalla y dio lo esperado. **Pruebas** = cubierto por pruebas automaticas (integracion
PG o unitarias), no se repitio en pantalla. **Parcial** = funciona con una condicion. **No construido** = ola 7.

## Historias

| Historia | Resultado | Que se vio |
|---|---|---|
| H1 Empresa nueva | OK | Nuevo Contenedor con tipo Historico y plantillas Ventas / Existencias (ya con Lote y Vence el). Dialogo de carga por partes. La subida de un archivo grande no se repitio en pantalla (Pruebas). |
| H2 Un mes en cero | OK | Aviso "2 articulos tienen un mes en cero". Se marco BUJIA-B como agotado y el aviso bajo a 1. |
| H3 El primer modelo | OK | Asistente de 5 pasos, 7 tipos, "Solo los 5 que mas se usan", simulacion, avisos, Crear y calcular. Calculo de 3.003 articulos terminado y anotado. |
| H4 Cual metodo acierta | OK | Cortina 6 / 12 / 18 meses, Revelar lo que paso, tabla de quien acerto mas, metodo por metodo, sala de calculo. |
| H5 El lunes del comprador | OK | Semaforos (Comprar ya, Pedir pronto...), agrupado por prioridad, ficha con "Como se calculo" paso a paso, proxima venta y "Ya se envio a Compras" en estado Recibido. |
| H6 Gerencia revisa | OK | Tarjetas de modelos con error y avisos; Resultados: Resumen, Predicho y real, Metodos, Probar con el anio pasado [PROPUESTA]. |
| H7 Presupuesto | OK | Modelo de presupuesto; se escribio 1.400 aprobado a FILTRO-A: "Se pasa", +15,7 %. Filtro por "Se pasa" deja solo ese rubro. |
| H8 Que pasa si y modelo propio | OK | Escenario guardado "Ventas +20%, Entrega 15 dias mas": compra de $ 1,4 M a $ 2,5 M (+83 %), el pronostico no cambia. Modelo propio: 197 articulos, 54 rondas, "Todavia no, en el conjunto" (33,9 contra 14,8 de Anio pasado), en uso en 4. |

## Casos de uso

| Caso | Estado | Nota |
|---|---|---|
| CU-01 Crear Contenedor Historico | OK | |
| CU-02 Cargar por partes | OK / Pruebas | Dialogo en pantalla; la carga grande, por pruebas e historia de cargas. |
| CU-03 Saber que no cabe | Pruebas | Barra "120.065 de 12 millones" visible. |
| CU-04 Programar la carga diaria | Parcial | Pide una conexion de Contenedor de datos; la demo no tiene. |
| CU-05 Corregir un periodo | OK | Dialogo y cargas de correccion en la historia. |
| CU-06 Ventas por dia, semana o mes | OK | Suma igual que los registros. |
| CU-07 Mes en cero | OK | H2. |
| CU-08 Contenedor de existencias | OK | |
| CU-09 Dato viejo | OK | "Bodega Sur, sin actualizar hace 10 dias" y aviso en la tabla. |
| CU-10 Modelos de un vistazo | OK | Ver observacion 1. |
| CU-11 Asistente | OK | |
| CU-12 Elegir metodos | OK | 16 metodos + mezcla; el modelo propio es de la ola 7. |
| CU-13 Calcular en segundo plano | OK | |
| CU-14 Fallo de calculo | Pruebas | |
| CU-15 Programar el calculo | OK | "Todos los dias, 5:12 a. m." en Repuestos. |
| CU-16 Ordenar, agrupar, columnas | OK | |
| CU-17 Campo calculado | OK / Pruebas | Boton Campos en la tabla. |
| CU-18 Simular a ciegas | OK | |
| CU-19 Arrastrar la cortina | OK | |
| CU-20 Uno por uno | OK | |
| CU-21 Sala de calculo | OK | |
| CU-22 Mezcla o uno solo | OK | "Usar solo este" en la ficha. |
| CU-23 Que comprar hoy | OK | |
| CU-24 De donde sale la compra | OK | |
| CU-25 Importancia | OK | Solo en modelos de inventario. |
| CU-26 Proxima venta | OK | |
| CU-27 Aprobar la compra | OK | Lo enviado en la ola 5 sigue marcado "Recibido". |
| CU-28 Predicho y real | OK | |
| CU-29 Probar con el anio pasado [PROPUESTA] | OK | |
| CU-30 Presupuesto | OK | H7. |
| CU-31 Redes sociales | OK | 2026-12-12: "Alcance en redes (prueba)", 5 formatos. Foto -17,4 % Cayendo, Reel +13,4 % Creciendo, 3 Estables. |
| CU-32 Capacidad de la planta | OK | 3 lineas; capacidad escrita en la ficha: 118,9 % No alcanza, 92,9 % Al limite, 42,3 % Capacidad libre (49,3 % Alcanza). Sin capacidad: "Sin capacidad". |
| CU-33 Ropa por tallas [PROPUESTA] | OK | 7 tallas de 2 referencias: Reponer ya, Faltan tallas (S y XL cuando la referencia CAMISA-01 alcanza), Bien y Rebajar (M con 269 dias). |
| CU-34 Ferreteria por empaque [PROPUESTA] | OK | Con cajas de 50 la compra de TORNILLO-6MM pasa de 1.019 a 1.050; LLAVE-ANTIGUA sin venta desde abril: Sin movimiento. |
| CU-35 Medicamentos por vencimiento [PROPUESTA] | OK | Lotes con Vence el: AMOXICILINA con un lote de dic. 2026 se venceria 214 antes de venderse; con un lote nuevo: Por vencer. Vital y Esencial. |
| CU-37 | OK | Pestana "Modelo propio": entreno con 197 articulos del demo, paro en la ronda 54, en uso en 4 (ADR-0239). |
| CU-36 | OK | Pestana "Escenarios": ventas +20% y entrega +15 dias suben la compra 83%; guardar y borrar OK (ADR-0240). |
| CU-38 | OK | Con un agente de prueba (Gemini) creado en la demo local: "que repuestos comprar cada lunes, con lo que hay en bodega" propuso Historico + existencias, cada lunes 5:00 y 2 "Me falta"; el asistente se abrio lleno y no se creo nada. 1 llamada, 597 tokens en AiUsageLog. |
| CU-39 | OK | Cartera (ADR-0242): 104 facturas ficticias de 8 clientes; fecha probable, rango, riesgo y detalle por cliente. Nunca toca la contabilidad. |

## Observaciones

1. Corregido el 2026-12-11: la tarjeta del modelo contaba "piden atencion" solo al calcular. Ahora vuelve a contar al
   guardar en la ficha el presupuesto aprobado, la capacidad, el empaque o la importancia (probado: pasa de 0 a 1).
2. Corregido el 2026-12-11: la direccion `?ver=simulacion` abria la pestania Datos; ahora abre la simulacion a ciegas.
3. Resuelto el 2026-12-12: se crearon en la demo local 5 historicos inventados (redes, produccion, ropa, ferreteria,
   farmacia), el Contenedor "Existencias tiendas (prueba)" con lotes y un modelo por tipo; los 7 tipos calculan.
4. Segunda corrida: el modelo de presupuesto se calculo antes de la ola 7, asi que su pestana "Modelo propio" dice
   "Todavia no se ha entrenado"; se entrena en el proximo calculo. No es un error.
5. "Armar con la IA": en la demo local se creo el agente "Asistente de pronosticos (prueba)" (Gemini, en produccion) para probarlo; corregidas las tildes de la descripcion de los tipos que se muestra en la propuesta.
7. Corregido el 2026-12-12: el encabezado "Vence el" (el nombre de la propia columna) no se reconocia solo al cargar
   existencias ni cartera; tampoco "Emitida el". La tarjeta de presupuesto, redes y produccion decia "Predice las
   ventas de...": ahora dice "Pronostica con los datos de...".
6. Cartera: en la demo quedo "Cartera clientes demo" con 104 facturas inventadas de 8 clientes (24 por cobrar).
