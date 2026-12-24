#!/bin/bash
# Compiles a copy of the game with the blocks of this folder. Run: bash Check/check.sh
here="$(cd "$(dirname "$0")" && pwd -W)"; root="$(cd "$here/../../../.." && pwd -W)"
out="$(cygpath -m "${TEMP:-/tmp}")/watchcheck"; copy="$out/copy"
rm -rf "$copy"; mkdir -p "$copy/Assets/Resources/Parts" "$copy/AgentScripts"
cp -r "$root/Assets/Scripts" "$root/Assets/Editor" "$copy/Assets/"; cp "$root/Assets/Resources/Parts/castle.json" "$copy/Assets/Resources/Parts/"
cp "$root/AgentScripts/"Try{Castle,Guide,Dinner,Two,Cellar,Below,Late}.cs "$copy/AgentScripts/"
[ "$1" = "write" ] && { node "$here/edit.mjs" "$copy" || exit 1; }
(cd "$copy" && node "$root/AgentScripts/fixes.js" "$here/../FIXES.md" really) || exit 1
cp -r "$here/../Assets/." "$copy/Assets/"; rm "$copy/Assets/Scripts/Chats.cs"
film="$root/Drafts/Round6/film/Check"
sed -e 's# Exclude="$(Root)/Assets/Scripts/[^"]*"##' -e 's#$(Root)/Assets/Scripts#$(Copy)/Assets/Scripts#' -e '/$(Mine)/d' "$film/Game.csproj" > "$here/Game.csproj"
sed -e 's# Exclude="$(Root)/Assets/Editor/[^"]*"##' -e 's#$(Root)/Assets/Editor#$(Copy)/Assets/Editor#' -e 's#$(Mine)/Assets/Editor/\*\*/\*.cs;$(Mine)/AgentScripts/Film.cs#$(Copy)/AgentScripts/*.cs#' "$film/Editor.csproj" > "$here/Editor.csproj"
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
"C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe" build "$here/Editor.csproj" -nodeReuse:false -v q -p:Root="$root" -p:Copy="$copy" -p:Out="$out" 2>&1 | grep -E "error|Warn|Error|Elapsed" | sort -u | cut -c1-300
rm -rf "$here/obj"
