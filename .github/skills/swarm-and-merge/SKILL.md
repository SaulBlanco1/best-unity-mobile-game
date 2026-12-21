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

1. Define `repo_root="$(git rev-parse --show-toplevel)"` y `branch="$(git branch --show-current)"`; inspecciona el estado. Detente si `branch` está vacío, es `develop` o no existe `origin`.
2. Si el worktree está sucio, inspecciona los cambios preparados y las modificaciones con `git diff --cached` y `git diff`, y revisa `git status --short`. Lee también el contenido de cada archivo nuevo antes de incluirlo. Si todos pertenecen claramente al trabajo que se va a integrar, prepara explícitamente esos archivos, revisa el índice y crea un único commit en la rama actual con un mensaje claro y este trailer:

   `Co-authored-by: Copilot App <223556219+Copilot@users.noreply.github.com>`

   Si hay archivos sensibles, ajenos o dudosos, no los prepares ni los descartes: detente y pregunta. No uses `git add -A` sin haber revisado todo el contenido que incluiría. Si falla el commit, detente y explica el error.
3. Confirma que el worktree quedó limpio y guarda `source_sha="$(git -C "$repo_root" rev-parse HEAD)"`. Actualiza la referencia remota con `git -C "$repo_root" fetch origin +refs/heads/develop:refs/remotes/origin/develop` y guarda `base_sha="$(git -C "$repo_root" rev-parse origin/develop)"`. Exige que `git -C "$repo_root" merge-base --is-ancestor "$base_sha" "$source_sha"` termine correctamente; si `develop` y la rama de trabajo han divergido, detente y pide integrar la nueva base antes de revisar. Confirma que hay commits de origen pendientes de integrar; si no hay ninguno, informa que no hay nada que mergear y detente.
4. Resume los commits pendientes y el diff completo `origin/develop...HEAD`. No excluyas cambios por parecer secundarios: este resumen define exactamente qué significa «todo» para esta ejecución.
5. Lanza en paralelo dos revisiones independientes y de solo lectura. Usa `code-review` y `rubber-duck`; si uno no está disponible, usa `general-purpose` para esa revisión completa. Ambos revisores deben recibir el diff completo y la intención del cambio; no dividas archivos, áreas ni subsistemas y no les pidas que editen. Espera ambos resultados. Si no puedes obtener dos revisiones completas, o cualquiera identifica un problema relevante, un bloqueo o una discrepancia que no puedas resolver con evidencia, detente antes del merge y resume los hallazgos.
6. Crea `merge_root="$(mktemp -d "${TMPDIR:-/tmp}/swarm-and-merge.XXXXXX")"` y define `merge_worktree="$merge_root/worktree"`. Añade allí un worktree detached basado exactamente en `$base_sha` con `git -C "$repo_root" worktree add --detach "$merge_worktree" "$base_sha"`. Ejecuta allí `git -C "$merge_worktree" merge --no-ff --no-commit "$source_sha"`. Si hay conflictos, detente, no los resuelvas y deja el worktree para inspección; informa de su ruta.
7. Para que la importación de Unity no modifique el candidato de merge, define `validation_worktree="$merge_root/validation"` y crea allí un worktree detached de `$source_sha` con `git -C "$repo_root" worktree add --detach "$validation_worktree" "$source_sha"`. El paso 3 exige que `$base_sha` sea ancestro de `$source_sha`, y el paso 8 confirma que el índice mergeado tiene exactamente ese árbol. Lee `ProjectSettings/ProjectVersion.txt` desde `$validation_worktree` y resuelve `unity_bin` así:

   ```sh
   set -eu
   project_version="$(sed -n 's/^m_EditorVersion: //p' "$validation_worktree/ProjectSettings/ProjectVersion.txt")"
   if ! printf '%s\n' "$project_version" | grep -Eq '^[0-9]+(\.[0-9]+){2}[abfp][0-9]+$'; then
     echo "Could not parse Unity Editor version: $project_version" >&2
     exit 1
   fi

   if [ -n "${UNITY_EDITOR:-}" ]; then
     if [ -d "$UNITY_EDITOR" ] && [ -x "$UNITY_EDITOR/Contents/MacOS/Unity" ]; then
       unity_app="$UNITY_EDITOR"
       unity_bin="$UNITY_EDITOR/Contents/MacOS/Unity"
     elif [ -x "$UNITY_EDITOR" ]; then
       unity_bin="$UNITY_EDITOR"
       case "$unity_bin" in
         */Contents/MacOS/Unity) unity_app="${unity_bin%/Contents/MacOS/Unity}" ;;
         *) echo "UNITY_EDITOR must point to a Unity.app or its Unity executable." >&2; exit 1 ;;
       esac
     else
       echo "UNITY_EDITOR is not an executable Unity Editor or Unity.app: $UNITY_EDITOR" >&2
       exit 1
     fi
   else
     unity_app="/Applications/Unity/Hub/Editor/$project_version/Unity.app"
     unity_bin="$unity_app/Contents/MacOS/Unity"
   fi
   if [ ! -x "$unity_bin" ] || [ ! -d "$unity_app" ]; then
     echo "Unity $project_version is not installed; set UNITY_EDITOR to its Unity.app path." >&2
     exit 1
   fi

   if ! unity_version="$(/usr/libexec/PlistBuddy -c 'Print :CFBundleVersion' "$unity_app/Contents/Info.plist")"; then
     echo "Could not read the Unity Editor version from $unity_app/Contents/Info.plist." >&2
     exit 1
   fi
   if [ "$unity_version" != "$project_version" ]; then
     echo "Unity version mismatch: project requires $project_version, but $unity_app reports $unity_version." >&2
     exit 1
   fi

   mkdir -p "$validation_worktree/Logs"
   compile_log="$validation_worktree/Logs/SwarmAndMergeUnityCompile.log"
   set +e
   "$unity_bin" -batchmode -nographics -quit \
     -projectPath "$validation_worktree" \
     -executeMethod PlayerSpriteResourceValidator.ValidateLevelGeneration \
     -logFile "$compile_log"
   compile_status=$?
   set -e
   if [ "$compile_status" -ne 0 ] ||
      grep -Eq 'error CS[0-9]+|Script compilation failed|Compilation failed|Missing player animation sprite|Level1 scene validation failed' "$compile_log" ||
      ! grep -Fq 'Validated all nine player animation sprites.' "$compile_log" ||
      ! grep -Fq 'Validated Level1 castle entrance, background, floor, aligned sewer-grate sprites, five moving lava hazards, and 16 smoking sewer vents.' "$compile_log"; then
     echo "Unity validation failed; inspect $compile_log" >&2
     exit 1
   fi

   tracked_changes="$(git -C "$validation_worktree" diff --name-only)"
   unexpected_changes=""
   if [ -n "$tracked_changes" ]; then
     unexpected_changes="$(printf '%s\n' "$tracked_changes" | grep -Ev '^(\.vscode/settings\.json|Assembly-CSharp(-Editor)?\.csproj$|Logs/.*|Temp/.*|UserSettings/.*)$' || true)"
   fi
   untracked_changes="$(git -C "$validation_worktree" ls-files --others --exclude-standard)"
   if [ -n "$unexpected_changes" ] || [ -n "$untracked_changes" ]; then
     echo "Unity changed project files outside generated settings/logs/temp files:" >&2
     printf '%s\n%s\n' "$unexpected_changes" "$untracked_changes" >&2
     exit 1
   fi
   ```

   Exige la versión exacta de Unity declarada por el proyecto, código de salida cero, los marcadores `Validated all nine player animation sprites.` y `Validated Level1 castle entrance, background, floor, aligned sewer-grate sprites, five moving lava hazards, and 16 smoking sewer vents.` en el log, y ausencia de errores de compilación, sprites, scripts o escena. La validación ejecuta el regenerador de `Level1`, recarga la escena y revisa scripts faltantes. Confirma la puerta cerrada de entrada, el dibujo invisible del límite inicial con su colisionador intacto, las rejillas alineadas con la superficie del suelo, el fondo pixel art interior del castillo, las texturas para el cuerpo y el borde de las plataformas; también los cinco fosos con sprite, `LavaHazard`, trigger y capa de flujo, y las 16 rejillas sin pinchos, cada una con el sprite correcto, `SewerVentHazard`, trigger y tres sprites de humo. Permite únicamente los cambios generados en `.vscode/settings.json`, `Assembly-CSharp*.csproj`, `Logs/`, `Temp/` o `UserSettings/`. Si Unity de esa versión no está disponible, falta un sprite o componente, aparece un error o cambia cualquier otro archivo —incluidos recursos y escenas—, detente y conserva ambos worktrees para inspección. La validación usa el árbol exacto que se mergeará sin permitir que Unity altere el índice candidato; `/build-and-play` prueba el `HEAD` de la rama activa, pero no sustituye esta validación. El chequeo de espacios finales excluye `.asset`, `.unity` y `.meta`, cuyos campos YAML vacíos Unity serializa con espacios; estos archivos quedan cubiertos por la revisión completa y la validación Unity. No prepares archivos generados por Unity ni declares validaciones que no ejecutaste.
8. Antes de confirmar, comprueba que el árbol del índice coincide exactamente con el árbol de `$source_sha`: `git -C "$merge_worktree" write-tree` debe coincidir con `git -C "$repo_root" rev-parse "$source_sha^{tree}"`. Si difieren, detente y conserva el worktree. Ejecuta `git -C "$merge_worktree" diff --cached --check -- . ':(exclude,glob)**/*.asset' ':(exclude,glob)**/*.unity' ':(exclude,glob)**/*.meta'`, confirma el merge desde ese worktree con el trailer indicado en el paso 2 y guarda `merge_sha="$(git -C "$merge_worktree" rev-parse HEAD)"`. Comprueba con `git -C "$merge_worktree" rev-parse "$merge_sha^1"` y `git -C "$merge_worktree" rev-parse "$merge_sha^2"` que sus padres son, respectivamente, `$base_sha` y `$source_sha`; si no, no empujes.
9. Ejecuta `git -C "$repo_root" fetch origin +refs/heads/develop:refs/remotes/origin/develop` y comprueba que `origin/develop` sigue en `$base_sha`. Si cambió, no empujes: informa de la nueva referencia y detente para repetir las revisiones sobre esa base.
10. Empuja explícitamente el SHA validado desde el worktree temporal con `git -C "$merge_worktree" push origin "$merge_sha:refs/heads/develop"`; nunca uses `HEAD` del worktree del usuario. Si el push falla, conserva el worktree temporal y comunica el error. Si funciona, vuelve a ejecutar `git -C "$repo_root" fetch origin +refs/heads/develop:refs/remotes/origin/develop` y verifica con `git -C "$repo_root" merge-base --is-ancestor "$merge_sha" origin/develop` que el commit remoto de merge quedó publicado.
11. Solo tras verificar el push, retira ambos worktrees con `git -C "$repo_root" worktree remove --force "$validation_worktree"` y `git -C "$repo_root" worktree remove --force "$merge_worktree"`, y elimina `$merge_root` si queda vacío. Si el merge o el push no se completan, conserva ambos worktrees y proporciona sus rutas.

Al terminar, informa de la rama de origen, los commits integrados, el SHA del merge, las revisiones y comprobaciones realizadas, y si `origin/develop` quedó actualizado.
