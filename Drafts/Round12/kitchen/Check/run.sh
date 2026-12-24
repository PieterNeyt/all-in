#!/bin/bash
# Outside Unity: run.sh <settings of bright/Check, or name:x,y,z:x,y,z[:fov[:bright]], count, check> ...; FAST=1 without building; WALK=1 also his ways.
here="$(cd "$(dirname "$0")" && pwd -W)"; round="$(cd "$here/../../../Round11" && pwd -W)"; out="$(cygpath -m "${TEMP:-/tmp}")/round12-kitchen"; copy="$out/copy"
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
net="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe"; mkdir -p "$out"
if [ -z "$FAST" ]; then
  rm -rf "$copy"; mkdir -p "$copy/Assets"; cp -r "$round/Merged/Assets/Editor" "$round/Merged/Assets/Scripts" "$here/../Assets/." "$copy/Assets/"; cp "$round/Contract/Assets/Scripts/Night/HidePlace.cs" "$copy/Assets/Scripts/Night/"
  (cd "$copy" && node "$round/../../AgentScripts/fixes.js" "$here/../FIXES.md" really) || exit 1
  "$net" build "$here/Tool.csproj" -nodeReuse:false -v q -p:Copy="$copy" -p:Out="$out" -p:After=1 2>&1 | grep -E "error" | sort -u | cut -c1-260 | head -30
  [ "${PIPESTATUS[0]}" = 0 ] || exit 1
fi
"$net" "$out/bin/Tool.dll" GreatKitchen "$here/../Pictures" "$@"
[ -z "$WALK" ] && exit
"$net" build "$here/Walk/Walk.csproj" -nodeReuse:false -v q -p:Out="$out/walk" -p:Mine="$round/castle/Assets/Scripts/Night" 2>&1 | grep error | sort -u
"$net" "$out/walk/bin/Walk.dll" "$out/solids Great kitchen.txt"
"$net" build "$here/Ring/Ring.csproj" -nodeReuse:false -v q -p:Out="$out/ring" -p:Copy="$copy" 2>&1 | grep error | sort -u
"$net" "$out/ring/bin/Ring.dll"
