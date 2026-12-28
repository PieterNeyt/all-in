#!/bin/bash
# Two real exes on this computer, a host and a guest: ten kinds of trouble with the tasks for two, most of them with the host and with the guest at work. See Assets/Scripts/Night/NightTasks.cs.
#   night-tasks.sh build    makes the test build first (exe.sh build release)
#   night-tasks.sh          with the build that is there
# At the end per case OK or WRONG, with what the host and the guest saw. Both sides of what went wrong: Temp/Shots/nightexe_*_wrong_*.png
# It stops by itself within twenty minutes. Everything else is night-exe.sh: its port, its settings and its logs.
cd "$(dirname "$0")/.." || exit 1
if [ "$1" = build ]; then bash AgentScripts/exe.sh build release || exit 1; fi
S="Temp/Shots${SLOT:+/slot$SLOT}"; mkdir -p "$S"
all=$S/night_tasks.txt
PLAN=tasks MOST="${MOST:-1200}" WIDE="${WIDE:-960}" HIGH="${HIGH:-540}" bash AgentScripts/night-exe.sh > "$all"; code=$?
awk -v all="$all" '
    /^== host/  { side = "host" }
    /^== guest/ { side = "guest" }
    /^  (OK   |WRONG) [0-9]/ {
        verdict = substr($0, 3, 5); rest = substr($0, 9); cut = index(rest, ": "); name = substr(rest, 1, cut - 1)
        if (!(name in known)) { known[name] = 1; order[++n] = name }
        if (verdict == "WRONG") wrong[name] = 1
        said[name, side] = verdict " " substr(rest, cut + 2, 400)
        next
    }
    /^  (OK   |  )/ { next }
    { print }
    END {
        for (i = 1; i <= n; i++) {
            name = order[i]
            if (!((name, "host") in said) || !((name, "guest") in said)) wrong[name] = 1
            if (name in wrong) bad++
            print ((name in wrong) ? "WRONG  " : "OK     ") name
            print "         host   " (((name, "host") in said) ? said[name, "host"] : "never came here")
            print "         guest  " (((name, "guest") in said) ? said[name, "guest"] : "never came here")
        }
        print n + 0 " cases, " bad + 0 " wrong; everything they said: " all
    }' "$all"
exit $code
