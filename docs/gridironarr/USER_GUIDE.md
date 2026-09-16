# Gridironarr preview: games and imports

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

## Review a completed download

1. Select a release through the game's interactive search. SABnzbd handles the
   download and unpacking in the dedicated `gridironarr` category.
2. Open **Activity → Queue** when it completes. NFL downloads remain visible for
   manual review even with **Completed Download Handling disabled**. A failed or
   incomplete SAB download is not ready to import.
3. Choose **Manual Import**, then check the matched game, video quality, and
   destination shown in the review dialog. If a match is blank, select the NFL
   season, week, and game manually. Select only the files you intend to
   import and press **Import**.
4. Gridironarr copies the recording with NFLMeta's canonical filename, retains the
   downloaded source, and checks that the copy matches. It refuses to overwrite
   an existing recording. Repeating an already completed import does not create
   another copy.

No automatic import or Plex library scan is performed by this workflow. A manual
import still requires a writable destination and enough space for a full copy.

## Which library receives the recording?

Each NFL season has a single configured destination folder. The preview's new
seasons use `/library/NFL <year>`, backed by its dedicated Unraid preview library.
The `NFL <year>` folder name organizes games; it does not request every game.

Existing recordings under `/nfl-library` are indexed read-only. They can be
browsed and matched, but Gridironarr cannot import a new recording into that
mount. A rejected read-only import preserves the download. Changing this needs
an explicitly agreed writable-library arrangement; do not enable writes merely
to dismiss a warning or move the existing season to an empty folder.

## Current validation limits

The manual download/import/restart workflow is exercised with a local fake
indexer, fake SABnzbd, and a five-second generated video. This verifies matching,
queue visibility, manual approval, copying, naming, and restart behavior. It does
not prove that a real Usenet release is available or contains a complete broadcast.
