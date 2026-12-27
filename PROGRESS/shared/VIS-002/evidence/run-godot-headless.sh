#!/bin/zsh
# usage: run-godot-headless.sh <logfile> <godot args...>
cd /Users/admin/Development/software/AI/towers/towers/src/Bloomfall.Game
log="$1"; shift
/Applications/Godot_mono.app/Contents/MacOS/Godot --headless . "$@" > "$log" 2>&1 &
pid=$!
sleep 14
kill $pid 2>/dev/null
wait $pid
rc=$?
echo "godot exit=$rc (143 = SIGTERM watchdog kill = expected PASS)" >> "$log"
