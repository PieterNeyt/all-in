#!/bin/bash
# The rules of the night, played thousands of times outside Unity: bash Drafts/Round11/night/Check/Sim/run.sh
cd "$(dirname "$0")"; out="$(cygpath -m "${TEMP:-/tmp}")/round11/night-sim"; mkdir -p "$out"
# The state exactly as it stands in Night.cs.
{ echo "using System;"; sed -n '/^public enum NightPhase/,/^public enum NightWhat/p' ../../Assets/Scripts/Night/Night.cs | grep -v NightWhat; echo "public static class Night { public const float Length = $(sed -n 's/.*const float Length = \(.*\);/\1/p' ../../Assets/Scripts/Night/Night.cs); }"; } > "$out/State.cs"
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
"C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe" run --project Sim.csproj -p:Out="$out"
