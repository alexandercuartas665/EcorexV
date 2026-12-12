# Manual simulado - Modulo Precios de Transferencia (Capa 12)

> **SIMULACION.** El modulo esta en diseno, no construido. Cada pantalla de este manual es una captura de la
> **maqueta** (`../maqueta/`), con datos ficticios. Presentar ante la DIAN, correos, IA y publicaciones son simulados.

Hecho con el metodo del kit de manuales simulados, variante **"sin aplicacion"** (nota 17 del vault:
`17 - Hand-off manual simulado Precios de Transferencia`).

## Que hay

| Archivo | Que es |
|---|---|
| `index.html` | Manual con 48 casos de uso (olas 0 a 7 de la ficha + casos propios de la maqueta), capturas con marcas numeradas, matriz de resultados y decisiones E#. |
| `simulador.html` | 12 historias de usuario (H1-H12, 144 pasos) reproducidas sobre las capturas: cursor, campos que se llenan y narracion. |
| `capturas/*.html` | 151 pantallas de la maqueta congeladas (DOM serializado, sin scripts) a 1440x900. |
| `capturas.js` | Tamano y marcas (x, y, w, h) de cada captura. |
| `js/historias.js` | Las historias: pasos, captura, acciones (fill, pick, check, click, look) y caso de uso del manual. |
| `css/ecorex-pt.css` | CSS de la maqueta (ecorex.css + pt.css) que usan las capturas. |
| `empaquetar.ps1` | Arma `Manual-PreciosTransferencia-ECOREX.zip` (no se versiona) que abre con doble clic. |

Casos y resultados: `../CASOS-DE-USO.md` (banco) y `../RESULTADOS-CASOS.md` (estado MAQUETA / AMPLIADA; ninguno queda SOLO TEXTO;
decisiones E1-E18, E1 abierto). Los 55 casos automaticos del simulador interno de la maqueta estan en `../CASOS-SIMULADOR-MAQUETA.md`.

## Como verlo

- Con servidor (recomendado): `python -m http.server 8080` en `docs/precios-transferencias/` y abrir
  `http://localhost:8080/manual/index.html`.
- Sin servidor: correr `.\empaquetar.ps1`, descomprimir el ZIP y abrir `index.html` o `simulador.html` con doble clic.

## Como se regeneran las capturas

Se sirven la maqueta y un controlador (`cap.js` + `stories.js`, fuera del repo) en un servidor local; cada historia se
reproduce en la maqueta real (`M.SIMX`), en cada paso se congela el DOM y se miden las marcas con
`getBoundingClientRect` a 1440x900, y todo se escribe en esta carpeta. Si la maqueta cambia, hay que volver a capturar.
