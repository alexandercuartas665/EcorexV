# Manual HTML de Conciliacion DIAN (PROC-CONCDIAN-001)

Manual de usuario con los 30 casos de uso de `../CASOS-DE-USO.md` sobre **pantallas reales** del producto.

## Abrirlo

```powershell
cd docs/conciliacion-dian/manual
python -m http.server 8797 --bind 127.0.0.1
```

y abrir http://127.0.0.1:8797/ (tambien funciona el paquete de `empaquetar.ps1` abierto con doble clic).

## Como esta hecho

- `index.html` + `css/manual.css` + `js/manual.js`: el manual (indice, filtro por perfil Configuracion /
  Operacion, buscador, visor ampliado al hacer clic en una pantalla).
- `capturas/*.html`: cada una es el DOM de la app **congelado** (servidor local en el puerto 5297, BD copia
  anonimizada `ecorex_concdian`, viewport 1440x900), sin scripts ni enlaces activos, con los valores de los
  campos y las posiciones de scroll restaurados. Las listas desplegables conservan solo la opcion elegida. Se
  muestran en un iframe escalado; no son imagenes.
- `docs/*.pdf`: facturas FICTICIAS generadas para la demo; las usan los visores de PDF de las capturas.
- `css/ecorex-app.css`: bootstrap + `app.css` + los bloques del bundle de componentes cuyo alcance
  (`b-xxxxxxxxxx`) aparece en las capturas.
- `capturas.js`: tamano y rectangulos de las marcas numeradas de cada captura (medidos en la app en vivo).

## Simulador de historias de usuario

`simulador.html` (+ `css/simulador.css`, `js/simulador.js`, `js/historias.js`) reproduce 7 historias de punta a
punta sobre las mismas capturas, con un cursor que escribe, elige, marca y pulsa. Paso a paso o con
**Reproducir**, de 1 a 10 s por paso. Teclado: flechas, espacio, Inicio. Cada paso enlaza a su caso de uso y cada
caso del manual tiene su boton "Ver simulacion".

| Historia | Caso | Perfil |
|---|---|---|
| H1 | El lunes de cuentas por pagar: casi todo queda Conciliado | Operacion |
| H2 | Factura sin orden de compra: Compras la autoriza y el dato vuelve a la fila | Operacion |
| H3 | Inconsistencia en el ERP: dos coincidencias y correccion manual | Operacion |
| H4 | Factura que esta en NEWTON y la DIAN aun no entrega | Operacion |
| H5 | La IA propone a quien enviar las facturas y el analista confirma | Operacion |
| H6 | Cierre del mes: eventos RADIAN e integracion contable (simulacion) | Operacion |
| H7 | Empresa nueva: el administrador configura todo | Configuracion |

## Privacidad

Datos ficticios: empresa ("EMPRESA DEMO"), proveedores, NIT, facturas, CUFE, ordenes, montos, personas y correos
(`@empresa.test`). Ningun token ni clave visible. El mapeo real -> ficticio no esta en el repo. Todo el contenido
es ASCII (entidades HTML / escapes CSS y JS).

## Paquete para el cliente

`empaquetar.ps1` deja `Manual-ConciliacionDIAN-ECOREX.zip` en esta carpeta (no se versiona): se descomprime y se
abre con doble clic, sin servidor.

## Regenerar

Las capturas se tomaron con un script auxiliar fuera del repo que, en la app en vivo, serializa el `body` y mide
las marcas; despues se anonimiza, se quitan las opciones no elegidas de las listas y se convierte a ASCII. Si cambia
la UI, repetir la captura de las pantallas afectadas y verificar que cada marca cae sobre su control.
