#!/bin/bash
# The last cubicle without Unity. Run: bash Check/cubicle.sh
here="$(cd "$(dirname "$0")" && pwd -W)"; out="$(cygpath -m "${TEMP:-/tmp}")/polishcheck/cubicle"
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
net="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe"
"$net" build "$here/Cubicle/Cubicle.csproj" -nodeReuse:false -c Release -v q -p:BaseIntermediateOutputPath="$out/obj/" -p:OutputPath="$out/bin/" 2>&1 | grep error | sort -u | head
"$net" "$out/bin/Cubicle.dll"
