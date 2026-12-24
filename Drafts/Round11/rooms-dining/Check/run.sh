#!/bin/bash
# Outside Unity, after rooms-a of which this is a copy: run.sh DiningHall count check "name:x,y,z:x,y,z" ...; FAST=1 without building.
here="$(cd "$(dirname "$0")" && pwd -W)"; round="$(cd "$here/../.." && pwd -W)"; root="$(cd "$round/../.." && pwd -W)"; out="$(cygpath -m "${TEMP:-/tmp}")/rooms-dining"; copy="$out/copy"
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
net="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe"; mkdir -p "$out"
if [ -z "$FAST" ]; then
  node "$here/blocks.js" || exit 1
  rm -rf "$copy"; mkdir -p "$copy/Assets/Editor" "$copy/Assets/Scripts"
  cp -r "$round/Base/Assets/Editor/"{Models,Sounds} "$copy/Assets/Editor/"; cp "$round/Base/Assets/Editor/"*.cs "$copy/Assets/Editor/"; cp "$round/Base/Assets/Scripts/"*.cs "$copy/Assets/Scripts/"; cp -r "$round/Contract/Assets/." "$copy/Assets/"
  cp "$round/loot/Assets/Scripts/Night/"{Goods,Stash}.cs "$copy/Assets/Scripts/Night/"
  cp "$round/castle/Assets/Editor/NightSetup.cs" "$copy/Assets/Editor/"
  for part in rooms-a rooms-dining; do cp -r "$round/$part/Assets/." "$copy/Assets/"; (cd "$copy" && node "$root/AgentScripts/fixes.js" "$round/$part/FIXES.md" really) || exit 1; done
  rm -f "$out/bin/Tool.dll"
  "$net" build "$here/Tool.csproj" -nodeReuse:false -v q -p:Copy="$copy" -p:Out="$out" -p:After=1 2>&1 | grep -E "error" | sort -u | cut -c1-260 | head -20
fi
room="$1"; shift; "$net" "$out/bin/Tool.dll" "$room" "$here/../Pictures" "$@"
