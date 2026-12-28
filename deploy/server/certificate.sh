#!/usr/bin/env bash
# Installs the certificate that Cloudflare made for this server: orgyntra-certificate < certificate.pem
set -euo pipefail

tls=/etc/ssl/orgyntra
new="$(mktemp)"
trap 'rm -f "$new"' EXIT
cat > "$new"

if [[ "$(openssl x509 -noout -pubkey -in "$new")" != "$(openssl pkey -pubout -in "$tls/origin.key")" ]]; then
  echo "the certificate does not belong to $tls/origin.csr" >&2
  exit 1
fi
cp -p "$tls/origin.pem" "$tls/origin.pem.old"
install -m 644 "$new" "$tls/origin.pem"
if ! nginx -t; then
  mv "$tls/origin.pem.old" "$tls/origin.pem"
  exit 1
fi
systemctl reload nginx
openssl x509 -noout -issuer -enddate -ext subjectAltName -in "$tls/origin.pem"
