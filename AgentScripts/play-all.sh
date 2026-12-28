#!/bin/bash
# Plays tests one after the other, each in its own turn on the graphics chip. play-all.sh "<command>" ...   Output: Temp/play.log
cd "$(dirname "$0")/.." || exit 1; root="$PWD"; exec > Temp/play.log 2>&1
for what in "$@"; do
  slot=""; until [ -n "$slot" ]; do for n in 1 2; do mkdir "$root/Drafts/.draw$n" 2>/dev/null && { slot="$root/Drafts/.draw$n"; break; }; done; [ -n "$slot" ] || sleep 1; done
  trap 'rm -rf "$slot"' EXIT
  ( while [ -d "$slot" ] && kill -0 $$ 2>/dev/null; do touch "$slot"; sleep 60; done ) & keep=$!
  echo "######## $what $(date +%T)"; bash -c "$what" 2>&1 | sed 's/\\n/\n/g' | cut -c1-320 | head -90
  kill $keep 2>/dev/null; rm -rf "$slot"; trap - EXIT
done
echo "END $(date +%T)"
