#!/bin/bash
# Three or four real exes on this computer, a host and guests, play two nights together and compare what they see.
# First: bash AgentScripts/exe.sh build release
#   night-four.sh [3|4]     4 when nothing is said. Pictures, logs and what they compared: Temp/Shots/nightfour_<number>*, 0 is the host
# Small windows and the lowest quality: it says nothing about speed. Stops by itself within five minutes. Ends with 0 only when everything is right.
# Has the port of night-exe.sh (7787), so not both at once. Only stops what it started: All In itself can stay open.
cd "$(dirname "$0")/.." || exit 1
count="${1:-4}"; case "$count" in 3|4) ;; *) sed -n 2,7p "$0"; exit 1 ;; esac
root="$(pwd -W)"; shots="$root/Temp/Shots"; mkdir -p Temp/Shots
exe="${EXE:-Temp/TryAll/All In Tour.exe}"; port=7787; most=300
[ -f "$exe" ] || { echo "first: exe.sh build release"; exit 1; }
echo "the exe of $(date -r "$exe" '+%H:%M'), $count copies"
taken=$(netstat -ano -p UDP | tr -d '\r' | awk -v p=":$port" '$2 ~ p "$" { print $NF; exit }')
[ -z "$taken" ] || { echo "NIGHT FOUR NOT OK: port $port is taken by process $taken, most likely another test. Nothing was started or stopped."; exit 1; }
bad='is corrupted!|Position out of bounds|^Crash!!!|A crash has been intercepted|serialization layout|^([A-Za-z_]+[.])*[A-Za-z]*Exception(:|$)'
pids=()
# Only what was started here.
trap 'kill "${pids[@]}" 2>/dev/null' EXIT
find Temp/Shots -maxdepth 1 -name "nightfour_*" -delete

runs() { kill -0 "${pids[$1]}" 2>/dev/null; }
running() { local n=0 i; for i in "${!pids[@]}"; do runs "$i" && n=$((n + 1)); done; echo $n; }

tell() { # number exit
    local log="Temp/Shots/nightfour_$1.log"
    echo "== number $1 (exit $2, $log)"
    [ -f "$log" ] || { echo "  it wrote no log"; return 1; }
    # Of every different error the lines after it, that say where.
    tr -d '\r' < "$log" | awk -v bad="$bad" '
        /^NIGHT / { print "  " substr($0, 7, 700); left = 0; next }
        $0 ~ bad  { left = seen[$0]++ ? 0 : 8; if (left) print "  ERROR " substr($0, 1, 400); next }
        left > 0  { if ($0 == "") left = 0; else { print "        " substr($0, 1, 200); left-- } }'
    [ "$2" = 0 ] && grep -q "^NIGHT EXE OK" "$log" && ! tr -d '\r' < "$log" | grep -qE "$bad"
}

SECONDS=0
# One after the other: the next one when this one is on the network.
for ((i = 0; i < count; i++)); do
    "$exe" -logFile "$shots/nightfour_$i.log" -screen-fullscreen 0 -screen-width 640 -screen-height 360 -four $i $count "$shots" >/dev/null 2>&1 &
    pids+=($!)
    while runs $i && [ $SECONDS -lt 150 ] && ! grep -q "^NIGHT on the network" "Temp/Shots/nightfour_$i.log" 2>/dev/null; do sleep 1; done
    grep -q "^NIGHT on the network" "Temp/Shots/nightfour_$i.log" 2>/dev/null || { echo "number $i never came on the network, so the rest was not started"; kill "${pids[@]}" 2>/dev/null; break; }
done
# When one of them is gone the others have 30 s to say what they saw.
last=0
while [ "$(running)" -gt 0 ]; do
    [ $last = 0 ] && [ "$(running)" -lt ${#pids[@]} ] && last=$((SECONDS + 30))
    if [ $SECONDS -ge $most ] || { [ $last -gt 0 ] && [ $SECONDS -ge $last ]; }; then
        echo "$(running) were stopped by the script after $SECONDS s"; kill "${pids[@]}" 2>/dev/null; break
    fi
    sleep 1
done
right=0
for i in "${!pids[@]}"; do wait "${pids[$i]}"; tell "$i" $? && right=$((right + 1)); done
if [ $right = $count ]; then echo "NIGHT FOUR OK in $SECONDS s: all $count saw the same"; else echo "NIGHT FOUR NOT OK after $SECONDS s: $right of $count right"; exit 1; fi
