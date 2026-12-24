#!/bin/bash
# count.sh before|after|both : triangles in view, with the tool of light-rooms, on the copies run.sh made
here="$(cd "$(dirname "$0")" && pwd -W)"; out="$(cygpath -m "${TEMP:-/tmp}")/looklib/$1"; export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1; net="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe"
"$net" build "$here/../../light-rooms/Check/Rooms.csproj" -nodeReuse:false -v q -p:Copy="$out/copy" -p:Out="$out/count" 2>&1 | grep error | sort -u | cut -c1-260 | head
for r in "Library" "Arched corridor"; do "$net" "$out/count/bin/Rooms.dll" "$out/count" "$r" count list > "$out/$r.txt" & done; wait; grep -h "view average" "$out/"*.txt
