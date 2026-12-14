#Requires -Version 7
# Ejecuta las pruebas, une la cobertura de las unitarias y las de integracion y exige el 100 % (ADR 000026).
# Es la version para PowerShell de coverage.sh: un cambio en las opciones se hace en los dos (ADR 000027).
# Con -TipoPruebas se ejecuta un solo tipo. Cada uno exige el 100 % de lo que le
# corresponde: las unitarias, lo que se prueba sin base de datos ni HTTP; las de integracion, la API y la persistencia.
param(
    # En blanco, las unitarias y las de integracion
    [ValidateSet('UnitTest', 'IntegrationTest', '')]
    [string]$TipoPruebas = ''
)

$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    $informes = 'TestResults/coverage'
    if (Test-Path $informes) { Remove-Item $informes -Recurse -Force }

    $excluidos = @('**/Migrations/*.cs', '**/obj/**/*.cs')
    # Solo al medir un tipo por separado. Con las dos se mide todo: la union cuenta lo que cada una cubre aqui
    if ($TipoPruebas -eq 'UnitTest') {
        $excluidos += @(
            '**/Program.cs'
            '**/GestionTurnos.WebApi/*.cs'
            '**/GestionTurnos.Infra/*Repository.cs'
            '**/GestionTurnos.Infra/GestionTurnosDbContext.cs'
            '**/GestionTurnos.Infra/PostgresErrors.cs'
            '**/GestionTurnos.Infra/InfraExtensions.cs'
        )
    }
    elseif ($TipoPruebas -eq 'IntegrationTest') {
        # Reglas y formato del archivo son de las unitarias; ErrorHttp guarda un caso que no llega por HTTP
        $excluidos += @(
            '**/GestionTurnos.Dominio/**/*.cs'
            '**/GestionTurnos.Infra/ExcelTurno*.cs'
            '**/GestionTurnos.WebApi/ErrorHttp.cs'
        )
    }

    # coverlet resuelve las rutas desde la carpeta de cada proyecto de pruebas
    $comunes = @(
        '-p:CollectCoverage=true'
        '-p:Include=[GestionTurnos]*'
        "-p:ExcludeByFile=$($excluidos -join '%2c')"
        '-p:ExcludeByAttribute=GeneratedCodeAttribute'
    )

    $unitarias = $TipoPruebas -ne 'IntegrationTest'
    $integracion = $TipoPruebas -ne 'UnitTest'
    $umbral = @(
        '-p:Threshold=100'
        '-p:ThresholdType=line%2cbranch'
        '-p:ThresholdStat=total'
    )

    # Las unitarias van primero: solas no llegan al umbral, que se exige al unir las de integracion
    if ($unitarias) {
        $exigido = if ($integracion) { @() } else { $umbral }
        dotnet test GestionTurnos.UnitTest @comunes "-p:CoverletOutput=../$informes/unit.json" @exigido
        if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
    }

    if ($integracion) {
        $salida = @(
            "-p:CoverletOutput=../$informes/"
            '-p:CoverletOutputFormat=json%2ccobertura'
        ) + $umbral
        if ($unitarias) {
            $salida += "-p:MergeWith=../$informes/unit.json"
        }
        dotnet test GestionTurnos.IntegrationTest @comunes @salida
        if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
    }
}
finally {
    Pop-Location
}
