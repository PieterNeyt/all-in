#!/bin/bash
# Waits until the outside compile of parts2 is good and Unity is quiet, then makes 0.7.0.
cd "$(dirname "$0")/../../.."; out="$1"
for i in $(seq 120); do grep -qiE "error|[1-9][0-9]* miss" "$out" && { echo "OUTSIDE COMPILE NOT GOOD"; grep -iE "error|miss" "$out" | cut -c1-300 | head; grep -qE "\b0 (errors|Error)" "$out" || exit 1; break; }; grep -qE "\b0 (errors|Error)" "$out" && break; sleep 5; done
quiet=0
for i in $(seq 200); do
  title=$(powershell -NoProfile -c "(Get-Process -Id 28304).MainWindowTitle")
  if echo "$title" | grep -qiE "busy|compiling|building|importing" || [ -z "$title" ]; then quiet=0; else quiet=$((quiet+1)); fi
  [ $quiet -ge 3 ] && break; sleep 4
done
echo "$(date +%T) Unity: $title"; [ $quiet -ge 3 ] || { echo "UNITY STAYS BUSY"; exit 1; }
bash Drafts/Round11/run/build07.sh; tail -40 Temp/build07_run.log | cut -c1-250
