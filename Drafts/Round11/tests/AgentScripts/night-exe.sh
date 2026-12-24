#!/bin/bash
# Two real exes on this computer, a host and a guest, play two nights together and compare what they see.
# First: bash AgentScripts/exe.sh build (with the scene Night in the build settings, that NightSetup does).
#   night-exe.sh            pictures, logs and what they compared: Temp/Shots/nightexe_*
# Stops by itself within ten minutes. Ends with 0 only when everything is right.
cd "$(dirname "$0")/.." || exit 1
root="$(pwd -W)"; shots="$root/Temp/Shots"; mkdir -p Temp/Shots
exe="Temp/TryAll/All In Tour.exe"; [ -f "$exe" ] || { echo "first: exe.sh build"; exit 1; }
bad='is corrupted!|Position out of bounds|^Crash!!!|A crash has been intercepted|serialization layout'
pids=()
# Only what was started here.
trap 'for p in "${pids[@]}"; do kill "$p" 2>/dev/null; done' EXIT
find Temp/Shots -maxdepth 1 -name "nightexe_*" -delete

go() { "$exe" -logFile "$shots/nightexe_$1.log" -screen-fullscreen 0 -screen-width ${WIDE:-1280} -screen-height ${HIGH:-720} -night "$1" "$shots" >/dev/null 2>&1 & pids+=($!); }

await() { # pid seconds
    for ((i = 0; i < $2; i++)); do kill -0 "$1" 2>/dev/null || { wait "$1"; return $?; }; sleep 1; done
    kill "$1"; wait "$1" 2>/dev/null; return 124
}

tell() { # role exit
    local log="Temp/Shots/nightexe_$1.log"
    echo "== $1 (exit $2, $log)"
    tr -d '\r' < "$log" | grep -E "^NIGHT |$bad" | sed 's/^NIGHT /  /' | cut -c1-600
    [ "$2" = 0 ] && grep -q "^NIGHT EXE OK" "$log" && ! grep -qE "$bad" "$log"
}

go host
for i in $(seq 1 120); do grep -q "^NIGHT on the network" Temp/Shots/nightexe_host.log 2>/dev/null && break; kill -0 "${pids[0]}" 2>/dev/null || break; sleep 1; done
go guest
await "${pids[1]}" 560; guest=$?
await "${pids[0]}" 40; host=$?
tell host $host; a=$?; tell guest $guest; b=$?
[ $a = 0 ] && [ $b = 0 ] && echo "NIGHT EXE OK: both saw the same" || { echo "NIGHT EXE NOT OK"; exit 1; }
