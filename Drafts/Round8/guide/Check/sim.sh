#!/bin/bash
# After check.sh. Prints everything the guide can say and draws its plan and ribbon: bash Check/sim.sh <picture.svg>
here="$(cd "$(dirname "$0")" && pwd -W)"; root="$(cd "$here/../../../.." && pwd -W)"
out="$(cygpath -m "${TEMP:-/tmp}")/guidecheck"; rm -rf "$out/simsource"; mkdir -p "$out/simsource"
sed "s#../../Assets#$here/../Assets#g" "$here/Sim/Sim.csproj" > "$out/simsource/Sim.csproj"; cp "$here/Sim/Sim.cs" "$out/simsource/"
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
"C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe" run --project "$out/simsource/Sim.csproj" -p:Root="$out/copy" -p:Out="$out" -- "$1" 2>&1 | grep -v "warning MSB"
