#!/bin/bash
# One at a time in the open editor. editor.sh take <who> waits until it is free, editor.sh give <who> gives it back, editor.sh who tells.
# Take it before anything is written in Assets and before anything plays; give it back only when everything compiles.
lock="$(cd "$(dirname "$0")/.." && pwd)/Drafts/.editor"
case "$1" in
  take) for i in $(seq 1 110); do mkdir "$lock" 2>/dev/null && { echo "$2 $(date +%T)" > "$lock/who"; echo "yours"; exit 0; }; [ "$(cut -d' ' -f1 "$lock/who" 2>/dev/null)" = "$2" ] && { echo "already yours"; exit 0; }; sleep 5; done; echo "NOT YOURS, still: $(cat "$lock/who")"; exit 1 ;;
  give) [ "$(cut -d' ' -f1 "$lock/who" 2>/dev/null)" = "$2" ] && rm -rf "$lock" && echo "given back" || { echo "not yours"; exit 1; } ;;
  who) cat "$lock/who" 2>/dev/null || echo "free" ;;
esac
