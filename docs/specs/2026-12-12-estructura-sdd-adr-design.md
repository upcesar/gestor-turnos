# Diseño: flujo SDD con skills de proyecto y ADR

| Versión | Fecha y hora | Estado | Descripción corta |
|---|---|---|---|
| 1.0 | 2026-12-12 | Aprobado | Estructura SDD inicial |
| 2.0 | 2026-12-12 | Borrador | Flujo con skills |
| 2.1 | 2026-12-12 | Borrador | Añade lenguaje ubicuo |
| 2.2 | 2026-12-12 | Borrador | Nueva convención ADR |
| 2.3 | 2026-12-12 | Borrador | ADR a 6 dígitos |

## Intención

Desarrollar la prueba técnica (API .NET 9 y Angular) con un flujo guiado por especificaciones: cada
iteración parte de un plan escrito y revisado, y cada decisión de arquitectura queda en un ADR que se
puede revisar después. El fin es entregar la prueba y defender las decisiones en la revisión.

## Objetivos, no objetivos y restricciones

- **Objetivo:** ocho skills de proyecto que cubran del requisito al pull request.
- **No objetivo:** escribir código de la aplicación en esta iteración.
- **Fracaso:** un proceso que consuma las 6–8 horas previstas.
- Documentos, artefactos y commits en español. Nombres en el código: ver «Lenguaje ubicuo».
- Commits sin coautoría de IA. El README sigue declarando el uso de IA, como exige el enunciado.
- El PDF del enunciado queda fuera de Git.

## Enfoques considerados

| Enfoque | A favor | En contra |
|---|---|---|
| Ocho skills propias, una por fase (**elegido por el usuario**) | Cada paso se invoca por su nombre | Más archivos que mantener y probar |
| Tres skills sobre el flujo de superpowers | Poco mantenimiento | No cubre codificar, compilar ni entregar |
| Solo reglas en `CLAUDE.md` | Lo más barato | Los pasos se saltan con facilidad |

## Skills (`.claude/skills/<nombre>/SKILL.md`)

| Skill | Entrada y condición | Resultado |
|---|---|---|
| `iniciar-interaccion` | Un prompt o documento de requisitos. Si ya hay un plan para ello, pide usar `ajustar-plan` | `plan.md` y `plan.pdf` en «Borrador» |
| `revisar-plan` | Un plan existente | Estado «Aprobado», «Aprobado con sugerencias» o «Requiere cambios» |
| `ajustar-plan` | Un plan en «Requiere cambios». Sin plan, pide usar `iniciar-interaccion` | Plan corregido en «Borrador» |
| `implementar` | Un plan aprobado | Encadena `codificar` → `escribir-pruebas` → `compilar`; corrige hasta verde; `entregar` → `abrir-pull-request` |
| `codificar` | El plan y la constitución | Código según el plan |
| `escribir-pruebas` | El plan y el código | Pruebas unitarias y de integración |
| `compilar` | El repositorio | `dotnet build`, `dotnet test`, `ng build`, `ng test`; informa cada uno como correcto o fallido |
| `entregar` | Cambios en verde | Stage, commit sin coautoría de IA y push |
| `abrir-pull-request` | Rama publicada | PR contra la rama de entrega con la plantilla |

Estas skills sustituyen al flujo de brainstorming y planes de superpowers para las iteraciones de la
aplicación.

## El plan (`docs/plans/NNN-nombre-corto/`)

`plan.md` es la fuente, para la IA. `plan.pdf` se genera de él, para personas, y se regenera en cada
cambio. Contenido: tabla de versiones, resumen ejecutivo, requisitos cubiertos, dependencias, fuera de
alcance, riesgos, C4 (contexto, contenedores y componentes, en Mermaid), ADR aplicados o
cuestionados, archivos a tocar y secuencia de implementación.

- **Descripción corta:** máximo 4 palabras.
- **Revisión:** contrasta el plan con el requisito y su contexto, sin minucias ni observaciones ajenas
  al alcance. Lo que deba cambiar se marca `~~texto actual~~` seguido de
  `> **Nota de revisión:** texto propuesto`.
- **Ajuste:** sustituye lo tachado por el texto de la nota, quita la nota y vuelve a «Borrador».
- **Dudas:** si no está claro qué enfoque seguir, se pregunta y la respuesta queda en un ADR.

## Lenguaje ubicuo

`docs/glosario.md` es la única fuente de los términos del negocio: término, definición, nombre en el
código y sinónimos que no se usan. Términos iniciales: colaborador, turno, solape, festivo, país,
importación, informe de importación y exportación.

- **Planificar:** el plan usa los términos del glosario y lista los que añade o cambia. `revisar-plan`
  marca sinónimos y términos sin definir.
- **Implementar:** clases, métodos, pruebas, rutas de la API, errores y textos de la interfaz expresan
  el término y la intención del negocio; por ejemplo, `turno.SeSolapaCon(otroTurno)` en lugar de una
  comparación de fechas suelta en un servicio.
- **Término nuevo:** se añade al glosario antes de usarlo en el código.
- **Nombres en el código (propuesta, por aprobar):** términos del negocio en español, sin tildes ni
  eñes (`Turno`, `Colaborador`, `Festivo`); palabras técnicas en inglés (`Repository`, `Controller`).

## ADR

Archivos `docs/adr/ADR{aaaaMMdd-id}-{descripcion-corta}.md`; por ejemplo, `ADR20261212-000001-usar-adr.md`. La
fecha es la de creación y el `id`, un consecutivo de seis dígitos que no se reinicia cada día. Cada ADR
contiene: estado, fecha, contexto, opciones, decisión,
consecuencias y cuándo revisarlo. Una decisión aceptada no se reescribe: se reemplaza con otro ADR.
`iniciar-interaccion` lee los ADR y señala los que la iteración cuestiona.

## Documentos de apoyo

- `docs/constitucion.md`: principios en orden estricto (YAGNI, KISS, SOLID), patrones sin
  sobreingeniería, convenciones de .NET y Angular, idioma, lenguaje ubicuo y disciplina de pruebas.
- `docs/requirements.md`: requisitos R1–R11 y ambigüedades.
- `docs/glosario.md`: lenguaje ubicuo.
- `.github/pull_request_template.md`: plantilla de PR.
- `CLAUDE.md` breve y `README.md` inicial. `CLAUDE.md` fija `docs/specs/` y `docs/plans/` como destino
  de especificaciones y planes, en lugar de las rutas por defecto de superpowers.

## Decisiones mías, revisables

- `implementar` solo arranca con un plan «Aprobado» o «Aprobado con sugerencias».
- `codificar` es la skill que el pedido llama también `programar`.
- Código nuevo: se codifica y luego se prueba. Cambios sobre una función existente: TDD
  (rojo, verde, refactor). Todas las pruebas se comentan con AAA.
- Tras 3 intentos fallidos de corrección, `implementar` se detiene y pregunta.
- `entregar` nunca hace push directo a la rama de entrega ni sube secretos.
- El PDF se genera con un script que usa Python y Edge sin interfaz.
- Cada skill se prueba con un escenario, sin ella y con ella.

## Pendiente de la persona usuaria

- Repositorio remoto: aún no existe. Propuesta: privado en GitHub, `gestor-turnos`, rama de entrega
  `main`.
