#!/bin/bash
# The visitors without the Editor: how many triangles they have, whether their hands reach, and pictures of what they do. visitor-sim.sh <folder for the pictures>
set -e
root="$(cd "$(dirname "$0")/.." && pwd -W)"; mkdir -p "$1"; to="$(cd "$1" && pwd -W)"
out="$(cygpath -m "${TEMP:-/tmp}")/visitorsim-$(basename "$root")"; mkdir -p "$out"
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
sed -e '/MenuItem/,/ToArray();/d' -e '/GameObject Save(Good/,/^    }/d' "$root/Assets/Editor/Models/LootModels.cs" > "$out/LootTools.cs"
# With the chance of the game itself: the stub gives back what it gets.
{ sed '/^public static class EventRules/d' "$root/AgentScripts/room-look/Stubs.cs"; echo "public static class EventRules {"; sed -n "/public static uint Mixed/,/^    }/p" "$root/Assets/Scripts/Night/EventRules.cs"; echo "}"; } > "$out/Stubs.cs"
sed -e 's#Include="Look.cs;Stubs.cs;#Include="$(Root)/AgentScripts/visitor-sim/VisitorSim.cs;$(Root)/AgentScripts/room-look/Look.cs;$(Tools)/Stubs.cs;$(Models)/VisitorModels.cs;$(Root)/Assets/Scripts/Night/VisitorBodies.cs;$(Root)/Assets/Scripts/Night/VisitorRules.cs;$(Root)/Assets/Scripts/Night/Reaching.cs;$(Models)/RoomKeys.cs;$(Models)/Visitor.cs;#' -e 's#<StartupObject>Look#<StartupObject>VisitorSim#' "$root/AgentScripts/room-look/Look.csproj" > "$out/Visitors.csproj"
D="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe"
"$D" build "$out/Visitors.csproj" -v q -p:Root="$root" -p:Tools="$out" -p:BaseIntermediateOutputPath="$out/obj/" -p:OutputPath="$out/bin/" 2>&1 | grep -E "error|rror\(s\)" | sort -u | cut -c1-260
"$D" "$out/bin/Visitors.dll" "$to" "${@:2}"
