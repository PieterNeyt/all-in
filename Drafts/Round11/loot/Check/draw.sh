#!/bin/bash
# Draws the loot without Unity: bash draw.sh <folder for the pictures> all | <name[:turn[:up]]> ...
here="$(cd "$(dirname "$0")" && pwd -W)"; root="$(cd "$here/../../../.." && pwd -W)"; out="$(cygpath -m "${TEMP:-/tmp}")/round11/loot-draw"
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
net="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe"
rm -f "$out/bin/Draw.dll"
"$net" build "$here/Draw.csproj" -nodeReuse:false -maxcpucount:2 -v q -p:Root="$root" -p:Out="$out" -p:Mine="$here" 2>&1 | grep -E "error" | sort -u | cut -c1-260
[ -f "$out/bin/Draw.dll" ] && "$net" "$out/bin/Draw.dll" "$@"
