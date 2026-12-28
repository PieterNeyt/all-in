#!/bin/bash
# The real exe, outside the Editor.
#   exe.sh build [release]   makes the test build in Temp/TryAll (release: without development, like the players get)
#   exe.sh players [exe]     only starts the exe of the players, waits until its window answers and stops it
cd "$(dirname "$0")/.." || exit 1
root="$(pwd -W)"; mkdir -p Temp/Shots
tour="Temp/TryAll/All In Tour.exe"; mode="$1"
pids=()
# Only what was started here.
trap 'for p in "${pids[@]}"; do kill "$p" 2>/dev/null; done' EXIT
bad='is corrupted!|Position out of bounds|^Crash!!!|A crash has been intercepted|serialization layout|^([A-Za-z_]+[.])*[A-Za-z]*Exception(:|$)|^TOUR (wrong|STOPPED)'

start() { # exe log arguments: runs behind, its pid is in $!
    local exe="$1" log="$2"; shift 2; rm -f "$log"
    "$exe" -logFile "$root/$log" "$@" >/dev/null 2>&1 &
    pids+=($!)
}

case "$mode" in
build)
    [ "$2" = release ] && dev=false || dev=true
    unity command --project-path . script run --file AgentScripts/TourBuild.cs --entry TourBuild.Make --args "[$dev]" --timeout 1800 </dev/null | grep -vE "^(diagnostics|compileMs|executeMs|assembly)"
    [ -f "$tour" ] || { echo "no build"; exit 1; } ;;
players)
    exe="${2:-Build/All In/All In.exe}"; log=Temp/Shots/exe_players.log
    [ -f "$exe" ] || { echo "no $exe"; exit 1; }
    # No screen arguments: Unity would keep them for the next time that somebody plays.
    start "$exe" "$log"
    sleep 2; win=$(cat "/proc/${pids[0]}/winpid")
    # The build of the players says nothing about its menu, so: past the start of the engine, and its window answers for ten seconds in a row.
    said=$(powershell -NoProfile -Command '$n = 0; for ($i = 0; $i -lt 60 -and $n -lt 10; $i++) { Start-Sleep 1; $p = Get-Process -Id '"$win"' -ErrorAction SilentlyContinue; if (!$p) { "gone after $i s"; exit }; if ($p.MainWindowHandle -ne 0 -and $p.Responding) { $n++ } else { $n = 0 } }; if ($n -ge 10) { "answers after $($i - 10) s, $([int]($p.WorkingSet64 / 1MB)) MB" } else { "no window that answers" }' | tr -d '\r')
    if [[ "$said" == answers* ]] && grep -q "Finished resetting the current domain" "$log" && ! grep -qE "$bad" "$log"; then echo "PLAYERS OK: $said"; else echo "PLAYERS NOT OK: $said"; grep -E "$bad" "$log" | head -5; exit 1; fi ;;
*) sed -n 2,4p "$0"; exit 1 ;;
esac
