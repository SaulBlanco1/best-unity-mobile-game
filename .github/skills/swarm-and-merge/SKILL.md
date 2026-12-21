---
name: swarm-and-merge
description: Revisa en paralelo los commits de la rama actual y los integra directamente en origin/develop.
disable-model-invocation: true
---

# SwarmAndMerge

Invoca `/swarm-and-merge` cuando quieras integrar en `develop` los commits de la rama actual. Esta skill hace push directo a `origin/develop`.

## Alcance y límites

- «Todo» significa los cambios del worktree actual y los commits de la rama actual que aún no estén incluidos en `origin/develop`; no incluye otras ramas ni worktrees.
- Si el worktree tiene cambios, revísalos y crea un commit en la rama actual antes de mergear. Si algún archivo parece ajeno al trabajo, sensible o ambiguo, detente y pregunta antes de incluirlo. No incluyas archivos ignorados ni artefactos generados irrelevantes.
- No cambies la rama del worktree del usuario. Prepara el merge en un worktree temporal separado, basado en `origin/develop`.
- No uses `push --force`, no omitas protecciones de rama y no resuelvas conflictos automáticamente.
- La invocación manual autoriza el push directo especificado aquí. Si el push es rechazado por protección, permisos o cambios concurrentes, detente y explica el motivo; no abras un PR ni cambies de estrategia por tu cuenta.

## Procedimiento

1. Obtén la raíz, la rama actual y el estado del repositorio. Detente si no estás en una rama de trabajo, si la rama actual es `develop` o si no existe `origin`.
2. Si el worktree está sucio, inspecciona los cambios preparados y las modificaciones con `git diff --cached` y `git diff`, y revisa `git status --short`. Lee también el contenido de cada archivo nuevo antes de incluirlo. Si todos pertenecen claramente al trabajo que se va a integrar, prepara explícitamente esos archivos, revisa el índice y crea un único commit en la rama actual con un mensaje claro y este trailer:

   `Co-authored-by: Copilot App <223556219+Copilot@users.noreply.github.com>`

   Si hay archivos sensibles, ajenos o dudosos, no los prepares ni los descartes: detente y pregunta. No uses `git add -A` sin haber revisado todo el contenido que incluiría. Si falla el commit, detente y explica el error.
3. Confirma que el worktree quedó limpio. Guarda el SHA de `HEAD` como origen y actualiza la referencia remota de destino con `git fetch origin +refs/heads/develop:refs/remotes/origin/develop`. Guarda el SHA de `origin/develop` como base. Confirma que comparten ancestro y que hay commits de origen pendientes de integrar. Si no hay ninguno, informa que no hay nada que mergear.
4. Resume los commits pendientes y el diff completo `origin/develop...HEAD`. No excluyas cambios por parecer secundarios: este resumen define exactamente qué significa «todo» para esta ejecución.
5. Lanza en paralelo dos revisiones independientes y de solo lectura. Usa `code-review` y `rubber-duck`; si uno no está disponible, usa `general-purpose` para esa revisión completa. Ambos revisores deben recibir el diff completo y la intención del cambio; no dividas archivos, áreas ni subsistemas y no les pidas que editen. Espera ambos resultados. Si no puedes obtener dos revisiones completas, o cualquiera identifica un problema relevante, un bloqueo o una discrepancia que no puedas resolver con evidencia, detente antes del merge y resume los hallazgos.
6. Crea un directorio temporal y añade allí un worktree detached basado exactamente en el SHA de `origin/develop` guardado en el paso 3. En ese worktree ejecuta `git merge --no-ff --no-commit <SHA-origen>`. Si hay conflictos, detente, no los resuelvas y deja el worktree para inspección; informa de su ruta.
7. Valida el resultado ya mergeado en el worktree temporal. En este proyecto Unity, lee `ProjectSettings/ProjectVersion.txt`, resuelve el Editor de esa versión usando el mismo mecanismo que `.github/skills/build-and-play/build-and-play.sh` (incluido `UNITY_EDITOR`) y ejecuta:

   ```sh
   mkdir -p "$merge_worktree/Logs"
   compile_log="$merge_worktree/Logs/SwarmAndMergeUnityCompile.log"
   set +e
   "$unity_bin" -batchmode -nographics -quit \
     -projectPath "$merge_worktree" \
     -logFile "$compile_log"
   compile_status=$?
   set -e
   if [ "$compile_status" -ne 0 ] ||
      grep -Eq 'error CS[0-9]+|Script compilation failed|Compilation failed' "$compile_log"; then
     echo "Unity validation failed; inspect $compile_log" >&2
     exit 1
   fi
   ```

   Exige código de salida cero y ausencia en el log de `error CS...`, `Script compilation failed` o `Compilation failed`. Si Unity de esa versión no está disponible, la compilación falla o aparecen esos errores, detente. Esta validación debe usar el worktree del merge; `/build-and-play` prueba `origin/develop` y no sustituye esta comprobación. No prepares archivos generados por Unity ni declares validaciones que no ejecutaste.
8. Antes de confirmar el merge, verifica que el índice contiene el resultado del merge y no incluye cambios ajenos. Crea el commit de merge con un mensaje claro y el trailer indicado en el paso 2.
9. Vuelve a ejecutar el fetch del paso 3 y comprueba que `origin/develop` no avanzó desde el SHA base guardado. Si cambió, no empujes: informa de la nueva referencia y detente para repetir las revisiones sobre esa base.
10. Empuja el commit de merge con `git push origin HEAD:refs/heads/develop`, sin fuerza. Si el push falla, conserva el worktree temporal y comunica el error. Si funciona, vuelve a actualizar `origin/develop` y verifica que el commit de merge sea ancestro de la referencia remota.
11. Retira el worktree temporal solo si el merge se completó, el push quedó verificado y el worktree está limpio. Si no, consérvalo y proporciona su ruta.

Al terminar, informa de la rama de origen, los commits integrados, el SHA del merge, las revisiones y comprobaciones realizadas, y si `origin/develop` quedó actualizado.
