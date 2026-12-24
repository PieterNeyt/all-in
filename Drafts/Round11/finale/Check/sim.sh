#!/bin/bash
# The last minute with the real HunterRules, after a check.sh: bash finale/Check/sim.sh <name of the check> [times]
here="$(cd "$(dirname "$0")" && pwd -W)"; copy="$(cygpath -m "$TEMP")/round11/$1/copy"; out="$(cygpath -m "$TEMP")/finalesim"; mkdir -p "$out"
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
dotnet="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe"; rm -f "$out/bin/Sim.dll"
"$dotnet" build "$here/Sim/Sim.csproj" -c Release -v q -nodeReuse:false -p:Copy="$copy" -p:BaseIntermediateOutputPath="$out/obj/" -p:OutputPath="$out/bin/" 2>&1 | grep error | sort -u | cut -c1-260
"$dotnet" "$out/bin/Sim.dll" "$here/../../hunter/Check/night.txt" "${2:-400}"
