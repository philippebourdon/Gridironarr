# Isolated Unraid preview

This preview packages the tested Linux x64 Debug build with its self-contained
.NET 6 runtime. It retains Sonarr's current UI. This is a development preview,
not a production release; the inherited runtime needs upgrading before release.

Run `scripts/gridironarr/build.sh`, then `scripts/gridironarr/package-preview.sh`.
The latter prints a disposable Docker build context under `_temp`. Commit and
push changes before deploying. Transfer only that context to Unraid, then build
with `docker build --build-arg REVISION=<git-commit> -t gridironarr-preview:<git-commit> .`.
The image carries the public one-game catalogue and upstream license, no secrets.

The owner's authorized preview uses container `gridironarr-preview`, port
`192.168.1.10:18989:8989`, and UID/GID `99:100`. Bind only these dedicated paths:

- `/mnt/user/appdata/gridironarr-preview` → `/config`
- `/mnt/cache/gridironarr-preview/library` → `/library`
- `/mnt/cache/gridironarr-preview/downloads` → `/downloads`

Create them owned by `99:100`. Use `--restart unless-stopped`,
`--cap-drop ALL`, `--security-opt no-new-privileges`, and `--init`.
Set the Unraid `net.unraid.docker.webui` label to `http://[IP]:[PORT:8989]/`.
No production media paths, host networking, Docker socket, devices, or live
indexer/download-client credentials are required. Updates and analytics are off.
The app generates its own API key in appdata. Private LAN addresses bypass login;
other addresses require forms authentication. Do not publish this preview through
a public reverse proxy or port forward.

Seed the native API with `/library` as a root and the unmonitored `nfl:2025`
lookup result. The optional sample is generated five-second test video, not a
football recording. Keep indexers, download clients, and Plex connections empty.

Open `http://192.168.1.10:18989`. Stop with `docker stop gridironarr-preview`;
start again with `docker start gridironarr-preview`. Removing the container alone
preserves these dedicated appdata and sample directories.
