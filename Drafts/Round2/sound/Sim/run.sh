#!/bin/bash
# Compiles and runs with the .NET of the Unity editor. Everything it builds and makes goes to the temp folder.
here="$(cd "$(dirname "$0")" && pwd -W)"
out="$(cygpath -m "${TEMP:-/tmp}")/soundsim"
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
net="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe"
"$net" build "$here/SoundSim.csproj" -c Release -v q -p:BaseIntermediateOutputPath="$out/obj/" -p:OutputPath="$out/bin/" 2>&1 | grep -E "error|warn" | sort -u
mkdir -p "$out/made" && cd "$out/made" && "$net" "$out/bin/SoundSim.dll" "$here/../../../../Assets" "$@"
