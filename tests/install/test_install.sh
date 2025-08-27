#!/usr/bin/env bash
# Installs from local zips into a fake game folder, then uninstalls. Runs install.sh, and
# install.ps1 too when pwsh is on PATH (or named by PWSH). Only the CPython and BepInEx
# zips are downloaded, once, into the package cache.
set -euo pipefail
root=$(cd "$(dirname "$0")/../.." && pwd)
work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT
pwsh=${PWSH:-$(command -v pwsh || true)}

"$root/tools/package.sh" 0.0.0-test "$work/dist" >/dev/null
bep=$(python3 "$root/tools/pin.py" bepinex)
cache="${XDG_CACHE_HOME:-$HOME/.cache}/proleak"
bepzip="$cache/BepInEx_win_x64_$bep.zip"
[ -f "$bepzip" ] || curl -fsSL -o "$bepzip" "https://github.com/BepInEx/BepInEx/releases/download/v$bep/BepInEx_win_x64_$bep.zip"
cp "$bepzip" "$work/dist/bepinex.zip"

# A tampered copy of each download.
mkdir -p "$work/bad-proleak" "$work/bad-bepinex"
cp "$work/dist/"* "$work/bad-proleak/"
cp "$work/dist/"* "$work/bad-bepinex/"
echo tampered >> "$work/bad-proleak/ProLeak_0.0.0-test.zip"
echo tampered >> "$work/bad-bepinex/bepinex.zip"

run() {   # run sh|ps1 ARGS...
  local kind=$1; shift
  if [ "$kind" = sh ]; then
    "$root/install.sh" "$@"
  else
    local args=()
    while [ $# -gt 0 ]; do
      case $1 in
        --game) args+=(-Game "$2"); shift 2 ;;
        --version) args+=(-Version "$2"); shift 2 ;;
        --uninstall) args+=(-Uninstall); shift ;;
        --purge) args+=(-Purge); shift ;;
      esac
    done
    "$pwsh" -NoProfile -NonInteractive -File "$root/install.ps1" "${args[@]}"
  fi
}

check() {   # check sh|ps1
  local kind=$1 game="$work/$1/Legion TD 2"
  mkdir -p "$game/Legion TD 2_Data"
  touch "$game/Legion TD 2.exe"

  for bad in bad-proleak bad-bepinex; do
    if PROLEAK_OFFLINE_DIR="$work/$bad" run "$kind" --game "$game" --version 0.0.0-test >/dev/null 2>&1; then
      echo "$kind: $bad was accepted" >&2; exit 1
    fi
    test ! -e "$game/BepInEx/plugins/ProLeak"
    test ! -e "$game/winhttp.dll"
  done

  PROLEAK_OFFLINE_DIR="$work/dist" run "$kind" --game "$game" --version 0.0.0-test >/dev/null
  test -f "$game/winhttp.dll"
  test -f "$game/BepInEx/core/BepInEx.dll"
  test -f "$game/BepInEx/plugins/ProLeak/ProLeak.Game.dll"
  test -f "$game/ProLeak/lib/proleak/__init__.py"
  test -f "$game/ProLeak/python/python312._pth"
  grep -q "HideManagerGameObject = true" "$game/BepInEx/config/BepInEx.cfg"
  mkdir -p "$game/ProLeak/plugins/mine" && touch "$game/ProLeak/plugins/mine/plugin.yml"
  touch "$game/ProLeak/lib/proleak/stale.py"
  sed -i 's/^HideManagerGameObject = true/HideManagerGameObject = false/' "$game/BepInEx/config/BepInEx.cfg"

  # Again over an existing install: an upgrade in place.
  PROLEAK_OFFLINE_DIR="$work/dist" run "$kind" --game "$game" --version 0.0.0-test >/dev/null
  grep -q "HideManagerGameObject = true" "$game/BepInEx/config/BepInEx.cfg"
  test ! -e "$game/ProLeak/lib/proleak/stale.py"
  grep -qx "winhttp.dll" "$game/ProLeak/.installed"

  run "$kind" --game "$game" --uninstall >/dev/null
  test ! -e "$game/BepInEx/plugins/ProLeak"
  test ! -e "$game/BepInEx/core"
  test ! -e "$game/winhttp.dll"
  test -f "$game/ProLeak/plugins/mine/plugin.yml"
  test -f "$game/BepInEx/config/BepInEx.cfg"
  test -f "$game/Legion TD 2.exe"

  run "$kind" --game "$game" --uninstall --purge >/dev/null
  test ! -e "$game/ProLeak"
  echo "install test ($kind): PASS"
}

# BepInEx that was there first stays on uninstall, and its config gets its own value back.
kept="$work/kept/Legion TD 2"
mkdir -p "$kept/BepInEx/core"
touch "$kept/Legion TD 2.exe" "$kept/winhttp.dll" "$kept/BepInEx/core/BepInEx.dll"
PROLEAK_OFFLINE_DIR="$work/dist" "$root/install.sh" --game "$kept" --version 0.0.0-test >/dev/null
"$root/install.sh" --game "$kept" --uninstall >/dev/null
test -f "$kept/winhttp.dll"
test -f "$kept/BepInEx/core/BepInEx.dll"

check sh
if [ -n "$pwsh" ]; then check ps1; else echo "install test (ps1): skipped, no pwsh"; fi
echo "install test: PASS"
