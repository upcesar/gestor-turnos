# Registro de decisiones (ADR)

- **Cuándo:** una decisión difícil de revertir, o una elección entre dos enfoques válidos.
- **Nombre:** `{aaaa.MM.dd}-{id}-{descripcion-corta}.md`; `id` de seis dígitos, consecutivo y sin
  reinicio diario; descripción de 4 palabras como máximo.
- **Plantilla:** [template.md](template.md).
- **Cambios:** una decisión «Aceptado» no se reescribe. Se crea otro ADR y el anterior pasa a
  «Reemplazado por <aaaa.MM.dd-id>».

## Índice

| ADR | Estado |
|---|---|
| [2026.12.12-000001 Registrar las decisiones con ADR](2026.12.12-000001-usar-adr.md) | Aceptado |

## Decisiones pendientes

Cada una se toma cuando un plan la necesita.

| Id | Decisión | Ambigüedades |
|---|---|---|
| P1 | Base de datos | |
| P2 | Organización del backend | |
| P3 | Modelo de fecha y hora | A1, A3, A4 |
| P4 | Regla de solape y concurrencia | A2 |
| P5 | Excel e importación | A5, A6, A7, A10 |
| P6 | API de festivos y sus fallos | A9 |
| P7 | Estrategia de pruebas | |
