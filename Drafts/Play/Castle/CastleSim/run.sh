#!/bin/bash
# Compiles and plays with the .NET of the Unity editor. Everything it builds goes to the temp folder. The number of evenings: run.sh 2000
here="$(cd "$(dirname "$0")" && pwd -W)"
out="$(cygpath -m "${TEMP:-/tmp}")/castlesim"
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
dotnet="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe"
"$dotnet" build "$here/CastleSim.csproj" -c Release -v q -p:Rules="$here/../CastleRules.cs" -p:Ring="$here/../../Ring.cs" -p:BaseIntermediateOutputPath="$out/obj/" -p:OutputPath="$out/bin/" 2>&1 | grep -E "error|warn" | sort -u
"$dotnet" "$out/bin/CastleSim.dll" "$@"
