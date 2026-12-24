#!/bin/bash
# The last build: merge parts3, make what is new (run/make3.txt, one C# eval a line), trials. "build08.sh exe" makes the real build and the zip.
cd "$(dirname "$0")/../../.."; D=Drafts/Round11; stop(){ echo "$(date +%T) RUN STOPPED at $1"; exit 1; }
if [ "$1" = exe ]; then
  exec > Temp/build08_exe.log 2>&1
  tasklist | grep -q "^All In.exe" && stop "ALL IN IS OPEN"
  unity command --project-path . script run --file AgentScripts/ForFriends.cs --entry ForFriends.Make --timeout 1800 </dev/null 2>&1 | tee Temp/make.txt | cut -c1-600 | head -4
  grep -q Succeeded Temp/make.txt || stop build
  bash AgentScripts/exe.sh players
  cp $D/join/HELP.txt "Build/All In/HELP.txt"; cat $D/mocap/CREDITS.txt >> "Build/All In/HELP.txt"
  (cd Build && rm -f "All In.zip" && /c/Windows/System32/tar.exe -a -c -f "All In.zip" --exclude "*DontShip*" "All In"; ls -la "All In.zip")
  echo "$(date +%T) RUN DONE"; exit
fi
exec > Temp/build08_run.log 2>&1
E(){ for try in 1 2; do said=$(unity command --project-path . script eval --timeout 1200 "$1" </dev/null 2>&1 | sed 's/\\n/\n/g' | grep -vE "^(diagnostics|compileMs|executeMs|assemblyName|entry)"); echo "$(date +%T) $said" | cut -c1-300 | tail -4; echo "$said" | grep -q "Failed to execute command" || break; sleep 20; done; ! echo "$said" | grep -qiE "exception|failed to execute|status: (failed|error)|error CS"; }
cp $D/parts3.txt $D/parts.txt; date +%T; node $D/merge.js $(cat $D/parts.txt) > Temp/merge3.txt; ok=$?; grep -vE " 0 miss" Temp/merge3.txt | tail -8; [ $ok = 0 ] || stop merge
for part in ../Round12/together hiding2 seamless dread tied turn warm; do [ -d $D/$part/AgentScripts ] && cp $D/$part/AgentScripts/* AgentScripts/; done
bash AgentScripts/go.sh | tee Temp/go.txt | cut -c1-900; grep -q "failed: false" Temp/go.txt && grep -qE "status: (completed|up_to_date)" Temp/go.txt || stop compile
while IFS= read -r line <&9; do line="${line%$'\r'}"; case "$line" in ''|'#'*) echo "$line";; *) echo "> $line" | cut -c1-160; E "$line" || stop "$line";; esac; done 9< $D/run/make3.txt
bash AgentScripts/night-look.sh 2>&1 | tail -5 | cut -c1-250
bash AgentScripts/night-tools.sh > Temp/tools.txt 2>&1; grep -E "^(WRONG|NIGHT)|message" Temp/tools.txt | cut -c1-230
bash AgentScripts/night-loop.sh 2>&1 | tail -30 | cut -c1-200
bash AgentScripts/night-loop.sh hunter 2>&1 | tail -4 | cut -c1-200
echo "$(date +%T) TRIALS DONE"
