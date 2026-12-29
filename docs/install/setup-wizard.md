# First run and setup wizard

**Windows x64** — See [the Windows guide](windows.md) for local paths, launcher settings and backups. Container paths below apply to Docker and Unraid.

On Windows, use the localhost address shown in the launcher. On Docker or Unraid, open Gridironarr in your browser at `http://<server-ip>:9191` (or the host
port you chose).

## Create your account

On the first visit, Gridironarr asks you to create the account you will sign
in with. There is no default password.

![Create your account page with Username, Password and Confirm password fields](images/01-create-account.png)

1. Choose a username.
2. Choose a password of at least 8 characters and type it again.
3. Choose **Create account**.

For safety, the account can only be created from a device on your local
network, and only once. You can change the password later under
**Settings → General → Security**.

After signing in, the setup wizard opens. It has six steps shown at the top of
the page. A green check marks a finished step. You can come back to **Setup**
in the menu at any time.

## 1. NFLMeta

Gridironarr gets the NFL schedule, results and game names from NFLMeta.

![Setup step 1, Connect NFLMeta, with the NFLMeta API key field](images/02-setup-nflmeta.png)

1. Choose [Create a free NFLMeta account](https://nflmeta.org/sign-up) if needed.
   After verifying your sign-in, choose [Find my API key](https://nflmeta.org/customer-portal).
   Older versions have links under the **i** button. Use the customer portal for the key.
2. Paste the key into **NFLMeta API key**.
3. Choose **Test and save**.

If available, **Share optional setup diagnostics** starts unchecked. Turning it
on reports the platform and setup start immediately. While checked, testing
can report a verified save, a verification failure or a storage failure.
Uncheck it to stop future reports. Setup works either way.

![The NFLMeta help panel with the sign-up and account page links](images/03-setup-nflmeta-help.png)

The key is stored in app data (`/config/nflmeta-api-key`) and never shown
again. To replace it, paste a new key here.

## 2. Library

Choose the folder for your NFL games. The screenshot shows Docker.

![Library folder picker listing the folders mounted into the container, /downloads/ and /library/](images/04-setup-library-mounts.png)

1. Click **Library folder**.
   - **Windows** — Choose a writable folder for games such as `D:\NFL`.
   - **Docker and Unraid** — Choose `/library` from the mounted folders.
2. Check the message under the field:
   - **Games found in NFL season folders**: your existing games
     will show as downloaded after the sync. Files with other names are
     counted separately; see [Existing games](after-setup.md#existing-games).
   - **This folder is empty**: fine if you are starting from scratch. If you
     expected games, check your Windows folder selection or correct the
     **NFL library** mapping in the container settings and reopen this step.
   - A folder inside the container itself, a missing folder or a read-only
     folder is refused, so games cannot be lost on the next update.
3. Leave **Quality** at **Any** unless you want to restrict resolutions.
4. Choose **Confirm and sync seasons**.

![Library step with /library chosen and the note that the folder is empty, which is fine for a fresh start](images/05-setup-library-empty.png)

Gridironarr writes a small hidden file, `.gridironarr-root`, to mark the
library, then adds every NFL season NFLMeta publishes. No game is picked yet,
so nothing downloads.

## 3. Download client

Connect SABnzbd or NZBGet. Set up the category first, as described in
[Set up the download client](download-clients.md).

![Download client step with SABnzbd chosen and the Host, Port, API key and Category fields](images/06-setup-download-client.png)

| Field | SABnzbd | NZBGet |
| --- | --- | --- |
| Download client | SABnzbd | NZBGet |
| Host | The server's IP address, for example `192.168.1.10` | Same |
| Port | SABnzbd's web UI port, often `8080` | NZBGet's port, often `6789` |
| API key / Username and Password | **Config → General → API Key** | **Settings → Security → ControlUsername / ControlPassword** |
| Category | `gridironarr` | `gridironarr` |

Choose **Test and save**. Gridironarr connects, then asks the client where the
category's finished downloads go and checks that it can reach that folder.
The result appears under **Finished downloads folder**.

### The folder is reachable

![Finished downloads folder check: SABnzbd saves category gridironarr to /downloads/complete/gridironarr; the folder does not exist yet, SABnzbd creates it with the first download, and Gridironarr can reach it](images/07-setup-download-folder-ok.png)

A green message means the paths line up. "The folder does not exist yet" is
normal before the first download. On Windows, the wizard advances to indexers after a successful test and save. If you are still on this step, check for folder warnings before choosing **Next**.

### The folder is not visible

If the client and Gridironarr see the folder under different paths, the step
shows an orange message and stays unfinished:

![Finished downloads folder check reporting that /downloads/complete/gridironarr is inside SABnzbd's own container and Gridironarr cannot see it, with the suggested folder /downloads/gridironarr and a Use this folder button](images/08a-setup-download-folder-unseen.png)

Gridironarr looks inside its own mounted folders for a folder with the same
name and suggests it. In this example only the server's `complete` folder was
mounted at `/downloads`, so SABnzbd's `/downloads/complete/gridironarr` is
Gridironarr's `/downloads/gridironarr`.

1. Check that the suggestion is the same folder on your server, or type the
   right path.
2. Choose **Use this folder**. Gridironarr saves a remote path mapping and
   checks again.

![Finished downloads folder check after mapping: /downloads/complete/gridironarr/ is /downloads/gridironarr/ in Gridironarr, and Gridironarr can read it](images/08b-setup-download-folder-mapped.png)

If there is no suggestion, the folder is not mounted into Gridironarr at all.
Add the downloads share in the container settings
([Unraid](unraid.md#4-install-the-container), [Docker](docker.md#2-create-the-compose-file))
and reopen this step.

When you return to this step later, the form shows the saved client. The saved
API key or password stays hidden; leave it as is to keep it.

## 4. Indexers

Add one or more Newznab indexers.

![Indexers step with Name, Newznab URL, API key and the option Also look for older games](images/09-setup-indexers.png)

1. **Name:** any label, for example the indexer's name.
2. **Newznab URL:** the API address from your indexer's documentation, for
   example `https://api.nzbgeek.info`.
3. **API key:** from your indexer account.
4. **Also look for older games:** leave it on to let Gridironarr search for
   picked games that already aired (one request at most every 15 minutes).
   Turn it off for an indexer with a tight daily limit.
5. Choose **Test and add**.

![Indexers step after adding: Indexer added. Add another or continue, with Added: My indexer](images/09b-setup-indexers-added.png)

Add more indexers the same way, then choose **Next**. Indexers added here also
have interactive search turned on, so you can search for a game yourself.

## 5. Plex (optional)

Gridironarr can ask Plex to refresh your NFL library after each import.
Choose **Skip** if you do not use Plex or want to do this later.

![Plex step with Plex host, Port 32400 and Plex token](images/10-setup-plex.png)

1. **Plex host:** the Plex server's IP address.
2. **Port:** usually `32400`.
3. **Plex token** — use the steps below, or skip this step and authorize
   Gridironarr through **Settings → Plex** for ongoing access.
4. Choose **Test and save**.

### Find your Plex token on any server

Use a desktop browser even if Plex Media Server runs on Windows, macOS,
Linux, Docker, Unraid or another NAS. You do not need access to its files.

1. Open [Plex Web](https://app.plex.tv/desktop/) and sign in as the server owner.
2. Select the server you want Gridironarr to refresh. Open a movie or a
   single episode in one of its libraries. Any local library works, even if
   the NFL library is empty.
3. Open **More (…) → Get Info**, then choose **View XML** in the media
   information window.
4. In the new tab's address bar, find `X-Plex-Token=`. Copy the characters
   after the equals sign up to the next `&` or the end of the address.
5. Paste just that value into **Plex token** in Gridironarr.

Treat the token like a password. Keep the full URL, XML and screenshots
out of support posts. [Plex explains that this token is temporary](https://support.plex.tv/articles/204059436-finding-an-authentication-token-x-plex-token/).
If the server has no media, the token is missing, or it expires, use
**Settings → Plex** in Gridironarr to sign in with Plex instead.

### Confirm your Plex library

Gridironarr then checks which Plex library uses your NFL folder. Plex usually
sees it under its own path, such as `/tv/NFL`, so the first check often asks:

![Plex check: No Plex TV library uses /library. Which Plex library holds your NFL games? with NFL Games (/tv/NFL) chosen and a Use this library button](images/10b-setup-plex-library.png)

Choose your NFL library from the list and choose **Use this library**.
Gridironarr saves the path translation.

![Plex check after mapping: Plex library NFL Games (/tv/NFL) is refreshed after each import](images/10c-setup-plex-mapped.png)

If you have no NFL library in Plex yet, create a TV library for the NFL folder
in Plex first, then reopen this step.

For posters, matchups and full, spoiler-free or timed summaries in Plex, set that library's agent to
NFLMeta for Plex. It uses your NFLMeta key; see
[Use NFLMeta for Plex](plex.md).

## 6. Pick games

The last step lists the finished steps and explains how picking works.

![Pick your games and finish, with every step checked, Finish and pick games now and Pick later buttons](images/11-setup-pick-games.png)

- **Finish and pick games now** opens **NFL Seasons** so you can choose.
- **Pick later** finishes setup with no games picked. Nothing downloads.

Picking games never starts a mass download. Games that already aired are
searched gradually, one game day at a time.

Next: [After setup](after-setup.md).
