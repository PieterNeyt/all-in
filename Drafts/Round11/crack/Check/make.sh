#!/bin/bash
# Makes the sounds of TurnSound in crack/Assets/Sounds without the Editor: TEMP=<own folder> bash Drafts/Round11/crack/Check/make.sh
set -e
here="$(cd "$(dirname "$0")" && pwd -W)"; own="$(cd "$here/.." && pwd -W)"; root="$(cd "$here/../../../.." && pwd -W)"; sounds="$here/../../Merged/Assets/Editor/Sounds"
out="$(cygpath -m "${TEMP:-/tmp}")/turnsound"; mkdir -p "$out"
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
grep -v "class Start \|struct Walk\|class Unpacking" "$root/AgentScripts/trailer/sound/Shim.cs" > "$out/Unity.cs"
sed 's/^    static void Throat/    public static void Throat/' "$sounds/DemonSound.cs" > "$out/DemonSound.cs"
"C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe" build "$here/Turn.csproj" -nodeReuse:false -maxcpucount:2 -v q -p:Work="$out" -p:Sounds="$sounds" -p:BaseIntermediateOutputPath="$out/obj/" -p:OutputPath="$out/bin/" 2>&1 | grep -E "error|rror\(s\)" | sort -u
cd "$own" && "C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe" "$out/bin/Turn.dll"
