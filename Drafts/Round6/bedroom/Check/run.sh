#!/bin/bash
# Makes the bedroom without the editor, walks the ways of the story through it and draws pictures: run.sh [folder] [part of a name]
here="$(cd "$(dirname "$0")" && pwd -W)"
out="$(cygpath -m "${TEMP:-/tmp}")/bedroomsim"
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
net="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe"
node "$here/make.mjs" "$out/src" || exit 1
"$net" build "$here/Look.csproj" -c Release -v q -p:Patched="$out/src/Bedroom.cs" -p:BaseIntermediateOutputPath="$out/obj/" -p:OutputPath="$out/bin/" 2>&1 | grep -E "error|warn" | sort -u | head -40
"$net" "$out/bin/Look.dll" "$@"
