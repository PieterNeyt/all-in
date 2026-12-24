#!/bin/bash
# The words for every error, and what an evening costs. No account needed: bash Drafts/Round12/online/Check/run.sh
here="$(cd "$(dirname "$0")" && pwd -W)"; out="$(cygpath -m "${TEMP:-/tmp}")/round12/online"
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
net="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe"
"$net" build "$here/Words.csproj" -nodeReuse:false -v q -p:Out="$out" -p:Cache="$here/../../../../Library/PackageCache" 2>&1 | grep error | sort -u
"$net" "$out/bin/Words.dll"
