# After setup

## Check that everything is healthy

Open **System → Status**. After a complete setup, Health reads **No issues
with your configuration**.

![System Status with no health issues and the /config, /downloads and /library mounts listed under Disk Space](images/17-system-status.png)

**Disk Space** lists the container's folders. You should see `/config`,
`/downloads` and `/library` with your server's free space. If one is missing,
that folder is not mounted.

If Health shows a message, it usually names the fix. The most common ones are
in [Troubleshooting](troubleshooting.md).

## Rescan recordings

After adding or removing recordings on disk, open **NFL Seasons** and choose
**Rescan library** to check every season, regardless of the decade filter.
To check just one year, open that season and choose **Rescan season**.
The downloaded counts refresh when the scan finishes. A rescan checks local
files without starting a release search or changing which games you monitor.

## Pick games

Open **NFL Seasons**. Every published season has a card.

![NFL Seasons page with a setup-complete notice, decade filters, Rename all and a card for each season](images/12-nfl-seasons.png)

- **Whole seasons:** tick one or more season cards, then choose **Monitor all
  games**.
- **Teams:** tick season cards, then choose **Monitor teams…** and pick the
  teams. New games for those teams are picked automatically when NFLMeta
  publishes them.
- **Weeks or single games:** choose **Pick weeks and games →** on a season.

![A season's Pick weeks and games page listing weeks 1 to 14 with monitored and downloaded counts](images/13-season-page.png)

Tick a week to pick all its games, or open the week and tick single games.

![Week 1 opened, listing each game with its date, an Aired status and a Search link](images/14-season-week-games.png)

What happens next:

- Upcoming games download after they air and NFLMeta reports a final result.
- Games that already aired are searched gradually, one game day at a time, so
  picking a full season never floods your download client.
- Untick a game to stop it from downloading.

## Search for a release yourself

On a season's **Pick weeks and games** page, open a week and choose **Search**
next to a game that has aired. Gridironarr asks each indexer for that game and
lists only releases that name both teams and the game date.

![Search releases window for Pittsburgh Steelers at Baltimore Ravens (2025-12-07) listing one 720p release with its indexer, size and quality](images/18-interactive-search.png)

Choose the download icon on a release to send it to SABnzbd or NZBGet.
Searching does not grab anything by itself. The same search is available from
the season view's game rows (person icon), the game details **Search** tab,
each week header and **Wanted Games**.

Gridironarr refuses a grab when the game is already in your library or is
already downloading. The message explains why.
Delete the old game file first if you want to replace it, or let upgrades
replace it automatically when a higher resolution appears.

## Existing games

Gridironarr recognizes games in the library folder when they sit inside
an `NFL YYYY` season folder and their names include both teams and the game
date. Examples it recognizes:

```
NFL 2025/Season 14/NFL 2025 - S14E07 - 2025-12-07 - PIT at BAL.mkv   (Gridironarr's own name)
NFL 2025/Season 14/Steelers vs Ravens 2025-12-07.mkv
NFL 2025/Bears at Packers 2025-12-07.mkv
NFL 2024/PHI at WAS 2024-12-22.mkv
```

The Library step in setup reports what it found:

![Library step: Found 3 video files, none named the Gridironarr way, such as Bears at Packers 2025-12-07.mkv; 3 files are inside NFL season folders and Rename all gives them Gridironarr names](images/05b-setup-library-existing.png)

Not recognized: a name without the date (`Week 14 - Steelers at Ravens.mkv`)
or a file outside the `NFL YYYY` folders. Rename or move those by hand, or let
Gridironarr download a fresh copy. Gridironarr never imports games from
outside the library folder.

### Rename all

Gridironarr never renames existing files on its own. To give every recognized
game its Gridironarr name, open **NFL Seasons** and choose **Rename all…**.

![Rename all games panel: 3 games in 2 seasons will be renamed, with old and new names for each season and a Rename 3 files button](images/19-rename-all.png)

The panel lists each season with examples of the old and new names and changes
nothing until you choose **Rename N files**. Files stay in your library; only
names and season folders change. To review one season at a time, open the
season and choose **Preview Rename**.

The naming format is fixed so Plex matches games automatically:

```
NFL 2025/Season 14/NFL 2025 - S14E07 - 2025-12-07 - PIT at BAL.mkv
```

These are the names the [NFLMeta for Plex](plex.md) agent expects.

## Settings worth knowing

- **Settings → Download Clients:** your SABnzbd or NZBGet client and any
  remote path mappings setup added. **Completed Download Handling** must be on
  for automatic imports.

  ![Settings → Download Clients with SABnzbd enabled and the Remote Path Mappings table](images/15-settings-download-clients.png)

- **Settings → Media Management:** the library folder and the fixed naming
  format.

  ![Settings → Media Management showing the fixed NFL naming and the /library root folder](images/16-settings-media-management.png)

- **Settings → Indexers:** each indexer's **Search for picked games** and
  **Enable Interactive Search** options.
- **Settings → General → Security:** change your password.
- **Settings → NFLMeta:** replace the NFLMeta key, see the support summary.

Next: [Troubleshooting](troubleshooting.md) and
[Update, back up and uninstall](maintenance.md).
