#!/bin/bash
# How often a guest is taken although he is somewhere else on his own screen: bash grab.sh <before|after> [nights]; after: with ../FIXES.md in it
here="$(cd "$(dirname "$0")" && pwd -W)"; root="$(cd "$here/../../../.." && pwd -W)"; out="$(cygpath -m "${TEMP:-/tmp}")/round11/laggrab-$1"; f=Assets/Scripts/Night/HunterRules.cs
rm -rf "$out/copy" "$out/tree"; mkdir -p "$out/copy" "$out/tree"; cp -r "$root/Drafts/Round11/Merged/Assets" "$out/tree/"
if [ "$1" = after ]; then (cd "$out/tree" && node "$root/AgentScripts/fixes.js" "$here/../FIXES.md" really) || exit 1; fi
cp "$out/tree/$f" "$out/copy/"; (cd "$here" && node Grab/program.js "$1" "$out/copy") || exit 1
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
dotnet="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe"; rm -f "$out/bin/Grab.dll"
"$dotnet" build "$here/Grab/Grab.csproj" -c Release -v q -nodeReuse:false -p:Copy="$out/copy" -p:BaseIntermediateOutputPath="$out/obj/" -p:OutputPath="$out/bin/" 2>&1 | grep -E "error" | sort -u | cut -c1-260
[ -f "$out/bin/Grab.dll" ] && "$dotnet" "$out/bin/Grab.dll" "$root/Drafts/Round11/hunter/Check/night.txt" "${2:-400}"
