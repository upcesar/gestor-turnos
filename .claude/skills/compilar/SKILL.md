---
name: compilar
description: Usar cuando se pida compilar, probar o comprobar que el proyecto está en verde.
---

# Compilar

Ejecuta los cuatro comandos, en este orden, aunque uno falle:

| Comando | Dónde |
|---|---|
| `dotnet build` | Carpeta de la solución |
| `pwsh coverage.ps1` en Windows; `bash coverage.sh` en Linux y macOS | Carpeta de la solución |
| `npx ng build` | Carpeta de `angular.json` |
| `npx ng test --watch=false` | Carpeta de `angular.json` |

El script de cobertura y `ng test` ejecutan las pruebas midiendo la cobertura y fallan si no llega al 100 %
([ADR 000026](../../../docs/adr/2026.12.14-000026-cobertura-exigida.md)).

## Informe

Devuelve siempre las cuatro filas:

| Comando | Resultado | Detalle |
|---|---|---|

- **Correcto:** se ejecutó y terminó con código 0.
- **Fallido:** se ejecutó y falló; incluye el primer error con archivo y línea.
- **No ejecutado:** no existe el proyecto o falta la herramienta; di cuál. Nunca cuenta como correcto.

Cierra con una línea: **Verde** si no hay ningún «Fallido» y al menos un proyecto se compiló y probó
(nombrando lo no ejecutado), o **Rojo** en otro caso. No modifiques código: esta skill solo informa.
