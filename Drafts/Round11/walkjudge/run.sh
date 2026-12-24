#!/bin/bash
here="$(cd "$(dirname "$0")" && pwd -W)"; part=$1 fix=$2; shift 2; out="$(cygpath -m "${TEMP:-/tmp}")/round11/judge-$part$fix"; export MOVES="$out/copy/Assets/Resources"; mkdir -p "$here/pics/$fix"
"C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe" "$out/bin/$([ $part = friends ] && echo Draw || echo Look).dll" "$here/pics/$fix" "$@"
