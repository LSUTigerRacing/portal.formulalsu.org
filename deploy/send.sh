#!/bin/sh
# Builds the committed code on this computer and copies it to the server. It doesn't start anything there.
#   deploy/send.sh root@<droplet address>
set -eu
cd "$(dirname "$0")/.."
[ -z "$(git status --porcelain)" ] || { echo "Commit or put away your changes first, so the version matches the code." >&2; exit 1; }
version=$(git rev-parse --short=8 HEAD)

for app in client api; do
    docker build --platform linux/amd64 -t "portal-$app:$version" -f "deploy/$app.Dockerfile" .
done
docker save "portal-client:$version" "portal-api:$version" | gzip | ssh "$1" 'gunzip | docker load'

echo "Sent. On the server, run: /opt/portal/deploy/guard.sh $version"
