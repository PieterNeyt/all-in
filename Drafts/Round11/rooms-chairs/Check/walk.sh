#!/bin/bash
# House.Ground on the solids of this room, after run.sh Chairs check: his ways from door to door and to every hiding place.
here="$(cd "$(dirname "$0")" && pwd -W)"; out="$(cygpath -m "${TEMP:-/tmp}")/rooms-chairs"
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
net="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe"
"$net" build "$here/Walk/Walk.csproj" -nodeReuse:false -v q -p:Out="$out/walk" -p:Mine="$here/../../castle/Assets/Scripts/Night" 2>&1 | grep error | sort -u
"$net" "$out/walk/bin/Walk.dll" "$out/solids Chair room.txt"
