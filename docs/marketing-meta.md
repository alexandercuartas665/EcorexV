# Facebook e Instagram en el Estudio de contenido (ADR-0223)

Guia corta de operacion. El detalle de diseno esta en `docs/decisiones/ADR-0223-marketing-facebook-instagram.md`.

## 1. App de Meta de la plataforma (solo para el boton "Conectar con Facebook")

1. En developers.facebook.com crear una app tipo "Empresa" con el producto **Facebook Login for Business**.
2. En Super Admin > **App de Meta** (`/meta-app`) copiar la **URI de redireccion** y registrarla en la app
   (Facebook Login for Business > Configuracion > URI de redireccion de OAuth validos).
3. Cargar App ID y App Secret (se guarda cifrado; vacio = conservar el actual), opcionalmente el `config_id` de
   una configuracion de Login for Business, y activar "Mostrar el boton".
4. Permisos: pages_show_list, pages_read_engagement, pages_manage_posts, instagram_basic,
   instagram_content_publish y business_management.
5. Con la app en **modo Desarrollo** solo conectan personas con rol en la app. Para clientes externos: App Review
   de esos permisos + verificacion del negocio.

Sin esta app las empresas igual pueden conectar con **"Agregar con token"**.

## 2. Conectar una pagina (cada empresa, pestana Conexiones de `/marketing`)

- **Conectar con Facebook**: autoriza en Meta y elige las paginas. ECOREX guarda el token de cada pagina cifrado.
- **Agregar con token**: ID de la pagina + token. Lo mas estable es un token de **Usuario del sistema** de Meta
  Business Suite (no vence). Si el token es de una app propia del cliente, agregar su App ID y App Secret.
- Despues: **Diagnostico** (token, permisos, Instagram y cupo) y **Prueba oculta** (sube una foto sin publicar y
  la borra: no aparece en la pagina).

## 3. Ritmo de publicacion (boton "Ritmo" de cada pagina)

Por defecto: 3 publicaciones de muro y 5 historias por dia y por red, 45 minutos entre publicaciones de la pagina
(+0 a 10 al azar), solo de 07:00 a 21:00 en la zona de la empresa. Si una publicacion vence fuera de esas reglas,
la cola la corre al siguiente hueco valido y lo anota en la bitacora de la pieza.

## 4. Pausa y errores

| Lo que dice Meta | Que hace ECOREX | Que hacer |
|---|---|---|
| 190 (token), 10 / 200-299 (permisos), 368 (bloqueo), 102 | Pausa TODA la pagina y avisa a Owner/Admin | Revisar la cuenta en Meta, reconectar si el token vencio y pulsar **Reanudar** |
| 4, 17, 32, 613, 80001 (ritmo), 1, 2, red o 5xx | Reintenta a los 2 y 4 min; al tercer intento queda Fallida | Si persiste, bajar el ritmo de la pagina |
| 506 (duplicado) | Fallida sin reintento | Revisar la pagina antes de reintentar a mano |
| Otro (formato, tamano) | Falla solo esa publicacion | Corregir el medio o el texto y reintentar |

## 5. Promesas de salud

Si la pagina tiene activa la revision, un texto con "curar", "sanar", "tratar/eliminar enfermedades", "bajar X
kilos", "resultados garantizados", "antes y despues" o "milagroso" queda en **Requiere revision** en la pestana
Publicaciones: **Aprobar** la devuelve a la cola, **Descartar** la cancela.

## 6. Requisitos del servidor

- `ECOREX_PUBLIC_BASE_URL` https y publica: Meta descarga los medios por `/mk/{archivo}`.
- Trazas opcionales de la Graph API: `ECOREX_META_TRACE=1` (tokens redactados).
- Limites: fotos de Facebook 4 MB; Instagram solo JPEG de hasta 8 MB, 2200 caracteres y 30 hashtags; carrusel
  de Instagram hasta 20 medios; un Reel es un video.
