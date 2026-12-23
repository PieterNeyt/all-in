#!/bin/bash
# Compiles all scripts and all editor scripts of the game with the drafts of this folder in place of the originals. Nothing is written in the project.
here="$(cd "$(dirname "$0")" && pwd -W)"
out="$(cygpath -m "${TEMP:-/tmp}")/soundcheck"
mkdir -p "$out"
node "$here/make.mjs" "$here/../../../.." "$here/.." "$out"
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
"C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe" build "$out/editor/Editor.csproj" -c Release -v q 2>&1 | grep -E "error|Error|Warn" | sort -u | head -40
