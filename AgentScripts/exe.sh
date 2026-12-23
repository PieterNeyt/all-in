#!/bin/bash
# Tries the real exe, outside the Editor. Start builds first when something changed.
#   exe.sh build [release]   makes the test build in Temp/TryAll (release: without development, like the players get)
#   exe.sh solo [last]       one exe through all scenes until last: Castle, Dinner (standard) or Home
#   exe.sh two [last]        two exes on this computer, a host and a guest
#   exe.sh players [exe]     only starts the exe of the players, waits until its window answers and stops it
# STAY=8 stays longer in each scene. Pictures and logs: Temp/Shots/exe_*. Ends with 0 only when everything is right.
cd "$(dirname "$0")/.." || exit 1
root="$(pwd -W)"; shots="$root/Temp/Shots"; mkdir -p Temp/Shots
tour="Temp/TryAll/All In Tour.exe"; mode="$1"; last="${2:-Dinner}"; stay="${STAY:-5}"
pids=()
# Only what was started here.
trap 'for p in "${pids[@]}"; do kill "$p" 2>/dev/null; done' EXIT
bad='is corrupted!|Position out of bounds|^Crash!!!|A crash has been intercepted|serialization layout|^([A-Za-z_]+[.])*[A-Za-z]*Exception(:|$)|^TOUR (wrong|STOPPED)'

start() { # exe log arguments: runs behind, its pid is in $!
    local exe="$1" log="$2"; shift 2; rm -f "$log"
    "$exe" -logFile "$root/$log" "$@" >/dev/null 2>&1 &
    pids+=($!)
}

go() { start "$tour" "Temp/Shots/exe_$1.log" -screen-fullscreen 0 -screen-width ${WIDE:-1280} -screen-height ${HIGH:-720} -tour "$1" "$last" "$stay" "$shots"; }

# Seconds for all of it: a build that hangs says nothing by itself.
await() { # pid seconds
    for ((i = 0; i < $2; i++)); do kill -0 "$1" 2>/dev/null || { wait "$1"; return $?; }; sleep 1; done
    kill "$1"; wait "$1" 2>/dev/null; return 124
}

tell() { # role exit: each scene, and what went wrong in it
    local log="Temp/Shots/exe_$1.log"
    echo "== $1 (exit $2, $log)"
    tr -d '\r' < "$log" | awk -v bad="$bad" -v code="$2" '
        /^TOUR to /     { at = $3 }
        /^TOUR passed / { sub(/^TOUR passed /, ""); print "  passed  " $0; at = "after " at; next }
        /^TOUR EXE OK/  { ok = 1 }
        $0 ~ bad        { line = "  WRONG   " at ": " substr($0, 1, 220); if (!seen[line]++) print line; n++ }
        END {
            if (!ok) print "  STOPPED " (at == "" ? "before the menu" : at) (code == 124 ? ", took too long" : "")
            print (ok && !n && code == 0) ? "  EXE OK" : "  EXE NOT OK"
            exit !(ok && !n && code == 0)
        }'
}

case "$mode" in
build)
    [ "$2" = release ] && dev=false || dev=true
    unity command --project-path . script run --file AgentScripts/TourBuild.cs --entry TourBuild.Make --args "[$dev]" --timeout 1800 </dev/null | grep -vE "^(diagnostics|compileMs|executeMs|assembly)"
    [ -f "$tour" ] || { echo "no build"; exit 1; } ;;
solo|two)
    case "$last" in Start|Hall|Castle|Dinner|Cellar|Below|Escape|Home) ;; *) echo "unknown scene $last"; exit 1 ;; esac
    [ -f "$tour" ] || { echo "first: exe.sh build"; exit 1; }
    if [ "$mode" = solo ]; then
        find Temp/Shots -maxdepth 1 -name "exe_*.png" ! -name "exe_host_*" ! -name "exe_guest_*" -delete
        go solo; await "${pids[0]}" 900; tell solo $?; exit $?
    fi
    rm -f Temp/Shots/exe_{host,guest}_*.png
    go host
    for i in $(seq 1 180); do grep -q "^TOUR on the network" Temp/Shots/exe_host.log 2>/dev/null && break; kill -0 "${pids[0]}" 2>/dev/null || break; sleep 1; done
    go guest
    await "${pids[1]}" 900; guest=$?
    await "${pids[0]}" 150; host=$?
    tell host $host; a=$?; tell guest $guest; b=$?
    [ $a = 0 ] && [ $b = 0 ] && echo "TWO OK: together in every scene, both bodies" || { echo "TWO NOT OK"; exit 1; } ;;
players)
    exe="${2:-Build/All In/All In.exe}"; log=Temp/Shots/exe_players.log
    [ -f "$exe" ] || { echo "no $exe"; exit 1; }
    # No screen arguments: Unity would keep them for the next time that somebody plays.
    start "$exe" "$log"
    sleep 2; win=$(cat "/proc/${pids[0]}/winpid")
    # The build of the players says nothing about its menu, so: past the start of the engine, and its window answers for ten seconds in a row.
    said=$(powershell -NoProfile -Command '$n = 0; for ($i = 0; $i -lt 60 -and $n -lt 10; $i++) { Start-Sleep 1; $p = Get-Process -Id '"$win"' -ErrorAction SilentlyContinue; if (!$p) { "gone after $i s"; exit }; if ($p.MainWindowHandle -ne 0 -and $p.Responding) { $n++ } else { $n = 0 } }; if ($n -ge 10) { "answers after $($i - 10) s, $([int]($p.WorkingSet64 / 1MB)) MB" } else { "no window that answers" }' | tr -d '\r')
    if [[ "$said" == answers* ]] && grep -q "Finished resetting the current domain" "$log" && ! grep -qE "$bad" "$log"; then echo "PLAYERS OK: $said"; else echo "PLAYERS NOT OK: $said"; grep -E "$bad" "$log" | head -5; exit 1; fi ;;
*) sed -n 2,7p "$0"; exit 1 ;;
esac
