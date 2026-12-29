# ADR-0270: usuarios externos, limitados a un portal

- Estado: aceptada (2026-12-28). Etapa P1 de tres. P2: invitacion por correo y codigo por correo al entrar.
  P3: guardar la respuesta de un formulario con su version.
- Pedido por el modulo de Precios de Transferencia: los clientes de la firma consultan su propio expediente.

## Contexto

Hasta ahora toda persona con cuenta en una empresa es parte de su equipo. Un cliente de la empresa necesita entrar a ver
lo suyo y nada mas. Darle un rol sin modulos no basta: los roles deciden que modulos se ven, no cierran archivos,
canales en vivo ni paginas que no pertenecen a un modulo.

## Decision

1. **La marca vive en el vinculo usuario-empresa** (`TenantUser.ExternalPortal`, mas `AccessExpiresAt` opcional), no en
   la cuenta. La misma persona puede ser interna en su empresa y externa en la firma, con el mismo correo.
2. **Cada modulo registra su portal** con `services.AddExternalPortal(key, routePrefix, menuTitle)`. La clave se guarda
   en cada usuario y no se puede cambiar. Una clave que nadie registra no da acceso: la sesion se corta.
3. **Lista de lo permitido, no de lo prohibido.** `ExternalAccessMiddleware` va justo despues de la autenticacion: una
   sesion externa solo pasa con GET o HEAD a la ruta de su portal, y a lo comun (ingreso, salida, eleccion de empresa,
   recuperar clave, archivos de la interfaz y el canal de las paginas interactivas). Una ruta nueva nace cerrada para
   ellos. Una pagina negada lleva al portal; lo demas responde 403. El enrutador corre en el servidor, asi que navegar
   dentro de la aplicacion pasa por el mismo control.
4. **Sin rol ni permisos.** La sesion lleva `external_portal` y no lleva `tenant_role`. Los permisos de modulos dan "ninguno"
   aunque la fila conserve un rol, no puede conectar una IA, no entra por la API y no aparece en los selectores de
   responsable. No pueden ser externos un administrador ni un operador de la plataforma.
5. **Pantalla propia** (`ExternalLayout`): empresa, titulo del portal, nombre y Salir. No usa el menu ni la cabecera
   internos, asi nada de la empresa se llega a consultar.
6. **Eleccion de empresa al entrar**, para todos: con una sola empresa se entra directo; con varias se pregunta a cual.
   Mientras elige no hay sesion, solo un comprobante cifrado de 10 minutos. Antes se entraba siempre a la mas antigua.
7. **Suspender, vencer o cambiar la marca llega a las paginas abiertas** en 1 a 2 minutos, con la revalidacion existente.
   El ultimo dia con acceso se cuenta en la hora de la empresa.

## Lo que sigue siendo del modulo

Decidir QUE expediente ve cada persona, en cada consulta y en cada descarga. La pagina usa la policy `TenantMember`, no
`Perm:...`. Un usuario interno tambien puede abrir la ruta del portal. Los archivos se entregan por rutas del modulo
dentro de su prefijo, no por `/archivo` ni `/uploads`.

## Consecuencias

- Quien este en varias empresas ve un paso mas al entrar.
- Para cambiar de empresa se sale y se vuelve a entrar.
- Al volver un externo a interno hay que elegir su rol: sin rol veria toda la empresa.
- Un enlace publico (por ejemplo un formulario) abierto en el mismo navegador con la sesion externa iniciada lleva al
  portal; se abre sin problema al salir o en otro navegador.
