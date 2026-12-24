#!/bin/bash
# Outside Unity: run.sh before|after <Arched|Gallery|Chairs> <pictures and checks of Tool.cs> ... ; before is the game as it is, after with the blocks of this folder.
here="$(cd "$(dirname "$0")" && pwd -W)"; root="$(cd "$here/../../../.." && pwd -W)"; out="$(cygpath -m "${TEMP:-/tmp}")/rooms-a/$1"; copy="$out/copy"
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
net="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe"; mkdir -p "$out"
if [ -z "$FAST" ]; then
  rm -rf "$copy"; mkdir -p "$copy/Assets/Editor" "$copy/Assets/Scripts"
  cp -r "$here/../../Base/Assets/Editor/Models" "$copy/Assets/Editor/"; cp "$here/../../Base/Assets/Editor/"*.cs "$copy/Assets/Editor/"; cp "$here/../../Base/Assets/Scripts/"*.cs "$copy/Assets/Scripts/"
  if [ "$1" = after ]; then
    cp -r "$here/../../Contract/Assets/." "$copy/Assets/"
    [ -f "$here/../FIXES.md" ] && { (cd "$copy" && node "$root/AgentScripts/fixes.js" "$here/../FIXES.md" really) || exit 1; }
    cp "$here/../../loot/Assets/Scripts/Night/"{Goods,Stash}.cs "$copy/Assets/Scripts/Night/"; cp -r "$here/../Assets/." "$copy/Assets/"; more="-p:After=1"
  fi
  rm -f "$out/bin/Tool.dll"
  "$net" build "$here/Tool.csproj" -nodeReuse:false -v q -p:Copy="$copy" -p:Out="$out" $more 2>&1 | grep -E "error" | sort -u | cut -c1-260 | head -${ERR:-20}
fi
room="$2"; shift 2; "$net" "$out/bin/Tool.dll" "$room" "$here/Pictures" "$@"
