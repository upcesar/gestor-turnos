---
name: abrir-pull-request
description: Usar cuando se pida abrir un pull request de la rama actual.
---

# Abrir pull request

1. La rama no es `main` y está subida por completo. Si no, usa primero `entregar`.
2. Rama de entrega (base del PR): `main`.
3. Si ya hay un PR abierto para la rama (`gh pr view`), informa su enlace; no abras otro.
4. Rellena todas las secciones de `.github/pull_request_template.md` en español. La tabla de verificación sale de `compilar`
   ejecutada sobre el último commit (si no la tienes, ejecútala); lo no ejecutado se escribe «No
   ejecutado».
   Guarda el cuerpo en un archivo temporal fuera del repositorio.
5. `gh pr create --base main --head <rama> --title "<título>" --body-file <archivo>`
6. Informa el enlace. Si `gh` falla o el remoto no es de GitHub, di que el PR **no** está abierto y
   muestra el comando y el cuerpo.
