#!/bin/bash
# Makes the kitchen, the torture room and the cellar without the Editor: counts the triangles, walks through them and draws them from every door and from above.
# room-look.sh <folder for the pictures> [class ...]. A class without a plan, like ChoreModelsC, gives a sheet of its models.
set -e
root="$(cd "$(dirname "$0")/.." && pwd -W)"; mkdir -p "$1"; to="$(cd "$1" && pwd -W)"; shift
[ $# -eq 0 ] && set -- Kitchen TortureRoom Cellar
out="$(cygpath -m "${TEMP:-/tmp}")/roomlook-$(basename "$root")"; mkdir -p "$out"
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
# Only the tools of the loot, without the loot itself.
sed -e '/MenuItem/,/ToArray();/d' -e '/GameObject Save(Good/,/^    }/d' "$root/Assets/Editor/Models/LootModels.cs" > "$out/LootTools.cs"
D="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe"
"$D" build "$root/AgentScripts/room-look/Look.csproj" -v q -p:Root="$root" -p:Tools="$out" -p:BaseIntermediateOutputPath="$out/obj/" -p:OutputPath="$out/bin/" 2>&1 | grep -E "error|rror\(s\)" | sort -u | cut -c1-260
"$D" "$out/bin/Look.dll" "$to" "$@"
