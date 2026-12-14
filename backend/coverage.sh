#!/usr/bin/env bash
# Ejecuta las pruebas, une la cobertura de las unitarias y las de integración y exige el 100 % (ADR 000026).
set -euo pipefail
cd "$(dirname "$0")"

informes=TestResults/coverage
rm -rf "$informes"

# coverlet resuelve las rutas desde la carpeta de cada proyecto de pruebas
comunes=(
  -p:CollectCoverage=true
  "-p:Include=[GestionTurnos]*"
  "-p:ExcludeByFile=**/Migrations/*.cs%2c**/obj/**/*.cs"
  -p:ExcludeByAttribute=GeneratedCodeAttribute
)

# Las unitarias van primero: solas no llegan al umbral, que se exige al unir las de integración
dotnet test GestionTurnos.UnitTest "${comunes[@]}" \
  "-p:CoverletOutput=../$informes/unit.json"

dotnet test GestionTurnos.IntegrationTest "${comunes[@]}" \
  "-p:MergeWith=../$informes/unit.json" \
  "-p:CoverletOutput=../$informes/" \
  "-p:CoverletOutputFormat=json%2ccobertura" \
  -p:Threshold=100 \
  "-p:ThresholdType=line%2cbranch" \
  -p:ThresholdStat=total
