# Gridironarr on Unraid

Use **Docker → Add Container** with the exact Linux x64 image supplied for
your preview. Set the network to **Bridge**. Map container TCP port **9191**
to an unused host port on your private network. Keep remote access behind a
trusted HTTPS proxy or private tunnel. The image includes its runtime.

## Storage

Create separate directories and verify the actual volumes before mapping
them. The image runs as UID 99, GID 100. Check access using that identity.

| Container path | Choose on the host | Access |
| --- | --- | --- |
| `/config` | Private app data dedicated to Gridironarr | Read and write |
| `/library` | Your NFL recordings folder (the one Plex uses), or an empty folder to start fresh | Read and write for imports |
| `/downloads` | Dedicated completed download category | Read and write for Move |

Do not share another application's config database. Map **NFL library** to
the folder that already holds your NFL recordings, for example
`/mnt/user/TV Shows/NFL`. Gridironarr only sees folders mapped into the
container, so recordings anywhere else are invisible to it. In the setup
wizard, the Library step shows how many recordings it found. Starting from
an empty folder is fine; if it says empty and you expected recordings, fix the mapping under
**Docker → Gridironarr → Edit** and apply. The web UI opens on the host
port you chose. On the first visit, create your account by choosing a username
and password. Do this from a device on your local network. Gridironarr does not
generate a password. The setup wizard then opens.

In the wizard, connect NFLMeta and choose `/library` as the library. See the
[user guide](USER_GUIDE.md). A hidden
`.gridironarr-root` file identifies that volume. Include it in backups. If the
client reports a different download path, see [remote path mappings](REMOTE_PATH_MAPPINGS.md).

For manual review, turn off Completed Download Handling before connecting
the client. Successful automatic moves can remove the source. Review RSS
and automatic search separately. No Plex connection is required.

Before changing the image, stop the container, snapshot app data and record
the previous image and mappings. Preserve all container paths on replacement.
See [recovery](RECOVERY.md) for upgrades, storage failures and rollback.
