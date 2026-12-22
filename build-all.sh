#!/bin/bash
# Build release players in parallel, each from its own copy of the project so Unity's locks do not collide.
#   ./build-all.sh Mac Windows Linux Android Web iOS     (default: all). Output: builds/<platform>, logs: builds/log_<platform>.log
D="$(cd "$(dirname "$0")" && pwd)"; W="$D/builds/work"; mkdir -p "$W"; T=("$@"); [ $# = 0 ] && T=(Mac Windows Linux Android Web iOS)
for t in "${T[@]}"; do (
  rsync -a --delete --exclude Library --exclude Temp --exclude Logs "$D/game/" "$W/$t/"; [ -d "$W/$t/Library" ] || cp -Rc "$D/game/Library" "$W/$t/Library" 2>/dev/null; rm -f "$W/$t/Temp/UnityLockfile"
  [ "$t" = Web ] && rm -rf "$W/Web/Assets/Resources/Voice" "$W/Web/Assets/Resources/Voice.meta" "$W/Web/Assets/Resources/Song" "$W/Web/Assets/Resources/Song.meta" "$W/Web/Assets/Resources/Load" "$W/Web/Assets/Resources/Load.meta"
  JOE_VOICES="$D/game/Assets/Resources/Voice" JOE_OUT="$D/builds" JOE_PROJECT="$W/$t" JOE_LOG="$D/builds/log_$t.log" "$D/unity.sh" "Builder.$t" > "$D/builds/out_$t.txt" 2>&1; echo "$t: $(grep -h '^BUILD' "$D/builds/out_$t.txt" || tail -3 "$D/builds/out_$t.txt")" ) & done; wait
