# ADR-0240: Escenarios "que pasa si" sobre el pronostico vigente (Pronosticos, ola 7)

- Estado: Aceptado (ola 7, parte 2)
- Fecha: 2026-12-11
- Modulo: Pronosticos
- Relacionados: ADR-0236 (del pronostico a la compra), ADR-0239 (modelo propio), caso CU-36, historia H8, maqueta `futuro.js`

## Contexto

Antes de comprar, la persona quiere ver que pasaria si las ventas cambian, si el proveedor se demora o si la demanda
resulta mas baja o mas alta de lo esperado, y comparar varios futuros sin tocar el pronostico real ni la compra sugerida.

## Decision

1. **Un escenario no se calcula aparte: es otra lectura de la tabla.** `FilasAsync` recibe un `PronosticoQueSi` opcional
   y, solo para esa lectura, multiplica lo que se venderia y suma dias a la entrega. Todo lo demas (existencias, nivel
   de servicio, empaque, lotes, semaforo) sale igual que en la tabla. Nada se guarda en las corridas ni en los resultados.
2. **Tres palancas, como la maqueta** **[REGLA DE EJEMPLO]**:
   - Las ventas cambian de -50% a +100%.
   - El proveedor tarda de 0 a 45 dias mas.
   - La demanda resulta baja, esperada o alta: baja o alta mueve cada articulo tanto como suele equivocarse su
     pronostico (su error a ciegas), con tope de 40%. Sin error medido, el promedio del modelo.
3. **Tres cifras por escenario**: costo de la compra sugerida (los articulos sin costo no suman), articulos por comprar
   ya (estado en rojo) y unidades que se venderian en 12 meses. Siempre contra "lo que dice hoy el pronostico".
4. **Se guardan en el modelo** (`PronosticoOpciones.Escenarios`, dentro de `opciones_json`; hasta 12, sin migracion).
   Sin nombre, se nombran con lo que cambian. El asistente de configuracion no los toca: al guardar el modelo se
   conservan los escenarios y el modo del modelo propio que ya tenia.
5. **Solo para modelos de inventario** (inventario, ropa, ferreteria, medicamentos): es donde hay compra que comparar.

## Consecuencias

- Mover un control recalcula en el servidor; si llegan varios cambios seguidos, se calcula al final con el ultimo.
- Las opciones del modelo se comparan por contenido (la lista de escenarios incluida).
