#!/bin/bash
# Draws the moments of the scare without Unity: bash Drafts/Round8/scare/Sim/run.sh <folder> <what ...>
here="$(cd "$(dirname "$0")" && pwd -W)"; out="$(cygpath -m "${TEMP:-/tmp}")/scaresim"
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
net="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe"
"$net" build "$here/Sim.csproj" -c Release -v q -p:BaseIntermediateOutputPath="$out/obj/" -p:OutputPath="$out/bin/" 2>&1 | grep -E "error" | sort -u | head -20
"$net" "$out/bin/Sim.dll" "$@"
