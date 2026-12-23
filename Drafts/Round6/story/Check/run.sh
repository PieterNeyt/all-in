#!/bin/bash
# Compiles all scripts of the game, and then those of the editor, with the drafts of the folders that are named in place of the originals. check: run.sh story [friends ...]
here="$(cd "$(dirname "$0")" && pwd -W)"
root="$(cd "$here/../../../.." && pwd -W)"
out="$(cygpath -m "${TEMP:-/tmp}")/storycheck"
export DOTNET_CLI_HOME="$out/home" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
node "$here/list.js" "$root" "$out" "${@:-story}" || exit 1
unity="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data"
csc="$(find "$unity/DotNetSdk" -name csc.dll | head -1)"
for part in Assembly-CSharp Assembly-CSharp-Editor; do
    "$unity/DotNetSdk/dotnet.exe" "$csc" -noconfig "@$out/$part.rsp" | grep -E "error|warning" | sort -u
    test -f "$out/$part.dll" && echo "$part compiled"
done
