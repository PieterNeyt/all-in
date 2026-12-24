#!/bin/bash
# Plays the rules outside Unity with the blocks of this folder, and compiles a copy of the game. Run: bash Check/check.sh [evenings]
here="$(cd "$(dirname "$0")" && pwd -W)"; root="$(cd "$here/../../../.." && pwd -W)"
out="$(cygpath -m "${TEMP:-/tmp}")/diningcheck"; copy="$out/copy"; dotnet="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe"
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
rm -rf "$copy"; mkdir -p "$copy/Assets/Resources" "$copy/AgentScripts"
cp -r "$root/Assets/Scripts" "$root/Assets/Editor" "$copy/Assets/"; cp -r "$root/Assets/Resources/Parts" "$copy/Assets/Resources/"
cp "$root/AgentScripts/"Try{Dinner,Two,Cellar,Below}.cs "$copy/AgentScripts/"
(cd "$copy" && node "$root/AgentScripts/fixes.js" "$here/../FIXES.md" really)
cp -r "$here/../Assets/." "$copy/Assets/"; cp "$here/../AgentScripts/"*.cs "$copy/AgentScripts/"
echo "--- compiles"
film="$root/Drafts/Round6/film/Check"
sed -e 's# Exclude="$(Root)/Assets/Scripts/[^"]*"##' -e 's#$(Root)/Assets/Scripts#$(Copy)/Assets/Scripts#' -e '/$(Mine)/d' "$film/Game.csproj" > "$here/Game.csproj"
sed -e 's# Exclude="$(Root)/Assets/Editor/[^"]*"##' -e 's#$(Root)/Assets/Editor#$(Copy)/Assets/Editor#' -e 's#$(Mine)/Assets/Editor/\*\*/\*.cs;$(Mine)/AgentScripts/Film.cs#$(Copy)/AgentScripts/*.cs#' "$film/Editor.csproj" > "$here/Editor.csproj"
"$dotnet" build "$here/Editor.csproj" -nodeReuse:false -v q -p:Root="$root" -p:Copy="$copy" -p:Out="$out" 2>&1 | grep -E "error|Warn|Error|Elapsed" | sort -u | cut -c1-300
rm -rf "$here/obj" "$here/Game.csproj" "$here/Editor.csproj"
echo "--- evenings"
"$dotnet" run -c Release --project "$here/Sim/Sim.csproj" -p:Copy="$copy" -p:Out="$out" -- "${1:-3000}" "$copy/Assets/Resources/Parts/dinner.json" 2>&1 | grep -v MSB3539
rm -rf "$here/Sim/obj"
