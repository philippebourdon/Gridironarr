# Gridironarr — Powered by NFLMeta

**Purpose-built for pro football**

Gridironarr is a free, self-hosted NFL game library manager built on Sonarr.
Follow your team all season or pick a single matchup. Gridironarr uses
NFLMeta’s schedule to match recordings to games and organize them for Plex
by NFL season, week and playoff round.

[**Watch the 61-second demo on YouTube**](https://www.youtube.com/watch?v=6_Se0UQ25JM) · See how to follow a team and browse your games in Plex.

<a href="https://www.youtube.com/watch?v=6_Se0UQ25JM"><img src="https://i.ytimg.com/vi/6_Se0UQ25JM/maxresdefault.jpg" width="560" alt="Watch the Gridironarr and NFLMeta for Plex demo on YouTube" /></a>

Install with the step-by-step [install guide](docs/install/README.md) for
[Unraid Community Applications](docs/install/unraid.md), Linux x64 with Docker Compose or [Windows x64](docs/install/windows.md).
A setup wizard connects NFLMeta, your
library, SABnzbd or NZBGet, your Usenet indexers and Plex. See the
[user guide](docs/gridironarr/USER_GUIDE.md).

### Watch in Plex with NFLMeta for Plex

Pair Gridironarr with [NFLMeta for Plex](docs/install/plex.md), NFLMeta's
hosted Plex metadata agent. It is included with the free NFLMeta plan and uses
the same API key. Your NFL library gets season posters, matchup titles, final
scores, game recaps, players and coaches, and week, playoff and Super Bowl
artwork. Gridironarr already names games the way the agent expects. It
needs Plex Media Server 1.43.0 or newer. See [nflmeta.org/plex](https://nflmeta.org/plex).

### How it works

You pick games by season, team, week or single game on the NFL Seasons page,
or choose **Pick later** in setup. Nothing downloads until you pick. Once
NFLMeta reports a picked game as final, Gridironarr finds a matching release
through RSS and a bounded search (one game date at most every 15 minutes),
then renames and moves it into your library. You can also search a game's
releases and pick one yourself. There is no searching for games by name, and
no torrent support.

For help, see [support and privacy](docs/gridironarr/SUPPORT.md),
[recovery](docs/gridironarr/RECOVERY.md) and [security reporting](SECURITY.md).

The fork starts from Sonarr `v4.0.19.2979`, commit
`4ff1b780010d3d9ec76a4864dce96b6494e9caea`. Upstream history, licensing, and
attribution are preserved. Normal catalogue searches use NFLMeta exclusively;
local fixture data is used only in explicit development tests.

### Development

Use the [development guide](docs/gridironarr/DEVELOPMENT.md) and
[release checklist](docs/gridironarr/RELEASING.md). Work in isolation with
disposable media. See [contributing](CONTRIBUTING.md).

## Attribution and license

Gridironarr is a focused NFLMeta-powered fork of Sonarr. Sonarr's upstream
history, license, and required attribution are preserved in this repository.
Gridironarr-specific behavior and documentation are maintained here. This
project is licensed under the GNU General Public License v3.0; see
[LICENSE.md](LICENSE.md).
