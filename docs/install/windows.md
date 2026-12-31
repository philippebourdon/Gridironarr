# Install on Windows

Windows x64 0.1.6 is a portable, unsigned build. It includes the .NET runtime. You do not need Docker or a separate .NET installation.

The 0.1.6 update keeps your existing settings. Open **Settings → Themes** to preview 12 theme packs and 32 team-color themes. Saving a theme applies it to everyone using this instance. Exit from the system tray and back up your profile before updating.

## Download and verify

1. [Download Gridironarr for Windows x64 (ZIP)](https://github.com/philippebourdon/Gridironarr/releases/download/windows-v0.1.6/Gridironarr-0.1.6-win-x64.zip) and the [SHA-256 checksum](https://github.com/philippebourdon/Gridironarr/releases/download/windows-v0.1.6/Gridironarr-0.1.6-win-x64.zip.sha256).
2. Open PowerShell in the download folder and run the command below. Compare the hash with the checksum file. If they differ, stop and download again. Windows may warn about the unsigned publisher. Only run software you trust.

```powershell
Get-FileHash .\Gridironarr-0.1.6-win-x64.zip -Algorithm SHA256
```

## Start Gridironarr

1. Exit Gridironarr from the system tray. Right-click the ZIP and choose **Extract All**. Use a new, empty folder.
2. Open the extracted folder and double-click **Start Gridironarr.cmd**. Use this launcher each time.
3. Choose a **Web port** and click **Start Gridironarr**. Keep 9191 if available or pick a free port. The launcher remembers it.
4. If the browser does not open, use the address shown in the launcher on this PC. For example, port 9292 opens at `http://localhost:9292`. Gridironarr listens only on this computer.
5. Create a local username and password of at least eight characters. This login is separate from NFLMeta. [Sign up for free](https://nflmeta.org/sign-up) and copy [your NFLMeta API key](https://nflmeta.org/customer-portal) for the wizard.

## Choose your folders

Use two separate folders that your Windows account can read and write. Avoid drive roots such as `C:\`.

| Setting | Example |
| --- | --- |
| NFL library in Gridironarr and Plex | `D:\NFL` |
| Finished downloads for the gridironarr category in SABnzbd or NZBGet | `D:\Downloads\Complete\gridironarr` |

Follow [download client setup](download-clients.md) and the [setup wizard](setup-wizard.md). Use your Windows folders in place of the container paths in the screenshots. Test and save your download client, add your indexers and optionally connect [Plex](plex.md). Leave Gridironarr running in the tray to monitor games.

## Restart, back up or remove

To change the port, exit from the tray and open the launcher again. Restarting Gridironarr keeps your settings. Earlier builds have separate profiles and their settings are not imported automatically.

Exit before backing up the entire `%LOCALAPPDATA%\GridironarrPreview-6` folder. Keep this backup private because it contains credentials. Extract updates into a new folder and check the release notes for profile changes. To uninstall, exit and remove the extracted application folder. Keep the profile if you want to resume later. Leave your games in place.
