# Gridironarr preview: games and imports

See [first login, storage and recovery](RECOVERY.md) for current builds.
Sign in as **admin** with the generated password on fresh installs. Verify
your NFLMeta key, then confirm a library and quality profile to sync seasons.

## Add a game

Connect your NFLMeta key in **Settings → NFLMeta**, search for a matchup, and
choose **Add game**. The full season schedule appears for context, but only the
selected game is monitored. Other games, weeks, and newly announced games remain
unmonitored unless you explicitly change monitoring. Adding starts no search or
download. Use **View game → Search** to choose a release.

## Dates and kickoff times

NFLMeta currently supplies game dates, not kickoff timestamps. Gridironarr shows
the published date in game lists, details, and calendar views without shifting it
into the previous day. **Kickoff time unavailable** means no time was supplied;
it does not mean the game starts at midnight. Calendar subscriptions use all-day
events for these games. The calendar does not infer that a game is on air from
an unknown kickoff time.

## Completed downloads: rename and move

Choose a release through interactive search. SABnzbd downloads and unpacks it in
the dedicated `gridironarr` category. With **Settings → Download Clients → Completed
Download Handling** enabled, Gridironarr matches the finished recording, renames it
using NFLMeta's canonical filename, and moves it into the season's library folder.
The move verifies the destination before deleting the downloaded source. It refuses
to replace existing NFL recordings; ambiguous matches remain in Queue for review.

RSS and automatic searching are separate settings. In the preview, connected
indexers have both enabled, so monitored NFL games are searched after airing;
unmonitored games remain excluded. There is no Gridironarr-triggered Plex scan.

If completed handling is disabled, downloads wait in **Activity → Queue**. Use
**Manual Import** to confirm the season, week, game and quality. Folder imports
allow **Move** or **Copy**; Copy preserves the downloaded source. Completed SAB
imports use Move, while seeding torrents keep their source.

## Which library receives the recording?

Each NFL season has one configured destination. Existing NFL seasons use
`/nfl-library/NFL <year>`, backed by `/mnt/user/TV Shows/NFL`. The owner authorized
writable access for completed imports on September 16, 2026; the earlier browse-only
arrangement is superseded. Dedicated SAB category files are visible at `/sab-downloads`
with write access so successful moves can remove their source.

New seasons may still use `/library/NFL <year>`, the separate preview destination.
Choose the intended root when adding a season. The folder groups recordings; it
does not select the entire season for download. Imports require a writable
destination and enough space for a verified copy before source removal.

## Validation

The isolated fixture suite covers manual Copy with completed handling off and
automatic rename/Move when enabled, including checksums and restart behavior.
A real Patriots–Seahawks download (September 9, 2026) was also automatically
renamed and moved into the NFL library, with matching before/after checksums and
source removal verified. Other releases can still fail in Usenet or require
manual matching.

## Monitoring controls

NFL seasons are catalog-backed. After storage confirmation, catalogue sync adds all available seasons, including
historical seasons that have no recordings yet. The NFL **Add New** workflow is
not needed; new seasons appear when NFLMeta publishes them. This does not
monitor games or start downloads by itself.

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
- The large monitor icon on an NFL season is a whole-season override. Turning it
  on monitors every game in that season; turning it off unmonitors every game,
  including teams previously selected on the Follow NFL Teams page. Reapply the
  desired team selection afterward if you want a selective follow again.

Changing monitoring defines which games are wanted. With automatic search/RSS
enabled, already-aired monitored games can download and future monitored games
are picked up when releases appear. Interactive search remains available when
you want to choose a specific release.

## Operating mode and health

**System → Status** separates informational **Operating mode** notices from
**Needs attention**. Automatic monitored-game searching, interactive search, and
completed-download review are described as operating modes when the required
connections are present.
Missing or failed indexers and download clients remain actionable issues.

A read-only destination remains an import error unless explicitly designated for
browse-only use with `GRIDIRONARR_READ_ONLY_LIBRARY`. The owner's current import
library is writable and no longer uses that designation.
