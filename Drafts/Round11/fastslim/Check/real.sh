#!/bin/bash
# real.sh: compiles the editor code as Unity did last, with the files of this folder in place, against the real DLLs. Wants no errors.
here="$(cd "$(dirname "$0")" && pwd -W)"; cd "$here/../../../.."; out="$(cygpath -m "${TEMP:-/tmp}")/fastslim/real"; u="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data"; mine=Drafts/Round11/fastslim/Assets/Editor/Models; mkdir -p "$out"
grep -v "^[/-]out\|^[/-]refout\|^[/-]analyzer\|^[/-]additionalfile" Library/Bee/artifacts/1900b0aE.dag/Assembly-CSharp-Editor.rsp | sed -E "s#Assets/Editor/Models/(Slim|Model|Sculpt)\.cs#$mine/\1.cs#" > "$out/editor.rsp"
echo "\"$mine/SlimRing.cs\"" >> "$out/editor.rsp"
DOTNET_CLI_HOME="$out/home" "$u/DotNetSdk/dotnet.exe" "$(ls "$u"/DotNetSdk/sdk/*/Roslyn/bincore/csc.dll)" "@$out/editor.rsp" "-out:$out/Editor.dll" 2>&1 | grep -E "error|fastslim" | head -20
[ -f "$out/Editor.dll" ] && ls -l "$out/Editor.dll"
