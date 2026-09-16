# Remote Path Mappings

Remote Path Mappings translate the path reported by a download client into the
path visible inside the Gridironarr container. They are only needed when the
two applications use different path names.

The preferred Docker setup gives SABnzbd and Gridironarr the same container
path. For example, if SAB reports `/downloads/complete/gridironarr`, mount that
directory in Gridironarr at `/downloads/complete/gridironarr` as well. No
mapping is needed in that arrangement.

If SAB reports `/downloads/complete/gridironarr` but Gridironarr sees the same
files at `/sab-downloads`, create a mapping with:

- **Host:** the SABnzbd host, such as `192.168.1.10`
- **Remote Path:** `/downloads/complete/gridironarr`
- **Local Path:** `/sab-downloads`

The local path must be the path inside the Gridironarr container, not the
Unraid host path. The mapped directory must contain the completed download and
be readable by the Gridironarr process.

After saving a mapping, test a completed download and confirm that the import
activity shows the expected local path. Remove mappings that duplicate an
already matching Docker mount; duplicate mappings can make an otherwise valid
path resolve incorrectly.
