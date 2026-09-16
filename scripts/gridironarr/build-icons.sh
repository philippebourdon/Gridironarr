#!/usr/bin/env bash
# Export browser icons from the Gridironarr app icon.
# Requires Python 3 and ImageMagick; normal app builds use the checked-in exports.
set -euo pipefail
cd "$(dirname "$0")/../.."
icon_dir=frontend/src/Content/Images/Icons
icon_temp=$(mktemp -d)
trap 'rm -rf "$icon_temp"' EXIT
cp Logo/icon.png "$icon_temp/icon.png"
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
