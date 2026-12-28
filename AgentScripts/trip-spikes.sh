#!/bin/bash
# What makes frames of the trip longer than 50 ms, by the profiler: trip-spikes.sh [from] [to] [acts] [times]. Output: Temp/Shots/trip_spikes.txt
cd "$(dirname "$0")/.."; rm -f Temp/Shots/trip_spikes.txt
bash AgentScripts/trial.sh Trip Spikes Spikes.Run "[${1:-0},${2:-105},${3:-7},${4:-1}]" 400
