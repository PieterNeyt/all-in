#!/bin/bash
# Two real exes on this computer in the woods behind the Glutton: together in the mouth, only one in it, midnight meanwhile, pulling, letting go, too late, leaving, and CONTINUE with an open mouth. See Assets/Scripts/Night/TryTwoWoods.cs.
# First: bash AgentScripts/exe.sh build release
#   night-woods.sh          everything
#   night-woods.sh 3 5      only those cases
# The last lines CASE say OK or WRONG with what the host and the guest each saw. Pictures: Temp/Shots/nightexe_*
cd "$(dirname "$0")/.." || exit 1
export CASES="$*"
PLAN=woods MOST="${MOST:-1360}" WIDE="${WIDE:-960}" HIGH="${HIGH:-540}" bash AgentScripts/night-exe.sh; code=$?
echo "== the cases"
tr -d '\r' < Temp/Shots/nightexe_host.log | grep "^NIGHT CASE" | cut -c7- | sort -u
exit $code
