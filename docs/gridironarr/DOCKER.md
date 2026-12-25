# Gridironarr on Docker

The Linux x64 preview runs on your own server. You need Docker Compose,
a Gridironarr image, a personal NFLMeta key and three separate directories.
You can browse the catalogue without connecting a download client.

## Start a private preview

1. Obtain the exact image tag or digest from your preview distributor.
   Pull that image first, or load the supplied image archive with
   `docker load -i gridironarr-image.tar`. The Compose file uses local images
   and never fetches a moving tag on startup.
2. Copy [compose.yaml](../../distribution/gridironarr/compose.yaml) into a new
   folder. Create a file named `.env` alongside it. Replace the example tag and
   directories with your own. The example assumes a locally built candidate.

   ```dotenv
   GRIDIRONARR_IMAGE=gridironarr-phase3:candidate
   GRIDIRONARR_CONFIG=/srv/gridironarr/config
   GRIDIRONARR_LIBRARY=/srv/gridironarr/library
   GRIDIRONARR_DOWNLOADS=/srv/gridironarr/downloads
   ```

3. Create those directories on the correct storage devices before startup.
   The default container user is UID 99, GID 100. Give it access to these
   directories only. Keep config private. For a new, empty test installation
   using the example paths you can run the following commands.

   ```sh
   sudo install -d -o 99 -g 100 -m 0700 /srv/gridironarr/config
   sudo install -d -o 99 -g 100 -m 0770 /srv/gridironarr/library /srv/gridironarr/downloads
   docker compose config --quiet
   docker compose up -d
   docker compose ps
   ```

4. Open <http://127.0.0.1:9191> **on the Docker host**. The default port
   binding is local. For a remote server, use an SSH tunnel or a private
   HTTPS reverse proxy. Keep authentication enabled.
5. Create your account on the first visit by choosing a username and a
   password of at least 8 characters. Account creation only works from the
   local network. Nothing is generated or written to the config directory.
   Set `GRIDIRONARR_LIBRARY` to the folder that already holds your NFL
   recordings (the one Plex uses) so Gridironarr recognizes them. Gridironarr
   only sees folders mounted into the container.
6. Follow the setup wizard. Choose `/library` as the library and check that the
   Library step reports the recordings you expect. Complete the
   [first sync](USER_GUIDE.md). Leave the download client disconnected until
   you have verified the library and reviewed your automation settings.

The service checks `/ping` during startup. Allow several minutes for the first
database migration. A missing bind directory stops Compose. If a volume is
offline, restore the mount before starting the service.

## Update or remove

Run `docker compose stop`, snapshot the entire config directory and keep the
current image digest. Load the new image, update `GRIDIRONARR_IMAGE` and run
`docker compose up -d`. Check login, storage, monitoring and history before
resuming downloads. Follow [rollback instructions](RECOVERY.md) if needed.
`docker compose down` removes the container and its Compose network. Your
bind-mounted configuration and recordings stay on the host.
