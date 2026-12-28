#!/bin/bash
# Is it too dark or too bright? Pictures and numbers of the scene Night in Play Mode. Needs the open editor with the Game view in front.
#   night-look.sh                 every room and corridor, the shop, the demon and the scare
#   night-look.sh library [20]    one of them (a part of the name is enough), with 20 seconds left in the pictures of the last minute
#   night-look.sh lamps [Library] every lamp with the file and line of its strength; does not touch Unity
# Table: Temp/Shots/look.txt. One sheet for each: Temp/Shots/sheet look_*.png
cd "$(dirname "$0")/.." || exit 1

if [ "$1" = lamps ]; then
  cd "${ROOT:-.}/Assets/Editor" || exit 1
  # Of the corridors only the arched one is in the night. Fill lamps are left out by RoomMaker.IsFill.
  for f in HallPlaces.cs Models/{Bedroom,Corridors,Library,BathHouse,ChairRoom,PortraitGallery,Crypt,DrugRoom,DiningHall,RitualRoom,ThroneRoom}.cs; do
    case "$f" in *"${2:-}"*) ;; *) continue ;; esac
    awk -v f="Assets/Editor/$f" '
      /static readonly RoomPlan [A-Za-z]+ = new/ { plan = $0 }
      f ~ /Corridors/ && plan !~ /ArchedPlan/ { next }
      /static Light Glow\(/ { next }
      match($0, /(new (RoomPlan\.)?Lamp|Glow)\(".*/) {
        text = substr($0, RSTART); sub(/^[^"]*/, "", text); sub(/\)?[,;)}]* *$/, "", text)
        name = text; sub(/^"/, "", name); sub(/".*/, "", name)
        low = tolower(name); off = low ~ /^fill/ || low ~ /bounce/ ? "   << DOES NOTHING: fill lamps are left out" : ""
        printf "%s:%d  %s%s\n", f, FNR, text, off
      }' "$f"
  done
  exit
fi

what="${1:-all}"; mkdir -p Temp/Shots; log=Temp/Shots/look.txt; list=Temp/Shots/look_sheets.txt; rm -f "$log" "$list"
said=$(bash AgentScripts/trial.sh Night NightLook NightLook.Run "[\"$what\",${2:-20}]" 1200 2>&1)
if [ ! -s "$log" ]; then echo "it did not begin:"; echo "$said" | head -20; exit 1; fi
cat "$log"; echo "$said" | grep -E '"(message|stackTrace)":' | head -6

# Two columns, with the words of the table on every picture.
F=$(find "$LOCALAPPDATA/Microsoft/WinGet/Packages" -name ffmpeg.exe | head -1); cd Temp/Shots || exit 1; list=look_sheets.txt
for sheet in $(cut -d'|' -f1 "$list" | sort -u); do
  in=(); way=""; all=""; n=0
  half=$(( ($(grep -c "^$sheet|" "$list") + 1) / 2 ))
  # First half left and second half right: start beside last. The scare just goes on.
  while IFS='|' read -r _ file words; do
    in+=(-i "$file"); colour=white; case "$words" in *[A-Z][A-Z][A-Z]*) colour=yellow ;; esac
    way+="[$n:v]scale=960:540,setsar=1,drawtext=fontfile='C\:/Windows/Fonts/arial.ttf':text='$words':x=10:y=10:fontsize=24:fontcolor=$colour:box=1:boxcolor=black@0.7:boxborderw=6[p$n];"; all+="[p$n]"; n=$((n + 1))
  done < <(if [ "$sheet" = look_scare ] || [ "$sheet" = look_shop ]; then grep "^$sheet|" "$list"; else grep "^$sheet|" "$list" | awk -v h=$half '{ l[NR] = $0 } END { for (i = 1; i <= h; i++) { print l[i]; if (i + h <= NR) print l[i + h] } }'; fi)
  "$F" -y -loglevel error "${in[@]}" -filter_complex "$way${all}concat=n=$n:v=1,tile=2x$(( (n + 1) / 2 ))" -frames:v 1 "sheet $sheet.png" && echo "Temp/Shots/sheet $sheet.png"
done
tail -1 look.txt | grep -q "^LOOK DONE"
