# Pronosticos: banco de casos de uso

> **SIMULACION - modulo en diseno, no construido. Las pantallas son una maqueta.**
> Este banco sale de la especificacion del vault (Capa 11 Pronosticos). Nada de lo que describe existe todavia
> en ECOREX, y no hay fechas.

Banco aprobado por el usuario el 2026-12-10: 39 casos, 5 actores y 8 historias.

## Como leerlo

- **Fuente**: de donde sale el caso. "13 / 1.2" es el punto 2 de la ola 1 en la nota `13 - Plan por olas`.
  Las demas cifras son el numero de la nota de la misma carpeta.
- **[USUARIO]**: lo pidio el usuario. **[PROPUESTA]**: lo sugirio la IA y el usuario aprobo simularlo; falta que
  lo apruebe como requerimiento.
- **Regla de ejemplo**: la maqueta usa un numero o una regla inventada porque el usuario aun no la ha decidido.
- **Perfil**: es la etiqueta del simulador y el filtro del manual. **Configuracion** (prepararlo), **Operacion**
  (usarlo cada dia) o **Consulta** (solo mirar).
- **Modelo** es lo que configura el usuario (inventarios, presupuesto). **Metodo** es la matematica que predice
  (promedio movil, Holt-Winters). No son lo mismo.

## Actores

| Actor | Que hace en el modulo |
|---|---|
| **Administrador** | Crea los Contenedores, carga la historia, programa las cargas y fija la importancia |
| **Analista** | Crea los modelos, los calcula, compara los metodos y revisa los datos dudosos |
| **Comprador** | Revisa la compra sugerida y la aprueba |
| **Gerencia** | Consulta los resultados y compara lo predicho con lo que paso |
| **Sistema** | Carga y calcula solo, a la hora programada, y avisa |

Son papeles de ejemplo, no permisos definidos: los permisos del modulo son un vacio (E6).

## A. Ola 1: Historico de gran volumen

| CU | Caso | Actor | Perfil | Ola | Resultado esperado | Fuente |
|---|---|---|---|---|---|---|
| CU-01 | Crear un Contenedor de tipo Historico | Administrador | Configuracion | 1 | Queda un Contenedor con sus columnas, listo para recibir millones de registros | 13 / 1.2; 12 |
| CU-02 | Cargar cinco anios de ventas por partes | Administrador | Configuracion | 1 | Entra todo el archivo; si una parte falla se repite sola y el total coincide | 13 / 1.3 |
| CU-03 | Saber que una carga no cabe, antes de perder datos | Administrador | Configuracion | 1 | El sistema avisa cuanto falta y no carga nada a medias | 13 / 1.1 |
| CU-04 | Programar la carga diaria | Administrador | Configuracion | 1 | Lo nuevo entra cada dia y lo repetido no se duplica | 13 / 1.4 |
| CU-05 | Corregir un periodo ya cargado | Administrador | Operacion | 1 | Los meses elegidos se vuelven a traer y solo cambia lo que estaba mal | 13 / 1.4 |

## B. Ola 2: Resumenes y calidad de los datos

| CU | Caso | Actor | Perfil | Ola | Resultado esperado | Fuente |
|---|---|---|---|---|---|---|
| CU-06 | Ver las ventas por dia, semana o mes | Analista | Consulta | 2 | El resumen aparece de inmediato y suma igual que las ventas | 13 / 2.1 |
| CU-07 | Confirmar un mes en cero sospechoso | Analista | Operacion | 2 | Queda claro si no hubo ventas o estaba agotado, y el pronostico se corrige | 13 / 2.2; 00 decisiones [USUARIO] |
| CU-08 | Crear el Contenedor de existencias y compras en camino | Administrador | Configuracion | 2 | El modelo sabe cuanto hay y cuanto viene en camino | 13 / 2.3; 00 decisiones [USUARIO] |
| CU-09 | Saber que un dato esta viejo | Analista | Consulta | 2 | El sistema dice que dato, de cuando es y a cuantos articulos afecta | 13 / 2.4 |

## C. Ola 3: Crear un modelo y calcularlo

| CU | Caso | Actor | Perfil | Ola | Resultado esperado | Fuente |
|---|---|---|---|---|---|---|
| CU-10 | Ver todos los modelos de un vistazo | Analista | Consulta | 3 | Cada tarjeta muestra que predice, su error y cuantos piden atencion | 13 / 3.1 |
| CU-11 | Crear un modelo con el asistente | Analista | Operacion | 3 | El modelo queda creado en cinco pasos, sin programar | 13 / 3.2; 00 [USUARIO] |
| CU-12 | Elegir los metodos de un modelo | Analista | Configuracion | 3 | El modelo calcula solo con los metodos marcados | 13 / 3.3; 08 [USUARIO] |
| CU-13 | Calcular en segundo plano | Analista | Operacion | 3 | El calculo sigue mientras se trabaja en otra cosa y queda en la bitacora | 13 / 3.4; 09 [USUARIO] |
| CU-14 | Ver por que fallo un calculo y repetirlo | Analista | Operacion | 3 | Se ve el motivo, siguen los resultados anteriores y se repite con un boton. Que los demas sigan si uno falla es [PROPUESTA] | 13 / 3.4; 09 [USUARIO] |
| CU-15 | Programar el calculo | Administrador | Configuracion | 3 | El modelo se calcula solo, el dia y a la hora elegidos | 13 / 3.4; 09 |
| CU-16 | Ordenar, agrupar y acomodar la tabla | Analista | Consulta | 3 | La tabla queda como el usuario la quiere y lo recuerda | 13 / 3.5; 15 [USUARIO] |
| CU-17 | Crear un campo calculado con condiciones | Analista | Configuracion | 3 | Aparece una columna nueva que se llena sola segun las reglas | 13 / 3.5; 15 [USUARIO] |

## D. Ola 4: Simulacion a ciegas y sala de calculo

| CU | Caso | Actor | Perfil | Ola | Resultado esperado | Fuente |
|---|---|---|---|---|---|---|
| CU-18 | Simular a ciegas | Analista | Operacion | 4 | Se ve quien acerto mas en un tramo que ningun metodo conocia | 13 / 4.1 |
| CU-19 | Arrastrar la cortina | Analista | Operacion | 4 | Se esconden mas o menos meses y los errores se recalculan | 13 / 4.2 |
| CU-20 | Comparar los metodos uno por uno | Analista | Consulta | 4 | Cada metodo tiene su grafica y la tabla dice quien se acerco mas cada mes | 13 / 4.3 [USUARIO] |
| CU-21 | Ver la sala de calculo | Analista | Consulta | 4 | Se ve la carrera de los metodos y como piensa cada uno | 13 / 4.4 |
| CU-22 | Usar la mezcla de los tres mejores, o dejar uno solo | Analista | Operacion | 4 | Cada articulo usa la mezcla, salvo que una persona elija un metodo | 13 / 4.5; 08 [USUARIO] |

## E. Ola 5: Inventarios completo

| CU | Caso | Actor | Perfil | Ola | Resultado esperado | Fuente |
|---|---|---|---|---|---|---|
| CU-23 | Saber que comprar hoy | Comprador | Operacion | 5 | Los semaforos ponen primero lo urgente, con la cantidad sugerida. Semaforo: regla de ejemplo | 13 / 5.1 y 5.2; 02, 10 [USUARIO] |
| CU-24 | Entender de donde sale una compra sugerida | Comprador | Consulta | 5 | La ficha muestra punto de pedido, reserva y cobertura, paso a paso | 13 / 5.1; 10 |
| CU-25 | Fijar la importancia de los articulos | Administrador | Configuracion | 5 | Lo mas importante queda con mas reserva. Niveles: regla de ejemplo | 13 / 5.2; 00 decisiones [USUARIO] |
| CU-26 | Ver cuando seria la proxima venta | Comprador | Consulta | 5 | El articulo muestra un rango de dias con su probabilidad | 13 / 5.3; 07 [USUARIO] |
| CU-27 | Aprobar la compra | Comprador | Operacion | 5 | Una persona ajusta cantidades, aprueba, y las necesidades llegan a Requerimientos y Compras | 13 / 5.4; 00 decisiones [USUARIO] |
| CU-28 | Comparar lo que se predijo con lo que se vendio | Gerencia | Consulta | 5 | El libro de resultados muestra la diferencia mes a mes | 13 / 5.5 |
| CU-29 | Probar con el anio pasado [PROPUESTA] | Gerencia | Consulta | 5 | Se ve que habria pasado con las existencias si se hubiera seguido la sugerencia | 10 [PROPUESTA] |

## F. Ola 6: Presupuesto, redes, produccion y otros inventarios

| CU | Caso | Actor | Perfil | Ola | Resultado esperado | Fuente |
|---|---|---|---|---|---|---|
| CU-30 | Revisar el presupuesto | Gerencia | Operacion | 6 | Se ven los rubros que se pasarian de lo aprobado | 13 / 6; 03 [USUARIO] |
| CU-31 | Saber que publicar en redes | Analista | Consulta | 6 | Se ve que formato crece y cual pierde alcance | 13 / 6; 03 [USUARIO] |
| CU-32 | Saber si la planta alcanza | Analista | Consulta | 6 | Se ven los productos que no caben en la capacidad del mes | 13 / 6; 11 |
| CU-33 | Comprar ropa por tallas | Comprador | Operacion | 6 | Se ve que tallas faltan y que conviene rebajar. Tallas y rebajas: [PROPUESTA] | 13 / 6; 14 [USUARIO] |
| CU-34 | Comprar ferreteria por empaque | Comprador | Operacion | 6 | La compra se redondea al empaque y se ve el dinero quieto. Empaques: [PROPUESTA] | 13 / 6; 14 [USUARIO] |
| CU-35 | Comprar medicamentos sin que se venzan | Comprador | Operacion | 6 | Se descuenta lo que se venceria antes de venderse. Vencimientos: [PROPUESTA] | 13 / 6; 14 [USUARIO] |

## G. Ola 7: Escenarios, modelo propio, IA y ERP

| CU | Caso | Actor | Perfil | Ola | Resultado esperado | Fuente |
|---|---|---|---|---|---|---|
| CU-36 | Guardar un escenario "que pasa si" [PROPUESTA] | Analista | Operacion | 7 | Se comparan varios futuros sin tocar el pronostico real | 13 / 7; 00 [PROPUESTA] |
| CU-37 | Entrenar el modelo propio | Analista | Operacion | 7 | El sistema aprende con los datos de la empresa y dice si le gana a los demas | 13 / 7; 16 [USUARIO] |
| CU-38 | Armar un modelo con ayuda de la IA [PROPUESTA] | Analista | Configuracion | 7 | La IA propone, la persona revisa y aprueba | 13 / 7; 00 [PROPUESTA] |
| CU-39 | Predecir cuando pagaria cada cliente [PROPUESTA] | Gerencia | Consulta | 7 | Se ve la fecha probable de pago. Una prediccion nunca modifica la contabilidad | 13 / 7; 11 [PROPUESTA] |

## Conteo

| Ola | Casos | Configuracion | Operacion | Consulta |
|---|---|---|---|---|
| 1 | 5 | 4 | 1 | 0 |
| 2 | 4 | 1 | 1 | 2 |
| 3 | 8 | 3 | 3 | 2 |
| 4 | 5 | 0 | 3 | 2 |
| 5 | 7 | 1 | 2 | 4 |
| 6 | 6 | 0 | 4 | 2 |
| 7 | 4 | 1 | 2 | 1 |
| **Total** | **39** | **10** | **16** | **13** |

## Historias del simulador

| Historia | Que cuenta | Perfil | Olas | Casos que recorre |
|---|---|---|---|---|
| H1 | Empresa nueva: crear los dos Contenedores y cargar cinco anios por partes | Configuracion | 1 y 2 | CU-01, CU-02, CU-08 |
| H2 | Confirmar los meses en cero | Operacion | 2 | CU-07 |
| H3 | Crear el primer modelo y calcularlo | Operacion | 3 | CU-11, CU-12, CU-13 |
| H4 | Simulacion a ciegas: cortina, carrera y mezcla | Operacion | 4 | CU-18 a CU-22 |
| H5 | El lunes del comprador | Operacion | 5 | CU-23, CU-24, CU-27 |
| H6 | Gerencia mira los resultados | Consulta | 5 | CU-28, CU-29 |
| H7 | Presupuesto | Operacion | 6 | CU-30 |
| H8 | "Que pasa si" y modelo propio | Operacion | 7 | CU-36, CU-37 |

## Reglas que cumple todo el banco

1. Datos inventados siempre: "EMPRESA DEMO", articulos y proveedores ficticios. Sin NIT, cedulas, telefonos ni
   montos reales, y sin las dos series reales que entrego el usuario.
2. Las decisiones pendientes de la Vision **no se deciden aqui**: se simulan con una regla de ejemplo, marcada.
3. Lo que ya existe en ECOREX (Contenedores de datos, Requerimientos y Compras) se nombra como se llama hoy.
4. Una [OBSERVACION] de la Vision no genera casos.
