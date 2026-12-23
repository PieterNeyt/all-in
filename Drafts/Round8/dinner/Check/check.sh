#!/bin/bash
# Applies FIXES.md to a copy and compiles the whole game outside the editor. Run: bash Check/check.sh
here="$(cd "$(dirname "$0")" && pwd -W)"; root="$(cd "$here/../../../.." && pwd -W)"; out="$(cygpath -m "${TEMP:-/tmp}")/dinnercheck"; work="$out/work"
rm -rf "$out/work"; mkdir -p "$work/Assets/Resources"
cp -r "$root/Assets/Scripts" "$root/Assets/Editor" "$work/Assets/"; cp -r "$root/Assets/Resources/Parts" "$work/Assets/Resources/"
(cd "$work" && node "$root/AgentScripts/fixes.js" "$here/../FIXES.md" really) || exit 1
cp -r "$here/../Assets/." "$work/Assets/"
node -e "JSON.parse(require('fs').readFileSync(process.argv[1],'utf8'))" "$work/Assets/Resources/Parts/dinner.json" && echo json ok
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
"C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe" build "$here/Editor.csproj" -v q -p:Root="$root" -p:Work="$work" -p:Out="$out" 2>&1 | grep -E "error|Warn|Error|Elapsed" | sort -u
