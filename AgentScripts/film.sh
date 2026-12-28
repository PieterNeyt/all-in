#!/bin/bash
# Records the opening for sharing, without anybody near it. The game itself plays the scene, see Intro. Every shot is kept in Film/60/.
# film.sh        only shots that have no file yet: also goes on after something stopped halfway
# film.sh 3 7    shots 3 and 7 again
# film.sh all    models, sound, scene and all shots again
# The film is only replaced, in one move, by a new one that is complete. The one before it stays in Film/previous.mp4.
set -e
cd "$(dirname "$0")/.."
F=$(find "$LOCALAPPDATA/Microsoft/WinGet/Packages" -name ffmpeg.exe | head -1)
P="$(dirname "$F")/ffprobe.exe"
U="unity command --project-path ."
GAME=Film/Opening.mp4
SHOTS=Film/60
STATE="Film/Opening.mp4 is still the old one."
trap 'code=$?; $U editor.playmode stop_scenario < /dev/null > /dev/null 2>&1 || true; [ $code = 0 ] || echo "STOPPED. $STATE"' EXIT
mkdir -p $SHOTS Temp
$U editor.playmode stop_scenario < /dev/null > /dev/null 2>&1 || true

if [ "$*" = all ]; then
    bash AgentScripts/opening.sh
    rm -f $SHOTS/*
else
    for shot in "$@"; do rm -f "$SHOTS/$(printf %02d "$shot") "*.mp4; done
    $U script eval 'UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/Arrival.unity"); return 1;' < /dev/null > /dev/null
fi
$U editor.playmode start_scenario < /dev/null > /dev/null
for i in $(seq 60); do
    sleep 2
    $U script eval 'return UnityEditor.EditorApplication.isPlaying && UnityEngine.Time.frameCount > 30 ? "is playing" : "not yet";' < /dev/null 2>/dev/null | grep -q "is playing" && break
    [ $i != 60 ] || { echo "Play Mode did not start."; exit 1; }
done
# One shot at a time: 600 frames at most, so well within the time a command may take.
until [[ "$RESULT" == *complete* ]]; do
    RESULT=$($U script run --file AgentScripts/Film.cs --entry Film.Record --args "[\"$(cygpath -m "$F")\",\"$SHOTS\"]" --timeout 1200 < /dev/null | grep -E "^result|rror") || true
    echo "$RESULT"
    [[ "$RESULT" == result* ]] || exit 1
done
$U editor.playmode stop_scenario < /dev/null > /dev/null

# The encoder puts 1024 samples of silence in front: without the first 1024 everything starts at exactly 0 and stays together.
SOUND='[1][2][3][4][5][6][7]amix=inputs=7:normalize=0,loudnorm=I=-19:TP=-2:LRA=12,aresample=48000,atrim=start_sample=1024[a]'
TAGS="setparams=color_primaries=bt709:color_trc=bt709:colorspace=bt709:range=tv"
IN=(-f concat -safe 0 -i $SHOTS/list.txt)
WITH=(-i "Assets/Sounds/Opening world.wav" -i "Assets/Sounds/Opening voice 0.wav" -i "Assets/Sounds/Opening voice 1.wav" -i "Assets/Sounds/Opening voice 2.wav" -i "Assets/Sounds/Opening voice 3.wav" -i "Assets/Sounds/Opening voice 4.wav" -i "Temp/Opening talk.wav" -filter_complex "$SOUND" -map 0:v -map "[a]")
NEW=Film/next.mp4
# The full one: at most 24 Mbit a second, so below 210 MB. No B-frames and no edit list: with them Windows shows every picture at a skewed time.
"$F" -loglevel error -y "${IN[@]}" "${WITH[@]}" -vf "$TAGS,format=yuv420p" -c:v libx264 -profile:v high -level 4.2 -preset slow -crf 14 -maxrate 24M -bufsize 24M -bf 0 -g 60 -video_track_timescale 60000 -c:a aac -b:a 192k -use_editlist 0 -movflags +faststart $NEW

Is(){ "$P" -v error -select_streams v:0 "$@" $NEW | tr -d '\r'; }
WANTED=0
while IFS=" -.'" read -r _ _ first last _; do WANTED=$((WANTED + 10#$last - 10#$first + 1)); done < $SHOTS/list.txt
MADE=$(Is -count_packets -show_entries stream=nb_read_packets,width,height,avg_frame_rate -of csv=p=0)
[ "$MADE" = "1920,1080,60/1,$WANTED" ] || { echo "Not complete: $MADE, wanted 1920,1080,60/1,$WANTED."; exit 1; }
COLOURS=$(Is -show_entries stream=color_range,color_space,color_transfer,color_primaries -of csv=p=0)
[ "$COLOURS" = "tv,bt709,bt709,bt709" ] || { echo "Colours not marked: $COLOURS"; exit 1; }
BROKEN=$("$F" -v error -xerror -i $NEW -f null - 2>&1) && [ -z "$BROKEN" ] || { echo "Cannot be played: $BROKEN"; exit 1; }
if [ -f $GAME ]; then cp $GAME Film/previous.tmp; mv -f Film/previous.tmp Film/previous.mp4; fi
mv -f $NEW $GAME
STATE="The new film is there, the small one for sharing is not made."

# For sharing: smaller than 20 MB.
SMALL="fps=30,scale=1280:-2:flags=lanczos,$TAGS,format=yuv420p"
"$F" -loglevel error -y "${IN[@]}" -vf "$SMALL" -c:v libx264 -preset slow -b:v 1950k -pass 1 -passlogfile Temp/pass -an -f null -
"$F" -loglevel error -y "${IN[@]}" "${WITH[@]}" -vf "$SMALL" -c:v libx264 -preset slow -b:v 1950k -pass 2 -passlogfile Temp/pass -c:a aac -b:a 160k -movflags +faststart Temp/opening.mp4
rm -f Temp/pass*
ls -la $GAME Temp/opening.mp4
