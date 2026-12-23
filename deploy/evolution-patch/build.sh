#!/usr/bin/env sh
# Construye Evolution API con el parche ECOREX de vistas de estados de WhatsApp (ADR-0219).
# Uso (en el host de evo2, con git y docker):
#   sh build.sh                      -> imagen evolution-api:2.3.8-ecorex
#   EVO_TAG=2.3.7 EVO_IMAGE=mi/imagen:tag sh build.sh
set -eu

TAG="${EVO_TAG:-2.3.8}"
IMAGE="${EVO_IMAGE:-evolution-api:${TAG}-ecorex}"
HERE="$(cd "$(dirname "$0")" && pwd)"
WORK="$(mktemp -d)"
trap 'rm -rf "$WORK"' EXIT

echo "== Clonando Evolution API $TAG"
git -c core.autocrlf=false clone --quiet --depth 1 --branch "$TAG" https://github.com/EvolutionAPI/evolution-api.git "$WORK/evo"
cd "$WORK/evo"

echo "== Aplicando parche ECOREX (vistas de estados)"
git apply --check "$HERE/ecorex-status-views.patch"
git apply "$HERE/ecorex-status-views.patch"
grep -q "ECOREX (ADR-0219)" src/api/integrations/channel/whatsapp/whatsapp.baileys.service.ts

echo "== Construyendo imagen $IMAGE (usa el Dockerfile oficial de Evolution)"
docker build -t "$IMAGE" .

echo "Imagen lista: $IMAGE"
