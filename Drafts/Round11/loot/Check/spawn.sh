#!/bin/bash
# The loot of 40,000 nights: spawn.sh ["Chair room+Suitcase,MusicBox" ...]
here="$(cd "$(dirname "$0")" && pwd -W)"; out="$(cygpath -m "${TEMP:-/tmp}")/round11/loot/spawn"
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
net="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe"
"$net" build "$here/Spawn/Spawn.csproj" -nodeReuse:false -v q -p:Out="$out" 2>&1 | grep error | sort -u
"$net" "$out/bin/Spawn.dll" "$here/../../../../Plan/MASTERPLAN.md" "$@"
