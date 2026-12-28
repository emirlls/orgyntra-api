#!/usr/bin/env bash
# Publishes one build of the web client: orgyntra-web TAG < dist.tar.gz
set -euo pipefail

tag="${1:?which version?}"
[[ "$tag" =~ ^[0-9a-f]+$ ]] || { echo "not a version: $tag" >&2; exit 1; }
web=/var/www/orgyntra
release="$web/releases/$tag"
incoming="$(mktemp -d "$web/releases/.incoming.XXXXXX")"
trap 'rm -rf "$incoming"' EXIT

tar -xzf - -C "$incoming"
[[ -f "$incoming/index.html" ]] || { echo "index.html is missing" >&2; exit 1; }
chmod -R u=rwX,go=rX "$incoming"
rm -rf "$release"
mv "$incoming" "$release"
touch "$release"

# In one step, so nobody gets half of a version.
ln -sfn "$release" "$web/next"
mv -T "$web/next" "$web/current"
find "$web/releases" -mindepth 1 -maxdepth 1 -type d ! -name "$tag" -printf '%T@ %p\n' | sort -rn | tail -n +4 | cut -d' ' -f2- | xargs -r rm -rf
echo "Web $tag is live."
