#!/bin/bash
# The porter behind his desk without the Editor: he takes every kind of luggage in every way. Says what goes through what, and draws him. porter-sim.sh <folder for the pictures>
set -e
root="$(cd "$(dirname "$0")/.." && pwd -W)"; mkdir -p "$1"; to="$(cd "$1" && pwd -W)"
out="$(cygpath -m "${TEMP:-/tmp}")/portersim-$(basename "$root")"; mkdir -p "$out"
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
sed -e '/MenuItem/,/ToArray();/d' -e '/GameObject Save(Good/,/^    }/d' "$root/Assets/Editor/Models/LootModels.cs" > "$out/LootTools.cs"
sed "/MenuItem/,/Report/d" "$root/Assets/Editor/Models/PorterKeys.cs" > "$out/PorterKeys.cs"
D="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe"
"$D" build "$root/AgentScripts/porter-sim/Porter.csproj" -v q -p:Root="$root" -p:Tools="$out" -p:BaseIntermediateOutputPath="$out/obj/" -p:OutputPath="$out/bin/" 2>&1 | grep -E "error|rror\(s\)" | sort -u | cut -c1-260
"$D" "$out/bin/Porter.dll" "$to" "${@:2}"
