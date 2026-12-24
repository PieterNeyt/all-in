#!/bin/bash
# The real bodies, chain, doors and computer player in the real rooms, before and after: bash Check/sim.sh [walks] [before|after]
here="$(cd "$(dirname "$0")" && pwd -W)"; out="$(cygpath -m "${TEMP:-/tmp}")/partnersim"; mkdir -p "$out"
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
dotnet="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe"
[ -f "$out/world.txt" ] || (cd "$here/../../watch/Check" && node export.mjs "$out/world.txt")
# Player.cs with the blocks of this folder.
root="$(cd "$here/../../../.." && pwd -W)"; fixed="$out/fixed"; mkdir -p "$fixed/Assets/Scripts"
for f in $(sed -n 's/^## //p' "$here/../FIXES.md" | tr -d '\r'); do cp "$root/$f" "$fixed/$f"; done
(cd "$fixed" && node "$root/AgentScripts/fixes.js" "$here/../FIXES.md" really | tail -1) || exit 1
for which in ${2:-before after}; do
    "$dotnet" build "$here/Sim/Sim.csproj" -c Release -v q -p:Which=$which -p:Fixed="$fixed" -p:BaseIntermediateOutputPath="$out/obj-$which/" -p:OutputPath="$out/$which/" 2>&1 | grep -E "error" | sort -u | cut -c1-260
    echo "--- $which"; "$dotnet" "$out/$which/Sim.dll" "$out/world.txt" ${1:-1200} $3
done
