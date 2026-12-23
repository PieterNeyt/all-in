#!/bin/bash
# Makes the given groups (Friends, Rest) again in the open lineup and takes the pictures.
cd "$(dirname "$0")/.."
R="unity command --project-path . script run"
for what in "$@"; do $R --file AgentScripts/Make.cs --entry Make.$what --timeout 180 | grep -vE "Ms:|assemblyName|diagnostics: \[\]"; done
S(){ $R --file AgentScripts/Shot.cs --entry Shot.Take --args "$1" | grep -iE "error|exception"; }
S '["friends",1.72,1.0,4.1,1.72,0.92,0,38]'
S '["faces12",0.55,1.45,1.9,0.55,1.4,0,46]'
S '["faces34",2.9,1.3,1.9,2.9,1.25,0,46]'
S '["props",9.6,1.5,4.6,9.6,0.75,0,50]'
S '["visitor",5.3,1.5,4.4,5.3,1.25,0,38]'
unity command --project-path . console status | grep -oE '"consoleErrors":[0-9]+'
