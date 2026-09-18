#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/../.."
# Run build.sh first. Package only build outputs.
test -x _output/net10.0/linux-x64/Sonarr
test -f _output/UI/index.html
context=$(mktemp -d "$PWD/_temp/gridironarr-container-XXXXXX")
cp -a _output/net10.0/linux-x64 "$context/app"
# Remove the development symlink; this image supplies the parent UI directory.
if [[ -L "$context/app/UI" ]]; then rm "$context/app/UI"; fi
cp -a _output/UI "$context/UI"
cp distribution/gridironarr/{Dockerfile,entrypoint.sh} LICENSE.md "$context/"
chmod -R a+rX "$context"
chmod a+rx "$context/app/Sonarr" "$context/app/ffprobe" "$context/entrypoint.sh"
printf '%s\n' "$context"
