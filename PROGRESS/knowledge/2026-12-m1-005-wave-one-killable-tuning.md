# Knowledge — M1-005 wave-1 killable tuning (2026-12-26)

## 2026-12-26 — M1-005-wave-one-killable-tuning — `-- --scripted-loop` needs the `--` separator
verified-on: 2026-12-26
systems: game/views, tooling/qa
supersedes: —

Boot detects the scripted loop via `OS.GetCmdlineUserArgs().Contains("--scripted-loop")`,
and Godot only passes user args **after** a `--` separator: the correct headless
invocation is `Godot --headless . -- --scripted-loop`. Without the separator the flag
is never detected, the run falls into the real-time path, and freezes at the Tending
park (tick 1296) looking like a stall — diagnosed as a harness invocation bug in
step 5, not a sim bug. Exit 143 from a timeout kill is a PASS when the log shows the
expected tick lines.

## 2026-12-26 — M1-005-wave-one-killable-tuning — wave-1 feasibility lever set (measured)
verified-on: 2026-12-26
systems: data/enemies, data/waves, sim/combat
supersedes: —

Locked levers (data-only, no GDD-pinned number moved): cinderling speed 3.0 → 5.0 t/s,
wave-1 spawn interval 30 → 240 ticks, wave-2 vent_north interval 30 → 60. Measured
(seed 1234): 3-bulb competent bot on pinned root nodes (11,7)/(12,7)/(13,7) = 6 kills /
0 leaks / SapLevel 100, clear 1284 ticks = 21.4 s (AC band 20–40 s); 1-bulb naive bot
(12,7) = 4 leaks / SapLevel 92 (tension preserved); wave-2 = exactly 3 leaks with wallet
32 + trickle < 40 (4th bulb unaffordable). At 5.0 t/s the north march is 96 ticks, so a
solo thorn kill lands after the leak tick — leaks are structural for naive play by design.
Downstream M3a-009 wave deltas: terminal 9403 / RunCap 9411.

## 2026-12-26 — M1-005-wave-one-killable-tuning — enemy speed/interval retunes cascade into pins + evidence
verified-on: 2026-12-26
systems: tests, PROGRESS/shared, data/waves
supersedes: —

A wave-table/enemy-stat retune re-pins 16 test files across both suites: the
WaveScriptTests 12-wave cascade is the biggest surface; PhaseStateMachine's
single-spawn script pin moved ~349 → 96 ticks; QaScriptTests' golden shifted 258 → 52
(one enemy). Shared evidence from earlier stories goes stale too — M3a-004's spawn-log/
state/stats were re-captured post-retune (speed=5, Sap 121; the 122→121 trickle shift is
wave-12 completion ~970→882 dropping one pulse). Pattern for future balance stories:
plan the full re-pin sweep + evidence re-capture in the impl plan, and record the
measured (not lever-table-approximated) latencies in the worklog.