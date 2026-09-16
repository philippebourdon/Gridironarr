FROM mcr.microsoft.com/dotnet/runtime-deps:6.0-jammy@sha256:77f7cb82fb07903038b15d812306509c5b65d9162af5a0219e2d9234261858b5
RUN apt-get update && apt-get install -y --no-install-recommends libsqlite3-0 curl \
    && rm -rf /var/lib/apt/lists/*
ARG REVISION
LABEL org.opencontainers.image.title="Gridironarr preview" \
      org.opencontainers.image.source="https://github.com/philippebourdon/Gridironarr" \
      org.opencontainers.image.revision="$REVISION"
COPY app/ /opt/gridironarr/bin/
# The tested Debug host resolves its UI one directory above the executable.
COPY UI/ /opt/gridironarr/UI/
COPY catalog.json /opt/gridironarr/catalog.json
COPY LICENSE.md /opt/gridironarr/LICENSE.md
COPY entrypoint.sh /opt/gridironarr/entrypoint.sh
ENV GRIDIRONARR_CATALOG_FILE=/opt/gridironarr/catalog.json
USER 99:100
EXPOSE 8989
HEALTHCHECK --interval=30s --timeout=5s --start-period=240s \
    CMD curl --fail --silent http://127.0.0.1:8989/ping || exit 1
ENTRYPOINT ["/opt/gridironarr/entrypoint.sh"]
