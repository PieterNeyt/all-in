#!/bin/bash
# Compiles the present Assets with walk2 over them, outside Unity.
here="$(cd "$(dirname "$0")" && pwd -W)"; root="$(cd "$here/../../../.." && pwd -W)"; out="$(cygpath -m "${TEMP:-/tmp}")/round11/walk4-$$"; trap 'rm -rf "$out"' EXIT; copy="$out/copy"; mkdir -p "$copy/Assets" "$out/proj"
cp -r "$root/Assets/Scripts" "$root/Assets/Editor" "$copy/Assets/"; (cd "$copy" && node "$root/AgentScripts/fixes.js" "$here/../FIXES.md" really); cp -r "$here/../Assets/." "$copy/Assets/"; film="$root/Drafts/Round6/film/Check"
sed -e 's# Exclude="$(Root)/Assets/Scripts/[^"]*"##' -e 's#$(Root)/Assets/Scripts#$(Copy)/Assets/Scripts#' -e '/$(Mine)/d' "$film/Game.csproj" > "$out/proj/Game.csproj"
sed -e 's# Exclude="$(Root)/Assets/Editor/[^"]*"##' -e 's#$(Root)/Assets/Editor#$(Copy)/Assets/Editor#' -e '/$(Mine)/d' "$film/Editor.csproj" > "$out/proj/Editor.csproj"
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
"C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe" build "$out/proj/Editor.csproj" -nodeReuse:false -maxcpucount:2 -v q -p:Root="$root" -p:Copy="$copy" -p:Out="$out" 2>&1 | grep -E "error|Error|Elapsed" | sort -u | cut -c1-300
