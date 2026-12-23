#!/bin/bash
# Compiles a copy of the game with seamless (when it is not in yet) and this folder: bash Drafts/Round8/scare/Check/check.sh
here="$(cd "$(dirname "$0")" && pwd -W)"; root="$(cd "$here/../../../.." && pwd -W)"
out="$(cygpath -m "${TEMP:-/tmp}")/scarecheck"; copy="$out/copy"
rm -rf "$copy"; mkdir -p "$copy/Assets/Resources" "$copy/AgentScripts"
cp -r "$root/Assets/Scripts" "$root/Assets/Editor" "$copy/Assets/"; cp -r "$root/Assets/Resources/Parts" "$copy/Assets/Resources/"
cd "$copy" || exit 1
if ! grep -q "void Take" Assets/Scripts/Net/Session.cs; then
  echo "seamless:"; node "$root/AgentScripts/fixes.js" "$here/../../seamless/FIXES.md" really
  cp -r "$here/../../seamless/Assets" .
fi
if ! grep -q "DinnerPlay" Assets/Scripts/DinnerRules.cs; then echo "dinner:"; node "$root/AgentScripts/fixes.js" "$here/../../dinner/FIXES.md" really; cp -r "$here/../../dinner/Assets" .; fi
echo "scare:"; node "$root/AgentScripts/fixes.js" "$here/../FIXES.md" really
cp -r "$here/../Assets" .; mkdir -p Assets/Editor/Try; cp "$here/../AgentScripts/TryLate.cs" Assets/Editor/Try/
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
for p in Game Editor; do cp "$here/../../seamless/Check/$p.csproj" "$out/$p.csproj"; done
"C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe" build "$out/Editor.csproj" -v q -p:Root="$copy" -p:Project="$root" -p:Out="$out" 2>&1 | grep -E "error|Warn|Error|Elapsed" | sort -u | cut -c1-260 | head -40
