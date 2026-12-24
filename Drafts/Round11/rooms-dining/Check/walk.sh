#!/bin/bash
# House.Ground on the solids of the new dining hall: first run.sh DiningHall check
here="$(cd "$(dirname "$0")" && pwd -W)"; out="$(cygpath -m "${TEMP:-/tmp}")/rooms-dining"; round="$here/../.."
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
net="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe"
"$net" build "$round/castle/Check/Walk/Walk.csproj" -nodeReuse:false -v q -p:Out="$out/walk" -p:Mine="$round/castle/Assets/Scripts/Night" 2>&1 | grep error | sort -u
"$net" "$out/walk/bin/Walk.dll" "$here/../Pictures/boxes.txt"
