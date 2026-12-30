# ADR-0271: los canales en vivo exigen un pase firmado

- Estado: aceptada (2026-12-29).

## Contexto

Las paginas reciben en vivo los cambios de tareas, los mensajes y los avisos por tres canales (`/hubs/tasks`, `/hubs/chat`,
`/hubs/notifications`). La consola es Blazor Server: quien se conecta al canal es el servidor en nombre de la pagina, sin
la cookie de la persona. Por eso no bastaba con exigir la sesion.

## Decision

1. La pagina abre la conexion con `LiveConnections.Create(ruta)`. Pide un pase cifrado (`HubTickets`) con la persona y su
   empresa, que dura 2 minutos y se renueva en cada conexion. Viaja en la cabecera `Authorization`, nunca en la direccion.
2. Los canales solo aceptan ese pase (`[Authorize]` con el esquema `HubTicket`).
3. Antes de sumar una conexion a un grupo se comprueba que la empresa, la conversacion o el usuario sean los del pase.
4. Un usuario externo (ADR-0270) no recibe pase.

## Consecuencias

- Una pagina nueva que use un canal debe crear la conexion con `LiveConnections`; con `HubConnectionBuilder` recibe 401.
- El canal del agente Colmena no cambia: ya tenia su propio esquema.
