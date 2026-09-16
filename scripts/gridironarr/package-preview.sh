#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/../.."
# Run build.sh first. Package only build outputs and the public catalogue fixture.
test -x _output/net6.0/linux-x64/Sonarr
test -f _output/UI/index.html
context=$(mktemp -d "$PWD/_temp/gridironarr-container-XXXXXX")
cp -a _output/net6.0/linux-x64 "$context/app"
# Remove the development symlink; this image supplies the parent UI directory.
if [[ -L "$context/app/UI" ]]; then rm "$context/app/UI"; fi
cp -a _output/UI "$context/UI"
cp distribution/gridironarr/{Dockerfile,entrypoint.sh} LICENSE.md "$context/"
cp scripts/gridironarr/fixtures/catalog.json "$context/"
chmod -R a+rX "$context"
chmod a+rx "$context/app/Sonarr" "$context/app/ffprobe" "$context/entrypoint.sh"
printf '%s\n' "$context"
