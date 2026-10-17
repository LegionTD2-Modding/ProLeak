#!/usr/bin/env bash
# Installs ProLeak and BepInEx 5 into Legion TD 2 (Linux, Proton). See --help.
set -euo pipefail

REPO="LegionTD2-Modding/ProLeak"
BEPINEX="5.4.23.5"
BEPINEX_SHA256="82f9878551030f54657792c0740d9d51a09500eeae1fba21106b0c441e6732c4"
game=""
version=""
uninstall=0
purge=0

usage() {
  echo "usage: install.sh [--game DIR] [--version vX.Y.Z] [--uninstall [--purge]]"
}

while [ $# -gt 0 ]; do
  case $1 in
    --game) game=$2; shift 2 ;;
    --version) version=$2; shift 2 ;;
    --uninstall) uninstall=1; shift ;;
    --purge) purge=1; shift ;;
    -h|--help) usage; exit 0 ;;
    *) usage >&2; exit 2 ;;
  esac
done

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
  return 0
}

[ -n "$game" ] || game=$(find_game)
if [ -z "$game" ] || [ ! -f "$game/Legion TD 2.exe" ]; then
  echo "Legion TD 2 not found; pass --game DIR" >&2
  exit 1
fi
record="$game/ProLeak/.installed"
cfg="$game/BepInEx/config/BepInEx.cfg"
# What the installer did to BepInEx.cfg: "created" it or "flipped" HideManagerGameObject.
cfg_record="$game/ProLeak/.installed-config"

if [ $uninstall = 1 ]; then
  case $(cat "$cfg_record" 2>/dev/null || true) in
    created) rm -f "$cfg" ;;
    flipped) [ -f "$cfg" ] && sed -i 's/^HideManagerGameObject = true/HideManagerGameObject = false/' "$cfg" ;;
  esac
  rm -f "$cfg_record"
  if [ -f "$record" ]; then
    ours_bepinex=0
    grep -qx 'winhttp.dll' "$record" && ours_bepinex=1
    while IFS= read -r rel; do rm -f "$game/$rel"; done < "$record"
    rm -f "$record"
    rm -rf "$game/BepInEx/plugins/ProLeak" "$game/ProLeak/lib" "$game/ProLeak/python"
    if [ $ours_bepinex = 1 ] && [ -d "$game/BepInEx" ]; then
      find "$game/BepInEx" -depth -type d -empty -delete
    fi
  fi
  if [ $purge = 1 ]; then
    rm -rf "$game/ProLeak"
  fi
  echo "ProLeak removed from $game"
  exit 0
fi

work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT
# fetch NAME URL; PROLEAK_OFFLINE_DIR reads NAME from that folder instead.
fetch() {
  if [ -n "${PROLEAK_OFFLINE_DIR:-}" ]; then
    cp "$PROLEAK_OFFLINE_DIR/$1" "$work/$1"
  else
    curl -fsSL -o "$work/$1" "$2"
  fi
}

if [ -z "$version" ]; then
  version=$(curl -fsSL "https://api.github.com/repos/$REPO/releases/latest" | grep -oE '"tag_name": *"[^"]+"' | sed -E 's/.*"([^"]+)"$/\1/') || true
  if [ -z "$version" ]; then
    echo "could not find the latest release of $REPO; check the network or pass --version vX.Y.Z" >&2
    exit 1
  fi
fi
v=${version#v}
fetch "ProLeak_$v.zip" "https://github.com/$REPO/releases/download/v$v/ProLeak_$v.zip"
fetch SHA256SUMS "https://github.com/$REPO/releases/download/v$v/SHA256SUMS"
if ! (cd "$work" && grep " ProLeak_$v.zip\$" SHA256SUMS | sha256sum -c - >/dev/null); then
  echo "checksum mismatch for ProLeak_$v.zip" >&2
  exit 1
fi

: > "$work/bepfiles"
if [ ! -f "$game/winhttp.dll" ]; then
  fetch bepinex.zip "https://github.com/BepInEx/BepInEx/releases/download/v$BEPINEX/BepInEx_win_x64_$BEPINEX.zip"
  if ! echo "$BEPINEX_SHA256  $work/bepinex.zip" | sha256sum -c - >/dev/null; then
    echo "checksum mismatch for BepInEx $BEPINEX" >&2
    exit 1
  fi
  unzip -oq "$work/bepinex.zip" -d "$game"
  # BepInEx came from here, so uninstalling removes it too.
  unzip -Z1 "$work/bepinex.zip" | grep -v '/$' > "$work/bepfiles"
elif [ -f "$record" ]; then
  grep -vE '^(BepInEx/plugins/ProLeak|ProLeak)/' "$record" > "$work/bepfiles" || true
fi
cfg_state=$(cat "$cfg_record" 2>/dev/null || true)
if [ -f "$cfg" ]; then
  if grep -q '^HideManagerGameObject = false' "$cfg"; then
    sed -i 's/^HideManagerGameObject = false/HideManagerGameObject = true/' "$cfg"
    # A file this installer created stays "created" through upgrades.
    [ "$cfg_state" = created ] || cfg_state=flipped
  fi
else
  mkdir -p "$(dirname "$cfg")"
  printf '[Chainloader]\nHideManagerGameObject = true\n' > "$cfg"
  cfg_state=created
fi

mkdir -p "$game/ProLeak/plugins" "$game/ProLeak/config"
if [ -n "$cfg_state" ]; then echo "$cfg_state" > "$cfg_record"; fi
unzip -oq "$work/ProLeak_$v.zip" -d "$work/pkg"
(cd "$work/pkg" && find BepInEx ProLeak -type f) > "$work/files"
rm -rf "$game/BepInEx/plugins/ProLeak" "$game/ProLeak/lib" "$game/ProLeak/python"
cp -r "$work/pkg/BepInEx" "$work/pkg/ProLeak" "$game/"
cat "$work/bepfiles" "$work/files" > "$record"
echo "ProLeak $v installed into $game"

# "set" when every Steam account that has played the game starts it with the override Proton needs.
launch_option() {
  local f state any=0
  for f in "$HOME"/.steam/steam/userdata/*/config/localconfig.vdf \
           "$HOME"/.local/share/Steam/userdata/*/config/localconfig.vdf \
           "$HOME"/.var/app/com.valvesoftware.Steam/.local/share/Steam/userdata/*/config/localconfig.vdf; do
    [ -f "$f" ] || continue
    state=$(awk '
      /^[ \t]*"469600"[ \t]*$/ { want = 1; next }
      want && /^[ \t]*\{/ { app = 1; depth = 1; want = 0; seen = 1; next }
      { want = 0 }
      app {
        if ($0 ~ /\{/) depth++
        if ($0 ~ /\}/ && --depth == 0) app = 0
        if (depth == 1 && /"LaunchOptions"/ && /winhttp=n,b/) ok = 1
      }
      END { if (seen) print (ok ? "set" : "unset") }' "$f")
    [ "$state" = unset ] && { echo unset; return; }
    [ "$state" = set ] && any=1
  done
  [ $any = 1 ] && echo set || echo unset
}

echo
if [ "$(launch_option)" = set ]; then
  echo "Steam already starts the game with the launch option Proton needs to load ProLeak."
else
  echo "One step left: in Steam, open Legion TD 2's Properties, General, and set its launch options to:"
  echo
  echo "    WINEDLLOVERRIDES=\"winhttp=n,b\" %command%"
  echo
  echo "Proton loads ProLeak only with it."
fi
