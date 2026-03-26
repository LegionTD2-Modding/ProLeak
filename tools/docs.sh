#!/usr/bin/env bash
# Builds or previews the docs site with the pinned toolchain: tools/docs.sh build|serve.
set -euo pipefail
root=$(cd "$(dirname "$0")/.." && pwd)
pin() { python3 "$root/tools/pin.py" "$1"; }
case ${1:-build} in
  build) args=(build --strict --site-dir "$root/site") ;;
  serve) args=(serve) ;;
  *) echo "usage: tools/docs.sh build|serve" >&2; exit 2 ;;
esac
cd "$root"
exec uv run --no-project --python "$(pin python)" \
  --with "mkdocs==$(pin mkdocs)" \
  --with "mkdocs-material==$(pin mkdocs_material)" \
  --with "griffelib==$(pin griffelib)" \
  --with "pillow==$(pin pillow)" \
  --with "cairosvg==$(pin cairosvg)" \
  mkdocs "${args[@]}"
