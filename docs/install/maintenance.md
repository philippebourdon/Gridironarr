# Update, back up and uninstall

**Windows x64** — See [the Windows guide](windows.md) for local paths, launcher settings and backups. Container paths below apply to Docker and Unraid.

## Back up

Everything Gridironarr needs is in the app data folder (`/config`): settings,
database, your account and the NFLMeta key. Your recordings are in the library
folder and are not part of app data.

- **Automatic backups:** Gridironarr keeps scheduled backups under
  **System → Backup**. They include settings and the database, but not the
  NFLMeta key file. Keep your key in your password manager; you can copy it
  again from [your NFLMeta account](https://nflmeta.org/account).
- **Full backup:** stop the container, copy the whole app data folder
  (including hidden files), start it again. On Unraid, the Appdata Backup
  plugin does this on a schedule.
- Keep the hidden `.gridironarr-root` file in the library folder when you move
  or restore recordings. It identifies the library.

Treat backups as secrets: they contain API keys for your indexers and
download client.

## Update

Gridironarr does not update itself. Updates come as a new container image.

### Unraid

1. Open **Docker**. When an update is available, the container shows
   **update ready**.
2. Click the icon and choose **Update**, or use **Check for Updates** first.
3. Unraid pulls the new image and recreates the container with the same paths.
   Your settings are kept.

### Docker Compose

```sh
cd /srv/gridironarr
docker compose pull gridironarr
docker compose up -d gridironarr
```

After an update, open **System → Status** and check the version and Health.

## Move to another server

1. Stop Gridironarr on the old server.
2. Copy the app data folder to the new server.
3. Install Gridironarr on the new server with the same container paths
   (`/config`, `/library`, `/downloads`), pointing to the copied app data and
   your library.
4. Start it and sign in with your existing account. Run **Setup** again to
   check the library, download folder and Plex.

Never run two Gridironarr containers against the same app data.

## Uninstall

1. Remove the container:
   - Unraid: **Docker → Gridironarr icon → Remove**. Tick **also remove
     image** if you want to free the space.
   - Docker Compose: `docker compose down`.
2. Optionally delete the app data folder, for example
   `/mnt/user/appdata/gridironarr`.
3. In SABnzbd or NZBGet, delete the `gridironarr` category if you no longer
   need it.

Removing Gridironarr does not touch your recordings. They stay in the library
folder and keep playing in Plex.
