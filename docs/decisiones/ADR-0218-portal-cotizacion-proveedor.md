# ADR-0218: Portal de cotizacion del proveedor (/cotizar/{token})

**Estado:** Aceptado
**Fecha:** 2026-12-02
**Decisores:** Alexander Cuartas (producto), sesion ECOREX.compras

## Contexto

El proceso de cotizacion gobernado (RFQ, Olas A-F) crea una solicitud por proveedor con su tarea portadora y su
flujo, pero el ENVIO al proveedor quedaba manual: Compras contactaba al proveedor y transcribia la respuesta en
el formulario RFQ. El usuario pidio que el flujo envie un mensaje con un ENLACE a una herramienta agil donde el
proveedor cotiza solo, validada primero como maqueta (deploy/maquetas/cotizacion-proveedor).

Requisitos (maqueta v2 aprobada):
- Asistente paso a paso por producto (disponibilidad, precio, entrega, marca/nota) y MODO TABLA para llenar todo
  de golpe; con 1 producto solo asistente.
- Disponibilidad PARCIAL pide la cantidad ofrecida; el resumen muestra Solicitado / Ofrecido.
- FLETE seleccionable: por producto (entrega en planta o recoge el cliente; incluido o aparte con valor) o GLOBAL
  (un solo valor para todo el pedido).
- Condiciones: forma de pago, descuento por pronto pago (% y dias), vigencia, observaciones.
- Si hay otras ofertas del mismo producto, mostrar "en que punto esta" con una grafica simple.
- Estilo visual del proyecto; responsive.

## Decision

1. **Pagina publica Blazor `/cotizar/{token}`** (EmptyLayout, AllowAnonymous, InteractiveServer), mismo patron
   que `/d/{token}`: `IRfqPortalService.ValidarAsync` es el UNICO punto cross-tenant (token exacto,
   IgnoreQueryFilters); cargar y enviar corren con el tenant del token fijado como ambient.
2. **Token ligado a la TAREA portadora** (`RequerimientoRfqToken`: Token unico, TaskItemId, ExpiresAt 10 dias,
   LastOpenedAt, RevokedAt), no a la RFQ: el aviso del flujo sale al activarse el primer paso, dentro de la
   creacion de la tarea, ANTES de que exista la fila de la RFQ. Re-entrable mientras este vigente (el proveedor
   corrige su cotizacion). Secreto aleatorio de 256 bits, reusado al reenviar el aviso.
3. **Envio por el flujo** (regla del usuario: el envio lo hace el flujo, no el modulo): nuevo token
   `{rfq.enlace}` en las reglas de notificacion de nodo (correo, WhatsApp, variables de plantilla). NodeNotifyService
   resuelve `IRfqPortalService` de forma perezosa para no crear un ciclo de DI.
4. **Respuesta**: lineas RFQ ganan Disponibilidad, CantidadOfrecida, FechaEntrega (UTC), IvaPct, ModoEntrega y
   FleteMonto; la RFQ guarda `CondicionesJson`. Al enviar (una transaccion): RFQ -> Respondida, y upsert de la
   oferta en el comparador (`RequerimientoCotizacion`, Fuente Rfq) con precio sin IVA, IVA, tiempo de entrega,
   despacho, condiciones de pago y flete. El flete GLOBAL se prorratea por subtotal en cada linea (landed cost).
   El pronto pago es condicional: va en CondicionesPago, no como descuento incondicional.
5. **Comparativo ANONIMO**: precios sin IVA de OTROS proveedores (ofertas vigentes del mismo producto), sin
   nombres; se muestra puesto, total de ofertas y % sobre el mejor precio (`RfqPortalCalc.Posicion`).
6. **Avisos del primer paso diferidos al commit al crear una tarea**: `TaskItemService.CreateAsync` arranca el
   flujo dentro de su transaccion y el aviso de llegada corria en otro scope antes del commit, sin ver la tarea
   (sin {tarea.*} ni contacto). Nuevo `IWorkflowEngine.BeginDeferNotifications / FlushDeferredNotificationsAsync /
   DiscardDeferredNotifications` (implementaciones por defecto vacias): solo la creacion de tareas difiere; los
   demas caminos del motor no cambian.

## Opciones consideradas

| Opcion | Pros | Contras |
|---|---|---|
| Formulario RFQ publico existente (/f/{token}) | Sin pagina nueva | No soporta asistente, flete global, parcial ni comparativo; experiencia de formulario generico |
| **Pagina dedicada /cotizar (elegida)** | Experiencia guiada de la maqueta; reglas de negocio explicitas | Pagina y servicio nuevos; migracion |
| Token ligado a la RFQ | Modelo mas directo | El aviso del primer paso sale antes de que exista la RFQ |

## Consecuencias

- Migracion dual `AddRfqPortalProveedor` (PG + SQL Server): 7 columnas nullable + tabla de tokens. Aditiva.
- Para activarlo en un tenant: el nodo del flujo de cotizacion debe notificar al contacto del proveedor con
  `{rfq.enlace}` (correo y/o plantilla WhatsApp con la variable).
- El comparador etiqueta las ofertas Fuente Rfq como "proveedor".
- Pendiente: plantilla WhatsApp para proveedores; adjuntar PDF formal del proveedor (la maqueta lo tenia, se
  dejo fuera de esta ola); cierre automatico del paso de Compras al responder (hoy Compras decide).

## Adenda 2026-12-15: al responder, la tarjeta cambia de columna

- `RfqFormMapDto.ColumnaRespondidaId` (config `requerimientos.rfq`, sin migracion): columna a la que pasa la tarjeta
  cuando el proveedor envia su cotizacion por el portal. Se elige en Requerimientos > Configuracion > Formulario de
  cotizacion (RFQ). Vacia = no se mueve, como hasta ahora.
- El paso del flujo sigue abierto: Compras revisa la respuesta y lo cierra.
- Solo AVANZA dentro del mismo tablero. No toca tareas terminadas, en columna de cierre, archivadas, en otro tablero o
  en una columna posterior. Si el proveedor corrige su cotizacion, no se repite el movimiento.
- Va en la misma transaccion de la respuesta, condicionado a la columna leida: un movimiento simultaneo de un usuario
  gana y la respuesta del proveedor se guarda igual.
- La respuesta registrada a mano por Compras (REGISTRAR_RESPUESTA_RFQ) no usa esta columna.
