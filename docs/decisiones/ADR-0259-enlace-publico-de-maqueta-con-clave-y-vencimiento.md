# ADR-0259: Enlace publico de una maqueta con clave y vencimiento

**Estado:** Aceptado (pendiente de integracion y deploy con OK del usuario)
**Fecha:** 2026-12-24
**Relacionado:** ADR-0179 (maquetas en la nube), ADR-0180 (editor), ADR-0158 D7 (tope por IP de enlaces publicos)

## Contexto

Una maqueta solo la abria quien tiene usuario en la empresa. El usuario pidio publicarlas con un enlace que pida clave y
tenga tiempo de vencimiento, para mostrarlas a clientes sin crearles cuenta.

## Decision

1. **Entidad `MockupShareLink`** (tabla `mockup_share_links`, migracion dual aditiva `AddMockupShareLinks`). Una maqueta
   puede tener varios enlaces, uno por destinatario. El token (192 bits al azar) se busca por su hash SHA-256 y ademas se
   guarda cifrado (`ISecretProtector`) para volver a copiar el enlace. La clave solo se guarda como hash PBKDF2: se
   puede cambiar, no recuperar.
2. **Vencimiento por dia**, en la zona horaria de la empresa: el enlace abre hasta la medianoche del dia elegido (de hoy
   a 365 dias). Se puede renovar o cambiar la clave sin cambiar el enlace; desactivar es definitivo y no borra la fila.
3. **Siempre la version actual**: subir una version nueva actualiza lo que ve el cliente. Archivar la maqueta apaga sus
   enlaces.
4. **Sitio `/mq/{token}/...`** (`MockupShareSite`, middleware propio, sin Blazor). Sin acceso muestra la pagina de la
   clave y ningun archivo sale. Con la clave correcta deja una cookie firmada, HttpOnly, limitada a la ruta de ese
   enlace, que dura 12 horas como maximo. **Cada archivo vuelve a mirar el enlace en la BD**: desactivar, vencer o
   cambiar la clave corta tambien a quien ya habia entrado. (`/m/` ya era de los formularios-modulo.)
5. **Intentos**: 10 claves malas seguidas bloquean el enlace 15 minutos. El intento se reserva con un UPDATE atomico
   antes de comprobar la clave, asi que probar muchas a la vez no pasa del tope. Ademas, 30 intentos por minuto por IP.
6. **Aislamiento del dominio**. La maqueta corre en el mismo dominio de la consola y ahora la puede abrir alguien con
   sesion en OTRA empresa. No se puede usar `sandbox`: los manuales leen sus propios iframes y las maquetas guardan
   estado en el navegador. En su lugar, la CSP limita `connect-src`, `frame-src`, `object-src` y `form-action` a la ruta
   del enlace, y `Cross-Origin-Opener-Policy: same-origin` corta el acceso a ventanas de la consola. Consecuencia: una
   maqueta compartida **no puede llamar a APIs externas**; css, fuentes, imagenes y scripts de CDN si funcionan.
7. **Permisos y rastro**: solo Owner/Admin crea, cambia y desactiva; queda en la auditoria (`maqueta.enlace.*`, sin token
   ni clave). `noindex` para buscadores y el token no sale en el Referer.

## Alternativas descartadas

- *Solo enlace secreto, sin clave*: el usuario pidio clave; si el enlace se reenvia, la clave sigue protegiendo.
- *Dominio aparte para el contenido*: el aislamiento mas fuerte, pero pide DNS y certificado. Queda como mejora posible.
- *Fijar una version por enlace*: no se pidio; hoy todos ven la actual.

## Pruebas

`MockupShareLinksTests_Postgres` (permisos, fechas, bloqueo con 25 intentos simultaneos, aislamiento entre empresas) y
`MockupShareSiteTests` (HTTP: nada sale sin clave, la cookie no abre otro enlace, cortes inmediatos, cabeceras).
