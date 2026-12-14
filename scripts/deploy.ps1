# Ejecuta las pruebas y, solo si pasan, reconstruye las imagenes, levanta los contenedores y espera a que
# esten sanos (ADR 000023 y 000026). Usa Docker o Podman de Windows y, si no hay ninguno, Podman en WSL.
param(
    # Distribucion de WSL con Podman; por defecto, la predeterminada
    [string]$Distro
)

$ErrorActionPreference = 'Stop'
$raiz = Split-Path $PSScriptRoot -Parent
Set-Location $raiz

$motor = 'docker', 'podman' | Where-Object { Get-Command $_ -ErrorAction SilentlyContinue } | Select-Object -First 1

if (-not $motor) {
    if (-not (Get-Command wsl -ErrorAction SilentlyContinue)) {
        Write-Error 'No se encontro Docker, Podman ni WSL.'
    }
    # En WSL hace lo mismo el script de Bash
    $wsl = if ($Distro) { '--distribution', $Distro } else { @() }
    wsl @wsl --cd $raiz -- bash scripts/deploy.sh
    exit $LASTEXITCODE
}

# Las pruebas de integracion crean su PostgreSQL: con Podman necesitan saber donde esta su socket
$esPodman = $motor -eq 'podman' -or (& $motor --version) -match 'podman'
if ($esPodman -and -not $env:CONTAINER_SOCKET) {
    $env:CONTAINER_SOCKET = (podman info --format '{{.Host.RemoteSocket.Path}}') -replace '^unix://', ''
}

# La primera que falle detiene el despliegue, sin tocar lo que este en marcha
foreach ($pruebas in 'backend-tests', 'frontend-tests') {
    & $motor compose run --build --rm $pruebas
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
}

& $motor compose up --detach --build --wait
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
Write-Host 'Interfaz: https://localhost:4200'
Write-Host 'API: https://localhost:5001/swagger'
