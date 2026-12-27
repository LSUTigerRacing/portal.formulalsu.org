#!/bin/bash
# Runs on the server. Switches the portal to a version, and puts the old one back if the portal doesn't work or
# anything else on the server changed: another program's port, another container, or a site in NEIGHBOR_URLS.
#   ./guard.sh              only look: is it safe to deploy?
#   ./guard.sh <version>    deploy it (or roll back to it)
set -uo pipefail
cd "$(dirname "$0")"
unset VERSION CLIENT_PORT API_PORT COMPOSE_PROFILES NEIGHBOR_URLS # Only .env counts.
exec 9<guard.sh && flock -n 9 || { echo "Another deploy is running." >&2; exit 1; }

setting() { sed -n "s/^$1=//p" .env 2>/dev/null | tail -1 | tr -d "\"'"; }
stop() { echo "STOPPED, nothing was changed: $*" >&2; exit 1; }
status() { curl -s -o /dev/null -m 10 -w '%{http_code}' "$@"; }

client=$(setting CLIENT_PORT); client=${client:-8301}
api=$(setting API_PORT); api=${api:-8302}
urls=$(setting NEIGHBOR_URLS)
old=$(setting VERSION)
new=${1:-}
ports="$client $api"
[[ $(setting COMPOSE_PROFILES) == *web* ]] && ports="$ports 443"

# Everything on the server that isn't the portal's, one line each. A container that restarted counts as changed.
neighbors() {
    ss -tlnH | awk '{ print "port " $4 }' | while read -r line; do
        [[ " $ports " == *" ${line##*:} "* ]] || echo "$line"
    done
    docker ps -q --no-trunc | xargs -r docker inspect -f \
        '{{if ne (index .Config.Labels "com.docker.compose.project") "portal"}}container {{.Name}} started {{.State.StartedAt}}{{end}}' | sed '/^$/d'
    for url in $urls; do [ "$url" = none ] || echo "site $url $(status "$url")"; done
}
missing() { comm -23 <(sort -u <<<"$before") <(neighbors | sort -u); }
portal_works() {
    [ "$(status "http://127.0.0.1:$client/login")" = 200 ] && [ "$(status "http://127.0.0.1:$api/api/season/fetch")" = 401 ]
}

# 1. Refuse if it isn't safe to start.
docker info >/dev/null 2>&1 || stop "Docker isn't running, or you aren't root."
docker compose version >/dev/null 2>&1 || stop "Docker Compose isn't installed."
[ -n "$urls" ] || stop "set NEIGHBOR_URLS in deploy/.env to the server's other sites (or to none)."
for port in $ports; do
    [ -z "$(ss -tlnH "sport = :$port")" ] ||
        docker ps --filter label=com.docker.compose.project=portal --format '{{.Ports}}' | grep -q ":$port->" ||
        stop "port $port belongs to another program."
done
free_memory=$(awk '/MemAvailable/ { print int($2 / 1024) }' /proc/meminfo)
free_disk=$(df -Pm / | awk 'NR == 2 { print $4 }')
[ "$free_memory" -ge 700 ] || stop "only $free_memory MB of memory is available (needs 700)."
[ "$free_disk" -ge 2000 ] || stop "only $free_disk MB of disk is free (needs 2000)."
before=$(neighbors)
if grep -E '^site .* (000|5..)$' <<<"$before"; then stop "that site is already down, so there's no telling whether a deploy broke it."; fi
if [ -z "$new" ]; then
    echo "Safe to deploy. These would have to stay as they are:"
    echo "$before"
    exit
fi
for app in client api; do
    docker image inspect "portal-$app:$new" >/dev/null 2>&1 || stop "portal-$app:$new isn't on this server. Run send.sh first."
done

# 2. Switch, and be ready to switch back.
use() {
    sed -i '/^VERSION=/d' .env
    [ -z "$1" ] || echo "VERSION=$1" >>.env
}
undo() {
    trap '' INT TERM HUP
    echo "UNDOING: $*" >&2
    if [ -n "$old" ]; then
        use "$old"
        docker compose up -d --quiet-pull
        echo "The portal is back on $old." >&2
    else
        docker compose down
        use ""
        echo "The portal is stopped. It had no earlier version." >&2
    fi
    left=$(missing)
    [ -z "$left" ] || echo -e "STILL DIFFERENT, look at this now:\n$left" >&2
    exit 1
}
trap 'undo "interrupted."' INT TERM HUP
[ -z "$(tail -c1 .env)" ] || echo >>.env
use "$new"
docker compose up -d --quiet-pull || undo "Docker couldn't start it."

# 3. Check the portal and the neighbors, allowing time to start.
for _ in {1..15}; do
    sleep 2
    changed=$(missing)
    if [ -z "$changed" ] && portal_works; then
        echo "Deployed $new. Everything else on the server is as it was."
        exit
    fi
done
[ -z "$changed" ] || undo "this changed or went away:
$changed"
undo "the portal isn't answering. See: docker compose logs"
