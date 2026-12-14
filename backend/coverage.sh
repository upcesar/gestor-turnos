#!/usr/bin/env bash
# Ejecuta las pruebas, une la cobertura de las unitarias y las de integración y exige el 100 % (ADR 000026).
# Uso: coverage.sh [UnitTest|IntegrationTest]. Sin argumento, los dos tipos. Cada tipo por separado exige el 100 % de lo
# que le corresponde: las unitarias, lo que se prueba sin base de datos ni HTTP; las de integración, la API y la
# persistencia.
# Es la versión para Bash de coverage.ps1: un cambio en las opciones se hace en los dos (ADR 000027).
set -euo pipefail
cd "$(dirname "$0")"

tipo_pruebas="${1:-}"
case "$tipo_pruebas" in
  "" | UnitTest | IntegrationTest) ;;
  *)
    echo "Tipo de pruebas no válido: '$tipo_pruebas'. Usa UnitTest, IntegrationTest o nada." >&2
    exit 2
    ;;
esac

informes=TestResults/coverage
rm -rf "$informes"

excluidos="**/Migrations/*.cs%2c**/obj/**/*.cs"
# Solo al medir un tipo por separado. Con las dos se mide todo: la unión cuenta lo que cada una cubre aquí
if [[ "$tipo_pruebas" == UnitTest ]]; then
  excluidos+="%2c**/Program.cs"
  excluidos+="%2c**/GestionTurnos.WebApi/*.cs"
  excluidos+="%2c**/GestionTurnos.Infra/*Repository.cs"
  excluidos+="%2c**/GestionTurnos.Infra/GestionTurnosDbContext.cs"
  excluidos+="%2c**/GestionTurnos.Infra/PostgresErrors.cs"
  excluidos+="%2c**/GestionTurnos.Infra/InfraExtensions.cs"
elif [[ "$tipo_pruebas" == IntegrationTest ]]; then
  # Reglas y formato del archivo son de las unitarias; ErrorHttp guarda un caso que no llega por HTTP
  excluidos+="%2c**/GestionTurnos.Dominio/**/*.cs"
  excluidos+="%2c**/GestionTurnos.Infra/ExcelTurno*.cs"
  excluidos+="%2c**/GestionTurnos.WebApi/ErrorHttp.cs"
fi

# coverlet resuelve las rutas desde la carpeta de cada proyecto de pruebas
comunes=(
  -p:CollectCoverage=true
  "-p:Include=[GestionTurnos]*"
  "-p:ExcludeByFile=$excluidos"
  -p:ExcludeByAttribute=GeneratedCodeAttribute
)
umbral=(
  -p:Threshold=100
  "-p:ThresholdType=line%2cbranch"
  -p:ThresholdStat=total
)

# Las unitarias van primero: solas no llegan al umbral, que se exige al unir las de integración
if [[ "$tipo_pruebas" != IntegrationTest ]]; then
  opciones=("${comunes[@]}" "-p:CoverletOutput=../$informes/unit.json")
  [[ "$tipo_pruebas" != UnitTest ]] || opciones+=("${umbral[@]}")
  dotnet test GestionTurnos.UnitTest "${opciones[@]}"
fi

if [[ "$tipo_pruebas" != UnitTest ]]; then
  opciones=(
    "${comunes[@]}"
    "-p:CoverletOutput=../$informes/"
    "-p:CoverletOutputFormat=json%2ccobertura"
    "${umbral[@]}"
  )
  [[ -n "$tipo_pruebas" ]] || opciones+=("-p:MergeWith=../$informes/unit.json")
  dotnet test GestionTurnos.IntegrationTest "${opciones[@]}"
fi
