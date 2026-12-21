#!/bin/sh
set -eu

repo_root="${1:-$(git rev-parse --show-toplevel)}"
repo_root="$(git -C "$repo_root" rev-parse --show-toplevel)"
skill_dir="$(CDPATH= cd -- "$(dirname -- "$0")" && pwd)"

if [ ! -f "$repo_root/ProjectSettings/ProjectVersion.txt" ] || [ ! -d "$repo_root/Assets/Platformer" ]; then
    echo "Expected the best-unity-mobile-game Unity project root; got: $repo_root" >&2
    exit 1
fi

origin_url="$(git -C "$repo_root" remote get-url origin)"
case "$origin_url" in
    https://github.com/SaulBlanco1/best-unity-mobile-game|https://github.com/SaulBlanco1/best-unity-mobile-game.git|git@github.com:SaulBlanco1/best-unity-mobile-game.git|ssh://git@github.com/SaulBlanco1/best-unity-mobile-game.git)
        ;;
    *)
        echo "Unexpected origin URL for the Unity playtest: $origin_url" >&2
        exit 1
        ;;
esac

source_branch="$(git -C "$repo_root" branch --show-current)"
if [ -z "$source_branch" ]; then
    echo "BuildAndPlay must be run from a named branch, not detached HEAD." >&2
    exit 1
fi
source_commit="$(git -C "$repo_root" rev-parse HEAD)"

temporary_root="${TMPDIR:-/tmp}"
worktree_path="$(mktemp -d "${temporary_root%/}/build-and-play.XXXXXX")"
if ! git -C "$repo_root" worktree add --detach "$worktree_path" "$source_commit"; then
    echo "Could not create an isolated worktree for $source_branch at $worktree_path" >&2
    exit 1
fi

launcher_path="$worktree_path/Assets/Platformer/Editor/BuildAndPlayLauncher.cs"
if [ -e "$launcher_path" ]; then
    echo "A playtest launcher already exists in the test worktree: $launcher_path" >&2
    echo "Playtest worktree: $worktree_path" >&2
    exit 1
fi
if ! cp "$skill_dir/BuildAndPlayLauncher.cs" "$launcher_path"; then
    echo "Could not install the playtest launcher: $launcher_path" >&2
    echo "Playtest worktree: $worktree_path" >&2
    exit 1
fi

level_scene_path="$worktree_path/Assets/Platformer/Scenes/Level1.unity"
if [ ! -f "$level_scene_path" ]; then
    echo "Required playtest scene is missing: $level_scene_path" >&2
    echo "Playtest worktree: $worktree_path" >&2
    exit 1
fi

player_sprites_path="$worktree_path/Assets/Platformer/Art/Resources/PlayerSprites"
for sprite_name in \
    GamerPlayerIdle.png \
    GamerPlayerWalk_0.png GamerPlayerWalk_1.png GamerPlayerWalk_2.png GamerPlayerWalk_3.png \
    GamerPlayerJump_0.png GamerPlayerJump_1.png GamerPlayerJump_2.png GamerPlayerJump_3.png; do
    if [ ! -f "$player_sprites_path/$sprite_name" ]; then
        echo "Required player sprite is missing: $player_sprites_path/$sprite_name" >&2
        echo "Playtest worktree: $worktree_path" >&2
        exit 1
    fi
done

project_version="$(sed -n 's/^m_EditorVersion: //p' "$worktree_path/ProjectSettings/ProjectVersion.txt")"
if ! printf '%s\n' "$project_version" | grep -Eq '^[0-9]+(\.[0-9]+){2}[abfp][0-9]+$'; then
    echo "Could not parse a safe Unity Editor version from ProjectVersion.txt: $project_version" >&2
    echo "Playtest worktree: $worktree_path" >&2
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
            *)
                echo "UNITY_EDITOR must point to a Unity.app or its Contents/MacOS/Unity executable." >&2
                exit 1
                ;;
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
    echo "Unity $project_version is not installed at $unity_app. Set UNITY_EDITOR to its Unity.app path." >&2
    echo "Playtest worktree: $worktree_path" >&2
    exit 1
fi

if ! unity_version="$(/usr/libexec/PlistBuddy -c 'Print :CFBundleVersion' "$unity_app/Contents/Info.plist")"; then
    echo "Could not read the Unity Editor version from $unity_app/Contents/Info.plist." >&2
    echo "Playtest worktree: $worktree_path" >&2
    exit 1
fi
if [ "$unity_version" != "$project_version" ]; then
    echo "Unity version mismatch: project requires $project_version, but $unity_app reports $unity_version." >&2
    echo "Playtest worktree: $worktree_path" >&2
    exit 1
fi

if ! command -v open >/dev/null 2>&1; then
    echo "The macOS 'open' command is required to launch Unity interactively." >&2
    exit 1
fi

mkdir -p "$worktree_path/Logs"
compile_log="$worktree_path/Logs/BuildAndPlayCompile.log"
set +e
"$unity_bin" -batchmode -nographics -quit -projectPath "$worktree_path" \
    -executeMethod BuildAndPlayLauncher.ValidatePlayerSprites \
    -logFile "$compile_log"
compile_status=$?
set -e

compile_errors="$(grep -E 'error CS[0-9]+|Script compilation failed|Compilation failed|Missing player animation sprite' "$compile_log" || true)"
compile_success="$(grep -F 'Validated all nine player animation sprites.' "$compile_log" || true)"
if [ "$compile_status" -ne 0 ] || [ -n "$compile_errors" ] || [ -z "$compile_success" ]; then
    echo "Unity compilation/import failed for $source_branch ($source_commit)." >&2
    echo "Unity exit code: $compile_status" >&2
    if [ -n "$compile_errors" ]; then
        printf '%s\n' "$compile_errors" >&2
    fi
    if [ -z "$compile_success" ]; then
        echo "Unity did not confirm that all player sprites loaded." >&2
    fi
    echo "Full log: $compile_log" >&2
    echo "Playtest worktree: $worktree_path" >&2
    exit 1
fi

gui_log="$worktree_path/Logs/BuildAndPlayPlaytest.log"
if ! open -n -a "$unity_app" --args \
    -projectPath "$worktree_path" \
    -executeMethod BuildAndPlayLauncher.OpenLevelAndPlay \
    -logFile "$gui_log"; then
    echo "Unity could not be launched for the playtest." >&2
    echo "Playtest worktree: $worktree_path" >&2
    exit 1
fi

playmode_started=0
elapsed=0
playtest_error_pattern='Could not find the platformer test scene|Could not open the platformer test scene|Missing player idle sprite|Missing player animation sprite'
while [ "$elapsed" -lt 300 ]; do
    if [ -f "$gui_log" ] && grep -Eq "$playtest_error_pattern" "$gui_log"; then
        echo "Unity could not start a valid Level1 playtest; inspect $gui_log" >&2
        echo "Playtest worktree: $worktree_path" >&2
        exit 1
    fi
    if [ -f "$gui_log" ] && grep -Fq 'BuildAndPlay entered Play Mode.' "$gui_log"; then
        playmode_started=1
        break
    fi
    sleep 1
    elapsed=$((elapsed + 1))
done

if [ "$playmode_started" -ne 1 ]; then
    echo "Unity did not confirm Play Mode within 300 seconds; inspect $gui_log" >&2
    echo "Playtest worktree: $worktree_path" >&2
    exit 1
fi

confirmation_elapsed=0
while [ "$confirmation_elapsed" -lt 5 ]; do
    if [ -f "$gui_log" ] && grep -Eq "$playtest_error_pattern" "$gui_log"; then
        echo "Unity reported an error after entering Play Mode; inspect $gui_log" >&2
        echo "Playtest worktree: $worktree_path" >&2
        exit 1
    fi
    sleep 1
    confirmation_elapsed=$((confirmation_elapsed + 1))
done

if [ -f "$gui_log" ] && grep -Eq "$playtest_error_pattern" "$gui_log"; then
    echo "Unity reported an error after entering Play Mode; inspect $gui_log" >&2
    echo "Playtest worktree: $worktree_path" >&2
    exit 1
fi

printf 'BuildAndPlay opened %s at %s\n' "$source_branch" "$source_commit"
printf 'Playtest worktree: %s\n' "$worktree_path"
printf 'Compile log: %s\n' "$compile_log"
printf 'Play Mode log: %s\n' "$gui_log"
