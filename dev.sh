#!/bin/bash
# Build a quick Mac player and run it with no window. ./dev.sh [--nobuild] args...
D="$(cd "$(dirname "$0")" && pwd)"; export SHOTS="${SHOTS:-$D/builds/shots}"; mkdir -p "$SHOTS"
if [ "$1" = "--nobuild" ]; then shift; else "$D/unity.sh" Builder.Dev || exit 1; fi
"$D/builds/dev/JoeDev.app/Contents/MacOS/"* -batchmode -logFile "$D/builds/run.log" "$@" >/dev/null 2>&1; echo "run exit $?"
grep -E "Exception|Error|^WORLD|^SHOT|^TEST|^PASS|^FAIL|^INFO" "$D/builds/run.log" | head -${LINES_MAX:-80}
