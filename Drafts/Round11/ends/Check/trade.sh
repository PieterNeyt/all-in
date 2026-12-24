#!/bin/bash
# Four people buy, sell and quit at any moment, over the rules that check.sh put together: trade.sh
here="$(cd "$(dirname "$0")" && pwd -W)"; all="$(cygpath -m "${TEMP:-/tmp}")/round11/ends"; out="$all/trade"
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
net="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe"
"$net" build "$here/Trade.csproj" -nodeReuse:false -v q -p:Out="$out" -p:Copy="$all/none/copy" 2>&1 | grep error | sort -u
"$net" "$out/bin/Trade.dll"
