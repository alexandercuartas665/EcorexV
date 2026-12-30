# ADR-0272: los archivos subidos y los documentos impresos piden ingreso

- Estado: aceptada (2026-12-29).

## Contexto

`/uploads` se servia como archivos del sitio, y las paginas que imprimen un registro (cotizacion, plantilla de formulario,
documento de tarea) no pedian sesion porque el navegador interno que genera el PDF llega sin ella.

## Decision

1. `UsePrivateUploads` atiende todo `/uploads`. `PrivateFiles` decide: la empresa sale de la ruta (`{carpeta}/{empresa}/...`)
   o, si la ruta no la dice, del registro que usa el archivo (mensaje, adjunto, recurso de agente, archivo de lead).
2. Quedan abiertos `templates/` (WhatsApp los descarga por su direccion y ya van en mensajes enviados), `branding/` y el logo
   `tenant-*` (paginas de ingreso y correos).
3. La carpeta deja de existir para los demas servidores de archivos (`WebRootWithoutUploads`), para que una direccion escrita
   de otra forma no llegue al archivo.
4. Un documento impreso lo abre quien es de su empresa. El navegador interno lleva un pase de 5 minutos en una cookie atada al
   sitio. El formulario publico y la orden de compra del proveedor entregan un enlace con pase de 12 horas para ese registro.
5. Un usuario externo (ADR-0270) no abre ni archivos ni documentos.

## Consecuencias

- Copiar la direccion de un PDF y mandarla a un cliente ya no funciona: se envia el archivo o un enlace publico.
- Un archivo nuevo se guarda bajo `{carpeta}/{empresa:N}/`. Si se guarda en otra parte, su registro debe consultarse en
  `PrivateFiles.CanReadUploadAsync` o nadie lo podra abrir.
- `IQuotePdfRenderer` recibe la cookie que presenta el navegador interno; `null` si la pagina no la necesita.
