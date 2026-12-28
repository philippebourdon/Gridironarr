# Support and privacy

## Getting help with the preview

Start with **System → Status**. For a stalled import, check
**Activity → Queue** before retrying. Preserve the original recording and
follow the [recovery guide](RECOVERY.md) if you see a partial file.

Open **Settings → NFLMeta → Downloads and support**, choose **Refresh summary**
and then **Download support summary**. Open `gridironarr-support.json` in a
text editor and review it before sharing. The file contains build, platform
and database details, storage selection status, the last successful catalogue
refresh when available, enabled feature counts, completed handling mode and
health counts. It contains no raw health messages, URLs, paths, credentials,
recording titles or logs. A verified marker confirms storage identity. It
does not guarantee write access or available space.

Sign in to NFLMeta Community to [report an issue in Ask NFLMeta](https://community.nflmeta.org/session/sso?return_path=%2Fc%2Ffeedback)
or [request a feature](https://community.nflmeta.org/session/sso?return_path=%2Fc%2Ffeature-requests).
Include **Gridironarr** in the title. For problems, describe what you expected,
what happened, your version and steps using disposable data. The summary is optional.
Follow the [security policy](../../SECURITY.md) for sensitive problems.

Preview support covers reproducible Gridironarr setup, catalogue, matching,
import and recovery problems. Contact the relevant provider for account
access, indexer availability, download client failures or media server issues.
Keep your own backups. The preview offers no paid plan, uptime promise or
guaranteed response time.

## Updates

Use a specific image version or digest supplied by the distributor. Keep the
previous image and matching stopped data snapshot until you verify the upgrade.
Preview versions can change storage formats. Read the release notes first.
The Sonarr updater is disabled. Updates require replacing the application
image or package. See [backup and rollback](RECOVERY.md).

## Network connections

The support summary is generated on the server and downloaded by your browser.
Sharing that summary is manual. This build disables upstream Sentry crash reporting and
browser analytics. Local application logs can still contain private information.

| Destination | Purpose and data |
| --- | --- |
| `plex.nflmeta.org` | A saved key authenticates catalogue requests. The app can also fetch artwork by its NFLMeta artwork identifier. |
| `nflmeta.org` | The saved NFLMeta key authenticates paginated games and live scores requests. These count toward API usage. |
| Optional setup diagnostics at `nflmeta.org` | Off by default. Opting in sends the platform and setup start immediately. While checked, tests can report a verified save, verification failure or storage failure. Each event is attempted once per app data folder, with local marker files and no retries. No key, account ID, device ID, error text or paths are included. Network infrastructure sees the source IP. The report table stores only daily counts by platform and event. |
| Configured indexers | Searches can send team names, game dates and search filters. RSS and release downloads use the configured provider credentials. |
| Configured download clients | The app submits selected releases, polls queues and reads completion details, including local paths. |
| Optional integrations | Notifications, lists, proxies and other services receive the data required by their enabled features. Review each service before enabling it. |
| `services.sonarr.tv` and `thexem.info` | Inherited clock checks and scene numbering tasks can make background requests. Gridironarr does not request Sonarr release notifications. |
| Documentation and project links | Opening external links in the browser contacts the linked website. |

The Docker host also contacts the configured registry when you pull an image.
The Compose example starts only a locally available image. No Plex scan is
required for catalogue sync. Keep the web port private and protect app data
and backups as credentials.
