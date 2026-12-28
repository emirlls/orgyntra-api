#!/usr/bin/env bash
# Publishes Orgyntra from a developer machine (Git Bash, Linux or macOS).
#
#   deploy/deploy.sh setup      prepare the server: folders, secrets, database, nginx, daily backup (safe to repeat)
#   deploy/deploy.sh cert FILE  install the Cloudflare origin certificate made from the request that setup prints
#   deploy/deploy.sh mail       ask for the SMTP settings, on the server and without showing the password
#   deploy/deploy.sh api        build the API and the AI service on the server and start them
#   deploy/deploy.sh web        build the web client here and publish it
#   deploy/deploy.sh all        api, then web
#   deploy/deploy.sh status     what runs and which versions
#
# Only committed work is published. Settings: DEPLOY_HOST, DEPLOY_USER and DEPLOY_KEY (required), DEPLOY_PORT (22),
# WEB_REPO (../orgyntra-ui). The first setup also needs WEB_HOST and API_HOST, the two public host names.
set -euo pipefail

here="$(cd "$(dirname "$0")" && pwd)"
api_repo="$(dirname "$here")"
web_repo="${WEB_REPO:-$api_repo/../orgyntra-ui}"
# The known hosts are named because ssh looks in another home folder when a Windows user name is not plain ASCII.
ssh_options=(-i "${DEPLOY_KEY:?}" -o IdentitiesOnly=yes -o UserKnownHostsFile="$HOME/.ssh/known_hosts" -o ServerAliveInterval=30)
target="${DEPLOY_USER:?}@${DEPLOY_HOST:?}"

remote() { ssh "${ssh_options[@]}" -p "${DEPLOY_PORT:-22}" "$target" "$@"; }

version() {
  if [[ -n "$(git -C "$1" status --porcelain)" ]]; then
    echo "$1 has uncommitted changes" >&2
    return 1
  fi
  git -C "$1" rev-parse --short=12 HEAD
}

setup() {
  tar -C "$here" -czf - . | remote 'set -e; rm -rf /tmp/orgyntra-setup; mkdir -m 700 /tmp/orgyntra-setup; tar -xzf - -C /tmp/orgyntra-setup'
  remote "sudo env WEB_HOST='${WEB_HOST:-}' API_HOST='${API_HOST:-}' bash /tmp/orgyntra-setup/server/setup.sh; result=\$?; rm -rf /tmp/orgyntra-setup; exit \$result"
}

cert() {
  grep -q 'BEGIN CERTIFICATE' "${1:?which file?}"
  remote 'sudo orgyntra-certificate' < "$1"
}

api() {
  local tag
  tag="$(version "$api_repo")"
  echo "API $tag"
  git -C "$api_repo" archive --format=tar.gz HEAD | remote "sudo orgyntra-release $tag"
}

web() {
  local tag api_host
  tag="$(version "$web_repo")"
  api_host="$(remote "sudo sed -n 's/^API_HOST=//p' /opt/orgyntra/.env")"
  [[ -n "$api_host" ]] || { echo "run setup first" >&2; exit 1; }
  echo "Web $tag for https://$api_host"
  (cd "$web_repo" && npm ci --no-audit --no-fund && VITE_API_URL="https://$api_host" npm run build)
  tar -C "$web_repo/dist" -czf - . | remote "sudo orgyntra-web $tag"
}

status() {
  remote 'sudo docker compose --project-directory /opt/orgyntra ps; readlink /var/www/orgyntra/current; free -h | head -2; df -h / | tail -1; sudo ls -lh /opt/orgyntra/backups | tail -2'
}

case "${1:-}" in
  setup|api|web|status) "$1" ;;
  cert) cert "${2:-}" ;;
  mail) ssh -t "${ssh_options[@]}" -p "${DEPLOY_PORT:-22}" "$target" 'sudo orgyntra-mail' ;;
  all) api; web ;;
  *) sed -n '2,16p' "$0" >&2; exit 2 ;;
esac
