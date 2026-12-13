---
tipo: receta
tema: marketing
---

# MK15 - Receta leer resultados de las publicaciones

Volver a [[00 - LEEME PRIMERO]].

## Como le fue a lo publicado

Sin argumentos: los ultimos 30 dias, todas las redes, de mas a menos vistas.

```json
{"name": "estudio_resultados", "arguments": {}}
{"name": "estudio_resultados", "arguments": {"desde": "2026-12-01", "hasta": "2026-12-31", "canal": "instagram"}}
{"name": "estudio_resultados", "arguments": {"pieza": "<id de la pieza>"}}
```

Con `actualizar: true` pide cifras frescas a Facebook e Instagram en ese momento (no mas de una vez por minuto):

```json
{"name": "estudio_resultados", "arguments": {"actualizar": true}}
```

La respuesta trae `totales` (por red) y `publicaciones` (una por una, con `enlace` para abrirla).

## Que significa cada cifra

| Cifra | Que es | Donde |
|---|---|---|
| `vistas` | Veces que se vio (una persona puede contar varias) | WhatsApp, Facebook, Instagram |
| `alcance` | Personas distintas que la vieron | Facebook, Instagram |
| `me_gusta` | Me gusta y reacciones | Facebook, Instagram |
| `comentarios` | CUANTOS comentarios hay; el texto se lee en la red | Facebook, Instagram |
| `compartidos` | Veces que se compartio | Facebook, Instagram |
| `guardados` | Veces que alguien la guardo | Instagram |

**Vacio no es cero.** Un dato ausente significa que la red no lo ha entregado; el campo `aviso` dice por que. No le
digas al usuario "0 vistas" si el dato no viene.

## Quien vio un estado de WhatsApp

Solo WhatsApp dice quien vio. Facebook, Instagram y TikTok dan totales, nunca personas.

```json
{"name": "estudio_vistas", "arguments": {"publicacion": "<id de la publicacion>"}}
```

Cuenta solo a quien tiene activas las confirmaciones de lectura, asi que el numero real suele ser mayor.

## Cada cuanto se actualizan (Facebook e Instagram)

| Edad de la publicacion | Se actualiza |
|---|---|
| Hasta 2 dias | cada 30 minutos |
| Hasta 1 semana | cada 6 horas |
| Hasta 30 dias | una vez al dia |
| Mas de 30 dias | queda el ultimo dato |

Meta puede tardar hasta 48 horas en entregar cifras. Las historias de Instagram solo dan cifras durante 24 horas; las
de Facebook no dan. Facebook solo entrega vistas a paginas con 100 o mas me gusta.

## Como responder bien al usuario

Pregunta tipica: "como nos fue en redes este mes?". Llama `estudio_resultados` con `actualizar: true` y responde:

1. Cuantas publicaciones salieron por red y sus totales.
2. La mejor y la peor, con su enlace.
3. Que tienen en comun las mejores (formato, hora, tema). Con pocas publicaciones di que es una pista, no una prueba.
4. Que datos faltan y por que (`aviso`).

No sumes el `alcance` de varias piezas como si fueran personas distintas: la misma persona pudo ver todas.

Esta receta es de las publicaciones en redes. Para correos y WhatsApp de una campana a contactos:
[[MK08 - Receta seguir y medir una campana]].
