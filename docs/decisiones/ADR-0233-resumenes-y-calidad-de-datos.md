# ADR-0233: Resumenes y calidad de los datos (Pronosticos, ola 2)

- Estado: Aceptado (ola 2)
- Fecha: 2026-12-10
- Modulo: Pronosticos + Contenedor de datos
- Relacionados: ADR-0232 (historicos de gran volumen), maqueta `docs/pronosticos/maqueta`, casos CU-06 a CU-09

## Contexto

Con millones de ventas, ninguna pantalla ni calculo puede leer los registros cada vez. Ademas un pronostico con datos
malos es peor que no tenerlo: un mes agotado parece falta de ventas, y unas existencias viejas piden comprar de mas.

## Decision

1. **Tres tablas de resumen** por Historico: `historico_dias` (total de cada dia), `historico_meses` (articulo + bodega +
   mes) e `historico_articulos` (total de cada articulo). Son derivadas: se pueden borrar y rehacer siempre.
2. **Se rehacen completas, en una sola transaccion**, con INSERT ... SELECT ... GROUP BY dentro de la base. No se llevan
   por diferencias: una correccion o un reemplazo de periodo tambien cambia lo viejo, y un resumen que se desvia sin
   avisar es el peor de los errores.
3. **Como se sabe que esta al dia**: cada escritura deja `cambio_at`; al terminar, el resumen copia en `resumido_at` el
   `cambio_at` que leyo AL EMPEZAR. Esta listo solo si son iguales. Si entraron datos a mitad, no coinciden y se rehace.
4. **Se espera a que el Historico este quieto** (5 segundos sin cambios y sin cargas en marcha) para no resumir entre
   parte y parte.
5. **Un articulo por dia o por semana** sale de los registros por el indice (articulo, fecha), solo en la ventana que se
   muestra. Guardar articulo + dia seria casi tan grande como los registros.
6. **Meses en cero**: el sistema pregunta y una persona decide; nunca corrige solo. La respuesta se guarda aparte
   (`historico_meses_cero`) y sobrevive a las cargas. Si despues llegan ventas de ese mes, la pregunta desaparece.
7. **Existencias y compras en camino**: son un Contenedor NORMAL (se ve y se edita donde siempre) mas una fila en
   `existencia_contenedores` que dice que columna cumple cada papel. No se creo otro tipo de Contenedor.
8. **Cada dato con su fecha**: si la fila no la trae, vale el dia en que se cargo o cambio. Los dias se cuentan con la
   zona horaria del tenant.

## Reglas de ejemplo (pendientes del usuario, marcadas en pantalla)

- E11: se pregunta por un unico mes en cero entre dos con ventas, en articulos con 12 meses o mas de historia y a lo
  sumo 15% de meses en cero. Se sugiere el promedio de los dos vecinos.
- E12: el dato de existencias es viejo si pasa de 3 dias (se cambia en cada Contenedor).

## Consecuencias

- Migracion dual aditiva `AddHistoricoResumenes` (dos columnas y cinco tablas).
- Rehacer todo cuesta un recorrido completo del Historico por cada carga. Con el tope actual es aceptable; si un cliente
  carga cada pocos minutos, el paso siguiente es rehacer solo los meses tocados.
