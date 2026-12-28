#!/bin/bash
# Two real exes on this computer: one whole night of a host and a guest with CONTINUE, and then eight cases that can break the game together. See Assets/Scripts/Night/TryTwoNights.cs.
# First: bash AgentScripts/exe.sh build release
#   night-cases.sh          everything
#   night-cases.sh 5 7      only those cases; 0 is the whole night
# The last lines CASE say OK or WRONG with what the host and the guest each saw. Pictures of what is wrong: Temp/Shots/nightexe_*WRONG*
export CASES="$*"
PLAN=cases MOST="${MOST:-2400}" WIDE="${WIDE:-960}" HIGH="${HIGH:-540}" exec bash "$(dirname "$0")/night-exe.sh"
