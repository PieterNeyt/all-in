#!/bin/bash
# The roster, the bodies over the line and the reach of all four, outside Unity: bash Drafts/Round11/net/Check/sim.sh
here="$(cd "$(dirname "$0")" && pwd -W)"; root="$(cd "$here/../../../.." && pwd -W)"; out="$(cygpath -m "${TEMP:-/tmp}")/netsim"; mkdir -p "$out/fixed/Assets"
cp -r "$root/Assets/Scripts" "$out/fixed/Assets/"; (cd "$out/fixed" && node "$root/AgentScripts/fixes.js" "$here/../FIXES.md" really) || exit 1
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
dotnet="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe"
"$dotnet" build "$here/Sim/Sim.csproj" -c Release -v q -nodeReuse:false -p:Fixed="$out/fixed" -p:BaseIntermediateOutputPath="$out/obj/" -p:OutputPath="$out/bin/" 2>&1 | grep -E "error" | sort -u | cut -c1-260
"$dotnet" "$out/bin/Sim.dll"
