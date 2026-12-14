---
name: revisar-plan
description: Usar cuando se pida revisar, examinar o aprobar un plan de docs/plans/ o la constitución (docs/constitucion.md).
---

# Revisar plan

La revisión **marca** el plan y **fija su estado**. No aplica los cambios: eso es `ajustar-plan`.

## Contra qué se revisa

El requisito de entrada del plan, `docs/requirements.md`, `docs/constitucion.md`, `docs/glosario.md` y
los ADR. Sin un plan existente, pide `/iniciar-interaccion`.

Si la persona añade un cambio a la petición, es un requisito más: márcalo en el plan como nota de
revisión, aunque el plan estuviera aprobado.

## Estado de la constitución

En cada revisión, mira la última fila de la tabla de versiones de `docs/constitucion.md`. Si no está en
«Aprobado», dilo y pregunta a la persona si la aprueba tal como está. Si tiene notas sin aplicar, no la
ofrezcas para aprobar: indica `/ajustar-plan docs/constitucion.md`.

- **Sí:** crea el ADR de la aprobación, añádelo al índice y añade a la constitución una fila (versión
  +0.1, fecha y hora reales, «Aprobado»), sin cambiar ningún artículo ni las filas anteriores.
- **No, o sin respuesta:** no la toques y recuérdalo en el informe.

La aprobación la decide la persona: nunca la des por hecha. No cambia el estado del plan, cuya revisión
continúa en los dos casos.

## Revisar la constitución por su ruta

Con `/revisar-plan docs/constitucion.md`, lo revisado es la constitución y no un plan.

- **Contra qué:** `docs/requirements.md`, `docs/glosario.md`, los ADR aceptados y `CLAUDE.md`.
- **Hallazgos:** una regla que contradice un requisito o un ADR, que el proyecto no cumple o que no se
  puede verificar.
- **Marcas:** las de «Cómo marcar». Un cambio pedido por la persona es una nota de revisión. Las marcas y la
  fila de una revisión no cambian ninguna regla ni exigen ADR: hasta aplicarlas, rige el texto actual,
  también el tachado.
- **Estado:** con notas, «Requiere cambios»; sin notas, o solo con sugerencias, pregunta antes de
  aprobar. Con el sí, crea el ADR y añade la fila; con el no, no añadas nada. No se genera PDF.
- **Aplicar las notas:** con `/ajustar-plan docs/constitucion.md`.

## Qué es un hallazgo

Algo que cambia lo que se va a construir: un requisito del alcance omitido o contradicho, una regla de
la constitución incumplida, un término fuera del glosario o sin definir, un paso que no se puede
verificar. No son hallazgos la redacción, las erratas, el formato, las fechas ni lo que el plan declara
fuera de alcance.

## Dudas

Si hay dos enfoques válidos y no está claro cuál seguir, pregunta antes de fijar el estado. Con la
respuesta, crea `docs/adr/{aaaa.MM.dd}-{id}-{descripcion-corta}.md` desde la plantilla y añádelo al
índice. Si ya hay notas de revisión, el estado es «Requiere cambios» aunque queden preguntas. El plan
sigue en «Borrador» solo cuando no hay notas y la respuesta decide si se aprueba.

Tampoco se aprueba un plan que depende de una ambigüedad (A…) o una decisión pendiente (P…) sin
resolver: pregunta. Por cada respuesta crea su ADR, marca la ambigüedad como decidida en
`docs/requirements.md` y anótala en las decisiones del README.

## Cómo marcar

| Caso | Marca |
|---|---|
| Texto que debe cambiar | `~~texto actual~~` y debajo `> **Nota de revisión:** texto propuesto` |
| Falta algo | `> **Nota de revisión (añadir):** texto` donde debe ir |
| Tabla o diagrama | No taches dentro; pon la nota debajo del bloque |
| Mejora opcional | `> **Sugerencia:** texto`, sin tachar |

El texto propuesto es el que quedará en el plan, redactado tal cual, no un comentario sobre él.

## Estado

| Estado | Cuándo |
|---|---|
| Requiere cambios | Hay alguna nota de revisión |
| Aprobado con sugerencias | Solo hay sugerencias |
| Aprobado | No hay marcas |

Añade una fila a la tabla de versiones (versión +0.1, fecha y hora reales, estado, descripción de 4
palabras como máximo), regenera el PDF con `python scripts/generar_pdf.py <plan.md>` e informa el
estado y los hallazgos en pocas líneas.
