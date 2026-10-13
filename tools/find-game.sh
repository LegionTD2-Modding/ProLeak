#!/usr/bin/env bash
# Prints the Legion TD 2 folder Steam's libraries hold, as install.sh finds it; fails without one.
# Usage: tools/find-game.sh
set -euo pipefail

# The same libraries, in the same order, as install.sh's find_game.
for vdf in "$HOME/.steam/steam/steamapps/libraryfolders.vdf" \
           "$HOME/.local/share/Steam/steamapps/libraryfolders.vdf" \
           "$HOME/.var/app/com.valvesoftware.Steam/.local/share/Steam/steamapps/libraryfolders.vdf"; do
  [ -f "$vdf" ] || continue
  while IFS= read -r lib; do
    if [ -f "$lib/steamapps/common/Legion TD 2/Legion TD 2.exe" ]; then
      echo "$lib/steamapps/common/Legion TD 2"
      exit 0
    fi
  done < <(grep -oE '"path"[[:space:]]+"[^"]+"' "$vdf" | sed -E 's/.*"([^"]+)"$/\1/')
done
echo "find-game: Legion TD 2 is in none of Steam's libraries; pass its folder (GAME=...)" >&2
exit 1
