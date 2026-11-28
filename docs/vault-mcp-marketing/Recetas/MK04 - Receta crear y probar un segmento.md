---
tipo: receta
tema: marketing
---

# MK04 - Receta crear y probar un segmento

Volver a [[00 - LEEME PRIMERO]]. Base: [[MK01 - Modelo mental del marketing]].

Caso: "los gerentes de empresas de salud en Bogota o Medellin que tengan correo".

## 1. Mira que campos hay

```json
{"name":"campos_filtro_contactos","arguments":{}}
```

Campos fijos (ciudad, sector, cargo, perfil, estado, vendedor, correo, telefono, empresa...) y de ficha (`f:clave`,
p.ej. `f:tipo_de_empresa_subsector`). Operadores: `=` `!=` `LIKE` (contiene) `NOT LIKE` `IN` `NOT IN` `EMPTY`
`NOT EMPTY` `>` `<`. Sin distinguir mayusculas.

## 2. Prueba los criterios ANTES de guardar

```json
{"name":"probar_filtro_contactos","arguments":{"criterios":[{"campo":"ciudad","operador":"IN","valor":"Bogota, Medellin"},{"campo":"sector","operador":"LIKE","valor":"salud","conector":"Y"},{"campo":"cargo","operador":"LIKE","valor":"gerente","conector":"Y"},{"campo":"correo","operador":"NOT EMPTY","conector":"Y"}],"muestra":10}}
```

Lee `segmento`: `alcance_motor` (a cuantos les enviaria el motor), `con_correo`, `con_correo_de_baja`,
`con_telefono_valido`, y la `muestra`. Ensenale la muestra al usuario: es la forma rapida de ver si el segmento es
el que quiere.

Recuerda: sin parentesis, de izquierda a derecha ([[MK10 - Trampas conocidas de marketing]] #2). Por eso "Bogota o
Medellin" va como un solo criterio `IN`.

## 3. Guardalo

```json
{"name":"crear_filtro_contactos","arguments":{"nombre":"Gerentes salud Bogota-Medellin","descripcion":"Campana diciembre","criterios":[{"campo":"ciudad","operador":"IN","valor":"Bogota, Medellin"},{"campo":"sector","operador":"LIKE","valor":"salud","conector":"Y"},{"campo":"cargo","operador":"LIKE","valor":"gerente","conector":"Y"},{"campo":"correo","operador":"NOT EMPTY","conector":"Y"}]}}
```

El filtro aparece en el Cargador de contactos (barra de filtros dinamicos) con su conteo y % de crecimiento.

## 4. Ajustarlo despues

`editar_filtro_contactos` con `criterios` REEMPLAZA la lista completa (manda todos). Si el filtro ya tiene el motor
ENCENDIDO, cambiar criterios cambia a quien le llega: exige `confirmar=true` ([[MK03 - Seguridad y confirmaciones]]).

```json
{"name":"editar_filtro_contactos","arguments":{"filtro":"Gerentes salud Bogota-Medellin","descripcion":"Campana diciembre - solo gerencia"}}
```
