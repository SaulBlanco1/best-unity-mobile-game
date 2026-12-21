---
name: unity-develop-playtest
description: Compile the latest origin/develop snapshot of this Unity project and open Level1 in Play Mode for testing.
disable-model-invocation: true
---

# Probar develop en Unity

Al invocarse manualmente, compila la versión más reciente de `origin/develop` en un worktree aislado y abre Unity directamente en `Level1`, en Play Mode.

1. Obtén la raíz del repositorio con `git rev-parse --show-toplevel`.
2. Ejecuta el script incluido junto a este archivo con `sh`, pasando la raíz como argumento. El script valida el repositorio, descarga `origin/develop`, crea un worktree temporal detached y añade allí un lanzador de prueba temporal.
3. El script comprueba la compilación con la versión de Unity indicada en `ProjectSettings/ProjectVersion.txt`.
4. Si la compilación falla, informa del código de salida, los errores relevantes y la ruta del log. No abras Unity en Play Mode.
5. Si compila, el script abre Unity con `Level1` en Play Mode. Informa del SHA de `develop` y de la ruta del worktree de prueba.

El worktree temporal queda intacto para que Unity pueda seguir abierto y para no perder cambios que el usuario haga allí. No lo elimines ni modifiques la rama actual. Esta comprobación compila/importa el proyecto en el Editor; no genera un ejecutable standalone.
