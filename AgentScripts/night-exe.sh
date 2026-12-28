#!/bin/bash
# Two real exes on this computer, a host and a guest, play three nights together and compare what they see.
# First: bash AgentScripts/exe.sh build release (with the scene Night in the build settings, that NightSetup does).
#   night-exe.sh            pictures, logs and what they compared: Temp/Shots/nightexe_*
# Stops by itself within ten minutes. Ends with 0 only when everything is right.
# Has its own port (7787) and its own settings, and only stops what it started: All In itself can stay open.
# SLOT=1, 2 or 3: pairs beside each other, each with its own port, settings and small light windows; everything is in Temp/Shots/slot<number>. See night-all.sh.
cd "$(dirname "$0")/.." || exit 1
root="$(pwd -W)"; S="Temp/Shots${SLOT:+/slot$SLOT}"; shots="$root/$S"; mkdir -p "$S"
exe="${EXE:-Temp/TryAll/All In Tour.exe}"
# Unity keeps the settings below the name in the build, so every slot has a copy with a name of its own that is as long.
if [ -n "$SLOT" ]; then
    own="Temp/TrySlot$SLOT"; rm -rf "$own"; cp -rp "$(dirname "$exe")" "$own" || exit 1
    exe="$own/All In Tour.exe"; LC_ALL=C sed -b -i "s/All In Tour/All In Tou$SLOT/" "$own/All In Tour_Data/data.unity3d" "$own/All In Tour_Data/app.info"
fi
port=$((7786 + ${SLOT:-1})); most="${MOST:-570}"
[ -f "$exe" ] || { echo "first: exe.sh build release"; exit 1; }
[ -z "$SLOT" ] || grep -qaP -- '-\x00s\x00l\x00o\x00t' "${exe%.exe}_Data/Managed/Assembly-CSharp.dll" || { echo "NIGHT EXE NOT OK: this exe is older than the slots, build it again: exe.sh build release"; exit 1; }
echo "the exe of $(date -r "$exe" '+%H:%M')"
taken=$(netstat -ano -p UDP | tr -d '\r' | awk -v p=":$port" '$2 ~ p "$" { print $NF; exit }')
[ -z "$taken" ] || { echo "NIGHT EXE NOT OK: port $port is taken by $(tasklist //FI "PID eq $taken" //FO CSV //NH | cut -d, -f1) ($taken), most likely an earlier test. Nothing was started or stopped."; exit 1; }
bad='is corrupted!|Position out of bounds|^Crash!!!|A crash has been intercepted|serialization layout|^([A-Za-z_]+[.])*[A-Za-z]*Exception(:|$)'
# Only what was started here.
[ -z "$SLOT" ] || reg delete "HKCU\\Software\\DefaultCompany\\All In Tou$SLOT" //f >/dev/null 2>&1
host=""; guest=""
trap 'kill $host $guest 2>/dev/null' EXIT
find "$S" -maxdepth 1 -name "nightexe_*" -delete

start() { # role: runs behind, its pid is in $!
    "$exe" -logFile "$shots/nightexe_$1.log" -screen-fullscreen 0 -screen-width ${WIDE:-1280} -screen-height ${HIGH:-720} ${SLOT:+-slot $SLOT} "-${PLAN:-night}" "$1" "$shots" >/dev/null 2>&1 &
}
runs() { [ -n "$1" ] && kill -0 "$1" 2>/dev/null; }

tell() { # role exit
    local log="$S/nightexe_$1.log"
    echo "== $1 (exit $2, $log)"
    [ -f "$log" ] || { echo "  it wrote no log"; return 1; }
    # Everything it said, and of every different error the lines after it, that say where.
    tr -d '\r' < "$log" | awk -v bad="$bad" '
        /^NIGHT / { print "  " substr($0, 7, 900); left = 0; next }
        $0 ~ bad  { left = seen[$0]++ ? 0 : 8; if (left) print "  ERROR " substr($0, 1, 400); next }
        left > 0  { if ($0 == "") left = 0; else { print "        " substr($0, 1, 200); left-- } }'
    [ "$2" = 0 ] && grep -q "^NIGHT EXE OK" "$log" && ! tr -d '\r' < "$log" | grep -qE "$bad"
}

SECONDS=0
start host; host=$!
while runs $host && [ $SECONDS -lt 240 ] && ! grep -q "^NIGHT on the network" "$S/nightexe_host.log" 2>/dev/null; do sleep 1; done
if grep -q "^NIGHT on the network" "$S/nightexe_host.log" 2>/dev/null; then start guest; guest=$!
else echo "the host never came on the network, so no guest was started"; kill $host 2>/dev/null; fi
# When one of them is gone the other one has 90 s to say what it saw.
last=0
while runs $host || runs $guest; do
    [ $last = 0 ] && ! { runs $host && runs $guest; } && last=$((SECONDS + 90))
    if [ $SECONDS -ge $most ] || { [ $last -gt 0 ] && [ $SECONDS -ge $last ]; }; then
        runs $host && echo "the host was stopped by the script after $SECONDS s"
        runs $guest && echo "the guest was stopped by the script after $SECONDS s"
        kill $host $guest 2>/dev/null; break
    fi
    sleep 1
done
wait $host; a=$?; b=1; [ -n "$guest" ] && { wait $guest; b=$?; }
if [ -n "$SLOT" ] && ! reg query "HKCU\\Software\\DefaultCompany\\All In Tou$SLOT" >/dev/null 2>&1; then echo "NIGHT EXE NOT OK: slot $SLOT did not get its own settings, so the pairs shared them"; exit 1; fi
tell host $a; a=$?; [ -n "$guest" ] && { tell guest $b; b=$?; }
if [ $a = 0 ] && [ $b = 0 ]; then echo "NIGHT EXE OK in $SECONDS s: both saw the same"; else echo "NIGHT EXE NOT OK after $SECONDS s"; exit 1; fi
