# ADR-0236: Del pronostico a la compra (Pronosticos, ola 5)

- Estado: Aceptado (ola 5)
- Fecha: 2026-12-11
- Modulo: Pronosticos
- Relacionados: ADR-0234 (modelos y calculo), ADR-0235 (mezcla), Requerimientos y Compras, casos CU-23 a CU-29, historias H5 y H6

## Contexto

El pronostico ya dice cuanto se venderia. Falta lo que le sirve al comprador: cuanto pedir, cuando, que es urgente, y que su
decision llegue a Requerimientos y Compras sin volver a escribirla. El usuario pidio sugerir y que una persona apruebe.

## Decision

1. **Punto de pedido** = lo que se venderia mientras llega el pedido + reserva. Si lo disponible (bodega mas en camino, sumando
   todas las bodegas) esta por debajo, se sugiere llegar a ese punto y cubrir un mes mas. Si no, la sugerencia es cero.
2. **La reserva sale del error medido a ciegas**, no de un porcentaje fijo: un articulo dificil de predecir guarda mas.
   Cuanto mas depende de la importancia (A 98%, B 95%, C 90% de las veces sin agotarse). **[REGLA DE EJEMPLO]**
3. **La importancia es por dinero**: A los del primer 70%, B los del siguiente 20%, C los demas. Se mide a costo; si casi
   nadie (menos del 90%) tiene costo, a precio de venta; y si tampoco, en unidades. Una persona puede cambiarla por articulo.
4. **Costo, proveedor y dias de entrega salen de las ventas cargadas** y se pueden corregir por articulo
   (`pronostico_articulos`). Sin dato, se usa el general del modelo. Nada de esto es obligatorio: sin costos no hay total en
   dinero, pero la sugerencia sale igual.
5. **Los colores cambian de regla**: "Comprar ya" es que lo disponible no alcanza hasta que llegue un pedido; "Pedir pronto",
   que alcanza pero esta bajo el punto de pedido. Antes eran dias fijos (15 y 30). Las columnas viejas siguen en la base:
   nulas apagan la regla.
6. **Aprobar crea una necesidad por articulo en Requerimientos y Compras**, con origen "Reabastecimiento", en una sola
   transaccion: todas o ninguna. La fila del modelo se bloquea, asi dos personas a la vez no piden lo mismo dos veces.
7. **Lo aprobado queda marcado "En Compras" y no se puede volver a pedir** hasta que alguien diga "Ya llego" o la necesidad se
   cierre o se quite alla. No baja la sugerencia: eso lo hara el dato de "en camino" al actualizarse.
8. **La proxima venta es un rango, no una fecha**, del articulo y no de un cliente. Con menos de 4 dias de venta en dos anios,
   no se dice nada.
9. **El libro compara contra lo guardado**: de cada mes manda el ultimo pronostico hecho antes de que pasara. Si no hay, se
   muestra lo que se habria dicho sin verlo y se marca "A ciegas". Tambien compara lo pedido con lo vendido desde entonces,
   que es el criterio de salida del piloto.
10. **La prueba con el anio pasado** repite los meses escondidos dia por dia. "Como antes" es pedir lo del mes pasado.
    **[PROPUESTA] [REGLA DE EJEMPLO]**
11. **"Que pasa si" no guarda nada**: usa las mismas cuentas con otros dias de entrega u otras ventas.

## Consecuencias

- Migracion dual aditiva `PronosticosInventario`: tablas `pronostico_articulos` y `pronostico_envios`, y columnas en modelos y
  resultados. Los calculos anteriores no traen costo, proveedor, ritmo de venta ni meses a ciegas hasta volver a calcular.
- `docs/pronosticos/verificacion/inventario.py` repite las cuentas por aparte; sus numeros estan en `PronosticoInventarioTests`.

## Por decidir (marcado en pantalla)

Los porcentajes de reserva y quien marca lo critico (E4), si cada bodega se compra por separado (E7), y con que se compara
"como antes" (E16, E19). No hay multiplos de empaque ni minimos de compra.
