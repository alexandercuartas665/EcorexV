# Manual HTML del modulo Mantenimientos (ADR-0225)

Manual de usuario con los 28 casos de uso de `../CASOS-DE-USO.md` sobre **pantallas reales** del modulo.

## Abrirlo

```powershell
cd docs/mantenimientos/manual
python -m http.server 8794 --bind 127.0.0.1
```

y abrir http://127.0.0.1:8794/ (tambien funciona abriendo `index.html` directo; las fuentes vienen de Google Fonts).

## Como esta hecho

- `index.html` + `css/manual.css` + `js/manual.js`: el manual (indice, filtros por equipo propio/cliente, buscador,
  visor ampliado al hacer clic en una pantalla).
- `capturas/*.html`: cada una es el DOM de la app **congelado** (preview `mantenimientos-5293`, BD copia
  `ecorex_mtto`, viewport 1440x900 o 375x812 para celular), sin scripts ni enlaces activos, con los valores de los
  campos y las posiciones de scroll restaurados. Se muestran en un iframe escalado; no son imagenes.
- `css/ecorex-app.css`: bootstrap + `app.css` + `mantenimientos.css` + los bloques del bundle de componentes cuyo
  alcance (`b-xxxxxxxxxx`) aparece en las capturas.
- `capturas.js`: tamano y rectangulos de las marcas numeradas de cada captura (medidos en la app en vivo).

## Simulador de historias de usuario

`simulador.html` (+ `css/simulador.css`, `js/simulador.js`, `js/historias.js`) reproduce 11 historias de punta a
punta sobre las mismas capturas: a la izquierda la historia y sus pasos, a la derecha la pantalla real con un cursor
que escribe, elige, marca, firma y pulsa. Se avanza paso a paso o con **Reproducir** como una pelicula, con la
velocidad graduable de 1 a 10 s por paso (3 s por defecto; se recuerda en el navegador). Teclado: flechas, espacio,
Inicio. Cada paso enlaza a su caso de uso y cada caso del manual tiene su boton "Ver simulacion".

| Historia | Caso |
|---|---|
| H1 | Equipo de cliente muy danado entra al taller y requiere repuestos |
| H2 | Equipo propio sin arreglo: se da de baja |
| H3 | Equipo de cliente que se recoge en su sede |
| H4 | Equipo nuevo de un cliente llega sin registrar; el acta se llena despues |
| H5 | Preventivo recurrente de un equipo propio |
| H6 | Contrato de mantenimiento para varios equipos de un cliente |
| H7 | Desde el celular (375 px): el tecnico reporta una falla al pie del equipo |
| H8 | El administrador crea un tipo de equipo nuevo y registra el primero |
| H9 | Empresa nueva: kit de taller, primer equipo, primer preventivo hasta el tecnico y aviso de codigos (21 pasos) |
| H10 | El preventivo que no se creo: vencido por falta de concepto, motivo y lanzar ahora |
| H11 | Cambios en el camino: vacaciones del tecnico, equipo en el taller (pausa) y contrato cancelado |

`js/historias.js` es `window.HISTORIAS`: por paso, la captura, el actor, el texto y las acciones sobre las marcas
numeradas (`fill`, `pick`, `check`, `sign`, `click`, `look`). Abierto como archivo (`file://`) el simulador solo
muestra el cursor y los recuadros; para ver el tecleo usar el servidor local de arriba.

## Privacidad

Los datos son de demostracion. Los nombres de usuarios del tenant se reemplazaron por nombres ficticios, la empresa
por "EMPRESA DEMO" y los correos por `usuario@empresa.test`, antes de escribir los archivos (el mapeo no esta en el
repo). Todo el contenido es ASCII (entidades HTML / escapes CSS).

## Regenerar

Las capturas se tomaron con un script auxiliar fuera del repo que, en la app en vivo, serializa el `body` y mide las
marcas; despues se anonimiza y se convierte a ASCII. Si cambia la UI del modulo, repetir la captura de las pantallas
afectadas y verificar que cada marca cae sobre su control (el manual ignora las marcas fuera de la vista).
