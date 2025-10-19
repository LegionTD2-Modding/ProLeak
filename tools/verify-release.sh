#!/usr/bin/env bash
# Checks that SHA256SUMS.sig in DIR is a signature of SHA256SUMS by one of the release keys.
# Usage: tools/verify-release.sh DIR [KEYDIR]   (KEYDIR defaults to keys/)
set -euo pipefail
root=$(cd "$(dirname "$0")/.." && pwd)
dir=${1:?usage: verify-release.sh DIR [KEYDIR]}
keys=${2:-$root/keys}
shopt -s nullglob
pems=("$keys"/*.pem)
[ ${#pems[@]} -gt 0 ] || { echo "verify-release: no public keys in $keys" >&2; exit 1; }
if grep -l "PRIVATE KEY" "${pems[@]}" >&2; then
  echo "verify-release: the files above hold a private key; keys/ takes public keys only" >&2
  exit 1
fi
for pem in "${pems[@]}"; do
  if openssl dgst -sha256 -verify "$pem" -signature "$dir/SHA256SUMS.sig" "$dir/SHA256SUMS" >/dev/null 2>&1; then
    echo "verify-release: signed by $(basename "$pem")"
    exit 0
  fi
done
echo "verify-release: SHA256SUMS.sig matches no key in $keys" >&2
exit 1
