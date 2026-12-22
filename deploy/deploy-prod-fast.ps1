<#
.SYNOPSIS
  Deploy RAPIDO de ECOREX a produccion por imagen GHCR. VIA POR DEFECTO.

.DESCRIPTION
  El CI (.github/workflows/publish-image.yml) construye la imagen de la consola en GitHub
  (runners con RAM de sobra) al hacer push al tronco fase-0/clon-backbone, y la publica en
  ghcr.io/alexandercuartas665/ecorex/superadmin. Este script solo hace que PROD baje esa
  imagen y la levante (pull + up via /opt/ecorex/actualizar-en-linux.sh), en ~1-2 min, SIN
  compilar en el host (evita el OOM del build-from-git).

  Flujo tipico:
    1) bump AppVersion + commit + push al tronco y espejo main (dispara el CI).
    2) .\deploy\deploy-prod-fast.ps1 -WaitCI -Version 0.16.239
       (-WaitCI espera a que el CI termine de publicar la imagen del commit actual).

  FALLBACK: .\deploy\deploy-prod.ps1 (build-from-git, compila en 10.0.0.3). Usar SOLO si el
  CI o GHCR fallan. Requiere swap temporal en el host (ver docs / memoria deploy-host-oom-swap).

  ROLLBACK: .\deploy\deploy-prod-fast.ps1 -Tag <sha-anterior>
  (actualizar-en-linux.sh imprime la imagen anterior en cada corrida).
#>
param(
    [string]$VpsHost   = "root@10.0.0.3",
    [string]$KeyPath   = "$env:USERPROFILE\.ssh\id_ed25519_visal",
    [string]$RemoteDir = "/opt/ecorex",
    [string]$Tag       = "latest",   # o un <sha> de GHCR para fijar / hacer rollback
    [ValidatePattern('^(\d+\.\d+\.\d+)?$')]
    [string]$Version   = "",         # version esperada a verificar (ej. 0.16.239); vacio = no compara
    [string]$Repo      = "alexandercuartas665/EcorexV",
    [switch]$WaitCI                   # esperar al run de publish-image.yml del commit actual
)
$ErrorActionPreference = "Stop"
function Section($m) { Write-Host "`n==== $m ====" }

# 0) (opcional) esperar a que el CI publique la imagen del HEAD actual
if ($WaitCI) {
    Section "Esperando al CI (publish-image.yml) del commit actual"
    $sha = (git rev-parse HEAD).Trim()
    Write-Host "HEAD = $sha"
    $rid = ""
    foreach ($try in 1..10) {
        $rid = (gh run list --repo $Repo --workflow publish-image.yml --commit $sha -L 1 --json databaseId --jq ".[0].databaseId" 2>$null)
        if ($rid) { break }
        Write-Host "  aun no aparece el run para este commit; reintento ($try/10)..."
        Start-Sleep -Seconds 6
    }
    if ($rid) {
        gh run watch $rid --repo $Repo --exit-status
    } else {
        Write-Warning "No encontre run de publish-image.yml para $sha. Verifica que el push al tronco disparo el CI, o corre sin -WaitCI si la imagen ya esta publicada."
    }
}

# KEX clasico: el post-cuantico por defecto (sntrup761x25519) manda un paquete grande que la VPN corta
# ("Connection reset" en KEX_ECDH_REPLY).
$SshOpts = @("-i", $KeyPath, "-o", "BatchMode=yes", "-o", "KexAlgorithms=curve25519-sha256")

# 1) conexion
Section "Comprobando conexion con $VpsHost"
ssh @SshOpts -o StrictHostKeyChecking=accept-new $VpsHost "echo Conexion OK"
if ($LASTEXITCODE -ne 0) { throw "No hay conexion SSH con $VpsHost (VPN/tunel arriba?)." }

# 2) pull + up (el script del host hace backup + pull + up + salud)
Section "Desplegando por imagen GHCR (tag=$Tag)"
ssh @SshOpts $VpsHost "cd $RemoteDir && ECOREX_IMAGE_TAG=$Tag ./actualizar-en-linux.sh"
if ($LASTEXITCODE -ne 0) { throw "El deploy por imagen fallo. La version en curso sigue arriba (el script respalda y solo cambia al final)." }

# 3) verificacion de version (re-poll: el curl del script del host sale muy pronto y da HTTP 000; con migraciones
# el arranque puede tardar). Solo cuenta una respuesta HTTP 200 de ESTE intento: mientras la app arranca, curl falla y
# no reescribe su archivo de salida, asi que uno fijo en /tmp devolvia la version de un despliegue viejo.
# El bloque bash se manda SIN retornos de carro (CR): este .ps1 es CRLF y bash fallaba con "syntax error near do".
Section "Verificando version"
$verify = @'
esperada="__ESPERADA__"
pagina=$(mktemp)
for i in $(seq 1 36); do
  : > "$pagina"
  ver=""
  code=$(curl -s -m 10 -o "$pagina" -w "%{http_code}" http://127.0.0.1:5480/login)
  if [ "$code" = "200" ]; then ver=$(grep -oE "v0\.[0-9]+\.[0-9]+" "$pagina" | head -1); fi
  if [ -n "$ver" ] && { [ -z "$esperada" ] || [ "$ver" = "$esperada" ]; }; then break; fi
  sleep 5
done
rm -f "$pagina"
echo "interno 5480: HTTP $code version=$ver"
docker inspect -f "contenedor: Restarts={{.RestartCount}} Running={{.State.Running}}" ecorex-app
'@ -replace "`r", "" -replace "__ESPERADA__", $(if ($Version -ne "") { "v$Version" } else { "" })
$out = (ssh @SshOpts $VpsHost $verify) -join "`n"
Write-Host $out
$interna = if ($out -match "version=(v\d+\.\d+\.\d+)") { $Matches[1] } else { "" }

$publica = ""
try {
    $html = (Invoke-WebRequest -Uri "https://app2.bitcode.com.co/login" -UseBasicParsing -TimeoutSec 30).Content
    if ($html -match "v\d+\.\d+\.\d+") { $publica = $Matches[0] }
} catch { Write-Warning "No pude leer https://app2.bitcode.com.co/login: $($_.Exception.Message)" }
Write-Host "publica app2: version=$publica"

if ($interna -eq "") {
    throw "La app no respondio una version en http://127.0.0.1:5480/login. Revisa 'docker logs ecorex-app' en el host."
}
if ($Version -ne "") {
    $esperada = "v$Version"
    if ($interna -ne $esperada) {
        throw "Version interna '$interna' distinta de la esperada '$esperada'. Revisa 'docker logs ecorex-app' en el host."
    }
    if ($publica -ne "" -and $publica -ne $esperada) {
        Write-Warning "app2 sirve '$publica' (esperada '$esperada'): puede ser cache del proxy; reintenta en unos segundos."
    }
    Write-Host "Version verificada: $esperada" -ForegroundColor Green
}
Section "LISTO (via rapida por imagen GHCR)"
