#!/bin/bash
# Two real exes, a host and a guest: the end at the front door in twenty castles, see Assets/Scripts/Night/NightEnd.cs. First: bash AgentScripts/exe.sh build release
PLAN=end MOST="${MOST:-3000}" WIDE="${WIDE:-960}" HIGH="${HIGH:-540}" exec bash "$(dirname "$0")/night-exe.sh"
