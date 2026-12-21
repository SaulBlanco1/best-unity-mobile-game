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
5. Lanza en paralelo dos revisiones independientes, de solo lectura, con los agentes `code-review` y `rubber-duck`. Ambos deben revisar el diff completo y la intención del cambio; no dividas archivos, áreas ni subsistemas entre ellos y no les pidas que editen. Espera ambos resultados. Si cualquiera identifica un problema relevante, un bloqueo o una discrepancia que no puedas resolver con evidencia, detente antes del merge y resume los hallazgos.
6. Crea un directorio temporal y añade allí un worktree detached basado exactamente en el SHA de `origin/develop` guardado en el paso 3. En ese worktree ejecuta `git merge --no-ff --no-commit <SHA-origen>`. Si hay conflictos, detente, no los resuelvas y deja el worktree para inspección; informa de su ruta.
7. Ejecuta en el worktree temporal las pruebas o comprobaciones pertinentes para los cambios revisados. Si fallan, detente. No declares validado aquello que no hayas ejecutado y no prepares cambios generados por las pruebas.
8. Antes de confirmar el merge, verifica que el índice contiene el resultado del merge y no incluye cambios ajenos. Crea el commit de merge con un mensaje claro y el trailer indicado en el paso 2.
9. Vuelve a ejecutar el fetch del paso 3 y comprueba que `origin/develop` no avanzó desde el SHA base guardado. Si cambió, no empujes: informa de la nueva referencia y detente para repetir las revisiones sobre esa base.
10. Empuja el commit de merge con `git push origin HEAD:refs/heads/develop`, sin fuerza. Si el push falla, conserva el worktree temporal y comunica el error. Si funciona, vuelve a actualizar `origin/develop` y verifica que el commit de merge sea ancestro de la referencia remota.
11. Retira el worktree temporal solo si el merge se completó, el push quedó verificado y el worktree está limpio. Si no, consérvalo y proporciona su ruta.

Al terminar, informa de la rama de origen, los commits integrados, el SHA del merge, las revisiones y comprobaciones realizadas, y si `origin/develop` quedó actualizado.
