#!/bin/bash
# Compiles Clay and Blood with these changes, by the compiler of Direct3D. First bash ../check.sh castle, which makes the copy.
here="$(cd "$(dirname "$0")" && pwd -W)"; root="$(cd "$here/../../../.." && pwd -W)"; out="$(cygpath -m "${TEMP:-/tmp}")/round11/castle"
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
net="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe"
"$net" build "$here/Shader/Shader.csproj" -nodeReuse:false -v q -p:Out="$out/shader" 2>&1 | grep error | sort -u
rm -rf "$out/shaders"; mkdir -p "$out/shaders/Assets"; cp -r "$root/Assets/Shaders" "$out/shaders/Assets/"
[ "$1" = before ] || { cp "$here/../Assets/Shaders/"* "$out/shaders/Assets/Shaders/"
(cd "$out/shaders" && node "$root/AgentScripts/fixes.js" "$here/../SHADERS.md" really); }
for s in Clay Blood Water; do echo "== $s"; "$net" "$out/shader/bin/Shader.dll" "$out/shaders" "$root" "Assets/Shaders/$s.shader" list; done
