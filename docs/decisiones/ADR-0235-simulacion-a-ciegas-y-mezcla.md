# ADR-0235: Simulacion a ciegas, sala de calculo y mezcla de los 3 mejores (Pronosticos, ola 4)

- Estado: Aceptado (ola 4)
- Fecha: 2026-12-11
- Modulo: Pronosticos
- Relacionados: ADR-0234 (modelos y calculo), maqueta `docs/pronosticos/maqueta`, casos CU-18 a CU-22, historia H4

## Contexto

El usuario quiere ver que tanto acierta cada metodo antes de confiar, y decidio que cada articulo mezcle sus 3 mejores
metodos, con la opcion de dejar uno solo. La ola queda lista cuando los errores coinciden con un calculo hecho aparte y se
comprueba que ningun metodo vio el tramo escondido.

## Decision

1. **Nadie ve lo escondido, por construccion.** `PronosticoCiegas` recorta la historia en la primera linea y todo lo demas
   (metodos, examenes, mezcla) recibe solo el pedazo visto. No hay un "no mires": el dato no llega.
2. **La mezcla escoge con examenes, no con el resultado que se muestra.** Cada metodo adivina 12 meses en tres epocas
   pasadas (hace 12, 18 y 24 meses); los que menos se equivocan, hasta 3, se promedian. Escoger mirando los meses que despues se
   usan para medir haria ver la mezcla mejor de lo que es.
   **[USUARIO, 2026-12-11]** El que se equivoque mas de 1,5 veces lo que se equivoca el mejor no entra, aunque quede uno
   solo: en los datos de demostracion, meter siempre tres fallaba 23,1% y con esta regla 16,1%.
3. **La nota de los articulos que mas venden ayuda un poco** (hasta 100, con el peso de dos epocas): una sola epoca con
   suerte no decide, y un articulo nuevo, que no alcanza a rendir examen, puede mezclar.
4. **El calculo va en dos pasadas**: primero cada articulo con todos los metodos y sus examenes; al final, cuando ya se
   conoce la nota de los vecinos, la mezcla. El error de la mezcla se mide igual que el de los demas.
5. **Dejar un solo metodo es una eleccion por articulo** (`pronostico_elecciones`), que aplica de una vez y se respeta en los
   proximos calculos. Si ese metodo deja de servir, vuelve la mezcla y se avisa en el articulo.
6. **La simulacion se calcula al momento y no se guarda.** Usa las series que la pantalla ya tiene.
7. **El avance de la corrida viaja en `avance_json`**: la carrera de metodos, lo ultimo que termino y un articulo de muestra.
8. **Los dibujos van en `wwwroot/js/pronosticos.js`**, sin librerias: grafico con cortina, animaciones "como piensa"
   (las mismas de la maqueta aprobada) y confeti. El servidor calcula; el navegador solo dibuja.

## Consecuencias

- Migracion dual aditiva `PronosticosMezcla`: tabla `pronostico_elecciones`, columnas `avance_json` y `mezcla`.
- Calcular cuesta mas: cada metodo corre ocho veces por articulo en vez de dos.
- Los calculos anteriores a esta ola siguen mostrando un solo metodo hasta que se vuelva a calcular.
- `docs/pronosticos/verificacion/mezcla.py` repite la cuenta por aparte; sus numeros estan en `PronosticoMezclaTests`.
