---
tipo: trampas
tema: marketing
---

# MK16 - Trampas del Estudio de contenido

Volver a [[00 - LEEME PRIMERO]]. Cada trampa: sintoma -> causa -> que hacer.

## Al programar

1. **"Solo se programan piezas en Listo".** La pieza esta en Idea o En desarrollo: `estudio_mover_pieza` a `listo`.
2. **"Instagram solo acepta imagenes JPEG".** El medio es PNG o WEBP. Cambiarle la extension no sirve: hay que
   exportarlo como JPG y volver a subirlo.
3. **"Una publicacion de Facebook lleva fotos O un video".** No se mezclan. Separa en dos piezas, o usa `historia`.
4. **"Un Reel es exactamente UN video".** Deja un solo medio. Los reels solo van a Instagram.
5. **"Hay varias cuentas de..."** Pregunta al usuario cual y pasala en `cuenta`.
6. **"La cuenta de TikTok no permite la privacidad".** Consulta `estudio_conexiones` con `diagnostico: true` y ofrece
   solo las de `privacidades_permitidas`.
7. **"Esa fecha y hora ya pasaron".** `cuando` va en la hora de la empresa; mira `ahora_local` en `estudio_opciones`.

## Despues de programar

8. **"No salio a la hora".** Casi siempre es el ritmo de la cuenta: la cola la corrio. Mira la nueva hora en
   `estudio_publicaciones` y el motivo en la bitacora de `estudio_pieza`. No la programes otra vez: saldria doble.
9. **"Sigue Programada y no sale".** La cuenta esta PAUSADA (`estudio_conexiones` dice por que). Suele ser el permiso
   vencido: una persona reconecta y reanuda en Marketing, pestana Conexiones.
10. **"Requiere revision".** El texto promete resultados de salud (curar, bajar kilos, resultados garantizados, antes y
    despues). Propon un texto mas prudente, o pide el visto bueno y usa `estudio_aprobar_revision`.
11. **"Quedo Fallida mientras publicaba".** Pudo alcanzar a salir. Abre la red y mira ANTES de reintentar.
12. **"TikTok solo deja publicar en privado".** La app de TikTok no esta auditada. Usa `solo_yo` o `borrador`.
13. **"Publicada en TikTok pero sin enlace".** TikTok la revisa antes de hacerla publica; el enlace puede no llegar.

## Al leer resultados

14. **"No hay vistas de Facebook".** La pagina tiene menos de 100 me gusta, o falta un permiso al conectar
    (`read_insights`): el campo `aviso` lo dice. Se arregla reconectando la pagina.
15. **"El estado de WhatsApp dice pocas vistas".** Solo cuenta a quien tiene activas las confirmaciones de lectura.
16. **"Que dijeron en los comentarios?"** ECOREX trae la cantidad, no el texto: se lee abriendo el `enlace`.
