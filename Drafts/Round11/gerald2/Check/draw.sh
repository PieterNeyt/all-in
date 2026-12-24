#!/bin/bash
# Draws the models before (above) and after (below) without Unity, same camera and light: bash draw.sh <folder for the pictures> [before] after <gerald ties tools ropes skeleton ...>
here="$(cd "$(dirname "$0")" && pwd -W)"; round="$(cd "$here/../.." && pwd -W)"; root="$(cd "$round/../.." && pwd -W)"; to="$1"; shift; mkdir -p "$to"
export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
net="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe"
kinds=(); while [ "$1" = before ] || [ "$1" = after ]; do kinds+=("$1"); shift; done
for kind in "${kinds[@]}"; do
  out="$(cygpath -m "${TEMP:-/tmp}")/round11/gerald2-draw/$kind"; copy="$out/copy"; rm -rf "$copy" "$out/bin/Draw.dll"; mkdir -p "$copy/Assets/Editor"
  cp -r "$round/Base/Assets/Editor/." "$copy/Assets/Editor/"; cp -r "$round/Base/Assets/Scripts" "$copy/Assets/"
  for part in night gerald loot; do
    cp -r "$round/$part/Assets/Editor/Models/." "$copy/Assets/Editor/Models/"; cp -r "$round/$part/Assets/Scripts/." "$copy/Assets/Scripts/"
    [ $part = loot ] || (cd "$copy" && node "$root/AgentScripts/fixes.js" "$round/$part/FIXES.md" really > "$out/fixes.txt") || { cat "$out/fixes.txt"; exit 1; }
  done
  [ $kind = after ] && cp -r "$round/light/Assets/." "$copy/Assets/" && (cd "$copy" && node "$root/AgentScripts/fixes.js" "$round/light/FIXES.md" really > /dev/null)
  [ $kind = after ] && cp -r "$here/../Assets/." "$copy/Assets/"
  export DOTNET_CLI_HOME="$out/home"
  "$net" build "$here/Draw.csproj" -nodeReuse:false -maxcpucount:2 -v q -p:Root="$root" -p:Copy="$copy" -p:Out="$out" -p:Mine="$here" 2>&1 | grep -E "error" | sort -u | cut -c1-260
  [ -f "$out/bin/Draw.dll" ] && "$net" "$out/bin/Draw.dll" "$to" $kind "$@"
done
