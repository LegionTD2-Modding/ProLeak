#!/usr/bin/env bash
# Prints environment lines for the pinned CPython used by tests (installs it with uv when missing).
set -euo pipefail
root=$(cd "$(dirname "$0")/.." && pwd)
version=$(python3 "$root/tools/pin.py" python)
py=$(uv python find --no-project --managed-python "$version" 2>/dev/null || true)
if [ -z "$py" ]; then
  uv python install "$version" >&2
  py=$(uv python find --no-project --managed-python "$version")
fi
prefix=$(dirname "$(dirname "$py")")
lib="$prefix/lib/libpython${version%.*}.so"
[ -f "$lib" ] || { echo "py-env: no shared library at $lib" >&2; exit 1; }
echo "PROLEAK_TEST_PYTHON=$py"
echo "PROLEAK_TEST_PYDLL=$lib"
echo "PROLEAK_TEST_PYHOME=$prefix"
