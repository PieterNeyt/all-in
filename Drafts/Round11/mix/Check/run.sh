#!/bin/bash
# Measures the mix: bash Drafts/Round11/mix/Check/run.sh
here="$(cd "$(dirname "$0")" && pwd -W)"; root="$(cd "$here/../../../.." && pwd -W)"; code="$(cygpath -m "$TEMP")/round11/mixcheck"
mkdir -p "$code/src"; cp "$here/Mix.cs" "$code/src/"; cp "$here/Mix.csproj" "$code/"; s="$root/Drafts/Round11/Merged/Assets/Scripts"
(echo "using System;"; sed -n '/^public class Head/,$p' "$s/Ears.cs") > "$code/src/Head.cs"
(echo "using System;"; sed -n '/^public class Echo$/,$p' "$s/Echoes.cs") > "$code/src/Echo.cs"
cp "$s/Limiter.cs" "$code/src/"
export DOTNET_CLI_HOME="$code/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
dotnet="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe"
"$dotnet" build "$code/Mix.csproj" -nodeReuse:false -v q -c Release -p:Code="$code/src" -o "$code/bin" | grep -E "error" | sort -u
NEW="$code/new/Assets/Sounds" "$dotnet" "$code/bin/Mix.dll" "$root/Assets/Sounds" "$here/cases.txt" "$root/Drafts/Round2/sound/Listen/Voice Nerd.wav" 0.6
