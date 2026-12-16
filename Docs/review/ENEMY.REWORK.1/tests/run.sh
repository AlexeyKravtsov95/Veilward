#!/bin/bash
# Запускать из корня проекта на macOS, с закрытым Unity Editor.
set -eu
d="$PWD/TestResults/ENEMY.REWORK.1"
mkdir -p "$d"
id="$1"
mode="$2"
shift 2
case "$mode" in
    play) opts=(-screen-width 1600 -screen-height 900 -testPlatform PlayMode) ;;
    edit) opts=(-batchmode -nographics -testPlatform EditMode) ;;
    *) echo "Ожидается play или edit" >&2; exit 2 ;;
esac
caffeinate -dis /Applications/Unity/Hub/Editor/6000.3.28f1/Unity.app/Contents/MacOS/Unity \
    -projectPath "$PWD" -buildTarget iOS --burst-disable-compilation -logFile "$d/$id.log" \
    -runTests "${opts[@]}" -testResults "$d/$id.xml" "$@"
python3 Scripts/verify_unity_test_results.py "$d/$id.xml"
