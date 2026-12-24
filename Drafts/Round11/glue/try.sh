#!/bin/bash
# Puts parts in a copy of the present Assets and compiles it, plain and as the tour: bash Drafts/Round11/glue/try.sh cost walk ...
here="$(cd "$(dirname "$0")/.." && pwd -W)"; root="$(cd "$here/../.." && pwd -W)"
out="$(cygpath -m "${TEMP:-/tmp}")/round11/glue"; copy="$out/copy"; rm -rf "$copy" "$out/proj"; mkdir -p "$copy/Assets" "$out/proj"
cp -r "$root/Assets/Scripts" "$root/Assets/Editor" "$copy/Assets/"
for part in "$@"; do
  [ -f "$here/$part/IN" ] && { echo "$part: is in Assets already"; continue; }
  if [ -f "$here/$part/FIXES.md" ]; then echo "$part: $(cd "$copy" && node "$root/AgentScripts/fixes.js" "$here/$part/FIXES.md" really)"; fi
  [ -d "$here/$part/Assets" ] && { (cd "$here/$part" && find Assets -type f); cp -r "$here/$part/Assets/." "$copy/Assets/"; }
done
film="$root/Drafts/Round6/film/Check"
sed -e 's# Exclude="$(Root)/Assets/Scripts/[^"]*"##' -e 's#$(Root)/Assets/Scripts#$(Copy)/Assets/Scripts#' -e '/$(Mine)/d' "$film/Game.csproj" > "$out/proj/Game.csproj"
sed -e 's# Exclude="$(Root)/Assets/Editor/[^"]*"##' -e 's#$(Root)/Assets/Editor#$(Copy)/Assets/Editor#' -e '/$(Mine)/d' "$film/Editor.csproj" > "$out/proj/Editor.csproj"
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
net="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe"
b(){ nice -n 19 "$net" build "$out/proj/$1.csproj" -nodeReuse:false -maxcpucount:2 -v q -p:Root="$root" -p:Copy="$copy" -p:Out="$out" 2>&1 | grep -E "error|Error|Elapsed" | sort -u | cut -c1-260; }
b Editor
sed -i 's#<DefineConstants>#<DefineConstants>ALLIN_TOUR;#' "$out/proj/Game.csproj"
sed -i "s#UNITY_EDITOR[A-Z_0-9]*;##g" "$out/proj/Game.csproj"
b Game
