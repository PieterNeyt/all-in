#!/bin/bash
# run.sh <name> <times or strip=...> [more]
export TEMP=C:/Users/neytp/AppData/Local/Temp/claude/s/326840413657/scratchpad
mkdir -p $TEMP/p; n=$1; shift
bash "$(dirname "$0")/look.sh" $TEMP/p name=$n "$@" 2>&1 | tail -20
