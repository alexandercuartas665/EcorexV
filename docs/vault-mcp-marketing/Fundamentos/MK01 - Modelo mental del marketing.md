---
tipo: fundamento
tema: marketing
---

# MK01 - Modelo mental del marketing

Volver a [[00 - LEEME PRIMERO]].

## Las piezas

- **Contacto**: un Tercero del Directorio (persona o empresa) con nombre, ciudad, sector, cargo, correo, telefono,
  vendedor y las fichas de perfil. El Cargador de contactos (modulo 000740) y el Directorio usan los MISMOS registros.
- **Prospecto**: un contacto scrapeado (Maps, LinkedIn) que aun NO se promovio a Tercero. Cuenta en el gestor pero el
  motor NO le envia.
- **Filtro** (segmento): una lista PLANA de criterios `campo operador valor` unidos por `Y` / `O`. Se evalua en vivo:
  los contactos que entran cambian solos cuando cambian sus datos. Ver [[MK04 - Receta crear y probar un segmento]].
- **Motor de acciones**: uno por filtro (1:1). Tiene nombre, esta ENCENDIDO o APAGADO, y una lista ordenada de pasos.
- **Paso**: una accion sobre cada contacto del segmento. Por este MCP: **correo** o **WhatsApp** (los pasos de
  llamada IA, conectar o redes se ven pero se configuran en la pantalla).
- **Ventana**: cuando corre un paso: fechas desde/hasta (opcionales), franja horaria en la zona del tenant, dias de la
  semana (1=lunes ... 7=domingo), tamano de paquete (cuantos contactos por pasada, defecto 50, maximo 500) y cada
  cuantos minutos repite dentro de la ventana. Un paso puede tener varias ventanas.
- **Plantilla de correo**: asunto + HTML con variables `{nombre}` `{empresa}` `{cargo}` `{ciudad}` `{correo}`
  `{vendedor}` `{telefono}` `{sector}` `{firma}` `{enlace_baja}`.
- **Plantilla WhatsApp** (HSM): nombre snake_case, idioma, categoria, cuerpo con `{{variables}}`; para salir por una
  linea YCloud/Cloud debe estar APROBADA por Meta.
- **Ejecucion**: cada intento de un paso sobre un contacto: Sent, Failed, Skipped (con el motivo) o Pending. Para
  correo ademas guarda la entrega (abierto, clic, rebote) si el servidor es SendGrid.

## Como corre el motor

1. Cada minuto el sistema revisa los motores ENCENDIDOS.
2. Para cada paso solo actua si alguna de sus ventanas esta ABIERTA en ese momento (hora del tenant).
3. Toma el segmento del filtro en ese instante (solo terceros no inactivos) y le aplica el paso a un paquete.
4. **No repite**: un contacto recibe un paso una sola vez por ventana y por dia. Un Failed se reintenta (hasta 3
   intentos, cada 15 minutos); un Skipped se re-evalua cada 15 minutos (p.ej. si luego le ponen el correo).
5. Todo queda en las ejecuciones (`ultimas_ejecuciones_filtro`).

## Lo que la IA hace con este MCP

| Pieza | Herramientas |
|---|---|
| Filtros | `campos_filtro_contactos`, `crear_filtro_contactos`, `probar_filtro_contactos`, `editar_filtro_contactos` |
| Motor | `agregar_paso_correo`, `agregar_paso_whatsapp`, `ventanas_paso_accion`, `revisar_acciones_filtro`, `encender_acciones_filtro` |
| Correo | `recursos_plantilla_correo`, `crear_plantilla_correo`, `vista_previa_plantilla_correo`, `prueba_plantilla_correo` |
| WhatsApp | `contexto_plantillas_whatsapp`, `crear_plantilla_whatsapp`, `someter_plantilla_whatsapp`, `estado_meta_plantilla_whatsapp` |
| Seguimiento | `ultimas_ejecuciones_filtro`, `ver_acciones_filtro` |
