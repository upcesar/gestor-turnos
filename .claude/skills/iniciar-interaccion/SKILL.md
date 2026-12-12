---
name: iniciar-interaccion
description: Usar cuando se pida planificar una funcionalidad o iteración nueva a partir de un prompt o de un documento de requisitos.
---

# Iniciar interacción

Convierte un requisito en un plan en «Borrador». No se escribe código.

## Pasos

1. Lee el argumento (prompt o ruta de un documento). Sin argumento, pídelo.
2. Lee `docs/constitucion.md`, `docs/glosario.md`, `docs/requirements.md`, `docs/adr/README.md` y los
   títulos de los planes en `docs/plans/`.
3. **Plan existente:** si un plan ya cubre ese alcance, no lo edites ni crees otro. Responde con su ruta
   y su estado y pide ejecutar `/ajustar-plan <ruta>`; si su estado no es «Requiere cambios», indica que
   antes hace falta `/revisar-plan <ruta>`. Termina ahí. Un cambio sobre algo ya implementado es un
   alcance nuevo; si no está claro cuál es el caso, pregunta.
4. Si el requisito llegó como documento de fuera de `docs/req/`, cópialo allí.
5. Crea `docs/plans/{aaaa.MM.dd}-{id}-{descripcion-corta}.md` con la estructura de
   [plantilla-plan.md](plantilla-plan.md), en español. `id`: el mayor de la carpeta más uno, con seis
   dígitos (`000001`). La fecha y la hora, las reales del sistema.
6. Lo que el requisito no define (las ambigüedades A… incluidas) va como supuesto con su pregunta; no
   se da por decidido.
7. Genera el PDF: `python scripts/generar_pdf.py <plan.md>`. Si falla, dilo.
8. Informa las rutas, las preguntas abiertas y que el siguiente paso es `/revisar-plan <ruta>`.
