#!/bin/bash
# House.Ground on the boxes of the hall and the rooms as they are in the project now. Again after rooms-a and rooms-b.
here="$(cd "$(dirname "$0")" && pwd -W)"; root="$(cd "$here/../../../.." && pwd -W)"; out="$(cygpath -m "${TEMP:-/tmp}")/round11/castle"
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
net="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe"
mkdir -p "$out"; node "$here/boxes.mjs" "$root" "$out/boxes.txt"
"$net" build "$here/Walk/Walk.csproj" -nodeReuse:false -v q -p:Out="$out/walk" -p:Mine="$here/../Assets/Scripts/Night" 2>&1 | grep error | sort -u
"$net" "$out/walk/bin/Walk.dll" "$out/boxes.txt"
