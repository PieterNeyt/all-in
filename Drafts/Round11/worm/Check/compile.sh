#!/bin/bash
# The whole game with worm over the present Assets, outside Unity.
export TEMP=C:/Users/neytp/AppData/Local/Temp/claude/s/326840413657/scratchpad
here="$(cd "$(dirname "$0")" && pwd -W)"; root="$(cd "$here/../../../.." && pwd -W)"; out="$TEMP/wormall"; copy="$out/copy"
rm -rf "$out"; mkdir -p "$copy/Assets" "$out/proj"; cp -r "$root/Assets/Editor" "$root/Assets/Scripts" "$copy/Assets/"
(cd "$copy" && node "$root/AgentScripts/fixes.js" "$here/../FIXES.md" really) || exit 1
cp -r "$here/../Assets/." "$copy/Assets/"
film="$root/Drafts/Round6/film/Check"
sed -e 's# Exclude="$(Root)/Assets/Scripts/[^"]*"##' -e 's#$(Root)/Assets/Scripts#$(Copy)/Assets/Scripts#' -e '/$(Mine)/d' "$film/Game.csproj" > "$out/proj/Game.csproj"
sed -e 's# Exclude="$(Root)/Assets/Editor/[^"]*"##' -e 's#$(Root)/Assets/Editor#$(Copy)/Assets/Editor#' -e '/$(Mine)/d' "$film/Editor.csproj" > "$out/proj/Editor.csproj"
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
"C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe" build "$out/proj/Editor.csproj" -nodeReuse:false -maxcpucount:2 -v q -p:Root="$root" -p:Copy="$copy" -p:Out="$out" 2>&1 | grep -E "error|Error|Fout|Elapsed" | sort -u | cut -c1-300
