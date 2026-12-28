#!/bin/bash
# Two real exes on this computer, a host and a guest: the things and the shop, and what is left of it when somebody dies, is caught or leaves in the middle. See Assets/Scripts/Night/TryTwoItems.cs.
# First: bash AgentScripts/exe.sh build release
#   night-items.sh          one line CASE for each: OK or WRONG with what both saw. Pictures and logs: Temp/Shots/nightexe_*
# Everything else is night-exe.sh: its port, its settings, and it ends with 0 only when everything is right. At most fourteen minutes.
cd "$(dirname "$0")/.." || exit 1
PLAN=items MOST="${MOST:-840}" WIDE="${WIDE:-960}" HIGH="${HIGH:-540}" bash AgentScripts/night-exe.sh; code=$?
echo "== the cases"
tr -d '\r' < "Temp/Shots${SLOT:+/slot$SLOT}/nightexe_host.log" | grep "^NIGHT CASE" | cut -c7-
exit $code
