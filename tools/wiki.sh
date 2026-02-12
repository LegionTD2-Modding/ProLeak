#!/usr/bin/env bash
# Builds the GitHub wiki pages from docs/ with the pinned toolchain: tools/wiki.sh OUT_DIR.
set -euo pipefail
root=$(cd "$(dirname "$0")/.." && pwd)
pin() { python3 "$root/tools/pin.py" "$1"; }
[ $# -eq 1 ] || { echo "usage: tools/wiki.sh OUT_DIR" >&2; exit 2; }
exec uv run --no-project --python "$(pin python)" \
  --with "mkdocstrings-python==$(pin mkdocstrings_python)" \
  python "$root/tools/wiki.py" "$1"
