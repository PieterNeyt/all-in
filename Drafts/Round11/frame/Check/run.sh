#!/bin/bash
# bash run.sh [folder with Assets, default Merged]
here="$(cd "$(dirname "$0")" && pwd -W)"; out="$(cygpath -m "${TEMP:-/tmp}")/round11-frame"
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
dotnet="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe"
"$dotnet" build "$here/Bench.csproj" -v q -nodeReuse:false "-p:Out=$out" "-p:From=${1:-$here/../../Merged}" 2>&1 | grep -E "error" | sort -u
"$dotnet" "$(find "$out/bin" -name Bench.dll | head -1)"
