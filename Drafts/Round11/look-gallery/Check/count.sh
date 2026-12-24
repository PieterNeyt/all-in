#!/bin/bash
# count.sh before|after|both: triangles as Unity takes them, with the counter of light-rooms
here="$(cd "$(dirname "$0")" && pwd -W)"; out="$(cygpath -m "${TEMP:-/tmp}")/lookgallery"; b="$out/count$1"
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1; net="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe"
bash "$here/prep.sh" $1; "$net" build "$here/../../light-rooms/Check/Rooms.csproj" -nodeReuse:false -maxcpucount:4 -v q -p:Copy="$out/$1" -p:Out="$b" 2>&1 | grep " error " | sort -u | cut -c1-250 | head
for r in "Portrait gallery" "Dining hall"; do "$net" "$b/bin/Rooms.dll" "$out/P" "$r" count list > "$out/count $1 $r.txt" 2>&1 & done; wait; grep -h "view average\|^-- " "$out/count $1 "*.txt | cut -c1-200
