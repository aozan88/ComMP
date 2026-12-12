#!/bin/sh
# Writes deploy/<product>.env with fresh random secrets. Run it on the product's own server;
# the file is git-ignored and must never be copied to the other product's server.
#   ./new-env.sh af af-demo.example.org
set -eu
product="${1:?usage: new-env.sh af|budox <public-host-name>}"
host="${2:?usage: new-env.sh af|budox <public-host-name>}"
case "$product" in af|budox) ;; *) echo "product must be af or budox" >&2; exit 1;; esac
file="$(dirname "$0")/$product.env"
[ -e "$file" ] && { echo "$file exists; not overwriting" >&2; exit 1; }
secret() { openssl rand -hex 32; }
umask 077
cat > "$file" <<ENV
COMMP_PRODUCT=$product
COMMP_SITE_ADDRESS=$host
COMMP_PUBLIC_URL=https://$host
COMMP_POSTGRES_PASSWORD=$(secret)
COMMP_OWNER_PASSWORD=$(secret)
COMMP_APP_PASSWORD=$(secret)
COMMP_AUTH_SIGNING_KEY=$(secret)
COMMP_AUTH_HASH_KEY=$(secret)
COMMP_SIMULATOR_WEBHOOK_SECRET=$(secret)
# Give this to demo testers: it opens https://$host/demo/inbox (sign-in codes).
COMMP_DEMO_INBOX_KEY=$(openssl rand -hex 16)
ENV
echo "Wrote $file"
