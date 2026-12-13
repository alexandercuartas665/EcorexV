# ADR-0237: Cada negocio con sus avisos (Pronosticos, ola 6)

- Estado: Aceptado (ola 6)
- Fecha: 2026-12-11
- Modulo: Pronosticos
- Relacionados: ADR-0234 (modelos y calculo), ADR-0236 (del pronostico a la compra), casos CU-30 a CU-35, historia H7

## Contexto

Hasta la ola 5 solo se podia crear un modelo de inventario. La maqueta aprobada trae siete tipos: inventario, presupuesto,
redes sociales, produccion, y tres inventarios con lo propio de su negocio (ropa por tallas, ferreteria por empaque,
medicamentos por lote). El calculo del pronostico es el mismo para todos; lo que cambia es con que se compara y que se avisa.

## Decision

1. **Un solo calculo, siete lecturas.** El tipo del modelo (`PronosticoTipo`, ahora 7 valores) no cambia los metodos ni la
   simulacion a ciegas: cambia la tabla, los colores y la ficha. Las cuentas propias de cada tipo viven en
   `PronosticoOtros` (puras: no leen ni guardan nada) y se aplican al armar la tabla, igual que el semaforo de inventario.
2. **Las reglas de cada tipo se guardan en el modelo** (`opciones_json`, `PronosticoOpciones`) y se cambian en el paso
   "Cuando avisar" del asistente. Un modelo de antes de esta ola lee las de ejemplo. **[REGLA DE EJEMPLO]** todas:
   - Presupuesto: lo previsto para los proximos 12 meses contra lo aprobado. Mas de 8%: "Se pasa"; mas de 3%: "Vigilar";
     si no, "En linea". Sin presupuesto escrito: "Sin presupuesto".
   - Redes: el alcance de los proximos 12 meses contra los ultimos 12. Baja mas de 5%: "Cayendo"; sube mas de 8%:
     "Creciendo"; si no, "Estable".
   - Produccion: lo que se necesita el proximo mes contra la capacidad del mes. Mas de 100%: "No alcanza"; mas de 85%:
     "Al limite"; menos de 45%: "Capacidad libre"; si no, "Alcanza".
   - Ropa: la talla es lo que va despues de un separador en el codigo ("CAMISA-01/M", separador "/"). Si una talla no alcanza
     pero la referencia completa si, es "Faltan tallas"; si tampoco alcanza la referencia, "Reponer ya". Con existencias para
     mas de 150 dias: "Rebajar".
   - Ferreteria: la compra sube al empaque completo (23 en cajas de 25 son 25). Con existencias y sin venderse en mas de 180
     dias: "Sin movimiento", no se sugiere comprar y se ve el dinero en bodega.
   - Medicamentos: las existencias pueden venir por lote, con fecha de vencimiento. Sale primero lo que vence primero, al
     ritmo del pronostico; lo que se venceria antes de venderse no cuenta como disponible. Si lo que sirve alcanza pero algo
     se venceria: "Por vencer". La importancia se dice Vital, Esencial y No esencial.
3. **La meta la escribe una persona.** El presupuesto aprobado y la capacidad del mes se escriben por renglon en la ficha
   (`pronostico_articulos.meta`); el empaque, igual (`pronostico_articulos.empaque`). No salen de ningun archivo todavia.
4. **Presupuesto, redes y produccion no miran existencias**: al guardar, se quita la que tuvieran. No tienen compra ni
   aprobacion a Compras.
5. **Las existencias aceptan Lote y Vence el.** Un articulo puede venir en varias lineas, una por lote; la linea se reconoce
   por articulo, bodega y lote. Un Contenedor de existencias de antes de esta ola recibe esas dos columnas la primera vez que
   un archivo las trae.
6. **Sin fecha de la ultima venta no se dice "Sin movimiento"**: no saberlo no es lo mismo que no venderse.
7. Las columnas nuevas (aprobado, diferencia, cambio, capacidad, uso, referencia, empaque, dinero en bodega, se vencerian)
   tambien se pueden usar en los campos propios y en sus formulas.

## Consecuencias

- Migracion dual aditiva `PronosticosOtros`: `pronostico_modelos.opciones_json` (por defecto `{}`) y
  `pronostico_articulos.meta` y `empaque`. Nada se borra ni se renombra.
- Las cuentas estan en `PronosticoOtrosTests` (a mano) y los recorridos completos en `PronosticoTests` (integracion).

## Por decidir (marcado en pantalla)

- E17: los porcentajes y dias de cada aviso. Son de ejemplo y se cambian por modelo.
- E18: una coleccion nueva de ropa no tiene historia. Hoy se pronostica con lo que haya; falta decidir si se presta la
  historia de una prenda parecida.
- E21: tallas, empaques y lotes se toman del codigo del articulo, de la ficha y de las existencias. Si el sistema del cliente
  los trae en otra columna, se agrega su lectura.
- Si el presupuesto debe compararse con el anio calendario (lo gastado mas lo que falta hasta diciembre) en vez de los
  proximos 12 meses. Se siguio la maqueta.
