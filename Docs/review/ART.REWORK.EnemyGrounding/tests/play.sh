#!/bin/bash
d=$(dirname "$0")
csv="$d/session.csv"
echo 'utc,console,login,locked,alive,deviceRunning,unityOutput' > "$csv"
"$d/run" PlayMode play &
job=$!
while kill -0 "$job" 2>/dev/null; do
    state=$(ioreg -n Root -d1 | grep 'IOConsoleUsers' | head -1)
    console=0; login=0; locked=0
    [[ "$state" == *'"kCGSSessionOnConsoleKey"=Yes'* ]] && console=1
    [[ "$state" == *'"kCGSessionLoginDoneKey"=Yes'* ]] && login=1
    [[ "$state" == *'"CGSSessionScreenIsLocked"=Yes'* ]] && locked=1
    pid=$(pgrep -x Unity | head -1)
    echo "$(date -u +%FT%TZ),$console,$login,$locked,$("$d/audio" "$pid")" >> "$csv"
    sleep 1
done
wait "$job"
