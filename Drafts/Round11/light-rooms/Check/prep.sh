#!/bin/bash
# prep.sh before|after: the frozen game with all parts of Round11 and triangles; "after" puts our own blocks on top. Before is made once: remove its folder to take new work of the other parts.
here="$(cd "$(dirname "$0")" && pwd -W)"; r="$(cd "$here/../.." && pwd -W)"; root="$(cd "$r/../.." && pwd -W)"; out="$(cygpath -m "${TEMP:-/tmp}")/lightrooms"; copy="$out/$1"
put() { if [ -f "$1/FIXES.md" ]; then (cd "$copy" && node "$root/AgentScripts/fixes.js" "$1/FIXES.md" really) > "$out/said.txt" || { echo "== $1"; cat "$out/said.txt"; exit 1; }; fi; [ -d "$1/Assets" ] && cp -r "$1/Assets/." "$copy/Assets/"; true; }
rm -rf "$copy"; mkdir -p "$copy/Assets"
if [ "$1" = before ]; then
  cp -r "$r/Base/Assets/Editor" "$r/Base/Assets/Scripts" "$copy/Assets/"; cp -r "$r/Contract/Assets/." "$copy/Assets/"
  for p in castle net night loot rooms-a gerald demon hunter rooms-b rooms-bath rooms-chairs rooms-dining light ../Round10/triangles; do put "$r/$p"; done
else
  cp -r "$out/before/Assets" "$copy/"; put "$here/.."
fi
