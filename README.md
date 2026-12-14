# Gestor de turnos de trabajo

Aplicación para gestionar los turnos de colaboradores de distintos países: API REST en .NET 9 e
interfaz en Angular.

## Estado

La API gestiona el alta, la consulta, la modificación y la baja de colaboradores y de turnos, sin admitir
turnos solapados de un mismo colaborador, la importación y exportación de turnos en Excel y la señal de
festivo en el listado. La interfaz Angular permite administrar los turnos. Todo se levanta por HTTPS con un
único comando.

## Cómo ejecutarlo

Solo hace falta un motor de contenedores con Compose. Desde la raíz del repositorio:

```bash
docker compose up
```

Es el equivalente actual del `docker-compose up` del enunciado: desde Compose v2 el comando se escribe con
espacio. El archivo sigue siendo `docker-compose.yml`.

| Qué | Dirección |
|---|---|
| Interfaz (`http://localhost:4200` redirige a HTTPS) | `https://localhost:4200` |
| API y Swagger | `https://localhost:5001/swagger` |
| API sin cifrar, solo redirige a HTTPS | `http://localhost:5000` |
| PostgreSQL | `127.0.0.1:5432` |

La API aplica las migraciones al arrancar. La primera vez se construyen las imágenes; después de cambiar
código hay que desplegar de nuevo.

Con Podman en WSL2 (lo usado en el desarrollo), dentro de la distribución:

```bash
systemctl --user start podman.socket
podman compose up
```

`podman compose` delega en `docker compose`. El arranque se ha probado también con Docker Engine 29.1.3 en
WSL2, con `docker compose up`. No se ha probado con `podman-compose`.

### Certificado

El servicio `certs` crea en `certs/` un certificado autofirmado para `localhost` si no existe. La carpeta no
se versiona porque contiene la clave privada. El navegador avisa hasta que se confía en él. Para confiar en
él y para quitarlo después:

```powershell
# Windows
Import-Certificate -FilePath certs\localhost.crt -CertStoreLocation Cert:\CurrentUser\Root
Remove-Item "Cert:\CurrentUser\Root\$((Get-PfxCertificate certs\localhost.crt).Thumbprint)"
```

```bash
# macOS
security add-trusted-cert -r trustRoot -k ~/Library/Keychains/login.keychain-db certs/localhost.crt
security remove-trusted-cert certs/localhost.crt

# Debian y Ubuntu
sudo cp certs/localhost.crt /usr/local/share/ca-certificates/gestor-turnos.crt && sudo update-ca-certificates
sudo rm /usr/local/share/ca-certificates/gestor-turnos.crt && sudo update-ca-certificates --fresh
```

Después de confiar en él, reinicia el navegador por completo, por ejemplo con `edge://restart` o
`chrome://restart`. Cerrar solo la ventana puede no bastar. El certificado se añade en el sistema donde está
el navegador: con la aplicación en WSL y el navegador en Windows, usa los comandos de Windows. Los de Linux
ejecutados en WSL solo afectan a WSL.

En Edge sobre Windows se ha comprobado el comando para confiar; los de quitarlo, macOS y Linux no se han
probado. Firefox, y algunos navegadores en Linux, usan su propio almacén. El
certificado caduca a los 825 días: borra `certs/` y vuelve a levantar.

### Credenciales

La contraseña de PostgreSQL por defecto es `gestor_dev` y es solo para desarrollo. Para usar otra, copia
`.env.example` a `.env` y cambia `POSTGRES_PASSWORD`; Compose la aplica a la base de datos y a la API. Git
ignora `.env`. Tiene tres límites:

- `dotnet run` no lee `.env`: define además `ConnectionStrings__GestionTurnos`.
- PostgreSQL fija la contraseña al crear el volumen. Si la cambias después, la API no conecta. Cámbiala
  también en la base de datos o borra el volumen, que elimina los datos:

  ```bash
  docker compose exec db psql -U gestor -d gestion_turnos -c "ALTER USER gestor PASSWORD 'la-nueva'"
  docker compose down --volumes
  ```

- No uses `;`: rompe la cadena de conexión.

## Desplegar una versión nueva

```powershell
pwsh scripts/deploy.ps1        # Windows
```

```bash
./scripts/deploy.sh            # Linux y macOS
```

Primero ejecutan las pruebas en contenedores y, si alguna falla o la cobertura no llega al 100 %, terminan
con error sin tocar lo que esté en marcha. No hay opción para saltarlas. Después reconstruyen las imágenes,
levantan los contenedores y terminan con error si alguno no queda sano. Con Podman indican a las pruebas su
socket si `CONTAINER_SOCKET` no está definida. `docker compose up` no ejecuta pruebas.

`deploy.ps1` usa Docker o Podman de Windows y, si no hay ninguno, Podman en WSL; con `-Distro` se elige la
distribución. `deploy.sh` se ha probado en WSL, no en macOS.

## Probar cada aplicación por separado

### En su contenedor

```bash
docker compose up api                      # API, base de datos y certificado
docker compose up certs                    # una vez, si no existe el certificado
docker compose up --no-deps web            # solo la interfaz; sin API muestra el error de carga
```

La interfaz llama a la API de `API_URL`, por defecto `https://api:5001`. Para apuntarla a otra que ya esté en
marcha, define la variable con su IP o con un nombre que resuelva la red de contenedores; `localhost` se
refiere al propio contenedor.

### Fuera de contenedores

Hacen falta el SDK de .NET 9 y Node (probado con 26.12.1).

```bash
docker compose up -d db certs                 # base de datos y certificado
dotnet run --project backend/GestionTurnos    # API: https://localhost:5001/swagger
cd frontend && npm ci && npm start            # interfaz: https://localhost:4200
```

`npm start` redirige `/api` a `https://localhost:5001` (`proxy.conf.json`). Usan los mismos puertos que los
contenedores `api` y `web`, así que no pueden estar en marcha a la vez.

### Pruebas automatizadas en contenedores

```bash
docker compose run --build --rm frontend-tests
docker compose run --build --rm backend-tests
```

Los dos miden la cobertura y terminan con error si no llega al 100 %. Las de integración crean su PostgreSQL
con Testcontainers, así que `backend-tests` recibe el socket del motor.
Ese contenedor puede controlar todos los contenedores del equipo mientras se ejecuta. Con Podman sin
privilegios hay que indicar su socket:

```bash
CONTAINER_SOCKET=$XDG_RUNTIME_DIR/podman/podman.sock podman compose run --build --rm backend-tests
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

La interfaz, en `https://localhost:4200`, es una sola pantalla: alta y edición de turnos, listado con la señal
de festivo («Festivo», «No» o «Sin datos»), borrado con confirmación, importación y exportación.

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

Con el SDK y Node instalados. Sin ellos, ver las pruebas en contenedores.

```powershell
# Windows, con PowerShell 7
pwsh backend/coverage.ps1                        # unitarias, de arquitectura y de integración
pwsh backend/coverage.ps1 -tipoPruebas UnitTest  # solo unitarias y de arquitectura, sin contenedores
pwsh backend/coverage.ps1 -tipoPruebas IntegrationTest
```

```bash
# Linux y macOS
bash backend/coverage.sh
bash backend/coverage.sh UnitTest                # los mismos tipos que coverage.ps1
bash backend/coverage.sh IntegrationTest
```

Cada tipo exige el 100 % de lo que le corresponde. Sin tipo se ejecutan los dos, cada uno con su umbral, y entre
ambos miden todo el código salvo las migraciones y el generado.

| Tipo | Qué deja fuera, además de lo anterior | Por qué |
|---|---|---|
| `UnitTest` | Controladores, contratos, `Program`, los repositorios, `GestionTurnosDbContext`, `PostgresErrors` e `InfraExtensions` | Necesitan HTTP o PostgreSQL, o solo registran dependencias |
| `IntegrationTest` | `Dominio`, `ExcelTurnoReader`, `ExcelTurnoWriter` y `ErrorHttp` | Reglas y formato del archivo son de las unitarias; `ErrorHttp` guarda un caso que no llega por HTTP |

```bash
cd frontend && npx ng test --watch=false         # en cualquier sistema
```

`dotnet test` sigue sirviendo para probar la API sin medir.

Las de integración levantan su propio PostgreSQL con Testcontainers, así que necesitan el motor de
contenedores. Se han ejecutado con Podman y, dentro de `backend-tests`, también con Docker. Ninguna prueba llama
a la API de festivos real.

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
pwsh backend/coverage.ps1
```

### Cobertura

Se exige el 100 % de líneas y ramas, y en la interfaz también de funciones y sentencias
([ADR 000026](docs/adr/2026.12.14-000026-cobertura-exigida.md)). La cifra no mide la calidad de las pruebas:
cada una comprueba un comportamiento y lo nombra.

- **API:** `coverage.ps1` y `coverage.sh` miden con `coverlet.msbuild` y dejan un informe por tipo en
  `backend/TestResults/coverage`.
- **Interfaz:** `ng test` mide todos los `.ts` de `src`, tengan pruebas o no. Excluye `main.ts` y las
  propias pruebas (`angular.json`).

## Estructura

| Carpeta | Contenido |
|---|---|
| `backend/GestionTurnos` | API: capas `Dominio`, `Aplicacion`, `Infra` y `WebApi`. `Dominio` se divide en `Entities`, `ValueObjects`, `Errors` e `Interfaces`. `Infra` se divide en `Repositories` (base de datos), `Apis` (API externas) y `Files/Excel` (archivos Excel) |
| `backend/GestionTurnos.UnitTest` | Reglas de dominio y dependencias entre capas |
| `backend/GestionTurnos.IntegrationTest` | API y base de datos de extremo a extremo |
| `frontend` | Interfaz Angular |
| `scripts` | Despliegue y generación de PDF |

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
- El nombre del colaborador admite hasta 100 caracteres y el email hasta 254; el límite se comprueba en el dominio.
- El país es un código ISO de dos letras; solo se valida el formato y se guarda en mayúsculas.
- Las reglas de negocio incumplidas se devuelven con un `Result` propio, no con excepciones.
- Un dato que la API no puede leer, como una fecha mal formada, se explica en español nombrando el campo.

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

Sobre los contenedores:

- HTTPS con un certificado autofirmado que genera Compose; `http://localhost:5000` y
  `http://localhost:4200` redirigen a HTTPS.
- nginx sirve la interfaz y reenvía `/api` a la API, sin CORS. La interfaz arranca cuando la API está sana.
- El despliegue es local, con un script de PowerShell y otro de Bash.
- Las pruebas también se ejecutan en contenedores; las de integración con el socket del motor.
- Contraseña de desarrollo por defecto y `.env` opcional.

Sobre la cobertura:

- Se exige el 100 % al compilar y al desplegar, sin opción para saltarlo.
- Hay un script por sistema: `coverage.ps1` en Windows y `coverage.sh` en Linux, macOS y el contenedor.

## Fuera de alcance

El enunciado pide un alcance recortado y explicado. Se dejó fuera lo que ningún requisito pide.

| Qué | Por qué |
|---|---|
| Pantallas de colaboradores | La interfaz pedida es la de turnos; los colaboradores se gestionan por la API, en Swagger |
| Filtros y paginación, en la interfaz y en el listado de la API | No se piden; el único filtro pedido es el rango de la exportación |
| Borrar de una vez los turnos de un colaborador | No se pide. Para darlo de baja hay que borrarlos uno a uno, a propósito, para no perder turnos por error |
| Zonas horarias | La fecha y las horas son locales del colaborador, que es como se planifica un turno |
| Duración máxima y descanso entre turnos | Son reglas laborales que dependen de cada país y el enunciado solo pide evitar solapes |
| Autenticación | No se pide y la aplicación se publica solo en el propio equipo |
| Despliegue en un servidor, certificados de una autoridad, registro de imágenes e integración continua | El enunciado pide levantar en local con un único comando |

## Cómo se trabaja

Cada iteración parte de un plan escrito y revisado ([docs/plans](docs/plans/)). Las skills del proyecto
están en [.claude/skills](.claude/skills/) y se describen en [CLAUDE.md](CLAUDE.md).

## Uso de IA

El proyecto se ha desarrollado con ayuda de IA. La herramienta es Claude Code en VS Code, con Claude
Sonnet 5.5 como modelo principal y subagentes con Claude Haiku 5.5 y Opus 5.5.

| Herramienta | Para qué |
|---|---|
| Claude Code | Redactar la constitución, el glosario, las especificaciones, los planes, los ADR y este README; escribir el código, las pruebas, los contenedores y los scripts; revisar los planes; compilar, probar, y preparar commits y pull requests |
| Skills de [superpowers](https://github.com/obra/superpowers) | Diseño y plan iniciales del flujo de trabajo, y apoyo para crear skills |
| [Skills del proyecto](.claude/skills/) | El flujo de cada iteración: planificar, revisar, implementar y entregar |
| Claude in Chrome | Probar la interfaz en el navegador |

La IA hace la mayor parte de la redacción y de la programación. La dirección es humana: qué se pide en cada
iteración, las respuestas a las preguntas abiertas, los cambios exigidos al revisar los planes, cuándo se
implementa y se fusiona, y las pruebas a mano de la aplicación.

Los commits no llevan líneas de coautoría de IA, por una regla de la
[constitución](docs/constitucion.md). La declaración de uso de IA es este apartado.
