#!/usr/bin/env bash
# Writes the database to /opt/orgyntra/backups and deletes copies older than 14 days, as the privacy page promises.
# The keys in /opt/orgyntra/keys are left out on purpose: together with a copy taken while a survey is open they would
# tell who answered what. Keep a copy of them somewhere else.
#
# Restore: docker exec -i DATABASE_CONTAINER pg_restore -U orgyntra -d orgyntra --clean --if-exists < FILE
set -euo pipefail

app=/opt/orgyntra
folder="$app/backups"
file="$folder/orgyntra-$(date +%Y%m%d-%H%M%S).dump"
container="$(sed -n 's/^DATABASE_CONTAINER=//p' "$app/.env")"

umask 077
trap 'rm -f "$file.part"' EXIT
docker exec "$container" pg_dump -U orgyntra -Fc orgyntra < /dev/null > "$file.part"
mv "$file.part" "$file"
find "$folder" -type f -name '*.dump' -mmin +$((14 * 24 * 60 - 60)) -delete
echo "$(date -Is) $(basename "$file") $(du -h "$file" | cut -f1)"
