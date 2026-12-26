#!/usr/bin/env bash
# Exercise a built client without calling NFLMeta or reading any account data.
set -euo pipefail
assembly=$(realpath "${1:?Pass the built Sonarr.Core.dll}")
sandbox=$(mktemp -d)
trap 'rm -rf -- "$sandbox"' EXIT
cd "$sandbox"
cat > Platform.csproj <<'XML'
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net10.0</TargetFramework>
  </PropertyGroup>
</Project>
XML
cat >Program.cs <<'CS'
using System;
using System.Net.Http;
using System.Reflection;
var type = Assembly.LoadFrom(args[0]).GetType("NzbDrone.Core.MetadataSource.NflMeta.NflScheduleClient", true);
var getAgent = type.GetMethod("GetUserAgent", BindingFlags.NonPublic | BindingFlags.Static);
foreach (var (platform, host, expected) in new[] {
    ("docker", "", "Docker"), ("docker", "Unraid", "Unraid"), ("unraid", "", "Unraid"),
    ("UNRAID", "", "Unraid"), ("invalid-secret", "", ""), ("", "", "") })
{
    Environment.SetEnvironmentVariable("GRIDIRONARR_PLATFORM", platform);
    Environment.SetEnvironmentVariable("HOST_OS", host);
    var label = OperatingSystem.IsWindows() ? "Windows" : expected;
    var agent = (string)getAgent.Invoke(null, null);
    using var request = new HttpRequestMessage();
    request.Headers.UserAgent.ParseAdd(agent);
    if (agent != "Gridironarr/0.1.1" + (label.Length == 0 ? "" : " (" + label + ")"))
        throw new Exception("Unexpected platform token");
    Console.WriteLine("Passed " + agent);
}
CS
dotnet run --project Platform.csproj -- "$assembly"
