#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/../.."
# Run build.sh first. Package only build outputs.
test -x _output/net10.0/linux-x64/Sonarr
test -f _output/UI/index.html
# Backend-only builds can leave a previous UI or a test assembly in _output.
for label in "Rescan library" "Rescan season" "Save theme" "/settings/themes"; do
    if ! grep -Fq -- "$label" _output/UI/*.js; then
        echo "Stale UI: missing $label. Rebuild the frontend before packaging." >&2
        exit 1
    fi
done
if ! grep -aFq NflSpoilerRefresh _output/net10.0/linux-x64/Sonarr.Core.dll; then
    echo "Missing Plex refresh support. Rebuild the backend before packaging." >&2
    exit 1
fi
if [[ -e _output/net10.0/linux-x64/SixLabors.ImageSharp.dll ]]; then
    echo "Stale ImageSharp DLL in backend output. Rebuild in a clean directory before packaging." >&2
    exit 1
fi
test -f _output/net10.0/linux-x64/Licenses/SkiaSharp/THIRD-PARTY-NOTICES.txt
context=$(mktemp -d "$PWD/_temp/gridironarr-container-XXXXXX")
cp -a _output/net10.0/linux-x64 "$context/app"
# Remove the development symlink; this image supplies the parent UI directory.
if [[ -L "$context/app/UI" ]]; then rm "$context/app/UI"; fi
cp -a _output/UI "$context/UI"
cp distribution/gridironarr/{Dockerfile,entrypoint.sh,compose.yaml} LICENSE.md COPYRIGHT.md SECURITY.md "$context/"
mkdir "$context/guides"
cp docs/gridironarr/{USER_GUIDE,RECOVERY,SUPPORT,DOCKER,UNRAID,WINDOWS,REMOTE_PATH_MAPPINGS}.md "$context/guides/"
chmod -R a+rX "$context"
chmod a+rx "$context/app/Sonarr" "$context/app/ffprobe" "$context/entrypoint.sh"
printf '%s\n' "$context"
