# Install Gridironarr on Unraid

Gridironarr is available in **Unraid Community Applications**. Use the **Apps** tab to install it or add the container manually.

These steps assume SABnzbd or NZBGet already runs on Unraid as a Docker
container. If you have not read [How the folders fit together](folders.md),
read it first.

## 1. Check your download client's mounts

Open **Docker**, click your SABnzbd (or NZBGet) icon and choose **Edit**. Find
the path that points to your downloads share and note two things:

| Example | Your value |
| --- | --- |
| Host path: `/mnt/user/downloads` | |
| Container path: `/downloads` | |

Then open the client's own settings and note its completed folder:

- SABnzbd: **Config → Folders → Completed Download Folder**, for example
  `/downloads/complete`.
- NZBGet: **Settings → Paths → DestDir**, for example `/downloads/complete`.

If the container path is `/downloads` and the completed folder is under it,
you have the recommended layout. Otherwise, either change the client to use
`/downloads` or keep it as is and let the setup wizard add a mapping later.

## 2. Add the Gridironarr category

Create a category named `gridironarr` in SABnzbd or NZBGet, as described in
[Set up the download client](download-clients.md), so finished games land in
`<completed folder>/gridironarr`. You do not need to create that folder; the
client creates it with the first download.

## 3. Prepare the shares

You need:

- **An NFL library folder.** If you already have NFL games, use their
  folder, the one your Plex NFL library points to. If you are starting from
  scratch, create an empty folder, for example `/mnt/user/media/NFL`.
- **The downloads share** from step 1.
- **App data.** Create a writable folder such as `/mnt/user/appdata/gridironarr`
  for the container settings.

Gridironarr runs as `nobody:users` (99:100), like most Unraid containers.
Shares created by Unraid already use this owner. To check a folder, open the
Unraid **Terminal** and run:

```sh
ls -ld "/mnt/user/media/NFL" /mnt/user/downloads
```

The owner should read `nobody users`. If a folder was created by another tool
and shows `root root`, fix only that folder:

```sh
chown -R nobody:users "/mnt/user/media/NFL"
chmod -R u+rwX,g+rwX "/mnt/user/media/NFL"
```

## 4. Install the container

### Install from Community Applications

1. Open **Apps** in Unraid, search for **Gridironarr** and choose **Install**.
2. Check the port and folder mappings against the template fields below.
3. Select **Apply** to start the container.

### Alternative manual setup

1. Open **Docker → Add Container**.
2. Set **Template** to the template URL:
   `https://raw.githubusercontent.com/philippebourdon/PBLabs/main/templates/gridironarr.xml`,
   or fill in the fields below by hand. Set **Repository** to
   `ghcr.io/philippebourdon/gridironarr:latest`.
3. Add the variable `GRIDIRONARR_PLATFORM` with the value `unraid` if you are filling in the fields manually. The template includes it.
4. Choose **Apply**.

### Template fields

| Field | Container side | Set to | Notes |
| --- | --- | --- | --- |
| Name | | `gridironarr` | |
| Repository | | `ghcr.io/philippebourdon/gridironarr:latest` | Filled in by the template. |
| Network Type | | `Bridge` | |
| Web UI port | `9191` | `9191`, or any free host port | The address you open in the browser. |
| NFL library | `/library` | Your NFL folder, for example `/mnt/user/media/NFL` | Same folder Plex uses. Empty is fine for a fresh start. |
| Downloads | `/downloads` | The share your download client uses, normally `/mnt/user/downloads` | Mount the whole share, not only `complete`. |
| App data | `/config` | `/mnt/user/appdata/gridironarr` | Shown under **Show more settings**. Do not share it with another app. |

Leave the remaining settings at their defaults. Do not set **Privileged**.

If your download client uses a container path other than `/downloads` (for
example `/data`), you can set the Gridironarr Downloads container path to
the same value. Click the pencil icon next to **Downloads** and change
**Container Path**. Then no mapping is needed.

## 5. Wait for the first start

The first start creates the database. Open **Docker** and wait until the
Gridironarr icon shows **started**. With **Advanced View** on, the uptime
reads **(healthy)** after a minute or two. Then click the icon and choose **WebUI**, or open
`http://<server-ip>:9191`. If that port is busy, edit **Web UI port** in the
container settings, enter a free host port such as `9292`, click **Apply**,
and open `http://<server-ip>:9292`. Leave the container port at 9191.

Next: [First run and setup wizard](setup-wizard.md).

## Changing a mount later

Open **Docker → Gridironarr → Edit**, change the path and choose **Apply**.
Unraid recreates the container. Your settings in app data are kept. Then
open **Setup** again to recheck the library and download folder.
