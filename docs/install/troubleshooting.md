# Troubleshooting

**Windows x64** — See [the Windows guide](windows.md) for local paths, launcher settings and backups. Container paths below apply to Docker and Unraid.

Start with **System → Status** and **Activity → Queue**. Health messages
usually point to the setting to change.

## "directory does not appear to exist inside the container"

Full message: *You are using docker; download client SABnzbd places downloads
in /Complete/gridironarr but this directory does not appear to exist inside the
container.*

SABnzbd (or NZBGet) reports a folder that Gridironarr does not see at that
path. Finished games would stay in the queue.

1. Open **Setup → Download client**. The **Finished downloads folder** check
   shows the folder the client reports and suggests the matching folder inside
   Gridironarr.
2. Choose **Use this folder**, or fix the mounts so both containers share
   `/downloads` (see [How the folders fit together](folders.md)).

A category folder that does not exist yet is fine as long as the client's
completed folder above it exists. The client creates it with the first
download.

## The Library step says the folder is empty, but I have recordings

The NFL library mapping points to the wrong server folder, or to an empty
folder. On Unraid, open **Docker → Gridironarr → Edit**, set **NFL library** to
your NFL folder and choose **Apply**. With Docker Compose, fix the `/library`
volume and run `docker compose up -d`. Then reopen **Setup → Library**.

## "This folder is mounted read-only" or "inside the container itself"

- **Read-only:** remove `:ro` from the volume, or set the Unraid path's
  **Access Mode** to Read/Write.
- **Inside the container:** you chose a folder that is not a mount, such as
  `/`. Recordings there would be lost on the next update. Choose `/library`.
- **Permission denied** in the logs: the folder is not writable by UID 99,
  GID 100. See [Prepare the shares](unraid.md#3-prepare-the-shares).

## Plex: "No Plex TV library uses /library"

Plex sees the NFL folder under its own path. In **Setup → Plex**, choose the
Plex library that holds your NFL games and choose **Use this library**. If the
list has no NFL library, create a TV library in Plex for the NFL folder first.

If Plex still does not show a new game, check that Plex can see the file
(Plex → library → **Scan Library Files**) and that **Settings → Plex** (Connect)
has **Update Library** turned on.

## A download never starts in NZBGet

NZBGet may be paused, for example by a scheduler task that pauses downloads at
startup. Resume it in NZBGet, and check **Settings → SCHEDULER**.

## "NFL recording exists" when grabbing a release

Gridironarr refuses a manual grab for a game that already has a recording or
is already downloading, so it never overwrites a recording by accident. Delete
the recording first (from the game's details), or allow upgrades in the
quality profile.

## Picked games do not download

- The game has not aired, or NFLMeta has not reported a final result yet.
- No indexer has the game yet. RSS keeps watching, and older games are
  searched on a schedule (every few hours for recent games, weekly for older
  ones).
- **Search for picked games** is off for every indexer, or no indexer has
  automatic search on.
- The download client is turned off under **Settings → Download Clients**.

**System → Tasks → Search monitored NFL backlog** starts a search run.

## I cannot create an account

The account can only be created from a device on your local network, and
only once. Open Gridironarr from a computer on the same network, not through a
remote proxy.

## The container is unhealthy or keeps restarting

- Unraid: click the icon, choose **Logs**.
- Docker: `docker logs --tail=100 gridironarr`.

The first start creates the database and can take a few minutes. A
permission error on `/config` means the app data folder is not writable by
99:100.

## Getting help

Sign in to NFLMeta Community to [report a Gridironarr issue in Ask NFLMeta](https://community.nflmeta.org/session/sso?return_path=%2Fc%2Ffeedback)
or [request a feature](https://community.nflmeta.org/session/sso?return_path=%2Fc%2Ffeature-requests).
Include **Gridironarr** in the title.

For a bug report, include what you expected, what happened and how to reproduce it.
Open **Settings → NFLMeta → Downloads and support**, choose **Refresh
summary**, then **Download support summary**. Review the summary before sharing
details. Keep API keys, private URLs, personal information and raw logs out of community posts.
