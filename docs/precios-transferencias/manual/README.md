# Manual simulado - Modulo Precios de Transferencia (Capa 12)

> **SIMULACION.** La maqueta refleja el modulo real (en construccion, sin publicar) mas las funciones que
> se conservan y se estan construyendo. Cada pantalla de este manual es una captura de la
> **maqueta** (`../maqueta/`), con datos ficticios. Presentar ante la DIAN, correos, IA y publicaciones son simulados.

Hecho con el metodo del kit de manuales simulados, variante **"sin aplicacion"** (nota 17 del vault:
`17 - Hand-off manual simulado Precios de Transferencia`).

## Que hay

| Archivo | Que es |
|---|---|
| `index.html` | Manual con 81 casos de uso (olas 0 a 7 de la ficha + casos propios de la maqueta), capturas con marcas numeradas, enlace de cada paso a su paso en el simulador, seccion "Novedades: cuando algo sale mal" (48 historias NV en 7 grupos, cada una con su pantalla clave y su simulacion), cobertura del simulador, matriz de resultados y decisiones E#. |
| `simulador.html` | 368 simulaciones (6.331 pasos) reproducidas sobre las capturas: la temporada completa (T1, 175 pasos: un encargo nuevo de punta a punta, de marzo a septiembre, hasta el cierre que firma la socia, todos los roles, sin reinicios), 16 historias de usuario (H1-H16, 247 pasos) y los 351 casos automaticos de la maqueta paso a paso (5.909 pasos; 48 de ellos son las novedades NV) con su veredicto CUMPLE / NO CUMPLE. Cursor, campos que se llenan y narracion. |
| `capturas/*.html` | 3.811 pantallas de la maqueta congeladas (DOM serializado, sin scripts ni pestanas ocultas) a 1440x900. |
| `capturas.js` | Tamano y marcas (x, y, w, h) de cada captura. |
| `js/porque.js` | El "por que" de cada simulacion (objetivo, regla y que hace el sistema) y de sus pasos clave, por numero de paso de la maqueta. Es el mismo archivo que `../maqueta/js/porque.js`; lo leen el simulador en vivo, el simulador paso a paso y el generador del manual. |
| `js/historias.js` | Temporada, historias y casos: pasos, captura, acciones (fill, pick, check, click, look), caso de uso del manual y, en los casos, esperado, obtenido y veredicto. |
| `css/ecorex-pt.css` | CSS de la maqueta (ecorex.css + pt.css + sistema.css + vida.css, en ese orden) que usan las capturas. |
| `empaquetar.ps1` | Arma `Manual-PreciosTransferencia-ECOREX.zip` (no se versiona) que abre con doble clic. |

Casos y resultados: `../CASOS-DE-USO.md` (banco) y `../RESULTADOS-CASOS.md` (estado MAQUETA / AMPLIADA; ninguno queda SOLO TEXTO;
decisiones E1-E22, todas resueltas). Los 351 casos automaticos del simulador interno (48 de ellos novedades) de la maqueta estan en `../CASOS-SIMULADOR-MAQUETA.md`.

## Vigencia

Ultima regeneracion completa: **2027-01-02**, sobre la maqueta puesta al dia con el modulo real en siete
frentes (parametros del ano, ficha del encargo, programador y tablero, formularios y portal, matriz y analisis con
IA, emision y maestro, y nombres). Recaptura: temporada 175 de 175 pasos, 16 historias 247 de 247, 351 de 351 casos
cumplen; 3.811 pantallas.

Se conservan en la maqueta, y en el sistema real estan en construccion: idioma y traduccion del informe maestro, XML
del pais por pais, mejora continua con acciones y aprobar desde el celular. Lo que hay que validar con la firma es
una opcion del ano en Parametros, marcada "por validar". Si la maqueta cambia hay que volver a capturar.

## Como verlo

- Con servidor (recomendado): `python -m http.server 8080` en `docs/precios-transferencias/` y abrir
  `http://localhost:8080/manual/index.html`.
- Sin servidor: correr `.\empaquetar.ps1`, descomprimir el ZIP y abrir `index.html` o `simulador.html` con doble clic.

## Como se regeneran las capturas

Se sirven la maqueta y un controlador (`cap.js` + `stories.js` + `temporada.js` + `casos.js`, fuera del repo) en un servidor local; cada historia se
reproduce en la maqueta real (`M.SIMX`), en cada paso se congela el DOM y se miden las marcas con
`getBoundingClientRect` a 1440x900, y todo se escribe en esta carpeta. Si la maqueta cambia, hay que volver a capturar.
