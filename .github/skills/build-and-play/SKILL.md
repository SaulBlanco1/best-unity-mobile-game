---
name: build-and-play
description: Compila HEAD de la rama activa y abre Level1 en Unity Play Mode.
disable-model-invocation: true
---

# BuildAndPlay

Invócala en Copilot con `/build-and-play`. Compila el commit `HEAD` de la rama activa en un worktree aislado y abre Unity directamente en `Level1`, en Play Mode. Los cambios sin commit del worktree no se incluyen.

1. Obtén la raíz del repositorio con `git rev-parse --show-toplevel`.
2. Ejecuta `build-and-play.sh`, incluido junto a este archivo, con `sh` y pasa la raíz como argumento. El script valida el repositorio, detecta la rama activa y su `HEAD`, crea un worktree temporal detached en ese commit y añade allí un lanzador de prueba temporal. Si `HEAD` está detached, se detiene.
3. El script comprueba que la versión del Unity Editor seleccionado coincide exactamente con `ProjectSettings/ProjectVersion.txt` y valida la compilación.
4. Si la compilación o la carga de cualquiera de los nueve sprites falla, informa del código de salida, los errores relevantes y la ruta del log. No abras Unity en Play Mode.
5. Si pasa la validación, el script abre Unity con `Level1` y espera hasta 300 segundos la señal `BuildAndPlay entered Play Mode.`. Después vigila cinco segundos más por errores de escena o sprites. Si la señal no aparece o se registra un error, informa del error y conserva el worktree. Solo tras confirmar Play Mode sin errores informa de la rama, el SHA probado y la ruta del worktree de prueba.

El worktree temporal queda intacto para que Unity pueda seguir abierto y para no perder cambios que el usuario haga allí. No lo elimines ni modifiques la rama actual. Esta comprobación compila/importa el proyecto en el Editor; no genera un ejecutable standalone.
