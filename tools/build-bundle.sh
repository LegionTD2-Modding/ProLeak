#!/usr/bin/env bash
# Builds a plugin's bundle folder (Unity assets: shaders, materials, textures, models) into
# <plugin>/plugin.bundle, as the plugin registry builds it.
# Usage: tools/build-bundle.sh PLUGIN_DIR [OUT_FILE]
#        tools/build-bundle.sh --prepare PLUGIN_DIR PROJECT_DIR
# --prepare checks the folder and lays out the Unity project in PROJECT_DIR without building it
# (an editor elsewhere builds it with -executeMethod ProLeakBundle.Build, into PROJECT_DIR/out).
# UNITY names the editor; by default the bundle_unity pin under ~/Unity/Hub/Editor.
set -euo pipefail
root=$(cd "$(dirname "$0")/.." && pwd)
prepare=
if [ "${1:-}" = --prepare ]; then prepare=1; shift; fi
plugin=$(cd "${1:?usage: build-bundle.sh [--prepare] PLUGIN_DIR [OUT_FILE|PROJECT_DIR]}" && pwd)
out=${2:-$plugin/plugin.bundle}
[ -d "$plugin/bundle" ] || { echo "build-bundle: $plugin has no bundle folder" >&2; exit 1; }
# A bundle holds assets only, so the build runs nothing a plugin wrote: every entry is a plain
# file or folder, and every file one of the asset kinds below.
odd=$(find "$plugin/bundle" ! -type f ! -type d | head -n 5)
[ -z "$odd" ] || { echo "build-bundle: the bundle folder holds links or special files: $odd" >&2; exit 1; }
kinds='png|jpg|jpeg|tga|psd|tif|tiff|exr|hdr|bmp|gif|fbx|obj|dae|mat|shader|cginc|hlsl|compute|prefab|unity|asset|anim|controller'
kinds="$kinds|overridecontroller|mask|physicmaterial|rendertexture|cubemap|flare|spriteatlas|terrainlayer|wav|ogg|mp3|aif|aiff|ttf|otf|meta"
refused=$(find "$plugin/bundle" -type f | grep -viE "\.($kinds)\$" | head -n 5 || true)
[ -z "$refused" ] || { echo "build-bundle: the bundle folder holds files that are no assets: $refused" >&2; exit 1; }
pin=$(python3 "$root/tools/pin.py" bundle_unity)
lay_out() {
  mkdir -p "$1/Assets" "$1/ProjectSettings"
  cp -rP "$plugin/bundle/." "$1/Assets/"
  cp -r "$root/tools/bundle/Editor" "$1/Assets/"
  echo "m_EditorVersion: $pin" > "$1/ProjectSettings/ProjectVersion.txt"
}
if [ -n "$prepare" ]; then
  [ ! -e "$out" ] || { echo "build-bundle: $out already exists" >&2; exit 1; }
  lay_out "$out"
  echo "build-bundle: project in $out"
  exit 0
fi
unity=${UNITY:-$HOME/Unity/Hub/Editor/$pin/Editor/Unity}
[ -x "$unity" ] || { echo "build-bundle: no Unity editor at $unity (set UNITY, pinned $pin)" >&2; exit 1; }
work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT
lay_out "$work"
BUNDLE_OUT="$work/out" "$unity" -batchmode -nographics -quit -projectPath "$work" -buildTarget Win64 \
  -executeMethod ProLeakBundle.Build -logFile "$work/unity.log" || { grep -iE 'error|exception' "$work/unity.log" | head -20 >&2; exit 1; }
if grep -q "Shader error" "$work/unity.log"; then grep -A3 "Shader error" "$work/unity.log" >&2; exit 1; fi
cp "$work/out/plugin.bundle" "$out"
echo "build-bundle: $out"
