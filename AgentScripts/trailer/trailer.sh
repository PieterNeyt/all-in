#!/bin/bash
# Makes the trailer. Everything is kept in Film/Trailer, so it goes on where it stopped.
# trailer.sh sheet        three moments of every shot, small: Film/Trailer/sheet.png. Look at this before recording.
# trailer.sh record       every shot that has no file yet
# trailer.sh record 12 16 these shots again
# trailer.sh film         cards, words, sound, the film from what is there, and the check of every text and every cut. Needs no Editor.
# trailer.sh all          record and film
# trailer.sh animatic     the same film with shots that are drawn outside Unity
# FINER=1.5 trailer.sh all: how much finer it is drawn than it is shown, 2 when nothing is said.
set -e
cd "$(dirname "$0")"; HERE="$(pwd -W)"
while [ ! -f ProjectSettings/ProjectVersion.txt ]; do cd ..; [ "$PWD" != / ] || { echo "Not in a Unity project."; exit 1; }; done
SIZE=1920x1080; FINER=${FINER:-2}
W=${SIZE%x*}; H=${SIZE#*x}
F=$(find "$LOCALAPPDATA/Microsoft/WinGet/Packages" -name ffmpeg.exe | head -1); P="$(dirname "$F")/ffprobe.exe"
U="unity command --project-path ."
HOME_OF=${TRAILER_FOLDER:-Film/Trailer}; SHOTS="$HOME_OF/$SIZE"; OUT=${OUT:-"C:/Users/neytp/Videos/All In trailer.mp4"}; EACH=1
Say(){ node -e "const p=require('$HERE/plan.json');$1"; }
Ask(){ $U script run --file AgentScripts/Trailer.cs --entry "Trailer.$1" --args "$2" --timeout 3000 < /dev/null | grep -E "^result|rror" || true; }
IN_EDITOR=0
trap 'code=$?; if [ $IN_EDITOR = 1 ]; then $U editor.playmode stop_scenario < /dev/null > /dev/null 2>&1 || true; sleep 3; Ask Close "[]"; fi; [ $code = 0 ] || echo "STOPPED. What was finished is kept in $HOME_OF."' EXIT

# Every scene once: an empty stage of it, Play Mode, and one shot in a call.
InEditor(){ # what, arguments, folder, kind
    IN_EDITOR=1
    for set in Night; do
        Say "const fs=require('fs');process.exit(p.shots.some(s=>s.set==='$set'&&!fs.existsSync('$3/'+s.name+'.$4'))?0:1)" || continue
        $U editor.playmode stop_scenario < /dev/null > /dev/null 2>&1 || true; sleep 2
        RESULT=$(Ask Open "[\"$set\"]"); echo "$RESULT"
        [[ "$RESULT" == result*$set* ]] || exit 1
        $U editor.playmode start_scenario < /dev/null > /dev/null
        for i in $(seq 60); do
            sleep 2
            $U script eval 'return UnityEditor.EditorApplication.isPlaying && UnityEngine.Time.frameCount > 30 ? "is playing" : "not yet";' < /dev/null 2>/dev/null | grep -q "is playing" && break
            [ "$i" != 60 ] || { echo "Play Mode did not start."; exit 1; }
        done
        RESULT=
        until [[ "$RESULT" == *complete* ]]; do
            RESULT=$(Ask "$1" "$2"); echo "$RESULT"
            [[ "$RESULT" == result* ]] || exit 1
        done
        $U editor.playmode stop_scenario < /dev/null > /dev/null; sleep 3
    done
    Ask Close "[]"
    IN_EDITOR=0
}

Sheet(){
    if [ $# = 0 ]; then rm -f "$HOME_OF/sheet/"*.png; else for name in "$@"; do rm -f "$HOME_OF/sheet/$name "*.png; done; fi; mkdir -p "$HOME_OF/sheet"
    InEditor Sheet "[\"$HOME_OF/sheet\"]" "$HOME_OF/sheet" png
    Say "for(const s of p.shots)if(s.set!=='Card')console.log(\"file 'sheet/\"+s.name+\".png'\")" > "$HOME_OF/sheet.txt"
    "$F" -loglevel error -y -f concat -safe 0 -i "$HOME_OF/sheet.txt" -vf "tile=1x$(wc -l < "$HOME_OF/sheet.txt")" -frames:v 1 "$HOME_OF/sheet.png"
    echo "$HOME_OF/sheet.png"
}

Record(){
    mkdir -p "$SHOTS"
    for name in "$@"; do rm -f "$SHOTS/$name "*.mp4 "$SHOTS/$name "*.json; done
    InEditor Record "[\"$(cygpath -m "$F")\",\"$SHOTS\",$W,$H,$FINER]" "$SHOTS" mp4
}

Film(){
    mkdir -p "$SHOTS"
    node "$HERE/cards.mjs" film "$F" "$SHOTS" "$SIZE"
    rm -rf "$SHOTS/words"; node "$HERE/cards.mjs" words "$SHOTS/words" "$SIZE"
    # The last joke is seen through the peephole of the door.
    if [ -f "$SHOTS/23 guys.mp4" ] && [ ! "$SHOTS/peephole done" -nt "$SHOTS/23 guys.mp4" ]; then
        "$F" -loglevel error -y -i "$SHOTS/23 guys.mp4" -i "$HERE/peephole.png" -filter_complex "[1:v]format=yuva420p[m];[0:v][m]overlay=format=yuv420,format=yuv420p,setparams=color_primaries=bt709:color_trc=bt709:colorspace=bt709:range=tv" -c:v libx264 -preset veryfast -crf 10 -bf 0 -r 60 -video_track_timescale 60000 "$SHOTS/busy.mp4"
        mv "$SHOTS/busy.mp4" "$SHOTS/23 guys.mp4"; touch "$SHOTS/peephole done"
    fi
    bash "$HERE/score.sh" "$HOME_OF/sound.wav"
    # Every shot has to be there with exactly its own frames.
    Say "for(const s of p.shots)console.log(Math.round(s.end*60)-Math.round(s.start*60)+' '+s.name)" | while read -r frames name; do
        [ -f "$SHOTS/$name.mp4" ] || { echo "Missing: $SHOTS/$name.mp4"; exit 1; }
        made=$("$P" -v error -select_streams v:0 -count_packets -show_entries stream=width,height,nb_read_packets -of csv=p=0 "$SHOTS/$name.mp4" | tr -d '\r')
        [ "$made" = "$W,$H,$frames" ] || { echo "$name is $made, wanted $W,$H,$frames. Record it again."; exit 1; }
    done
    Say "for(const s of p.shots)console.log(\"file '\"+s.name+\".mp4'\")" > "$SHOTS/list.txt"
    NEW="$SHOTS/next.mp4"; TOTAL=$(Say "console.log(Math.round(p.duration*60))")
    # No B-frames: with them the picture would start two frames after the sound, and players double the first ones.
    # The encoder puts 1024 samples of silence in front: without the first 1024 the sound starts at exactly 0.
    "$F" -loglevel error -y -f concat -safe 0 -i "$SHOTS/list.txt" -f concat -safe 0 -i "$SHOTS/words/list.txt" -i "$HOME_OF/sound.wav" \
        -filter_complex "[1:v]fps=60,format=rgba[w];[0:v][w]overlay=format=auto:eof_action=pass,setparams=color_primaries=bt709:color_trc=bt709:colorspace=bt709:range=tv,format=yuv420p[v];[2:a]atrim=start_sample=1024[a]" \
        -map "[v]" -map "[a]" -frames:v "$TOTAL" -r 60 -c:v libx264 -profile:v high -level 4.2 -preset slow -bf 0 -b:v 20M -maxrate 28M -bufsize 28M -g 30 -video_track_timescale 60000 -c:a aac -b:a 320k -ar 48000 -use_editlist 0 -movflags +faststart "$NEW"
    MADE=$("$P" -v error -select_streams v:0 -count_packets -show_entries stream=nb_read_packets,width,height,avg_frame_rate -of csv=p=0 "$NEW" | tr -d '\r')
    [ "$MADE" = "$W,$H,60/1,$TOTAL" ] || { echo "Not complete: $MADE, wanted $W,$H,60/1,$TOTAL."; exit 1; }
    COLOURS=$("$P" -v error -select_streams v:0 -show_entries stream=color_range,color_space,color_transfer,color_primaries -of csv=p=0 "$NEW" | tr -d '\r')
    [ "$COLOURS" = "tv,bt709,bt709,bt709" ] || { echo "Colours not marked: $COLOURS"; exit 1; }
    BROKEN=$("$F" -v error -xerror -i "$NEW" -f null - 2>&1) && [ -z "$BROKEN" ] || { echo "Cannot be played: $BROKEN"; exit 1; }
    "$F" -hide_banner -nostats -i "$NEW" -vn -af ebur128=peak=true -f null - 2>&1 | sed -n '/Summary/,$p' | grep -E "I:|Peak:"
    node "$HERE/check.mjs" "$F" "$NEW" "$SHOTS" $EACH
    # What was there before is kept, with the time it was made in its name.
    [ ! -f "$OUT" ] || mv -n "$OUT" "${OUT%.mp4} $(date -r "$OUT" +%Y-%m-%d\ %H.%M).mp4"
    [ ! -f "$OUT" ] || { echo "$OUT is still there; the new one is $NEW."; exit 1; }
    mv "$NEW" "$OUT"
    ls -la "$OUT"
}

node "$HERE/plan.mjs"
WHAT=$1; shift || true
case $WHAT in
    sheet) Sheet "$@";;
    record) Record "$@";;
    film) Film;;
    all) Record; Film;;
    animatic) HOME_OF="$HOME_OF/animatic"; SHOTS="$HOME_OF/$SIZE"; EACH=6; OUT="${OUT%.mp4} animatic.mp4"; mkdir -p "$SHOTS"; node "$HERE/animatic.mjs" "$F" "$SHOTS" $SIZE "$@"; Film;;
    *) echo "Say sheet, record, film, all or animatic."; exit 1;;
esac
