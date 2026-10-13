#!/usr/bin/env bash
# Extracts the data of each of the game's maps for the replay harness into DEST/<game version>/<map>/,
# with its rules DLL (server_triggers.dll). Each new build of a map's rules DLL is also kept in
# RULES/<map>/<first 12 hex of its SHA-256>.dll, listed in RULES/<map>/index.txt.
# Usage: tools/extract-map.sh GAME_DIR DEST RULES
set -euo pipefail

game=${1:?usage: extract-map.sh GAME_DIR DEST RULES}
dest=${2:?usage: extract-map.sh GAME_DIR DEST RULES}
rules=${3:?usage: extract-map.sh GAME_DIR DEST RULES}
maps="$game/Legion TD 2_Data/StreamingAssets/Maps"
[ -f "$game/gameversion.txt" ] || { echo "extract-map: no gameversion.txt in $game" >&2; exit 1; }
[ -d "$maps" ] || { echo "extract-map: no maps in $maps" >&2; exit 1; }
version=$(tr -d '[:space:]' < "$game/gameversion.txt")
[ -n "$version" ] || { echo "extract-map: $game/gameversion.txt is empty" >&2; exit 1; }
for zip in "$maps"/*.zip; do
  name=$(basename "$zip" .zip)
  out="$dest/$version/$name"
  mkdir -p "$out"
  # The same game version's map again: its files are written over.
  unzip -oq "$zip" '*.xml' '*.json' -d "$out" || { echo "extract-map: $name has no data files; skipped" >&2; rmdir "$out" 2>/dev/null || true; continue; }
  echo "$version" > "$out/gameversion.txt"
  if unzip -oq "$zip" server_triggers.dll -d "$out" 2>/dev/null && [ -s "$out/server_triggers.dll" ]; then
    hash=$(sha256sum "$out/server_triggers.dll" | cut -c1-12)
    mkdir -p "$rules/$name"
    if [ ! -f "$rules/$name/$hash.dll" ]; then
      cp "$out/server_triggers.dll" "$rules/$name/$hash.dll"
      echo "$(date -u +%Y-%m-%d) $version $hash" >> "$rules/$name/index.txt"
    fi
  fi
  echo "extract-map: game $version map $name in $out"
done
