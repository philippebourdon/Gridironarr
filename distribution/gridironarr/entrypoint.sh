#!/bin/sh
set -eu
if [ ! -f /config/config.xml ]; then
    umask 077
    api_key=$(tr -d '-' < /proc/sys/kernel/random/uuid)
    cat > /config/config.xml <<CONFIG
<Config>
  <BindAddress>*</BindAddress><Port>8989</Port><EnableSsl>False</EnableSsl>
  <LaunchBrowser>False</LaunchBrowser><AuthenticationMethod>Forms</AuthenticationMethod>
  <AuthenticationRequired>DisabledForLocalAddresses</AuthenticationRequired>
  <ApiKey>$api_key</ApiKey><AnalyticsEnabled>False</AnalyticsEnabled>
  <UpdateAutomatically>False</UpdateAutomatically><InstanceName>Gridironarr preview</InstanceName>
</Config>
CONFIG
fi
exec /opt/gridironarr/bin/Sonarr -nobrowser -data=/config
