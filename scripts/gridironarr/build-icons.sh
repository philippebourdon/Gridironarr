#!/usr/bin/env bash
# Export browser icons from a clipped SVG viewport of the owner's unchanged logo.
# Requires Python 3 and ImageMagick; normal app builds use the checked-in exports.
set -euo pipefail
cd "$(dirname "$0")/../.."
icon_dir=frontend/src/Content/Images/Icons
icon_temp=$(mktemp -d)
trap 'rm -rf "$icon_temp"' EXIT
python3 - <<'PY'
import base64
from pathlib import Path
original = Path('Logo/Gridieonarr logo white.png').read_bytes()
image = base64.b64encode(original).decode()
Path('frontend/src/Content/Images/Icons/gridironarr.svg').write_text(
    '<svg xmlns="http://www.w3.org/2000/svg" xmlns:xlink="http://www.w3.org/1999/xlink" '
    'width="512" height="512" viewBox="50 85 490 490"><title>Gridironarr</title>'
    '<defs><clipPath id="symbol"><circle cx="296" cy="329" r="239" /></clipPath></defs>'
    f'<image width="2048" height="683" clip-path="url(#symbol)" xlink:href="data:image/png;base64,{image}" /></svg>\n')
PY
convert -background none "$icon_dir/gridironarr.svg" "$icon_temp/icon.png"
for size in 16 32; do
    convert "$icon_temp/icon.png" -resize "${size}x${size}" -depth 8 "$icon_dir/favicon-${size}x${size}.png"
    cp "$icon_dir/favicon-${size}x${size}.png" "$icon_dir/favicon-debug-${size}x${size}.png"
done
convert "$icon_temp/icon.png" -define icon:auto-resize=64,48,32,16 "$icon_dir/favicon.ico"
cp "$icon_dir/favicon.ico" "$icon_dir/favicon-debug.ico"
for spec in 'apple-touch-icon 180' 'android-chrome-192x192 192' 'android-chrome-512x512 512' 'mstile-70x70 70' 'mstile-144x144 144' 'mstile-150x150 150' 'mstile-310x310 310'; do
    read -r name size <<< "$spec"
    convert "$icon_temp/icon.png" -resize "${size}x${size}" -depth 8 "$icon_dir/$name.png"
done
convert "$icon_temp/icon.png" -resize 150x150 -background '#101c19' -gravity center -extent 310x150 -depth 8 "$icon_dir/mstile-310x150.png"
