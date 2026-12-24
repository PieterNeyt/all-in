#!/bin/bash
# Outside Unity: run.sh before|after Hall|Bedroom <name:eye:target[:fov]> ...  After puts ../FIXES.md and ../Assets on top of Merged. FAST=1 does not build again.
here="$(cd "$(dirname "$0")" && pwd -W)"; r="$(cd "$here/../.." && pwd -W)"; root="$(cd "$r/../.." && pwd -W)"; kind="$1"; out="$(cygpath -m "${TEMP:-/tmp}")/lookhall/$kind"; copy="$out/copy"
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1; net="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe"
if [ -z "$FAST" ]; then
  rm -rf "$copy"; mkdir -p "$copy/Assets"; cp -r "$r/Merged/Assets/Editor" "$r/Merged/Assets/Scripts" "$copy/Assets/"
  if [ "$kind" = after ]; then (cd "$copy" && node "$root/AgentScripts/fixes.js" "$here/../FIXES.md" really) || exit 1; [ -d "$here/../Assets" ] && cp -r "$here/../Assets/." "$copy/Assets/"; fi
  cp "$r/Contract/Assets/Scripts/Night/HidePlace.cs" "$copy/Assets/Scripts/Night/"
  sed -e '/using UnityEngine.Rendering.Universal/d' -e '/^        SizeShadows(parent);/d' -e '/\/\/ Two spots of 1024/,/^    }/d' "$copy/Assets/Editor/HallPlaces.cs" > "$copy/HallPlaces.cs"
  "$net" build "$here/Look.csproj" -nodeReuse:false -v q -p:Copy="$copy" -p:Out="$out" $([ "$kind" = after ] && echo -p:DefineConstants=AFTER) 2>&1 | grep error | sort -u | cut -c1-260 | head -20
fi
shift; [ -n "$1" ] && "$net" "$out/bin/Look.dll" "$1" "$here/../Pictures/$kind" "${@:2}"
