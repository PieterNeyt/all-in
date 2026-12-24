#!/bin/bash
# Thousands of nights with the real rules in the real rooms: bash Check/sim.sh [nights]; ROOMS=rooms.txt for the rooms of now, see rooms.mjs
here="$(cd "$(dirname "$0")" && pwd -W)"; out="$(cygpath -m "${TEMP:-/tmp}")/huntersim"; mkdir -p "$out"
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
dotnet="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe"
# Nothing of an older build when this one does not compile.
rm -f "$out/bin/Sim.dll"
"$dotnet" build "$here/Sim/Sim.csproj" -c Release -v q -nodeReuse:false -p:BaseIntermediateOutputPath="$out/obj/" -p:OutputPath="$out/bin/" 2>&1 | grep -E "error" | sort -u | cut -c1-260
[ -f "$out/bin/Sim.dll" ] && "$dotnet" "$out/bin/Sim.dll" "$here/${ROOMS:-night.txt}" "$@"
