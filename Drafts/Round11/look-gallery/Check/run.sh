#!/bin/bash
# Outside Unity: run.sh before|after|both Gallery|DiningHall <folder> <name:eye:target[:fov]> ... FAST=1 does not build again.
here="$(cd "$(dirname "$0")" && pwd -W)"; out="$(cygpath -m "${TEMP:-/tmp}")/lookgallery"; kind="$1"; shift
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1; net="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe"
if [ -z "$FAST" ]; then bash "$here/prep.sh" $kind || exit 1
  "$net" build "$here/Tool.csproj" -nodeReuse:false -v q -p:Copy="$out/$kind" -p:Out="$out/bin$kind" -p:After=1 2>&1 | grep -E " error " | sort -u | cut -c1-260 | head -20; fi
[ -z "$1" ] || "$net" "$out/bin$kind/bin/Tool.dll" "$@"
