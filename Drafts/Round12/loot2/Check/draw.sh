#!/bin/bash
# Draws the models of this part without Unity: bash draw.sh <folder for the pictures>
here="$(cd "$(dirname "$0")" && pwd -W)"; root="$(cd "$here/../../../.." && pwd -W)"
out="$(cygpath -m "${TEMP:-/tmp}")/round11/loot2-draw"; copy="$out/copy"; rm -rf "$copy"; mkdir -p "$copy/Assets/Editor" "$copy/Assets/Scripts/Night" "$1"
cp -r "$here/../../../Round11/${FROM:-Merged}/Assets/Editor/." "$copy/Assets/Editor/"; cp -r "$here/../../../Round11/${FROM:-Merged}/Assets/Scripts" "$copy/Assets/"
(cd "$copy" && [ -f "$here/../FIXES.md" ] && { node "$root/AgentScripts/fixes.js" "$here/../FIXES.md" really || exit 1; })
cp -r "$here/../Assets/." "$copy/Assets/"
sed -i "s/\.lossyScale/.Scale()/; s/hand.GetComponent<MeshRenderer>().enabled = !isClosed;//" "$copy/Assets/Scripts/Walker.cs"
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
net="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe"
rm -f "$out/bin/Draw.dll"
"$net" build "$here/Draw.csproj" -nodeReuse:false -maxcpucount:2 -v q -p:Root="$root" -p:Copy="$copy" -p:Out="$out" -p:Mine="$here" 2>&1 | grep -E "error" | sort -u | cut -c1-260
[ -f "$out/bin/Draw.dll" ] && "$net" "$out/bin/Draw.dll" "$@"
