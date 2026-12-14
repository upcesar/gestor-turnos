#Requires -Version 7
# Ejecuta las pruebas y exige el 100 % de cobertura a cada tipo sobre lo que le corresponde (ADR 000026).
# Sin -TipoPruebas ejecuta los dos, y entre ambos miden todo el codigo. Las unitarias responden de lo que se prueba
# sin base de datos ni HTTP; las de integracion, de la API y la persistencia.
# Es la version para PowerShell de coverage.sh: un cambio en las opciones se hace en los dos (ADR 000027).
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

    # Lo que cada tipo deja fuera. Ningun archivo puede estar en las dos listas: quedaria sin medir
    $fuera = @{
        # Necesitan HTTP o PostgreSQL, o solo registran dependencias
        UnitTest        = @(
            '**/Program.cs'
            '**/GestionTurnos.WebApi/*Controller.cs'
            '**/GestionTurnos.WebApi/*Contratos.cs'
            '**/GestionTurnos.Infra/Repositories/*.cs'
            '**/GestionTurnos.Infra/GestionTurnosDbContext.cs'
            '**/GestionTurnos.Infra/PostgresErrors.cs'
            '**/GestionTurnos.Infra/InfraExtensions.cs'
        )
        # Reglas y formato del archivo; ErrorHttp guarda un caso que no llega por HTTP
        IntegrationTest = @(
            '**/GestionTurnos.Dominio/**/*.cs'
            '**/GestionTurnos.Infra/Files/Excel/ExcelTurno*.cs'
            '**/GestionTurnos.WebApi/ErrorHttp.cs'
        )
    }

    $tipos = if ($TipoPruebas) { @($TipoPruebas) } else { 'UnitTest', 'IntegrationTest' }
    foreach ($tipo in $tipos) {
        $excluidos = @('**/Migrations/*.cs', '**/obj/**/*.cs') + $fuera[$tipo]

        # coverlet resuelve las rutas desde la carpeta de cada proyecto de pruebas
        dotnet test "GestionTurnos.$tipo" `
            '-p:CollectCoverage=true' `
            '-p:Include=[GestionTurnos]*' `
            "-p:ExcludeByFile=$($excluidos -join '%2c')" `
            '-p:ExcludeByAttribute=GeneratedCodeAttribute' `
            "-p:CoverletOutput=../$informes/$tipo" `
            '-p:CoverletOutputFormat=json%2ccobertura' `
            '-p:Threshold=100' `
            '-p:ThresholdType=line%2cbranch' `
            '-p:ThresholdStat=total'
        if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
    }
}
finally {
    Pop-Location
}
