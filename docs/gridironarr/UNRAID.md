# Current writable import deployment — September 16, 2026

See [first login, storage and recovery](RECOVERY.md) for current builds.
Sign in as **admin** with the generated password on fresh installs. Verify
your NFLMeta key, then confirm a library and quality profile to sync seasons.

The owner explicitly requested completed files be renamed and moved. This
supersedes the earlier browse-only/manual-copy preview below. Preserve the five
mounts, but `/nfl-library` and the dedicated `/sab-downloads` category are now
read-write. Remove `GRIDIRONARR_READ_ONLY_LIBRARY`. Enable Completed Download
Handling in Gridironarr; keep RSS, automatic searches, failed-download retries and
SAB-history removal disabled. Do not change production Plex/Sonarr/SAB settings.
NFL canonical naming applies; existing recordings remain protected from replacement.

NFL transfers use Sonarr's cross-platform disk transfer service, which handles
same-mount renames, cross-mount copies, size verification, and rollback. No
Unraid-specific shared mount is required.

The setup history below documents the prior read-only preview and should not be
used to recreate the current import-capable container without these overrides.

# Isolated Unraid preview

Current Linux x64 preview builds use .NET 10. The deployment details below describe the original development environment.

For published versions, use the image tag from [RELEASING.md](RELEASING.md) and
recreate the container with the same `/config` mount. Do not enable the
inherited built-in updater for Docker installations.

Run `scripts/gridironarr/build.sh`, then `scripts/gridironarr/package-preview.sh`.
The latter prints a disposable Docker build context under `_temp`. Commit and
push changes before deploying. Transfer only that context to Unraid, then build
with `docker build --build-arg REVISION=<git-commit> -t gridironarr-preview:<git-commit> .`.
The image carries the upstream license and no credentials or fixture catalogue.

The owner's authorized preview uses container `gridironarr-preview`, port
`192.168.1.10:9191:9191`, and UID/GID `99:100`. Bind only these dedicated paths:

- `/mnt/user/appdata/gridironarr-preview` → `/config`
- `/mnt/cache/gridironarr-preview/library` → `/library`
- `/mnt/cache/gridironarr-preview/downloads` → `/downloads`

Create them owned by `99:100`. Use `--restart unless-stopped`,
`--cap-drop ALL`, `--security-opt no-new-privileges`, and `--init`.
Set the Unraid `net.unraid.docker.webui` label to `http://[IP]:[PORT:9191]/`.
New images include this label by default. On the Unraid Docker page, click the
container icon and select **WebUI** to open Gridironarr. **Console** opens a shell.
For an existing manually created container, save a matching Unraid user template
with `<WebUI>http://[IP]:[PORT:9191]/</WebUI>`; Unraid uses this as the fallback
when the container has no WebUI label. Preserve its existing image, ports,
mounts, environment and runtime options when creating the template.
No production media paths, host networking, Docker socket, devices, or live
indexer/download-client credentials are required. Updates and analytics are off.
The app generates its own API key in appdata. Fresh installs require forms authentication on the LAN. Older previews may still bypass login locally. Do not publish this preview through
a public reverse proxy or port forward.

Seed the native API with `/library` as a root and the unmonitored `nfl:2025`
lookup result. The optional sample is generated five-second test video, not a
football recording. Keep indexers, download clients, and Plex connections empty.

Open `http://192.168.1.10:9191`. Stop with `docker stop gridironarr-preview`;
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

## NFLMeta API-key setup

Open **Settings → NFLMeta** (`/settings/nflmeta`), enter your NFLMeta API key,
and select **Test and Save**. The key is verified against the NFLMeta catalogue
API before saving. Leave the field blank to test an existing saved key. Failed
verification preserves the previous key. No provider URL or Plex setup is needed.

The container stores the key at `/config/nflmeta-api-key` (UID 99, mode 600),
configured by `GRIDIRONARR_API_KEY_FILE`. It sends `X-NFLMeta-Key` over HTTPS to
`https://plex.nflmeta.org/api/catalog`. That NFLMeta-hosted endpoint verifies the
key with the main `/api/v1/usage` API and returns the existing published game
identities and numbering; it does not issue or change Plex connections.

Validated responses are cached for five minutes. Redirects are refused, keys are
not returned to the browser, and failures never fall back to TVDB or test data.
Search by season or team, e.g. `2025`, `Steelers`, `PIT 2025`. Team searches discover
complete seasons; team-only monitoring remains future work. `/api/v3/nflmeta/status`
reports non-secret connection state, saved-key presence, and catalogue counts.

`GRIDIRONARR_CATALOG_FILE` remains an explicit offline development option.
`GRIDIRONARR_TEST_CATALOG_ENDPOINT` is only used by the isolated HTTPS test; it
must not be set in the Unraid deployment.

## Read-only existing NFL library

The owner authorized indexing the existing NFL recordings. Add this bind mount
when recreating only `gridironarr-preview` (preserve all mounts above):

```sh
--mount 'type=bind,source=/mnt/user/TV Shows/NFL,target=/nfl-library,readonly' \
-e GRIDIRONARR_READ_ONLY_LIBRARY=/nfl-library
```

Register each existing `NFL <year>` folder as an explicit series `path`, using
NFLMeta lookup and monitoring/search options disabled, then refresh/scan it.
This uses the native existing-file scanner, which indexes recordings in place.
Do not register `/nfl-library` through the writable download-root wizard: native
root creation requires write access. `/library` remains the writable preview root.
The Docker bind mount enforces read-only access to the real recordings.

Before changing configuration, stop the preview and privately back up its appdata.
Replace the initial sample-only season database entry with the real season using
`deleteFiles=false`; retain its generated sample on disk. Do not move files.
Verify every expected recording is linked to its published NFLMeta identity,
all seasons are unmonitored, and file paths/sizes/modification times are unchanged.
No Plex connection or scan is needed. Completed download handling remains off;
this library connection is for inventory, not importing new downloads into it.

`GRIDIRONARR_READ_ONLY_LIBRARY` explicitly designates the browse-only root for
informational health status. It does not grant write access or bypass import checks.
An unexpected read-only mount outside that root remains an error.
