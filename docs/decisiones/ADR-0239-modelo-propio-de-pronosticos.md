# ADR-0239: Modelo propio que aprende con todos los articulos (Pronosticos, ola 7)

- Estado: Aceptado (ola 7, parte 1)
- Fecha: 2026-12-11
- Modulo: Pronosticos
- Relacionados: ADR-0234 (modelos y calculo), ADR-0235 (sala de calculo), ADR-0237 (tipos de negocio), casos CU-36, maqueta `propio.js` / `taller.js`

## Contexto

Los 16 metodos del catalogo miran un articulo a la vez. Una empresa con cientos de articulos tiene patrones que se
repiten entre ellos (diciembre, meses sin ventas, articulos que arrancan) y que ningun metodo por articulo aprende.
La maqueta trae un "modelo propio" que aprende con todos los articulos de la empresa a la vez y compite con los demas.

## Decision

1. **Correccion sobre el promedio, no un metodo mas.** El propio parte del promedio de 7 metodos conocidos
   (mm, ses, holt, hw, cro, sn, reg) y aprende con arboles de decision encadenados (gradient boosting) cuanto se
   equivoca ese promedio segun 12 senales (mismo mes del ano pasado, que tan lejos esta el mes, meses sin ventas,
   lo que hacen todos ese mes...). Es codigo propio en C# (`PronosticoPropio`), sin librerias externas ni servicios:
   **solo aprende con datos de esta empresa** y nunca sale de ella.
2. **Se entrena en cada calculo, como un paso aparte.** No es una funcion por articulo: el calculador guarda las
   historias de los articulos listos y, antes de mezclar, entrena dos veces con los que mas venden
   (tope 400): una **sin los meses escondidos**, para medirlo a ciegas igual que a los demas, y otra con todo, para
   predecir. Si falla o no alcanza, el calculo sigue sin el y lo anota en la bitacora.
3. **Para solo cuando deja de mejorar.** Se reserva un examen interno (los ultimos 12 meses de un grupo de articulos);
   de 80 rondas queda con las que mejoraron ese examen. La curva y el bosque de la pantalla muestran eso.
4. **Tres modos por modelo** (`PronosticoOpciones.Propio`, en `opciones_json`, sin migracion):
   - **Solo observa** (por defecto): se entrena, se mide y se compara, pero no se usa.
   - **Compite**: se usa en un articulo solo si a ciegas se equivoca menos que lo que el articulo ya tenia, y nunca
     donde una persona eligio el metodo a mano.
   - **Apagado**: no se entrena.
5. **Minimo para entrenar** **[REGLA DE EJEMPLO]**: 60 ejemplos y 18 meses de historia; con menos de 50 articulos se
   avisa que lo normal es que todavia no gane.
6. **Se muestra en la pestana "Modelo propio"** del modelo: como aprende, en que se fija, si le gana a los demas
   (con el mismo error ponderado por ventas de la carrera) y donde acierta mas.

## Consecuencias

- Un calculo tarda unos segundos mas cuando el propio no esta apagado (120 articulos x 60 meses: ~5 s).
- El entrenamiento es determinista: el mismo historico da el mismo modelo.
- El resumen (`PronosticoPropioResumen`) va dentro del `resumen_json` de la corrida; no hay tablas nuevas.
