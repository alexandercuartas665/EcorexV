# ADR-0231: Valor por defecto al crear, por campo del Directorio

**Estado:** Aceptado
**Fecha:** 2026-12-10
**Origen:** pedido del usuario: todo registro nuevo del Directorio comercial (organizacion o contacto) debe nacer en
el primer estado del ciclo de vida, y esa regla debe ser configurable en el campo.

## Contexto

- El "estado del ciclo de vida" no es una columna: es un campo configurable de la ficha, y su tipo cambia por empresa
  (en SOLDARCO es una lista del Contenedor de datos; en AGROMETALICAS, hoy, texto libre). Una regla fija en el codigo
  solo serviria a una de ellas.
- Hay dos motores de Directorio (Clasico y Modular) y varias puertas de entrada: modal, contacto de una empresa,
  importacion, agentes de IA / MCP, promocion de prospectos, conversion de persona en organizacion.
- Las listas del Contenedor se ordenan alfabeticamente: en SOLDARCO "el primero" seria "Cliente", que no es el estado
  inicial.

## Decision

1. `TerceroFieldDefinition.DefaultOnCreate` (texto, 200, nulo): nulo = nace vacio; `@first` = primer elemento de la
   lista, resuelto al crear; otro texto = valor fijo (opcion de una Lista o Id de fila del Contenedor).
2. En el editor del campo (tipos Lista y Lista del Contenedor) aparece "Al crear un registro" con: Nace vacio, Primer
   elemento de la lista (muestra cual es hoy) y cada valor de la lista. El valor fijo cubre el caso alfabetico.
3. El modal precarga el valor y el servidor lo estampa en TODA alta si el campo llega vacio
   (`ITerceroDefaultsService` + `TerceroFieldDefaults.Stamp`). Nunca pisa lo digitado ni cambia registros existentes.
4. Aplica a todo registro nuevo aunque la ficha no se vea con su perfil. Por eso el modal, al editar, conserva los
   campos con valor por defecto aunque su ficha este oculta (antes guardaba solo las fichas visibles).

## Alternativas descartadas

- **Solo casilla "primer elemento"**: no sirve para listas del Contenedor, que no tienen orden propio.
- **Solo precargar en el modal**: dejaria por fuera importaciones, agentes y prospectos, y las fichas ocultas.

## Consecuencias

- Migracion dual `AddTerceroFieldDefaultOnCreate` (una columna nula). Sin configurar, nada cambia.
- Un valor fijo que deja de existir en la lista se ignora: el registro nace vacio.
- No aplica a campos repetidos o de varios valores, ni el primer elemento a listas dependientes de otro campo.
- El valor por defecto de una lista del Contenedor no dispara su autollenado de otros campos.
