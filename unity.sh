#!/bin/bash
# Run a Unity editor method headlessly: ./unity.sh Setup.Run | Builder.Mac | ...
U="${UNITY:-/Applications/Unity/Hub/Editor/6000.3.29f1/Unity.app/Contents/MacOS/Unity}"
D="$(cd "$(dirname "$0")" && pwd)"; P="${JOE_PROJECT:-$D/game}"; L="${JOE_LOG:-$D/builds/unity.log}"; mkdir -p "$(dirname "$L")"
"$U" -batchmode -quit -projectPath "$P" -executeMethod "$1" -logFile "$L" "${@:2}"; R=$?
grep -E "error CS|SETUP OK|^BUILD |Shader error|Exception:|no property|Missing|did not import" "$L" | sort -u | head -50; echo "exit $R"; exit $R
