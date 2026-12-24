#!/bin/bash
# try.sh <name> <sed ...>: the stairs with one change
here="$(cd "$(dirname "$0")" && pwd -W)"; n=$1; shift; f="$here/../Assets/Scripts/Night/DemonGait.cs"; cp "$BASE/Assets/Scripts/Night/DemonGait.cs" "$f"; for s in "$@"; do sed -i "$s" "$f"; done
echo "== $n"; timeout 60 bash "$here/look.sh" "$TEMP/hand" stairs 2>&1 | grep "stairs\|rror" | sed -E 's/^(.{34})(.{34}).{35}/\1\2/;s/legs .*both up/both/;s/grip.*bob/bob/' | cut -c1-200
