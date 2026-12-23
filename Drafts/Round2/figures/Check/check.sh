#!/bin/bash
# Compiles the whole game outside the editor with the files of this folder and with NEEDS.md applied. Run: bash Check/check.sh
here="$(cd "$(dirname "$0")" && pwd -W)"
root="$(cd "$here/../../../.." && pwd -W)"
out="$(cygpath -m "${TEMP:-/tmp}")/figurescheck"
mkdir -p "$out/mine" && cp -r "$here/../Assets" "$out/mine/"
perl "$here/needs.pl" "$here/../NEEDS.md" "$root" "$out/mine" || exit 1
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
"C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe" build "$here/Editor.csproj" -v q -p:Root="$root" -p:Mine="$out/mine" -p:Out="$out" 2>&1 | grep -E "error|Error|Elapsed" | sort -u
