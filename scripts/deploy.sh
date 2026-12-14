#!/usr/bin/env bash
# Reconstruye las imágenes, levanta los contenedores y espera a que estén sanos (ADR 000023).
set -euo pipefail
cd "$(dirname "$0")/.."

if command -v docker >/dev/null 2>&1 && docker compose version >/dev/null 2>&1; then
    compose=(docker compose)
elif command -v docker-compose >/dev/null 2>&1; then
    compose=(docker-compose)
elif command -v podman >/dev/null 2>&1; then
    compose=(podman compose)
else
    echo "No se encontro Docker ni Podman." >&2
    exit 1
fi

"${compose[@]}" up --detach --build --wait
echo "Interfaz: https://localhost:4200"
echo "API: https://localhost:5001/swagger"
