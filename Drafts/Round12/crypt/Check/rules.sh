#!/bin/bash
# The ring and the loot of the crypt, on build 2 with events, loot2 and the crypt.
here="$(cd "$(dirname "$0")" && pwd -W)"; root="$(cd "$here/../../../.." && pwd -W)"; out="$(cygpath -m "${TEMP:-/tmp}")/crypt/rules"
rm -rf "$out/copy"; mkdir -p "$out/copy/Assets"; cp -r "$root/Drafts/Round11/Merged2/Assets/Scripts" "$root/Drafts/Round11/Merged2/Assets/Editor" "$root/Drafts/Round11/Merged2/Assets/Resources" "$out/copy/Assets/"
for p in events loot2 crypt; do (cd "$out/copy" && node "$root/AgentScripts/fixes.js" "$here/../../$p/FIXES.md" really) || exit 1; cp -r "$here/../../$p/Assets/." "$out/copy/Assets/"; done
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
net="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe"
"$net" build "$here/Rules/Rules.csproj" -nodeReuse:false -v q -p:Out="$out" -p:Copy="$out/copy" 2>&1 | grep error | sort -u | cut -c1-250 | head
"$net" "$out/bin/Rules.dll"
