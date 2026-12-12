# Plan de implementación: estructura SDD con ADR

> **Para agentes:** SUB-SKILL REQUERIDA: usar superpowers:subagent-driven-development o
> superpowers:executing-plans. Los pasos se marcan con casillas (`- [ ]`).

**Objetivo:** dejar el repositorio listo para trabajar por especificaciones, con registro de ADR.

**Arquitectura:** solo documentos Markdown. Los requisitos tienen identificadores estables, los ADR
registran decisiones y `CLAUDE.md` obliga a consultar ambos antes de diseñar.

**Tecnologías:** Markdown y Git.

**Especificación:** `docs/specs/2026-12-12-estructura-sdd-adr-design.md`

## Restricciones globales

- Documentos, artefactos y mensajes de commit en español; identificadores de código en inglés.
- Sin código de la aplicación ni proyectos generados.
- No decidir arquitectura de la aplicación: las decisiones quedan como pendientes.
- `docs/*.pdf` no entra en Git.
- Cada commit termina con `Co-Authored-By: Claude Sonnet 5.5 <noreply@anthropic.com>`.

## Puntos de atención en la revisión

- Un requisito o una regla del enunciado que se pierde o se altera al transcribirlo.
- Una ambigüedad presentada como decidida cuando nadie la ha decidido.
- Un proceso demasiado pesado para una prueba de 6–8 horas.
- El README omite declarar el uso de IA, que el enunciado exige.
- Enlaces relativos rotos entre documentos.

---

### Tarea 1: Requisitos

**Archivos:** crear `docs/requirements.md`.

**Produce:** identificadores `R1`–`R11` (mismo orden y numeración que el enunciado) y `A1`–`A10`.

- [ ] **Paso 1: escribir el documento** con: contexto y objetivo (API REST en .NET 9, interfaz en
  Angular); `R1`–`R11`; frontend (listado, formulario de alta/edición, botones de importar y exportar,
  sin diseño visual); restricciones (7 días, 6–8 horas, historial de commits legible, declarar el uso
  de IA, documentar ambigüedades en el README); criterios de evaluación; y la tabla de ambigüedades,
  todas en estado «Abierta»:
  - A1 turnos que cruzan la medianoche
  - A2 si dos turnos contiguos (uno termina cuando empieza el otro) se solapan
  - A3 zona horaria de fecha y hora
  - A4 festivo según la fecha de inicio o cualquier fecha que toque el turno
  - A5 importación parcial o todo o nada
  - A6 solapes entre filas del mismo archivo
  - A7 unicidad del email y correos desconocidos al importar
  - A8 borrado de un colaborador con turnos
  - A9 listado cuando falla la API de festivos
  - A10 límites del rango de exportación y exportación sin rango
- [ ] **Paso 2: verificar** con `grep -cE '^\| R([1-9]|1[01]) ' docs/requirements.md` → `11`, y cotejar
  cada requisito con el PDF.
- [ ] **Paso 3: commit** `docs: registrar requisitos y ambigüedades`.

### Tarea 2: Registro de ADR

**Archivos:** crear `docs/adr/README.md`, `docs/adr/template.md`, `docs/adr/ADR20261212-000001-usar-adr.md`.

**Consume:** `R1`–`R11`, `A1`–`A10`.

**Produce:** nombre `ADR{aaaaMMdd-id}-{descripcion-corta}.md`; estados «Propuesto», «Aceptado», «Rechazado»,
«Reemplazado por ADR{aaaaMMdd-id}»; decisiones pendientes `P1`–`P7`.

- [ ] **Paso 1: plantilla** con las secciones: Estado, Fecha, Requisitos relacionados, Contexto,
  Opciones consideradas, Decisión, Consecuencias, Cuándo revisarlo.
- [ ] **Paso 2: ADR20261212-000001** «Registrar las decisiones con ADR», estado «Aceptado». Revisarlo si el
  registro cuesta más de lo que aporta.
- [ ] **Paso 3: README** con cuándo crear un ADR, numeración, regla de no reescribir decisiones
  aceptadas, índice y pendientes:
  P1 base de datos; P2 organización del backend; P3 modelo de fecha y hora (A1, A3, A4);
  P4 regla de solape y concurrencia (A2); P5 Excel e importación (A5, A6, A7, A10);
  P6 API de festivos y fallos (A9); P7 estrategia de pruebas.
- [ ] **Paso 4: verificar** que cada ADR del índice existe y tiene las ocho secciones.
- [ ] **Paso 5: commit** `docs: crear registro de decisiones (ADR)`.

### Tarea 3: Reglas de trabajo y README

**Archivos:** crear `CLAUDE.md` y `README.md`.

- [ ] **Paso 1: `CLAUDE.md`**, menos de 40 líneas, con este ciclo por iteración:
  1. Leer `docs/requirements.md` y el índice de ADR.
  2. Especificación en `docs/specs/`, que indica los requisitos que cubre y los ADR en los
     que se apoya o que cuestiona.
  3. ADR para cada decisión difícil de revertir.
  4. Plan en `docs/plans/` e implementación con TDD.
  5. Al cerrar: revisar los «Cuándo revisarlo», y actualizar índice, ambigüedades y README.
- [ ] **Paso 2: `README.md`** con las secciones: Estado, Cómo ejecutarlo (pendiente; requerirá Docker),
  Decisiones de diseño (enlace a ADR), Fuera de alcance, Uso de IA (Claude Code con las skills de
  superpowers, para especificaciones, planes, ADR y código; actualizar al entregar).
- [ ] **Paso 3: verificar** que los enlaces relativos existen y que `git status --short` no muestra el
  PDF.
- [ ] **Paso 4: commit** `docs: añadir reglas de trabajo y README inicial`.
