#!/bin/bash
# Let the autopilot play jobs, several games at once.
#   ./play.sh "JOBS=tow,ditch" "JOBS=roll TRUCKS=truck_heavy" "JOBS=story FROM=0 TO=5" "TEST=drive"
# Each argument is one game. Needs a dev build (./dev.sh). Results: PASS / FAIL lines, screenshots of failures in builds/shots.
D="$(cd "$(dirname "$0")" && pwd)"; export SHOTS="${SHOTS:-$D/builds/shots}"; mkdir -p "$SHOTS"; i=0
for a in "$@"; do i=$((i+1)); ( export $a; "$D/builds/dev/JoeDev.app/Contents/MacOS/"* -batchmode -logFile "$D/builds/play$i.log" -test "${TEST:-play}" >/dev/null 2>&1 & p=$!; ( sleep "${LIMIT:-75}"; kill -9 $p 2>/dev/null ) & w=$!; wait $p; echo "game $i exit $?"; pkill -P $w; kill $w 2>/dev/null ) 2>/dev/null & done; wait
for k in $(seq 1 $i); do echo "== $k"; grep -aE "^(PASS|FAIL|INFO)|Exception|^  at JoesTowing" "$D/builds/play$k.log" | cut -c1-${W:-420} | head -${N_LINES:-40}; done
