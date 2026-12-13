# ADR-0234: Modelos, metodos y calculo del pronostico (Pronosticos, ola 3)

- Estado: Aceptado (ola 3)
- Fecha: 2026-12-11
- Modulo: Pronosticos
- Relacionados: ADR-0232 (historicos), ADR-0233 (resumenes y existencias), maqueta `docs/pronosticos/maqueta`, casos CU-10 a CU-17

## Contexto

Con los Historicos y sus resumenes listos falta lo principal: que una persona arme un modelo sin ayuda, que el sistema
calcule cientos o miles de articulos sin que uno malo tumbe a los demas, y que el resultado se lea en una tabla con la
misma dinamica de Mantenimientos y Conciliacion DIAN, con columnas propias y formulas con condiciones.

## Decision

1. **Modelo y metodo son cosas distintas.** Modelo es lo que configura el usuario (que datos, que metodos, que reglas);
   metodo es la matematica. Hay 16 metodos; el propio (entrenado con los datos de la empresa) es de la ola 7.
2. **Los metodos estan escritos en C#, sin librerias ni servicios aparte.** Son formulas conocidas, corren en el mismo
   proceso y no sacan datos de la empresa.
3. **Cada articulo se queda con el metodo que menos se equivoca**: se esconden los ultimos meses, cada metodo los adivina
   y se compara. El error es WAPE (de cada 100 unidades reales, en cuantas se equivoco): no se rompe con meses en cero.
4. **Solo cuentan meses completos.** No entra el mes en curso, ni un mes ya pasado cuyos datos llegan a menos de 6 dias
   de su final: en la prueba real ese mes a medias parecia una caida y subia el error del 15% al 22%. Se avisa en la
   bitacora que se dejo por fuera.
5. **Corrida en segundo plano** con cola en la base (`pronostico_corridas`), senal de vida y dos intentos si el servidor
   se apaga a mitad. Un metodo que falla se descarta; un articulo que falla queda marcado y los demas siguen.
6. **Los resultados viejos se ven hasta que hay nuevos**: el modelo apunta a su corrida vigente (`corrida_vigente_id`) y solo
   cambia cuando la nueva termina. Se guarda la vigente y la ultima de cada mes durante un anio.
7. **La serie y el pronostico van como JSON por articulo**, no como una fila por mes: siempre se leen completos.
8. **La tabla usa EcxGrid**, el componente que ya tienen los otros modulos: ordenar, agrupar, mover, ocultar, filtrar,
   guardar vistas y recordar por persona salen de ahi, sin repetir codigo.
9. **Formulas propias** con un interprete pequeno y cerrado (`PronosticoFormula`): no ejecuta codigo ni toca la base. Los
   errores dicen que pasa y en que posicion. El armador de condiciones escribe la misma formula, asi que hay un solo motor.

## Reglas de ejemplo (pendientes del usuario, marcadas en pantalla)

- E3: Comprar ya con menos de 15 dias, Pedir pronto con menos de 30, Sobra con mas de 180.
- E6 permisos: ve y edita quien tenga acceso al menu. E7: se pronostica por articulo, sin bodega.
- E8: una devolucion mayor que las ventas del mes cuenta como cero. E16: se guarda un anio de resultados.

## Consecuencias

- Migracion dual aditiva `PronosticosModelos` (modelos, corridas, resultados y valores de campos propios).
- El calculo usa como mucho la mitad de los procesadores (tope 4) para no frenar la aplicacion.
- Con un Historico muy grande conviene elegir "los que mas se venden"; la sala de calculo aparte es de la ola 4.
