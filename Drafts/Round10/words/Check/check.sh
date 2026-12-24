#!/bin/bash
# Puts the blocks on a copy of the live game, compiles it, counts the words and draws the screens. Run: bash Check/check.sh, or with "notes" to try the papers of notes on top.
here="$(cd "$(dirname "$0")" && pwd -W)"; root="$(cd "$here/../../../.." && pwd -W)"
out="$(cygpath -m "${TEMP:-/tmp}")/wordscheck"; copy="$out/copy"; dotnet="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe"
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
rm -rf "$copy"; mkdir -p "$copy/Assets/Resources" "$copy/AgentScripts"
cp -r "$root/Assets/Scripts" "$root/Assets/Editor" "$copy/Assets/"; cp -r "$root/Assets/Resources/lines.json" "$root/Assets/Resources/Parts" "$copy/Assets/Resources/"
cp "$root/AgentScripts/"Try{Dinner,Two,Cellar,Below,Late}.cs "$here/../AgentScripts/"*.cs "$copy/AgentScripts/"
(cd "$copy" && node "$root/AgentScripts/fixes.js" "$here/../FIXES.md" really) || exit 1
cp -r "$here/../Assets/." "$copy/Assets/"
if [ "$1" = notes ]; then
    notes="$root/Drafts/Round10/notes"; cp -r "$notes/Assets/." "$copy/Assets/"; rm -f "$copy/Assets/Scripts/SecretNotes.cs" "$copy/Assets/Editor/NotesSetup.cs"
    awk '/^## /{skip=/Guide.cs|GuidePaper.cs|Hud.cs/} !skip' "$notes/FIXES.md" > "$out/notes.md"
    (cd "$copy" && node "$root/AgentScripts/fixes.js" "$out/notes.md" really && node "$root/AgentScripts/fixes.js" "$here/../FIXES-notes.md" really)
fi
echo "--- compiles"
"$dotnet" build "$here/Editor.csproj" -nodeReuse:false -v q -p:Root="$root" -p:Copy="$copy" -p:Out="$out" 2>&1 | grep -E "error|Error|Elapsed" | sort -u | cut -c1-300
echo "--- words"; node "$here/count.mjs" "$root" "$copy"
echo "--- screens"; mkdir -p "$out/draw" "$here/Shots"
"$dotnet" build "$here/Draw.csproj" -nodeReuse:false -v q -p:Out="$out" 2>&1 | grep -E " error " | head -5
"$dotnet" "$out/Draw/bin/net10.0/Draw.dll" "$out/draw/data.js" "the candle,the library book,the bucket"
node "$here/lines.mjs" "$copy/Assets/Resources" "$out/draw/lines.js"; cp "$here/screens.html" "$root/Assets/Resources/Fonts/Words.ttf" "$out/draw/"
cp "$root/Temp/Shots/Clock room Hall.png" "$out/draw/back0.png"; cp "$root/Temp/Shots/Library Next.png" "$out/draw/back1.png"
edge() { "/c/Program Files (x86)/Microsoft/Edge/Application/msedge.exe" --headless=new --disable-gpu --hide-scrollbars --user-data-dir="$out/edge" --virtual-time-budget=4000 "$@" 2>/dev/null; }
for size in 1920x1080 2560x1600; do for font in 21 27 36; do
    echo "$size, subtitles $font"; edge --window-size=${size/x/,} --dump-dom "file:///$out/draw/screens.html?check=1&font=$font&size=$size" | sed -n '/<pre>/,/<\/pre>/p' | sed 's/.*<pre>//; s/<\/pre>.*//'
done; done
for state in 0 1 2 3 4 5 6 7 8; do edge --window-size=1920,1080 --screenshot="$here/Shots/wide $state.png" "file:///$out/draw/screens.html?state=$state&font=27&size=1920x1080&back=$((state % 2))"; done
for state in 3 7; do edge --window-size=2560,1600 --screenshot="$here/Shots/tall $state, largest subtitles.png" "file:///$out/draw/screens.html?state=$state&font=36&size=2560x1600"; done
rm -rf "$here/obj"
