FROM mcr.microsoft.com/dotnet/sdk:9.0 AS restore
WORKDIR /src
# Primero los proyectos, para no restaurar paquetes en cada cambio de código
COPY Directory.Build.props GestionTurnos.slnx ./
COPY GestionTurnos/GestionTurnos.csproj GestionTurnos/
COPY GestionTurnos.UnitTest/GestionTurnos.UnitTest.csproj GestionTurnos.UnitTest/
COPY GestionTurnos.IntegrationTest/GestionTurnos.IntegrationTest.csproj GestionTurnos.IntegrationTest/
RUN dotnet restore GestionTurnos.slnx
COPY . .

FROM restore AS test
# Ejecuta las pruebas y exige la cobertura (ADR 000026)
ENTRYPOINT ["bash", "coverage.sh"]

FROM restore AS publish
RUN dotnet publish GestionTurnos -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:9.0
# curl sirve para la comprobación de salud
RUN apt-get update && apt-get install -y --no-install-recommends curl && rm -rf /var/lib/apt/lists/*
WORKDIR /app
COPY --from=publish /app .
USER $APP_UID
ENTRYPOINT ["dotnet", "GestionTurnos.dll"]
