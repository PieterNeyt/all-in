#!/bin/bash
# prep.sh before|after|both: the merged game; after = with this part, both = with light-rooms and then this part.
here="$(cd "$(dirname "$0")" && pwd -W)"; r="$(cd "$here/../.." && pwd -W)"; root="$(cd "$r/../.." && pwd -W)"; out="$(cygpath -m "${TEMP:-/tmp}")/lookgallery"; copy="$out/$1"
rm -rf "$copy"; mkdir -p "$copy/Assets"; cp -r "$r/Merged/Assets/Editor" "$r/Merged/Assets/Scripts" "$copy/Assets/"
cp "$r/Contract/Assets/Scripts/Night/HidePlace.cs" "$copy/Assets/Scripts/Night/"
put() { (cd "$copy" && node "$root/AgentScripts/fixes.js" "$1/FIXES.md" really | tee "$out/said.txt" | tail -4; grep -q WRITTEN "$out/said.txt") || exit 1; [ -d "$1/Assets" ] && cp -r "$1/Assets/." "$copy/Assets/"; }
[ "$1" = both ] && put "$r/light-rooms"
[ "$1" != before ] && put "$here/.."; true
