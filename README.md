# Gestor de turnos de trabajo

Aplicación para gestionar los turnos de colaboradores de distintos países: API REST en .NET 9 e
interfaz en Angular.

## Estado

Primera iteración: estructura de la aplicación. La API gestiona el alta, la consulta, la modificación y
la baja de colaboradores; la interfaz Angular solo muestra un saludo. Los turnos todavía no están.

## Cómo ejecutarlo

Hace falta el SDK de .NET 9, Node (probado con 26.12.1) y un motor de contenedores con Compose. Los
comandos se ejecutan desde la raíz del repositorio.

```bash
docker-compose up -d                          # PostgreSQL en 127.0.0.1:5432
dotnet run --project backend/GestionTurnos    # API: http://localhost:5208/swagger
cd frontend && npm ci && npm start            # interfaz: http://localhost:4200
```

La API aplica las migraciones al arrancar. `docker-compose` solo levanta la base de datos; la API y la
interfaz se ejecutan fuera de contenedores.

La contraseña por defecto (`gestor_dev`) es solo para desarrollo local. Para cambiarla, copia
`.env.example` a `.env`, edita `POSTGRES_PASSWORD` y define la variable `ConnectionStrings__GestionTurnos`
para la API. PostgreSQL fija la contraseña al crear el volumen.

Con Podman en WSL2 (lo usado en el desarrollo), dentro de la distribución:

```bash
systemctl --user start podman.socket
podman compose up -d
```

## Pruebas

```bash
cd backend && dotnet test GestionTurnos.slnx      # unitarias, de arquitectura y de integración
cd frontend && npx ng test --watch=false
```

Las de integración levantan su propio PostgreSQL con Testcontainers, así que necesitan el motor de
contenedores. No se han probado con Docker.

Con Podman sin privilegios en WSL2 y las pruebas lanzadas desde Windows, abre la API de Podman en otra
terminal de la distribución y ciérrala al terminar:

```bash
podman system service --time=0 tcp://127.0.0.1:2375
```

Esa API no tiene autenticación: cualquier proceso del equipo puede usarla mientras está abierta. Después,
en PowerShell:

```powershell
$env:DOCKER_HOST = "tcp://127.0.0.1:2375"
$env:TESTCONTAINERS_RYUK_DISABLED = "true"       # Ryuk no arranca en Podman sin privilegios
$env:TESTCONTAINERS_HOST_OVERRIDE = "localhost"  # los puertos publicados no responden en 127.0.0.1
dotnet test backend/GestionTurnos.slnx
```

## Estructura

| Carpeta | Contenido |
|---|---|
| `backend/GestionTurnos` | API: capas `Dominio`, `Aplicacion`, `Infra` y `WebApi` |
| `backend/GestionTurnos.UnitTest` | Reglas de dominio y dependencias entre capas |
| `backend/GestionTurnos.IntegrationTest` | API y base de datos de extremo a extremo |
| `frontend` | Interfaz Angular |

El contrato de la API está en la [especificación de separación de conceptos](docs/specs/2026.12.12-000002-separacion-conceptos.md).

## Decisiones de diseño

Cada decisión relevante tiene un [ADR](docs/adr/README.md). Las reglas de partida están en la
[constitución](docs/constitucion.md) y los términos del negocio en el [glosario](docs/glosario.md).

Decididas hasta ahora:

- Backend en un proyecto con las capas en carpetas, con controladores de Web API.
- PostgreSQL; pruebas de integración con Testcontainers.
- El email del colaborador es único, sin distinguir mayúsculas.
- El país es un código ISO de dos letras; solo se valida el formato y se guarda en mayúsculas.
- Las reglas de negocio incumplidas se devuelven con un `Result` propio, no con excepciones.

## Fuera de alcance

En esta iteración, porque solo se prepara la estructura:

- Turnos y sus reglas, y la integración con la API externa.
- Pantallas de la interfaz.
- Contenedores para la API y la interfaz.
- Paginación y autenticación.

## Cómo se trabaja

Cada iteración parte de un plan escrito y revisado ([docs/plans](docs/plans/)). Las skills del proyecto
están en [.claude/skills](.claude/skills/) y se describen en [CLAUDE.md](CLAUDE.md).

## Uso de IA

Se usa Claude Code (con las skills de superpowers y las del proyecto) para redactar especificaciones,
planes, ADR, skills y código, y para revisarlos. Este apartado se actualizará al entregar.
