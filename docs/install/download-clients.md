# Set up the download client

**Windows x64** — See [the Windows guide](windows.md) for local paths, launcher settings and backups. Container paths below apply to Docker and Unraid.

Gridironarr sends each game to SABnzbd or NZBGet with its own category. The
category decides where the finished game is saved. Set it up before running
the setup wizard.

Use a category that only Gridironarr uses. Do not reuse Sonarr's `tv`
category (or any other app's category): both apps would try to import the
same downloads.

## SABnzbd

### Folders

Open **Config → Folders** (gear icon, then **Folders**).

![SABnzbd Config → Folders with the temporary folder /downloads/incomplete and the completed folder /downloads/complete](images/20-sab-folders.png)

- **Temporary Download Folder:** for example `/downloads/incomplete`.
- **Completed Download Folder:** for example `/downloads/complete`.

These are paths inside the SABnzbd container. With the
[recommended layout](folders.md#the-recommended-layout), Gridironarr sees the
same paths. Choose **Save Changes** if you changed anything.

### Category

Open **Config → Categories**. In the empty row:

![SABnzbd Config → Categories with a gridironarr row whose Folder/Path is gridironarr](images/21-sab-categories.png)

| Column | Value |
| --- | --- |
| Category | `gridironarr` |
| Priority | Default |
| Processing | `+Delete` (repair, unpack and delete) |
| Script | None |
| Folder/Path | `gridironarr` |
| Indexer Categories / Groups | Leave empty |

Choose **Add**. Finished games now go to
`/downloads/complete/gridironarr`. The text above the table shows the base:
"Relative folders are based on: /downloads/complete". SABnzbd creates the
folder with the first download, so it is fine if it does not exist yet.

If you use **Config → Sorting**, make sure no sorter applies to the
`gridironarr` category. Gridironarr renames games itself.

### API key

Open **Config → General** and copy the **API Key** (not the NZB Key) from the
Security section. You paste it into the Gridironarr setup wizard.

![SABnzbd Config → General Security section with the API Key and NZB Key fields (masked here)](images/22-sab-api-key.png)

You also need SABnzbd's address and port, for example `192.168.1.10` and
`8080`. On Unraid, use the server's IP address and the SABnzbd web UI port shown
on the Docker page.

## NZBGet

### Paths

Open **Settings → PATHS**.

![NZBGet Settings → Paths with DestDir /downloads/complete and InterDir /downloads/incomplete](images/23-nzbget-paths.png)

- **DestDir:** for example `/downloads/complete`.
- **InterDir:** for example `/downloads/incomplete`.

### Category

Open **Settings → CATEGORIES**. Use an empty category slot or choose
**Add another category** at the bottom.

![NZBGet Settings → Categories with Category5 named gridironarr and an empty DestDir](images/24-nzbget-categories.png)

| Option | Value |
| --- | --- |
| Name | `gridironarr` |
| DestDir | Leave empty |
| Unpack | Yes |
| Extensions | Leave empty |
| Aliases | Leave empty |

With DestDir empty and **Settings → PATHS → AppendCategoryDir** set to Yes (the
default), finished games go to `/downloads/complete/gridironarr`.

Choose **Save all changes**, then reload NZBGet when it asks.

### Username and password

Gridironarr connects with NZBGet's control account: **Settings → SECURITY →
ControlUsername** and **ControlPassword**. NZBGet's built-in defaults are
`nzbget` and `tegbzn6789`; some images set them from environment variables
instead, so check the container's settings. Change a default password.

### Paused downloads

If NZBGet's scheduler pauses downloads (for example a task that pauses at
startup), games Gridironarr sends wait in NZBGet's queue until you resume it.
Check **Settings → SCHEDULER** if downloads never start.

## Switching clients

Connect one client. If you switch from SABnzbd to NZBGet, turn the old one off
under **Settings → Download Clients** or delete it, then run the Download
client step in **Setup** again so it checks the new client's folder.

Next: [First run and setup wizard](setup-wizard.md).
