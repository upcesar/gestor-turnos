# Requisitos

Fuente: [enunciado original](req/) (fuera de Git). Gestor de turnos de trabajo de colaboradores de
distintos países, con API REST en .NET 9 e interfaz sencilla en Angular.

## Obligatorios

| Id | Requisito |
|---|---|
| R1 | Colaboradores: CRUD con nombre, email y país |
| R2 | Turnos: CRUD con colaborador, fecha, hora de inicio y hora de fin |
| R3 | No se pueden crear ni modificar turnos que se solapen para el mismo colaborador |
| R4 | Importación desde `.xlsx` (por ejemplo, columnas Email, Fecha, HoraInicio, HoraFin): se valida fila a fila y se devuelve un informe con las filas importadas y las fallidas, con el motivo de cada error |
| R5 | Exportación a Excel de los turnos filtrados por rango de fechas |
| R6 | Consultar en una API externa (por ejemplo, Nager.Date) los festivos del país de cada colaborador y señalar en el listado los turnos que coinciden con un festivo |
| R7 | Persistencia en una base de datos relacional, a elección |
| R8 | El proyecto se levanta con un único comando (`docker-compose up`) |
| R9 | Documentación de la API con OpenAPI/Swagger |
| R10 | Pruebas automatizadas, las más relevantes; se valora la calidad más que la cantidad |
| R11 | README con instrucciones de ejecución, decisiones de diseño y qué se dejó fuera y por qué |

## Frontend

Pantalla de listado de turnos, formulario de alta y edición, y botones de importar y exportar. Sin
inversión en diseño visual.

## Restricciones

- 7 días de plazo; 6 a 8 horas de dedicación.
- Repositorio Git (enlace o comprimido) con un historial de commits legible.
- Declarar en el README las herramientas de IA usadas y para qué. Después habrá que explicar el código.
- Toda ambigüedad se resuelve con una decisión razonable, documentada en el README.

## Qué se evalúa

Que funcione y cumpla las reglas de negocio, casos límite incluidos; organización y claridad del
backend; calidad de las pruebas; decisiones justificadas y alcance bien gestionado; manejo de errores y
de fallos de la API externa; facilidad de ejecución; frontend funcional y limpio. Habrá una revisión de
30 minutos con algún cambio en directo.

## Ambigüedades

| Id | Cuestión | Estado |
|---|---|---|
| A1 | ¿Puede un turno cruzar la medianoche? | Decidida: sí, termina al día siguiente ([ADR 000010](adr/2026.12.13-000010-fecha-hora-turno.md)) |
| A2 | ¿Se solapan dos turnos contiguos, cuando uno termina al empezar el otro? | Decidida: no ([ADR 000011](adr/2026.12.13-000011-solape-y-concurrencia.md)) |
| A3 | ¿En qué zona horaria están la fecha y las horas? | Decidida: hora local, sin zona ([ADR 000010](adr/2026.12.13-000010-fecha-hora-turno.md)) |
| A4 | ¿Coincide con un festivo según la fecha de inicio o cualquier fecha que toque? | Decidida: cualquiera que toque ([ADR 000017](adr/2026.12.13-000017-coincidencia-con-festivo.md)) |
| A5 | ¿La importación es parcial o todo o nada? | Decidida: parcial ([ADR 000013](adr/2026.12.13-000013-comportamiento-importacion.md)) |
| A6 | ¿Qué pasa con solapes entre filas del mismo archivo? | Decidida: entra la primera y falla la segunda ([ADR 000013](adr/2026.12.13-000013-comportamiento-importacion.md)) |
| A7 | ¿El email es único? ¿Qué pasa con un email desconocido al importar? | Decidida: es único ([ADR 000007](adr/2026.12.12-000007-email-unico-colaborador.md)); con un email desconocido la fila falla ([ADR 000013](adr/2026.12.13-000013-comportamiento-importacion.md)) |
| A8 | ¿Se puede borrar un colaborador con turnos? | Decidida: no ([ADR 000012](adr/2026.12.13-000012-borrado-con-turnos.md)) |
| A9 | ¿Qué muestra el listado si falla la API de festivos? | Decidida: responde y señala que no se sabe ([ADR 000018](adr/2026.12.13-000018-api-de-festivos.md)) |
| A10 | ¿Son inclusivos los límites del rango de exportación? ¿Se puede exportar sin rango? | Decidida: inclusivos y obligatorios ([ADR 000015](adr/2026.12.13-000015-rango-de-exportacion.md)) |
