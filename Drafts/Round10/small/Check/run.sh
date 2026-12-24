#!/bin/bash
# Builds and runs Run.cs: the real setup on the real rooms, without Unity.
here="$(cd "$(dirname "$0")" && pwd -W)"; out="$(cygpath -m "${TEMP:-/tmp}")/smallrun"
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
net="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe"
"$net" build "$here/Small.csproj" -c Release -nodeReuse:false -v q -p:BaseIntermediateOutputPath="$out/obj/" -p:OutputPath="$out/bin/" 2>&1 | grep -E "error" | sort -u | cut -c1-260 | head -${lines:-30}
[ ${PIPESTATUS[0]} = 0 ] || exit 1
cd "$here/../../../.." && "$net" "$out/bin/Small.dll" "$(cygpath -m "${TEMP:-/tmp}")/smallrooms" "$@"
