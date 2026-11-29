---
tipo: trampas
tema: marketing
---

# MK10 - Trampas conocidas de marketing

Volver a [[00 - LEEME PRIMERO]]. Cada trampa: sintoma -> causa -> que hacer.

1. **"El segmento trae a todos".** Un criterio con un campo mal escrito se ignoraba en silencio. Por el MCP se
   rechaza ("campo desconocido"), pero un filtro hecho en pantalla puede tenerlo: revisa sus criterios con
   `listar_filtros_contactos` y corrigelos con `campos_filtro_contactos`.
2. **"Los conectores no hacen lo que espero".** No hay parentesis: se evalua de izquierda a derecha. `a O b Y c` es
   `((a O b) Y c)`. Para "(ciudad Bogota o Medellin) y sector salud" usa `ciudad IN Bogota, Medellin` `Y` `sector = salud`.
3. **"El gestor dice 120 pero el motor envia a 90".** El gestor cuenta prospectos sin promover; el motor solo envia a
   terceros no inactivos (`alcance_motor`).
4. **"Encendido y no envia nada".** La ventana no esta abierta (dias, horas en la zona del tenant, fechas vencidas)
   o todos quedaron Skipped. Mira `ultimas_ejecuciones_filtro`: el error dice el motivo.
5. **"WhatsApp Skipped: necesita una plantilla aprobada".** La linea es YCloud/Cloud: Meta no acepta texto libre fuera de
   24 h. Crea la plantilla y espera Approved ([[MK07 - Receta plantilla WhatsApp de cero a aprobada]]).
6. **"La variable 'x' queda vacia para este contacto".** Ese contacto no tiene el dato (empresa, cargo...). Mapea la
   variable a otro campo o a un texto fijo `txt:...`, o completa el dato en el Directorio.
7. **"Telefono del contacto no valido".** Se espera un movil colombiano de 10 digitos o un numero con indicativo +.
   Fijo sin indicativo, letras o numeros cortos se omiten.
8. **"Un dia fallo y ese dia no reintento mas".** Un Failed se reintenta 3 veces cada 15 minutos; despues espera al dia
   siguiente (no repite al mismo contacto en el mismo paso, ventana y dia).
9. **"La plantilla de correo no se guarda".** Le falta `{enlace_baja}` (obligatorio en correos de marketing) u otro
   error de la verificacion: `verificar_plantilla_correo` dice cual y como arreglarlo.
10. **"El correo sale de otro remitente".** `remitente_correo` solo se usa como From si es del dominio del servidor de
    correo configurado; si no, va como Reply-To.
11. **"Meta rechazo la plantilla".** Lo mas comun: demasiadas variables para poco texto ("Params Words Ratio"), el cuerpo
    empieza o termina con una variable, ejemplos poco realistas o categoria equivocada. Lee `motivo_rechazo`
    (`listar_plantillas_whatsapp`), corrige con `editar_plantilla_whatsapp` y vuelve a someter.
12. **"Rebotes y quejas".** Con SendGrid, un rebote o una queja de spam da de baja el correo solo: no vuelve a recibir.
    Es lo correcto; no intentes "re-suscribirlo".
13. **Fechas de la revision.** La revision evalua fechas en UTC: cerca de la medianoche puede marcar una ventana como
    vencida o futura un dia antes que el tenant.
