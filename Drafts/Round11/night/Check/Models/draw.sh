#!/bin/bash
# The models of the nights in the real bedroom, without Unity. First check.sh, that makes the copy with my blocks: draw.sh <picture.png>
here="$(cd "$(dirname "$0")" && pwd -W)"; temp="$(cygpath -m "${TEMP:-/tmp}")"; out="$temp/round11/night-models"; mkdir -p "$out/made"
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1 DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=1
net="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe"
rm -f "$out/bin/Make.dll"
"$net" build "$here/Make.csproj" -nodeReuse:false -v q -p:Copy="$temp/round11/night/copy" -p:Out="$out" 2>&1 | grep -E "error" | sort -u | cut -c1-260 | head -20
"$net" "$out/bin/Make.dll" "$out/made" && node "$here/draw.mjs" "$out/made" "$1"
