FROM mcr.microsoft.com/dotnet/aspnet:10.0.12-noble@sha256:6a94333d37514e385650a3c81a55e5350b67253dbe136e9cf17e499c35606a8c
RUN apt-get update && apt-get install -y --no-install-recommends libsqlite3-0 curl \
    && rm -rf /var/lib/apt/lists/*
ARG REVISION
ARG VERSION=dev
ENV GRIDIRONARR_REVISION=$REVISION
ENV GRIDIRONARR_PLATFORM=docker
LABEL org.opencontainers.image.title="Gridironarr" \
      net.unraid.docker.webui="http://[IP]:[PORT:9191]/" \
      net.unraid.docker.icon="https://raw.githubusercontent.com/philippebourdon/PBLabs/main/gridironarr.png" \
      org.opencontainers.image.licenses="GPL-3.0-only" \
      org.opencontainers.image.source="https://github.com/philippebourdon/Gridironarr" \
      org.opencontainers.image.version="$VERSION" \
      org.opencontainers.image.revision="$REVISION"
COPY app/ /opt/gridironarr/bin/
# The tested Debug host resolves its UI one directory above the executable.
COPY UI/ /opt/gridironarr/UI/
COPY LICENSE.md COPYRIGHT.md SECURITY.md /opt/gridironarr/
COPY guides/ /opt/gridironarr/docs/gridironarr/
COPY compose.yaml /opt/gridironarr/distribution/gridironarr/compose.yaml
COPY entrypoint.sh /opt/gridironarr/entrypoint.sh
ENV GRIDIRONARR_API_KEY_FILE=/config/nflmeta-api-key
USER 99:100
EXPOSE 9191
HEALTHCHECK --interval=30s --timeout=5s --start-period=240s \
    CMD curl --fail --silent http://127.0.0.1:9191/ping || exit 1
ENTRYPOINT ["/opt/gridironarr/entrypoint.sh"]
