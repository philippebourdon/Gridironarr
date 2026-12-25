# Set up your NFL library

Install the preview with [Docker Compose](DOCKER.md), [Unraid](UNRAID.md)
or the [Windows launcher](WINDOWS.md). On the first visit, create your
account (see [first login](RECOVERY.md)). The setup wizard then walks you
through NFLMeta, the library, SABnzbd or NZBGet, indexers, Plex and picking games.

## First sync

1. In **Settings → Media Management**, add a writable recordings folder
   outside app data. In the example Docker setup, choose `/library`.
2. Open **Settings → NFLMeta**, enter your key and select **Test and Save**.
   Keep a protected copy of your key. The SQLite backup excludes it.
3. Select the library and quality profile. Check free space and the example
   filename before choosing **Confirm Storage and Sync**. This writes the
   volume marker and adds missing seasons unmonitored. It leaves existing
   season paths unchanged.

## Choose how downloads work

| Goal | Settings |
| --- | --- |
| Browse schedules | Leave indexers and download clients unconfigured. |
| Pick every release | Enable interactive search on the indexer. Disable automatic search and RSS. Connect your download client. |
| Find missing games automatically | Enable automatic search on the indexer and monitor the games and season. RSS is a separate feed setting. |
| Review files before importing | Turn off Completed Download Handling under **Settings → Download Clients**. Review **Activity → Queue** and select Manual Import. Choose Copy to retain the original. |

Use a dedicated client category such as `gridironarr`. Check that the completed
path is visible to both applications. If paths differ, set up a
[remote path mapping](REMOTE_PATH_MAPPINGS.md). Test with a disposable file
before enabling automatic moves.

## Add a game

Connect your NFLMeta key in **Settings → NFLMeta**, search for a matchup, and
choose **Add game**. The full season schedule appears for context, but only the
selected game is monitored. Other games, weeks, and newly announced games remain
unmonitored unless you explicitly change monitoring. When automation is enabled, monitored games can download without another prompt. Use **View game → Search** to choose a release.

## Dates and kickoff times

Gridironarr checks NFLMeta for kickoff times in the current and monitored
seasons. The calendar shows local times. The published game date determines
filenames and release matching. Games without a verified kickoff remain all-day
entries. Calendar subscriptions use an estimated three-hour duration.

From August through February, **Refresh NFL schedule and results** checks
every 15 minutes whether a game needs live results. It refreshes the current
season schedule every six hours. January and February belong to the previous
season year. Scheduled game and catalogue refreshes pause from March through July.
You can run it under **System → Tasks** after monitoring an older season.
Historical schedules are fetched once unless the catalogue adds or moves a game.

## Completed downloads: rename and move

Choose a release through interactive search. SABnzbd downloads and unpacks it in
the dedicated `gridironarr` category. With **Settings → Download Clients → Completed
Download Handling** enabled, Gridironarr matches the finished recording, renames it
using NFLMeta's canonical filename, and moves it into the season's library folder.
The move verifies the destination before deleting the downloaded source. Ambiguous
matches remain in Queue for review.

Automatic searches require a monitored season and game. The release must
identify both teams and the exact NFLMeta game date. The download title and
video filename must agree with that matchup and date, even for manual imports.
Release posting dates and the viewer's local kickoff date do not change the match.

When quality and custom format scores tie, automatic selection prefers full
games explicitly labeled commercial-free, ad-free, no commercials or ads removed.
Unlabeled broadcasts remain eligible. Gridironarr cannot verify these labels
or remove ads. Condensed games and highlights remain excluded.

For existing recordings, enable upgrades in the season's quality profile.
The release must explicitly advertise a higher resolution than the recording.
A source change, repack or larger file alone does not qualify. Unknown existing
resolution blocks upgrades. The quality profile still sets the allowed formats
and cutoff for automatic grabs. With Completed Download Handling enabled,
Gridironarr imports verified upgrades automatically. The completed download and
video filename must identify the same game and higher resolution. The new
video must match its advertised height, increase both dimensions, have audio
and run at least 23 fps and 80% of the previous frame rate. It must run at
least 90 minutes and 60% of the original duration. These checks allow shorter
broadcasts with breaks removed, but cannot guarantee every play is present.
Check **Activity → Queue** for the reason a replacement needs review.

An upgrade can change the file extension, for example from MP4 to MKV.
Gridironarr keeps the new extension and checks that the folder and game name
match. If another file occupies the new path, the import waits for review.
While a game is downloading or awaiting import, Gridironarr refuses another
grab for that same game, including from an earlier interactive search.

Gridironarr checks the SHA-256 digest of the copied upgrade before replacing
the original. A temporary `.bak` file protects the original during the swap.
Gridironarr restores it if the database update fails and deletes it after
success. Allow space for both recordings during transfer. Move mode clears
the staged video after the database update. Copy mode retains it.

With RSS enabled, Gridironarr matches new releases labeled NFL against
the local schedule for all monitored seasons, including January and February
playoffs. It applies the same team, date, completion and resolution checks
as automatic searches. This matching uses no additional indexer queries.
Older posts outside the feed still require a search.

Monitoring makes games eligible. **Search Monitored** on a season launches a
separate, potentially large manual search. For limited recurring searches,
use the backlog task described below.

For recent games, Gridironarr waits for NFLMeta to report a final. A kickoff,
a running score or a predicted end time alone cannot start a download.
For older games outside the live feed, Gridironarr accepts a published result
with both scores after two full UTC days following the game date. This is an
inference, separate from live confirmation. Missing results and mismatched dates
block automatic searches. Interactive search remains available.

To request a Plex scan after import, add **Plex Media Server** under
**Settings → Connect**. Enable **On File Import**, **On File Upgrade** and
**Update Library**. Map the Gridironarr root to the exact Plex library location.
An imported game requests a scan of its NFL season folder. A missing match
prevents a scan. Check the mapping and logs if a recording does not appear.

With completed handling on, SABnzbd moves normally remove the downloaded
source after transfer. Seeding torrents retain the source. A file can appear
at its final name during a cross-volume copy. Wait for completion in Activity.
For an interrupted copy or a conflict, follow [recovery](RECOVERY.md).

## Interactive search results

Open **View game → Search** to find releases for one matchup. A week search
can return any game in that week. Both views exclude unrelated games before
displaying results.

For example, **NFL 2025 · 90×02** is Green Bay Packers at Chicago Bears on
**January 10, 2026**. The season label is 2025, but the search uses the
calendar year of the game. OMG and NZB.life receive `NFL 2026 Packers Bears`.
Gridironarr then checks the exact published date and both teams locally.

| Example release title | What appears in a 90×02 search |
| --- | --- |
| `NFL.2026.01.10.Packers.vs.Bears.1080p.WEB` | Matching release |
| `NFL.2026.01.10.CHI.at.GB.720p.HDTV` | Matching release, even with reversed abbreviations |
| `NFL.2026.01.10.Rams.vs.Panthers.1080p.HDTV` | Hidden because the matchup differs |
| `NFL.2026.01.11.Packers.vs.Bears.1080p.WEB` | Hidden because the date differs |
| `NFL.2026.01.10.Packers.vs.Bears.Highlights` | Hidden because it is a highlights edition |

A matching release can still show a rejection reason, such as the same
resolution as an existing recording. **No results found** means no matching
release remained in the returned candidates. Each OMG or NZB.life query
reads one page, so an empty list does not establish that a recording is
unavailable everywhere. If a filter hides results, select **All**. If the
search is paused, follow the warning and wait for the indicated cooldown.

## Scheduled NFL backlog

Under **Settings → Indexers**, show advanced settings and select a Newznab
indexer. **Scheduled NFL backlog** is off by default. Enable it only when
automatic search is on and your account has enough API and download allowance
across all apps. An enabled Usenet client is required.

**System → Tasks → Search monitored NFL backlog** checks for work every
15 minutes. Each run queries one date on one participating indexer and
checks every eligible game on that date against one page of results.
The next run advances to the next due date, rotating indexers. It searches
missing games first, including playoff dates in the next calendar year,
then looks for higher-resolution copies. Each grab must match both teams
and the exact game date. The task selects at most one release per game.

The task skips queued games and waits for a confirmed or historical result.
Missing games from the last seven days take priority and rotate through
indexers separately from older games. Retry intervals depend on time since
kickoff and run from the last search.

| Game | Minimum interval between backlog searches |
| --- | --- |
| Missing, under 48 hours since kickoff | 3 hours |
| Missing, 48 hours to under 7 days | 24 hours |
| Older games and all upgrades | 7 days |

Manual task runs share the 15-minute cooldown, which persists across restarts. With no remaining budget, the
task waits without marking games searched. HTTP 429 from OMG or NZB.life
pauses requests to both for at least 24 hours, respecting longer Retry-After
intervals. Other opted-in providers may have their own limits.

## OMG and NZB.life request limits

| Action | Requests per enabled indexer | Counts toward the shared 500 |
| --- | --- | --- |
| Interactive game search | One query for both teams and the game year | No |
| Interactive week search | One query per distinct game date | No |
| Grab selected from interactive results | Direct NZB download | No |
| RSS sync | One or more feed pages | Yes |
| Scheduled backlog | One date on one participating indexer per run, plus any grabs | Yes |
| **Search Monitored** | Can issue many automatic queries | Yes |

Interactive searches and grabs still use provider quota. They can run when
the background budget is full. An HTTP 429 pause applies to both kinds of
traffic. A fully blocked search leaves the last search time unchanged.

Gridironarr allows 500 background requests in a rolling 24 hours across
`omgwtfnzbs.org` and `nzb.life`, including their subdomains. Each RSS page,
capability check, automatic or bulk search, test, redirect to these hosts
and automatic NZB request counts, even on failure. The shared history survives restarts.
Slots reopen individually after 24 hours. A backlog query blocked by this
limit leaves games eligible for a later run. The task waits for at least
two available requests so it can search and grab a match.

When a monitored, unqueued game without a recording is within 24 hours of
kickoff or less than seven days past it, the opted-in backlog task protects
the last 24 slots for recent backlog searches and recent game downloads.
RSS feed checks, bulk searches, older games and upgrades must wait if only
protected slots remain. The reservation expires 45 minutes after the last
qualifying task check. It cannot restore requests already spent.

For two feeds, a 120-minute RSS interval allows 24 scheduled first pages
per day. Extra pages and other requests share the remaining allowance.
Requests from other apps, download clients fetching URLs independently,
or indexer proxies on different domains are outside this counter.

## Monitoring controls

After storage confirmation, the initial catalogue sync adds all available seasons.
From May 1 through February, **System → Tasks → Discover NFL season** checks
daily for a missing season. It requests one game before loading the catalogue.
Discovery requires a published game with a canonical catalogue entry. It adds
only the target season and leaves its games unmonitored. The task makes no
further requests once that season is present.

March and April have no scheduled NFLMeta discovery. Manual refresh, **Follow
NFL Teams** and settings pages can still contact NFLMeta year-round. You can
run discovery manually under **System → Tasks**. Use **Confirm Storage and
Sync** to add missing historical seasons.

The season page displays the **effective monitored-game count**. Adding a single
matchup still displays the full season schedule; only the selected game is
monitored. The large bookmark next to the season title pauses or resumes the
current selection. When paused, the page shows zero games monitored and how many
selections are retained.

- A game-row bookmark changes that game. Shift-click changes a range.
- A week bookmark asks before changing every game in that week and its default
  for newly discovered games. Cancel to keep individual selections.
- **Season monitoring options** applies a monitoring rule across the whole season
  and can replace individual selections. **All games in this season** is a bulk
  choice. Opening the dialog changes nothing; choose an option and apply it.
- **Follow NFL Teams** in the left navigation opens a dedicated page with season
  and team controls. The current season is selected by default. Select or clear
  all years with the bulk buttons, then choose teams for the active season. Each
  season has its own team selection, so you can follow the Steelers in 2025 and
  the Texans in 2022. Clearing the last team for a season clears that season;
  “Apply selection” commits the staged choices and clears the selection board.
  “Apply to selected years” copies the active season's teams to every checked
  season. The right-hand monitoring panel groups follows by season; expand a
  season to see individual team checkboxes, clear one season, or clear all
  monitoring.

## Get help

**Settings → NFLMeta → Downloads and support** shows enabled indexers, clients,
storage status and whether completed handling is on. Refresh the summary after
changes. Check **System → Status** for details and see [support](SUPPORT.md)
before sharing a diagnostic file.
