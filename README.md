# Gridironarr — Powered by NFLMeta

Gridironarr is a self-hosted NFL recording manager built on Sonarr. It uses
NFLMeta schedules, game identities and artwork to organize recordings by season
and week with Plex-compatible filenames.

**Private preview.** Start with [Docker Compose](docs/gridironarr/DOCKER.md),
[Unraid](docs/gridironarr/UNRAID.md) or the
[Windows launcher](docs/gridironarr/WINDOWS.md). Use the
[user guide](docs/gridironarr/USER_GUIDE.md) for first login and sync.

### Before connecting downloads

You can browse the catalogue without setting up a download client. Sync adds
missing seasons unmonitored. Monitoring makes selected games eligible for
automatic downloads when indexers and a client are enabled. Turn off automatic
search and RSS for manual selection. Disable Completed Download Handling to
review imports before a move can remove the downloaded source.

For help, see [support and privacy](docs/gridironarr/SUPPORT.md),
[recovery](docs/gridironarr/RECOVERY.md) and [security reporting](SECURITY.md).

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

See [interactive search results](docs/gridironarr/USER_GUIDE.md#interactive-search-results)
for matchup examples, search warnings and the difference between manual
searches and the [scheduled backlog](docs/gridironarr/USER_GUIDE.md#scheduled-nfl-backlog).

### Development

Use the [development guide](docs/gridironarr/DEVELOPMENT.md) and
[release checklist](docs/gridironarr/RELEASING.md). Work in isolation with
disposable media. Repository contributors should also read the workspace
instructions before changing code. See [contributing](CONTRIBUTING.md).

## Attribution and license

Gridironarr is a focused NFLMeta-powered fork of Sonarr. Sonarr's upstream
history, license, and required attribution are preserved in this repository.
Gridironarr-specific behavior and documentation are maintained here. This
project is licensed under the GNU General Public License v3.0; see
[LICENSE.md](LICENSE.md).
