# ADR-0274: Mapa 3D del cerebro como vista principal

- Estado: Aceptada
- Fecha: 2026-12-30
- Relacionadas: ADR-0183 (cerebro digital), ADR-0200 (modulo Cerebros)

## Contexto

El grafo completo del cerebro era una ventana con ECharts: con cientos de notas quedaba lento, sin color por carpeta y sin
forma de leer una nota sin cerrarlo. El proyecto hermano VISAL resolvio lo mismo con un mapa propio en WebGL2 (su
IMP-158) y el usuario pidio tener esa vista en ECOREX con nuestros colores.

## Decision

1. Se porta el mapa de VISAL: `wwwroot/js/cerebro-mapa.js` (dibujo, camara, buscador, leyenda) y
   `cerebro-mapa-worker.js` (acomodo en un hilo aparte). Sin dependencias ni Node.
2. `/cerebros/{slug}` abre en el mapa; un clic lee la nota al lado. El boton Mapa / Notas cambia de vista y conserva
   ambas. Con `?nota=` y dentro de una maqueta se entra por las notas, como antes. Reemplaza la ventana de grafo; el
   grafo local de la nota sigue en ECharts, que ademas es el respaldo si el navegador no tiene WebGL2.
3. Los datos llegan por partes en `GET /maqueta-cerebro/{slug}/mapa` (NDJSON, `MockupBrainMap`), con la sesion y el
   filtro global del tenant. Lleva titulos y carpetas, nunca el cuerpo de las notas.
4. El color es la carpeta principal. Si una sola carpeta tiene mas de la mitad de las notas, se usan sus subcarpetas.
   VISAL agrupa por "familias" de normas; aqui no aplica.
5. Fondo carbon y tonos del tema oscuro de ECOREX (`--t-*`) tambien en el tema claro: los puntos de luz se suman sobre
   el fondo y sobre blanco no se ven.

## Consecuencias

- Sin migracion. El nodo del grafo trae ahora la carpeta de la nota.
- Los filtros de la ventana anterior pasan a la leyenda (cada grupo se oculta) y al boton "Ocultar sueltas".
- Con "reducir movimiento" en el sistema operativo el mapa no gira ni late. Oculto, no gasta procesador.
- Una mejora del mapa en VISAL se trae a mano: son dos copias.
