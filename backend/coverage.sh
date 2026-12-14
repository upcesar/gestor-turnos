#!/usr/bin/env bash
# Ejecuta las pruebas y exige el 100 % de cobertura a cada tipo sobre lo que le corresponde (ADR 000026).
# Uso: coverage.sh [UnitTest|IntegrationTest]. Sin argumento ejecuta los dos, y entre ambos miden todo el código.
# Las unitarias responden de lo que se prueba sin base de datos ni HTTP; las de integración, de la API y la
# persistencia. Es la versión para Bash de coverage.ps1: un cambio en las opciones se hace en los dos (ADR 000027).
set -euo pipefail
cd "$(dirname "$0")"

case "${1:-}" in
  "") tipos=(UnitTest IntegrationTest) ;;
  UnitTest | IntegrationTest) tipos=("$1") ;;
  *)
    echo "Tipo de pruebas no válido: '$1'. Usa UnitTest, IntegrationTest o nada." >&2
    exit 2
    ;;
esac

informes=TestResults/coverage
rm -rf "$informes"

# Lo que cada tipo deja fuera, un patrón por línea. Ningún archivo puede estar en las dos listas: quedaría sin medir
fuera() {
  case "$1" in
    # Necesitan HTTP o PostgreSQL, o solo registran dependencias
    UnitTest)
      printf '%s\n' \
        "**/Program.cs" \
        "**/GestionTurnos.WebApi/*Controller.cs" \
        "**/GestionTurnos.WebApi/*Contratos.cs" \
        "**/GestionTurnos.Infra/Repositories/*.cs" \
        "**/GestionTurnos.Infra/GestionTurnosDbContext.cs" \
        "**/GestionTurnos.Infra/PostgresErrors.cs" \
        "**/GestionTurnos.Infra/InfraExtensions.cs"
      ;;
    # Reglas y formato del archivo; ErrorHttp guarda un caso que no llega por HTTP
    IntegrationTest)
      printf '%s\n' \
        "**/GestionTurnos.Dominio/**/*.cs" \
        "**/GestionTurnos.Infra/Files/Excel/ExcelTurno*.cs" \
        "**/GestionTurnos.WebApi/ErrorHttp.cs"
      ;;
  esac
}

for tipo in "${tipos[@]}"; do
  excluidos="**/Migrations/*.cs%2c**/obj/**/*.cs"
  while read -r patron; do
    excluidos+="%2c$patron"
  done < <(fuera "$tipo")

  # coverlet resuelve las rutas desde la carpeta de cada proyecto de pruebas
  dotnet test "GestionTurnos.$tipo" \
    -p:CollectCoverage=true \
    "-p:Include=[GestionTurnos]*" \
    "-p:ExcludeByFile=$excluidos" \
    -p:ExcludeByAttribute=GeneratedCodeAttribute \
    "-p:CoverletOutput=../$informes/$tipo" \
    "-p:CoverletOutputFormat=json%2ccobertura" \
    -p:Threshold=100 \
    "-p:ThresholdType=line%2cbranch" \
    -p:ThresholdStat=total
done
