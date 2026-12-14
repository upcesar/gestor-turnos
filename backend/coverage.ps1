#Requires -Version 7
# Ejecuta las pruebas, une la cobertura de las unitarias y las de integracion y exige el 100 % (ADR 000026).
# Es la version para PowerShell de coverage.sh: un cambio en las opciones se hace en los dos (ADR 000027).
# Con -tipoPruebas se ejecuta un solo tipo: informa su cobertura, pero el umbral solo se exige con los dos.
param(
    # En blanco, las unitarias y las de integracion
    [ValidateSet('UnitTest', 'IntegrationTest', '')]
    [string]$tipoPruebas = ''
)

$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    $informes = 'TestResults/coverage'
    if (Test-Path $informes) { Remove-Item $informes -Recurse -Force }

    # coverlet resuelve las rutas desde la carpeta de cada proyecto de pruebas
    $comunes = @(
        '-p:CollectCoverage=true'
        '-p:Include=[GestionTurnos]*'
        '-p:ExcludeByFile=**/Migrations/*.cs%2c**/obj/**/*.cs'
        '-p:ExcludeByAttribute=GeneratedCodeAttribute'
    )

    $unitarias = $tipoPruebas -ne 'IntegrationTest'
    $integracion = $tipoPruebas -ne 'UnitTest'

    # Las unitarias van primero: solas no llegan al umbral, que se exige al unir las de integracion
    if ($unitarias) {
        dotnet test GestionTurnos.UnitTest @comunes "-p:CoverletOutput=../$informes/unit.json"
        if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
    }

    if ($integracion) {
        $salida = @(
            "-p:CoverletOutput=../$informes/"
            '-p:CoverletOutputFormat=json%2ccobertura'
        )
        if ($unitarias) {
            $salida += @(
                "-p:MergeWith=../$informes/unit.json"
                '-p:Threshold=100'
                '-p:ThresholdType=line%2cbranch'
                '-p:ThresholdStat=total'
            )
        }
        dotnet test GestionTurnos.IntegrationTest @comunes @salida
        if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
    }

    if ($tipoPruebas) { Write-Host "Solo $($tipoPruebas): no se ha exigido el umbral de cobertura." }
}
finally {
    Pop-Location
}
