#!/bin/bash
# run.sh <world> <out file> : counts and waits
bash "$(dirname "$0")/make.sh" count "$1" > "$2" 2>&1
