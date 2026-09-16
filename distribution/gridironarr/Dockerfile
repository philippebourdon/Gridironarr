FROM mcr.microsoft.com/dotnet/runtime-deps:6.0-jammy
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
ENTRYPOINT ["/opt/gridironarr/entrypoint.sh"]
