---
name: desechar-plan
description: Usar cuando se pida desechar, descartar o abandonar un plan o una iteración y volver a la rama de entrega.
---

# Desechar plan

Borra el trabajo **sin commit** de una iteración y vuelve a `main`. Lo que se borra no se recupera.

1. Inventario, sin tocar nada:
   - `git branch --show-current`
   - `git -c core.quotepath=off status --porcelain -uall`
   - `git log --oneline main..HEAD` y `gh pr view` (si la rama no es `main`)
2. Muestra la lista completa, separada en **se descarta** y **no parece del plan** (archivos que ni el plan
   ni su implementación citan, como un ajuste local o una skill nueva). Si el argumento nombra un plan y
   los cambios son de otro, dilo.
3. **Pide confirmación** y espera la respuesta, aunque la petición ya diga «bórralo todo»: la persona
   confirma sobre la lista. Pregunta qué hacer con lo que no parece del plan. Sin respuesta, no borres.
4. Si desde el inventario cambió `git status`, vuelve al paso 1.
5. Borra **solo las rutas confirmadas**, nombrándolas una a una (sin `.`, `:/` ni exclusiones: con una
   exclusión, `git clean -fd` puede borrar la carpeta entera que contiene el archivo a conservar). `R` es
   la raíz (`git rev-parse --show-toplevel`).
   - Versionadas, en stage o no:
     `git -C "$R" --literal-pathspecs restore --source=HEAD --staged --worktree -- <rutas>`
     (de un renombrado, la ruta antigua y la nueva).
   - Sin versionar (`??`): `git -C "$R" --literal-pathspecs clean -fd -- <rutas>`
   - Nunca `git clean -x`: borraría `.env`, `node_modules` y todo lo ignorado.
6. `git switch main`. Si git lo impide, informa; no uses `-f`.
7. Informa lo borrado, lo conservado y la rama actual.

## Lo que no hace

Los commits de la rama, la rama, lo subido y el PR **se quedan como están**. Si los hay, dilo con sus
datos y pregunta si se quiere hacer algo más; no uses `reset --hard`, `branch -D`, `push --force` ni
cierres el PR sin que se pida expresamente.

Los ADR, ambigüedades o líneas del README de la iteración que ya estén en un commit siguen en la rama:
avisa si `main` ya los tiene, porque desecharlos es un cambio nuevo.
