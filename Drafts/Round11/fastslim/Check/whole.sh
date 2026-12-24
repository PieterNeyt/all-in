#!/bin/bash
# whole.sh old|new [part of a name ...]: makes all models outside Unity as the game is now, or with this folder on top, and compares every mesh when both are there. FAST=1 does not copy the game again.
here="$(cd "$(dirname "$0")" && pwd -W)"; out="$(cygpath -m "${TEMP:-/tmp}")/fastslim"; root="$(cd "$here/../../../.." && pwd -W)"; copy="$out/whole$1"
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1; net="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe"
rm -rf "$copy"; mkdir -p "$copy"; cp -r "$out/copy/Assets" "$copy/"; cp "$out/OldSlim.cs" "$copy/Assets/Editor/Models/Slim.cs"
[ "$1" = new ] && cp -r "$here/../Assets/." "$copy/Assets/"
"$net" build "$here/Whole.csproj" -nodeReuse:false -maxcpucount:4 -v q -p:Copy="$copy" -p:Out="$out/bin$1" 2>&1 | grep error | sort -u | cut -c1-240 | head -30
kind="$1"; shift; "$net" "$out/bin$kind/bin/Whole.dll" "$out/$kind.txt" "$@"
