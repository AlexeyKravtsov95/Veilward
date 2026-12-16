#!/bin/bash
set -eu
d="$PWD/TestResults/ENEMY.REWORK.1"
app=/Applications/Unity/Hub/Editor/6000.3.28f1/Unity.app
id="$1"
shift
mkdir -p "$d"
test ! -e "$d/$id.log"
if pgrep -x Unity >/dev/null; then echo 'Unity Editor уже запущен'; exit 2; fi
caffeinate -dis open -W -a "$app" --args -projectPath "$PWD" -buildTarget iOS --burst-disable-compilation \
    -screen-width 1600 -screen-height 900 -runTests -testPlatform PlayMode \
    -testResults "$d/$id.xml" -logFile "$d/$id.log" "$@"
python3 Scripts/verify_unity_test_results.py "$d/$id.xml"
