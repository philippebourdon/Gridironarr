# Releasing Gridironarr

## Local Linux x64 preview

Use a clean checkout of the exact commit. Build from empty output folders so
retired dependencies cannot enter the image. The preview uses the Debug host
and a production frontend. Keep candidates local until distribution is approved.

```sh
scripts/gridironarr/build.sh
docker build --build-arg REVISION="$(git rev-parse HEAD)" \
  -t gridironarr-phase3:candidate "$(scripts/gridironarr/package-preview.sh)"
scripts/gridironarr/docker-smoke.sh gridironarr-phase3:candidate
scripts/gridironarr/docker-reliability.sh gridironarr-phase3:candidate
scripts/gridironarr/release-bundle.sh gridironarr-phase3:candidate
cd "_artifacts/gridironarr-$(git rev-parse HEAD)"
sha256sum -c SHA256SUMS
```

The bundle includes an image archive, source archive, revision and image ID,
license, attribution, Compose file, guides and checksums. The script checks
the image revision label against HEAD. A matching label alone does not prove
a reproducible build. Keep the image and its source together. Review the
contents and verify checksums before distribution. A checksum is not a signature.

## Public release checklist

- Verify the upgrade and rollback from the last supported image using
  [the local Docker checks](DEVELOPMENT.md#phase-2-docker-checks).
- Confirm a monitored private security contact, customer support route,
  supported versions, release notes and upgrade instructions.
- Review bundled dependencies, FFprobe, artwork, names, upstream notices,
  NFLMeta usage terms and the source distribution with the owner. (The
  repository history was reviewed and cleaned before it was made public on
  2026-12-26.)
- Arrange signing, publish the reviewed source and checksums with the exact
  image digest, and verify installation from a clean customer environment.

## Publishing a stable release

GitHub Actions is disabled for this repository; releases are built, tested
and published from a maintainer workstation with Docker. The
`gridironarr-release.yml` workflow is kept for reference only and does not run.
Commit messages include `[skip ci]`.

1. Start from a clean checkout of the exact commit on the `gridironarr`
   branch and build from empty output folders:

   ```sh
   rm -rf _output
   scripts/gridironarr/build.sh
   ```

2. Package and build the image with the version and revision labels:

   ```sh
   version=0.1.0
   rev=$(git rev-parse HEAD)
   ctx=$(scripts/gridironarr/package-preview.sh | tail -1)
   docker build --build-arg REVISION="$rev" --build-arg VERSION="$version" \
     -t ghcr.io/philippebourdon/gridironarr:$version \
     -t ghcr.io/philippebourdon/gridironarr:latest "$ctx"
   ```

3. Test the exact image before publishing it. The smoke test runs without a
   network or host mounts and checks startup, private config permissions,
   first-run account creation, required login and a restart:

   ```sh
   scripts/gridironarr/docker-smoke.sh ghcr.io/philippebourdon/gridironarr:$version
   ```

4. Tag the source commit the image was built from and push the tag:

   ```sh
   git tag -a "v$version" "$rev" -m "Gridironarr $version"
   git push origin "v$version"
   ```

5. Push both tags to GHCR. Pushing container images needs a **classic**
   GitHub token for `philippebourdon` with `write:packages`; fine-grained
   tokens can sign in to ghcr.io but cannot push. Use a throwaway Docker config
   so the login is not saved:

   ```sh
   cfg=$(mktemp -d)
   printf %s "$TOKEN" | docker --config "$cfg" login ghcr.io -u philippebourdon --password-stdin
   docker --config "$cfg" push ghcr.io/philippebourdon/gridironarr:$version
   docker --config "$cfg" push ghcr.io/philippebourdon/gridironarr:latest
   docker --config "$cfg" logout ghcr.io; rm -rf "$cfg"
   ```

   If the first push to a new tag is refused with `denied`, push it again.

6. Verify from a clean client that the image is public and is the one you
   tested:

   ```sh
   docker rmi ghcr.io/philippebourdon/gridironarr:latest
   docker --config "$(mktemp -d)" pull ghcr.io/philippebourdon/gridironarr:latest
   docker inspect ghcr.io/philippebourdon/gridironarr:latest \
     --format '{{index .Config.Labels "org.opencontainers.image.version"}} {{index .Config.Labels "org.opencontainers.image.revision"}}'
   ```

7. If the template or install notes changed, update
   `distribution/unraid-ca/` and the PBLabs repository together (see below) and
   add a dated entry to the template's `<Changes>`.

After GA, releases are security fixes only. Update an installation by
replacing the container with the new image while keeping the existing
`/config` mount. Do not use the inherited built-in updater for the Docker
image. Back up `/config` before an upgrade and keep the previous image tag
available for rollback.

Preview images use commit tags and are deployed separately.

The repository can also produce a portable, self-contained Windows x64 package.
It must contain `Start Gridironarr.cmd` and the bundled .NET runtime; see the
[Windows preview guide](WINDOWS.md). A locally built ZIP is not a published
release. Windows, macOS, Linux, and Docker artifacts must all complete release QA
before the project describes the full cross-platform matrix as released.

## Unraid Community Applications

Gridironarr is listed in Community Applications from the public template
repository [philippebourdon/PBLabs](https://github.com/philippebourdon/PBLabs)
(branch `main`), shown as **PBLabs' Repository**. `distribution/unraid-ca/` in
this repository is the source of that repository's files:

| File | Purpose |
| --- | --- |
| `ca_profile.xml` | Maintainer profile text, PBLabs icon, web page and support link |
| `templates/gridironarr.xml` | The Gridironarr container template |
| `gridironarr.png`, `pblabs.png` | App and profile icons, served from raw.githubusercontent.com |
| `README.md`, `LICENSE` | Template repository readme and MIT license |

To change the template:

1. Edit `distribution/unraid-ca/` here and commit.
2. Copy the same files to the PBLabs repository, commit and push to `main`.
3. Confirm every raw URL in the template opens (icon, TemplateURL, screenshots).

Community Applications picks up changes at its next catalogue build. Existing
installs keep their saved template until the user reapplies it.

Requirements that the submission checks enforce: the template repository must
be public with an OSI license, `ca_profile.xml` must have a non-empty
`<Profile>`, every image must be hosted on GitHub (raw.githubusercontent.com),
the Docker image must be pullable anonymously, and the Unraid Community Apps
GitHub app must be installed on the template repository with Contents read
and Issues write access. Moderators may open issues on PBLabs.

Support currently points to this repository's GitHub issues. If an Unraid
forum support thread is opened, put its URL in `<Support>` and `<Forum>`.

## Release history

| Version | Date | Image digest | Notes |
| --- | --- | --- | --- |
| 0.1.0 | 2026-12-26 | `sha256:e6e0fcb2da61d36564eb1c7e43950e55d87a7f1d7049ae8a6af8fc7b42bebfae` | First public release, tag `v0.1.0`. Published as `0.1.0` and `latest`. Submitted to Unraid Community Applications from PBLabs and auto-approved the same day. |

## Repository hygiene

This repository is public. Keep personal working notes, operator handoffs,
server addresses and credentials out of it, including out of commit history.
Before pushing, check new files and diffs for private IP addresses, local
paths and tokens. Do not push local backup branches.
