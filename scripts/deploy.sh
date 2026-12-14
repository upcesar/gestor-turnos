#!/usr/bin/env bash
# Ejecuta las pruebas y, solo si pasan, reconstruye las imágenes, levanta los contenedores y espera a que
# estén sanos (ADR 000023 y 000026).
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

# Las pruebas de integración crean su PostgreSQL: con Podman necesitan saber dónde está su socket
if [[ -z "${CONTAINER_SOCKET:-}" ]] && command -v podman >/dev/null 2>&1 &&
    { ! command -v docker >/dev/null 2>&1 || docker --version | grep -qi podman; }; then
    systemctl --user start podman.socket 2>/dev/null || true
    socket="$(podman info --format '{{.Host.RemoteSocket.Path}}')"
    export CONTAINER_SOCKET="${socket#unix://}"
fi

# set -e detiene el despliegue en la primera que falle, sin tocar lo que esté en marcha
for pruebas in backend-tests frontend-tests; do
    "${compose[@]}" run --build --rm "$pruebas"
done

"${compose[@]}" up --detach --build --wait
echo "Interfaz: https://localhost:4200"
echo "API: https://localhost:5001/swagger"
