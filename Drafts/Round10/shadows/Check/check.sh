#!/bin/bash
# Compiles a copy of the live game with the files and blocks of this folder, also as the test build. Run: bash Check/check.sh [other parts to put in first, such as surface]
here="$(cd "$(dirname "$0")" && pwd -W)"; root="$(cd "$here/../../../.." && pwd -W)"
out="$(cygpath -m "${TEMP:-/tmp}")/shadowcheck"; copy="$out/copy"
rm -rf "$copy"; mkdir -p "$copy/Assets/Resources" "$copy/AgentScripts"
cp -r "$root/Assets/Scripts" "$root/Assets/Editor" "$root/Assets/Shaders" "$copy/Assets/"; cp -r "$root/Assets/Resources/Parts" "$copy/Assets/Resources/"
cp "$root/AgentScripts/HallShadows.cs" "$copy/AgentScripts/"
for part in "$@"; do
  [ "$part" = shadows ] || cp -r "$here/../../$part/Assets/." "$copy/Assets/"
  [ "$part" = shadows ] && cp -r "$here/../Assets/." "$copy/Assets/" && cp "$here/../AgentScripts/"*.cs "$copy/AgentScripts/"
  (cd "$copy" && echo "$part" && node "$root/AgentScripts/fixes.js" "$here/../../$part/FIXES.md" really)
done
sed -i 's/^#if ALLIN_TOUR/#if true/' "$copy/Assets/Scripts/PerfTour.cs" "$copy/Assets/Scripts/ExeTour.cs"
film="$root/Drafts/Round6/film/Check"
sed -e 's# Exclude="$(Root)/Assets/Scripts/[^"]*"##' -e 's#$(Root)/Assets/Scripts#$(Copy)/Assets/Scripts#' -e '/$(Mine)/d' "$film/Game.csproj" > "$here/Game.csproj"
sed -e 's# Exclude="$(Root)/Assets/Editor/[^"]*"##' -e 's#$(Root)/Assets/Editor#$(Copy)/Assets/Editor#' -e 's#$(Mine)/Assets/Editor/\*\*/\*.cs;$(Mine)/AgentScripts/Film.cs#$(Copy)/AgentScripts/*.cs#' "$film/Editor.csproj" > "$here/Editor.csproj"
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
"C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe" build "$here/Editor.csproj" -nodeReuse:false -v q -p:Root="$root" -p:Copy="$copy" -p:Out="$out" 2>&1 | grep -E "error|Warn|Error|Elapsed" | sort -u | cut -c1-300
rm -rf "$here/obj"
