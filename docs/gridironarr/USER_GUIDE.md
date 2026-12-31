# Set up your NFL library

Install Gridironarr with the [install guide](../install/README.md) (Unraid or
Docker Compose).
On the first visit from your own network, create the owner account (see
[first login](RECOVERY.md)). The setup wizard then walks you through six steps:

1. **NFLMeta.** Enter your free NFLMeta API key. Use the info button for the
   sign-up link.
2. **Library.** Choose the folder that holds your NFL games, such as
   `/library`. Only folders mounted into the container are listed. The step
   reports how many games it found. An empty folder is fine for a fresh
   start. The step blocks a folder that is missing, inside the container
   instead of on your server, or read-only. Gridironarr
   writes a volume marker and adds every published season, with no games
   selected.
3. **Download client.** SABnzbd or NZBGet. Use a dedicated category such as
   `gridironarr`. After saving, setup asks the client where that category's
   finished downloads go and checks that Gridironarr can see the folder. If
   the client reports its own container path (for example `/Complete/gridironarr`),
   choose the Gridironarr folder that holds the same server folder (on Unraid,
   the Downloads folder, normally `/downloads`) and setup adds the
   mapping. The step is not complete until the folder is usable.
4. **Indexers.** One or more Newznab (Usenet) indexers. **Search for picked
   games** is on by default (see [Searching for picked games](#searching-for-picked-games)).
5. **Plex (optional).** Gridironarr asks Plex to refresh after each import.
6. **Pick games.** Choose **Finish and pick games now**, or **Pick later** if
   you are not ready to decide. With no games picked, nothing downloads.

There is no search box for finding games by name: you pick games by browsing
seasons, teams and weeks. Gridironarr finds and downloads picked games on its
own, and you can also search for a game's releases yourself (see
[Choosing a release yourself](#choosing-a-release-yourself)).

To change the mapping later, see
[remote path mappings](REMOTE_PATH_MAPPINGS.md).

## Picking games

Open **NFL Seasons**. Picking a game never starts a bulk download: games that
already aired are searched gradually, one game day at a time.

- **Whole seasons:** tick one or more season cards, then choose
  **Monitor all games**.
- **Teams:** tick season cards, then choose **Monitor teams…**. New games for
  those teams are picked automatically when NFLMeta publishes them.
- **Weeks:** choose **Pick weeks and games →** on a season, then tick a week.
- **Single games:** open a week on that page and tick individual games.

Unticking a game stops it from downloading. If you delete a game file, the game
stays picked and Gridironarr looks for it again.

## When a game downloads

Gridironarr waits until NFLMeta reports the game as final. A kickoff, a running
score or a predicted end time cannot start a download. For older games,
Gridironarr also accepts a published result with both scores two full UTC days
after the game date.

It then finds releases in two ways:

- **New releases (RSS).** About every 15 minutes, Gridironarr reads each
  indexer's feed of new posts and grabs releases that match a picked game.
  This uses no extra searches.
- **Searching for picked games.** See the next section.

A release must name both teams and the exact NFLMeta game date. The download
title and the video filename must agree. Condensed games and highlights are
excluded. When quality and custom format scores tie, Gridironarr prefers
releases labeled commercial-free or ad-free; it cannot verify these labels.

The game date is the published date in NFLMeta, not the viewer's local date.
For example, Houston Texans at Philadelphia Eagles with a 01:15 UTC kickoff on
December 25 is searched as `NFL 2026.12.24`.

## Choosing a release yourself

On a season's **Pick weeks and games** page, open a week and choose **Search**
on a game that has aired. In the season view (open a season card's year or
**NFL Seasons → NFL YYYY**), each game row has a person icon next to the
details icon, the game details window has a **Search** tab, and each week
header has a person icon that searches every game in that week. Wanted Games
rows have the same icon. Gridironarr asks each indexer with **Enable
Interactive Search** turned on for that game and lists only releases that name
both teams and the game date, with any rejection reasons. Choose one to send
it to SABnzbd or NZBGet. Searching does not grab anything by itself, and it
does not delay the automatic search for that game.

Each search uses one request per indexer. For OMG and NZB.life these do not
count toward the 500 background requests, but they still use your account's
allowance. The setup wizard turns interactive search on for indexers it adds.

## Searching for picked games

Each Newznab indexer has **Search for picked games** under **Settings →
Indexers**. It is on by default, including for indexers added outside the
wizard. Indexers saved before this default with the option turned off keep
their setting.

When on, Gridironarr searches that indexer for picked games that are not in the
feed. It runs at most every 15 minutes, queries one game date per run and grabs
at most one release per game. Automatic search must be enabled on the indexer,
and an enabled SABnzbd or NZBGet client is required. Saving a selection starts a
run straight away. You can also run **System → Tasks → Search monitored NFL
backlog**, which shares the same 15-minute cooldown.

Missing games come first, then higher-resolution copies of existing games.

| Game | Minimum interval between searches |
| --- | --- |
| Missing, under 48 hours since kickoff | 3 hours |
| Missing, 48 hours to under 7 days | 24 hours |
| Older games and all upgrades | 7 days |

**No results found** in the log means the indexer returned nothing matching
that date and matchup yet. Gridironarr tries again on the schedule above, and
RSS keeps watching for new posts.

Turn the option off for an indexer whose account has a tight daily request
limit. RSS still finds new releases.

### OMG and NZB.life request limits

Gridironarr allows 500 background requests in a rolling 24 hours across
`omgwtfnzbs.org` and `nzb.life`, including their subdomains. RSS pages,
capability checks, searches, tests and NZB downloads all count, even on
failure. The count survives restarts, and slots reopen individually after 24
hours. A search blocked by the limit leaves the game eligible for a later run.

When a picked game missing from your library is within 24 hours of kickoff or less
than seven days past it, the last 24 slots are kept for recent games. RSS
checks, older games and upgrades wait if only those slots remain. HTTP 429 from
either provider pauses requests to both for at least 24 hours, or longer if the
provider asks. Requests made by other apps are outside this counter.

## Completed downloads: rename and move

With **Settings → Download Clients → Completed Download Handling** on,
Gridironarr matches the downloaded game file, renames it to NFLMeta's canonical
filename and moves it into the season folder. It verifies the destination
before deleting the downloaded source. Ambiguous matches stay in **Activity →
Queue** for review.

To review files before importing, turn Completed Download Handling off, then
use **Manual Import** from **Activity → Queue**. Choose Copy to keep the
original.

A file can appear at its final name during a cross-volume copy; wait for it to
finish in Activity. For an interrupted copy or a conflict, follow
[recovery](RECOVERY.md).

## Existing games

Gridironarr recognizes games already in the library folder when they use
its own layout and names, for example:

```
/library/NFL 2025/Season 14/NFL 2025 - S14E07 - 2025-12-07 - PIT at BAL.mkv
```

These are picked up when seasons sync or refresh and count as downloaded.

Gridironarr only sees folders mounted into the container. If the Library
step reports no games, map your NFL folder to `/library` (Unraid:
**Docker → Gridironarr → Edit**; Docker Compose: `GRIDIRONARR_LIBRARY`) and
recreate the container.

Games with other names are matched when they sit inside an `NFL YYYY`
season folder and their names include both teams and the game date, for
example `NFL 2025/Season 14/Steelers vs Ravens 2025-12-07.mkv` or
`NFL 2025/PIT at BAL 2025-12-07.mkv`. Gridironarr does not rename existing
files on its own. Open the season and choose **Preview Rename** to review the
new names, for example `Season 14/NFL 2025 - S14E07 - 2025-12-07 - PIT at BAL.mkv`,
then apply them. Preview Rename is unavailable on a season with no recognized
games.

To fix the whole library at once, choose **Rename all…** on the NFL Seasons
page. It lists how many games in each season would be renamed, with a few
examples, and changes nothing until you choose **Rename N files**.

A name without the game date, such as `Week 14 - Steelers at Ravens.mkv`, or a
file outside the `NFL YYYY` folders is not recognized. Rename or move it by
hand, or let Gridironarr download a fresh copy of the game.

## Upgrades

To replace games with better copies, allow upgrades in the season's quality
profile. A release must explicitly advertise a higher resolution than the
existing game file. A source change, repack or larger file alone does not qualify, and
an unknown existing resolution blocks upgrades.

The new video must match its advertised height, increase both dimensions, have
audio and run at least 23 fps and 80% of the previous frame rate. It must run
at least 90 minutes and 60% of the original duration. These checks allow
shorter broadcasts with breaks removed, but cannot guarantee every play is
present. An upgrade can change the file extension, for example from MP4 to MKV.

Gridironarr checks the SHA-256 digest of the copied upgrade before replacing
the original. A temporary `.bak` file protects the original during the swap.
Allow space for both game files during transfer. While a game is downloading
or awaiting import, Gridironarr refuses another grab for the same game.

## Plex

Add **Plex Media Server** under **Settings → Connect**, or connect it in the
setup wizard. Enable **On File Import**, **On File Upgrade** and **Update
Library**. Map the Gridironarr library to the exact Plex library location. Each
import requests a scan of its season folder. If a game does not appear,
check the mapping and the logs.

### Game summaries and artwork

[My Plex preferences](https://nflmeta.org/plex/preferences) lets everyone
sharing a library see the same Full recap, Spoiler-free or Automatic summary.
Save with the existing NFLMeta key and refresh existing metadata once in Plex.
All seven themes are free. The provider URL stays the same.

With Automatic, each game has its own delay of 1, 3, 6, 7 or 14 days from
completion. Gridironarr 0.1.4 or later uses the Plex connection above and
the same NFLMeta key to refresh matching episodes when their timers expire.
The other styles leave normal import scans alone and schedule no timer refresh.
Without Gridironarr, refresh the game manually after the delay.
See [Plex setup and refresh instructions](../install/plex.md#choose-when-to-see-the-result).

## Schedules and seasons

From August through February, **Refresh NFL schedule and results** checks every
15 minutes whether a game needs live results, and refreshes the current
season's schedule every six hours. January and February belong to the previous
season year. Scheduled refreshes pause from March through July.

From May through February, **Discover NFL season** checks daily for a newly
published season and adds it with no games picked. The calendar shows local
kickoff times. Games without a verified kickoff are all-day entries.

## Get help

**Settings → NFLMeta → Downloads and support** shows enabled indexers, clients,
storage status and whether completed handling is on. Check **System → Status**
for details and see [support](SUPPORT.md) before sharing a diagnostic file.

## Interface themes

In **Settings → Themes**, select a pack to preview it throughout Gridironarr.
Use **Save theme** to apply it for everyone using this instance or **Cancel**
to return to the saved choice. **Auto** follows each device's light or dark
setting. The Themes shortcut in the header also opens the preview gallery.
Below the 12 theme packs, **Team colors** offers a theme for each of the 32
teams, grouped by division. Each one is inspired by the team's colors and uses
no logos.
Plex artwork is configured separately in NFLMeta.
