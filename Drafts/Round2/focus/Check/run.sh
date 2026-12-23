#!/bin/bash
# Compiles all scripts of the game with those of this folder and the lines of NEEDS.md in place, and then those of the editor. Everything it builds goes to the temp folder.
# With "pages.html font.ttf" behind it, it also draws the pages of How to play.
here="$(cd "$(dirname "$0")" && pwd -W)"
export OUT="$(cygpath -m "${TEMP:-/tmp}")/focuscheck" HERE="$here"
export DOTNET_CLI_HOME="$OUT/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
dotnet="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe"
node "$here/make.js" || exit 1
for part in Game Editor; do
    echo "$part: $("$dotnet" build "$OUT/$part/$part.csproj" -v q 2>&1 | grep -E ' error |: error' | sort -u | tee "$OUT/$part.txt" | wc -l) errors"
    head -20 "$OUT/$part.txt"
done
"$dotnet" build "$OUT/Sim/Sim.csproj" -v q 2>&1 | grep -E "error" | sort -u | head
"$dotnet" "$OUT/Sim/bin/Sim.dll" "$@"
