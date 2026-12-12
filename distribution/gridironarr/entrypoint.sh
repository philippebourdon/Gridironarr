#!/bin/sh
set -eu
# Media files are shared with Plex and other Unraid services. Keep group
# readability and write access for files published into the library.
umask 077
if [ ! -f /config/config.xml ]; then
    api_key=$(tr -d '-' < /proc/sys/kernel/random/uuid)
    cat > /config/config.xml <<CONFIG
<Config>
  <BindAddress>*</BindAddress><Port>9191</Port><EnableSsl>False</EnableSsl>
  <LaunchBrowser>False</LaunchBrowser><AuthenticationMethod>Forms</AuthenticationMethod>
  <AuthenticationRequired>Enabled</AuthenticationRequired>
  <ApiKey>$api_key</ApiKey><AnalyticsEnabled>False</AnalyticsEnabled>
  <UpdateAutomatically>False</UpdateAutomatically><InstanceName>Gridironarr preview</InstanceName>
</Config>
CONFIG
fi
chmod 600 /config/config.xml
if [ -f /config/nflmeta-api-key ]; then chmod 600 /config/nflmeta-api-key; fi
umask 002
exec /opt/gridironarr/bin/Sonarr -nobrowser -data=/config
