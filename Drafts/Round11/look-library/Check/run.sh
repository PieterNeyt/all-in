#!/bin/bash
# Outside Unity: run.sh before|after|both <room class> <tag:gain:r,g,b:lamps:left> <view:eye:target> ... ; both = with light-rooms under it. FAST=1 without building.
here="$(cd "$(dirname "$0")" && pwd -W)"; r="$(cd "$here/../.." && pwd -W)"; root="$(cd "$r/../.." && pwd -W)"; kind="$1"; out="$(cygpath -m "${TEMP:-/tmp}")/looklib/$kind"; copy="$out/copy"
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1; net="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe"
if [ -z "$FAST" ]; then
  rm -rf "$copy"; mkdir -p "$copy/Assets"; cp -r "$r/Merged/Assets/Editor" "$r/Merged/Assets/Scripts" "$copy/Assets/"; cp "$r/Contract/Assets/Scripts/Night/HidePlace.cs" "$copy/Assets/Scripts/Night/"
  parts=""; [ $kind = after ] && parts="look-library"; [ $kind = both ] && parts="light-rooms look-library"; [ $kind = turned ] && parts="look-library light-rooms"
  for p in $parts; do (cd "$copy" && node "$root/AgentScripts/fixes.js" "$r/$p/FIXES.md" really) || exit 1; cp -r "$r/$p/Assets/." "$copy/Assets/"; done
  "$net" build "$here/Tool.csproj" -nodeReuse:false -v q -p:Copy="$copy" -p:Out="$out" -p:After=1 2>&1 | grep error | sort -u | cut -c1-260 | head -20
fi
[ -z "$2" ] && exit
room="$2"; shift 2; "$net" "$out/bin/Tool.dll" "$room" "$here/../Pictures/$kind" "$@"
