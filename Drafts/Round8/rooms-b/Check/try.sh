#!/bin/bash
# Rules, reach and pictures without the Editor, on the copy that check.sh made: bash Check/check.sh; bash Check/try.sh <folder for pictures | rules>
here="$(cd "$(dirname "$0")" && pwd -W)"; look="$here/../../../Round7/cellarlook/Check"
temp="$(cygpath -m "${TEMP:-/tmp}")"; out="$temp/roomsbtry"; mkdir -p "$out"
sed -e 's/^static class Look/static partial class Look/' -e 's/static void Main(/static void Cellars(/' "$look/Look.cs" > "$out/Look.cs"
# Without the part that needs Unity.
sed -e '/In the space of the root/,/public RoomRays(List/{/public RoomRays(List/!d}' "$temp/roomsbcheck/copy/Assets/Editor/Models/RoomRays.cs" > "$out/RoomRays.cs"
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
net="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe"
"$net" build "$here/Try.csproj" -c Release -v q -p:Copy="$temp/roomsbcheck/copy" -p:Out="$out" -p:BaseIntermediateOutputPath="$out/obj/" -p:OutputPath="$out/bin/" 2>&1 | grep -E "error" | sort -u | head -20
[ ${PIPESTATUS[0]} = 0 ] || exit 1
"$net" "$out/bin/Try.dll" "$@"
