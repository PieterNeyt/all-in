#!/bin/bash
# views.sh before|after|both <folder>: both rooms from the places a player stands
here="$(cd "$(dirname "$0")" && pwd -W)"; export FAST=1; o="$2"; mkdir -p "$o"
[ "$ONLY" = Gallery ] || bash "$here/run.sh" $1 DiningHall "$o" "dining door $1:0,1.6,-14.6:0,1.6,0" "dining middle $1:-3.2,1.6,-1.5:0.5,1.8,-15" "dining side $1:-7.4,1.6,-7.8:2,1.7,-3" "dining host $1:0,1.6,-7.2:0.2,1.9,12" "dining out $1:3.4,1.6,9.5:-1,2.4,-8" &
[ "$ONLY" = DiningHall ] || bash "$here/run.sh" $1 Gallery "$o" "gallery door $1:-2.5,1.6,0:3,1.6,0" "gallery middle $1:0,1.6,1.5:0,1.7,11" "gallery long $1:0,1.6,-10:0,2,4" "gallery back $1:0.3,1.6,1:-0.2,1.9,-11" "gallery left $1:2,1.6,-1:-3.5,2,-5.5" "gallery right $1:-2,1.6,0.5:3.5,2,5" &
wait
