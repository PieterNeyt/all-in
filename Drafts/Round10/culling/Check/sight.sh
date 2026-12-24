#!/bin/bash
# Runs a program of the folder Sight: bash sight.sh Hidden.cs <folder with the read scenes>
here="$(cd "$(dirname "$0")" && pwd -W)"; out="$(cygpath -m "${TEMP:-/tmp}")/cullcheck"; dotnet="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe"
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
main="$1"; shift
"$dotnet" run -c Release --project "$here/Sight/Sight.csproj" -p:Main="$main" -p:Start="${main%.cs}" -p:Out="$out" -p:Unity="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/Managed/UnityEngine" -- "$@" 2>&1 | grep -v MSB3539
