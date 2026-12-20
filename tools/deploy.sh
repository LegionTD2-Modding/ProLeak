#!/usr/bin/env bash
# Builds ProLeak against a Legion TD 2 install's own game assemblies and installs that build into
# it, as install.sh installs a release (BepInEx too when the game has none). It leaves the
# player's settings (ProLeak/config) as they are unless --config gives new ones.
# Usage: tools/deploy.sh [--print] [--plugins LIST] [--config PATH] [--tags DIR] [GAME_DIR]
#   GAME_DIR        the game folder; without it, the one Steam's libraries hold
#                   (tools/find-game.sh)
#   --plugins LIST  plugin folders to install with it, as a JSON list of paths (["a", "/b"]) or
#                   one path; each goes to ProLeak/plugins/<its id>: the files git tracks in a
#                   plugin git tracks (as they are on disk), else its files but hidden ones
#   --config PATH   a settings file, or a folder of them, put in ProLeak/config in place of the
#                   files of the same name
#   --tags DIR      the git checkout whose v* tags give the version in place of this tree's
#                   (it must hold one)
#   --print         prints what it would build and install, and builds nothing
# Relative paths start from the folder it runs in. The build's version is the release it leads to,
# with -dev: one patch past the newest v* tag (v0.1.0 gives 0.1.1-dev, no tag gives 0.0.1-dev),
# raised to the lowest version each plugin's proleak: range accepts (>=0.8.0 gives 0.8.0-dev), so
# that the plugins installed with it, and those the game already holds, run on it. ProLeak's update at start replaces it only once a
# newer release is out.
# Git is only read, never written.
set -euo pipefail
root=$(cd "$(dirname "$0")/.." && pwd)

print=0 plugins_list="" config="" tags="" game=""
while [ $# -gt 0 ]; do
  case $1 in
    --print) print=1; shift ;;
    --plugins) plugins_list=${2?--plugins LIST}; shift 2 ;;
    --config) config=${2:?--config PATH}; shift 2 ;;
    --tags) tags=${2:?--tags DIR}; shift 2 ;;
    -*) echo "deploy: unknown option $1" >&2; exit 2 ;;
    *) [ -z "$game" ] || { echo "deploy: one game folder at most" >&2; exit 2; }; game=$1; shift ;;
  esac
done

if [ -z "$game" ]; then
  game=$("$root/tools/find-game.sh") || exit 1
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

latest=$(git -C "${tags:-$root}" tag --list 'v[0-9]*' --sort=-version:refname 2>/dev/null | head -n1 || true)
[ -n "$latest" ] || [ -z "$tags" ] || { echo "deploy: no v* tag in $tags" >&2; exit 1; }
core=$(printf '%s\n' "${latest#v}" | grep -Eo '^[0-9]+\.[0-9]+\.[0-9]+' || true)
core=${core:-0.0.0}
next="${core%.*}.$(( ${core##*.} + 1 ))"
# The lowest release each plugin's proleak: range takes: >=X and ==X give X, >X one patch past it.
floors=$(python3 - "$game/ProLeak/plugins" "${plugin_dirs[@]+"${plugin_dirs[@]}"}" <<'PY'
import glob
import os
import re
import sys

installed = [os.path.dirname(p) for p in glob.glob(os.path.join(glob.escape(sys.argv[1]), "*", "plugin.yml"))]
for folder in installed + sys.argv[2:]:
    with open(folder + "/plugin.yml", encoding="utf-8") as f:
        found = re.search(r"^proleak:[ \t]*[\"']?([^\"'#\n]*)", f.read(), re.M)
    for op, text in re.findall(r"(>=|<=|==|>|<|=)?\s*(\d+(?:\.\d+){0,2})", found.group(1) if found else ""):
        major, minor, patch = ([int(n) for n in text.split(".")] + [0, 0])[:3]
        if op in ("", ">=", "==", "="):
            print(f"{major}.{minor}.{patch}")
        elif op == ">":
            print(f"{major}.{minor}.{patch + 1}")
PY
)
version="$(printf '%s\n' "$next" $floors | sort -V | tail -n1)-dev"

# The rsync rules that copy only the files git tracks in a plugin folder (each file and the folders
# above it), as an install lays them out: the bundle folder's sources stay out and the bundle built
# from them (tools/build-bundle.sh) goes in; nothing when git tracks no plugin.yml there.
tracked_rules() {
  git -C "$1" ls-files -z -- . 2>/dev/null | python3 -c '
import os, sys
files = [f for f in sys.stdin.buffer.read().decode().split("\0") if f]
if "plugin.yml" not in files:
    sys.exit(0)
sources = [f for f in files if f.startswith("bundle/")]
files = [f for f in files if not f.startswith("bundle/")]
built = os.path.join(sys.argv[1], "plugin.bundle")
if sources and os.path.isfile(built):
    files.append("plugin.bundle")
    newer = [f for f in sources if os.path.isfile(os.path.join(sys.argv[1], f))
             and os.path.getmtime(os.path.join(sys.argv[1], f)) > os.path.getmtime(built)]
    if newer:
        print("deploy: " + built + " is older than " + newer[0] + ": run tools/build-bundle.sh " + sys.argv[1], file=sys.stderr)
elif sources:
    print("deploy: " + sys.argv[1] + " has a bundle folder but no plugin.bundle: run tools/build-bundle.sh " + sys.argv[1], file=sys.stderr)
escape = lambda s: "".join("\\" + c if c in "[]*?\\" else c for c in s)
rules = set()
for f in files:
    parts = f.split("/")
    rules.update("+ /" + escape("/".join(parts[:i])) + "/" for i in range(1, len(parts)))
    rules.add("+ /" + escape(f))
print("\n".join(sorted(rules)))
' "$1"
}

if [ $print = 1 ]; then
  printf 'game: %s\nassemblies: %s\nversion: %s\n' "$game" "$managed" "$version"
  for i in "${!plugin_ids[@]}"; do
    how=""
    [ -z "$(tracked_rules "${plugin_dirs[$i]}")" ] || how=" (the files git tracks)"
    printf 'plugin: %s from %s%s\n' "${plugin_ids[$i]}" "${plugin_dirs[$i]}" "$how"
  done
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
  dir=${plugin_dirs[$i]}
  dest="$game/ProLeak/plugins/${plugin_ids[$i]}/"
  rules=$(tracked_rules "$dir")
  if [ -n "$rules" ]; then
    rsync -a --delete --delete-excluded --filter='merge -' --exclude='*' "$dir/" "$dest" <<< "$rules"
    echo "deploy: plugin ${plugin_ids[$i]} installed from the files git tracks in $dir"
  else
    rsync -a --delete --exclude '.*' --exclude '__pycache__' "$dir/" "$dest"
    echo "deploy: plugin ${plugin_ids[$i]} installed from $dir"
  fi
done
for f in "${config_files[@]+"${config_files[@]}"}"; do
  cp "$f" "$game/ProLeak/config/"
  echo "deploy: ProLeak/config/$(basename "$f") replaced from $f"
done
