#!/bin/bash
# All pages of How to play as one picture, without Unity: draw.sh <picture.png>
here="$(cd "$(dirname "$0")" && pwd -W)"; out="$(cygpath -m "${TEMP:-/tmp}")/round11/night-pages"; mkdir -p "$out"; rm -f "$out/bin/Pages.dll"
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1 DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=1
net="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe"
"$net" build "$here/Pages.csproj" -nodeReuse:false -v q -p:Out="$out" 2>&1 | grep error | sort -u | cut -c1-260
"$net" "$out/bin/Pages.dll" "$out/pages.txt" && node "$here/draw.mjs" "$out/pages.txt" "$1"
