#!/bin/bash
# The director of dread in thousands of nights: bash Check/sim.sh [games of five nights]. Needs the merged game in ../work/copy, see NEEDS.md.
here="$(cd "$(dirname "$0")" && pwd -W)"; out="$here/../work/sim"; mkdir -p "$out"
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
dotnet="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe"; rm -f "$out/bin/Sim.dll"
"$dotnet" build "$here/Sim/Sim.csproj" -c Release -v q -nodeReuse:false -p:BaseIntermediateOutputPath="$out/obj/" -p:OutputPath="$out/bin/" 2>&1 | grep -E "error" | sort -u | cut -c1-260
[ -f "$out/bin/Sim.dll" ] && nice -n 19 "$dotnet" "$out/bin/Sim.dll" "$here/rooms.txt" "${1:-300}"
