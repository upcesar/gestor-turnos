---
name: ajustar-plan
description: Usar cuando se pida ajustar, corregir o aplicar las notas de revisión de un plan existente o de la constitución (docs/constitucion.md).
---

# Ajustar plan

1. Localiza el plan en `docs/plans/`. **Si no existe, no lo redactes:** pide ejecutar
   `/iniciar-interaccion <requisito>`.
2. Su estado (última fila de la tabla de versiones) debe ser «Requiere cambios», o «Aprobado con
   sugerencias» si la persona dice qué sugerencias aplicar. Con otro caso, dilo y no edites; para
   cambiar un plan aprobado, pide `/revisar-plan <ruta> <cambio pedido>`.
3. Por cada nota: sustituye el texto tachado por el de la nota y elimina la nota. En las de «añadir»,
   inserta el texto ahí. Las sugerencias solo se aplican si la persona lo pide; una aplicada se elimina de las marcas.
4. Aplica solo lo marcado. Si ves otro problema, menciónalo sin editarlo.
5. Añade una fila a la tabla de versiones (versión +0.1, fecha y hora reales, «Borrador», descripción
   de 4 palabras como máximo).
6. Regenera el PDF con `python scripts/generar_pdf.py <plan.md>`; si falla, dilo.
7. Informa lo aplicado y que el siguiente paso es `/revisar-plan <ruta>`.

## Estado de la constitución

En cada ajuste de un plan, mira la última fila de la tabla de versiones de `docs/constitucion.md`. Si no
está en «Aprobado», dilo en el informe:

- **Con notas sin aplicar:** indica `/ajustar-plan docs/constitucion.md`.
- **Sin notas:** pregunta a la persona si la aprueba tal como está. Con el sí, crea el ADR, añádelo al
  índice y añade una fila (versión +0.1, fecha y hora reales, «Aprobado»), sin cambiar ningún artículo ni
  las filas anteriores. Con el no, o sin respuesta, no la toques.

La aprobación la decide la persona. No cambia el ajuste ni el estado del plan.

## Ajustar la constitución por su ruta

Con `/ajustar-plan docs/constitucion.md`, se ajusta la constitución y no un plan. Valen los pasos 2 a 4,
con estas diferencias:

- Cambiarla exige un ADR que explique el motivo (artículo 11): créalo y añádelo al índice.
- La fila nueva queda en «Borrador».
- No se genera PDF.
- El siguiente paso es `/revisar-plan docs/constitucion.md`.
