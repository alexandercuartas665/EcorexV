# ADR-0245: Comprar cada tantos dias y contra pedido (Pronosticos)

- Estado: Aceptado
- Fecha: 2026-12-16
- Modulo: Pronosticos
- Relacionados: ADR-0234 (metodos), ADR-0236 (del pronostico a la compra), ADR-0237 (opciones por tipo)

## Contexto

Se probo el modulo en local con ventas e inventario reales de un cliente que compra cada 15 dias. Salieron tres diferencias
con la forma en que compra:

- La regla del ADR-0236 supone que se puede pedir cualquier dia. Si solo se compra cada 15, un articulo que hoy esta apenas
  por encima del punto de pedido se agota antes de la compra siguiente.
- Se sugeria comprar una o dos unidades de muchos articulos que casi no se venden y que el cliente solo compra por encargo.
- Con 19 meses de historia, "Anio pasado" copiaba meses en cero que no eran temporada sino casualidad, y daba pronostico cero.

## Decision

1. **Cada cuanto se compra** es una opcion del modelo (`CadaDias`, en las opciones; 0 = cuando haga falta, como hasta ahora).
   Con un valor, "hay que tener" = lo que se venderia hasta que llegue el pedido siguiente (entrega + dias entre compras) +
   reserva de ese mismo plazo, y la sugerencia es lo que falte para llegar ahi. Ya no se suma un mes mas.
   "Comprar ya" no cambia: no alcanza hasta que llegue este pedido.
2. **Contra pedido**: no se guarda, no se sugiere comprar, no pide atencion y no entra en la prueba con el anio pasado. Se
   elige por importancia (`ContraPedido` en las opciones, por ejemplo "C") y cada articulo puede quedar distinto
   (`pronostico_articulos.contra_pedido`, nula = lo que diga su importancia). Si queda algo guardado que se vence, se avisa.
3. **"Anio pasado" pide 2 anios de historia**, como los demas metodos con temporada. Tampoco entra en "Combinado" con menos.

4. **Los cortes de importancia se cambian** en "Importancia" (`CorteA` y `CorteB` en las opciones, de 1 a 99, B mayor que A).
   Sin cambiarlos siguen en 70% y 90%. La pantalla cuenta cuantos quedan en cada grupo antes de guardar.

## Consecuencias

- Migracion dual aditiva `PronosticosContraPedido`: una columna nula. Los modelos que ya existen compran igual que antes.
- Los articulos con 12 a 23 meses cambian de metodo en el proximo calculo, y alli no hay comparacion con "copiar el anio pasado".
- Simulacion junio a noviembre con los datos del cliente (76 articulos, compra cada 15 dias, entrega en 7). Ventas sin atender
  e inventario promedio: herramienta del cliente 1,1% y 1.167; antes 4,5% y 958; ahora 1,7% y 1.107.
- `docs/pronosticos/verificacion/inventario.py` repite las cuentas nuevas por aparte.

## Por decidir

(Resuelto el 2026-12-16) Un modelo nuevo empieza con cortes de 80% y 95%. Los que ya existian siguen en 70% y 90%.
