# How the folders fit together

**Windows x64** — See [the Windows guide](windows.md) for local paths, launcher settings and backups. Container paths below apply to Docker and Unraid.

Every container sees its own set of folders. A folder on your server, such as
`/mnt/user/downloads`, can appear inside one container as `/downloads` and
inside another as `/data`. When SABnzbd tells Gridironarr "the game is in
`/downloads/complete/gridironarr`", that path only works if Gridironarr sees
the same server folder at the same path.

Most import problems with Sonarr-style apps come from this. Spend two minutes
on this page and setup will go smoothly.

## The three folders Gridironarr uses

| Container path | What it holds | Typical Unraid folder |
| --- | --- | --- |
| `/config` | Settings, database, backups and your NFLMeta key | `/mnt/user/appdata/gridironarr` |
| `/library` | Your NFL games, the folder your Plex NFL library uses | `/mnt/user/media/NFL` or `/mnt/user/TV Shows/NFL` |
| `/downloads` | The downloads share that SABnzbd or NZBGet also uses | `/mnt/user/downloads` |

The container runs as user `nobody` and group `users` (UID 99, GID 100), the
Unraid default. The library and downloads folders must be readable and
writable by that user.

## The recommended layout

Give SABnzbd (or NZBGet) and Gridironarr the same server folder at the same
container path:

```
Server folder                     SABnzbd sees      Gridironarr sees
/mnt/user/downloads           ->  /downloads    ->  /downloads
/mnt/user/downloads/complete      /downloads/complete
/mnt/user/downloads/complete/gridironarr
                                  /downloads/complete/gridironarr   (same path)
```

SABnzbd's completed folder is `/downloads/complete`, and the `gridironarr`
category saves into `/downloads/complete/gridironarr`. Gridironarr finds the
file at exactly that path. No remote path mapping is needed.

![SABnzbd and Gridironarr share /mnt/user/downloads at /downloads; Gridironarr moves games into /library, which Plex sees at its own path](images/folders-diagram.svg)

Gridironarr moves each finished game from `/downloads/...` into `/library`,
renames it, and asks Plex to scan that season folder.

## When the paths differ

Many SABnzbd templates mount the downloads share somewhere else, for example
`/data` or `/config/Downloads`. Then SABnzbd reports
`/data/complete/gridironarr`, a path that does not exist in Gridironarr.

You have two choices:

1. **Change the mount** so both containers use the same container path. This
   is the cleanest fix. In SABnzbd, the completed folder setting must then match
   the new path.
2. **Let setup add a mapping.** The Download client step in the setup wizard
   notices the difference, suggests the matching folder inside Gridironarr and
   saves a remote path mapping with one click. See
   [the setup wizard](setup-wizard.md#3-download-client).

A common mistake is mounting only the completed folder
(`/mnt/user/downloads/complete`) at `/downloads`. Gridironarr then sees the
category folder at `/downloads/gridironarr` while SABnzbd reports
`/downloads/complete/gridironarr`. Setup detects this and offers the right
folder, but mounting the whole downloads share is simpler.

## Use a dedicated category

Use a category that only Gridironarr uses, such as `gridironarr`. Do not
reuse the `tv` (or any other) category from Sonarr: both apps would try to
import the same downloads.

## Plex sees the library at its own path

Plex often mounts the same NFL folder under a different path, for example
`/tv/NFL`. That is fine. The Plex step in setup asks which Plex library holds
your NFL games and saves the translation, so Plex refreshes the right folder.

## Folder checklist

- [ ] The NFL folder exists (it can be empty) and is writable by 99:100.
- [ ] The downloads share is the same one SABnzbd or NZBGet uses.
- [ ] SABnzbd or NZBGet has a `gridironarr` category.
- [ ] App data is a new, private folder used only by Gridironarr.

Continue with [Docker Compose](docker.md), [Windows](windows.md) or [Unraid Community Applications](unraid.md).
