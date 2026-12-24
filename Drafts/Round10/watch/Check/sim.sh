#!/bin/bash
# The real poses, places and rules in the real rooms: bash Check/sim.sh [evenings]
here="$(cd "$(dirname "$0")" && pwd -W)"; out="$(cygpath -m "${TEMP:-/tmp}")/watchsim"; mkdir -p "$out"
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
dotnet="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe"
[ -f "$out/world.txt" ] || (cd "$here" && node export.mjs "$out/world.txt")
"$dotnet" build "$here/Sim/Sim.csproj" -c Release -v q -p:BaseIntermediateOutputPath="$out/obj/" -p:OutputPath="$out/bin/" 2>&1 | grep -E "error" | sort -u | cut -c1-260
"$dotnet" "$out/bin/Sim.dll" "$out/world.txt" "$out/spots.json" $1
