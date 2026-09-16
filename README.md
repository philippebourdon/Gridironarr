# Gridironarr — Powered by NFLMeta

Gridironarr is an NFL recording manager built as a Sonarr fork, powered by
NFLMeta's schedules, game identities, artwork, and Plex-compatible filenames.
It is currently a working Docker preview with manual release selection and
automatic completed-download imports.

### What works today

- Connect NFLMeta through **Settings → NFLMeta** and search individual matchups.
- Add one game, browse the full season schedule, and monitor only your selection.
- Search connected indexers interactively and send a chosen release to SABnzbd.
- Rename and move completed SABnzbd downloads into the NFL library after a
  verified transfer, refusing replacements.
- Browse and index existing recordings and view NFLMeta artwork and schedules.

Monitored NFL games are searched automatically after they air, and future games
are picked up when releases become available. Unmonitored games are never
searched. Completed Download Handling renames and moves successful imports into
the NFL library. Interactive search remains available when you want to choose a
specific release.

Start with the [user guide](docs/gridironarr/USER_GUIDE.md). Release builds and
Docker updates are described in the [release guide](docs/gridironarr/RELEASING.md).
See [TODO.md](TODO.md) for priorities and [HANDOFF.md](HANDOFF.md) for current
implementation, validation, deployment, and production boundaries.

The fork starts from Sonarr `v4.0.19.2979`, commit
`4ff1b780010d3d9ec76a4864dce96b6494e9caea`. Upstream history, licensing, and
attribution are preserved. Normal catalogue searches use NFLMeta exclusively;
local fixture data is used only in explicit development tests.

### Adding a single game

Search for a matchup and choose **Add game**. Gridironarr loads the full NFL
season schedule from NFLMeta so games can be identified and organized by week.
Seeing every game in the season is schedule metadata, not a request to download
the season. Only the game you selected is monitored until you explicitly change
monitoring settings.

See [development instructions](docs/gridironarr/DEVELOPMENT.md), the
[architecture note](docs/gridironarr/ARCHITECTURE.md), and the [Unraid preview
notes](docs/gridironarr/UNRAID.md). The repository is
https://github.com/philippebourdon/Gridironarr; `upstream` remains Sonarr.

Read [HANDOFF.md](HANDOFF.md) and [AGENTS.md](AGENTS.md) before development.
Develop with isolated configuration and disposable media. Production Plex,
Sonarr, and SAB settings remain outside this application's modification scope.

## Contributing

Use the [development guide](docs/gridironarr/DEVELOPMENT.md) to build and test
Gridironarr in isolation. Bug reports and feature requests belong in this
repository's GitHub issue tracker and should include the Gridironarr version,
deployment type, and relevant logs.

## Attribution and license

Gridironarr is a focused NFLMeta-powered fork of Sonarr. Sonarr's upstream
history, license, and required attribution are preserved in this repository.
Gridironarr-specific behavior and documentation are maintained here. This
project is licensed under the GNU General Public License v3.0; see
[LICENSE.md](LICENSE.md).
