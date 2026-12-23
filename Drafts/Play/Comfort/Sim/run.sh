#!/bin/bash
# Compiles and runs the tests with the .NET of the Unity editor. Everything it builds goes to the temp folder.
# INK: the Ink.cs with Comfort.patch in it. With "page.html font.ttf" behind it, it also draws the pages.
here="$(cd "$(dirname "$0")" && pwd -W)"
out="$(cygpath -m "${TEMP:-/tmp}")/comfortsim"
ink="${INK:-$here/../../../../Assets/Scripts/Ink.cs}"
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
"C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe" build "$here/ComfortSim.csproj" -v q -p:Ink="$ink" -p:BaseIntermediateOutputPath="$out/obj/" -p:OutputPath="$out/bin/" 2>&1 | grep -E "error|warn" | sort -u
"C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe" "$out/bin/ComfortSim.dll" "$@"
