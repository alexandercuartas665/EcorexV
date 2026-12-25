# ADR-0261: Sugerencias de los visitantes en el enlace publico de una maqueta

**Estado:** Aceptado (pendiente de integracion y deploy con OK del usuario)
**Fecha:** 2026-12-25
**Relacionado:** ADR-0259 (enlace publico), ADR-0180 (editor y tarjetas), ADR-0176 (idempotencia del receptor)

## Contexto

El cliente que abre una maqueta por su enlace no tenia como comentarla ahi mismo. El usuario pidio que pueda dejar
sugerencias de cambio, como apuntes sobre la pantalla. Decidio dos cosas: llegan a una **bandeja para aprobar** (solo las
aceptadas se vuelven tarjeta) y quien entra con un enlace ve **las de ese enlace y su estado**.

## Decision

1. **Entidad `MockupSuggestion`** (tabla `mockup_suggestions`, migracion dual aditiva `AddMockupSuggestions`): autor,
   texto, pantalla, elemento senalado, version y captura. `MockupShareLink` gana `AllowSuggestions` y a quien avisar.
   En los enlaces que ya existen queda **apagado**; en los nuevos la casilla viene marcada.
2. **Marco en la raiz del enlace**. Con sugerencias, `/mq/{token}` abre una barra ("Sugerir un cambio", "Sugerencias") y
   la maqueta en un iframe de su mismo enlace. La maqueta se sirve sin tocarla. Sin sugerencias, el enlace se comporta
   como antes. Quien llega por el enlace de una pantalla cae en esa pantalla, dentro del marco.
3. **Se reutiliza el agente del editor** (`maqueta-agente.js`) para senalar un elemento y capturarlo. La captura es un
   extra: si falla, tarda mas de 15 segundos o pesa de mas, la sugerencia se envia sin ella.
4. **API propia** `GET/POST /mq/{token}/_ecx/sugerencias`: exige la cookie de acceso, solo recibe JSON y corre con el
   filtro de la empresa del enlace. Cuenta en el tope de 30 envios por minuto por IP; ademas, 200 sin revisar por enlace.
5. **Todo lo que manda el visitante es externo**: se limpia y se acota; la pantalla no puede salirse de la carpeta de la
   maqueta (el editor la abre con la sesion de quien revisa); la captura se valida por sus primeros bytes (solo PNG y
   JPEG) y solo se ve con sesion. El nombre lo escribe el visitante: la tarjeta dice "nombre sin verificar".
6. **Bandeja** en el panel lateral del editor (`?panel=sugerencias`), solo Owner/Admin. Aceptar crea la tarjeta con el
   mismo receptor de solicitudes (tag "Sugerencia externa") con un id estable: reintentar no la duplica. Una descartada
   todavia se puede aceptar. Aviso en la campana a quien activo las sugerencias, uno solo mientras no lo lea.
7. **Estados que ve el visitante**: por revisar, aceptada en curso, resuelta (tarjeta terminada o cerrada) y "no se
   hara". Nunca ve la tarjeta, las notas ni lo de otros enlaces.

## Alternativas descartadas

- *Crear la tarjeta de una vez*: llenaria el tablero con lo que escriba cualquiera que tenga la clave.
- *Inyectar la barra dentro de cada pagina*: chocaria con los estilos de la maqueta y con sus iframes.

## Pruebas

`MockupSuggestionsTests_Postgres`, `MockupShareSiteTests` (marco y API) y `MockupShareLinksTests_Postgres`.
