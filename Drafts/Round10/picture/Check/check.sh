#!/bin/bash
# Tries the blocks on a copy of the live Assets, compiles it, and plays PictureSize against made-up computers. Run: bash Check/check.sh [other FIXES.md to put in first ...]
here="$(cd "$(dirname "$0")" && pwd -W)"; root="$(cd "$here/../../../.." && pwd -W)"
out="$(cygpath -m "${TEMP:-/tmp}")/picturecheck"; copy="$out/copy"; dotnet="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe"
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
rm -rf "$copy"; mkdir -p "$copy/Assets/Resources" "$copy/AgentScripts"
cp -r "$root/Assets/Scripts" "$root/Assets/Editor" "$copy/Assets/"; cp -r "$root/Assets/Resources/Parts" "$copy/Assets/Resources/"; cp -r "$root/Assets/Shaders" "$copy/Assets/"
for other in "$@"; do echo "first $other"; other="$(cd "$(dirname "$other")" && pwd -W)"; (cd "$copy" && node "$root/AgentScripts/fixes.js" "$other/FIXES.md" really); [ -d "$other/Assets" ] && cp -r "$other/Assets/." "$copy/Assets/"; done
(cd "$copy" && node "$root/AgentScripts/fixes.js" "$here/../FIXES.md" really) || exit 1
cp -r "$here/../Assets/." "$copy/Assets/"; cp "$here/../AgentScripts/"*.cs "$copy/AgentScripts/"
echo "--- compiles"
film="$root/Drafts/Round6/film/Check"
for define in "" ";ALLIN_TOUR"; do
    sed -e 's# Exclude="$(Root)/Assets/Scripts/[^"]*"##' -e 's#$(Root)/Assets/Scripts#$(Copy)/Assets/Scripts#' -e '/$(Mine)/d' -e "s#</DefineConstants>#$define</DefineConstants>#" "$film/Game.csproj" > "$here/Game.csproj"
    sed -e 's# Exclude="$(Root)/Assets/Editor/[^"]*"##' -e 's#$(Root)/Assets/Editor#$(Copy)/Assets/Editor#' -e 's#$(Mine)/Assets/Editor/\*\*/\*.cs;$(Mine)/AgentScripts/Film.cs#$(Copy)/AgentScripts/*.cs#' "$film/Editor.csproj" > "$here/Editor.csproj"
    echo "with${define:- nothing extra}"
    "$dotnet" build "$here/Editor.csproj" -nodeReuse:false -v q -p:Root="$root" -p:Copy="$copy" -p:Out="$out" 2>&1 | grep -E "error|Warn|Error|Elapsed" | sort -u | cut -c1-300
done
rm -rf "$here/obj" "$here/Game.csproj" "$here/Editor.csproj"
echo "--- made-up computers"
"$dotnet" run -c Release --project "$here/Sim/Sim.csproj" -p:Copy="$copy" -p:Out="$out" 2>&1 | grep -v MSB3539
rm -rf "$here/Sim/obj"
