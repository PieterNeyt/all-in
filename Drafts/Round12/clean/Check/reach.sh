#!/bin/bash
# Builds Reach (outside the project) and lets it say what runs in the players' game (run.json) and what the makers of the two scenes use (make.json).
here="$(cd "$(dirname "$0")" && pwd -W)"; root="$(cd "$here/../../../.." && pwd -W)"; out="$(cygpath -m "${TEMP:-/tmp}")/round12clean"; mkdir -p "$out/src"
net="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk"; export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
cp "$here/Reach.cs" "$here/Reach.csproj" "$out/src/"
"$net/dotnet.exe" build "$out/src/Reach.csproj" -c Release -o "$out/bin" -nodeReuse:false -v q -p:Sdk="$net/sdk/10.0.303" 2>&1 | grep -E "error|Error" | sort -u | head
echo "== runs"; "$net/dotnet.exe" "$out/bin/Reach.dll" "$root" "$root/Assembly-CSharp.csproj" "$here/../run.json" Assets/Scripts "UNITY_EDITOR.*,DEVELOPMENT_BUILD" "$here/run-roots.txt"
for what in make film; do echo "== $what"; "$net/dotnet.exe" "$out/bin/Reach.dll" "$root" "$root/Assembly-CSharp-Editor.csproj" "$here/../$what.json" Assets/Scripts,Assets/Editor "" "$here/$what-roots.txt"; done
