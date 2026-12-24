#!/bin/bash
# Outside Unity: when AutoQuality goes a level down. bash Drafts/Round11/warm/Check/run.sh
here="$(cd "$(dirname "$0")" && pwd -W)"; root="$(cd "$here/../../../.." && pwd -W)"; out="$(cygpath -m "${TEMP:-/tmp}")/round11-warm"
rm -rf "$out/copy"; mkdir -p "$out/copy"; cp -r "$root/Drafts/Round11/Merged2/Assets" "$out/copy/"
(cd "$out/copy" && node "$root/AgentScripts/fixes.js" "$here/../FIXES.md" really)
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
dotnet="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe"
"$dotnet" build "$here/Stuck.csproj" -v q -nodeReuse:false "-p:Out=$out" "-p:From=$out/copy" 2>&1 | grep -E "error" | sort -u
"$dotnet" "$out/bin/net10.0/Stuck.dll" 2>/dev/null || "$dotnet" "$(find "$out/bin" -name Stuck.dll | head -1)"
