#!/bin/bash
# views.sh before|after <folder>: the pictures of every room at the height of a player's eyes
here="$(cd "$(dirname "$0")" && pwd -W)"; export FAST=1
go() { bash "$here/run.sh" "$@" & }
go $1 "$2" "Arched corridor" end:0,1.6,-9:0,2,4 wall:0,1.6,0:-2,2.2,1.5 arch:0,1.6,-3:0.3,3.6,0
go $1 "$2" "Dining hall" hall:0,1.6,-14:0,2.2,2 knight:-6.8,1.6,-4.4:-9.5,1.4,-4.4 post:4,1.6,-3:7,3,0 roof:0,1.6,-6:3,9,2 close:-7.6,1.6,-4.4:-9.5,1.2,-4.4:35
go $1 "$2" "BathHouse" all:0,1.6,-3.8:0,1,3 tiles:3,1.6,-3:5,1.2,-5 bath:-3,1.6,-3:0,0,0 up:0,1.6,-3:1,5,2
go $1 "$2" "Portrait gallery" all:0,1.6,-10:0,2.2,4 one:0,1.6,2:-4,2,2 door:0,1.6,-8:0,2,-12 up:0,1.6,0:2,7,4
wait
go $1 "$2" "Chair room" all:0,1.8,-7:0,2,4 wall:-5,1.6,0:-9,2.4,1 up:0,1.6,-4:2,8,3
go $1 "$2" "Bedroom" all:0,1.6,-3.5:0,2,4 back:3,1.6,0:-3,2,2 up:0,1.6,-3:0,8,2 bed:0,1.6,-1:-3,3,3
go $1 "$2" "Library" all:0,1.6,-6:0,3,5 rail:0,5.6,-7:4,5,-3 up:0,1.6,-3:2,9,3
wait
