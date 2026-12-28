#!/bin/bash
# Makes the sounds of the Glutton again and puts them under his pictures (glutton.sh): two rounds, then what he does when he is fed. The times are those of GluttonMouth.
cd "$(dirname "$0")/.."
bash AgentScripts/go.sh
unity command --project-path . script run --file AgentScripts/GluttonNoise.cs --entry GluttonNoise.Go --timeout 300 2>&1 | grep -vE "diagnostics|Ms:|assembly" | cut -c1-200
S="Assets/Sounds/Glutton"; in=(); mix=""; n=0
put() { in+=(-i "$S $2.wav"); ms=$(awk "BEGIN{print int($1*1000)}"); mix+="[$((n+1))]adelay=$ms:all=1,volume=$3[s$n];"; n=$((n+1)); }
for r in 0 1; do
  at() { awk "BEGIN{print $1+9*$r}"; }
  v=$((r*2+1)); w=$((r*2+2))
  put $(at 0.05) "breathes in $v" 0.8; put $(at 2.25) "breathes out $v" 1; put $(at 8.15) "breathes out $w" 0.5
  put $(at 4.6) "stretches $v" 0.7; put $(at 7.95) "stretches $w" 0.7
  put $(at 4.97) "chews $v" 0.9; put $(at 5.75) "chews $w" 0.9; put $(at 6.53) "chews 3" 0.9
  put $(at 7.35) "swallows" 1; put $(at 1.4) "drips $v" 0.5; put $(at 3.6) "drips $w" 0.5; put $(at 6.2) "drips 2" 0.5
  for b in 0 1 2 3 4 5 6 7; do put $(at $(awk "BEGIN{print ($b+0.2)*1.125}")) "heart $((b%4+1))" 0.6; done
done
put 18.3 "eats" 1
for i in $(seq 0 $((n-1))); do mix+="[s$i]"; done
ffmpeg -v error -y -stream_loop 2 -framerate 12 -i Temp/Shots/glutton/%03d.png "${in[@]}" -filter_complex "${mix}amix=inputs=$n:normalize=0,alimiter=limit=0.95[a]" -map 0:v -map "[a]" -t 24 -c:v libx264 -pix_fmt yuv420p -crf 20 -c:a aac -b:a 192k Temp/Shots/glutton.mp4
ls -la Temp/Shots/glutton.mp4
ffmpeg -hide_banner -i Temp/Shots/glutton.mp4 -af volumedetect -f null - 2>&1 | grep -oE "(mean|max)_volume.*"
