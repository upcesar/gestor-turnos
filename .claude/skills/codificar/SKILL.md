---
name: codificar
description: Usar cuando se pida codificar o programar los pasos de un plan aprobado.
---

# Codificar

1. El plan debe estar en «Aprobado» o «Aprobado con sugerencias» (última fila de su tabla de versiones).
   Si no, no escribas código: pide `/revisar-plan`.
2. Lee `docs/constitucion.md`, `docs/glosario.md`, el plan y los ADR que cita.
3. Implementa los pasos del plan tal como están, ni más ni menos; las marcas «Sugerencia» no se
   implementan. Ante un conflicto de diseño:
   YAGNI, luego KISS, luego SOLID.
4. Nombres desde el glosario; la regla de negocio vive en el objeto al que pertenece.
5. **Sin decisiones silenciosas:** si un paso exige resolver algo que el plan, los requisitos y los ADR
   dejan abierto (una ambigüedad A…, un comportamiento límite), pregunta antes de codificar esa parte.
   Elegir un tipo de dato que en la práctica cierre una ambigüedad o una decisión pendiente (P…), como
   el que representa la fecha y la hora, también es decidir: pregunta. Con la respuesta, antes de
   codificarla, crea el ADR en `docs/adr/`, añádelo al índice, marca la ambigüedad como decidida en
   `docs/requirements.md` y anótala en el README.
6. Orden respecto a las pruebas (regla de este proyecto, prevalece sobre la skill de TDD):
   - Código nuevo: aquí solo se codifica; después se usa `escribir-pruebas`.
   - Cambio de un comportamiento existente: primero `escribir-pruebas` deja la prueba en rojo.
7. No hagas commit. Informa los archivos tocados y cualquier diferencia con el plan.
