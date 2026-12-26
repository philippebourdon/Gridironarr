# Install with Docker Compose

This page is for Linux x64 (x86-64 / amd64) hosts with Docker Engine and Docker Compose v2 or later, including Ubuntu and Debian hosts. The image does not include an ARM build.
Read [How the folders fit together](folders.md) first.

## 1. Choose the folders

The example below uses these server folders. Change them to match your server.

| Server folder | Purpose | Container path |
| --- | --- | --- |
| `/srv/gridironarr/config` | Gridironarr settings, private | `/config` |
| `/srv/media/NFL` | NFL recordings, also used by Plex | `/library` |
| `/srv/downloads` | Downloads share, also used by SABnzbd | `/downloads` |

Create them and give them to UID 99, GID 100, the container's user. If your
other media containers run as another user, use that `user:` value instead and
own the folders accordingly.

```sh
sudo install -d -o 99 -g 100 -m 0700 /srv/gridironarr/config
sudo install -d -o 99 -g 100 -m 0775 /srv/media/NFL /srv/downloads
```

If `/srv/media/NFL` already holds recordings, keep it and only make sure that
UID 99 (or your chosen user) can read and write it.

## 2. Create the Compose file

Create a folder such as `/srv/gridironarr` and save this as
`compose.yaml`. It shows SABnzbd next to Gridironarr so you can see the shared
`/downloads` path. If SABnzbd already runs elsewhere, keep only the
`gridironarr` service and make sure SABnzbd's downloads share is mounted at
`/downloads` there too.

```yaml
services:
  gridironarr:
    image: ghcr.io/philippebourdon/gridironarr:latest
    container_name: gridironarr
    user: "99:100"
    init: true
    restart: unless-stopped
    stop_grace_period: 1m
    security_opt:
      - no-new-privileges:true
    ports:
      - "${GRIDIRONARR_HOST_PORT:-9191}:9191"
    volumes:
      - /srv/gridironarr/config:/config
      - /srv/media/NFL:/library
      - /srv/downloads:/downloads

  # Optional: SABnzbd with the same /downloads path.
  sabnzbd:
    image: lscr.io/linuxserver/sabnzbd:latest
    container_name: sabnzbd
    environment:
      - PUID=99
      - PGID=100
      - TZ=America/New_York
    restart: unless-stopped
    ports:
      - "8080:8080"
    volumes:
      - /srv/sabnzbd/config:/config
      - /srv/downloads:/downloads
```

In SABnzbd, set **Config → Folders → Completed Download Folder** to
`/downloads/complete` and **Temporary Download Folder** to
`/downloads/incomplete`.

The web interface uses host port 9191 by default. To choose another free port,
put `GRIDIRONARR_HOST_PORT=9292` in a file named `.env` beside `compose.yaml`.
Run `docker compose up -d` to apply it, then open `http://<server-ip>:9292`.
Leave the container port on the right at 9191 so health checks keep working.

The example publishes to your network. For access only from the server,
use `"127.0.0.1:${GRIDIRONARR_HOST_PORT:-9191}:9191"` and connect through an SSH
tunnel or reverse proxy.

## 3. Start it

```sh
cd /srv/gridironarr
docker compose pull
docker compose up -d
docker compose ps
```

Wait until the `gridironarr` service shows `healthy`. The first start creates
the database and can take a few minutes. Then open
`http://<server-ip>:9191` or your chosen host port.

If the container keeps restarting, check the log:

```sh
docker compose logs --tail=100 gridironarr
```

A permission error on `/config`, `/library` or `/downloads` means the folder
owner does not match the `user:` value.

## Plain docker run

The same container without Compose:

```sh
docker run -d --name gridironarr \
  --user 99:100 --init --restart unless-stopped \
  -p 9191:9191 \
  -v /srv/gridironarr/config:/config \
  -v /srv/media/NFL:/library \
  -v /srv/downloads:/downloads \
  ghcr.io/philippebourdon/gridironarr:latest
```

For a custom port with `docker run`, replace `-p 9191:9191` with `-p 9292:9191`.

Next: [Set up the download client](download-clients.md), then the
[setup wizard](setup-wizard.md).
