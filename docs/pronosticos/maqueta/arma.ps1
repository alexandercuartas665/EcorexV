# Arma maqueta-pronosticos.html (un solo archivo, se abre con doble clic) a partir de fuente\.
# La fuente es ASCII: en JS use escapes \u00xx y en HTML entidades numericas.
# Uso:  .\arma.ps1      Con -Origen <carpeta> convierte antes una copia con tildes a ASCII.
param([string]$Origen)
$f = Join-Path $PSScriptRoot 'fuente'
function Convert-Js($t) { [regex]::Replace($t, '[^\x00-\x7F]', { param($m) '\u{0:x4}' -f [int][char]$m.Value }) }
function Convert-Html($t) { [regex]::Replace($t, '[^\x00-\x7F]', { param($m) '&#{0};' -f [int][char]$m.Value }) }
function Convert-Css($t) { [regex]::Replace($t, '[^\x00-\x7F]', '') }
if ($Origen) {
  New-Item -ItemType Directory -Force "$f\css", "$f\js" | Out-Null
  Get-ChildItem "$Origen\js\*.js" | ForEach-Object { [IO.File]::WriteAllText("$f\js\$($_.Name)", (Convert-Js ([IO.File]::ReadAllText($_.FullName)))) }
  Get-ChildItem "$Origen\css\*.css" | ForEach-Object { [IO.File]::WriteAllText("$f\css\$($_.Name)", (Convert-Css ([IO.File]::ReadAllText($_.FullName)))) }
  [IO.File]::WriteAllText("$f\index.html", (Convert-Html ([IO.File]::ReadAllText("$Origen\index.html"))))
}
$h = [IO.File]::ReadAllText("$f\index.html")
$h = [regex]::Replace($h, '<link rel="stylesheet" href="(css/[^"]+)">', { param($m) '<style>' + [IO.File]::ReadAllText("$f\$($m.Groups[1].Value)") + '</style>' })
$h = [regex]::Replace($h, '<script src="(js/[^"]+)"></script>', { param($m) '<script>' + [IO.File]::ReadAllText("$f\$($m.Groups[1].Value)") + '</script>' })
[IO.File]::WriteAllText("$PSScriptRoot\maqueta-pronosticos.html", $h)
Get-ChildItem "$f\js\*.js" | ForEach-Object { node --check $_.FullName }
"maqueta-pronosticos.html: $((Get-Item "$PSScriptRoot\maqueta-pronosticos.html").Length) bytes"
