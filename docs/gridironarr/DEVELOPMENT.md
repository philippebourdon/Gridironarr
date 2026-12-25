# Isolated Gridironarr development

Run from the repository root on Linux x64. These commands operate on local,
ignored `_temp`, `_output`, `_tests`, and `node_modules` directories.

```sh
scripts/gridironarr/build.sh
python3 scripts/gridironarr/smoke.py
```

The build bootstraps .NET SDK 10.0.401, Node 20.11.1, and Yarn 1.22.19 inside
`_temp/gridironarr-tools`; it leaves shared installations alone. It builds the
Linux platform assembly before the console host so the final dependency copies
match the executable. `SolutionDir` is supplied so upstream StyleCop configuration
is applied. `--backend` skips rebuilding an existing frontend.

The smoke test requires Python 3 and ffmpeg on PATH. It generates five seconds of
720p test video with audio, starts a Newznab/SABnzbd simulator on loopback, and
starts the real fork with a unique loopback port and disposable appdata/library.
Allow several minutes for the first database initialization. If the unchanged
empty baseline from initial setup exists locally, `--reuse-baseline` copies its
databases after verifying they contain no series, roots, indexers, or clients. It exercises the
normal API/UI, catalogue lookup, game persistence, interactive release search,
manual grab through the real SABnzbd adapter, queue/history polling, explicit
manual import, media inspection, checksum equality, and repeat after restart.
The simulator has no Usenet server and never downloads recordings.

Artifacts and the machine-readable report remain under
`_temp/gridironarr-lab/smoke-<timestamp>/`. Application and fixture processes stop
when validation ends. Use `--keep-running` to leave the validated lab available
until interrupted; the script prints its loopback URL. Do not expose this lab:
it uses external authentication mode only on 127.0.0.1 and generated local API keys.

## Backlog integration test

Run `python3 scripts/gridironarr/backlog-smoke.py` after building the host.
The loopback fixtures check default opt-out, a single date query, HTTP 429
with a 36-hour Retry-After, restart persistence and a simulated SAB grab.
Run the same script with `--rss` to verify that one feed containing an
exact game, a wrong team, highlights and two wrong dates produces only the
exact grab with automatic search disabled.
Use `--reuse-baseline` with a verified empty baseline for faster runs.

## Focused tests

```sh
_temp/gridironarr-tools/dotnet-10.0.401/dotnet test src/NzbDrone.Core.Test/Sonarr.Core.Test.csproj \
  -c Debug -p:RuntimeIdentifiers=linux-x64 -p:RuntimeIdentifier=linux-x64 \
  -p:SolutionDir="$PWD/src/" --filter FullyQualifiedName~NflMetaFixture
```

Run builds/tests sequentially because upstream projects share output directories.
The regression run also covers `FileNameBuilderTests`, `DownloadDecisionMakerFixture`,
`MoveEpisodeFileFixture`, `ImportApprovedEpisodesFixture`, and
`DownloadedEpisodesImportServiceFixture`.
The test logger initializes its factory before installing targets to avoid losing
error records in the first fixture.

After building tests, rebuild the console host before launching the lab if shared
runtime dependency files were changed.

## Continuous integration

Integration jobs install the built UI beside the application binary so the
homepage checks exercise the packaged frontend. Required tests use local
catalogue data and sample TheXEM responses. Live SkyHook and TheXEM checks
are opt-in under the `ManualTest` category. The build
workflow covers frontend and backend builds, automation tests, Windows/macOS/Linux
unit and integration jobs, and PostgreSQL unit tests.

## Windows package

Executable and updater publish outputs are self-contained. Keep
`SelfContained=true` for the `Exe` and `Update` output types when changing the
shared build properties; otherwise a preview package can incorrectly ask the
user to install .NET.

Both `build.sh` and `.github/actions/package/package.sh` copy
`distribution/windows/Start Gridironarr.cmd` into Windows packages. Verify a
Windows x64 package contains the launcher, `Gridironarr.exe`, `coreclr.dll`,
`hostfxr.dll`, and `hostpolicy.dll`. User operation is documented in
[WINDOWS.md](WINDOWS.md).

## Provider catalogue

The checked-in one-game fixture follows the provider `/catalog` response exactly.
It contains public game facts, not a recording or customer credentials. The real
NFLMeta API response was independently checked through the connected read-only
NFLMeta tool; the Plex slot comes from the provider's persisted catalogue.

A customer-authorized provider base URL can be fetched into a new ignored snapshot:

```sh
# Set GRIDIRONARR_PROVIDER_URL securely in the environment; it contains a token.
python3 scripts/gridironarr/fetch-catalog.py _temp/my-provider-catalog.json
```

The fetcher refuses redirects and overwriting an existing snapshot. Set
`GRIDIRONARR_CATALOG_FILE` to the snapshot's absolute path when launching the fork.
Search Add New for `nfl:2025` (or another year present in the catalogue). Initially
keep seasons unmonitored, use interactive game search, and review completed
recordings through Manual Import. The adapter rejects invalid identities, duplicate
slots, malformed paths, and refreshes that lose existing games or move their slots.

NFL imports use Sonarr's native `IDiskTransferService`. The canonical NFL
destination is chosen before transfer; same-filesystem moves can rename directly,
while cross-filesystem moves copy to the final destination, verify its size, and
only then remove the source. The retired custom receipt and
`.gridironarr-*.partial` workflow must not be reintroduced. Existing NFL files
remain protected from replacement.

The fixture proves plumbing, not real broadcast completeness. Human review is
still needed for short recordings, historical aliases, ambiguous names, and
alternate editions. Full multi-platform release publication and production
rollout remain separate milestones.

## Provider transport verification

`python3 scripts/gridironarr/provider-smoke.py` uses the existing empty baseline,
OpenSSL, and a private HTTPS fixture server to test live-client transport, saved
connection persistence, season/team search, cache use, redirect refusal, rejected
credentials, invalid responses, and secret-free logs. The temporary certificate
is trusted only by the child application through `SSL_CERT_FILE`. This is a
transport test, not evidence of access to the real NFLMeta service.


## Phase 1 checks

After building the UI and Linux backend, run the following in sequence.
The cross-mount test needs a Linux tmpfs on a different device. The provider
and recovery checks use the lab's empty baseline when available.

```sh
python3 scripts/gridironarr/smoke.py
python3 scripts/gridironarr/smoke.py --automatic-import --cross-mount
python3 scripts/gridironarr/provider-smoke.py
python3 scripts/gridironarr/recovery-smoke.py
docker build -t gridironarr-candidate:local "$(scripts/gridironarr/package-preview.sh)"
scripts/gridironarr/docker-smoke.sh gridironarr-candidate:local
```

The Docker test creates a temporary volume and isolated container. It checks
the login redirect, API authentication, private file permissions and restart.
The recovery test creates the first account (and checks that mismatched,
short and second accounts are rejected), rotates the password, extracts the app's SQLite
backup into a clean instance and repeats catalogue sync. Neither test needs
real recordings or credentials.

`scripts/gridironarr/ui-smoke.py` opens the season page in Chromium (Python
Playwright) and checks that ticking a single game and a week sticks after a
reload. It guards against a save that succeeds but shows as failed.

## Phase 2 Docker checks

Use a local Phase 1 image and a new Linux x64 candidate. Keep the previous
image under a separate tag. The test scripts never publish images or start CI.

```sh
scripts/gridironarr/build.sh --backend
docker build -t gridironarr-phase2:candidate "$(scripts/gridironarr/package-preview.sh)"
scripts/gridironarr/docker-smoke.sh gridironarr-phase2:candidate
scripts/gridironarr/docker-upgrade.sh gridironarr-phase1:781d3f0a0 gridironarr-phase2:candidate
scripts/gridironarr/docker-reliability.sh gridironarr-phase2:candidate
```

Build the frontend first on a fresh checkout. The upgrade test creates three
temporary volumes. It starts the previous image, creates a tag, stops the app,
copies the entire config volume, tests the candidate on the original volume
and starts the previous image on a separate copy of the snapshot. Each step
checks the original password, API key and tag.

The reliability script downloads Ubuntu test dependencies into a separate
local test image. Test containers have no external network, host media mounts
or real credentials. Allow room for a 768 MiB shared memory volume and 1 GiB
of temporary storage. Run on a host that can provide at least 3 GiB of free
memory. The tests do the following.

- Submit a monitored game through automatic search using simulated Newznab and
  SABnzbd. Check that following both teams, searching while queued, restarting
  and searching after restore produce one submission.
- Fill the disposable destination, verify the queue warning, then release space
  and kill the app during a real cross-volume transfer. Check the original
  checksum and partial file before simulating operator review and retry.
- Verify the complete recording and its checksum. Restore the SQLite ZIP into
  empty app data and compare monitoring, file count and history.
- Check manual copy, missing mount protection, password rotation, PostgreSQL
  dump and restore, and NFLMeta errors against a loopback HTTPS fixture.

The interruption test requires observing a partial file. A completed copy
before interruption fails the test. It does not simulate a host losing power.
