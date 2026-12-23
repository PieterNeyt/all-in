#!/bin/bash
# The cellar, the tunnels, the kitchen and the comfort room without the editor, lit like the game: [old=1] run.sh <folder/> [part of a name ...]
here="$(cd "$(dirname "$0")" && pwd -W)"
out="$(cygpath -m "${TEMP:-/tmp}")/diningdoor${old:+old}"
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
net="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe"
node "$here/apply.mjs" "$out/src" ${old:+old} || exit 1
"$net" build "$here/Look.csproj" -c Release -v q -p:Src="$out/src" ${old:+-p:Old=1} -p:BaseIntermediateOutputPath="$out/obj/" -p:OutputPath="$out/bin/" 2>&1 | grep -E "error" | sort -u | head -40
[ ${PIPESTATUS[0]} = 0 ] || exit 1
"$net" "$out/bin/Look.dll" "$@"
