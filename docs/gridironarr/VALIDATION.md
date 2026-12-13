# Gridironarr validation history

## December 2026 search validation

Verified December 13, 2026 UTC for preview build `0b76e887f`. The Linux
backend built with zero warnings or errors and 233 focused tests passed.
The following checks used isolated providers and disposable application data.

| Check | Observed result |
| --- | --- |
| Replay the 16 release titles returned for 2025 90×02 | All 16 were unrelated and the interactive results were empty. |
| Add two exact Packers–Bears releases, a wrong-date copy and highlights | Only the two exact releases mapped to 90×02. |
| Search a game and a single-date week at 50/50 background calls | Each search made one query to the simulated indexer. A manual grab succeeded. |
| Simulate a provider cooldown | The API reported the pause without another request or timestamp change. |
| Restart the isolated container with a full counter | The next background request remained blocked. |

The replay used recorded titles and synthetic matches. It did not establish
whether either provider currently carries the game. The live preview passed
its health check with the existing request history intact. No live indexer
query was issued for deployment verification.

See [development checks](DEVELOPMENT.md) for the local harness. The earlier
validation records below apply to their respective builds.

## First isolated workflow validation

Verified September 16, 2026 UTC against the pinned Sonarr v4.0.19.2979 fork.

- Unchanged baseline: backend and frontend built; API and UI served from separate
  loopback settings/appdata. No production configuration was used.
- Adapted backend: Debug Linux x64 build, zero warnings/errors.
- Unit/regression coverage: 433 passed, five existing skips. Includes metadata
  validation, stable identity and slots, refresh conflict refusal, team/date
  matching, edition separation, canonical naming, manual approval, source
  preservation, owned-copy recovery, and relevant upstream import/parser tests.
- Real game contract: NFLMeta `list_games` returned regular-season ID 476 for
  Pittsburgh at Baltimore on December 7, 2025. Provider catalogue key and slot
  were independently read from the existing catalogue, without modifying it.
- End-to-end smoke test uses the running fork's normal APIs and actual Newznab
  and SABnzbd implementations against local protocol fixtures. It selected the
  matching candidate, rejected the wrong matchup and highlights candidates,
  submitted exactly one NZB fixture, polled queue/history, and awaited manual import.
- Imported generated video: 1280x720, 30 fps, x264 video, AAC audio. Native media
  inspection succeeded and ffmpeg decoded the fixture without reported errors.
- Canonical output:
  `NFL 2025/Season 14/NFL 2025 - S14E07 - 2025-12-07 - PIT at BAL.mkv`.
- Source retained; complete SHA-256 matched the destination. Restarting the app
  and repeating manual import retained one library file and one episode-file row.
- Frontend production build and targeted ESLint checks passed.
- Browser verification rendered the NFL season details page, NFLMeta attribution,
  and the expanded game row without JavaScript console errors. The UI retains upstream TV terminology for this initial slice.

The fixture is five seconds of generated test video, not evidence of full-broadcast
completeness. No real recording, live indexer, production download client, or Plex
instance participated. Unraid filesystem behavior is not yet validated. A direct
live provider fetch was not verified; the old development API key was rejected,
while the read-only NFLMeta connector succeeded.

Raw logs, generated media, config, import receipts, and `report.json` remain in
ignored `_temp/gridironarr-lab/` directories. Reproduce with the commands in
[DEVELOPMENT.md](DEVELOPMENT.md).

## CI, Library Import, and Windows packaging

Verified September 19–20, 2026:

- The complete 11-job GitHub Actions build passed on Windows, macOS, Linux, and
  PostgreSQL after required integration tests were changed to deterministic local
  NFLMeta catalogue data. Live SkyHook tests are no longer part of the required
  gate.
- The Library Import frontend passes the selected root-folder path with each
  import row. Backend validation returns a useful error for a missing path, and
  bulk import with `ignoreErrors` skips a malformed row instead of throwing from
  `Path.Combine`. The focused `AddSeriesFixture` run passed all 9 tests; the
  frontend lint and production build also passed.
- The Windows x64 packaging paths include `Start Gridironarr.cmd`.
- A default Windows x64 publish was inspected and contained `coreclr.dll`,
  `hostfxr.dll`, and `hostpolicy.dll`, confirming the application output is
  self-contained without requiring a `--self-contained` command-line override.

The CI evidence above applies to commit `14e554a8b`; the self-contained publish
check for commit `8dd1575d6` was performed locally. Publishing and installation
testing of the full release matrix remain open.

## .NET 10 runtime upgrade

Verified September 18, 2026 in isolation:

- SDK 10.0.401 and .NET 10 target frameworks build all solution projects with
  zero warnings and errors.
- The Core suite passed 4,744 tests with 26 platform/fixture skips. The remaining
  Linux unit assemblies passed 632 tests with 48 platform-marked skips.
- Restored package-bearing projects reported no known vulnerable direct or
  transitive dependencies from the configured NuGet sources.
- The automatic-import smoke test passed against loopback Newznab and SABnzbd
  fixtures using a copied existing database. It moved the generated 610-second
  recording, removed the source, preserved the canonical filename and content
  hash, and retained exactly one destination after restart and reprocessing.
- No production configuration, download client, recording, or media library was
  used or modified.
