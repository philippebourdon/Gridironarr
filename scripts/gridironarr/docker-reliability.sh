#!/usr/bin/env bash
# Build an isolated Ubuntu test layer. The candidate image never gets test tools.
set -euo pipefail
cd "$(dirname "$0")"
candidate=${1:?Pass a locally built Linux Docker candidate}
docker image inspect "$candidate" >/dev/null
context=$(mktemp -d)
trap 'rm -rf "$context"' EXIT
cp smoke.py recovery-smoke.py postgres-recovery.py provider-smoke.py "$context/"
mkdir "$context/fixtures"
cp fixtures/catalog.json "$context/fixtures/"
cat > "$context/Dockerfile" <<'DOCKER'
ARG CANDIDATE=gridironarr-phase2:candidate
FROM ${CANDIDATE}
USER root
# Only need the binaries. Avoid creating a database cluster during the build.
RUN apt-get update && apt-get install --download-only -y --no-install-recommends python3 ffmpeg openssl postgresql-16 && \
    for deb in /var/cache/apt/archives/*.deb; do dpkg-deb -x "$deb" / || exit 1; done && \
    rm -rf /var/cache/apt/archives/*.deb /var/lib/apt/lists/* && ldconfig
WORKDIR /lab
COPY --chmod=755 . scripts/gridironarr/
RUN mkdir -p _output/net10.0 && ln -s /opt/gridironarr/bin _output/net10.0/linux-x64
ENV LD_LIBRARY_PATH=/usr/lib/x86_64-linux-gnu/blas:/usr/lib/x86_64-linux-gnu/lapack
ENV HOME=/tmp PATH=/usr/lib/postgresql/16/bin:${PATH} PYTHONDONTWRITEBYTECODE=1 GRIDIRONARR_DISPOSABLE_LAB=1
USER ubuntu
ENTRYPOINT ["/bin/bash", "-ec"]
DOCKER
docker build --build-arg CANDIDATE="$candidate" --iidfile "$context/image" "$context"
docker run --rm --network none --cap-drop ALL --security-opt no-new-privileges \
    --shm-size 768m --tmpfs /lab/_temp:uid=1000,gid=1000,size=1g "$(cat "$context/image")" '
    mkdir -p _temp/gridironarr-lab
    python3 -u scripts/gridironarr/smoke.py --reliability
    python3 -u scripts/gridironarr/smoke.py
    python3 -u scripts/gridironarr/recovery-smoke.py
    python3 -u scripts/gridironarr/postgres-recovery.py
    python3 -u scripts/gridironarr/provider-smoke.py
'
