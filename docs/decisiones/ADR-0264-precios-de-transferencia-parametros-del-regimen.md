# ADR-0264: Precios de Transferencia, parametros del ano gravable (ola 0)

**Estado:** Propuesto (en rama; pendiente de revision, integracion y deploy con OK del usuario)
**Fecha:** 2026-12-26
**Relacionado:** ADR-0138 (scope propio por operacion), ADR-0225 (modulo de Mantenimientos, patron de pagina)

## Contexto

El modulo de Precios de Transferencia calcula obligaciones, plazos y sanciones con cifras legales que cambian cada ano.
Si una cifra queda en el codigo o sin fuente, el calculo no se puede defender. Esta ola construye solo los parametros;
el modulo de la firma y el portal del cliente vienen despues y dependen de ellos.

## Decision

1. **Tablas propias, solo aditivas** (migracion dual `AddPreciosTransferenciaParametros`): `PtMiembro`, `PtParametroAnio`
   y su detalle (fuentes, festivos, jurisdicciones, tarifas), `PtParametroCambio` y `PtParametroReapertura`. No se toca
   ninguna tabla existente. Todas llevan `TenantId` y el filtro global.
2. **Un ano en Borrador no sirve para calcular** (RN-PT-01). `EstaAprobadoAsync` es la compuerta que usaran los encargos.
3. **Roles del modulo en `PtMiembro`**. Los permisos `Perm:*` no tienen "aprobar" y no distinguen metodologia de socio.
   El permiso abre la pagina; el rol decide que puede hacer cada persona, y lo comprueba el servicio, no la pantalla.
4. **Segregacion**: metodologia edita y el socio aprueba; quien edito en el ciclo actual no aprueba. Cargar los valores
   base cuenta como editar. Quien pide la reapertura no la autoriza.
5. **Fuente y fecha de consulta por bloque** (RN-PT-02): sin ellas no se aprueba. Cambiar una tarifa invalida la fuente
   anterior del bloque.
6. **Reapertura** (RN-PT-111): se pide con motivo, la autoriza el socio, y antes de volver a aprobar se exige la fuente
   del cambio y haber visto el impacto. Editar despues de verlo obliga a verlo otra vez.
7. **Concurrencia**: cada accion lleva la version del ano que vio la persona; si otra guardo antes, se rechaza.
8. **Valores base 2024 a 2026 en Borrador**, con [Verificar] donde falta confirmar la fuente. El sistema no los da por
   aprobados.
9. **Activacion por empresa**: el menu se siembra solo en la empresa indicada con `ECOREX_MENU_PT=<TenantId>` y no entra
   en el arbol canonico.

## Alternativas descartadas

- *Un JSON por ano*: menos tablas, pero sin restricciones de unicidad ni rastro claro de cada dato.
- *Usar los cargos de la empresa como rol*: mezcla la estructura de la organizacion con la segregacion del modulo.

## Pendiente

- El impacto de una reapertura devuelve cero encargos hasta que exista el modulo de la firma.

## Pruebas

`PtCalendarioTests` (dias habiles, festivos, digito de verificacion) y `PtParametrosTests_Postgres` (aprobacion,
segregacion, reapertura, concurrencia y aislamiento entre empresas).
