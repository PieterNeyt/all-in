#!/bin/bash
# The order of the ring, where rooms stand and what is seen of them, over all nights there can be. Takes about a minute.
here="$(cd "$(dirname "$0")" && pwd -W)"; out="$(cygpath -m "${TEMP:-/tmp}")/round11/castle"
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
net="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe"
"$net" build "$here/Rules/Rules.csproj" -nodeReuse:false -v q -p:Out="$out/rules" -p:Mine="$here/../Assets/Scripts/Night" 2>&1 | grep error | sort -u
"$net" "$out/rules/bin/Rules.dll"
