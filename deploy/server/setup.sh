#!/usr/bin/env bash
# Prepares the server for Orgyntra; run by deploy.sh setup as root. Safe to repeat: existing secrets, keys, data and
# certificates are kept. It adds files of its own and never changes those of the application whose PostgreSQL and
# Ollama are shared.
set -euo pipefail

here="$(cd "$(dirname "$0")" && pwd)"
app=/opt/orgyntra
web=/var/www/orgyntra
tls=/etc/ssl/orgyntra
container_user=1654 # who the .NET image runs as

[[ $EUID -eq 0 ]] || { echo "run as root" >&2; exit 1; }
value() { sed -n "s/^$1=//p" "$app/.env"; }
secret() { openssl rand -hex 24; }

install -d -m 755 "$app" "$web" "$web/releases" "$tls"
install -d -m 700 "$app/backups" "$app/build"
# They open the survey secrets. Kept away from the backups: a backup alone must not tell who answered what.
install -d -m 700 -o "$container_user" -g "$container_user" "$app/keys"

if [[ ! -f "$app/.env" ]]; then
  for host in "${WEB_HOST:-}" "${API_HOST:-}"; do
    [[ "$host" =~ ^[a-z0-9-]+(\.[a-z0-9-]+)+$ ]] || { echo "set WEB_HOST and API_HOST to the public host names" >&2; exit 1; }
  done
  (umask 077; cat > "$app/.env" <<ENV
WEB_HOST=$WEB_HOST
API_HOST=$API_HOST
API_PORT=8081
IMAGE_TAG=none
SHARED_NETWORK=${SHARED_NETWORK:-careerpilot_default}
DATABASE_HOST=${DATABASE_HOST:-postgres}
DATABASE_CONTAINER=${DATABASE_CONTAINER:-careerpilot-postgres-1}
DATABASE_OWNER=${DATABASE_OWNER:-careerpilot}
DATABASE_PASSWORD=$(secret)
CERTIFICATE_PASSPHRASE=$(secret)
AI_API_KEY=$(secret)
OLLAMA_URL=${OLLAMA_URL:-http://ollama:11434}
OLLAMA_MODEL=qwen3:4b-instruct-2507-q4_K_M
OLLAMA_CONTEXT_SIZE=8192
OLLAMA_NUM_THREAD=4
SIGN_UP_OPEN=true
ADMIN_EMAIL=admin@$WEB_HOST
ADMIN_PASSWORD=$(secret)a1
ENV
  )
  echo "Wrote $app/.env. The first platform administrator is in ADMIN_EMAIL and ADMIN_PASSWORD."
fi
install -m 644 "$here/../compose.yml" "$app/compose.yml"

# The password goes through standard input, so it never shows in a list of processes.
docker exec -i "$(value DATABASE_CONTAINER)" psql -q -v ON_ERROR_STOP=1 -U "$(value DATABASE_OWNER)" -d postgres <<SQL
SELECT 'CREATE ROLE orgyntra LOGIN NOSUPERUSER NOCREATEDB NOCREATEROLE CONNECTION LIMIT 40'
WHERE NOT EXISTS (SELECT FROM pg_roles WHERE rolname = 'orgyntra') \gexec
ALTER ROLE orgyntra PASSWORD '$(value DATABASE_PASSWORD)';
SELECT 'CREATE DATABASE orgyntra OWNER orgyntra'
WHERE NOT EXISTS (SELECT FROM pg_database WHERE datname = 'orgyntra') \gexec
REVOKE ALL ON DATABASE orgyntra FROM PUBLIC;
SQL
echo "Database orgyntra is ready."

for command in backup certificate mail release web; do
  install -m 755 "$here/$command.sh" "/usr/local/sbin/orgyntra-$command"
done
cat > /etc/cron.d/orgyntra <<'CRON'
PATH=/usr/local/sbin:/usr/local/bin:/usr/sbin:/usr/bin:/sbin:/bin
50 3 * * * root orgyntra-backup >> /var/log/orgyntra-backup.log 2>&1
CRON
chmod 644 /etc/cron.d/orgyntra

if [[ ! -f "$tls/origin.key" ]]; then
  (umask 077; openssl req -new -newkey rsa:2048 -nodes -subj "/CN=$(value WEB_HOST)" \
    -addext "subjectAltName=DNS:$(value WEB_HOST),DNS:$(value API_HOST)" \
    -keyout "$tls/origin.key" -out "$tls/origin.csr" 2>/dev/null)
  # Lets nginx start until the real certificate is there.
  openssl x509 -req -days 30 -in "$tls/origin.csr" -signkey "$tls/origin.key" -copy_extensions copy -out "$tls/origin.pem" 2>/dev/null
  echo "Create a Cloudflare origin certificate from this request and install it with deploy.sh cert:"
  cat "$tls/origin.csr"
fi

if [[ ! -e "$web/current" ]]; then
  install -d -m 755 "$web/releases/none"
  echo '<!doctype html><title>Orgyntra</title>' > "$web/releases/none/index.html"
  ln -s "$web/releases/none" "$web/current"
fi

site=/etc/nginx/sites-available/orgyntra.conf
enabled=/etc/nginx/sites-enabled/orgyntra.conf
headers=/etc/nginx/snippets/orgyntra-web-headers.conf
proxy=/etc/nginx/snippets/orgyntra-proxy.conf
for file in "$site" "$headers" "$proxy"; do
  sed -e "s/__WEB_HOST__/$(value WEB_HOST)/g" -e "s/__API_HOST__/$(value API_HOST)/g" -e "s/__API_PORT__/$(value API_PORT)/g" \
    "$here/nginx/$(basename "$file")" > "$file"
  chmod 644 "$file"
done
ln -sfn "$site" "$enabled"
if ! nginx -t; then
  # The other sites must survive the next restart of nginx.
  rm -f "$enabled"
  echo "nginx refused the site; it has been switched off again" >&2
  exit 1
fi
systemctl reload nginx
echo "The server is ready."
