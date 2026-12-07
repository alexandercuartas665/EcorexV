# Manual HTML del modulo Mantenimientos (ADR-0222)

Manual de usuario con los 24 casos de uso de `../CASOS-DE-USO.md` sobre **pantallas reales** del modulo.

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

## Privacidad

Los datos son de demostracion. Los nombres de usuarios del tenant se reemplazaron por nombres ficticios, la empresa
por "EMPRESA DEMO" y los correos por `usuario@empresa.test`, antes de escribir los archivos (el mapeo no esta en el
repo). Todo el contenido es ASCII (entidades HTML / escapes CSS).

## Regenerar

Las capturas se tomaron con un script auxiliar fuera del repo que, en la app en vivo, serializa el `body` y mide las
marcas; despues se anonimiza y se convierte a ASCII. Si cambia la UI del modulo, repetir la captura de las pantallas
afectadas y verificar que cada marca cae sobre su control (el manual ignora las marcas fuera de la vista).
