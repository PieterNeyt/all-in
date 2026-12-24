#!/bin/bash
# Build 2: merge and compile, everything made again, one look and the trials. Output: Temp/second_run.log. second.sh [night.sh step, all when nothing is said]
cd "$(dirname "$0")/../../.."; exec > Temp/second_run.log 2>&1
D=Drafts/Round11; stop(){ echo "$(date +%T) RUN STOPPED at $1"; exit 1; }
cp $D/parts2.txt $D/parts.txt; cat $D/parts.txt; date +%T
node $D/merge.js $(cat $D/parts.txt) | tail -4; [ "${PIPESTATUS[0]}" = 0 ] || stop merge
cp $D/tests/AgentScripts/*.cs $D/duo/AgentScripts/night-exe.sh $D/four/AgentScripts/night-four.sh $D/hiding/AgentScripts/* $D/fast/AgentScripts/NightCost.cs $D/frame/AgentScripts/NightHitch.cs AgentScripts/
bash AgentScripts/go.sh | tee Temp/go.txt | cut -c1-900; grep -q "failed: false" Temp/go.txt || stop compile
bash AgentScripts/night.sh "${1:-all}"; grep -E "^[0-9:]{8} |torn" Temp/night.log | cut -c1-120; tail -1 Temp/night.log | grep -q "NIGHT DONE" || { tail -8 Temp/night.log; stop night; }
bash AgentScripts/night-look.sh | tail -5
bash AgentScripts/night-loop.sh > Temp/last_loop.txt; tail -6 Temp/last_loop.txt
bash AgentScripts/night-loop.sh hunter | tail -4
echo "$(date +%T) RUN DONE"
