#!/usr/bin/env bash
# Builds the game assemblies ProLeak.Game compiles against from their declarations in refs/stubs,
# into refs/ or the given directory.
# --write [game dir] regenerates refs/stubs from the stripped assemblies in refs/ and the installed
# game, then checks that ProLeak.Game built against the stubs is identical to ProLeak.Game built
# against the stripped assemblies.
set -euo pipefail

root=$(cd "$(dirname "$0")/.." && pwd)
cd "$root"
tool=(dotnet run -c Release --project tools/GameStubs --)

if [ "${1:-}" != --write ]; then
  "${tool[@]}" build refs/stubs "${1:-refs}"
  exit 0
fi
shift

game=${1:-${LTD2_DIR:-$HOME/.local/share/Steam/steamapps/common/Legion TD 2}}
managed="$game/Legion TD 2_Data/Managed"
[ -d "$managed" ] || { echo "game-stubs: no Managed folder under $game" >&2; exit 1; }

# Debug information records each reference's MVID, which the stubs cannot share; the two builds
# differ in configuration name only, which the configuration attribute would record.
flags=(-v q -p:Optimize=true -p:DebugType=none -p:GenerateAssemblyConfigurationAttribute=false)
dotnet build src/ProLeak.Game -c StubsSource "${flags[@]}" >/dev/null
source_dll=src/ProLeak.Game/bin/StubsSource/netstandard2.1/ProLeak.Game.dll
"${tool[@]}" write refs "$managed" refs/stubs "$source_dll"

"${tool[@]}" build refs/stubs obj/game-stubs >/dev/null
dotnet build src/ProLeak.Game -c StubsCheck "${flags[@]}" -p:GameAssembliesDir="$root/obj/game-stubs/" >/dev/null
if ! cmp -s "$source_dll" src/ProLeak.Game/bin/StubsCheck/netstandard2.1/ProLeak.Game.dll; then
  echo "game-stubs: ProLeak.Game built against refs/stubs differs from the build against the game's assemblies" >&2
  exit 1
fi
echo "game-stubs: wrote refs/stubs; ProLeak.Game builds identically against them"
