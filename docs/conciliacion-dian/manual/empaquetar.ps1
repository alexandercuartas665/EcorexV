# Arma el ZIP del manual + simulador para enviar al cliente (se abre con doble clic, sin servidor).
# Uso: .\empaquetar.ps1   -> deja Manual-ConciliacionDIAN-ECOREX.zip en esta carpeta (no se versiona).
#      .\empaquetar.ps1 -Carpeta <ruta>  -> ademas deja la carpeta descomprimida en <ruta>.
param([string]$Carpeta = '')
$ErrorActionPreference = 'Stop'
$src = $PSScriptRoot
$tmp = Join-Path ([IO.Path]::GetTempPath()) ('concdian-manual-' + [guid]::NewGuid().ToString('N'))
$dst = Join-Path $tmp 'Manual-ConciliacionDIAN-ECOREX'
New-Item -ItemType Directory -Force $dst | Out-Null
foreach ($f in 'index.html', 'simulador.html', 'capturas.js') { Copy-Item (Join-Path $src $f) $dst }
foreach ($d in 'css', 'js', 'capturas', 'docs') { Copy-Item (Join-Path $src $d) $dst -Recurse }
# cada captura .html -> .js con su contenido (window.__CAPHTML) para leerla desde file://
Get-ChildItem (Join-Path $dst 'capturas') -Filter *.html | ForEach-Object {
  $html = [IO.File]::ReadAllText($_.FullName)
  $json = ConvertTo-Json -InputObject $html -Compress
  $js = "(window.__CAPHTML=window.__CAPHTML||{})['" + $_.BaseName + "']=" + $json + ";"
  [IO.File]::WriteAllText(($_.FullName -replace '\.html$', '.js'), $js, [Text.Encoding]::ASCII)
}
$leeme = @"
MANUAL DE CONCILIACION DIAN - ECOREX

1. Descomprima esta carpeta completa.
2. Abra con doble clic:
   - simulador.html : 7 historias de usuario paso a paso o en modo pelicula.
   - index.html     : manual con los 30 casos de uso.
Use Chrome o Edge. Los datos son ficticios.
"@
[IO.File]::WriteAllText((Join-Path $dst 'LEEME.txt'), $leeme, [Text.Encoding]::ASCII)
$zip = Join-Path $src 'Manual-ConciliacionDIAN-ECOREX.zip'
if (Test-Path $zip) { Remove-Item $zip -Force }
Compress-Archive -Path $dst -DestinationPath $zip
if ($Carpeta) {
  if (Test-Path $Carpeta) { Remove-Item (Join-Path $Carpeta '*') -Recurse -Force }
  New-Item -ItemType Directory -Force $Carpeta | Out-Null
  Copy-Item (Join-Path $dst '*') $Carpeta -Recurse
  Write-Host "Carpeta: $Carpeta"
}
Remove-Item $tmp -Recurse -Force
Write-Host "Listo: $zip ($([math]::Round((Get-Item $zip).Length / 1MB, 1)) MB)"
