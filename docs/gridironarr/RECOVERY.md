# First login, storage and recovery

## New installation

Use a private app data directory. For Docker, mount it at `/config` and make
it writable by UID 99, GID 100 unless the image user is overridden. Keep this
directory separate from recordings and downloads. Restrict host access to its
contents, including databases, logs and backups.

1. On the first visit, the sign-in page asks you to create your account.
   Choose a username and a password of at least 8 characters. This works only
   from a local-network address, so a new install exposed to the internet cannot
   be claimed by someone else. Only one account can be created this way.
2. You can change the password later in **Settings → General → Security**. Keep
   login required on local networks. Use a trusted network and encrypted
   transport for remote access. Installs upgraded from earlier previews keep
   their existing account, and an old `initial-admin-password` file is removed
   once you change that password.
3. Under **Settings → Media Management**, add a dedicated, writable root folder
   on the recordings volume. Verify available space and the host mount.
4. Under **Settings → NFLMeta**, enter your key and choose **Test and Save**.
   Select the library and quality profile, review the sample destination, then
   choose **Confirm Storage and Sync**. New seasons start unmonitored.
   Gridironarr writes a small hidden file named `.gridironarr-root` in that root.
   Include it in storage migrations and backups.

## Existing preview

Upgrades retain existing accounts and explicit authentication settings.
Older Docker installations may still bypass login on the LAN. Set a username
and password, choose Forms and require authentication in **Settings → General**.
Check login in a private browser window before closing the existing session.

Confirm storage once in **Settings → NFLMeta** to resume automatic catalogue
sync. Existing seasons keep their own paths. Imports into app data are blocked.
Review flagged paths individually before changing them. Back up the old
recordings and verify the intended volume before approving any move.
Legacy roots without a confirmed marker still use registration and existence
checks. Only the currently confirmed root has the additional identity check.

## If an import stops

- Check the queue, download-client mapping, free space, permissions and mount.
  A growing final filename can be a normal cross-volume copy. Wait for the
  transfer to finish before inspecting or retrying.
- If the marker is missing or different, verify the actual volume on the host.
  Restore the original mount and marker. Confirm a replacement root only
  after checking its contents. Reconfirming can initialize a new marker.
- Preserve the source and any conflicting target. After an interrupted copy,
  compare sizes and checksums while the importer is stopped. Set aside an
  incomplete target only after confirming a full source is available.
  Retry from the queue and verify one file and one library entry.
- After an NFLMeta error, automatic catalogue requests wait one minute before
  retrying. Lookup can reuse a previously validated catalogue for the same
  key for up to 24 hours in the running process. Sync and schedule refresh
  require a current catalogue. Test and Save retries immediately.

## Backup, restore and rollback

Before upgrading, stop Gridironarr and snapshot the complete app data folder,
including hidden files. Record the image digest or package version, user,
mounts and paths. Keep an independent backup of recordings and the marker.
For PostgreSQL, also back up the database with PostgreSQL tools.

The built-in SQLite ZIP contains configuration and the database. It excludes
the NFLMeta key file. Protect the ZIP as a secret and keep the key separately.
After restoring into clean app data, reconnect in **Settings → NFLMeta** if
needed. An externally configured key file needs its own backup.

Test recovery on an isolated instance with disposable media and no live clients.
Check login, library paths, the marker, monitored games and history before
reconnecting downloads. For rollback, stop the new version and restore the
previous package together with its matching pre-upgrade data and database.
Never run two instances against the same app data.

### PostgreSQL recovery

Stop Gridironarr before taking a matching app data snapshot and database dumps.
Record the configured main and log database names, PostgreSQL version and
application role. Use `pg_dump -Fc` on each database and store the two dumps
with the protected app data snapshot. Preserve the role and its permissions
separately. The SQLite backup ZIP cannot restore PostgreSQL data.

Restore each dump with `pg_restore --exit-on-error` into a separate empty
database owned by the application role. Point the isolated instance at the
restored pair and confirm its connection settings before startup. Keep live
clients disconnected. Check that existing seasons, monitored games, library
paths and history match the snapshot. Retain the original databases until the
restored instance passes verification.

### Queue warnings after a storage failure

A low-space warning includes the recording size plus the configured reserve.
Free space on the destination volume and retry. For a permission warning,
check the container user, mount mode, download directory and library permissions.
If the destination already exists, automatic import leaves it in place and
does not request a rescan. Pause processing and inspect both files before
any scan. Move a verified partial file outside the library, preserve the full
download and retry the existing queue item. If the download is missing or
its integrity is uncertain, preserve both paths and check backups first.
