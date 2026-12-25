#!/usr/bin/env bash
# Exercise a stopped-volume upgrade and restore. Only anonymous lab volumes are used.
set -euo pipefail
previous=${1:?Specify a locally available previous image}
candidate=${2:?Specify the local candidate image}
volumes=()
container=
cleanup() {
    if [[ -n "$container" ]]; then docker rm -f "$container" >/dev/null || true; fi
    for v in "${volumes[@]}"; do docker volume rm "$v" >/dev/null || true; done
}
trap cleanup EXIT
for image in "$previous" "$candidate"; do docker image inspect "$image" >/dev/null; done
for _ in {1..3}; do volumes+=("$(docker volume create)"); done
live=${volumes[0]}
snapshot=${volumes[1]}
rollback=${volumes[2]}
helper() {
    docker run --pull never --rm --network none --user 0:0 --entrypoint sh "$@"
}
helper -v "$live:/config" "$candidate" -ec 'chown 99:100 /config'
copy_stopped() {
    helper -v "$1:/from:ro" -v "$2:/to" "$candidate" -ec 'cp -a /from/. /to/'
}
verify() {
    local image=$1 volume=$2
    container=$(docker run --pull never -d --network none --cap-drop ALL --security-opt no-new-privileges -v "$volume:/config" "$image")
    for _ in {1..180}; do
        if docker exec "$container" curl -fs http://127.0.0.1:9191/ping >/dev/null; then break; fi
        test "$(docker inspect -f '{{.State.Running}}' "$container")" = true
        sleep 2
    done
    docker exec "$container" sh -ec '
        base=http://127.0.0.1:9191
        test "$(stat -c %a /config/config.xml)" = 600
        key=$(sed -n "s|.*<ApiKey>\\([^<]*\\)</ApiKey>.*|\\1|p" /config/config.xml)
        test -n "$key"
        if [ ! -e /config/lab-identity ]; then
            printf "%s" "$key" > /config/lab-identity
            # Older images generated initial-admin-password; current images ask the owner to create one.
            if [ -e /config/initial-admin-password ]; then
                cp /config/initial-admin-password /config/lab-password
            else
                head -c 18 /dev/urandom | od -An -tx1 | tr -d " \n" > /config/lab-password
                curl -fs -o /dev/null --data username=admin --data-urlencode password@/config/lab-password --data-urlencode confirmPassword@/config/lab-password "$base/login/owner"
            fi
            curl -fs -H "X-Api-Key: $key" -H "Content-Type: application/json" -d "{\"label\":\"upgrade-canary\"}" "$base/api/v3/tag" >/dev/null
        fi
        test "$key" = "$(cat /config/lab-identity)"
        tags=$(curl -fs -H "X-Api-Key: $key" "$base/api/v3/tag")
        echo "$tags" | grep -q upgrade-canary
        test "$(curl -s -o /dev/null -w "%{http_code}" "$base/api/v3/system/status")" = 401
        curl -fs -c /tmp/cookie --data username=admin --data-urlencode password@/config/lab-password "$base/login" >/dev/null
        test "$(curl -s -b /tmp/cookie -o /dev/null -w "%{http_code}" "$base/")" = 200
    '
    docker stop -t 60 "$container" >/dev/null
    test "$(docker inspect -f '{{.State.ExitCode}}' "$container")" != 137
    docker rm "$container" >/dev/null
    container=
    echo "Verified login, API key and stored tag on $image"
}
verify "$previous" "$live"
copy_stopped "$live" "$snapshot"
verify "$candidate" "$live"
copy_stopped "$snapshot" "$rollback"
verify "$previous" "$rollback"
echo "Upgrade and rollback from the pre-upgrade snapshot passed."
