#!/usr/bin/env bash
# Builds the wiki and pushes it to the wiki named by the wiki pin: tools/wiki-publish.sh LABEL.
# BOT_TOKEN is a token of the org's app, BOT_NAME its name; the push is made as that app.
# Every page is replaced; pages not built are removed.
set -euo pipefail
root=$(cd "$(dirname "$0")/.." && pwd)
[ $# -eq 1 ] || { echo "usage: tools/wiki-publish.sh LABEL" >&2; exit 2; }
[ -n "${WIKI_TOKEN:-}" ] || { echo "wiki-publish: WIKI_TOKEN is not set" >&2; exit 1; }
work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT
"$root/tools/wiki.sh" "$work/pages"
auth="AUTHORIZATION: basic $(printf 'x-access-token:%s' "$WIKI_TOKEN" | base64 -w0)"
url="https://github.com/$(python3 "$root/tools/pin.py" wiki).wiki.git"
git -c http.https://github.com/.extraheader="$auth" clone --depth 1 "$url" "$work/wiki"
find "$work/wiki" -maxdepth 1 -name '*.md' -delete
cp "$work/pages/"*.md "$work/wiki/"
cd "$work/wiki"
git add -A
if git diff --cached --quiet; then echo "wiki-publish: no change"; exit 0; fi
git -c user.name="github-actions[bot]" -c user.email="41898282+github-actions[bot]@users.noreply.github.com" \
  commit -q -m "Update from ProLeak $1"
git -c http.https://github.com/.extraheader="$auth" push -q origin HEAD
echo "wiki-publish: pushed"
