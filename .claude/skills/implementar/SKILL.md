---
name: implementar
description: Usar cuando se pida implementar un plan de docs/plans/ de principio a fin.
---

# Implementar

## Puerta de entrada

Lee el estado en la última fila de la tabla de versiones del plan. Solo «Aprobado» o «Aprobado con
sugerencias» permiten seguir.

**Con cualquier otro estado, no escribas código ni pruebas.** Di el estado y pide `/revisar-plan <ruta>`
(o `/ajustar-plan` si «Requiere cambios»). Que la persona pida implementar no aprueba el plan.

## Secuencia

Invoca cada skill, en orden:

1. `codificar`
2. `escribir-pruebas` (si el plan cambia un comportamiento existente, va antes que `codificar`)
3. `compilar`
4. Si es **Rojo**: corrige la causa y vuelve a `compilar`. Tras 3 intentos sin verde, detente e informa.
   Las pruebas no se debilitan para llegar a verde.
5. Con **Verde**: actualiza lo que el plan resolvió (ambigüedades en `docs/requirements.md`, índice de
   ADR y README).
6. `entregar`
7. `abrir-pull-request`

Lo que la parte modificada necesita ejecutar no puede quedar en «No ejecutado». Termina con el
resultado de `compilar`, la rama y el enlace del PR.
