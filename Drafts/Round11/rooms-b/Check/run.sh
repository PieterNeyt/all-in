#!/bin/bash
# Makes the rooms outside Unity from the frozen base with the parts given in PARTS (default loot, rooms-a and rooms-b): bash Check/run.sh stairs | check | plan <folder> | draw <folder> ...
here="$(cd "$(dirname "$0")" && pwd -W)"; round="$(cd "$here/../.." && pwd -W)"; root="$(cd "$round/../.." && pwd -W)"
out="$(cygpath -m "${TEMP:-/tmp}")/round11/rooms-b-check${NAME}"; copy="$out/copy"
rm -rf "$copy"; mkdir -p "$copy/Assets"; cp -r "$round/Base/Assets/Editor" "$copy/Assets/"; mkdir -p "$copy/Assets/Scripts"; cp -r "$round/Base/Assets/Scripts/." "$copy/Assets/Scripts/"
cp -r "$round/Contract/Assets/." "$copy/Assets/"
for part in ${PARTS-loot rooms-a rooms-b}; do
  if [ -f "$round/$part/FIXES.md" ]; then (cd "$copy" && node "$root/AgentScripts/fixes.js" "$round/$part/FIXES.md" really) || exit 1; fi
  [ -d "$round/$part/Assets" ] && cp -r "$round/$part/Assets/." "$copy/Assets/"
done
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
net="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe"
rm -f "$out/bin/Rooms.dll"
"$net" build "$here/Rooms.csproj" -nodeReuse:false -v q -p:Copy="$copy" -p:Out="$out" 2>&1 | grep -E "error" | sort -u | cut -c1-260
"$net" "$out/bin/Rooms.dll" "$@"
