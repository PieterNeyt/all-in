#!/bin/bash
# Compiles the game with the drafts of this folder in place of the originals: run.sh <folder with a patched copy of Assets/Scripts and Assets/Editor in w/Assets>
here="$(cd "$(dirname "$0")" && pwd -W)"; out="$1/build"; mkdir -p "$out"
node "$here/../../../Round2/sound/Check/make.mjs" "$here/../../../.." "$1/w" "$out"
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
"C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe" build "$out/editor/Editor.csproj" -c Release -v q 2>&1 | grep -E "error|Error|Warn" | sort -u | head -40
