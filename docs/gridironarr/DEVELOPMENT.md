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

## Focused tests

```sh
_temp/gridironarr-tools/dotnet/dotnet test src/NzbDrone.Core.Test/Sonarr.Core.Test.csproj \
  -c Debug -p:RuntimeIdentifiers=linux-x64 -p:RuntimeIdentifier=linux-x64 \
  -p:SolutionDir="$PWD/src/" --filter FullyQualifiedName~NflMetaFixture
```

Run builds/tests sequentially because upstream projects share output directories.
The regression run also covers `FileNameBuilderTests`, `DownloadDecisionMakerFixture`,
`MoveEpisodeFileFixture`, `ImportApprovedEpisodesFixture`, and
`DownloadedEpisodesImportServiceFixture` (433 passed, five existing skips).
The test logger initializes its factory before installing targets to avoid losing
error records in the first fixture.

After building tests, rebuild the console host before launching the lab if shared
runtime dependency files were changed.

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

The first implementation preserves sources and refuses replacements. Its import
receipts live in the instance's `gridironarr-imports/` folder. If a copy is
interrupted after publishing its destination but before recording the database
entry, retrying the same source verifies the receipt and full SHA-256 before
reusing the owned destination. An unrelated destination is refused even when its
bytes match. A process killed during staging may leave a `.partial` file; it is
never imported as video and the original source remains intact.

The fixture proves plumbing, not real broadcast completeness. Human review is
still needed for short recordings, historical aliases, ambiguous names, and
alternate editions. A live provider connection, real indexer/download integration,
container release, and production rollout remain separate milestones.

## Provider transport verification

`python3 scripts/gridironarr/provider-smoke.py` uses the existing empty baseline,
OpenSSL, and a private HTTPS fixture server to test live-client transport, saved
connection persistence, season/team search, cache use, redirect refusal, rejected
credentials, invalid responses, and secret-free logs. The temporary certificate
is trusted only by the child application through `SSL_CERT_FILE`. This is a
transport test, not evidence of access to the real NFLMeta service.
