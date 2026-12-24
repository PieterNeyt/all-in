#!/bin/bash
# views.sh before|after|both : both rooms from the same places
here="$(cd "$(dirname "$0")" && pwd -W)"; export FAST=1
bash "$here/run.sh" $1 Library s:5:0.4,0.44,0.52:1:1 door:0,1.6,-7.5:0,1.6,0 previous:-7,1.6,-0.4:7.3,1.2,2 torn:-1.7,1.6,1:-6,2.3,6 book:0.1,1.85,-1.35:0.1,1.15,0 chair:5.6,1.6,1:7.3,1,2.6 reader:7.75,1.6,3.6:7.3,0.9,2.6 &
bash "$here/run.sh" $1 Arched s:5:0.5,0.55,0.65:1:1 door:-0.9,1.6,0:2,1.1,0.9 long:0,1.6,-7.5:0,2,4 back:0,1.6,7.9:0,2,-4 cage:-0.6,1.6,1.8:0,3.7,4.8 crack:0.5,1.6,1.7:2,1.1,2.8 end:0,1.6,2:0,1.2,9 &
wait
