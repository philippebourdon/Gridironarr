#!/usr/bin/env bash
# Create a local preview bundle for review. This script never pulls or publishes.
set -euo pipefail
cd "$(dirname "$0")/../.."
image=${1:?Pass the exact local image tag}
revision=$(git rev-parse --verify HEAD)
id=$(docker image inspect --format '{{.Id}}' "$image")
label=$(docker image inspect --format '{{index .Config.Labels "org.opencontainers.image.revision"}}' "$id")
if [[ "$label" != "$revision" ]]; then
    echo "The image revision must match the current commit. Build with --build-arg REVISION=$revision." >&2
    exit 1
fi
git diff --quiet HEAD -- || { echo "Commit tracked changes before packaging." >&2; exit 1; }
mkdir -p _artifacts
destination="$PWD/_artifacts/gridironarr-$revision"
test ! -e "$destination" || { echo "Bundle already exists at $destination" >&2; exit 1; }
stage=$(mktemp -d "$PWD/_artifacts/.bundle-XXXXXX")
trap 'rm -rf "$stage"' EXIT
# Include the build scripts and source tree without repository history or operator notes.
git archive --format=tar --prefix="gridironarr-$revision/" "$revision" -- . \
    ':(exclude)HANDOFF.md' ':(exclude)AGENTS.md' ':(exclude)TODO.md' \
    ':(exclude)docs/gridironarr/VALIDATION.md' | gzip -n > "$stage/source.tar.gz"
git archive "$revision" LICENSE.md COPYRIGHT.md SECURITY.md README.md CONTRIBUTING.md \
    distribution/gridironarr/compose.yaml docs/gridironarr | tar -x -C "$stage" --exclude='*/VALIDATION.md'
printf 'Revision %s\nImage %s\nImage ID %s\n' "$revision" "$image" "$id" > "$stage/BUILD.txt"
docker image save "$image" > "$stage/gridironarr-image.tar"
test "$(docker image inspect --format '{{.Id}}' "$image")" = "$id"
(
    cd "$stage"
    find . -type f ! -name SHA256SUMS -print0 | LC_ALL=C sort -z | xargs -0 sha256sum > SHA256SUMS
    sha256sum -c SHA256SUMS
)
mv -T "$stage" "$destination"
echo "Local bundle ready for review at $destination"
