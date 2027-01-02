# Arma el ZIP del manual + simulador para enviar al cliente (se abre con doble clic, sin servidor).
# Uso: .\empaquetar.ps1   -> deja Manual-PreciosTransferencia-ECOREX.zip en esta carpeta (no se versiona).
$ErrorActionPreference = 'Stop'
$src = $PSScriptRoot
$tmp = Join-Path ([IO.Path]::GetTempPath()) ('pt-manual-' + [guid]::NewGuid().ToString('N'))
$dst = Join-Path $tmp 'Manual-PreciosTransferencia-ECOREX'
New-Item -ItemType Directory -Force $dst | Out-Null
foreach ($f in 'index.html', 'simulador.html', 'capturas.js') { Copy-Item (Join-Path $src $f) $dst }
foreach ($d in 'css', 'js', 'capturas') { Copy-Item (Join-Path $src $d) $dst -Recurse }
# la maqueta navegable va dentro del paquete; los enlaces ../maqueta/ pasan a maqueta/
Copy-Item (Join-Path (Split-Path $src -Parent) 'maqueta') (Join-Path $dst 'maqueta') -Recurse
foreach ($f in 'index.html', 'simulador.html') { $p = Join-Path $dst $f; [IO.File]::WriteAllText($p, ([IO.File]::ReadAllText($p) -replace '\.\./maqueta/', 'maqueta/'), [Text.Encoding]::ASCII) }
# cada captura .html -> .js con su contenido (window.__CAPHTML) para leerla desde file://
Get-ChildItem (Join-Path $dst 'capturas') -Filter *.html | ForEach-Object {
  $html = [IO.File]::ReadAllText($_.FullName)
  $json = ConvertTo-Json -InputObject $html -Compress
  $js = "(window.__CAPHTML=window.__CAPHTML||{})['" + $_.BaseName + "']=" + $json + ";"
  [IO.File]::WriteAllText(($_.FullName -replace '\.html$', '.js'), $js, [Text.Encoding]::ASCII)
}
$leeme = @"
MANUAL DEL MODULO PRECIOS DE TRANSFERENCIA - ECOREX (SIMULACION)

1. Descomprima esta carpeta completa.
2. Abra con doble clic:
   - simulador.html : temporada completa (un encargo de punta a punta), 16 historias
                      y 351 casos con veredicto (48 son novedades), paso a paso o en modo pelicula.
   - index.html     : manual con los 81 casos de uso, todos simulados (33 en la maqueta, 48 ampliados)
                      y las 48 novedades (cuando algo sale mal) con su captura.
   - maqueta\index.html : la maqueta navegable para recorrerla libremente.
Use Chrome o Edge. Modulo en construccion: las pantallas son de la maqueta
y los datos son ficticios. Presentar ante la DIAN, correos e IA son simulados.
"@
[IO.File]::WriteAllText((Join-Path $dst 'LEEME.txt'), $leeme, [Text.Encoding]::ASCII)
$zip = Join-Path $src 'Manual-PreciosTransferencia-ECOREX.zip'
if (Test-Path $zip) { Remove-Item $zip -Force }
Add-Type -AssemblyName System.IO.Compression.FileSystem
[IO.Compression.ZipFile]::CreateFromDirectory($dst, $zip, [IO.Compression.CompressionLevel]::Optimal, $true)   # mas rapido que Compress-Archive con miles de capturas
Remove-Item $tmp -Recurse -Force
Write-Host "Listo: $zip ($([math]::Round((Get-Item $zip).Length / 1MB, 1)) MB)"
