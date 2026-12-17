#!/usr/bin/env bash
# Regenerates refs/ from a local game install: strips method bodies and keeps visibility as is.
# The game's Mono refuses access to private members at run time, so code must not compile against them.
# --assemblies writes the stripped assemblies only. The full run also rewrites refs/stubs (tools/game-stubs.sh).
# Usage: tools/make-refs.sh [--assemblies] GAME_DIR
set -euo pipefail

only_assemblies=
if [ "${1:-}" = --assemblies ]; then only_assemblies=1; shift; fi

root=$(cd "$(dirname "$0")/.." && pwd)
game=${1:?usage: make-refs.sh [--assemblies] GAME_DIR}
managed="$game/Legion TD 2_Data/Managed"
[ -d "$managed" ] || { echo "make-refs: no Managed folder under $game" >&2; exit 1; }

assemblies=(
  Assembly-CSharp Assembly-CSharp-firstpass Natives GameData CoherentUIGTNet
  UnityEngine UnityEngine.CoreModule UnityEngine.PhysicsModule
  UnityEngine.AudioModule UnityEngine.UnityWebRequestModule UnityEngine.UnityWebRequestAudioModule
  UnityEngine.InputLegacyModule UnityEngine.TextRenderingModule UnityEngine.UI
  Unity.TextMeshPro Unity.PopcornFX.Runtime UnityEngine.AssetBundleModule UnityEngine.TerrainModule
  UnityEngine.ImageConversionModule UnityEngine.UIModule com.rlabrecque.steamworks.net
)

cd "$root"
dotnet tool restore >/dev/null
work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT
mkdir -p "$work/stripped"

inputs=()
for a in "${assemblies[@]}"; do inputs+=("$managed/$a.dll"); done
dotnet refasmer --all -c -O "$work/stripped" "${inputs[@]}"
mkdir -p refs
rm -f refs/*.dll
cp "$work/stripped/"*.dll refs/
if [ -n "$only_assemblies" ]; then
  echo "make-refs: wrote ${#assemblies[@]} assemblies"
  exit 0
fi

dotnet run -c Release --project tools/MessageTable -- "$managed/Natives.dll" refs/messages.tsv.new
mv refs/messages.tsv.new refs/messages.tsv
version=$(tr -d '\r\n' < "$game/gameversion.txt")
printf '%s\n' "$version" > refs/VERSION
sed -i "s/^game: .*/game: \"$version\"/" versions.yml
echo "make-refs: wrote ${#assemblies[@]} assemblies for game $version"
dotnet run --project tools/CatalogDump -- refs catalog/events.json
python3 tools/gen_python_catalog.py
# The surface ProLeak depends on, from the real assemblies and ProLeak.Game built against the new refs.
dotnet build src/ProLeak.Game -c Debug -v q >/dev/null
dotnet run --project tools/Fingerprints -- "$managed" src/ProLeak.Game/bin/Debug/netstandard2.1/ProLeak.Game.dll refs catalog
# The values the docs show from the game's code (the Mastermind draw's tables, the powerful mercenaries).
dotnet run --project tools/GameTables -- "$game" docs/game-tables.json
# The ids the game ids page lists.
dotnet run --project tools/GameIds -- "$game" docs/game-ids.json
tools/game-stubs.sh --write "$game"
