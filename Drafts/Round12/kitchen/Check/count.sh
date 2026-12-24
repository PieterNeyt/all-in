#!/bin/bash
# Triangles in view with the levels Unity takes, counted with the tool of light-rooms: count.sh [light], with light the changes of light-rooms go under it.
here="$(cd "$(dirname "$0")" && pwd -W)"; round="$(cd "$here/../../../Round11" && pwd -W)"; root="$(cd "$round/../.." && pwd -W)"; out="$(cygpath -m "${TEMP:-/tmp}")/round12-kitchen/count$1"; copy="$out/copy"
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1; net="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe"
rm -rf "$copy"; mkdir -p "$copy/Assets"; cp -r "$round/Merged/Assets/Editor" "$round/Merged/Assets/Scripts" "$copy/Assets/"
if [ -n "$1" ]; then (cd "$copy" && node "$root/AgentScripts/fixes.js" "$round/light-rooms/FIXES.md" really | tail -3); cp -r "$round/light-rooms/Assets/." "$copy/Assets/"; fi
cp -r "$here/../Assets/." "$copy/Assets/"
"$net" build "$here/Count/Rooms.csproj" -nodeReuse:false -v q -p:Copy="$copy" -p:Out="$out" 2>&1 | grep error | sort -u | cut -c1-260 | head -20
"$net" "$out/bin/Rooms.dll" "$out" "Great kitchen" count list
