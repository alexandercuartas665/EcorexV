# ADR-0230 - Paso "Completar datos": la Colmena busca telefono y correo de las empresas del Directorio

- Estado: Aceptado (2026-12-09)
- Contexto de negocio: muchos clientes del Directorio (terceros tipo Empresa) no tienen telefono o correo, y sin
  esos datos el motor de acciones por filtro (ADR-0056) no puede escribirles ni llamarles. El buscador de
  contactos (Bolsa 000740) ya sabe encontrar esos datos con la Colmena (Google Maps + sitio web), pero solo para
  prospectos NUEVOS.

## Decision

1. **Nuevo tipo de paso del motor de acciones por filtro: `CompletarDatos`** (enum `ContactWorkflowStepType = 5`).
   Se arma igual que los demas pasos (filtro dinamico + ventanas de horario), con parametros propios en
   `ParamsJson` (`ContactWorkflowEnrichParams`: agente Colmena, agente IA, buscar telefono / correo, pais).
2. **Solo empresas** y solo a las que les falte alguno de los datos marcados (`ContactEnrichRules.NeedsData`).
3. **El motor solo ENCOLA** (runs `Pending`, canal `colmena`). Una busqueda tarda 1-3 minutos, asi que la hace
   aparte el worker `ContactEnrichWorker` (cada 30 s, de una en una por tenant, 2 por ciclo) para no frenar los
   envios de correo/WhatsApp del motor. Estado nuevo `ContactWorkflowRunStatus.Processing = 4` ("Buscando").
   - Tamano de paquete de la ventana = maximo de empresas por DIA (10 por defecto, tope 50). Con "Repetir cada"
     N minutos se encola otro paquete cada N minutos, medidos desde que se encolo el anterior
     (`ContactEnrichRules.NewRoom`). [Ajuste 2026-12-09: antes solo limitaba la cola y se rellenaba sin fin.]
   - "No encontro" no es "fallo": si el agente leyo Maps y no habia ficha o dato, el run queda `NoData = 5`
     ("Sin datos", final, no se reintenta). `Failed` es solo lo tecnico (Colmena apagada, IA caida, tiempo agotado o
     verificacion antirobots de Google). Lo decide `AiStepOutcome.Conclusive`. [Ajuste 2026-12-09.]
   - En el disenador los runs de este paso dicen En cola / Buscando / Encontrado / Sin datos / Fallo / Omitido
     (`ContactEnrichRules.StatusLabel`), no "Enviado". [Ajuste 2026-12-09.]
   - A cada empresa se le busca UNA vez por paso (dedupe por historial completo, no por dia). Un fallo tecnico
     (Colmena apagada, IA caida) se reintenta con la politica normal (15 min, maximo 3 intentos). Una busqueda
     colgada mas de 15 min pasa a Fallida y entra a esa misma politica.
4. **Busqueda** (`TerceroContactEnricher`): la Colmena abre la ficha de Google Maps (la guardada en la ficha base
   del tercero o busca nombre + ciudad + pais) con el mismo orquestador y la misma allow-list del buscador; el
   servidor (no la Colmena) lee el sitio web propio con guardas anti-SSRF (pagina principal + "Contacto").
   - La ficha de Maps se acepta solo si su nombre coincide con el del tercero (`ContactEnrichRules.NameMatches`):
     el dato se escribe sin revision humana, asi que ante la duda no se escribe.
5. **Escritura directa al cliente, SOLO en campos vacios** (nunca se pisa un dato existente), mas sitio_web /
   maps_url en la ficha base si faltaban y una nota en la bitacora del tercero con la fuente de cada dato; todo
   en un unico `SaveChanges` (transaccional). El resumen queda en el run (columna Detalle del disenador).
6. Arreglo incluido: el extractor de telefonos del sitio web leia numeros de scripts/JSON del HTML crudo y
   producia "celulares" falsos; ahora lee solo el texto visible y exige que el numero no este pegado a otros
   digitos (los enlaces `tel:` se siguen leyendo del HTML).

## Alternativas descartadas

- **Revision humana antes de escribir** (bandeja de sugerencias): mas seguro pero el usuario prefirio escritura
  directa; se compenso con "solo campos vacios", el chequeo de nombre de la ficha y la nota en bitacora.
- **Hacer la busqueda dentro del motor de acciones**: bloquearia el worker del motor varios minutos por empresa.
- **Tambien personas**: Maps no tiene fichas de personas y el riesgo de asignar datos de otra persona es alto.

## Consecuencias

- Sin migracion: los enums se guardan como texto y `Processing` cabe en la columna (max 40).
- Consumo de IA por empresa (hasta 12 pasos del orquestador); se recomienda un agente economico (DeepSeek).
- Requiere la Colmena encendida con google.com en su allow-list (control del usuario en la app de la Colmena).
