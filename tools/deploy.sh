#!/usr/bin/env bash
# Builds ProLeak against a Legion TD 2 install's own game assemblies and installs that build into
# it, as install.sh installs a release (BepInEx too when the game has none).
# Usage: tools/deploy.sh [--print] [GAME_DIR]
#   GAME_DIR  the game folder; without it, the one Steam's libraries hold, as install.sh finds it
#   --print   prints the game folder, its assemblies folder and the version, and builds nothing
# The build's version is one patch past the newest v* tag, with -dev (v0.1.0 gives 0.1.1-dev):
# ProLeak's update at start replaces it only once a newer release is out.
set -euo pipefail
root=$(cd "$(dirname "$0")/.." && pwd)

print=0
if [ "${1:-}" = "--print" ]; then print=1; shift; fi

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

game=${1:-}
if [ -z "$game" ]; then
  game=$(find_game) || { echo "deploy: Legion TD 2 is in none of Steam's libraries; pass its folder" >&2; exit 1; }
fi
[ -f "$game/Legion TD 2.exe" ] || { echo "deploy: $game holds no Legion TD 2.exe" >&2; exit 1; }
managed="$game/Legion TD 2_Data/Managed"
[ -f "$managed/Assembly-CSharp.dll" ] || { echo "deploy: $managed holds no Assembly-CSharp.dll" >&2; exit 1; }

latest=$(git -C "$root" tag --list 'v[0-9]*' --sort=-version:refname | head -n1)
core=$(printf '%s\n' "${latest#v}" | grep -Eo '^[0-9]+\.[0-9]+\.[0-9]+' || echo 0.0.0)
version="${core%.*}.$(( ${core##*.} + 1 ))-dev"

if [ $print = 1 ]; then
  printf 'game: %s\nassemblies: %s\nversion: %s\n' "$game" "$managed" "$version"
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
