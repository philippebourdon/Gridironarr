# Releasing Gridironarr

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
