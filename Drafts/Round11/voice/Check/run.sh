#!/bin/bash
# Without a folder it tries the game as it is in Merged. With one: bash run.sh <folder that has Assets> [short]
here="$(cd "$(dirname "$0")" && pwd -W)"; from="$(cygpath -m "${1:-$here/../../Merged}")"
out="$(cygpath -m "${TEMP:-/tmp}")/voicecheck"
net="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe"
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
"$net" build "$here/Check.csproj" -t:Rebuild -c Release -v q -nodeReuse:false -p:From="$from" -p:BaseIntermediateOutputPath="$out/obj/" -p:OutputPath="$out/bin/" 2>&1 | grep -E "error" | sort -u
"$net" "$out/bin/Check.dll" "$here/wav" $2
