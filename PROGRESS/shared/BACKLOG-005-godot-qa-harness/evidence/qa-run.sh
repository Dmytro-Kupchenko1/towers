#!/bin/zsh
# BACKLOG-005 step 6b watchdog runner — mirrors `timeout` semantics (exit 124
# on kill; the `timeout` binary is absent on this shell, per cycle-6 worklog).
# usage: qa-run.sh <logfile> [--gui] <godot user args after -->
REPO=/Users/admin/Development/software/AI/towers/towers
EV=$REPO/PROGRESS/shared/BACKLOG-005-godot-qa-harness/evidence
GODOT=/Applications/Godot_mono.app/Contents/MacOS/Godot
log="$1"; shift
gui=0
if [ "$1" = "--gui" ]; then gui=1; shift; fi
cd "$REPO/src/Bloomfall.Game" || exit 2
if [ $gui -eq 1 ]; then
  "$GODOT" . -- "$@" > "$EV/$log" 2>&1 &
else
  "$GODOT" --headless . -- "$@" > "$EV/$log" 2>&1 &
fi
pid=$!
marker="$EV/.killed.$$"
rm -f "$marker"
( sleep 10; if kill -0 $pid 2>/dev/null; then touch "$marker"; kill $pid; fi ) &
wd=$!
wait $pid
code=$?
kill $wd 2>/dev/null
wait $wd 2>/dev/null
if [ -f "$marker" ]; then rm -f "$marker"; code=124; fi
echo "[watchdog] exit=$code" >> "$EV/$log"
exit $code