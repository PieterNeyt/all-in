#!/bin/bash
# Outside Unity, with the maker and the drawing of Round11/bright: run.sh [check] [above] [tag:x,y,z:x,y,z[:fov[:last]]] ...; FAST=1 without building.
here="$(cd "$(dirname "$0")" && pwd -W)"; round="$(cd "$here/../../../Round11" && pwd -W)"; out="$(cygpath -m "${TEMP:-/tmp}")/crypt"; copy="$out/copy"
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
net="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe"; mkdir -p "$out"
if [ -z "$FAST" ]; then
  rm -rf "$copy"; mkdir -p "$copy/Assets"; cp -r "$round/Merged/Assets/Editor" "$round/Merged/Assets/Scripts" "$copy/Assets/"; cp "$round/Contract/Assets/Scripts/Night/HidePlace.cs" "$copy/Assets/Scripts/Night/"; cp -r "$here/../Assets/." "$copy/Assets/"
  "$net" build "$here/Tool.csproj" -nodeReuse:false -v q -p:Copy="$copy" -p:Out="$out" -p:Bright="$round/bright/Check" 2>&1 | grep -E "error" | sort -u | cut -c1-260 | head -20
fi
[ -z "$1" ] || "$net" "$out/bin/Tool.dll" Crypt "$here/../Pictures" "$@"
