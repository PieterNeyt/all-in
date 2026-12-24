#!/bin/bash
# The knots, and the first look in night 1: bash Check/sim.sh <HunterRules.cs with ../FIXES.md in it> [nights]
here="$(cd "$(dirname "$0")" && pwd -W)"; mind="$here/../../mind/Check"; out="$(cygpath -m "${TEMP:-/tmp}")/tiedsim"; mkdir -p "$out/src"
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
cp "$mind/Sim/"*.cs "$mind/Sim/Sim.csproj" "$here/Tied.cs" "$here/../Assets/Scripts/Night/KnotRules.cs" "$out/src/"
# Watched: called every step of a night, for what only this part counts.
sed -i -e 's/^        Hunter.Begin(Prey());/        Hunter.MayShow = Shows; Hunter.Begin(Prey());/' -e 's/^    public readonly World World;/    public static bool Shows; public System.Action Watched = () => { };\n&/' -e 's/^            Watch();/            Watch(); Watched();/' -e 's/static void Main/static void Old/' "$out/src/Program.cs"
sed "s/int shownTo = -1;/&  public int ShownTo => shownTo;/" "$1" > "$out/HunterRules.cs"
"C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe" build "$out/src/Sim.csproj" -c Release -v q -nodeReuse:false -p:Root="$here/../../../.." -p:Rules="$out/HunterRules.cs" -p:BaseIntermediateOutputPath="$out/obj/" -p:OutputPath="$out/bin/" 2>&1 | grep -E "error" | sort -u | cut -c1-260
"C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe" "$out/bin/Sim.dll" "$mind/rooms.txt" "${2:-1000}"
