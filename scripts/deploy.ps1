# Reconstruye las imagenes, levanta los contenedores y espera a que esten sanos (ADR 000023).
# Usa Docker o Podman de Windows y, si no hay ninguno, Podman en WSL.
param(
    # Distribucion de WSL con Podman; por defecto, la predeterminada
    [string]$Distro
)

$ErrorActionPreference = 'Stop'
$raiz = Split-Path $PSScriptRoot -Parent
$argumentos = 'up', '--detach', '--build', '--wait'
Set-Location $raiz

if (Get-Command docker -ErrorAction SilentlyContinue) {
    docker compose @argumentos
}
elseif (Get-Command podman -ErrorAction SilentlyContinue) {
    podman compose @argumentos
}
elseif (Get-Command wsl -ErrorAction SilentlyContinue) {
    $wsl = if ($Distro) { '--distribution', $Distro } else { @() }
    $orden = "systemctl --user start podman.socket && podman compose $($argumentos -join ' ')"
    wsl @wsl --cd $raiz -- sh -c $orden
}
else {
    Write-Error 'No se encontro Docker, Podman ni WSL.'
}

if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
Write-Host 'Interfaz: https://localhost:4200'
Write-Host 'API: https://localhost:5001/swagger'
