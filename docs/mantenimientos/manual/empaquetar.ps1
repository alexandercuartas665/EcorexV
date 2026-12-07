# Arma el ZIP del manual + simulador para enviar al cliente (se abre con doble clic, sin servidor).
# Uso: .\empaquetar.ps1   -> deja Manual-Mantenimientos-ECOREX.zip en esta carpeta (no se versiona).
$ErrorActionPreference = 'Stop'
$src = $PSScriptRoot
$tmp = Join-Path ([IO.Path]::GetTempPath()) ('mtto-manual-' + [guid]::NewGuid().ToString('N'))
$dst = Join-Path $tmp 'Manual-Mantenimientos-ECOREX'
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
MANUAL DEL MODULO MANTENIMIENTOS - ECOREX

1. Descomprima esta carpeta completa.
2. Abra con doble clic:
   - simulador.html : historias de usuario paso a paso o en modo pelicula.
   - index.html     : manual con los 24 casos de uso.
Use Chrome o Edge. Los datos son de demostracion.
"@
[IO.File]::WriteAllText((Join-Path $dst 'LEEME.txt'), $leeme, [Text.Encoding]::ASCII)
$zip = Join-Path $src 'Manual-Mantenimientos-ECOREX.zip'
if (Test-Path $zip) { Remove-Item $zip -Force }
Compress-Archive -Path $dst -DestinationPath $zip
Remove-Item $tmp -Recurse -Force
Write-Host "Listo: $zip ($([math]::Round((Get-Item $zip).Length / 1MB, 1)) MB)"
