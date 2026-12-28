#!/bin/bash
# Two real exes on this computer, a host and a guest: nine cases of the last day, see Assets/Scripts/Night/TryTwoLastDay.cs. About ten minutes, at most sixteen.
#   two-lastday.sh build    makes the test build first
#   two-lastday.sh          with the build that is there
# Says of every case OK or WRONG with what both saw. Everything: Temp/Shots/lastday_all.txt. Pictures of a case that is wrong: Temp/Shots/nightexe_<host|guest>_*_case_<number>.png
cd "$(dirname "$0")/.." || exit 1
S="Temp/Shots${SLOT:+/slot$SLOT}"; mkdir -p "$S"; all=$S/lastday_all.txt
if [ "$1" = build ]; then bash AgentScripts/exe.sh build release || exit 1; fi
PLAN=lastday MOST="${MOST:-960}" WIDE="${WIDE:-960}" HIGH="${HIGH:-540}" bash AgentScripts/night-exe.sh > "$all" 2>&1; code=$?
said() { tr -d '\r' < "$S/nightexe_$1.log" 2>/dev/null | grep -E "^NIGHT (OK   |WRONG) case $2,"; }
for n in 1 2 3 4 5 6 7 8 9; do
    host=$(said host $n); guest=$(said guest $n)
    # These have two parts.
    case $n in 1|3|6|8) parts=2 ;; *) parts=1 ;; esac
    if printf '%s\n' "$host" "$guest" | grep -q "^NIGHT WRONG"; then echo "== $n WRONG"; ls "$S"/nightexe_*_case_$n.png 2>/dev/null | sed 's/^/   /'
    elif [ "$(printf '%s\n' "$host" "$guest" | grep -c "^NIGHT OK")" != $((2 * parts)) ]; then echo "== $n NOT PLAYED TO THE END"
    else echo "== $n OK"; fi
    [ -n "$host" ] && echo "$host" | sed 's/^NIGHT /   host  /'
    [ -n "$guest" ] && echo "$guest" | sed 's/^NIGHT /   guest /'
done
echo "== the rest"
grep -E "^  (WRONG|STOPPED|MENDED|ERROR)|^(the|first)" "$all" | grep -vE "^  WRONG case" | cut -c1-400
tail -1 "$all"; exit $code
