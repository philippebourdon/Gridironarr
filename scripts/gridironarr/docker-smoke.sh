#!/usr/bin/env bash
# Run only against a locally built candidate, without network or host mounts.
set -euo pipefail
image=${1:?Pass the local Docker image tag}
volume=$(docker volume create)
container=
cleanup() {
    if [[ -n "$container" ]]; then docker rm -f "$container" >/dev/null; fi
    docker volume rm "$volume" >/dev/null
}
trap cleanup EXIT
docker run --rm --network none --user 0:0 -v "$volume:/config" --entrypoint chown "$image" 99:100 /config
container=$(docker run -d --network none --cap-drop ALL --security-opt no-new-privileges -v "$volume:/config" "$image")
check_login() {
    for _ in {1..120}; do
        if docker exec "$container" curl -fs http://127.0.0.1:9191/ping >/dev/null; then
            docker exec "$container" sh -ec '
                base=http://127.0.0.1:9191
                test "$(stat -c %a /config/config.xml)" = 600
                test ! -e /config/initial-admin-password
                expect_status() {
                    actual=$(curl -s -o /dev/null -w "%{http_code}" "$base$1")
                    if [ "$actual" != "$2" ]; then
                        echo "$1 returned $actual, expected $2" >&2
                        exit 1
                    fi
                }
                expect_status / 302
                expect_status /login 200
                expect_status /api/v3/system/status 401
                expect_status /api/v3/nflmeta/diagnostics 401
                if [ ! -e /config/lab-password ]; then
                    curl -fs "$base/login/owner" | tr -d " \n" | grep -q "\"needsOwner\":true"
                    head -c 18 /dev/urandom | od -An -tx1 | tr -d " \n" > /config/lab-password
                    curl -fs -o /dev/null --data username=admin --data-urlencode password@/config/lab-password --data-urlencode confirmPassword@/config/lab-password "$base/login/owner"
                fi
                curl -fs "$base/login/owner" | tr -d " \n" | grep -q "\"needsOwner\":false"
                curl -fs -c /tmp/login-cookie --data username=admin --data-urlencode password@/config/lab-password "$base/login" >/dev/null
                test "$(curl -s -b /tmp/login-cookie -o /dev/null -w "%{http_code}" "$base/")" = 200
                rm /tmp/login-cookie
            '
            return
        fi
        test "$(docker inspect -f '{{.State.Running}}' "$container")" = true
        sleep 3
    done
    echo "Timed out waiting for the isolated server" >&2
    return 1
}
check_login
docker restart "$container" >/dev/null
check_login
echo "Docker startup, private config, first-run account creation, required login and restart passed."
