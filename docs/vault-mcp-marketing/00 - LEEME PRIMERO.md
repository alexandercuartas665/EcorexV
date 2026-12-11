---
tipo: indice
tema: marketing
audiencia: sesion de IA conectada al MCP de tableros de ECOREX
---

# Cerebro de MARKETING de ECOREX - LEEME PRIMERO

Este cerebro ensena a una IA a armar y operar CAMPANAS en ECOREX por el MCP de tableros: segmentar los contactos del
Cargador de contactos con FILTROS, preparar el MOTOR DE ACCIONES de cada filtro (pasos de correo y de WhatsApp con sus
ventanas de horario), redactar las PLANTILLAS de correo y de WhatsApp, encender la campana y seguir sus envios. Y a
PUBLICAR EN REDES con el Estudio de contenido: Facebook, Instagram, TikTok y estados de WhatsApp.

Son dos mundos distintos; ubicate primero:

| El usuario habla de... | Es... | Empieza por |
|---|---|---|
| "publicar", "post", "historia", "reel", "carrusel", "estado", "vistas", "me gusta" | **Estudio de contenido** (`estudio_*`) | [[MK13 - Estudio de contenido, como funciona]] |
| "enviarle a mis clientes", "correo masivo", "segmento", "plantilla", "secuencia" | **Motor de acciones** | [[MK01 - Modelo mental del marketing]] |

Lo lees con `guia_ecorex` y el tema `marketing`. Cada `[[Titulo]]` es otra nota de este cerebro:

```json
{"name": "guia_ecorex", "arguments": {"tema": "marketing", "nota": "MK01 - Modelo mental del marketing"}}
{"name": "guia_ecorex", "arguments": {"tema": "marketing", "buscar": "enlace_baja"}}
```

Los CONTACTOS en si (crear, editar, buscar, notas, vincular persona y empresa) estan en la guia GENERAL: receta
"R02 - Directorio de contactos" (`guia_ecorex` sin `tema`). Este cerebro empieza donde los contactos ya existen.

**Importante:** el motor envia correos y WhatsApp REALES a clientes reales. Lee [[MK03 - Seguridad y confirmaciones]]
antes de encender nada.

## Orden de lectura

1. [[MK01 - Modelo mental del marketing]] - contacto, filtro, motor, paso, ventana, plantilla, ejecucion.
2. [[MK02 - Canales y requisitos de envio]] - que necesita un correo y que necesita un WhatsApp para salir.
3. [[MK03 - Seguridad y confirmaciones]] - que exige confirmar=true y por que. **Obligatoria.**
4. La receta que corresponda (tabla de abajo).
5. [[MK10 - Trampas conocidas de marketing]].

## Mapa rapido: "quiero..." -> receta

| Quiero... | Receta |
|---|---|
| Armar un segmento y ver a quien alcanza | [[MK04 - Receta crear y probar un segmento]] |
| Mandar un correo a un segmento (campana de correo) | [[MK05 - Receta campana de correo a un segmento]] |
| Mandar WhatsApp a un segmento | [[MK06 - Receta secuencia de WhatsApp]] |
| Crear una plantilla WhatsApp y que Meta la apruebe | [[MK07 - Receta plantilla WhatsApp de cero a aprobada]] |
| Ver que se envio, que fallo y quien abrio | [[MK08 - Receta seguir y medir una campana]] |
| Cambiar, pausar o reanudar una campana que ya corre | [[MK09 - Receta cambiar una campana en marcha]] |
| Ver todas las herramientas de campanas y plantillas | [[MK11 - Referencia de herramientas de marketing]] |
| **Publicar en Facebook, Instagram, TikTok o estados de WhatsApp** | [[MK14 - Receta publicar en redes sociales]] |
| **Subir fotos o videos** (para el Estudio o una plantilla) | [[MK12 - Receta imagenes para plantillas y Estudio]] |
| **Ver vistas, me gusta y comentarios de lo publicado** | [[MK15 - Receta leer resultados de las publicaciones]] |
| Resolver un error al publicar | [[MK16 - Trampas del Estudio de contenido]] |
| Ver todas las herramientas del Estudio | [[MK17 - Referencia de herramientas del Estudio]] |

## Protocolo (campanas a contactos)

1. **Entiende** a quien se le escribe (segmento), por que canal, con que mensaje y en que horario.
2. **Descubre**: `listar_filtros_contactos`, `campos_filtro_contactos`, `opciones_acciones_filtro`,
   `listar_plantillas_correo`, `listar_plantillas_whatsapp`. Nunca inventes campos, lineas ni plantillas.
3. **Segmenta y prueba** el segmento (`probar_filtro_contactos`): muestra al usuario cuantos y quienes.
4. **Redacta** las plantillas y verificalas (`verificar_plantilla_correo`, `verificar_plantilla_whatsapp`).
5. **Prepara** los pasos (nacen APAGADOS) y haz la revision previa (`revisar_acciones_filtro`).
6. **Pide aprobacion** al usuario con el resumen de la revision (a cuantos, que mensaje, cuando) y solo entonces
   `encender_acciones_filtro` con `confirmar=true`.
7. **Sigue** los envios (`ultimas_ejecuciones_filtro`) y reporta: enviados, fallidos, omitidos y por que.
