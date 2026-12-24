#!/bin/bash
# What a line with delay, jitter and loss does to a friend, the demon and a key that is held: bash Drafts/Round11/lag/Check/line.sh
here="$(cd "$(dirname "$0")" && pwd -W)"; out="$(cygpath -m "${TEMP:-/tmp}")/round11/lagline"; mkdir -p "$out"
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
dotnet="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe"; rm -f "$out/bin/Line.dll"
"$dotnet" build "$here/Line/Line.csproj" -c Release -v q -nodeReuse:false -p:BaseIntermediateOutputPath="$out/obj/" -p:OutputPath="$out/bin/" 2>&1 | grep -E "error" | sort -u | cut -c1-260
[ -f "$out/bin/Line.dll" ] && "$dotnet" "$out/bin/Line.dll" "$@"
