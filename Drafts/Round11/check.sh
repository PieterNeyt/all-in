#!/bin/bash
# Compiles a copy of the game with the contract and one part, or several in the order given: bash Drafts/Round11/check.sh castle [net ...]
here="$(cd "$(dirname "$0")" && pwd -W)"; root="$(cd "$here/../.." && pwd -W)"
out="$(cygpath -m "${TEMP:-/tmp}")/round11/$1-$$"; trap 'rm -rf "$out"' EXIT; copy="$out/copy"; rm -rf "$copy"; mkdir -p "$copy/Assets" "$out/proj"
cp -r "$here/Base/Assets/." "$copy/Assets/"; cp -r "$here/Contract/Assets/." "$copy/Assets/"
for part in "$@"; do
  [ "$part" = contract ] && continue
  if [ -f "$here/$part/FIXES.md" ]; then (cd "$copy" && node "$root/AgentScripts/fixes.js" "$here/$part/FIXES.md" really) || exit 1; fi
  [ -d "$here/$part/Assets" ] && cp -r "$here/$part/Assets/." "$copy/Assets/"
done
film="$root/Drafts/Round6/film/Check"
sed -e 's# Exclude="$(Root)/Assets/Scripts/[^"]*"##' -e 's#$(Root)/Assets/Scripts#$(Copy)/Assets/Scripts#' -e '/$(Mine)/d' "$film/Game.csproj" > "$out/proj/Game.csproj"
sed -e 's# Exclude="$(Root)/Assets/Editor/[^"]*"##' -e 's#$(Root)/Assets/Editor#$(Copy)/Assets/Editor#' -e '/$(Mine)/d' "$film/Editor.csproj" > "$out/proj/Editor.csproj"
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
nice -n 19 "C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe" build "$out/proj/Editor.csproj" -nodeReuse:false -maxcpucount:2 -v q -p:Root="$root" -p:Copy="$copy" -p:Out="$out" 2>&1 | grep -E "error|Error|Fout|Elapsed" | sort -u | cut -c1-300
