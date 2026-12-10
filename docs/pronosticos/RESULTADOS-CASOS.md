# Modulo Pronosticos - Resultados de los casos de uso

> SIMULACION - modulo en diseno, no construido. Las pantallas son una maqueta.
> Generado con `manual/herramientas/armar.mjs`: no editar a mano.

## 1. Como se recorrieron

Los 39 casos de `CASOS-DE-USO.md` se recorrieron en `maqueta/maqueta-pronosticos.html`, abierta como
archivo en Chrome a 1440x900. Sin servidor, sin base de datos y sin la aplicacion. Datos inventados (EMPRESA DEMO).

- **MAQUETA**: la pantalla ya existia y el caso se recorre completo.
- **AMPLIADA**: se agrego una pantalla o un control.
- **SOLO TEXTO**: no tiene pantalla.

## 2. Conteo por ola

| Ola | Casos | MAQUETA | AMPLIADA | SOLO TEXTO |
|---|---|---|---|---|
| 1. Historico de gran volumen | 5 | 0 | 5 | 0 |
| 2. Resumenes y calidad de los datos | 4 | 1 | 3 | 0 |
| 3. Crear un modelo y calcularlo | 8 | 6 | 2 | 0 |
| 4. Simulacion a ciegas y sala de calculo | 5 | 5 | 0 | 0 |
| 5. Inventarios completo | 7 | 2 | 5 | 0 |
| 6. Presupuesto, redes, produccion y otros inventarios | 6 | 6 | 0 | 0 |
| 7. Escenarios, modelo propio, IA y cartera | 4 | 1 | 3 | 0 |
| **Total** | **39** | **21** | **18** | **0** |

## 3. Caso por caso

| CU | Caso | Ola | Actor | Estado | Que se agrego | Marcas | Vacios |
|---|---|---|---|---|---|---|---|
| 01 | Crear un Contenedor de tipo Historico | 1 | Administrador | AMPLIADA | Pantalla "Nuevo Contenedor" con el tipo Historico | - | E9 |
| 02 | Cargar cinco anios de ventas por partes | 1 | Administrador | AMPLIADA | Elegir el archivo, ver cuanto entra y comprobar que el total coincide | - | - |
| 03 | Saber que una carga no cabe, antes de perder datos | 1 | Administrador | AMPLIADA | Aviso de espacio con sus dos salidas | Regla de ejemplo: el tope de 12 millones | E9 |
| 04 | Programar la carga diaria | 1 | Administrador | AMPLIADA | Pantalla del Historico y ventana para programar la carga | - | E10 |
| 05 | Corregir un periodo ya cargado | 1 | Administrador | AMPLIADA | Ventana "Corregir un periodo" | - | E10 |
| 06 | Ver las ventas por dia, semana o mes | 2 | Analista | AMPLIADA | Resumen por dia, semana y mes dentro del Historico | - | - |
| 07 | Confirmar un mes en cero sospechoso | 2 | Analista | MAQUETA | - | - | E11 |
| 08 | Crear el Contenedor de existencias y compras en camino | 2 | Administrador | AMPLIADA | Columnas listas de existencias y tarjeta del Contenedor | - | E2, E7, E8 |
| 09 | Saber que un dato esta viejo | 2 | Analista | AMPLIADA | Pantalla de existencias con la fecha de cada dato | Regla de ejemplo: los 3 dias | E2, E12 |
| 10 | Ver todos los modelos de un vistazo | 3 | Analista | MAQUETA | - | - | - |
| 11 | Crear un modelo con el asistente | 3 | Analista | MAQUETA | - | - | E3, E6 |
| 12 | Elegir los metodos de un modelo | 3 | Analista | MAQUETA | - | - | - |
| 13 | Calcular en segundo plano | 3 | Analista | MAQUETA | - | - | E16 |
| 14 | Ver por que fallo un calculo y repetirlo | 3 | Analista | AMPLIADA | Detalle de una corrida, paso por paso | [PROPUESTA] que los demas metodos sigan si uno falla | E15 |
| 15 | Programar el calculo | 3 | Administrador | AMPLIADA | Ventana "Programar el calculo" | - | - |
| 16 | Ordenar, agrupar y acomodar la tabla | 3 | Analista | MAQUETA | - | - | - |
| 17 | Crear un campo calculado con condiciones | 3 | Analista | MAQUETA | - | - | - |
| 18 | Simular a ciegas | 4 | Analista | MAQUETA | - | - | E23 |
| 19 | Arrastrar la cortina | 4 | Analista | MAQUETA | - | - | - |
| 20 | Comparar los metodos uno por uno | 4 | Analista | MAQUETA | - | - | - |
| 21 | Ver la sala de calculo | 4 | Analista | MAQUETA | - | - | - |
| 22 | Usar la mezcla de los tres mejores, o dejar uno solo | 4 | Analista | MAQUETA | - | - | - |
| 23 | Saber que comprar hoy | 5 | Comprador | MAQUETA | - | Regla de ejemplo: la regla del semaforo | E3, E8 |
| 24 | Entender de donde sale una compra sugerida | 5 | Comprador | MAQUETA | - | - | E8 |
| 25 | Fijar la importancia de los articulos | 5 | Administrador | AMPLIADA | Ventana "Importancia de los articulos" | Regla de ejemplo: los porcentajes de cada nivel | E4, E6 |
| 26 | Ver cuando seria la proxima venta | 5 | Comprador | AMPLIADA | Pestana "Proxima venta" en la ficha | - | - |
| 27 | Aprobar la compra | 5 | Comprador | AMPLIADA | Ventana para ajustar cantidades y aprobar | - | E6, E13, E14 |
| 28 | Comparar lo que se predijo con lo que se vendio | 5 | Gerencia | AMPLIADA | Hoja "Predicho y real" en Resultados | - | E16 |
| 29 | Probar con el anio pasado | 5 | Gerencia | AMPLIADA | Hoja "Probar con el anio pasado" en Resultados | [PROPUESTA] todo el caso. Regla de ejemplo: con que se compara | E19 |
| 30 | Revisar el presupuesto | 6 | Gerencia | MAQUETA | - | Regla de ejemplo: los porcentajes de los avisos | E17 |
| 31 | Saber que publicar en redes | 6 | Analista | MAQUETA | - | Regla de ejemplo: los porcentajes de los avisos | E17 |
| 32 | Saber si la planta alcanza | 6 | Analista | MAQUETA | - | Regla de ejemplo: el 85% de capacidad | E17 |
| 33 | Comprar ropa por tallas | 6 | Comprador | MAQUETA | - | [PROPUESTA] las tallas y las rebajas | E18, E21 |
| 34 | Comprar ferreteria por empaque | 6 | Comprador | MAQUETA | - | [PROPUESTA] los empaques y el dinero quieto | E21 |
| 35 | Comprar medicamentos sin que se venzan | 6 | Comprador | MAQUETA | - | [PROPUESTA] los vencimientos | E4, E21 |
| 36 | Guardar un escenario "que pasa si" | 7 | Analista | AMPLIADA | Pestana "Escenarios" | [PROPUESTA] todo el caso | E22 |
| 37 | Entrenar el modelo propio | 7 | Analista | MAQUETA | - | - | E23 |
| 38 | Armar un modelo con ayuda de la IA | 7 | Analista | AMPLIADA | Conversacion con la IA, que termina en el asistente | [PROPUESTA] todo el caso | E5 |
| 39 | Predecir cuando pagaria cada cliente | 7 | Gerencia | AMPLIADA | Modelo de Cartera | [PROPUESTA] todo el caso | E20 |

## 4. Vacios de la especificacion

"Pendiente": lo decide el usuario. "Regla de ejemplo": la maqueta usa esa y el usuario la cambia cuando quiera.
"Pasa a desarrollo": la responde el equipo al construir. El usuario prefirio no fijar ninguna regla por ahora.

| Codigo | Tema | Pregunta | Para | Que hace la maqueta | Decision |
|---|---|---|---|---|---|
| E1 | Cliente piloto | Con que cliente y que 50 a 200 articulos se hace el piloto? | Usuario | EMPRESA DEMO, 48 articulos inventados | Pendiente |
| E2 | Quien actualiza las existencias | Las sube una persona, las trae una conexion o llegan del sistema contable? | Usuario | Un Contenedor con fecha por dato y un boton para actualizar | Pendiente |
| E3 | Regla del semaforo | Cuando es "Comprar ya", "Pedir pronto" y "Sobra"? | Usuario | Rojo si no alcanza hasta que llegue el pedido, amarillo si baja del punto de pedido, azul si hay para mas de 180 dias | Regla de ejemplo |
| E4 | Niveles por importancia | Que porcentaje lleva cada nivel y quien marca un articulo critico? | Usuario | A 98%, B 95%, C 90%. Medicamentos: 99%, 95% y 90% | Regla de ejemplo |
| E5 | IA para armar modelos | Que IA responde, con que tope, y como se relaciona con ORION? | Usuario | Un guion fijo. No se nombra a ORION | Pendiente |
| E6 | Permisos | Quien puede crear modelos, cambiar la importancia y aprobar compras? | Usuario y desarrollo | Cinco papeles de ejemplo, sin bloquear nada | Pasa a desarrollo |
| E7 | Articulo o articulo y bodega | Se pronostica por articulo, o por articulo en cada bodega? | Usuario | Cada articulo esta en una sola bodega | Pendiente |
| E8 | Que cuenta como venta y como disponible | Se restan devoluciones? Lo reservado cuenta como disponible? | Usuario y desarrollo | Venta es la cantidad facturada. Disponible es lo de bodega mas lo que viene | Pasa a desarrollo |
| E9 | Tope del Historico | Cuantos registros caben y quien autoriza ampliar? | Desarrollo | 12 millones por Contenedor | Regla de ejemplo |
| E10 | Que hace unico a un registro | Factura y linea bastan en todas las fuentes? Y si el origen borra una factura? | Desarrollo | Factura y linea. No se simula el borrado | Pasa a desarrollo |
| E11 | Cuando sospechar de un mes en cero | Que tan raro debe ser? La correccion cambia la historia o solo el calculo? | Usuario | Un cero entre dos meses con ventas. Se rellena con el promedio de los dos | Regla de ejemplo |
| E12 | Cuando un dato esta viejo | Desde cuantos dias se avisa? | Usuario | 3 dias | Regla de ejemplo |
| E13 | Lo que ya se envio a compras | Se descuenta de la proxima sugerencia desde que se envia, o cuando haya orden de compra? | Usuario | Queda marcado y no se puede enviar otra vez, pero la sugerencia no baja | Pendiente |
| E14 | Como llega a Requerimientos | Una necesidad por articulo, o una sola con todos? Quien queda como solicitante? | Desarrollo | Una por articulo, origen Reabastecimiento, estado Recibido | Pasa a desarrollo |
| E15 | Si un metodo falla | Los demas siguen y la corrida queda con advertencias? | Usuario | Si, marcado como propuesta | Pendiente |
| E16 | Cuanto se guarda de cada corrida | Cuantos meses se conserva lo que se predijo, para compararlo despues? | Usuario y desarrollo | Un anio | Pendiente |
| E17 | Avisos de las otras areas | Con que porcentajes avisan presupuesto, redes y produccion? | Usuario | Presupuesto 3% y 8%, redes 5% y 8%, capacidad 85% | Regla de ejemplo |
| E18 | Articulos nuevos | Como se pronostica una coleccion que todavia no tiene historia? | Usuario | No se simula | Pendiente |
| E19 | Contra que se prueba el anio pasado | Como se compraba antes? Sin eso la comparacion no dice nada | Usuario | Pedir lo mismo que se vendio el mes anterior, sin reserva | Regla de ejemplo |
| E20 | Cartera | De donde salen las facturas y quien puede ver el riesgo de un cliente? | Usuario y desarrollo | Seis clientes y 14 facturas inventadas | Pasa a desarrollo |
| E21 | Tallas, empaques y lotes | En que Contenedor viven y quien los mantiene? | Desarrollo | Vienen con el articulo | Pasa a desarrollo |
| E22 | Escenarios | Los ve toda la empresa o solo quien los guardo? | Usuario | Los ve quien abre el modelo | Pendiente |
| E23 | Con cual error se escoge | Gana el que acierta en el total o el que acierta articulo por articulo? En la maqueta no es el mismo | Usuario | La simulacion a ciegas muestra el total. La mezcla se escoge por articulo | Pendiente |

## 5. Pantallas agregadas a la maqueta

- **Ola 1**: pantalla "Nuevo Contenedor" con el tipo Historico (CU-01); elegir el archivo, ver cuanto entra y comprobar que el total coincide (CU-02); aviso de espacio con sus dos salidas (CU-03); pantalla del Historico y ventana para programar la carga (CU-04); ventana "Corregir un periodo" (CU-05).
- **Ola 2**: resumen por dia, semana y mes dentro del Historico (CU-06); columnas listas de existencias y tarjeta del Contenedor (CU-08); pantalla de existencias con la fecha de cada dato (CU-09).
- **Ola 3**: detalle de una corrida, paso por paso (CU-14); ventana "Programar el calculo" (CU-15).
- **Ola 5**: ventana "Importancia de los articulos" (CU-25); pestana "Proxima venta" en la ficha (CU-26); ventana para ajustar cantidades y aprobar (CU-27); hoja "Predicho y real" en Resultados (CU-28); hoja "Probar con el anio pasado" en Resultados (CU-29).
- **Ola 7**: pestana "Escenarios" (CU-36); conversacion con la IA, que termina en el asistente (CU-38); modelo de Cartera (CU-39).

## 6. Historias del simulador

| Historia | Titulo | Perfil | Olas | Pasos | Casos |
|---|---|---|---|---|---|
| H1 | Empresa nueva: de cero a cinco anios de ventas | Configuracion | Olas 1 y 2 | 10 | CU-01, CU-02, CU-08 |
| H2 | Un mes en cero que no cuadra | Operacion | Ola 2 | 4 | CU-07 |
| H3 | El primer modelo | Operacion | Ola 3 | 11 | CU-11, CU-12, CU-13 |
| H4 | Cual metodo acierta? | Operacion | Ola 4 | 8 | CU-18, CU-19, CU-20, CU-21, CU-22 |
| H5 | El lunes del comprador | Operacion | Ola 5 | 7 | CU-23, CU-24, CU-27 |
| H6 | Gerencia revisa si acerto | Consulta | Ola 5 | 4 | CU-10, CU-28, CU-29 |
| H7 | Nos pasamos del presupuesto? | Operacion | Ola 6 | 5 | CU-30 |
| H8 | Y si vendemos mas? | Operacion | Ola 7 | 4 | CU-36, CU-37 |
