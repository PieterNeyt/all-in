#!/bin/bash
# Nights with the rules of Merged (before) or with FIXES.md in them (after): bash Check/sim.sh before|after [nights]
here="$(cd "$(dirname "$0")" && pwd -W)"; root="$(cd "$here/../../../.." && pwd -W)"; out="$(cygpath -m "${TEMP:-/tmp}")/mindsim/$1"; mkdir -p "$out/copy/Assets/Scripts/Night"
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
dotnet="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe"
cp "$root/Drafts/Round11/Merged/Assets/Scripts/Night/HunterRules.cs" "$out/copy/Assets/Scripts/Night/"
if [ "$1" = after ]; then (cd "$out/copy" && node "$root/AgentScripts/fixes.js" "$here/../FIXES.md" really) || exit 1; fi
rm -f "$out/bin/Sim.dll"
"$dotnet" build "$here/Sim/Sim.csproj" -c Release -v q -nodeReuse:false -p:Rules="$out/copy/Assets/Scripts/Night/HunterRules.cs" -p:BaseIntermediateOutputPath="$out/obj/" -p:OutputPath="$out/bin/" 2>&1 | grep -E "error" | sort -u | cut -c1-260
[ -f "$out/bin/Sim.dll" ] && "$dotnet" "$out/bin/Sim.dll" "$here/${ROOMS:-rooms.txt}" "${@:2}"
