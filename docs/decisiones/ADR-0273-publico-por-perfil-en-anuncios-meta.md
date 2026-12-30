# ADR-0273 - Publico por perfil en las promociones de Meta (intereses, cargos, industrias)

- Estado: Aceptado (2026-12-29). Implementado en `feat/marketing-anuncios-publico`, sin deploy. Lleva migracion dual
  `AddMarketingAdAudiences` (solo agrega la tabla `marketing_ad_audiences`).
- Contexto previo: ADR-0265 (publicidad pagada en Meta desde el Estudio de contenido).

## Contexto

La primera promocion real (Reel de Instagram, 2026-12-29) salio con un publico abierto: todo Colombia, 18 a 65+ anos.
El formulario "Promocionar" solo dejaba elegir pais, ciudades, edad y genero. La empresa vende a duenos y gerentes de
clinicas y del sector salud: con un publico abierto buena parte del gasto va a personas que nunca comprarian. El usuario
pidio poder definir el perfil de quien ve el anuncio, guardar esos publicos para reusarlos y que la IA los proponga.

Hechos de la Marketing API (documentacion de targeting, v27.0, leida 2026-12-29):

- Busqueda: `GET /search` con `type=adinterest` (q), `type=adworkposition` (q, cargos), `type=adworkemployer`,
  `type=adTargetingCategory` con `class=industries` o `class=behaviors` (lista completa; q no aplica).
- En el targeting del conjunto: `interests`, `work_positions`, `industries`, `behaviors` como listas de `{id, name}`.
- `flexible_spec`: dentro de un mismo objeto las llaves se unen con O; objetos distintos del arreglo se unen con Y.
- Las opciones cambian por pais y Meta retira algunas con el tiempo (estado NON-DELIVERABLE / DEPRECATING).

## Decision

1. **Perfiles en el publico** (`MetaAdsPublico.Perfiles`): lista opcional de `MetaAdsPerfil(Tipo, Id, Nombre, Tamano)`
   con tipo Interes, Cargo, Industria o Comportamiento. Se guarda en el mismo JSON `Publico` de la promocion; los
   publicos viejos sin perfiles se leen igual (sin `flexible_spec`). Maximo 25 perfiles; ids numericos, sin repetidos.
2. **Regla "cualquiera de ellos"** (decision del usuario): todos los perfiles van en UN solo grupo de `flexible_spec`.
   El anuncio llega a quien cumpla al menos uno, ademas del lugar, la edad y el genero. Se mantiene
   `advantage_audience = 0` para que Meta respete el publico elegido.
3. **Buscador en "Promocionar"**: tipo (todos, intereses, cargos, industrias, comportamientos) + texto. Busca en Meta
   con el token de la cuenta publicitaria; las categorias se filtran por nombre sin tildes. Cada resultado muestra su
   tipo y tamano aproximado. Se agregan uno a uno o "Agregar todos".
4. **Publicos guardados** (`MarketingAdAudience`, tabla `marketing_ad_audiences`): nombre unico por empresa (sin
   tildes ni mayusculas), descripcion del cliente ideal y el publico completo (lugar, edad, genero, perfiles).
   TENANT-SCOPED, borrado logico, concurrencia optimista, auditoria (`meta-audience.create/update/delete`). Elegir uno
   llena el formulario; guardar con el mismo nombre lo actualiza. Las promociones ya creadas guardan su propia copia del
   publico: cambiar o borrar el publico guardado no las toca.
5. **Sugerir con IA**: la persona describe a su cliente ideal; la IA del tenant (primer agente activo, como "Mejorar con
   IA" de formularios) responde un JSON con terminos de busqueda (industrias, cargos, intereses), edad y una
   explicacion. ECOREX busca cada termino en Meta y devuelve solo perfiles que existen (con id), maximo 18, para que la
   persona elija. Nada se aplica solo, salvo la edad sugerida. El prompt prohibe condiciones de salud, religion,
   politica, orientacion sexual y otros datos sensibles. Consumo en `AiUsageLog` con fuente `marketing-ads-publico`.

## Consecuencias

- El resumen de Simular, la tarjeta de la promocion y "Aprobar y activar" muestran los perfiles elegidos.
- Un publico con perfiles es mas chico y puede salir mas caro por persona: con 1 USD por dia la entrega puede ser baja.
- Si Meta retira un interes, la creacion puede fallar con el error de Meta; se busca de nuevo y se reemplaza.
- No hay estimado de tamano del publico completo (endpoint de reach estimate sin verificar); queda para despues.
- Permisos: buscar y guardar publicos van con el permiso de editar del Estudio de contenido, igual que "Promocionar".

## Ajuste 2026-12-30: filtro de relevancia en "Sugerir con IA"

La prueba en produccion (v0.16.549, BITCODE) mostro ruido: Meta empareja por palabra y para "clinica" o "director"
trae perfiles de otro tema ("Gobierno del Reino Unido", "Director general of police", "Medico Veterinario") o
demasiado generales ("Dieta saludable", ~188 M personas).

Decision: la sugerencia junta hasta 4 candidatos por termino (maximo 40) y hace una **segunda llamada a la IA** con la
descripcion del cliente y la lista numerada (tipo, nombre, ruta de Meta y tamano). La IA responde `{"quedan":[...]}`
y solo esos se muestran (maximo 18). Si el filtro falla o no deja ninguno, se vuelve a lo de antes: los 2 primeros
de cada busqueda. Las dos llamadas quedan en `AiUsageLog` con la misma fuente. El buscador manual no se filtra: muestra
lo que devuelve Meta. Sin migracion.

Al integrar se repartio el cupo: cada tipo (industrias, cargos, intereses) tiene su parte de los 40 candidatos y de los 18
que se muestran, para que los primeros no dejen a los intereses sin buscar.

## Ajuste 2026-12-30 (2): industrias por nombre exacto e intereses en ingles

La prueba del filtro en produccion (v0.16.550) dejo solo cargos: 0 industrias y 0 o 1 interes. Causa: la IA buscaba
industrias con terminos como "salud", pero Meta las nombra distinto ("Servicios de asistencia medica y sanitaria"); y
para palabras en espanol los intereses de Meta son casi todos ruido.

Decision:
- Antes de la primera llamada a la IA se pide a Meta la lista completa de industrias (`ListarCategoriasAsync`) y va
  NUMERADA en el prompt; la IA responde numeros y `MetaAdsRules.ElegirPorNumero` solo acepta los que existen en la
  lista. Si la IA responde nombres, `ElegirCategorias` los cruza (exacto, o hasta 2 que los contengan). Si la lista no
  llega, se buscan terminos como antes. Si Meta rechaza la cuenta, se avisa sin gastar la llamada a la IA.
- Intereses: terminos en espanol y en ingles (Meta tiene muchos solo en ingles; llegan traducidos por `locale=es_LA`).
- Busquedas de cargos e intereses en paralelo (`IMetaAdsService.BuscarVariosAsync`, maximo 3 a la vez, 4 resultados
  por termino): la cuenta se resuelve una vez antes; lo paralelo solo usa el cliente HTTP de Graph, nunca el DbContext.
  Luego se arman en orden fijo con el mismo tope acumulado por tipo y `RepartirPorTipo`; el respaldo no cambia.
- El boton sigue deshabilitado mientras corre y dice "Buscando... (unos 20 s)". Sin migracion.
