---
tipo: referencia
servidor: ecorex-tableros
modulo: directorio
herramientas: 16
fuente: catalogo vivo tools/list (generado)
---

# MCP Tableros - Directorio de contactos

Servidor: `/api/mcp/tableros` - ver [[01 - Conectar los MCP]]. Volver a [[00 - LEEME PRIMERO]].

## Para que sirve

El Directorio General (terceros): empresas y personas (clientes, proveedores, prospectos).

Reglas:
- **Busca antes de crear** (`buscar_contacto`): `crear_contacto` no duplica por identificacion/telefono, pero
  buscar primero evita fichas casi-iguales.
- `editar_contacto` cambia SOLO lo que envies. Para campos personalizados consulta `listar_campos_contacto`
  antes de usar `campos`.
- Confirma con el usuario antes de `inactivar_contacto`.
- Mas de unos 10 contactos: no repitas `crear_contacto`; usa `preparar_carga_contactos` (enlace para Excel, CSV o JSON).

Recetas: [[R02 - Directorio de contactos]]

## Herramientas (16)

- **Lectura:** `buscar_contacto`, `ver_contacto`, `tareas_del_contacto`, `listar_campos_contacto`, `estado_carga_contactos`
- **Escritura:** `crear_contacto`, `editar_contacto`, `nota_contacto`, `vincular_persona_empresa`, `contacto_interno`, `reactivar_contacto`, `vincular_contacto`, `preparar_carga_contactos`, `confirmar_carga_contactos`
- **Destructivas:** `inactivar_contacto`, `deshacer_carga_contactos`

### `buscar_contacto`

**Tipo:** Lectura

> Busca contactos (empresas o personas) del Directorio General. 'texto' busca en nombre, identificacion, email y telefono. Filtros opcionales: tipo, ciudad, sector, estado (por defecto solo activos y prospectos).

| Parametro | Tipo | Oblig. | Detalle |
|---|---|---|---|
| `texto` | string |  |  |
| `tipo` | string (empresa / persona) |  |  |
| `ciudad` | string |  |  |
| `sector` | string |  |  |
| `estado` | string (activos / inactivos / todos) |  |  |

Llamada minima (solo obligatorios):

```json
{
  "name": "buscar_contacto",
  "arguments": {}
}
```

### `ver_contacto`

**Tipo:** Lectura

> Ficha completa de un contacto: datos, campos configurables, personas/empresas vinculadas, ultimas notas y resumen de tareas. 'contacto' = id, identificacion o nombre exacto (ver buscar_contacto).

| Parametro | Tipo | Oblig. | Detalle |
|---|---|---|---|
| `contacto` | string | SI |  |

Llamada minima (solo obligatorios):

```json
{
  "name": "ver_contacto",
  "arguments": {
    "contacto": "<contacto>"
  }
}
```

### `crear_contacto`

**Tipo:** Escritura

> Registra un contacto (empresa o persona) en el Directorio General. No duplica: si ya existe con la misma identificacion o telefono, devuelve el existente. Devuelve 'contacto_id'.

| Parametro | Tipo | Oblig. | Detalle |
|---|---|---|---|
| `nombre` | string | SI | Persona o razon social |
| `tipo` | string (empresa / persona) |  |  |
| `identificacion` | string |  | NIT o cedula |
| `tipo_identificacion` | string (nit / cedula / correo / telefono) |  |  |
| `ciudad` | string |  |  |
| `email` | string |  |  |
| `telefono` | string |  |  |
| `sector` | string |  |  |
| `cargo` | string |  |  |

Llamada minima (solo obligatorios):

```json
{
  "name": "crear_contacto",
  "arguments": {
    "nombre": "<nombre>"
  }
}
```

Ejemplo real (valores genericos):

```json
{
  "name": "crear_contacto",
  "arguments": {
    "nombre": "Industrias Ejemplo SAS",
    "tipo": "empresa",
    "identificacion": "900123456",
    "tipo_identificacion": "nit",
    "ciudad": "Bogota",
    "email": "compras@ejemplo.com"
  }
}
```

### `editar_contacto`

**Tipo:** Escritura

> Cambia SOLO los datos indicados de un contacto (lo que no envies queda igual). 'campos' = campos configurables de la ficha como {clave_o_etiqueta: valor} (ver listar_campos_contacto; si la clave esta en varias fichas usa ficha.clave, ej. base.direccion); valor vacio lo limpia. Se niega si el NIT o el telefono nuevo ya pertenece a otro contacto. Queda nota y auditoria del cambio.

| Parametro | Tipo | Oblig. | Detalle |
|---|---|---|---|
| `contacto` | string | SI |  |
| `nombre` | string |  |  |
| `identificacion` | string |  |  |
| `tipo_identificacion` | string (nit / cedula / correo / telefono / ninguno) |  |  |
| `ciudad` | string |  |  |
| `email` | string |  |  |
| `telefono` | string |  |  |
| `sector` | string |  |  |
| `cargo` | string |  |  |
| `estado` | string (activo / prospecto) |  |  |
| `campos` | object |  |  |

Llamada minima (solo obligatorios):

```json
{
  "name": "editar_contacto",
  "arguments": {
    "contacto": "<contacto>"
  }
}
```

### `nota_contacto`

**Tipo:** Escritura

> Agrega una nota a la ficha del contacto (accion='agregar', por defecto) o lista sus notas (accion='listar').

| Parametro | Tipo | Oblig. | Detalle |
|---|---|---|---|
| `contacto` | string | SI |  |
| `accion` | string (agregar / listar) |  |  |
| `texto` | string |  |  |
| `tipo` | string |  | Nota, Llamada, Reunion, Correo... (por defecto Nota) |

Llamada minima (solo obligatorios):

```json
{
  "name": "nota_contacto",
  "arguments": {
    "contacto": "<contacto>"
  }
}
```

### `vincular_persona_empresa`

**Tipo:** Escritura

> Liga una persona EXISTENTE a una empresa con su cargo (accion='vincular', por defecto; si ya estaba ligada actualiza el cargo) o la desliga (accion='desvincular'). Para una persona nueva usa contacto_interno.

| Parametro | Tipo | Oblig. | Detalle |
|---|---|---|---|
| `persona` | string | SI |  |
| `empresa` | string | SI |  |
| `cargo` | string |  |  |
| `accion` | string (vincular / desvincular) |  |  |

Llamada minima (solo obligatorios):

```json
{
  "name": "vincular_persona_empresa",
  "arguments": {
    "persona": "<persona>",
    "empresa": "<empresa>"
  }
}
```

### `contacto_interno`

**Tipo:** Escritura

> Agrega una persona dentro de la ficha de una empresa (ej. su contador o gerente de compras) con su cargo. Si la persona ya existe (misma identificacion, email o telefono) la liga en vez de duplicarla. Para editarla despues usa editar_contacto.

| Parametro | Tipo | Oblig. | Detalle |
|---|---|---|---|
| `empresa` | string | SI |  |
| `nombre` | string | SI |  |
| `cargo` | string |  |  |
| `email` | string |  |  |
| `telefono` | string |  |  |
| `identificacion` | string |  | Cedula (opcional) |

Llamada minima (solo obligatorios):

```json
{
  "name": "contacto_interno",
  "arguments": {
    "empresa": "<empresa>",
    "nombre": "<nombre>"
  }
}
```

### `tareas_del_contacto`

**Tipo:** Lectura

> Tareas ligadas a un contacto (como cliente/solicitante), abiertas y/o terminadas. Solo las que el usuario puede ver.

| Parametro | Tipo | Oblig. | Detalle |
|---|---|---|---|
| `contacto` | string | SI |  |
| `estado` | string (abiertas / terminadas / todas) |  |  |

Llamada minima (solo obligatorios):

```json
{
  "name": "tareas_del_contacto",
  "arguments": {
    "contacto": "<contacto>"
  }
}
```

### `listar_campos_contacto`

**Tipo:** Lectura

> Campos configurables de la ficha del contacto (clave, etiqueta, tipo y opciones). Consultalo antes de llenar 'campos' en editar_contacto: no inventes claves.

_Sin parametros._

Llamada minima (solo obligatorios):

```json
{
  "name": "listar_campos_contacto",
  "arguments": {}
}
```

### `inactivar_contacto`

**Tipo:** DESTRUCTIVA (confirma con el usuario)

> Da de baja un contacto (estado Inactivo; NO se borra y se puede reactivar). Exige 'motivo'. Confirma con el usuario antes de usarla.

| Parametro | Tipo | Oblig. | Detalle |
|---|---|---|---|
| `contacto` | string | SI |  |
| `motivo` | string | SI |  |

Llamada minima (solo obligatorios):

```json
{
  "name": "inactivar_contacto",
  "arguments": {
    "contacto": "<contacto>",
    "motivo": "<motivo>"
  }
}
```

### `reactivar_contacto`

**Tipo:** Escritura

> Reactiva un contacto inactivo (vuelve a estado Activo). Exige 'motivo'.

| Parametro | Tipo | Oblig. | Detalle |
|---|---|---|---|
| `contacto` | string | SI |  |
| `motivo` | string | SI |  |

Llamada minima (solo obligatorios):

```json
{
  "name": "reactivar_contacto",
  "arguments": {
    "contacto": "<contacto>",
    "motivo": "<motivo>"
  }
}
```

### `vincular_contacto`

**Tipo:** Escritura

> Liga un contacto del Directorio a una tarea (queda como su cliente/solicitante). 'contacto' = id, identificacion o nombre exacto (ver buscar_contacto).

| Parametro | Tipo | Oblig. | Detalle |
|---|---|---|---|
| `numero` | string | SI |  |
| `contacto` | string | SI |  |

Llamada minima (solo obligatorios):

```json
{
  "name": "vincular_contacto",
  "arguments": {
    "numero": "<numero>",
    "contacto": "<contacto>"
  }
}
```

### `preparar_carga_contactos`

**Tipo:** Escritura

> CARGA MASIVA de contactos del Directorio: crear o actualizar muchos a la vez (hasta 20.000 filas por archivo). Usala SIEMPRE que sean mas de unos 10, en vez de repetir crear_contacto o editar_contacto. Devuelve 'enlace' (la persona lo abre y sube su Excel o CSV) y 'api_url' (si TU ejecutas codigo con internet, sube tu mismo: curl -X PUT --data-binary @contactos.csv "<api_url>"; tambien recibe JSON: [{"nombre":"...","telefono":"..."}]), y la lista de 'campos' validos, incluidos los propios de la ficha. Al subir se SIMULA y no se guarda nada; luego confirmar_carga_contactos. 'modo': llenar_vacios (defecto: en los que ya existen solo completa lo que esta en blanco) o reemplazar (los datos del archivo mandan; confirmalo antes con la persona). Una celda vacia nunca borra.

| Parametro | Tipo | Oblig. | Detalle |
|---|---|---|---|
| `modo` | string (llenar_vacios / reemplazar) |  |  |
| `crear` | boolean |  | crear los que no existen (defecto true) |
| `actualizar` | boolean |  | actualizar los que ya existen (defecto true) |
| `columnas` | object |  | solo si un encabezado no se reconoce: {"Encabezado del archivo":"campo"}; "ignorar" para saltar la columna |
| `valores_fijos` | object |  | datos iguales para las filas que no los traen, ej. {"tipo":"persona","perfiles":"cliente","ciudad":"Bogota"} |
| `minutos` | integer >=5 <=120 |  | vigencia del enlace (defecto 60) |

Llamada minima (solo obligatorios):

```json
{
  "name": "preparar_carga_contactos",
  "arguments": {}
}
```

### `estado_carga_contactos`

**Tipo:** Lectura

> En que va una carga masiva: simulacion (cuantos se crean, se actualizan, quedan igual, estan repetidos, hay que revisar o tienen error), avance al guardar y resultado. Sin 'carga_id' lista las ultimas. Con 'ver' trae filas: problemas (error, revisar, repetida, omitida), avisos, crear o actualizar (con el antes y el despues); pagina con 'desde'. 'reporte_url' descarga en CSV las filas que no entran, listas para corregir.

| Parametro | Tipo | Oblig. | Detalle |
|---|---|---|---|
| `carga_id` | string |  |  |
| `ver` | string (problemas / avisos / crear / actualizar) |  |  |
| `desde` | integer >=0 |  |  |
| `cuantas` | integer >=1 <=100 |  |  |

Llamada minima (solo obligatorios):

```json
{
  "name": "estado_carga_contactos",
  "arguments": {}
}
```

### `confirmar_carga_contactos`

**Tipo:** Escritura

> GUARDA en el Directorio una carga ya simulada, en segundo plano. Muestra antes la simulacion (estado_carga_contactos) y exige la 'huella' de ESA simulacion (viene ahi; cambia si suben otro archivo, y entonces hay que mostrarla de nuevo) y confirmar=true con la aprobacion de la persona. Solo entran las filas por crear o actualizar; las de error, revisar y repetidas no. Despues consulta estado_carga_contactos hasta 'terminada'.

| Parametro | Tipo | Oblig. | Detalle |
|---|---|---|---|
| `carga_id` | string | SI |  |
| `huella` | string | SI | la de estado_carga_contactos que se le mostro a la persona |
| `confirmar` | boolean | SI |  |

Llamada minima (solo obligatorios):

```json
{
  "name": "confirmar_carga_contactos",
  "arguments": {
    "carga_id": "<carga_id>",
    "huella": "<huella>",
    "confirmar": true
  }
}
```

### `deshacer_carga_contactos`

**Tipo:** DESTRUCTIVA (confirma con el usuario)

> Deshace una carga ya guardada (hasta 30 dias despues): da de baja los contactos que creo y devuelve los datos que cambio. Lo que alguien modifico despues, o ya tiene tareas, se conserva. Exige confirmar=true con la aprobacion de la persona.

| Parametro | Tipo | Oblig. | Detalle |
|---|---|---|---|
| `carga_id` | string | SI |  |
| `confirmar` | boolean | SI |  |

Llamada minima (solo obligatorios):

```json
{
  "name": "deshacer_carga_contactos",
  "arguments": {
    "carga_id": "<carga_id>",
    "confirmar": true
  }
}
```
