# Diseño: estructura SDD con ADR

Fecha: 2026-12-12 · Estado: aprobado

## Intención

Preparar el proyecto para trabajar guiado por especificaciones (SDD): cada iteración parte de una
especificación escrita y cada decisión de arquitectura queda registrada en un ADR que se puede
revisar más adelante. El fin es entregar la prueba técnica y poder defender las decisiones en la
sesión de revisión de 30 minutos, incluido el cambio en directo.

## Objetivos y no objetivos

- **Objetivo:** requisitos numerados, registro de ADR, flujo de trabajo por iteración y repositorio Git.
- **No objetivo:** escribir código de la aplicación o generar los proyectos .NET y Angular.
- **No objetivo:** decidir ahora la arquitectura de la aplicación. Cada decisión se toma cuando su
  especificación la necesita.
- **Fracaso:** un proceso tan pesado que consuma las 6–8 horas previstas para la prueba.

## Enfoques considerados

| Enfoque | A favor | En contra |
|---|---|---|
| Carpetas propias de superpowers más ADR en `docs/adr/` (**elegido**) | Sin instalar nada; un solo flujo | La disciplina depende de las reglas de `CLAUDE.md` |
| GitHub Spec Kit | Plantillas y comandos ya hechos | No está instalado y duplica el flujo de superpowers |

## Diseño

```
CLAUDE.md                  reglas de trabajo
README.md                  esqueleto: ejecución, decisiones, fuera de alcance, uso de IA
docs/
  requirements.md          requisitos R1–R11, restricciones y ambigüedades
  adr/README.md            proceso, índice y decisiones pendientes
  adr/template.md          plantilla
  adr/0001-usar-adr.md     primera decisión
  superpowers/specs/       un diseño por iteración
  superpowers/plans/       su plan de implementación
```

- **Revisión de decisiones:** cada ADR indica cuándo revisarlo. Una decisión aceptada no se reescribe:
  se crea un ADR nuevo que la reemplaza.
- **Especificaciones nuevas:** cada una indica los requisitos que cubre y los ADR en los que se apoya
  o que cuestiona.
- **Idioma:** documentos, artefactos y mensajes de commit en español. Los identificadores del código,
  en inglés.
- **Enunciado:** el PDF original queda fuera de Git, para no redistribuirlo si el repositorio se publica.
