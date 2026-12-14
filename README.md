# Gestor de turnos de trabajo

Aplicación para gestionar los turnos de colaboradores de distintos países: API REST en .NET 9 e
interfaz en Angular.

## Estado

La API gestiona el alta, la consulta, la modificación y la baja de colaboradores y de turnos, sin admitir
turnos solapados de un mismo colaborador, la importación y exportación de turnos en Excel y la señal de
festivo en el listado. La interfaz Angular permite administrar los turnos.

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

## Importación desde Excel

`POST /api/turnos/importacion` recibe un `.xlsx` en el campo `archivo` y devuelve las filas importadas y las
fallidas con su motivo. Se lee la primera hoja y su primera fila debe tener estas columnas, en cualquier
orden:

| Email | Fecha | HoraInicio | HoraFin |
|---|---|---|---|
| ana@ejemplo.com | 2026-12-15 | 22:00 | 06:00 |

La fecha y las horas pueden ser celdas de fecha u hora de Excel, o texto: `aaaa-MM-dd` o `dd/MM/aaaa` para
la fecha y `HH:mm` para las horas. El colaborador debe existir. Se admiten hasta 10 000 filas y 2 MB.

## Exportación a Excel

`GET /api/turnos/exportacion?desde=2026-12-01&hasta=2026-12-31` descarga un `.xlsx` con las columnas de la
importación, ordenado por inicio. Las dos fechas son obligatorias e inclusivas. Una exportación de más de
10 000 filas no se puede volver a importar de una vez: hay que exportar rangos menores.

## Interfaz

Con la API en marcha, `npm start` (desde `frontend/`) abre la interfaz en `http://localhost:4200` y redirige
`/api` a `http://localhost:5208` (`proxy.conf.json`). Es una sola pantalla: alta y edición de turnos,
listado con la señal de festivo («Festivo», «No» o «Sin datos»), borrado con confirmación, importación y
exportación.

Los colaboradores se crean en Swagger (`POST /api/colaboradores`). Sin ninguno, el formulario muestra
«No existen colaboradores».

## Festivos

`GET /api/turnos` añade a cada turno `coincideConFestivo`: `true`, `false` o `null` si no se sabe. Los
festivos salen de [Nager.Date](https://nagerholidays.com/api) y se guardan 24 horas en memoria.

La sección `Festivos` de `appsettings.json` se puede cambiar con variables de entorno. Un valor no válido
impide arrancar.

| Variable de entorno | Valor por defecto | Qué es |
|---|---|---|
| `Festivos__BaseUrl` | `https://nagerholidays.com/api/v4/` | Dirección de la API |
| `Festivos__TiempoLimiteSegundos` | 3 | Límite de cada intento |
| `Festivos__IntentosAntesDeAbrir` | 3 | Intentos por consulta y fallos que abren el circuito (mínimo 2) |
| `Festivos__SegundosAbierto` | 30 | Tiempo con el circuito abierto |

`GET /health` responde `Healthy`, `Degraded` (200) si el circuito de festivos está abierto, o `Unhealthy`
(503) si PostgreSQL no responde.

## Pruebas

```bash
cd backend && dotnet test GestionTurnos.slnx      # unitarias, de arquitectura y de integración
cd frontend && npx ng test --watch=false
```

Las de integración levantan su propio PostgreSQL con Testcontainers, así que necesitan el motor de
contenedores. No se han probado con Docker. Ninguna prueba llama a la API de festivos real.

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

El contrato de la API se publica en Swagger UI (`/swagger`). El diseño está en la
[especificación de separación de conceptos](docs/specs/2026.12.12-000002-separacion-conceptos.md) y en el
[plan de la API de turnos](docs/plans/2026.12.13-000004-api-turnos.md).

## Decisiones de diseño

Cada decisión relevante tiene un [ADR](docs/adr/README.md). Las reglas de partida están en la
[constitución](docs/constitucion.md) y los términos del negocio en el [glosario](docs/glosario.md).

Decididas hasta ahora:

- Backend en un proyecto con las capas en carpetas, con controladores de Web API.
- PostgreSQL; pruebas de integración con Testcontainers.
- El email del colaborador es único, sin distinguir mayúsculas.
- El país es un código ISO de dos letras; solo se valida el formato y se guarda en mayúsculas.
- Las reglas de negocio incumplidas se devuelven con un `Result` propio, no con excepciones.

Sobre los turnos:

- Un turno puede cruzar la medianoche: si la hora de fin es anterior a la de inicio, termina al día siguiente.
- Fecha y horas son locales del colaborador, sin zona horaria.
- Dos turnos contiguos no se solapan y quedan separados; para ampliar uno se modifica.
- Una restricción en PostgreSQL impide los solapes también con peticiones simultáneas.
- No se puede borrar un colaborador con turnos (409).
- Un turno puede reasignarse a otro colaborador. Si el colaborador indicado no existe, la respuesta es 400,
  como el resto de validaciones de los datos enviados.

Sobre la importación desde Excel:

- Es parcial: las filas válidas se guardan y el informe explica las fallidas.
- Las filas se procesan en orden; si dos se solapan, entra la primera.
- Un email que no es de ningún colaborador hace fallar la fila; no se crean colaboradores.
- La fecha admite celdas de Excel o texto `aaaa-MM-dd` y `dd/MM/aaaa`.
- Como máximo 10 000 filas y 2 MB, para que se pueda importar lo que se exporta.
- Se lee con ClosedXML.

Sobre la exportación a Excel:

- Las fechas `desde` y `hasta` son obligatorias e inclusivas.
- Entra todo turno que ocupe alguna hora del rango, también el de noche que empieza el día anterior.
- Las columnas son las de la importación: `Email`, `Fecha`, `HoraInicio` y `HoraFin`.
- El rango no tiene tamaño máximo.

Sobre las capas:

- Las interfaces de frontera las define el dominio; `Infra` las implementa y solo depende de él.
- `Aplicacion` depende solo del dominio y `WebApi` de `Aplicacion`. Solo `Program`, la raíz de composición,
  conoce `Infra`.

Sobre los festivos:

- Un turno coincide si ocupa alguna hora de un festivo, también el de noche que empieza la víspera.
- Solo cuentan los festivos nacionales de tipo `Public` del país del colaborador.
- El listado indica sí o no. Si Nager.Date falla o no conoce el país, responde igual e indica que no se sabe.
- Las llamadas a Nager.Date usan Polly: reintentos y un cortacircuitos configurables.
- `/health` informa la caída de Nager.Date como `Degraded`, sin marcar la API como caída.
- Los términos de Nager.Date permiten uso privado o sin ánimo de lucro; el comercial exige patrocinio.

Sobre la interfaz:

- Una sola pantalla, sin rutas. Los componentes presentan, los servicios acceden a la API y los modelos
  expresan el dominio.
- El listado no se filtra: el rango de fechas solo sirve para exportar.

### Ambigüedades por confirmar

- ¿Hace falta un endpoint para borrar de una vez los turnos de un colaborador? Hoy habría que borrarlos uno
  a uno antes de darlo de baja. No se construye mientras no se confirme.

## Fuera de alcance

Todavía sin construir:

- Pantallas de colaboradores, y filtros o paginación en la interfaz.
- Filtros del listado de turnos, zonas horarias, duración máxima y descansos entre turnos.
- Contenedores para la API y la interfaz.
- Paginación y autenticación.

## Cómo se trabaja

Cada iteración parte de un plan escrito y revisado ([docs/plans](docs/plans/)). Las skills del proyecto
están en [.claude/skills](.claude/skills/) y se describen en [CLAUDE.md](CLAUDE.md).

## Uso de IA

Se usa Claude Code (con las skills de superpowers y las del proyecto) para redactar especificaciones,
planes, ADR, skills y código, y para revisarlos. Este apartado se actualizará al entregar.
