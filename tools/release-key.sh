#!/usr/bin/env bash
# Creates a release signing key: the private key stays outside the repository, the public key
# goes to keys/ and is built into ProLeak. Usage: tools/release-key.sh [PRIVATE_KEY_PATH [KEYDIR]]
set -euo pipefail
root=$(cd "$(dirname "$0")/.." && pwd)
private=${1:-${XDG_CONFIG_HOME:-$HOME/.config}/proleak/release-key.pem}
[ -e "$private" ] && { echo "release-key: $private exists; refusing to overwrite it" >&2; exit 1; }
mkdir -p "$(dirname "$private")" "$root/keys"
(umask 077 && openssl genpkey -algorithm RSA -pkeyopt rsa_keygen_bits:3072 -out "$private")
public="$root/keys/release-$(date -u +%Y-%m-%d).pem"
openssl pkey -in "$private" -pubout -out "$public"
echo "release-key: private key $private"
echo "release-key: public key $public (commit it)"
echo "release-key: store the private key as the PROLEAK_RELEASE_KEY repository secret:"
echo "  gh secret set PROLEAK_RELEASE_KEY < \"$private\""
