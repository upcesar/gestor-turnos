---
name: escribir-pruebas
description: Usar cuando se pida escribir o actualizar pruebas unitarias o de integración, o cambiar un comportamiento existente.
---

# Escribir pruebas

- **Unitarias:** reglas de negocio y sus casos límite, sin base de datos ni red.
- **De integración:** API y persistencia de extremo a extremo (`WebApplicationFactory`); la API externa
  se simula en su frontera HTTP, incluidos sus fallos.
- Toda prueba lleva los comentarios `// Arrange`, `// Act` y `// Assert`, y un nombre que describe el
  comportamiento en términos del [glosario](../../../docs/glosario.md).
- En Angular se aplica lo mismo a servicios y componentes con lógica.

## Cambios sobre una función existente

Rojo, verde, refactor:

1. Escribe la prueba del comportamiento nuevo, ejecútala y comprueba que falla por el motivo esperado.
2. Cambia el código lo mínimo para que pase.
3. Refactoriza con todo en verde.

## Código nuevo

Las pruebas se escriben después de `codificar`, desde lo que pide el plan, no desde lo que hace el
código. Si una prueba falla, se corrige el código.

## Límites

No debilites, omitas ni borres una prueba para que pase. Si un tipo de prueba no aplica todavía (por
ejemplo, no hay API), dilo en el informe.
