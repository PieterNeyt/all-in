#!/bin/bash
# Compiles, makes the room sounds, then builds the hall with pictures.
cd "$(dirname "$0")/.."
bash AgentScripts/go.sh
unity command --project-path . script eval --timeout 400 "return RoomSound.Make();" </dev/null | head -c 2500
ls Assets/Sounds | grep -c "Chain.*wav$"
bash AgentScripts/hall.sh
unity command --project-path . console get --level error </dev/null | head -c 1500
