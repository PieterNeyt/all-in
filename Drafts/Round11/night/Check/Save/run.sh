#!/bin/bash
# Keeping and going on with the real rules of loot, outside Unity: bash Drafts/Round11/night/Check/Save/run.sh
cd "$(dirname "$0")"; out="$(cygpath -m "${TEMP:-/tmp}")/round11/night-save"; mkdir -p "$out"; night=../../Assets/Scripts/Night/Night.cs
{ echo "using System;"; sed -n '/^public enum NightPhase/,/^public enum NightWhat/p' $night | grep -v NightWhat; echo "public class Night { public static readonly Night Now = new(); public int Bedroom = NightRing.Bedroom; public const float Length = $(sed -n 's/.*const float Length = \(.*\);/\1/p' $night); }"; } > "$out/State.cs"
{ echo "using UnityEngine; public class Keeper { const float Around = 0.25f; public BagsState State;"; sed -n '/public string Keep()/,/^    }/p' ../../../loot/Assets/Scripts/Night/Bags.cs; echo "}"; } > "$out/Keep.cs"
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
"C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe" run --project Save.csproj -p:Out="$out"
