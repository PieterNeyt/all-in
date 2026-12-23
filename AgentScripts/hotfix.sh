#!/bin/bash
# Builds one scene alone and starts it, then the players' version. Output: Temp/hotfix.log
cd "$(dirname "$0")/.."; exec > Temp/hotfix.log 2>&1; U="unity command --project-path ."
echo "$(date +%T) scripts without a file:"; grep -c '^--- !u!115 ' Assets/Scenes/*.unity | grep -v ":0"
if tasklist | grep -qi "all in.exe"; then echo "A GAME IS OPEN, not built"; exit; fi
$U script run --file AgentScripts/ForFriends.cs --entry ForFriends.Make --timeout 590 </dev/null | cut -c1-500 | head -5
cd Build && rm -f "All In.zip" && /c/Windows/System32/tar.exe -a -c -f "All In.zip" --exclude "*DontShip*" "All In"; ls -la "All In.zip"; cd ..
rm -f Temp/exe.log; "Build/All In/All In.exe" -screen-fullscreen 0 -screen-width 800 -screen-height 450 -logFile "$(cygpath -w $PWD/Temp/exe.log)" >/dev/null & P=$!; sleep 15; kill -0 $P 2>/dev/null && echo "EXE STILL RUNS" || echo "EXE STOPPED"; taskkill //PID $(cat /proc/$P/winpid) //F
grep -iE "corrupt|bounds|^crash|exception" Temp/exe.log | grep -v AndLogException | head -5; echo "$(date +%T) HOTFIX DONE"
