# Use NFLMeta for Plex

For automatic library refreshes after imports, see [Find your Plex token on any server](setup-wizard.md#find-your-plex-token-on-any-server). The metadata agent below uses your NFLMeta API key.

Gridironarr organizes your game files. **NFLMeta for Plex** makes them look
like football inside Plex: season posters, week and playoff artwork, matchup
titles, optional scores and recaps, and player and coach details. Use the two
together. Gridironarr already names every game the way NFLMeta for Plex
expects, so games match without any renaming on your part.

NFLMeta for Plex is a hosted Plex metadata agent made by NFLMeta, the same
service that powers Gridironarr. It is included with the free NFLMeta plan and
uses the same API key you enter in Gridironarr. See screenshots and details at
[nflmeta.org/plex](https://nflmeta.org/plex).

| | Without NFLMeta for Plex | With NFLMeta for Plex |
| --- | --- | --- |
| Show and seasons | Plain folder names | One NFL collection, with a poster for each season |
| Episodes | Filenames | Matchups such as "Tennessee Titans at Pittsburgh Steelers" |
| Details | None | Players, coaches and your choice of game summary |
| Artwork | Generic or missing | Season, week, game, playoff and Super Bowl artwork |

## Choose when to see the result

Already connected? Open [My Plex preferences](https://nflmeta.org/plex/preferences).
Choose a style, enter the same NFLMeta API key you used for setup and select
**Save summary style**. Keep your current provider URL. Everyone who uses
this library sees the same summaries and game artwork.

| Style | What appears in Plex |
| --- | --- |
| **Full recap** (default) | The winner, final score and game recap when available. |
| **Spoiler-free** | The matchup, date, week or playoff round, stadium and network when available. Game artwork hides the score too. |
| **Automatic** | Spoiler-free until 1, 3, 6, 7 or 14 days after the game ends, then the full recap becomes available. |

For example, a game ending Sunday at 4 p.m. with a six-day delay becomes
eligible the following Saturday at 4 p.m. The timer starts at completion,
not kickoff. **Preview after the reveal** only changes the example on the page.

**Refresh existing games once.** In Plex Web, open the NFL library menu and
choose **Manage Library → Refresh All Metadata**. For just one game, open
its menu and choose **Refresh Metadata**. A library scan looks for files.
A metadata refresh updates information about games Plex already knows.

### Automatic refresh with Gridironarr

Use **Gridironarr 0.1.4 or later** with the same NFLMeta key. In
**Settings → Connect → Plex Media Server**, enable **On File Import** and
**Update Library** and check the NFL library mapping. Gridironarr periodically
checks for expired timers and requests a refresh for each matching episode.
Plex may show the change on the next check, a little after the timer ends.

Without Gridironarr, choose **Refresh Metadata** on the game after the
delay. Full recap and Spoiler-free never schedule timer refreshes. Normal
import scans still work with every style.

### Change the artwork

All seven themes are free. In [Plex preferences](https://nflmeta.org/plex/preferences#artwork),
choose a theme, enter your NFLMeta key and select **Apply artwork theme**.
Refresh metadata in Plex. If a poster stays unchanged, check for a manually
locked poster before refreshing it again.

## What you need

- **Plex Media Server 1.43.0 or newer.** This is the server version, not the
  Plex app on your TV or phone. Check it in Plex under **Settings → General**.
  Older servers do not have custom metadata providers.
- **Plex Web, signed in as the server owner.**
- **Your NFLMeta API key**, the same one Gridironarr uses. Copy it from
  [your NFLMeta account page](https://nflmeta.org/customer-portal).

Nothing extra runs on your server. There is no NFLMeta container, no Plex
password or token to share and no port to open. NFLMeta does not browse your
library or receive your videos; Plex only asks it for game information.

## Set it up

1. **Generate your private connection URL.** Open
   [NFLMeta for Plex setup](https://nflmeta.org/plex/setup), paste your NFLMeta
   API key and choose **Generate private connection URL**. Copy the
   **NFLMeta Provider URL**. Keep it private, like a password. You can revoke
   it from the same page at any time.
2. **Add the provider.** In Plex Web, open **Settings → Metadata Agents →
   Add Provider**, paste the URL and save.
3. **Add the agent.** Choose **Add Agent**, name it `NFLMeta for Plex` and
   select the new provider as its primary provider.
4. **Point your NFL library at it.** Use a **TV Shows** library whose folder is
   your Gridironarr NFL library (the folder mapped to `/library`). For a new
   library, choose **Create Library → TV Shows** and add that folder. For an
   existing one, choose **Edit Library**. Under **Advanced**, set the agent to
   **NFLMeta for Plex**, turn on **Use season titles** for week and playoff
   round names and save.
5. **Scan.** Choose **Scan Library Files**. Games Gridironarr has already filed
   appear with their artwork and details.

If you are switching an existing NFL library from another agent and want to
keep its current metadata while you try this, create a separate test library
first. Changing a library's agent can change its metadata and matching.

## How it fits with Gridironarr

Every game Gridironarr imports gets the name NFLMeta for Plex looks for:

```
NFL 2025/Season 14/NFL 2025 - S14E07 - 2025-12-07 - PIT at BAL.mkv
```

Gridironarr takes each name from NFLMeta, the same catalog the Plex agent
uses. The show folder is the NFL season and the `Season` folder is the week.
Playoff rounds have their own numbered folders, which NFLMeta assigns. After each
import, Gridironarr asks Plex to refresh that season folder (see the
[Plex step of setup](setup-wizard.md#5-plex-optional)), and the agent fills in
the details.

Games that were in your library before Gridironarr can use the same
names: use **Rename all**, described in [After setup](after-setup.md).

## Troubleshooting

- **No Metadata Agents section in Plex:** the server is older than 1.43.0, or
  you are not signed in to Plex Web as the server owner.
- **A game shows its filename instead of the matchup:** check that the file
  uses the name above (run **Rename all** or **Preview Rename** in
  Gridironarr), then choose **Refresh Metadata** on the season or library.
- **The provider stopped working:** make sure your NFLMeta key is still active
  and the provider URL was not revoked. If you revoked it, generate a new one
  and update the provider in Plex.

NFLMeta supplies metadata and artwork only. It does not supply game files,
downloads, live broadcasts or streaming rights. Read more at
[nflmeta.org/plex](https://nflmeta.org/plex).
