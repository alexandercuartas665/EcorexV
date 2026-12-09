# TikTok en el Estudio de contenido - guia de operacion (ADR-0229)

## 1. Crear la app de TikTok (una vez, BITCODE)

1. Entra a https://developers.tiktok.com con la cuenta de la empresa -> **Manage apps** -> **Connect an app**.
2. Datos basicos: nombre (ej. "ECOREX Publicaciones"), icono, categoria, descripcion, URL de terminos y de
   politica de privacidad, y plataforma **Web** con la URL del sitio (https://app2.bitcode.com.co).
3. Agrega los productos **Login Kit** y **Content Posting API**:
   - Login Kit -> Web -> **Redirect URI**: la que muestra ECOREX en Super Admin -> **App de TikTok**
     (`https://app2.bitcode.com.co/marketing/tiktok/callback`).
   - Content Posting API -> activa **Direct Post**.
   - **URL properties** -> verifica el prefijo `https://app2.bitcode.com.co/mk/` (o el dominio completo por DNS).
     Sin esto las publicaciones de FOTOS fallan con `url_ownership_unverified` (los videos no lo necesitan).
4. Scopes: `user.info.basic`, `video.publish`, `video.upload`.
5. Envia la app a revision para salir del modo borrador. Para probar antes: **Sandbox** con hasta 10 cuentas
   objetivo (cuentas tuyas).

## 2. Cargar la app en ECOREX

Super Admin -> **App de TikTok** (`/tiktok-app`): Client Key, Client Secret (se pega directo ahi, queda cifrado),
marca "auditada" solo cuando TikTok apruebe la auditoria, y "Mostrar el boton".

## 3. Conectar una cuenta (cada empresa)

Estudio de contenido -> **Conexiones** -> **Conectar con TikTok** -> la persona inicia sesion en TikTok y acepta
**todos** los permisos. Vuelve a ECOREX con la cuenta conectada. **Diagnostico** muestra que puede publicar
(privacidades, duracion maxima de video, interacciones apagadas, si la app esta auditada).

## 4. Publicar

En la pieza -> bloque Publicar -> canal **TikTok** -> cuenta -> modo:

- **Publicar directo**: elige quien la ve (obligatorio, sin valor por defecto), interacciones y, si aplica,
  divulgacion comercial. Sin auditoria solo sirve "Solo yo" con la cuenta en modo privado.
- **Enviar a borradores**: llega a la bandeja del creador en la app de TikTok; el la termina y publica (maximo 5
  borradores pendientes en 24 h).

Contenido: UN video MP4/MOV/WebM o de 1 a 35 fotos JPG/WebP (20 MB c/u). En fotos la primera linea del texto es el
titulo (90 caracteres) y el texto completo la descripcion. **Simular** muestra las llamadas sin publicar.

## 5. Que hace la cola

Mismo ritmo y pausa que Meta (tope diario, separacion, franja horaria; ajustable en **Ritmo**). El acceso se
renueva solo cada 2 h; la autorizacion vence a los 180 dias de la ultima renovacion (reconectar la renueva).

| Error de TikTok | Que pasa |
|---|---|
| access_token_invalid, invalid_grant, auth_removed, scope_not_authorized | Cuenta PAUSADA + aviso: reconectar y reanudar |
| spam_risk_*, reached_active_user_cap | Cuenta PAUSADA + aviso: esperar / bajar el ritmo |
| rate_limit_exceeded, internal_error, fallas de red | Reintento automatico (2, 4 min; maximo 3 intentos) |
| unaudited_client_can_only_post_to_private_accounts | Falla: usar "Solo yo" o modo borrador hasta la auditoria |
| url_ownership_unverified | Falla: verificar el prefijo /mk/ en la app de TikTok |
| privacy_level_option_mismatch, duration_check_failed, formato | Falla esa publicacion; corregir y reprogramar |

Si TikTok sigue procesando a los ~4 minutos, la publicacion queda como enviada con una nota (no se reintenta para
no duplicar): revisala en la app.

## 6. Servidor

- `ECOREX_PUBLIC_BASE_URL` en https (fotos por URL publica `/mk/`).
- `ECOREX_TIKTOK_TRACE=1` para trazar llamadas (tokens redactados). Solo para diagnostico.
