#!/usr/bin/env bash
# Fills DIR with the get site (the get pin's address, served by the get_repo pin's Pages): the
# install scripts of this checkout, its domain, and a page that sends a browser to the install docs.
# Usage: tools/get-site.sh DIR
set -euo pipefail
root=$(cd "$(dirname "$0")/.." && pwd)
[ $# -eq 1 ] || { echo "usage: tools/get-site.sh DIR" >&2; exit 2; }
out=$1
pin() { python3 "$root/tools/pin.py" "$1"; }
get=$(pin get)
site=$(pin site)
host=${get#https://}
host=${host%/}
case $host in
  ""|*/*|*" "*) echo "the get pin is not an https:// address of a host alone: $get" >&2; exit 1 ;;
esac
mkdir -p "$out"
cp "$root/install.sh" "$root/install.ps1" "$out/"
printf '%s\n' "$host" > "$out/CNAME"
: > "$out/.nojekyll"
cat > "$out/index.html" <<HTML
<!DOCTYPE html>
<html lang="en">
<head>
<meta charset="utf-8">
<title>ProLeak install scripts</title>
<meta http-equiv="refresh" content="0; url=${site}install/">
<link rel="canonical" href="${site}install/">
</head>
<body>
<p><a href="${site}install/">Installing ProLeak</a>: ${get}install.sh (Linux), ${get}install.ps1 (Windows).</p>
</body>
</html>
HTML
