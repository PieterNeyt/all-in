#!/bin/bash
here="$(cd "$(dirname "$0")" && pwd -W)"
out="$(cygpath -m "${TEMP:-/tmp}")/bitshow"
mkdir -p "$out"
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
dotnet="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe"
(grep "^public enum NpcAct" "$here/../Assets/Scripts/NpcMind.cs") > "$out/Acts.cs"
"$dotnet" build "$here/Show.csproj" -c Release -v q -p:Out="$out" -p:BaseIntermediateOutputPath="$out/obj/" -p:OutputPath="$out/bin/" 2>&1 | grep -E "error" | sort -u
"$dotnet" "$out/bin/Show.dll" "$@"
