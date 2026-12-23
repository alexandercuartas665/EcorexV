# Manual simulado - Modulo Precios de Transferencia (Capa 12)

> **SIMULACION.** El modulo esta en diseno, no construido. Cada pantalla de este manual es una captura de la
> **maqueta** (`../maqueta/`), con datos ficticios. Presentar ante la DIAN, correos, IA y publicaciones son simulados.

Hecho con el metodo del kit de manuales simulados, variante **"sin aplicacion"** (nota 17 del vault:
`17 - Hand-off manual simulado Precios de Transferencia`).

## Que hay

| Archivo | Que es |
|---|---|
| `index.html` | Manual con 81 casos de uso (olas 0 a 7 de la ficha + casos propios de la maqueta), capturas con marcas numeradas, enlace de cada paso a su paso en el simulador, seccion "Novedades: cuando algo sale mal" (48 historias NV en 7 grupos, cada una con su pantalla clave y su simulacion), cobertura del simulador, matriz de resultados y decisiones E#. |
| `simulador.html` | 271 simulaciones (4.305 pasos) reproducidas sobre las capturas: la temporada completa (T1, 175 pasos: un encargo nuevo de punta a punta, de marzo a septiembre, hasta el cierre que firma la socia, todos los roles, sin reinicios), 16 historias de usuario (H1-H16, 253 pasos) y los 254 casos automaticos de la maqueta paso a paso (3.877 pasos; 48 de ellos son las novedades NV) con su veredicto CUMPLE / NO CUMPLE. Cursor, campos que se llenan y narracion. |
| `capturas/*.html` | 2.688 pantallas de la maqueta congeladas (DOM serializado, sin scripts ni pestanas ocultas) a 1440x900. |
| `capturas.js` | Tamano y marcas (x, y, w, h) de cada captura. |
| `js/porque.js` | El "por que" de cada simulacion (objetivo, regla y que hace el sistema) y de sus pasos clave, por numero de paso de la maqueta. Es el mismo archivo que `../maqueta/js/porque.js`; lo leen el simulador en vivo, el simulador paso a paso y el generador del manual. |
| `js/historias.js` | Temporada, historias y casos: pasos, captura, acciones (fill, pick, check, click, look), caso de uso del manual y, en los casos, esperado, obtenido y veredicto. |
| `css/ecorex-pt.css` | CSS de la maqueta (ecorex.css + pt.css + sistema.css + vida.css, en ese orden) que usan las capturas. |
| `empaquetar.ps1` | Arma `Manual-PreciosTransferencia-ECOREX.zip` (no se versiona) que abre con doble clic. |

Casos y resultados: `../CASOS-DE-USO.md` (banco) y `../RESULTADOS-CASOS.md` (estado MAQUETA / AMPLIADA; ninguno queda SOLO TEXTO;
decisiones E1-E22, todas resueltas). Los 254 casos automaticos del simulador interno (48 de ellos novedades) de la maqueta estan en `../CASOS-SIMULADOR-MAQUETA.md`.

## Vigencia

Ultima regeneracion completa: **2026-12-22**, sobre la maqueta corregida en los ocho frentes de la
auditoria, con el analisis propio del prestamo, los menores cerrados y el semaforo completo: cuenta
los pendientes vencidos del cliente contra una fecha limite de insumos por encargo (seccion 10 de
`../AUDITORIA-CABO-A-RABO.md`). Recaptura: temporada 175 de 175 pasos, 16 historias 253 de 253,
254 de 254 casos cumplen; 2.688 pantallas. De la auditoria quedan solo las diferencias declaradas
frente al requerimiento y lo que hay que validar con la firma. Si la maqueta cambia hay que volver a
capturar.

## Como verlo

- Con servidor (recomendado): `python -m http.server 8080` en `docs/precios-transferencias/` y abrir
  `http://localhost:8080/manual/index.html`.
- Sin servidor: correr `.\empaquetar.ps1`, descomprimir el ZIP y abrir `index.html` o `simulador.html` con doble clic.

## Como se regeneran las capturas

Se sirven la maqueta y un controlador (`cap.js` + `stories.js` + `temporada.js` + `casos.js`, fuera del repo) en un servidor local; cada historia se
reproduce en la maqueta real (`M.SIMX`), en cada paso se congela el DOM y se miden las marcas con
`getBoundingClientRect` a 1440x900, y todo se escribe en esta carpeta. Si la maqueta cambia, hay que volver a capturar.
