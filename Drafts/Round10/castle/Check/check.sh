#!/bin/bash
# Plays the rules outside Unity as they are now and with the blocks of this folder, and compiles a copy of the game. Run: bash Check/check.sh
here="$(cd "$(dirname "$0")" && pwd -W)"; root="$(cd "$here/../../../.." && pwd -W)"
out="$(cygpath -m "${TEMP:-/tmp}")/castlecheck"; copy="$out/copy"; dotnet="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe"
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
rm -rf "$copy"; mkdir -p "$copy/Assets/Resources/Parts" "$copy/AgentScripts"
cp -r "$root/Assets/Scripts" "$root/Assets/Editor" "$copy/Assets/"; cp "$root/Assets/Resources/Parts/castle.json" "$copy/Assets/Resources/Parts/"
cp "$root/AgentScripts/"Try{Dinner,Two,Cellar,Below,Late}.cs "$here/../AgentScripts/"*.cs "$copy/AgentScripts/"
play() { "$dotnet" run --project "$here/Rules.csproj" -p:Copy="$copy" -p:Out="$out/$1" -p:Which="$1" 2>&1 | grep -v MSB3539; rm -rf "$here/obj"; }
echo "--- as it is"; play BEFORE
(cd "$copy" && node "$root/AgentScripts/fixes.js" "$here/../FIXES.md" really) || exit 1
cp -r "$here/../Assets/." "$copy/Assets/"; rm "$copy/Assets/Scripts/DoorRibbon.cs"
echo "--- with the blocks"; play AFTER
film="$root/Drafts/Round6/film/Check"
sed -e 's# Exclude="$(Root)/Assets/Scripts/[^"]*"##' -e 's#$(Root)/Assets/Scripts#$(Copy)/Assets/Scripts#' -e '/$(Mine)/d' "$film/Game.csproj" > "$here/Game.csproj"
sed -e 's# Exclude="$(Root)/Assets/Editor/[^"]*"##' -e 's#$(Root)/Assets/Editor#$(Copy)/Assets/Editor#' -e 's#$(Mine)/Assets/Editor/\*\*/\*.cs;$(Mine)/AgentScripts/Film.cs#$(Copy)/AgentScripts/*.cs#' "$film/Editor.csproj" > "$here/Editor.csproj"
echo "--- compiles"
"$dotnet" build "$here/Editor.csproj" -nodeReuse:false -v q -p:Root="$root" -p:Copy="$copy" -p:Out="$out" 2>&1 | grep -E "error|Warn|Error|Elapsed" | sort -u | cut -c1-300
rm -rf "$here/obj"
