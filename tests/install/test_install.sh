#!/usr/bin/env bash
# Installs from local zips into a fake game folder, then uninstalls. Runs install.sh, and
# install.ps1 too when pwsh is on PATH (or named by PWSH). Only the CPython and BepInEx
# zips are downloaded, once, into the package cache.
set -euo pipefail
root=$(cd "$(dirname "$0")/../.." && pwd)
work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT
pwsh=${PWSH:-$(command -v pwsh || true)}

# Signed with a throwaway key; verify-release accepts its public key and refuses another.
mkdir -p "$work/key" "$work/other"
openssl genpkey -algorithm RSA -pkeyopt rsa_keygen_bits:3072 -out "$work/key/private.pem" 2>/dev/null
openssl pkey -in "$work/key/private.pem" -pubout -out "$work/key/release.pem"
openssl genpkey -algorithm RSA -pkeyopt rsa_keygen_bits:3072 2>/dev/null | openssl pkey -pubout -out "$work/other/release.pem"
PROLEAK_SIGNING_KEY="$work/key/private.pem" "$root/tools/package.sh" 0.0.0-test "$work/dist" >/dev/null
rm "$work/key/private.pem"
"$root/tools/verify-release.sh" "$work/dist" "$work/key" >/dev/null
if "$root/tools/verify-release.sh" "$work/dist" "$work/other" >/dev/null 2>&1; then
  echo "verify-release accepted a stranger's key" >&2; exit 1
fi
mkdir -p "$work/withpriv"
cp "$work/key/release.pem" "$work/withpriv/"
openssl genpkey -algorithm RSA -pkeyopt rsa_keygen_bits:3072 -out "$work/withpriv/oops.pem" 2>/dev/null
if "$root/tools/verify-release.sh" "$work/dist" "$work/withpriv" >/dev/null 2>&1; then
  echo "verify-release accepted a key folder holding a private key" >&2; exit 1
fi
# release-key.sh: keeps the private key out of the repository and never overwrites a public key.
"$root/tools/release-key.sh" "$work/gen/private.pem" "$work/gen/keys" >/dev/null
test -f "$work/gen/private.pem"
ls "$work/gen/keys/"release-*.pem >/dev/null
if "$root/tools/release-key.sh" "$work/gen/private2.pem" "$work/gen/keys" >/dev/null 2>&1; then
  echo "release-key overwrote a public key" >&2; exit 1
fi
if "$root/tools/release-key.sh" "$root/private.pem" "$work/gen/keys2" >/dev/null 2>&1; then
  rm -f "$root/private.pem"; echo "release-key wrote a private key into the repository" >&2; exit 1
fi
# The build refuses a private key in keys/, so one can never be embedded.
madekeys=0; [ -d "$root/keys" ] || madekeys=1
mkdir -p "$root/keys"
cp "$work/withpriv/oops.pem" "$root/keys/zz-install-test.pem"
trap 'rm -f "$root/keys/zz-install-test.pem"; [ "$madekeys" = 1 ] && rmdir "$root/keys"; rm -rf "$work"' EXIT
if dotnet build -c Release "$root/src/ProLeak.Core/ProLeak.Core.csproj" >/dev/null 2>&1; then
  echo "the build embedded a private key" >&2; exit 1
fi
rm -f "$root/keys/zz-install-test.pem"; [ "$madekeys" = 1 ] && rmdir "$root/keys"
trap 'rm -rf "$work"' EXIT
echo "signing test: PASS"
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
  # Brackets in the Steam library path must not break the PowerShell installer.
  local kind=$1 game="$work/$1 [lib]/Legion TD 2"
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
  test -f "$game/ProLeak/LICENSE"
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
  test ! -e "$game/BepInEx/config/BepInEx.cfg"        # the installer created it
  test -f "$game/Legion TD 2.exe"

  run "$kind" --game "$game" --uninstall --purge >/dev/null
  test ! -e "$game/ProLeak"
  echo "install test ($kind): PASS"
}

# BepInEx that was there first stays on uninstall, and its config gets its own value back.
kept="$work/kept/Legion TD 2"
mkdir -p "$kept/BepInEx/core" "$kept/BepInEx/config"
touch "$kept/Legion TD 2.exe" "$kept/winhttp.dll" "$kept/BepInEx/core/BepInEx.dll"
printf '[Chainloader]\nHideManagerGameObject = false\n' > "$kept/BepInEx/config/BepInEx.cfg"
PROLEAK_OFFLINE_DIR="$work/dist" "$root/install.sh" --game "$kept" --version 0.0.0-test >/dev/null
grep -q "HideManagerGameObject = true" "$kept/BepInEx/config/BepInEx.cfg"
PROLEAK_OFFLINE_DIR="$work/dist" "$root/install.sh" --game "$kept" --version 0.0.0-test >/dev/null
"$root/install.sh" --game "$kept" --uninstall >/dev/null
test -f "$kept/winhttp.dll"
test -f "$kept/BepInEx/core/BepInEx.dll"
grep -q "HideManagerGameObject = false" "$kept/BepInEx/config/BepInEx.cfg"

# Without --version the installer asks GitHub for the latest release; a failed lookup says so.
mkdir -p "$work/nonet"
printf '#!/bin/sh\nexit 22\n' > "$work/nonet/curl"
chmod +x "$work/nonet/curl"
if out=$(PATH="$work/nonet:$PATH" "$root/install.sh" --game "$kept" 2>&1); then
  echo "install without network succeeded" >&2; exit 1
fi
echo "$out" | grep -q "latest release"

# The install ends naming the Proton launch option until Steam starts the game with it.
fakehome="$work/home"
conf="$fakehome/.local/share/Steam/userdata/111/config"
mkdir -p "$conf"
steam_config() {   # steam_config LAUNCH_OPTIONS
  printf '"UserLocalConfigStore"\n{\n\t"Software"\n\t{\n\t\t"Valve"\n\t\t{\n\t\t\t"Steam"\n\t\t\t{\n\t\t\t\t"apps"\n\t\t\t\t{\n\t\t\t\t\t"220"\n\t\t\t\t\t{\n\t\t\t\t\t\t"LaunchOptions"\t\t"WINEDLLOVERRIDES=\\"winhttp=n,b\\" %%command%%"\n\t\t\t\t\t}\n\t\t\t\t\t"469600"\n\t\t\t\t\t{\n\t\t\t\t\t\t"LaunchOptions"\t\t"%s"\n\t\t\t\t\t}\n\t\t\t\t}\n\t\t\t}\n\t\t}\n\t}\n}\n' "$1" > "$conf/localconfig.vdf"
}
steam_config ''
out=$(HOME="$fakehome" PROLEAK_OFFLINE_DIR="$work/dist" "$root/install.sh" --game "$kept" --version 0.0.0-test)
echo "$out" | grep -q 'One step left' || { echo "install did not name the missing launch option" >&2; exit 1; }
echo "$out" | grep -qF 'WINEDLLOVERRIDES="winhttp=n,b" %command%'
steam_config 'WINEDLLOVERRIDES=\"winhttp=n,b\" %command%'
out=$(HOME="$fakehome" PROLEAK_OFFLINE_DIR="$work/dist" "$root/install.sh" --game "$kept" --version 0.0.0-test)
echo "$out" | grep -q 'Steam already starts the game' || { echo "install missed the launch option Steam has" >&2; exit 1; }
"$root/install.sh" --game "$kept" --uninstall >/dev/null

check sh
if [ -n "$pwsh" ]; then check ps1; else echo "install test (ps1): skipped, no pwsh"; fi
echo "install test: PASS"
