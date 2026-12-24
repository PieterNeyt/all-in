#!/bin/bash
# Compiles a copy of the game with the files and blocks of this folder. Run: bash Check/check.sh [other parts to put in first, such as castle]
here="$(cd "$(dirname "$0")" && pwd -W)"; root="$(cd "$here/../../../.." && pwd -W)"
out="$(cygpath -m "${TEMP:-/tmp}")/reachcheck"; copy="$out/copy"
rm -rf "$copy"; mkdir -p "$copy/Assets" "$copy/AgentScripts"
cp -r "$root/Assets/Scripts" "$root/Assets/Editor" "$copy/Assets/"; mkdir -p "$copy/Assets/Resources"; cp -r "$root/Assets/Resources/Parts" "$copy/Assets/Resources/"
cp "$root/AgentScripts/"Try{Dinner,Two,Cellar,Below}.cs "$copy/AgentScripts/"
node "$here/blocks.mjs"
for part in "$@" reach; do
  cp -r "$here/../../$part/Assets/." "$copy/Assets/"
  [ -d "$here/../../$part/AgentScripts" ] && cp -r "$here/../../$part/AgentScripts/." "$copy/AgentScripts/"
  (cd "$copy" && echo "$part" && node "$root/AgentScripts/fixes.js" "$here/../../$part/FIXES.md" really)
done
film="$root/Drafts/Round6/film/Check"
sed -e 's# Exclude="$(Root)/Assets/Scripts/[^"]*"##' -e 's#$(Root)/Assets/Scripts#$(Copy)/Assets/Scripts#' -e '/$(Mine)/d' "$film/Game.csproj" > "$here/Game.csproj"
sed -e 's# Exclude="$(Root)/Assets/Editor/[^"]*"##' -e 's#$(Root)/Assets/Editor#$(Copy)/Assets/Editor#' -e 's#$(Mine)/Assets/Editor/\*\*/\*.cs;$(Mine)/AgentScripts/Film.cs#$(Copy)/AgentScripts/*.cs#' "$film/Editor.csproj" > "$here/Editor.csproj"
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
"C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe" build "$here/Editor.csproj" -nodeReuse:false -v q -p:Root="$root" -p:Copy="$copy" -p:Out="$out" 2>&1 | grep -E "error|Warn|Error|Elapsed" | sort -u | cut -c1-300
rm -rf "$here/obj"
