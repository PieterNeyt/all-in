#!/bin/bash
# Compiles the whole game outside the editor, on a copy with FIXES.md (and NEEDS.md, unless "bare") in it. Run: bash Check/check.sh [bare]
here="$(cd "$(dirname "$0")" && pwd -W)"
root="$(cd "$here/../../../.." && pwd -W)"
out="$(cygpath -m "${TEMP:-/tmp}")/rejoincheck"
rm -rf "$out/copy" && mkdir -p "$out/copy/Assets"
cp -r "$root/Assets/Scripts" "$root/Assets/Editor" "$out/copy/Assets/"
cd "$out/copy" || exit 1
node "$root/AgentScripts/fixes.js" "$here/../FIXES.md" really
[ "$1" = bare ] || node "$root/AgentScripts/fixes.js" "$here/../NEEDS.md" really
cp -r "$here/../Assets" .
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
"C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe" build "$here/Editor.csproj" -v q -p:Root="$out/copy" -p:Project="$root" -p:Out="$out" 2>&1 | grep -E "error|Warn|Error|Elapsed" | sort -u
