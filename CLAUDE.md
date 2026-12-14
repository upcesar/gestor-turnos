# Gestor de turnos

API REST en .NET 9 e interfaz en Angular. Desarrollo guiado por especificaciones.

## Antes de diseñar o codificar

Lee [la constitución](docs/constitucion.md) (manda sobre planes y skills), [el glosario](docs/glosario.md),
[los requisitos](docs/requirements.md) y [los ADR](docs/adr/README.md).

## Estructura y comandos

- `backend/`: solución `GestionTurnos.slnx`; el proyecto `GestionTurnos` tiene una carpeta y un namespace por capa.
  `dotnet build` y, para las pruebas con cobertura, `pwsh coverage.ps1` en Windows o `bash coverage.sh` en Linux
  y macOS (las de integración necesitan contenedores; con Podman, ver el README).
- `frontend/`: Angular. `npx ng build` y `npx ng test --watch=false`.
- Las pruebas exigen el 100 % de cobertura (ADR 000026).
- Migraciones, desde `backend/`: `dotnet ef migrations add <Nombre> --project GestionTurnos --output-dir GestionTurnos.Infra/Migrations`.

## Flujo

| Momento | Skill |
|---|---|
| Planificar un requisito o prompt | `/iniciar-interaccion` |
| Revisar el plan y fijar su estado | `/revisar-plan` |
| Aplicar las notas de revisión | `/ajustar-plan` |
| Implementar un plan aprobado | `/implementar` (encadena las siguientes) |
| Desechar un plan y volver a `main` | `/desechar-plan` |
| Atender los comentarios de un PR | `/resolver-comentarios-pull-request <url>` |
| Por separado | `/codificar`, `/escribir-pruebas`, `/compilar`, `/entregar`, `/abrir-pull-request` |

Para la aplicación, este flujo sustituye al de brainstorming y planes de superpowers.

## Convenciones

- Artefactos en `docs/{req,specs,plans,adr}/`, con nombre `{aaaa.MM.dd}-{id}-{descripcion-corta}.{ext}`
  e `id` de seis dígitos por carpeta. Estas rutas sustituyen a `docs/superpowers/`.
- Documentos y commits en español, sin coautoría de IA.
- PDF de un documento: `python scripts/generar_pdf.py <archivo.md>`.
- Pruebas del generador: `python -m unittest discover -s scripts`.
