#!/bin/bash
# Puts surface and then this folder on a copy of the live game, compiles it and plays evenings with the rules. Run: bash Check/check.sh [evenings]
# WITHOUT=1 leaves surface out. Watch and small are in the live game already.
here="$(cd "$(dirname "$0")" && pwd -W)"; root="$(cd "$here/../../../.." && pwd -W)"
out="$(cygpath -m "${TEMP:-/tmp}")/notescheck"; copy="$out/copy"; dotnet="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe"
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
rm -rf "$copy"; mkdir -p "$copy/Assets/Resources" "$copy/AgentScripts"
cp -r "$root/Assets/Scripts" "$root/Assets/Editor" "$root/Assets/Shaders" "$copy/Assets/"; cp -r "$root/Assets/Resources/Parts" "$copy/Assets/Resources/"
cp "$root/AgentScripts/"Try{Dinner,Two,Cellar,Below,Castle,Guide}.cs "$copy/AgentScripts/"
others="surface"; [ -n "$WITHOUT" ] && others=""
for part in $others notes; do
  # Merged in the meantime: then its blocks do not fit any more, and it is in the copy already.
  echo "--- $part"; (cd "$copy" && node "$root/AgentScripts/fixes.js" "$root/Drafts/Round10/$part/FIXES.md" really | tail -3)
  cp -r "$root/Drafts/Round10/$part/Assets/." "$copy/Assets/"
done
rm -f "$copy/Assets/Scripts/SecretNotes.cs" "$copy/Assets/Editor/NotesSetup.cs"
echo "--- compiles"
film="$root/Drafts/Round6/film/Check"
sed -e 's# Exclude="$(Root)/Assets/Scripts/[^"]*"##' -e 's#$(Root)/Assets/Scripts#$(Copy)/Assets/Scripts#' -e '/$(Mine)/d' "$film/Game.csproj" > "$here/Game.csproj"
sed -e 's# Exclude="$(Root)/Assets/Editor/[^"]*"##' -e 's#$(Root)/Assets/Editor#$(Copy)/Assets/Editor#' -e 's#$(Mine)/Assets/Editor/\*\*/\*.cs;$(Mine)/AgentScripts/Film.cs#$(Copy)/AgentScripts/*.cs#' "$film/Editor.csproj" > "$here/Editor.csproj"
"$dotnet" build "$here/Editor.csproj" -nodeReuse:false -v q -p:Root="$root" -p:Copy="$copy" -p:Out="$out" 2>&1 | grep -E "error|Warn|Error|Elapsed" | sort -u | cut -c1-300
rm -rf "$here/obj" "$here/Game.csproj" "$here/Editor.csproj"
echo "--- evenings"
"$dotnet" run -c Release --project "$here/Sim/Sim.csproj" -p:Copy="$copy" -p:Out="$out" -- "${1:-5000}" "$copy/Assets/Resources/Parts/notes.json" 2>&1 | grep -v MSB3539
rm -rf "$here/Sim/obj"
