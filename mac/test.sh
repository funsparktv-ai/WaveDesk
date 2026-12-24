#!/bin/bash
# Runs the real app on this Mac, photographs the desktop and measures it. bash mac/test.sh <folder>
to=${1:-shots}; mkdir -p "$to"; bin=mac/build/WaveDesk.app/Contents/MacOS/WaveDesk
$bin --demo > "$to/app.log" 2>&1 & id=$!; sleep 8
kill -0 $id || { echo "WaveDesk stopped"; cat "$to/app.log"; exit 1; }
screencapture -x "$to/desktop.png"; sleep 2; screencapture -x "$to/desktop2.png"
a=$(shasum < "$to/desktop.png"); b=$(shasum < "$to/desktop2.png"); [ "$a" != "$b" ] && echo "The desktop moves" || echo "WARNING: the desktop looks frozen"
echo "Processor and memory over 5 seconds:"; top -l 2 -s 5 -pid $id -stats pid,cpu,mem | tail -1
kill $id; wait $id 2>/dev/null; cat "$to/app.log"; exit 0
