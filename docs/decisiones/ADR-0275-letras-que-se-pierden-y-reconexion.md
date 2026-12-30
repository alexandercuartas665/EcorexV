# ADR-0275: Letras que se pierden al escribir y reconexion de la pagina

- Estado: Aceptada
- Fecha: 2026-12-30
- Relacionadas: arreglo de la v0.16.302 (DebouncedInput y Debouncer)

## Contexto

Dos quejas del usuario: el buscador de contacto de "Nueva actividad" se traga las letras, y al volver a una pagina que
durmio un rato aparece la franja amarilla de error. Las dos se reprodujeron en local con un proxy que agrega 150 ms de
demora y corta la red.

- **Letras.** `value="@x" @oninput="H"` no le dice a Blazor que el navegador ya tiene la letra (eso solo lo hace
  `@bind`, con SetUpdatesAttributeName). El servidor devuelve cada tecla y, con demora, el texto viejo pisa lo que se
  escribio despues: "SANTANDER METALES SAS" quedaba en "SANEALAS". El arreglo de la v0.16.302 redujo las consultas pero
  el propio `DebouncedInput` tenia el mismo defecto. Con `@bind` en la misma pantalla no se pierde ninguna.
- **Franja.** Si un intento de reconexion falla al abrir la conexion, blazor.web.js muestra `#blazor-error-ui` y no la
  quita aunque despues se reconecte bien y conserve la pagina. Ademas el servidor solo guardaba la pagina 5 minutos.

## Decision

1. Los campos de texto que avisan en cada tecla usan
   `@bind:get="x" @bind:set="@(Tecla.De(H))" @bind:event="oninput"`. Se cambiaron 55, incluidos los compartidos.
2. No se cambian los campos cuyo valor no es lo escrito (convierten a numero o guardan al salir): con el enlace se
   borraria lo escrito. Son 5 y estan en la lista de `CamposDeTextoSinEcoTests`, que falla si aparece otro.
3. `js/reconexion.js` y el elemento `#components-reconnect-modal`: aviso propio en espanol, franja callada mientras se
   reconecta, reintentos sin limite y recarga automatica si el servidor ya no tiene la pagina (maximo una cada 20 s).
   Lo escrito durante el corte se retiene y se envia al volver.
4. La pagina dormida se guarda 30 minutos (`Circuitos:RetencionMinutos`).

## Consecuencias

- Un error real con la persona trabajando sigue mostrando la franja.
- Si la pagina se recarga, lo que estaba escrito y sin guardar se pierde, igual que antes al pulsar Recargar.
- Un despliegue reinicia el sistema: las paginas abiertas se recargan solas cuando vuelve.
- Mas paginas dormidas en memoria del servidor (Blazor guarda 100 como maximo).
