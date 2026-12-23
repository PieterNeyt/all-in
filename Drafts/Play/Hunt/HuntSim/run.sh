#!/bin/bash
# Compiles and plays with the .NET of the Unity editor. Everything it builds goes to the temp folder.
# First the number of rounds, then any value of HuntRules: run.sh 400 Hurry=2.5 HourLength=70
here="$(cd "$(dirname "$0")" && pwd -W)"
out="$(cygpath -m "${TEMP:-/tmp}")/huntsim"
rules="$here/../HuntRules.cs"
[ -f "$rules" ] || rules="$here/../../../../Assets/Scripts/Hunt/HuntRules.cs"
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
dotnet="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe"
"$dotnet" build "$here/HuntSim.csproj" -c Release -v q -p:Rules="$rules" -p:BaseIntermediateOutputPath="$out/obj/" -p:OutputPath="$out/bin/" 2>&1 | grep -E "error|warn" | sort -u
"$dotnet" "$out/bin/HuntSim.dll" "$@"
