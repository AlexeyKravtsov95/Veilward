#!/bin/bash
set -eu
d="$PWD/TestResults/ENEMY.REWORK.1"
id="$1"
shift
src=Docs/review/STATUS-157/borderless
focus=Assets/_Game/Scripts/Editor/Issue157GameViewFocus.cs
test ! -e "$focus"
test ! -e "$focus.meta"
test ! -e "$d/$id.log"
swiftc "$src/gameview-app-focus.swift" -o "$d/activate"
cp "$src/Issue157GameViewFocus.cs" "$focus"
bash "$d/run.sh" "$id" play "$@" &
runner=$!
for ((i = 0; i < 180; i++)); do
    if grep -q 'visual test setup: focused Game View' "$d/$id.log" 2>/dev/null; then
        pid=$(ps -axo pid=,command= | awk -v log="$d/$id.log" 'index($0,log) && $2 ~ /Unity.app\/Contents\/MacOS\/Unity$/ {print $1; exit}')
        if [[ -n "$pid" ]]; then "$d/activate" "$pid" | tee "$d/$id-focus.txt"; fi
        break
    fi
    if ! kill -0 "$runner" 2>/dev/null; then break; fi
    sleep 1
done
status=0
wait "$runner" || status=$?
if cmp -s "$src/Issue157GameViewFocus.cs" "$focus"; then
    mv "$focus" "$d/$id-helper.cs"
    if test -f "$focus.meta"; then mv "$focus.meta" "$d/$id-helper.cs.meta"; fi
fi
exit "$status"
