# First isolated workflow validation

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
