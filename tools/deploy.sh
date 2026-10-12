#!/usr/bin/env bash
# Builds ProLeak against a Legion TD 2 install's own game assemblies and installs that build into
# it, as install.sh installs a release (BepInEx too when the game has none). It leaves the
# player's settings (ProLeak/config) as they are unless --config gives new ones.
# Usage: tools/deploy.sh [--print] [--plugins LIST] [--config PATH] [GAME_DIR]
#   GAME_DIR        the game folder; without it, the one Steam's libraries hold, as install.sh
#                   finds it
#   --plugins LIST  plugin folders to install with it, as a JSON list of paths (["a", "/b"]) or
#                   one path; each goes to ProLeak/plugins/<its id>, without hidden files
#   --config PATH   a settings file, or a folder of them, put in ProLeak/config in place of the
#                   files of the same name
#   --print         prints what it would build and install, and builds nothing
# Relative paths start from the folder it runs in. The build's version is one patch past the
# newest v* tag, with -dev (v0.1.0 gives 0.1.1-dev): ProLeak's update at start replaces it only
# once a newer release is out. Git is only read, never written.
set -euo pipefail
root=$(cd "$(dirname "$0")/.." && pwd)

print=0 plugins_list="" config="" game=""
while [ $# -gt 0 ]; do
  case $1 in
    --print) print=1; shift ;;
    --plugins) plugins_list=${2?--plugins LIST}; shift 2 ;;
    --config) config=${2:?--config PATH}; shift 2 ;;
    -*) echo "deploy: unknown option $1" >&2; exit 2 ;;
    *) [ -z "$game" ] || { echo "deploy: one game folder at most" >&2; exit 2; }; game=$1; shift ;;
  esac
done

# The same libraries, in the same order, as install.sh's find_game.
find_game() {
  local vdf lib
  for vdf in "$HOME/.steam/steam/steamapps/libraryfolders.vdf" \
             "$HOME/.local/share/Steam/steamapps/libraryfolders.vdf" \
             "$HOME/.var/app/com.valvesoftware.Steam/.local/share/Steam/steamapps/libraryfolders.vdf"; do
    [ -f "$vdf" ] || continue
    while IFS= read -r lib; do
      if [ -f "$lib/steamapps/common/Legion TD 2/Legion TD 2.exe" ]; then
        echo "$lib/steamapps/common/Legion TD 2"
        return 0
      fi
    done < <(grep -oE '"path"[[:space:]]+"[^"]+"' "$vdf" | sed -E 's/.*"([^"]+)"$/\1/')
  done
  return 1
}

if [ -z "$game" ]; then
  game=$(find_game) || { echo "deploy: Legion TD 2 is in none of Steam's libraries; pass its folder" >&2; exit 1; }
fi
[ -f "$game/Legion TD 2.exe" ] || { echo "deploy: $game holds no Legion TD 2.exe" >&2; exit 1; }
managed="$game/Legion TD 2_Data/Managed"
[ -f "$managed/Assembly-CSharp.dll" ] || { echo "deploy: $managed holds no Assembly-CSharp.dll" >&2; exit 1; }

# The plugin folders, each with the id its plugin.yml gives, checked before anything is built.
paths=$(python3 - "$plugins_list" <<'PY'
import json
import sys

raw = sys.argv[1].strip()
if raw:
    try:
        items = json.loads(raw) if raw.startswith("[") else [raw]
    except ValueError as error:
        sys.exit(f"deploy: the plugin list is no JSON list of paths: {error}")
    if not isinstance(items, list) or not all(isinstance(i, str) and i.strip() and "\n" not in i for i in items):
        sys.exit("deploy: the plugin list is no JSON list of paths")
    print("\n".join(items))
PY
)
plugin_dirs=() plugin_ids=()
if [ -n "$paths" ]; then
  while IFS= read -r path; do
    dir=$(cd "$path" 2>/dev/null && pwd) || { echo "deploy: no plugin folder at $path" >&2; exit 1; }
    [ -f "$dir/plugin.yml" ] || { echo "deploy: $dir holds no plugin.yml" >&2; exit 1; }
    id=$(sed -n -E "s/^id:[[:space:]]*[\"']?([^\"'[:space:]#]+).*/\1/p" "$dir/plugin.yml" | head -n1)
    if [ ${#id} -gt 64 ] || ! printf '%s\n' "$id" | grep -Eqx '[a-z0-9]+([.-][a-z0-9]+)*'; then
      echo "deploy: $dir/plugin.yml has no valid id" >&2; exit 1
    fi
    for seen in "${plugin_ids[@]+"${plugin_ids[@]}"}"; do
      [ "$seen" != "$id" ] || { echo "deploy: two plugin folders have the id $id" >&2; exit 1; }
    done
    plugin_dirs+=("$dir") plugin_ids+=("$id")
  done <<< "$paths"
fi

config_files=()
if [ -n "$config" ]; then
  if [ -f "$config" ]; then
    config_files=("$(cd "$(dirname "$config")" && pwd)/$(basename "$config")")
  elif [ -d "$config" ]; then
    while IFS= read -r f; do config_files+=("$f"); done < <(find "$(cd "$config" && pwd)" -maxdepth 1 -type f ! -name '.*' | sort)
    [ ${#config_files[@]} -gt 0 ] || { echo "deploy: $config holds no settings file" >&2; exit 1; }
  else
    echo "deploy: no settings file or folder at $config" >&2; exit 1
  fi
fi

latest=$(git -C "$root" tag --list 'v[0-9]*' --sort=-version:refname | head -n1)
core=$(printf '%s\n' "${latest#v}" | grep -Eo '^[0-9]+\.[0-9]+\.[0-9]+' || echo 0.0.0)
version="${core%.*}.$(( ${core##*.} + 1 ))-dev"

if [ $print = 1 ]; then
  printf 'game: %s\nassemblies: %s\nversion: %s\n' "$game" "$managed" "$version"
  for i in "${!plugin_ids[@]}"; do printf 'plugin: %s from %s\n' "${plugin_ids[$i]}" "${plugin_dirs[$i]}"; done
  for f in "${config_files[@]+"${config_files[@]}"}"; do printf 'config: %s from %s\n' "$(basename "$f")" "$f"; done
  exit 0
fi

pin() { python3 "$root/tools/pin.py" "$1"; }
cd "$root"
mkdir -p dist/deploy
find dist/deploy -maxdepth 1 -type f -name 'ProLeak_*.zip' -delete
GameAssembliesDir="$managed/" tools/package.sh "$version" dist/deploy
# install.sh reads BepInEx from here too when the game has none yet; it checks the pinned sum.
if [ ! -f "$game/winhttp.dll" ]; then
  bepinex=$(pin bepinex)
  cache="${XDG_CACHE_HOME:-$HOME/.cache}/proleak"
  mkdir -p "$cache"
  zip="$cache/BepInEx_win_x64_$bepinex.zip"
  [ -f "$zip" ] || curl -fsSL -o "$zip" "https://github.com/BepInEx/BepInEx/releases/download/v$bepinex/BepInEx_win_x64_$bepinex.zip"
  cp "$zip" dist/deploy/bepinex.zip
fi
PROLEAK_OFFLINE_DIR="$root/dist/deploy" bash install.sh --game "$game" --version "v$version"

# Each id was checked above, so each copy lands in a folder of its own under ProLeak/plugins.
for i in "${!plugin_ids[@]}"; do
  rsync -a --delete --exclude '.*' --exclude '__pycache__' "${plugin_dirs[$i]}/" "$game/ProLeak/plugins/${plugin_ids[$i]}/"
  echo "deploy: plugin ${plugin_ids[$i]} installed from ${plugin_dirs[$i]}"
done
for f in "${config_files[@]+"${config_files[@]}"}"; do
  cp "$f" "$game/ProLeak/config/"
  echo "deploy: ProLeak/config/$(basename "$f") replaced from $f"
done
