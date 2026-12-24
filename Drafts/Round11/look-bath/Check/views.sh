#!/bin/bash
# views.sh before|after|both : the pictures, from the eyes of a player
cd "$(dirname "$0")"
bash run.sh draw $1 BathHouse 8:0.6,0.66,0.78 door:-1.9,1.6,-4.6:-0.2,1.2,5 next:6.4,1.6,1.5:-6,0.9,0 middle:0.6,0.1,-0.9:-7,2,-4 body:-0.6,1.6,-3.6:1.2,1.2,0 drain:-1.9,0.1,-1.4:0.8,-1.5,0.9 stall:-0.6,1.6,2.2:-2,1.2,4.4 &
bash run.sh draw $1 Chairs 5:0.5,0.55,0.65 door:-1.5,1.6,-6.6:0.2,1.9,5 doors:-0.4,2.2,1:-2.6,1.6,-8 clean:-1.5,1.75,-1:0.6,0.7,1.1 left:-4.7,1.8,0.9:-6.15,1,-0.9 back:0.8,2.1,3.6:3.4,1.6,6.2 side:-5.6,1.6,-4.6:6,1.6,2 &
wait
