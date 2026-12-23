#!/bin/bash
# Makes rooms without the editor. old=1 takes the files of Assets as they are. Then: [flat] [folder/] [room ...]
here="$(cd "$(dirname "$0")" && pwd -W)"
out="$(cygpath -m "${TEMP:-/tmp}")/doorways"
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
net="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe"
"$net" build "$here/Look.csproj" -c Release -v q -p:BaseIntermediateOutputPath="$out/obj/" -p:OutputPath="$out/bin/" 2>&1 | grep -E "error" | sort -u | head -20 | grep . && exit 1
"$net" "$out/bin/Look.dll" "$@"
