#!/bin/bash
# Plays the whole game by itself in the open editor, with the trials that exist, and ends with one table. Every part once, and one that hangs does not stop the others.
#   big-test.sh                 everything, about three hours
#   big-test.sh 1/3             a third of it: 2/3 and 3/3 in two other editors, each with its own project folder
#   big-test.sh core 1/2        what was never played or stops the game, at most 25 minutes; 2/2 in another editor
#   big-test.sh castle look     only these parts
#   big-test.sh list            the parts and in which third they are; does not touch Unity
# Table: Temp/Shots/big_test.txt. What a part told: Temp/Shots/big_<part>.txt. Ends with 0 only when everything is OK.
cd "$(dirname "$0")/.." || exit 1
S=Temp/Shots; export PACE=$S/big_pace.txt
U="unity command --project-path ."

# Part | minutes | most seconds | what it writes, - for what it prints | when it is right | its pictures | command
parts() { cat <<'P'
castle|6|640|castle.txt|^NO ERRORS|castle_*|trial Night TryCastle TryCastle.Run "[400]" 420
many60|5|900|-|, 0 times two with one slot|many_60_*|play_stops; script TryMany TryMany.Build "[60]"; trial Menu TryMany TryMany.Run "[60]" 300
many0|4|520|-|, 0 times two with one slot|many_0_*|trial Menu TryMany TryMany.Run "[0]" 300
halldoors|4|420|hall_doors.txt|^HALL DOORS DONE|hd_*|trial Night TryHallDoors TryHallDoors.Run "[true]" 200
bride|4|420|bride.txt|^BRIDE OK|bride_*|trial Night TryBride TryBride.Run "[260]" 280
ducts-walk|6|620|ducts.txt|^DUCTS DONE, 0 wrong|ducts_*|trial Night TryDucts TryDucts.Flip "[true]" 400
ducts-crawl|6|620|ducts.txt|^DUCTS DONE, 0 wrong|ducts_*|trial Night TryDucts TryDucts.Flip "[false]" 400
ducts-covers-cupboard|4|420|ducts.txt|^DUCTS DONE, 0 wrong|ducts_covers_*|trial Night TryDucts TryDucts.Covers '["Cupboard"]' 400
ducts-covers-painting|1|420|ducts.txt|^DUCTS DONE, 0 wrong|ducts_covers_*|trial Night TryDucts TryDucts.Covers '["Painting"]' 400
ducts-covers-bookcase|1|420|ducts.txt|^DUCTS DONE, 0 wrong|ducts_covers_*|trial Night TryDucts TryDucts.Covers '["Bookcase"]' 400
ducts-covers-hearth|1|420|ducts.txt|^DUCTS DONE, 0 wrong|ducts_covers_*|trial Night TryDucts TryDucts.Covers '["Hearth"]' 400
ducts-covers-grate|1|420|ducts.txt|^DUCTS DONE, 0 wrong|ducts_covers_*|trial Night TryDucts TryDucts.Covers '["Grate"]' 400
ducts-covers-hatch|1|420|ducts.txt|^DUCTS DONE, 0 wrong|ducts_covers_*|trial Night TryDucts TryDucts.Covers '["Hatch"]' 400
ducts-through-cupboard|1|420|ducts.txt|^DUCTS DONE, 0 wrong|ducts_walk_*|trial Night TryDucts TryDucts.Walk '["Cupboard"]' 200
ducts-through-painting|1|420|ducts.txt|^DUCTS DONE, 0 wrong|ducts_walk_*|trial Night TryDucts TryDucts.Walk '["Painting"]' 200
ducts-through-bookcase|1|420|ducts.txt|^DUCTS DONE, 0 wrong|ducts_walk_*|trial Night TryDucts TryDucts.Walk '["Bookcase"]' 200
ducts-through-hearth|1|420|ducts.txt|^DUCTS DONE, 0 wrong|ducts_walk_*|trial Night TryDucts TryDucts.Walk '["Hearth"]' 200
ducts-through-grate|1|420|ducts.txt|^DUCTS DONE, 0 wrong|ducts_walk_*|trial Night TryDucts TryDucts.Walk '["Grate"]' 200
ducts-through-hatch|1|420|ducts.txt|^DUCTS DONE, 0 wrong|ducts_walk_*|trial Night TryDucts TryDucts.Walk '["Hatch"]' 200
ducts-bodies-cupboard|1|420|ducts.txt|^DUCTS DONE, 0 wrong|ducts_bodies_*|trial Night TryDucts TryDucts.Bodies '["Cupboard"]' 200
ducts-bodies-painting|1|420|ducts.txt|^DUCTS DONE, 0 wrong|ducts_bodies_*|trial Night TryDucts TryDucts.Bodies '["Painting"]' 200
ducts-bodies-bookcase|1|420|ducts.txt|^DUCTS DONE, 0 wrong|ducts_bodies_*|trial Night TryDucts TryDucts.Bodies '["Bookcase"]' 200
ducts-bodies-hearth|1|420|ducts.txt|^DUCTS DONE, 0 wrong|ducts_bodies_*|trial Night TryDucts TryDucts.Bodies '["Hearth"]' 200
ducts-bodies-grate|1|420|ducts.txt|^DUCTS DONE, 0 wrong|ducts_bodies_*|trial Night TryDucts TryDucts.Bodies '["Grate"]' 200
ducts-bodies-hatch|1|420|ducts.txt|^DUCTS DONE, 0 wrong|ducts_bodies_*|trial Night TryDucts TryDucts.Bodies '["Hatch"]' 200
ducts-two|3|420|ducts.txt|^DUCTS DONE, 0 wrong|ducts_*|trial Night TryDucts TryDucts.Two "[true]" 200
ducts-gone|3|420|ducts.txt|^DUCTS DONE, 0 wrong|ducts_*|trial Night TryDucts TryDucts.Gone "[]" 200
ducts-stays|3|420|ducts.txt|^DUCTS DONE, 0 wrong|ducts_*|trial Night TryDucts TryDucts.Stays "[]" 200
road|2|400|-|, 0 wrong||night_opens; script TryRoad TryRoad.Run "[5000]"
lastday|10|800|lastday.txt|^DONE, 0 wrong|lastday_[0-9]*|trial Night TryLastDay TryLastDay.Run "[3]" 580
mirror-looks|3|420|lastday.txt|^DONE, 0 wrong|lastday_looks_*|trial Night TryLastDay TryLastDay.Looks "[]" 200
cart|7|800|cart.txt|looks, 0 in something||trial Night TryCart TryCart.Nights "[5,300]" 580
glutton|5|520|feed.txt|^OK +the next night|feed_*|trial Night TryGlutton TryGlutton.Run "[]" 300
tasks-a1|8|1150|tasks_a.txt|^CHORES OK|tasks_a_*|bash AgentScripts/tasks-a.sh chain,beam,beam2,sort,search,search2,drain
tasks-a2|7|1150|tasks_a.txt|^CHORES OK|tasks_a_*|bash AgentScripts/tasks-a.sh pipe,pipe2,hold2,shy,table,table2
tasks-a3|9|1150|tasks_a.txt|^CHORES OK|tasks_a_*|bash AgentScripts/tasks-a.sh wheels,midnight,midnight2,hang2,portraits,paint,pose2,cases
tasks-b|13|1140|tasksb.txt|^CHORES OK|tasksb_*|trial Night TryTasksB TryTasksB.Run '["coffin,tooth,tooth2,taps,smell,smell2,table,soup,soup2,crown,duet,doll,spirit,spirit2,candles,push,push2,cases",900]' 920
tasks-d|11|1020|newrooms.txt|^NEW ROOMS OK|newrooms-*|trial Night TryTasksD TryTasksD.Run '["rooms,prune,well,puppet,stage,roots,curtain,cake,veil,guests",780]' 800
tasks-deep|9|800|tasksb.txt|^CHORES OK|oldrooms-game-*|bash AgentScripts/tasks-deep.sh
chores|5|620|chores.txt|^CHORES OK|chores_*|trial Night TryChores TryChores.Run "[300]" 400
armoury|5|560|newrooms.txt|^NEW ROOMS OK|newrooms-*|trial Night TryTasksD TryTasksD.Run '["helmets,heave,row",400]' 420
evening|7|800|night_loop.txt|^NIGHT OK|night_[0-9]*|bash AgentScripts/night-loop.sh
rooms|9|800|night_loop.txt|^NIGHT OK|night_all_*|bash AgentScripts/night-loop.sh rooms
stashes|18|1460|night_loop.txt|^NIGHT OK|night_stash_*|bash AgentScripts/night-loop.sh stashes
films|3|400|-|row 1:|mirror-in-de-hal.png|bash AgentScripts/scenes.sh films
films-mild|3|400|-|row 1:|mirror-in-de-hal-mild.png|bash AgentScripts/scenes.sh mild
mirror-door|2|400|-|, door [0-9]+: far|mirror-spiegeldeur.png|bash AgentScripts/scenes.sh door
ways|3|640|-|lamps, |ways-*|night_opens; bash AgentScripts/ways.sh show
ways-jumps|3|640|-|Cliff: worst jump|ways-*-jump-*|night_opens; bash AgentScripts/ways.sh jumps
look|12|1500|look.txt|^LOOK DONE|sheet look_*|bash AgentScripts/night-look.sh
hand|1|420|-|GoldOrange Collar Violin|*_own.png|trial Night SeeInHand SeeInHand.Run "[97,98,99]" 200
P
}

# The same trials, shorter, and what matters most first. The first column is the half.
core() { grep "^$1|" <<'P' | cut -d'|' -f2-
1|lastday|6|500|lastday.txt|^DONE, 0 wrong|lastday_[0-9]*|trial Night TryLastDay TryLastDay.Run "[1]" 580
1|tasks-b|9|760|tasksb.txt|^CHORES OK|tasksb_*|trial Night TryTasksB TryTasksB.Run '["coffin,tooth,tooth2,taps,smell,smell2,table,soup,soup2,crown,duet,doll,spirit,spirit2,candles,push,push2",640]' 660
1|tasks-deep|7|700|tasksb.txt|^CHORES OK|oldrooms-game-*|bash AgentScripts/tasks-deep.sh season,meat,meat2,keys,rack,rack2,barrel,bail,bail2
1|cart|2|300|cart.txt|looks, 0 in something||trial Night TryCart TryCart.Nights "[2,150]" 240
2|ducts-walk|4|480|ducts.txt|^DUCTS DONE, 0 wrong|ducts_*|trial Night TryDucts TryDucts.Flip "[true]" 400
2|glutton|4|400|feed.txt|^OK +the next night|feed_*|trial Night TryGlutton TryGlutton.Run "[]" 300
2|tasks-d|9|840|newrooms.txt|^NEW ROOMS OK|newrooms-*|trial Night TryTasksD TryTasksD.Run '["prune,well,puppet,stage,roots,curtain,cake,veil,guests",720]' 740
2|look|10|1000|look.txt|^LOOK DONE|sheet look_*|bash AgentScripts/night-look.sh
P
}

# The longest first, each in the third that has the least.
thirds() { parts | sort -t'|' -k2,2nr -k1,1 | awk -F'|' '{ t = 1; for (i = 2; i <= 3; i++) if (sum[i] + 0 < sum[t] + 0) t = i; sum[t] += $2; print $1, t, $2 }'; }

trial() { bash AgentScripts/trial.sh "$@"; }
script() { $U script run --file "AgentScripts/$1.cs" --entry "$2" --args "$3" --timeout 300 </dev/null; }
play_stops() { for i in $(seq 1 20); do $U editor.playmode get_scenario_status </dev/null | grep -q "^playMode: stopped" && return; $U editor.playmode stop </dev/null >/dev/null; sleep 2; done; }
night_opens() { play_stops; $U script eval 'UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/Night.unity"); return 1;' </dev/null >/dev/null; }
answers() { for i in 1 2 3; do timeout -k 5 60 $U editor.playmode get_scenario_status </dev/null 2>/dev/null | grep -q "^playMode:" && return; sleep 10; done; return 1; }
export U; export -f trial script play_stops night_opens

rows=parts; ends=0
case "$1" in
"") chosen=$(parts | cut -d'|' -f1) ;;
core)
  case "$2" in [12]/2) ;; *) echo "big-test.sh core 1/2 or core 2/2"; exit 1 ;; esac
  rows="core ${2%/2}"; chosen=$($rows | cut -d'|' -f1); ends=$((SECONDS + 1500)) ;;
list) thirds | sort -k2,2n -k3,3nr | awk '{ printf "%s/3  %3d min  %s\n", $2, $3, $1; sum[$2] += $3 } END { for (t = 1; t <= 3; t++) printf "%s/3 together %d min\n", t, sum[t] }'; exit ;;
[123]/3) chosen=$(thirds | awk -v t="${1%/3}" '$2 == t { print $1 }') ;;
*) chosen=$(printf '%s\n' "$@"); for one in "$@"; do parts | cut -d'|' -f1 | grep -qxF -- "$one" || { echo "There is no part $one, see: big-test.sh list"; exit 1; }; done ;;
esac

mkdir -p $S; table=$S/big_test.txt; bad=0; isThere=1
printf '%-14s %-6s %4s %-12s %s\n' part "" red "slowest ms" "first error | picture" > "$table"

while IFS='|' read -r name minutes most log right pictures command; do
  grep -qxF -- "$name" <<< "$chosen" || continue
  told=$S/big_$name.txt; rm -f "$told" "$PACE" ${log:+"$S/$log"}
  if [ $isThere = 0 ] || ! answers; then
    isThere=0; bad=1
    printf '%-14s %-6s %4s %-12s %s\n' "$name" WRONG - - "not tried: Unity does not answer" | tee -a "$table"
    continue
  fi
  if [ $ends -gt 0 ]; then
    left=$((ends - SECONDS)); [ $most -gt $left ] && most=$left
    if [ $most -lt 60 ]; then
      bad=1; printf '%-14s %-6s %4s %-12s %s\n' "$name" WRONG - - "not tried: the 25 minutes are over" | tee -a "$table"
      continue
    fi
  fi
  echo "$(date +%T) $name, about $minutes min"
  touch $S/big_begun; $U console clear </dev/null >/dev/null
  timeout -k 15 "$most" bash -c "$command" </dev/null > "$S/big_said.txt" 2>&1; ended=$?
  sed 's/\\n/\n/g' "$S/big_said.txt" > "$told"
  [ "$log" = - ] || { [ -s "$S/$log" ] && cp "$S/$log" "$told"; }
  timeout -k 5 60 $U console get --level error --tail 100000 </dev/null 2>/dev/null | grep -oE '"message":"([^"\\]|\\.)*' | cut -c12- > $S/big_red.txt
  red=$(wc -l < $S/big_red.txt)

  first=$(grep -m1 -E '(^|[^A-Za-z])(WRONG|STOPPED)' "$told")
  [ -z "$first" ] && [ $ended = 124 -o $ended = 137 ] && first="not ready after $most s: $(tail -1 "$told")"
  [ -z "$first" ] && ! grep -qE -- "$right" "$told" && first="did not end well: $(grep -v '^ *$' "$told" | tail -1)"
  [ -z "$first" ] && [ "$red" -gt 0 ] && first="console: $(head -1 $S/big_red.txt)"
  # The last one that it made.
  picture=""; [ -n "$pictures" ] && picture=$(find $S ../show -maxdepth 2 -name "$pictures" -newer $S/big_begun -printf '%T@ %p\n' 2>/dev/null | sort -n | tail -1 | cut -d' ' -f2-)
  result=OK; [ -n "$first" ] && { result=WRONG; bad=1; }
  printf '%-14s %-6s %4s %-12s %s\n' "$name" $result "$red" "$(cat "$PACE" 2>/dev/null || echo -)" "$(tr -d '\r' <<< "$first" | cut -c1-160) | $picture" | tee -a "$table"
done < <($rows)

if [ $isThere = 1 ] && [ -e Assets/Scenes/Many.unity ]; then play_stops; $U script eval 'return UnityEditor.AssetDatabase.DeleteAsset("Assets/Scenes/Many.unity");' </dev/null >/dev/null; fi
rm -f $S/big_begun $S/big_said.txt $S/big_red.txt "$PACE"
echo; cat "$table"; echo "Slowest ms: the longest frame, and between brackets what 99 of 100 stay under; making a picture counts too."
exit $bad
