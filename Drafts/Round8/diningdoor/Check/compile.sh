#!/bin/bash
# Compiles all scripts of the game and of the editor as Unity does, with the files of this folder instead of the ones in Assets.
here="$(cd "$(dirname "$0")" && pwd -W)"
mine="$(cygpath -u "$(cygpath -m "${TEMP:-/tmp}")/diningdoorall")/Assets"
node "$here/apply.mjs" "$(cygpath -m "${TEMP:-/tmp}")/diningdoorall" || exit 1
mkdir -p "$mine/Editor/Models" "$mine/Editor/Sounds" "$mine/Scripts"; cp "$here/../../../../Assets/Editor/Models/RoomRays.cs" "$here/../Assets/Editor/Models/"*.cs "$mine/Editor/Models/"; cp "$here/../Assets/Editor/Sounds/"*.cs "$mine/Editor/Sounds/"; cp "$here/../Assets/Scripts/"*.cs "$mine/Scripts/"
cd "$(dirname "$0")/../../../.."
sdk="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk"
csc="$(ls -d "$sdk"/sdk/*/Roslyn/bincore/csc.dll | head -1)"
from=Library/Bee/artifacts/1900b0aE.dag
out="$(cygpath -m "${TEMP:-/tmp}")/diningdoorcompile"; mkdir -p "$out"
Sources(){ (cd Assets && find . -name '*.cs' -path "$1" | grep "$2" "/Editor/"; cd "$mine" && find . -name '*.cs' | grep "$2" "/Editor/") | sort -u | while read -r f; do
    if [ -f "$mine/$f" ]; then cygpath -m "$mine/$f"; else echo "Assets/${f#./}"; fi; done | sed 's/.*/"&"/'; }
Make(){ # name, grep flag, reference to replace
    grep -vE '^-(out|refout):|^"?Assets/.*\.cs"?$' "$from/$1.rsp" | sed "s|\"$from/Assembly-CSharp.ref.dll\"|\"$out/Assembly-CSharp.dll\"|" > "$out/$1.rsp"
    Sources '*' "$2" >> "$out/$1.rsp"
    "$sdk/dotnet.exe" "$csc" -noconfig "@$out/$1.rsp" "-out:$out/$1.dll" | grep -E "error|Error" | sort -u > "$out/$1.txt"
    echo "$1: $(grep -c '^"' "$out/$1.rsp") files, $(grep -c . "$out/$1.txt") errors"; head -20 "$out/$1.txt"; }
Make Assembly-CSharp -v
Make Assembly-CSharp-Editor -e
