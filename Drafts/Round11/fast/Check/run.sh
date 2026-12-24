#!/bin/bash
# Counts the work of Clay for each pixel: bash run.sh [folder with Assets, default Merged] [where the listings go]
here="$(cd "$(dirname "$0")" && pwd -W)"; root="$(cd "$here/../../../.." && pwd -W)"; out="$(cygpath -m "${TEMP:-/tmp}")/round11-count"
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
dotnet="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe"
"$dotnet" build "$here/Count.csproj" -v q -nodeReuse:false "-p:Out=$out" 2>&1 | grep -E "error" | sort -u
"$dotnet" "$(find "$out/bin" -name Count.dll | head -1)" "$root" "${1:-$root/Drafts/Round11/Merged}" $2
