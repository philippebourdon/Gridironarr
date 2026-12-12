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
| `/library` | Dedicated NFL recordings directory | Read and write for imports |
| `/downloads` | Dedicated completed download category | Read and write for Move |

Do not share another application's config database. For the first test, use
empty directories and a disposable recording. The web UI opens on the host
port you chose. Sign in as **admin** with the contents of
`initial-admin-password` in the private app data directory. Change the password
before connecting other services.

Add `/library` as a root under **Settings → Media Management**. Connect
NFLMeta and confirm storage using the [user guide](USER_GUIDE.md). A hidden
`.gridironarr-root` file identifies that volume. Include it in backups. If the
client reports a different download path, see [remote path mappings](REMOTE_PATH_MAPPINGS.md).

For manual review, turn off Completed Download Handling before connecting
the client. Successful automatic moves can remove the source. Review RSS
and automatic search separately. No Plex connection is required.

Before changing the image, stop the container, snapshot app data and record
the previous image and mappings. Preserve all container paths on replacement.
See [recovery](RECOVERY.md) for upgrades, storage failures and rollback.
