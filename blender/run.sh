#!/bin/bash
# usage: ./run.sh trucks.py [--shot] [names...]   (rebuilds FBX files into game/Assets/Resources/Models)
cd "$(dirname "$0")"; s=$1; shift
export PYTHONDONTWRITEBYTECODE=1
blender -b --python-exit-code 1 --python "$s" -- "$@" 2>&1 | grep -vE "^(Fra|Saved|Time|FBX export|export finished|$|Blender)"
