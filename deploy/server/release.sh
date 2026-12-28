#!/usr/bin/env bash
# Builds and starts one version of the API and the AI service: orgyntra-release TAG < sources.tar.gz
# When the new version does not become healthy, the one before it is started again.
set -euo pipefail

tag="${1:?which version?}"
app=/opt/orgyntra
source="$app/build/$tag"
[[ "$tag" =~ ^[0-9a-f]+$ ]] || { echo "not a version: $tag" >&2; exit 1; }

compose() { docker compose --project-directory "$app" "$@" < /dev/null; }
use() { sed -i "s/^IMAGE_TAG=.*/IMAGE_TAG=$1/" "$app/.env"; }
start() { compose up -d --remove-orphans --wait --wait-timeout 300; }

rm -rf "$source"
mkdir -p "$source"
tar -xzf - -C "$source"
install -m 644 "$source/deploy/compose.yml" "$app/compose.yml"
compose config -q

docker build -q -t "orgyntra-api:$tag" "$source"
docker build -q -t "orgyntra-ai:$tag" "$source/ai"
rm -rf "$source"

previous="$(sed -n 's/^IMAGE_TAG=//p' "$app/.env")"
# The new version changes the tables when it starts.
[[ "$previous" == none ]] || orgyntra-backup

use "$tag"
if ! start; then
  compose logs --tail 60 orgyntra-api orgyntra-ai >&2
  use "$previous"
  if [[ "$previous" == none ]]; then compose down; else start; fi
  echo "$tag did not start; back to: $previous" >&2
  exit 1
fi

# The running version and the one before it stay; often there is nothing else, which grep reports as a failure.
for image in orgyntra-api orgyntra-ai; do
  docker image ls "$image" --format '{{.Tag}}' | { grep -vxF -e "$tag" -e "$previous" || true; } | sed "s/^/$image:/" | xargs -r docker image rm > /dev/null
done
echo "$tag is running."
