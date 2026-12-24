#!/bin/bash
# Makes the three new sounds outside Unity in $TEMP/round11/mixcheck/new, to measure and listen to: bash Drafts/Round11/mix/Check/Make/run.sh (after check.sh mixer ... mix)
here="$(cd "$(dirname "$0")" && pwd -W)"; root="$(cd "$here/../../../../.." && pwd -W)"; temp="$(cygpath -m "$TEMP")/round11"; copy="$temp/mixer/copy/Assets"; code="$temp/mixcheck/make"
rm -rf "$code/src"; mkdir -p "$code/src" "$temp/mixcheck/new/Assets/Sounds"; cp "$here/Make.cs" "$copy"/Editor/Sounds/{SoundKit,Track,Instruments,DemonSound,NightSound,LootSound,TortureSound,ThingSound,Music,Score}.cs "$code/src/"; cp "$here/Make.csproj" "$code/"
cp "$copy/Scripts/Walk.cs" "$copy/Scripts/Plan.cs" "$copy/Scripts/Manner.cs" "$code/src/" ; cat "$root/Drafts/Round2/sound/Sim/FakeEditor.cs" | sed 's/^public static class Lines/[AttributeUsage(AttributeTargets.Method)] public class MenuItem : Attribute { public MenuItem(string name) { } }\n&/' > "$code/src/FakeEditor.cs"
export DOTNET_CLI_HOME="$temp/mixcheck/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1; net="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe"
"$net" build "$code/Make.csproj" -nodeReuse:false -v q -c Release -p:Code="$code/src" -o "$code/bin" | grep error | sort -u | cut -c1-220
cd "$temp/mixcheck/new" && "$net" "$code/bin/Make.dll"
