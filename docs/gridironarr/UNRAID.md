# Isolated Unraid preview

This preview packages the tested Linux x64 Debug build with its self-contained
.NET 6 runtime. It retains Sonarr's current UI. This is a development preview,
not a production release; the inherited runtime needs upgrading before release.

Run `scripts/gridironarr/build.sh`, then `scripts/gridironarr/package-preview.sh`.
The latter prints a disposable Docker build context under `_temp`. Commit and
push changes before deploying. Transfer only that context to Unraid, then build
with `docker build --build-arg REVISION=<git-commit> -t gridironarr-preview:<git-commit> .`.
The image carries the upstream license and no credentials or fixture catalogue.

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

## Authorized live connections

The owner subsequently requested existing indexers and SABnzbd be connected.
Reuse NZB.life and omgwtfnzbs credentials from Sonarr, with interactive search
only (RSS and automatic search off). Use a dedicated SABnzbd `gridironarr`
category, folder `/Complete/gridironarr`, repair/unpack enabled, no script, and
no history removal. Add only `/mnt/user/Newsgroups/Complete/gridironarr` as a
read-only `/sab-downloads` mount in Gridironarr and a remote path mapping from
`/Complete/gridironarr/` to `/sab-downloads/` for host `192.168.1.10`.
Keep the disposable `/library` root, existing seasons unmonitored, completed
handling off, and failed automatic redownload off. No test downloads are submitted.
Existing Sonarr settings and SAB TV/movie categories are preserved. Credentials
remain in appdata, never source control. Plex integration is outside this request.

## Live NFLMeta search

Open **Add New → NFLMeta connection**, paste the existing provider URL, and
choose **Connect NFLMeta**. This validates the full catalogue before saving; it
never issues or revokes a provider connection. The URL is masked and is never
returned by the status API.

The container reads an existing private NFLMeta provider URL from
`/config/nflmeta-provider-url` (host appdata, owned by UID 99, mode 600). Do not
commit it or regenerate a URL that Plex already uses: issuing a replacement can
revoke the existing connection. The client fetches that provider's `/catalog`
over HTTPS, refuses redirects, validates all identities and published slots,
and caches successful responses for five minutes. Expired fetch failures are
shown as failures; they do not fall back to fixtures or TVDB.

Add New searches NFLMeta by season or team, e.g. `2025`, `Steelers`, `PIT 2025`.
Team searches discover complete seasons, not team-only monitoring. The connection
banner reports live/offline/unavailable and catalogue counts. Existing
`nfl:2025` queries remain supported. `/api/v3/nflmeta/status` returns the same
non-secret status. The dev smoke test can still explicitly set
`GRIDIRONARR_CATALOG_FILE` outside the container; it is visibly offline.
