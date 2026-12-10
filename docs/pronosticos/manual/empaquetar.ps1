# Arma el ZIP del manual simulado + simulador (se abre con doble clic, sin servidor).
# SIMULACION: el modulo Pronosticos no esta construido.
# Uso: .\empaquetar.ps1   -> deja Manual-Pronosticos-ECOREX.zip en esta carpeta (no se versiona).
$ErrorActionPreference = 'Stop'
$src = $PSScriptRoot
$tmp = Join-Path ([IO.Path]::GetTempPath()) ('pron-manual-' + [guid]::NewGuid().ToString('N'))
$dst = Join-Path $tmp 'Manual-Pronosticos-ECOREX'
New-Item -ItemType Directory -Force $dst | Out-Null
foreach ($f in 'index.html', 'simulador.html', 'capturas.js') { Copy-Item (Join-Path $src $f) $dst }
foreach ($d in 'css', 'js', 'capturas') { Copy-Item (Join-Path $src $d) $dst -Recurse }
# cada captura .html -> .js con su contenido (window.__CAPHTML) para leerla desde file://
Get-ChildItem (Join-Path $dst 'capturas') -Filter *.html | ForEach-Object {
  $html = [IO.File]::ReadAllText($_.FullName)
  $json = ConvertTo-Json -InputObject $html -Compress
  $js = "(window.__CAPHTML=window.__CAPHTML||{})['" + $_.BaseName + "']=" + $json + ";"
  [IO.File]::WriteAllText(($_.FullName -replace '\.html$', '.js'), $js, [Text.Encoding]::ASCII)
}
$leeme = @"
MANUAL SIMULADO DEL MODULO PRONOSTICOS - ECOREX

SIMULACION - modulo en diseno, no construido. Las pantallas son una maqueta
y todos los datos son inventados.

1. Descomprima esta carpeta completa.
2. Abra con doble clic:
   - simulador.html : 8 historias paso a paso o en modo pelicula.
   - index.html     : manual con los 39 casos de uso.
Use Chrome o Edge. No necesita internet ni servidor.
"@
[IO.File]::WriteAllText((Join-Path $dst 'LEEME.txt'), $leeme, [Text.Encoding]::ASCII)
$zip = Join-Path $src 'Manual-Pronosticos-ECOREX.zip'
if (Test-Path $zip) { Remove-Item $zip -Force }
Compress-Archive -Path $dst -DestinationPath $zip
Remove-Item $tmp -Recurse -Force
Write-Host "Listo: $zip ($([math]::Round((Get-Item $zip).Length / 1MB, 1)) MB)"
