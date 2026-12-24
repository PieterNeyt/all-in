#!/bin/bash
# The rules of the six, with a million acts of four people, and where they are laid: bash Check/rules.sh
here="$(cd "$(dirname "$0")" && pwd -W)"; root="$(cd "$here/../../../.." && pwd -W)"; out="$(cygpath -m "${TEMP:-/tmp}")/round11/loot2-rules"; night=Assets/Scripts/Night
rm -rf "$out/copy"; mkdir -p "$out/copy/Assets"; cp -r "$root/Drafts/Round11/Merged2/Assets/Scripts" "$root/Drafts/Round11/Merged2/Assets/Editor" "$root/Drafts/Round11/Merged2/Assets/Resources" "$out/copy/Assets/"
for p in events loot2; do (cd "$out/copy" && node "$root/AgentScripts/fixes.js" "$here/../../$p/FIXES.md" really) || exit 1; cp -r "$here/../../$p/Assets/." "$out/copy/Assets/"; done
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
net="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe"
"$net" build "$here/Rules/Rules.csproj" -nodeReuse:false -v q -p:Out="$out" -p:N="$out/copy/$night" -p:Root="$root" 2>&1 | grep error | sort -u
"$net" "$out/bin/Rules.dll"
# His heart, with the real hunter.
"$net" build "$here/Heart/Heart.csproj" -c Release -nodeReuse:false -v q -p:Out="$out/heart" -p:N="$out/copy/$night" -p:Root="$root" -p:Sim="$root/Drafts/Round11/hunter/Check/Sim" 2>&1 | grep error | sort -u | cut -c1-250
"$net" "$out/heart/bin/Heart.dll" "$root/Drafts/Round11/hunter/Check/night.txt"
