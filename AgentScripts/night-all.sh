#!/bin/bash
# All trials with two real exes, a few pairs beside each other, and at the end one table with OK or WRONG for every case. First: bash AgentScripts/exe.sh build release
#   night-all.sh                      cases, tasks, items, lastday and woods, in three slots
#   night-all.sh items "cases 5 7"    only these; also end, two and exe (the three nights of night-exe.sh)
# SLOTS=2 for a slower computer. EXE=<exe> for another one than Temp/TryAll.
# Table: Temp/Shots/all/table.txt. Of every trial what it said, its logs and its pictures: Temp/Shots/all/<trial>/. Ends with 0 only when everything is OK.
cd "$(dirname "$0")/.." || exit 1
all=Temp/Shots/all; slots="${SLOTS:-3}"; export WIDE=640 HIGH=360

# Script and most seconds. Beside others it gets half more, as in Slot.Longer.
of() { case "$1" in
    cases) echo "night-cases 2400" ;; tasks) echo "night-tasks 1200" ;; items) echo "night-items 840" ;; lastday) echo "two-lastday 960" ;;
    woods) echo "night-woods 1160" ;; end) echo "night-end 3000" ;; two) echo "night-two 420" ;; exe) echo "night-exe 570" ;; esac; }

# The longest first. The cases in three parts: every one of them begins a new game.
if [ $# -gt 0 ]; then jobs=("$@"); else jobs=("cases 5" "cases 0 7" "tasks" "items" "cases 1 2 3 4 6 8" "lastday"); [ -f AgentScripts/night-woods.sh ] && jobs+=("woods") || echo "woods is not in this branch"; fi
for job in "${jobs[@]}"; do script=$(of "${job%% *}"); [ -n "$script" ] && [ -f "AgentScripts/${script% *}.sh" ] || { echo "there is no trial $job"; exit 1; }; done
rm -rf "$all"; mkdir -p "$all"

rows() { # trial folder exit: a line OK or WRONG for every case
    local host="$2/nightexe_host.log" n
    case "$1" in
    tasks) grep -E "^(OK   |WRONG)  " "$2/said.txt" ;;
    lastday) sed -nE 's/^== ([0-9]) OK$/OK     case \1/p; s/^== ([0-9]) (WRONG|NOT PLAYED.*)$/WRONG  case \1 (\2)/p' "$2/said.txt" ;;
    *) tr -d '\r' < "$host" 2>/dev/null | sed -nE 's/^NIGHT CASE (([0-9][^ ]*) )?(OK|WRONG) ([^|]*).*/\3 \2 \4/p' | awk '!seen[$0]++ { r = $1; $1 = ""; printf "%-6s%s\n", r, $0 }' ;;
    esac
    # Also what went wrong between the cases, or stopped it halfway.
    [ "$3" = 0 ] && echo "OK     the whole trial" || echo "WRONG  the whole trial: $(grep -hE "NIGHT EXE NOT OK|^the (host|guest) |^  STOPPED" "$2/said.txt" | tr -d '\r' | sort -u | cut -c1-150 | paste -sd';')"
}

work() { # slot
    local i job name script most folder begun code
    for i in "${!jobs[@]}"; do
        # Whoever makes the folder has the trial.
        job="${jobs[$i]}"; name="${job%% *}"; folder="$all/${job// /-}"
        mkdir "$folder" 2>/dev/null || continue
        read -r script most <<< "$(of "$name")"; begun=$SECONDS
        echo "$(date +%T) slot $1 begins $job"
        # Only the cases and the woods have numbers.
        SLOT=$1 MOST=$((most * 3 / 2)) bash "AgentScripts/$script.sh" $([ "$job" = "$name" ] || echo "${job#* }") > "$folder/said.txt" 2>&1; code=$?
        mv "Temp/Shots/slot$1"/* "$folder/" 2>/dev/null
        rows "$name" "$folder" $code | sed "s/^/$(printf '%-18s' "$job")/" > "$folder/rows.txt"
        echo "$(date +%T) slot $1 is done with $job after $((SECONDS - begun)) s: $(grep -c "WRONG" "$folder/rows.txt") wrong"
    done
}

for ((s = 1; s <= slots; s++)); do
    work $s &
    # Loading a game is the heaviest: not all at once.
    [ $s -lt "$slots" ] && sleep 20
done
wait
cat "$all"/*/rows.txt > "$all/table.txt"
echo; cat "$all/table.txt"
wrong=$(grep -cE "^.{18}WRONG" "$all/table.txt"); echo "$(grep -cE "^.{18}OK" "$all/table.txt") OK, $wrong wrong, in $((SECONDS / 60)) min"
[ "$wrong" = 0 ]
