#!/bin/bash
# Outside Unity: run.sh Chairs <pictures and checks of Tool.cs> ... ; on top of the files of rooms-a.
here="$(cd "$(dirname "$0")" && pwd -W)"; root="$(cd "$here/../../../.." && pwd -W)"; out="$(cygpath -m "${TEMP:-/tmp}")/rooms-chairs"; copy="$out/copy"
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
net="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe"; mkdir -p "$out"
if [ -z "$FAST" ]; then
  mkdir -p "$copy/Assets/Editor" "$copy/Assets/Scripts"
  cp -r "$here/../../Base/Assets/Editor/Models" "$copy/Assets/Editor/"; cp "$here/../../Base/Assets/Editor/"*.cs "$copy/Assets/Editor/"; cp "$here/../../Base/Assets/Scripts/"*.cs "$copy/Assets/Scripts/"
  cp -r "$here/../../Contract/Assets/." "$copy/Assets/"
  (cd "$copy" && node "$root/AgentScripts/fixes.js" "$here/../../rooms-a/FIXES.md" really) || exit 1
  cp "$here/../../loot/Assets/Scripts/Night/"{Goods,Stash}.cs "$copy/Assets/Scripts/Night/"; cp -r "$here/../../rooms-a/Assets/." "$here/../Assets/." "$copy/Assets/"
  cp "$here/Edited/ChairRoom.cs" "$copy/Assets/Editor/Models/"
  "$net" build "$here/Tool.csproj" -nodeReuse:false -v q -p:Copy="$copy" -p:Out="$out" -p:After=1 2>&1 | grep -E "error" | sort -u | cut -c1-260 | head -${ERR:-20}
  [ "${PIPESTATUS[0]}" = 0 ] || exit 1
fi
room="$1"; shift; "$net" "$out/bin/Tool.dll" "$room" "$here/Pictures" "$@"
