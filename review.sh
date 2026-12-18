#!/usr/bin/env bash
# Run from repository root with .NET 10. The extracted Kiln.Api package defaults to ../api.
set -euo pipefail
export DOTNET_CLI_TELEMETRY_OPTOUT=1
export KilnApiRoot="${KilnApiRoot:-$(cd ../api && pwd)}"
test -f "$KilnApiRoot/lib/net10.0/Kiln.Api.dll"
dotnet build --no-incremental src/Ashborne.csproj -c Release -p:DebugType=None -p:ContinuousIntegrationBuild=true -p:IncludeSourceRevisionInInformationalVersion=false
for name in Policy Stability Update; do
    dotnet run -c Release --project "tests/${name}Tests.csproj"
done
out=src/bin/Release/net10.0
(cd "$out" && sha256sum Ashborne.dll kiln.mod.json mod-icon.png)
