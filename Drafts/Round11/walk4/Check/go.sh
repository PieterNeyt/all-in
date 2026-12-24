#!/bin/bash
# go.sh [picture names]: the numbers of walk2, short.
here="$(cd "$(dirname "$0")" && pwd -W)"; export TEMP=C:/Users/neytp/AppData/Local/Temp/claude/s/326840413657/scratchpad/mocaptmp BASE=C:/Users/neytp/UnityProjects/Hotel
timeout 100 bash "$here/look.sh" "$here/../Pictures/after" paces "$@" > "$here/after.log" 2>&1; bash "$here/show.sh" "$here/after.log" | sed 's/longest//;s/both forward/fwd/;s/arms with legs/arms/;s/grip 0//'
