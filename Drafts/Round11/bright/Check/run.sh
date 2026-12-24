#!/bin/bash
# Outside Unity: run.sh <class of the room> <tag:gain:r,g,b:lamps:left> ...; FAST=1 without building.
here="$(cd "$(dirname "$0")" && pwd -W)"; merged="$(cd "$here/../../../.." && pwd -W)"; out="$(cygpath -m "${TEMP:-/tmp}")/bright"; copy="$out/copy"
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
net="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe"; mkdir -p "$out"
if [ -z "$FAST" ]; then
  rm -rf "$copy"; mkdir -p "$copy/Assets"; cp -r "$merged/Assets/Editor" "$merged/Assets/Scripts" "$copy/Assets/"; cp "$here/../../Contract/Assets/Scripts/Night/HidePlace.cs" "$copy/Assets/Scripts/Night/"
  "$net" build "$here/Tool.csproj" -nodeReuse:false -v q -p:Copy="$copy" -p:Out="$out" -p:After=1 2>&1 | grep -E "error" | sort -u | cut -c1-260 | head -20
fi
[ -z "$1" ] && exit
room="$1"; shift; "$net" "$out/bin/Tool.dll" "$room" "$here/../Pictures" "$@"
