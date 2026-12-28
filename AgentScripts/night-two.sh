#!/bin/bash
# Two real exes on this computer, a host and a guest, in one run of at most seven minutes: only what breaks the game together. See Assets/Scripts/Night/NightTwo.cs.
# First: bash AgentScripts/exe.sh build release
#   night-two.sh            pictures, logs and what they compared: Temp/Shots/nightexe_*, also when night-exe.sh was the last one
# Everything else is night-exe.sh: its port, its settings, and it ends with 0 only when both saw the same and no log has an error.
PLAN=two MOST="${MOST:-420}" WIDE="${WIDE:-960}" HIGH="${HIGH:-540}" exec bash "$(dirname "$0")/night-exe.sh"
