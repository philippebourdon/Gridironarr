# Gridironarr — Powered by NFLMeta

Gridironarr is an NFL recording manager being developed as a Sonarr fork.
NFLMeta supplies football schedules, game identities, and Plex-compatible
numbering. The initial milestone is one manually selected game downloaded through
test fixtures and safely imported into a disposable library.

The local `gridironarr` branch starts from Sonarr `v4.0.19.2979`, commit
`4ff1b780010d3d9ec76a4864dce96b6494e9caea`. The `upstream` remote points to
https://github.com/Sonarr/Sonarr.git, with upstream history and tags preserved.
The unchanged baseline has been built and run in isolation. The first NFLMeta
integration supports live NFLMeta provider catalogues, season/team search, stable game IDs, interactive
release searches, the existing SABnzbd adapter, and protected manual imports.
This is a development prototype. Enter your NFLMeta API key in Settings → NFLMeta; ordinary search uses NFLMeta and never falls back to TVDB.
Offline fixtures are available only for explicit development tests.

### Adding a single game

Search for a matchup and choose **Add game**. Gridironarr loads the full NFL
season schedule from NFLMeta so games can be identified and organized by week.
Seeing every game in the season is expected: those entries are schedule metadata,
not downloaded recordings or a request to download the season.

**Only the game you selected is monitored.** Other games and newly announced
games remain unmonitored unless you explicitly change their monitoring settings.
The `NFL <year>` folder groups recordings by season; it does not select the whole
season for download. Adding a game starts no download or automatic search.
Use **View game → Search** to choose a release yourself.
See the [user guide](docs/gridironarr/USER_GUIDE.md) for dates, completed-download
review, and writable versus read-only library destinations.

See [development instructions](docs/gridironarr/DEVELOPMENT.md) and the
[architecture note](docs/gridironarr/ARCHITECTURE.md). The Gridironarr repository is
https://github.com/philippebourdon/Gridironarr (`origin`); `upstream` remains Sonarr.

An isolated Docker preview is available; see [Unraid preview notes](docs/gridironarr/UNRAID.md).

Read [HANDOFF.md](HANDOFF.md) and [AGENTS.md](AGENTS.md) before development.
Use separate configuration, ports, and disposable media; production Plex,
Sonarr, download clients, and recordings are outside development scope.

Sonarr's upstream README follows. Its links and feature descriptions refer to
Sonarr. Upstream licensing and attribution remain in place.

---

# <img width="24px" src="./Logo/256.png" alt="Sonarr"></img> Sonarr

[![Translated](https://translate.servarr.com/widget/servarr/sonarr/svg-badge.svg)](https://translate.servarr.com/engage/servarr/)
[![Backers on Open Collective](https://opencollective.com/Sonarr/backers/badge.svg)](#backers)
[![Sponsors on Open Collective](https://opencollective.com/Sonarr/sponsors/badge.svg)](#sponsors)
[![Mega Sponsors on Open Collective](https://opencollective.com/Sonarr/megasponsors/badge.svg)](#mega-sponsors)

Sonarr is a PVR for Usenet and BitTorrent users. It can monitor multiple RSS feeds for new episodes of your favorite shows and will grab, sort and rename them. It can also be configured to automatically upgrade the quality of files already downloaded when a better quality format becomes available.

## Getting Started

- [Download/Installation](https://sonarr.tv/#downloads-v3)
- [FAQ](https://wiki.servarr.com/sonarr/faq)
- [Wiki](https://wiki.servarr.com/Sonarr)
- [v4 Beta API Documentation](https://sonarr.tv/docs/api)
- [Donate](https://sonarr.tv/donate)

## Support

Note: GitHub Issues are for Bugs and Feature Requests Only

- [Forums](https://forums.sonarr.tv/)
- [Discord](https://discord.gg/M6BvZn5)
- [GitHub - Bugs and Feature Requests Only](https://github.com/Sonarr/Sonarr/issues)
- [IRC](https://web.libera.chat/?channels=#sonarr)
- [Reddit](https://www.reddit.com/r/sonarr)
- [Wiki](https://wiki.servarr.com/sonarr)

## Features

### Current Features

- Support for major platforms: Windows, Linux, macOS, Raspberry Pi, etc.
- Automatically detects new episodes
- Can scan your existing library and download any missing episodes
- Can watch for better quality of the episodes you already have and do an automatic upgrade. _eg. from DVD to Blu-Ray_
- Automatic failed download handling will try another release if one fails
- Manual search so you can pick any release or to see why a release was not downloaded automatically
- Fully configurable episode renaming
- Full integration with SABnzbd and NZBGet
- Full integration with Kodi, Plex (notification, library update, metadata)
- Full support for specials and multi-episode releases
- And a beautiful UI

## Contributing

### Development

This project exists thanks to all the people who contribute. [Contribute](CONTRIBUTING.md).

<a href="https://github.com/Sonarr/Sonarr/graphs/contributors"><img src="https://opencollective.com/Sonarr/contributors.svg?width=890&button=false" /></a>

### Supporters

This project would not be possible without the support of our users and software providers.
[**Become a sponsor or backer**](https://opencollective.com/sonarr) to help us out!

#### Mega Sponsors

[![Sponsors](https://opencollective.com/sonarr/tiers/mega-sponsor.svg?width=890)](https://opencollective.com/sonarr/contribute/mega-sponsor-21443/checkout)

#### Sponsors

[![Flexible Sponsors](https://opencollective.com/sonarr/sponsors.svg?width=890)](https://opencollective.com/sonarr/contribute/sponsor-21457/checkout)

#### Backers

[![Backers](https://opencollective.com/sonarr/backers.svg?width=890)](https://opencollective.com/sonarr/contribute/backer-21442/checkout)

#### JetBrains

Thank you to [<img src="https://resources.jetbrains.com/storage/products/company/brand/logos/jetbrains.png" alt="JetBrains" width="96">](http://www.jetbrains.com/) for providing us with free licenses to their great tools

[<img src="https://resources.jetbrains.com/storage/products/company/brand/logos/TeamCity.png" alt="TeamCity" width="64">](http://www.jetbrains.com/teamcity/)

[<img src="https://resources.jetbrains.com/storage/products/company/brand/logos/ReSharper.png" alt="ReSharper" width="64">](http://www.jetbrains.com/resharper/)

[<img src="https://resources.jetbrains.com/storage/products/company/brand/logos/dotTrace.png" alt="dotTrace" width="64">](http://www.jetbrains.com/dottrace/)

[<img src="https://resources.jetbrains.com/storage/products/company/brand/logos/Rider.png" alt="Rider" width="64">](http://www.jetbrains.com/rider/)

### Licenses

- [GNU GPL v3](http://www.gnu.org/licenses/gpl.html)
- Copyright 2010-2024
