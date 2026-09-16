#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/../.."
project_dir="$PWD"
tools_dir="$project_dir/_temp/gridironarr-tools"
mkdir -p "$tools_dir"
export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_SKIP_FIRST_TIME_EXPERIENCE=1
if [[ ! -x "$tools_dir/dotnet/dotnet" ]]; then
    curl -fsSL https://dot.net/v1/dotnet-install.sh -o "$tools_dir/dotnet-install.sh"
    bash "$tools_dir/dotnet-install.sh" --version 6.0.405 --install-dir "$tools_dir/dotnet" --no-path
fi
export DOTNET_ROOT="$tools_dir/dotnet"
for project in NzbDrone.Mono/Sonarr.Mono NzbDrone.Console/Sonarr.Console; do
    "$DOTNET_ROOT/dotnet" build "src/$project.csproj" -c Debug \
        -p:RuntimeIdentifiers=linux-x64 -p:RuntimeIdentifier=linux-x64 -p:SolutionDir="$project_dir/src/"
done
if [[ "${1:-}" != "--backend" ]]; then
    if [[ ! -x "$tools_dir/node/bin/node" ]]; then
        mkdir -p "$tools_dir/node"
        curl -fsSL https://nodejs.org/dist/v20.11.1/node-v20.11.1-linux-x64.tar.xz | tar -xJ --strip-components=1 -C "$tools_dir/node"
    fi
    export PATH="$tools_dir/node/bin:$tools_dir/yarn/node_modules/.bin:$PATH"
    if [[ ! -x "$tools_dir/yarn/node_modules/.bin/yarn" ]]; then
        npm install --prefix "$tools_dir/yarn" yarn@1.22.19 --no-audit --no-fund
    fi
    yarn install --frozen-lockfile --network-timeout 120000
    yarn build --env production
fi
if [[ ! -e _output/net6.0/UI && ! -L _output/net6.0/UI ]]; then
    ln -s ../UI _output/net6.0/UI
fi
