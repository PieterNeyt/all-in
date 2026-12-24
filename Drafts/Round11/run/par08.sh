#!/bin/bash
# After the trials of build08.sh: test exe, then the two-player test beside the real build, then four players. Log: Temp/par08.log
cd "$(dirname "$0")/../../.."; exec > Temp/par08.log 2>&1
for i in $(seq 400); do grep -qE "TRIALS DONE|RUN STOPPED" Temp/build08_run.log && break; sleep 3; done
grep -q "TRIALS DONE" Temp/build08_run.log || { echo "build08 stopped"; exit 1; }
date +%T; parts="$(cat Drafts/Round11/parts3.txt)"; for r in repair1 repair2; do [ -f Drafts/Round11/$r/READY ] && parts="$parts $r"; done; echo "parts: ...${parts: -60}"
echo "$parts" > Drafts/Round11/parts.txt; node Drafts/Round11/merge.js $parts | tail -3 | cut -c1-200
bash AgentScripts/go.sh > Temp/go.txt; cut -c1-600 Temp/go.txt; grep -q "failed: false" Temp/go.txt || { echo "PAR STOPPED at compile"; exit 1; }
date +%T; bash AgentScripts/exe.sh build release | cut -c1-400 | tail -3
date +%T; bash AgentScripts/night-exe.sh > Temp/par08_two.txt 2>&1 & two=$!
if tasklist | grep -q "^All In.exe"; then echo "ALL IN IS OPEN: real build waits"; else bash Drafts/Round11/run/build08.sh exe; tail -6 Temp/build08_exe.log | cut -c1-250; fi
wait $two; echo "$(date +%T) two players:"; tail -30 Temp/par08_two.txt | cut -c1-220
bash AgentScripts/night-four.sh 4 > Temp/par08_four.txt 2>&1; echo "$(date +%T) four players:"; tail -40 Temp/par08_four.txt | cut -c1-220
echo "$(date +%T) PAR DONE"
