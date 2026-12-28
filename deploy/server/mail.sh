#!/usr/bin/env bash
# Asks for the SMTP settings, writes them to /opt/orgyntra/.env and restarts the API when it already runs.
set -euo pipefail

app=/opt/orgyntra
env="$app/.env"
[[ $EUID -eq 0 && -t 0 ]] || { echo "run as root in a terminal" >&2; exit 1; }

read -rp "SMTP server: " host
read -rp "Port [587]: " port
port="${port:-587}"
read -rp "User name: " user
read -rsp "Password (not shown): " password
echo
read -rp "Sender address: " from
[[ -n "$host" && "$port" =~ ^[0-9]+$ && "$from" == *@* ]] || { echo "server, port or sender address is missing" >&2; exit 1; }
# 465 speaks TLS from the first byte, the other ports switch to it.
security=StartTls
[[ "$port" != 465 ]] || security=SslOnConnect

# Between single quotes compose takes every character as it is, except the quote itself.
quoted() { printf "%s='%s'\n" "$1" "${2//\'/\\\'}"; }
umask 077
{
  grep -v '^MAIL_' "$env"
  quoted MAIL_HOST "$host"
  quoted MAIL_PORT "$port"
  quoted MAIL_SECURITY "$security"
  quoted MAIL_USER "$user"
  quoted MAIL_PASSWORD "$password"
  quoted MAIL_FROM "$from"
} > "$env.new"
mv "$env.new" "$env"

if grep -qx 'IMAGE_TAG=none' "$env"; then
  echo "Saved."
else
  docker compose --project-directory "$app" up -d --wait orgyntra-api
  echo "Saved; the API runs with them. Ask for a new password on the site to try them."
fi
