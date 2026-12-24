#!/bin/bash
# Poses of everybody in the trailer, by the real Gait, DemonGait and TrailerActor outside Unity: poses.sh <in.json> <out.json>. stage.mjs asks for it.
here="$(cd "$(dirname "$0")" && pwd -W)"; root="$(cd "$here/../../../.." && pwd -W)"; out="$(cygpath -m "${TEMP:-/tmp}")/trailer-poses"
export HOTEL_ROOT="$root"
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
net="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe"; scripts="${SCRIPTS:-$root/Assets/Scripts}"
# Built again only when something changed, so that more shots can ask at once.
if [ ! -f "$out/bin/Poses.dll" ] || [ -n "$(find "$here" "$here/../Assets/Editor/Trailer" "$scripts/Gait.cs" "$scripts/Walker.cs" "$scripts/Night/DragPose.cs" "$scripts/Night/DemonGait.cs" "$scripts/Night/DemonMoves.cs" -newer "$out/bin/Poses.dll" -type f)" ]; then
rm -f "$out/bin/Poses.dll"
"$net" build "$here/Poses.csproj" -nodeReuse:false -v q -p:Out="$out" -p:Mine="$here" -p:Trailer="$here/../Assets/Editor/Trailer" -p:Scripts="$scripts" 2>&1 | grep -E "error" | sort -u | cut -c1-260 >&2
touch "$out/bin/Poses.dll"
fi
"$net" "$out/bin/Poses.dll" "$1" "$2"
