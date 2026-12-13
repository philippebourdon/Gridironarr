# First workflow architecture

## Baseline

Sonarr v4.0.19.2979 (`4ff1b780010d3d9ec76a4864dce96b6494e9caea`).
Keep its React UI, SQLite database, Newznab indexer, release selection API,
SABnzbd adapter, queue tracking, media inspection, and manual import machinery.
The initial development instance listens only on loopback with its own appdata.

## Verified NFLMeta contracts

Read-only inspection of the NFLMeta Plex project's `src/domain.ts`, `src/store.ts`,
`src/nflmeta.ts`, and `src/hosted.ts` establishes:

- API schedules: `/api/v1/games?season=2025&week=14&include_playoffs=false&limit=100&offset=0`.
  Authenticate using `X-NFLMeta-Key`; paginate using `meta.has_more` and offset.
- IDs require both the integer ID and regular/postseason discriminator.
  Provider keys are `game-reg-{id}` and `game-post-{id}`.
- Provider `/catalog`, under the customer's authenticated provider base URL,
  returns `games` with `key`, `year`, `title`, `date`, and `filename`.
  It supplies the persisted Plex slots. Do not independently sort and number games.
- Playoff slots: 89 tiebreaker, 90 wild card, 91 divisional, 92 conference,
  93 Super Bowl, 94 historical championship. Season labels survive calendar-year changes.
- The real fixture `game-reg-476` was checked against NFLMeta `list_games` on
  September 16, 2026 UTC. Its filename comes from the existing provider catalogue,
  read without modifying it. The fixture contains game metadata, no media or secrets.
- The old Plex development API key returned HTTP 403. The connected read-only
  NFLMeta tool succeeded. Do not claim direct API authentication is verified.

## Compatibility boundary

Initial metadata input is an explicitly selected provider catalogue JSON snapshot.
This permits deterministic development without putting a customer's tokenized
provider URL in logs. A live catalogue fetch/configuration UI is subsequent work.

Sonarr's series represents an NFL season; its seasons represent weeks/rounds;
its episodes represent games. Use negative season years in the legacy `TvdbId`
field as a temporary, disjoint routing namespace, never as football game identity.
Persist the full NFLMeta key and provider filename on each episode. Retain positive
TVDB behavior for the unchanged upstream baseline. A future provider-neutral model
should replace the legacy identifier field before a general release.

`SkyHookProxy` is the current single metadata implementation used by both add and
refresh. Route the explicit `nfl:2025` lookup and negative season identifiers to
NFLMeta before any TVDB request. Reject malformed or conflicting catalogues before
refresh, and prevent identity/slot reassignment for existing games.

`ReleaseSearchService` supports text searches through `SpecialEpisodeSearchCriteria`.
Use a football date/matchup query, not Plex episode slots, for game release searches.
`DownloadDecisionMaker` must resolve both teams and date before mapping the candidate
into Sonarr's normal decision and manual selection path. Ambiguous names and alternate
editions require review. Search matches alone do not prove broadcast completeness.

`FileNameBuilder` must use the published filename. `UpgradeMediaFileService` normally
deletes/recycles an old file before copying the new one; block that behavior for NFL
games in the first milestone. Football imports must preserve the downloaded source,
refuse unrelated destination files, and recover an interrupted owned copy through a
checksum-backed journal. Manual import approval remains required.

## Initial limits

This is a development slice, not a production release: no automatic monitoring,
replacements, production download clients, Plex notification, or bulk library migration.
Historical aliases, Roman-numeral release names, and additional editions need broader
coverage before unattended use. The inherited UI still uses TV vocabulary. Fixtures
emulate Newznab and SABnzbd and generate disposable media; they never download recordings.

### NFLMeta artwork and football labels

The authenticated catalogue includes optional `seasons` artwork records (year,
poster/background URLs, and week/playoff `groups`). Gridironarr accepts only the
provider's HTTPS `/api/artwork/<64-hex>.jpg` assets, retaining upstream media-cover
caching in appdata. Missing artwork remains compatible with older/offline catalogues.
These are NFLMeta's published Original posters; Plex account theme preferences
are not read or changed. Generic published season/week artwork is served by hash;
no API keys or private provider URLs appear in image URLs.

UI week/round labels are presentation only. Published slots 89–94 retain their
existing identities and filenames: Tiebreaker, Wild Card, Divisional Round,
Conference Championships, Super Bowl, and Championship respectively. Regular
slots display Week 1, Week 2, etc. NFL-year cards remain NFL <year>.

Week headers count owned games against **all games in the NFLMeta week/round**,
including unmonitored and upcoming games. Monitoring does not reduce the schedule
denominator. Partial NFL weeks use a yellow badge; a complete nonempty
week is green. Active downloads retain their purple queue indicator. Compact
round labels use `Divis. Round` and `Conf. Champ` without changing stored slots.

### Interactive indexer queries

NFL game searches use broadcast year plus both team nicknames, in both team
orders, with canonical abbreviation alternatives. They do not require literal
`at`, full city names, or exact date punctuation in the indexer query. Returned
candidates must match both teams and the exact published NFLMeta date.
The matcher rejects conflicting dates and unsupported editions. A late game
uses its schedule date even if its kickoff falls on the next UTC day.

Week and playoff searches query each distinct broadcast date once through
Newznab text search. Week and playoff slots identify the game within the
catalogue. Gridironarr rechecks the selected game against the database before
submitting a download. The tracked release and recording filename must agree
during import.

Opening an NFL week search also migrates the inherited/saved `season-pack`
filter to `all`: a week is a group of individual games, not a TV season pack.
Other saved filters are preserved, and users may change filters in the open
search. This does not bypass release rejection reasons or download approval.

NFL release mapping sets `EpisodeRequested` from the actual requested-game match.
A matched game must not inherit the default false flag, which caused the UI to
incorrectly say the mapped episode was not requested. Missing slots or games
outside the requested week still have no match and remain unrequested.
