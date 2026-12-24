#!/bin/bash
# Outside Unity: run.sh before|after <folder> "<plan name>" count|list|view:eye:target[:fov] ... Before first, then the pictures of after have both and the difference. FAST=1 does not build again.
here="$(cd "$(dirname "$0")" && pwd -W)"; out="$(cygpath -m "${TEMP:-/tmp}")/lightrooms"; kind="$1"; bin="$out/bin$kind"
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1; net="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe"
if [ -z "$FAST" ]; then
  [ "$kind" = after ] && { bash "$here/prep.sh" after || exit 1; }
  rm -f "$bin/bin/Rooms.dll"; "$net" build "$here/Rooms.csproj" -nodeReuse:false -maxcpucount:4 -v q -p:Copy="$out/$kind" -p:Out="$bin" 2>&1 | grep error | sort -u | cut -c1-260 | head -20
fi
shift; mkdir -p "$1"; [ "$kind" = before ] && export BEFORE=1; [ -n "$2" ] && "$net" "$bin/bin/Rooms.dll" "$@"
