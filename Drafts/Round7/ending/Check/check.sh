#!/bin/bash
# Applies FIXES.md to a copy and compiles the whole game outside the editor. Run: bash Check/check.sh
here="$(cd "$(dirname "$0")" && pwd -W)"
root="$(cd "$here/../../../.." && pwd -W)"
out="$(cygpath -m "${TEMP:-/tmp}")/endingcheck"
work="${WORK:-$out/work}"
if [ -z "$WORK" ]; then
  rm -rf "$out/work"; mkdir -p "$out/work/Assets/Scripts" "$out/work/Assets/Editor"
  cp -r "$root/Assets/Scripts/Ending" "$out/work/Assets/Scripts/"; cp -r "$root/Assets/Editor/Ending" "$out/work/Assets/Editor/"
  (cd "$out/work" && node "$root/AgentScripts/fixes.js" "$here/../FIXES.md" really && node "$root/AgentScripts/fixes.js" "$here/../NEEDS.md" really)
  # Only what was changed goes in place of the original.
  for d in Scripts Editor; do for f in "$out/work/Assets/$d/Ending/"*; do cmp -s <(tr -d '\r' < "$f") <(tr -d '\r' < "$root/Assets/$d/Ending/$(basename "$f")") && rm "$f"; done; done
fi
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
"C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe" build "$here/Editor.csproj" -v q -p:Root="$root" -p:Mine="$here/.." -p:Work="$work" -p:Out="$out" 2>&1 | grep -E "error|Warn|Error|Elapsed" | sort -u
