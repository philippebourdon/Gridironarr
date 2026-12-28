# Install Gridironarr

Gridironarr records NFL games for your Plex server. You pick seasons, teams,
weeks or single games. Gridironarr finds each game on your Usenet indexers,
sends it to SABnzbd or NZBGet, then renames and moves the finished recording
into your NFL library with NFLMeta's Plex-ready names.

Gridironarr runs as a Docker container. This guide covers Unraid and plain
Docker (Docker Compose) step by step, including the folders, the download
client category and every setup screen.

## Pages in this guide

1. [Before you start](#before-you-start): what you need
2. [How the folders fit together](folders.md): read this first, it prevents
   almost every import problem
3. Install the container:
   - [Unraid](unraid.md)
   - [Docker Compose](docker.md)
4. [Set up the download client](download-clients.md): SABnzbd or NZBGet
   category
5. [First run and setup wizard](setup-wizard.md): account, NFLMeta key,
   library, download client, indexers, Plex, picking games
6. [After setup](after-setup.md): picking games, searching yourself, existing
   recordings and Rename all, checking that everything works
7. [Use NFLMeta for Plex](plex.md): season posters, matchups, scores, recaps
   and artwork for your games in Plex
8. [Troubleshooting](troubleshooting.md)
9. [Update, back up and uninstall](maintenance.md)

## Before you start

| You need | Notes |
| --- | --- |
| Unraid 6.12 or later, or a Linux host with Docker and Docker Compose | The image is Linux x64. |
| SABnzbd or NZBGet | Running in Docker on the same server is the usual setup. Torrent clients are not supported. |
| At least one Newznab (Usenet) indexer | With its URL and API key. |
| A Usenet provider | Configured in SABnzbd or NZBGet. |
| A free NFLMeta API key | Create an account at [nflmeta.org/sign-up](https://nflmeta.org/sign-up), then copy the key from [your account page](https://nflmeta.org/customer-portal). |
| Plex Media Server (optional) | With a TV library for NFL games. Gridironarr asks Plex to refresh after each import. Use [NFLMeta for Plex](plex.md) (server 1.43.0 or newer) as that library's agent. |
| A folder for NFL recordings | An existing NFL folder, or an empty one if you are starting from scratch. |

> **Watching in Plex?** Set your NFL library's agent to
> [NFLMeta for Plex](plex.md). It is free with the same NFLMeta key and turns
> Gridironarr's recordings into a proper football library with season posters,
> matchups, scores and recaps.

Gridironarr never downloads anything until you pick games. Setup can finish
with nothing picked.

## The short version

If you already run SABnzbd on Unraid with the downloads share mounted at
`/downloads`:

1. In SABnzbd, add a category named `gridironarr` with the folder
   `gridironarr` (Config → Categories).
2. Install Gridironarr from Community Applications. Set **NFL library** to
   your NFL folder and **Downloads** to the same share SABnzbd uses
   (`/mnt/user/downloads`).
3. Open the web UI, create your account and follow the six setup steps.

The rest of this guide explains each of these steps and what to do when your
layout differs.

## About Gridironarr

Gridironarr is a GPLv3 fork of [Sonarr](https://sonarr.tv). It uses
[NFLMeta](https://nflmeta.org/gridironarr) for schedules, results and game
names. It is not affiliated with the NFL or the Sonarr project.
