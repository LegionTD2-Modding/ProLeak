#!/usr/bin/env bash
# Builds a release zip: BepInEx plugin folder, embeddable CPython, the proleak package, installers.
# Usage: tools/package.sh VERSION OUTDIR With PROLEAK_SIGNING_KEY set to a private key file, also
# writes SHA256SUMS.sig.
set -euo pipefail
root=$(cd "$(dirname "$0")/.." && pwd)
version=${1:?usage: package.sh VERSION OUTDIR}
out=${2:?usage: package.sh VERSION OUTDIR}
py=$(python3 "$root/tools/pin.py" python)
py_sha=$(python3 "$root/tools/pin.py" python_embed_sha256)
tag=$(echo "$py" | awk -F. '{print $1 $2}')
cache="${XDG_CACHE_HOME:-$HOME/.cache}/proleak"
stage=$(mktemp -d)
trap 'rm -rf "$stage"' EXIT
mkdir -p "$out" "$cache"
out=$(cd "$out" && pwd)

dotnet build -c Release -v quiet -nologo -p:Version="$version" "$root/src/ProLeak.Game/ProLeak.Game.csproj"
bin="$root/src/ProLeak.Game/bin/Release/netstandard2.1"
mkdir -p "$stage/BepInEx/plugins/ProLeak" "$stage/ProLeak/lib" "$stage/ProLeak/plugins" "$stage/ProLeak/python"
for dll in ProLeak.Core ProLeak.Game ProLeak.Python ProLeak.Rules ProLeak.Server Python.Runtime YamlDotNet Microsoft.CSharp; do
  cp "$bin/$dll.dll" "$stage/BepInEx/plugins/ProLeak/"
done
cp -r "$root/python/proleak" "$stage/ProLeak/lib/"
find "$stage/ProLeak/lib" -name __pycache__ -prune -exec rm -rf {} +

zip="$cache/python-$py-embed-amd64.zip"
[ -f "$zip" ] || curl -fsSL -o "$zip" "https://www.python.org/ftp/python/$py/python-$py-embed-amd64.zip"
echo "$py_sha  $zip" | sha256sum -c - >/dev/null || { echo "package: checksum mismatch for $zip" >&2; exit 1; }
unzip -q "$zip" -d "$stage/ProLeak/python"
printf 'python%s.zip\r\n.\r\n..\\lib\r\n' "$tag" > "$stage/ProLeak/python/python$tag._pth"
cp "$root/install.sh" "$root/install.ps1" "$stage/"
cp "$root/LICENSE" "$stage/ProLeak/LICENSE"

rm -f "$out/ProLeak_$version.zip"
(cd "$stage" && zip -qr "$out/ProLeak_$version.zip" .)
(cd "$out" && sha256sum "ProLeak_$version.zip" > SHA256SUMS)
if [ -n "${PROLEAK_SIGNING_KEY:-}" ]; then
  openssl dgst -sha256 -sign "$PROLEAK_SIGNING_KEY" -out "$out/SHA256SUMS.sig" "$out/SHA256SUMS"
fi
echo "package: $out/ProLeak_$version.zip"
