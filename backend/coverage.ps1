#Requires -Version 7
# Ejecuta las pruebas, une la cobertura de las unitarias y las de integracion y exige el 100 % (ADR 000026).
# Es la version para PowerShell de coverage.sh: un cambio en las opciones se hace en los dos (ADR 000027).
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

    # Las unitarias van primero: solas no llegan al umbral, que se exige al unir las de integracion
    dotnet test GestionTurnos.UnitTest @comunes "-p:CoverletOutput=../$informes/unit.json"
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

    dotnet test GestionTurnos.IntegrationTest @comunes `
        "-p:MergeWith=../$informes/unit.json" `
        "-p:CoverletOutput=../$informes/" `
        '-p:CoverletOutputFormat=json%2ccobertura' `
        '-p:Threshold=100' `
        '-p:ThresholdType=line%2cbranch' `
        '-p:ThresholdStat=total'
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
}
finally {
    Pop-Location
}
