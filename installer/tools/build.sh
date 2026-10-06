#!/usr/bin/env bash
# Builds the installer, one target at a time, versioned X.Y.Z (the release tag without its v):
#   msix      the Microsoft Store package's folder (out/layout), carrying the latest ProLeak
#             release; with makemsix (Linux) on PATH, also out/ProLeak-<version>.msix (on Windows,
#             makeappx packs out/layout)
#   exe       out/ProLeakSetup.exe, for Windows
#   appimage  out/ProLeakSetup-x86_64.AppImage, for Linux
#
# Usage: tools/build.sh TARGET --version X.Y.Z [--release DIR] [--keys DIR]
#   --release DIR  (msix) a ProLeak release folder (ProLeak_<version>.zip and SHA256SUMS, with
#                  SHA256SUMS.sig for --keys) instead of the latest release on GitHub
#   --keys DIR     (msix) ProLeak's release public keys: SHA256SUMS.sig must be signed by one of them
#
# The msix identity Partner Center gives the product: MSSTORE_IDENTITY_NAME, MSSTORE_PUBLISHER,
# MSSTORE_PUBLISHER_NAME and MSSTORE_DISPLAY_NAME.
set -euo pipefail
root=$(cd "$(dirname "$0")/.." && pwd)
pin() { awk -F': *' -v k="$1" '$1 == k { print $2 }' "$root/versions.yml"; }
repo=LegionTD2-Modding/ProLeak
target=${1:-}
case "$target" in msix|exe|appimage) shift ;; *) echo "build: the first argument is msix, exe or appimage" >&2; exit 2 ;; esac
package="" release="" keys=""
while [ $# -gt 0 ]; do
  case "$1" in
    --version) package=${2:?--version X.Y.Z}; shift 2 ;;
    --release) release=${2:?--release DIR}; shift 2 ;;
    --keys) keys=${2:?--keys DIR}; shift 2 ;;
    *) echo "build: unknown argument $1" >&2; exit 2 ;;
  esac
done
package=${package#v}
# MSIX versions are four numbers, the last 0 for the Store.
[[ "$package" =~ ^[0-9]+\.[0-9]+\.[0-9]+$ ]] || { echo "build: --version takes X.Y.Z, got '$package'" >&2; exit 2; }
bep=$(pin bepinex)
bep_sha=$(pin bepinex_sha256)
cache="${XDG_CACHE_HOME:-$HOME/.cache}/proleak-installer"
out="$root/out"
layout="$out/layout"
mkdir -p "$cache" "$out"
publish="$root/src/ProLeakSetup/ProLeakSetup.csproj"
single=(-c Release --self-contained -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true
  "-p:Version=$package")

if [ "$target" = exe ]; then
  rm -rf "$out/exe"
  dotnet publish "$publish" -r win-x64 "${single[@]}" -o "$out/exe" >/dev/null
  cp "$out/exe/ProLeakSetup.exe" "$out/ProLeakSetup-$package.exe"
  echo "build: $out/ProLeakSetup-$package.exe"
  exit 0
fi

if [ "$target" = appimage ]; then
  appdir="$out/AppDir"
  rm -rf "$appdir"
  mkdir -p "$appdir/usr/bin"
  dotnet publish "$publish" -r linux-x64 "${single[@]}" -o "$appdir/usr/bin" >/dev/null
  rm -f "$appdir/usr/bin/"*.pdb
  ln -s usr/bin/ProLeakSetup "$appdir/AppRun"
  cp "$root/package/Assets/Square150x150Logo.png" "$appdir/proleak-setup.png"
  printf '[Desktop Entry]\nType=Application\nName=ProLeak\nComment=Installs ProLeak into Legion TD 2\nExec=ProLeakSetup\nIcon=proleak-setup\nCategories=Game;\nTerminal=false\n' \
    > "$appdir/proleak-setup.desktop"
  # The pinned appimagetool and the runtime it puts in front of the image, each checked before use.
  fetch_pinned() {
    local file=$1 url=$2 sha=$3
    [ -f "$file" ] || curl -fsSL -o "$file" "$url"
    echo "$sha  $file" | sha256sum -c - >/dev/null || { rm -f "$file"; echo "build: checksum mismatch for $file" >&2; exit 1; }
  }
  tool="$cache/appimagetool-$(pin appimagetool)-x86_64.AppImage"
  runtime="$cache/appimage-runtime-$(pin appimage_runtime)-x86_64"
  fetch_pinned "$tool" "https://github.com/AppImage/appimagetool/releases/download/$(pin appimagetool)/appimagetool-x86_64.AppImage" \
    "$(pin appimagetool_sha256)"
  fetch_pinned "$runtime" "https://github.com/AppImage/type2-runtime/releases/download/$(pin appimage_runtime)/runtime-x86_64" \
    "$(pin appimage_runtime_sha256)"
  chmod +x "$tool"
  APPIMAGE_EXTRACT_AND_RUN=1 ARCH=x86_64 "$tool" --no-appstream --runtime-file "$runtime" "$appdir" \
    "$out/ProLeakSetup-$package-x86_64.AppImage" >/dev/null 2>&1
  echo "build: $out/ProLeakSetup-$package-x86_64.AppImage"
  exit 0
fi

rm -rf "$layout"
mkdir -p "$layout/payload" "$layout/Assets"

if [ -z "$release" ]; then
  release="$out/release"
  mkdir -p "$release"
  latest=$(curl -fsSL "https://api.github.com/repos/$repo/releases/latest") ||
    { echo "build: could not read the latest release of $repo" >&2; exit 1; }
  tag=$(printf '%s' "$latest" | grep -o '"tag_name": *"[^"]*"' | head -n 1 | sed 's/.*"\([^"]*\)"$/\1/')
  [ -n "$tag" ] || { echo "build: the latest release of $repo has no tag" >&2; exit 1; }
  for f in "ProLeak_${tag#v}.zip" SHA256SUMS SHA256SUMS.sig; do
    curl -fsSL -o "$release/$f" "https://github.com/$repo/releases/download/$tag/$f" ||
      { [ "$f" = SHA256SUMS.sig ] && [ -z "$keys" ] && rm -f "$release/$f"; } ||
      { echo "build: could not download $f of ProLeak $tag" >&2; exit 1; }
  done
fi
zips=("$release"/ProLeak_*.zip)
[ -f "${zips[0]}" ] || { echo "build: no ProLeak_<version>.zip in $release" >&2; exit 1; }
zip=$(basename "${zips[0]}")
version=${zip#ProLeak_}
version=${version%.zip}
(cd "$release" && grep " $zip\$" SHA256SUMS | sha256sum -c - >/dev/null) ||
  { echo "build: ProLeak_$version.zip does not match SHA256SUMS" >&2; exit 1; }
if [ -n "$keys" ]; then
  signed=""
  for pem in "$keys"/*.pem; do
    if openssl dgst -sha256 -verify "$pem" -signature "$release/SHA256SUMS.sig" "$release/SHA256SUMS" >/dev/null 2>&1; then signed=$pem; fi
  done
  [ -n "$signed" ] || { echo "build: SHA256SUMS.sig is not signed by a key in $keys" >&2; exit 1; }
fi

bepzip="$cache/BepInEx_win_x64_$bep.zip"
[ -f "$bepzip" ] || curl -fsSL -o "$bepzip" "https://github.com/BepInEx/BepInEx/releases/download/v$bep/BepInEx_win_x64_$bep.zip"
echo "$bep_sha  $bepzip" | sha256sum -c - >/dev/null || { echo "build: checksum mismatch for $bepzip" >&2; exit 1; }

cp "$release/ProLeak_$version.zip" "$layout/payload/"
cp "$bepzip" "$layout/payload/bepinex.zip"
(cd "$layout/payload" && sha256sum "ProLeak_$version.zip" bepinex.zip > SHA256SUMS)

dotnet publish "$publish" -r win-x64 "${single[@]}" -o "$layout" >/dev/null
rm -f "$layout"/*.pdb
cp "$root/package/Assets/"*.png "$layout/Assets/"
sed -e "s|@NAME@|${MSSTORE_IDENTITY_NAME:-ProLeak.Local}|" \
    -e "s|@PUBLISHER@|${MSSTORE_PUBLISHER:-CN=ProLeak}|" \
    -e "s|@PUBLISHER_NAME@|${MSSTORE_PUBLISHER_NAME:-ProLeak}|" \
    -e "s|@DISPLAY_NAME@|${MSSTORE_DISPLAY_NAME:-ProLeak}|" \
    -e "s|@VERSION@|$package.0|" "$root/package/AppxManifest.xml" > "$layout/AppxManifest.xml"

if command -v makemsix >/dev/null; then
  makemsix pack -d "$layout" -p "$out/ProLeak-$package.msix" >/dev/null
  echo "build: $out/ProLeak-$package.msix (ProLeak $version)"
else
  echo "build: $layout with ProLeak $version (pack it with makeappx on Windows, or install makemsix)"
fi
