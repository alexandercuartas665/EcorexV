# Manual simulado del modulo Pronosticos

> SIMULACION - modulo en diseno, no construido. Las pantallas son una maqueta.

Manual con los 39 casos de uso de `../CASOS-DE-USO.md` y simulador con 8 historias. No hay aplicacion detras:
todo sale de `../maqueta/maqueta-pronosticos.html`. Estados y preguntas abiertas en `../RESULTADOS-CASOS.md`.

## Abrirlo

`.\empaquetar.ps1` deja `Manual-Pronosticos-ECOREX.zip` (no se versiona). Se descomprime y se abre con doble clic
`index.html` o `simulador.html`, en Chrome o Edge, sin servidor.

Desde el repo, sin empaquetar, hay que servir la carpeta, porque un navegador no deja leer las capturas de `file://`:

```powershell
python -m http.server 8796 --bind 127.0.0.1 --directory docs/pronosticos/manual
```

## Que hay

- `index.html`, `css/manual.css`, `js/manual.js`: el manual. Indice, filtros por perfil y por ola, buscador y visor
  ampliado al pulsar una pantalla.
- `simulador.html`, `css/simulador.css`, `js/simulador.js`, `js/historias.js`: las historias. Paso a paso o con
  **Reproducir**, de 1 a 10 segundos por paso. Teclado: flechas, espacio, Inicio.
- `capturas/*.html`: la maqueta **congelada** en cada paso (1440x900), sin scripts ni enlaces. Se ven en un iframe
  escalado; no son imagenes.
- `capturas.js`: donde va cada marca numerada, medida en la maqueta en vivo.
- `css/ecorex-app.css`: los estilos de la maqueta, con las animaciones ya terminadas.

## Regenerar

Necesita Node y Chrome o Edge. No usa servidor ni base de datos.

```powershell
node herramientas/capturar.mjs          # todas las capturas (unos 10 minutos)
node herramientas/capturar.mjs s61 h3   # solo las que empiezan asi
node herramientas/armar.mjs             # index.html, simulador.html, historias.js y RESULTADOS-CASOS.md
.\empaquetar.ps1
```

- `herramientas/definicion.mjs`: que pantalla se captura, que se hace antes y que se marca.
- `herramientas/contenido.mjs`: los textos de los casos, las historias y los vacios. Las tildes van como `\uXXXX`.
- `herramientas/armar.mjs`: la estructura de las paginas. Avisa si un caso apunta a una captura o marca que no existe.

`index.html`, `simulador.html`, `js/historias.js` y `../RESULTADOS-CASOS.md` se generan: no editarlos a mano.
Al capturar, cada marca se vuelve a medir en la captura ya congelada; si se corrio o quedo fuera, sale un aviso.

Si cambia la maqueta: editar `../maqueta/fuente`, correr `../maqueta/arma.ps1` y repetir las capturas afectadas.

## Reglas

- Todas las paginas llevan el aviso de SIMULACION. No quitarlo mientras el modulo no exista.
- Lo que el usuario no ha aprobado dice `[PROPUESTA]`; lo que no ha decidido dice "Regla de ejemplo".
- Solo datos inventados: EMPRESA DEMO, articulos, proveedores y personas ficticios. Nada de NIT, telefonos,
  claves ni series reales.
- Todo el contenido es ASCII (entidades HTML, escapes CSS y JS).
