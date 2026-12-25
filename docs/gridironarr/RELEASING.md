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
  NFLMeta usage terms and the source distribution with the owner. Inspect
  previous repository history separately before making the repository public.
- Agree on pricing, service limits, treatment of existing keys and support
  commitments before advertising a paid plan. No billing is enabled here.
- Arrange signing, publish the reviewed source and checksums with the exact
  image digest, and verify installation from a clean customer environment.

## Stable release automation

The following workflow is separate from local preview testing. A skipped
branch build cannot qualify a commit for a stable release.

Wait for the **Build** workflow on the gridironarr branch to pass for the
exact commit. Only stable vMAJOR.MINOR.PATCH tags are eligible for publication.
The release workflow checks the resolved tag commit against branch CI and tests
login, file permissions and restart on the candidate image before uploading it.
If CI was pending, rerun the release workflow after CI passes.

When a release has been approved, use a tag such as `v0.1.0`:

```sh
git tag -a v0.1.0 -m "Gridironarr 0.1.0"
git push origin v0.1.0
```

The **Gridironarr Release** workflow builds the backend and frontend, runs the
frontend lint check, publishes the Docker image to GHCR, and creates a GitHub
release with generated notes. Stable tags publish both:

- `ghcr.io/philippebourdon/gridironarr:0.1.0`
- `ghcr.io/philippebourdon/gridironarr:latest`

Update an installation by replacing the container with the new image while
keeping the existing `/config` mount. Do not use the inherited built-in updater
for the Docker image. Back up `/config` before an upgrade and keep the previous
image tag available for rollback.

Preview images continue to use commit tags and are deployed separately from the
release workflow.

The repository can also produce a portable, self-contained Windows x64 package.
It must contain `Start Gridironarr.cmd` and the bundled .NET runtime; see the
[Windows preview guide](WINDOWS.md). A locally built ZIP is not a published
release. Windows, macOS, Linux, and Docker artifacts must all complete release QA
before the project describes the full cross-platform matrix as released.

## Unraid Community Applications

Community Applications lists templates from a public GitHub repository, not
from this application repository. `distribution/unraid-ca/` contains that
repository's files. Before submitting:

1. Publish a stable image to `ghcr.io/philippebourdon/gridironarr` with the
   release workflow and make the GHCR package public.
2. Create a support thread in the Unraid forums under Docker Containers and
   put its URL in `<Support>` and `<Forum>`.
3. Create the public repository `philippebourdon/unraid-templates` from
   `distribution/unraid-ca/`, then confirm that every raw URL in the template
   opens.
4. Sign in at https://ca.unraid.net/submit with the owner's Unraid account,
   add the repository, run Validate and Scan, fix any findings, and submit.

After approval, template changes reach Community Applications at its next
catalogue build. Existing installs keep their saved template.
