#!/bin/bash
# Draws and measures outside Unity with the real Gait, OwnBody, Grips and Embrace: [FIX=0] draw.sh <folder> <what ...>. FIX=0 is as it was.
here="$(cd "$(dirname "$0")" && pwd -W)"; root="$(cd "$here/../../../.." && pwd -W)"; fix="${FIX:-1}"
out="$(cygpath -m "${TEMP:-/tmp}")/round11/friends-draw$fix"; copy="$out/copy"; rm -rf "$copy"; mkdir -p "$copy/Assets/Editor" "$1"
from="$here/../../Merged2/Assets"
cp -r "$from/Editor/Models" "$copy/Assets/Editor/"; cp -r "$from/Scripts" "$copy/Assets/"
# Only for the fixes to files that are not drawn.
cp "$from"/Editor/*.cs "$copy/Assets/Editor/"; cp -r "$from/Editor/Trailer" "$here/../../trailer/Assets/Editor/Trailer" "$copy/Assets/Editor/"
for p in clip $([ "$fix" = 1 ] && echo friends); do (cd "$copy" && { [ ! -d "$here/../../$p/Assets" ] || cp -r "$here/../../$p/Assets/." Assets/; } && node "$root/AgentScripts/fixes.js" "$here/../../$p/FIXES.md" really) || exit 1; done
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
net="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe"; rm -f "$out/bin/Draw.dll"
"$net" build "$here/Draw.csproj" -nodeReuse:false -maxcpucount:2 -v q -p:Root="$root" -p:Copy="$copy" -p:Out="$out" -p:Mine="$here" -p:Fix="$fix" 2>&1 | grep -E "error" | sort -u | cut -c1-260
[ -f "$out/bin/Draw.dll" ] && "$net" "$out/bin/Draw.dll" "$@"
