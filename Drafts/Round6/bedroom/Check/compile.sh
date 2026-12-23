#!/bin/bash
# Compiles all editor scripts as Unity does, with the bedroom of this folder: the new file and Bedroom.cs with FIXES.md in it.
here="$(cd "$(dirname "$0")" && pwd)"
out="$(cygpath -m "${TEMP:-/tmp}")/bedroomcompile"; mkdir -p "$out"
node "$here/make.mjs" "$out/src" || exit 1
cd "$here/../../../.."
sdk="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk"
csc="$(ls -d "$sdk"/sdk/*/Roslyn/bincore/csc.dll | head -1)"
from=Library/Bee/artifacts/1900b0aE.dag
Make(){ # name, own files
    grep -vE '^-(out|refout):|^"?Assets/.*\.cs"?$' "$from/$1.rsp" | sed "s|\"$from/Assembly-CSharp.ref.dll\"|\"$out/Assembly-CSharp.dll\"|" > "$out/$1.rsp"
    if [ "$1" = Assembly-CSharp ]; then find Assets -name '*.cs' | grep -v /Editor/; else find Assets -name '*.cs' | grep /Editor/ | grep -vE 'Models/Bedroom(Things)?\.cs$'; echo "$out/src/Bedroom.cs"; echo "$(cygpath -m "$here")/../Assets/Editor/Models/BedroomThings.cs"; fi | sed 's/.*/"&"/' >> "$out/$1.rsp"
    "$sdk/dotnet.exe" "$csc" -noconfig "@$out/$1.rsp" "-out:$out/$1.dll" | grep -E "error|warning.*Bedroom" | sort -u > "$out/$1.txt"
    echo "$1: $(grep -c '^"' "$out/$1.rsp") files, $(grep -c . "$out/$1.txt") errors"; head -20 "$out/$1.txt"; }
Make Assembly-CSharp
Make Assembly-CSharp-Editor
