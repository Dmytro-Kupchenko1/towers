---
story-key: M1-005-wave-one-killable-tuning
step: 5
subject: PROGRESS/stories/M1-005-wave-one-killable-tuning/impl-plan.md + PROGRESS/stories/M1-005-wave-one-killable-tuning/impl-plan-evaluation.md
subject-revision: dea1457 + 267ebf45 + 95f837eb
produced-at: 2026-12-26 23:32
---

# Implementation Report: M1-005-wave-one-killable-tuning

**Provenance:** HEAD `dea1457` · impl-plan sha256 `267ebf45…` · impl-plan-evaluation sha256 `95f837eb…` · subject-revision `dea1457 + 267ebf45 + 95f837eb`

## Branch

`sdlc/M1-005-wave-one-killable-tuning` (cut from default branch at `dea1457`).
Working tree left **uncommitted** for step 7 (review/commit/PR).

## Cycles executed

Solo mode, full lane, 3 cycles — every cycle red → green observed in one context.

| Cycle | Scope | RED | GREEN |
|---|---|---|---|
| 1 | Data levers + full Sim-suite re-pin | assertion-red: `WaveOneKillabilityTests` (3 tests) fail pre-tuning — 3-bulb 5 kills/1 leak/SapLevel 98, clear 309 ticks; wave-2 5 leaks | Levers applied + SyncData; 3/3 pass; Sim suite re-pinned via throwaway probe `M1005RepinProbe` (P1–P11, deleted): 323/323 PASS |
| 2 | AC 4 regression + AC 5 wave-2/wave-4 hardening pins | pin-hardening per impl-plan line 114 (pre-cycle-1 data: wave-2 pin fails at 5 leaks, interval 30, s=3.0); two empirical pin-fix iterations (due-d-at-anchor+d convention; wave-2 park 1788 not 1757) | `WaveOneKillabilityTests` extended 3 → 7 tests, all green; Sim suite 316/316 PASS |
| 3 | Finish: Game.Tests re-pin + full verification + smoke gate | six pre-retune pins failed against retuned data (ViewSyncTests ×3, ToolBeltHudTests, WavePreviewHudTests, HudLabelTests) | All re-pinned empirically (seed 1234, shipped data); Game.Tests 205/205 PASS; smoke gate PASS |

## Files changed

**Data (the retune itself):**

- `data/enemies.json` — cinderling speed 3.0 → 5.0 t/s (+ `$comment_m1_005_tuning` marker).
- `data/waves/heartwood.json` — wave-1 `spawn_interval_ticks` 30 → 240; wave-2 `vent_north` group `spawn_interval_ticks` 30 → 60 (vent_east untouched: interval 30, start_due 180).
- `src/Bloomfall.Game/res/data/enemies.json`, `src/Bloomfall.Game/res/data/waves/heartwood.json` — SyncData copies (run after every data edit and before the smoke gate).

**Tests — new:**

- `tests/Bloomfall.Sim.Tests/WaveOneKillabilityTests.cs` (7 tests): 3-bulb clean clear (6 kills / 0 leaks / SapLevel 100 / clear 1284 ticks = 21.4 s); 1-bulb ≥3 leaks (measured 4: {336, 576, 816, 1056}, SapLevel 92); AC 4 first-engagement t54@(12,4), Chebyshev 4 ≥ 3 from Heartwood; wave-2 3-bulb exactly 3 leaks {1596, 1620, 1626} / SapLevel 94 / park 1788; wave-2 4th bulb unaffordable (wallet 32 → 33 < 40 through every Combat tick; completion wallet 68); wave-4 pressure smoke (no crash, no soft-lock, SapLevel > 0).

**Tests — re-pinned (Sim suite, cycle 1):**

- `PhaseStateMachineTests.cs` (parks 1296/1812/2402/3142/3664/4194/4994/5734/6684/7361/8521, terminal 9403, RunCap 9411)
- `WaveScriptTests.cs` (176-entry spawn table, completions, grants, Wave4PressureE2E window)
- `WaveOneLoopTests.cs` (kills t66/t324/t576/t816, 6 kills/0 leaks)
- `EnemyStatsDataTests.cs` (5.0f ×2), `WaveDataTests.cs` (interval 240; wave-2 N group 0/60)
- `EnemyMarchTests.cs` (dues i×240, 5.0f; hand-built fixtures keep own 3.0/interval-30 movement pins — documented in file header)
- `RunDataRootTests.cs` (T160/T309), `DeterminismTests.cs` (4000-cap chain), `EconomyTests.cs` (T481/T3600/T5400/park 1296/accumulator), `SoloistTests.cs` (escort 5.0f, escort leak 882)

**Tests — re-pinned (Game suite, cycle 3):**

- `QaScriptTests.cs` — `Fixture_WaveCombat` golden tick 258 → 52 (script restructured seed/place/advance 52/feed/dump); `WaveCombatDump_SatisfiesCaptureAssert` comment due 150 → 1200.
- `ViewSyncTests.cs` — 3 tests + header: wave-1 pins 1/30/150/160/309 → 1/97/240/336/1296; pool-reuse pins (TotalCreated stays 1 with one enemy on the lane at a time).
- `WavePreviewHudTests.cs`, `HudLabelTests.cs` — leak-only park 309 → 1296.
- `ToolBeltHudTests.cs` — park 309 → 1296 + late sickle re-spend at tick ≥ 1000 (7 s attuned cooldown would burn out before the longer park; freeze-window assertions unchanged).

**Other:**

- `PROGRESS/stories/M1-005-wave-one-killable-tuning/worklog.md` — steps 1–5 + cycles 1–3 + finish log.
- `PROGRESS/shared/m1005-smoke-gate.log` — smoke-gate evidence (new).
- `PROGRESS/stories/M1-005-wave-one-killable-tuning/pipeline.json` — orchestrator's step-4 bookkeeping (head 2ca6b43 → dea1457), not a step-5 edit.
- `PROGRESS/shared/M3a-004-soloist-minimal-boss/evidence/TC-01.*`, `TC-03.stats.txt` — QA evidence re-captured under the retuned data (Sap 122 → 121 at the capture point); see Open issues.

## Data changes

Chosen lever set (compound speed + interval + wave-2 N-group interval), probe-verified empirically before applying:

| Lever | Before | After | File |
|---|---|---|---|
| cinderling speed (t/s) | 3.0 | 5.0 | `data/enemies.json` |
| wave-1 `spawn_interval_ticks` | 30 | 240 | `data/waves/heartwood.json` |
| wave-2 `vent_north` group interval | 30 | 60 | `data/waves/heartwood.json` |

**Decision record (M3-002 precedent):** the compound speed+interval set was chosen over thorn-damage/bulb-cost alternatives because it keeps every GDD Appendix pin untouched (thorn 12/1.0, bulb 40, cinderling 20 HP/leak 2, starting Sap 120), makes wave 1 structurally killable for the 3-bulb bot (solo kill latency spawn+85 < north march 96), and lands wave 2 at exactly 3 leaks via the N-interval lever with the E squad unchanged. **No GDD-pinned lever moved → no CONSISTENCY_AUDIT row required (AC 3).** Sim code untouched — data-only retune, no seam.

**MEASURED numbers (seed 1234, shipped data — evaluator note (a): measured, not lever-table approximations):**

- March: 5.0 t/s = 12 ticks/tile → north (8 tiles) 96 ticks, leak recorded at (12,7) = spawn+96; east (11 tiles) 132, leak at (13,8) = spawn+132.
- 3-bulb front row (11,7)/(12,7)/(13,7): kills t54@(12,4) [spawn+53], t312@(12,6) [+72], t564@(12,7) [+84], t804@(12,7) [+84] + 2 pile-merge joins = **6 kills / 0 leaks / SapLevel 100 / clear (park) 1284 ticks = 21.4 s ∈ [20, 40] s**.
- 1-bulb (12,7): kills t86 (spawn+85) + t1285, leaks {336, 576, 816, 1056} = **4 ≥ 3 / SapLevel 92**.
- Wave-1 leak-only completion anchor: **1296** (spawns {1, 240, …, 1200}, leaks {97, 336, …, 1296}).
- Wave-2 chained from wave-1 park 1284: spawns {1285, 1344, 1404, 1464, 1464, 1494, 1524, 1584, 1644, 1704}; exactly **3 leaks** {1596 E, 1620 N, 1626 E} / SapLevel 94 / park 1788; wallet 32 at arm (< 40 through wave 2 → 4th bulb unaffordable), completion 68.
- Truncated single-spawn terminal = 97 (PhaseStateMachine pin).

**Wave deltas for downstream M3a-009** (leak-only chain anchors): wave-1 clear 309 → 1284 (3-bulb) / 309 → 1296 (leak-only); wave-2 arm 309 → 1296, completion 738 → 1812; wave-3 1328 → 2402; wave-4 2068 → 3142; terminal 8530 → 9403 (RunCap 9411).

## Full verification

Stale-assembly checklist honored (SyncData → build → run).

- `dotnet build BLOOMFALL.sln` — **0 Warning(s), 0 Error(s)**.
- `dotnet test tests/Bloomfall.Sim.Tests` — **316/316 PASS** (baseline pre-story: 28 failed / 284 passed).
- `dotnet test tests/Bloomfall.Game.Tests` — **205/205 PASS**.
- `dotnet test tests/Bloomfall.Tool.Tests` — **58/58 PASS** (in sln; ran it too).
- **Godot smoke gate — PASS** (diff touches `src/Bloomfall.Game/res/data` via SyncData, so the gate is active):
  - Invocation: `Godot --headless . -- --scripted-loop` from `src/Bloomfall.Game` after SyncData + build.
  - Log: `Bloomfall scripted loop — planted (11,8) ok=True`, `Ready issued (ok=True)`, `wave 2 active`, `Bloomfall wave advance — wave 1 cleared, wave 2 active`, 21× `Bloomfall sim tick` lines, **0** `SCRIPT ERROR` / `null instance` / `Cannot instantiate C# script`.
  - Exit 143 (SIGTERM kill — Boot has no auto-quit after `_scriptDone` by design; `timeout`/`gtimeout` not installed on this machine, sleep+kill is the equivalent of the CI pattern's 124).
  - Evidence: `PROGRESS/shared/m1005-smoke-gate.log`.
  - **ScriptTickBudget stays 4000** — wave-1 leak-only park 1296 (scripted terminal ≈ 1300) fits without a bump; no bump needed.

## Deviations from plan

1. **QaScriptTests golden tick 258 → 52, one enemy not two.** Evaluator note (c) predicted the golden shifts to "two enemies near (12,1)"; empirical probe showed the interval-240 retune leaves exactly ONE cinderling on the lane at a time, and for spawns ≥ 240 the thorn's hit resolves same-tick at distance 0 so no in-flight projectile ever appears for the second enemy. Tick 52 is the only combat-juice frame (cinderling@(12,4) hp 20 + 1 projectile in flight); script restructured to seed/place/advance 52/feed/dump, log pins renumbered to lines 2/3/4/5.
2. **ToolBeltHudTests late re-spend.** The park moved 309 → 1296, so the 7 s attuned sickle cooldown (420 ticks) would burn out before park; added a re-spend at tick ≥ 1000 (cooldown runs to 1420, frozen ≈ 2.07 s > 0 at park). Freeze-window assertions unchanged — test logic preserved.
3. **ViewSyncTests pool-reuse pins.** Plan/old pins assumed pool reuse observable as TotalCreated growth (2 → …); with one enemy on the lane at a time the single pooled view is reacquired, so TotalCreated stays 1 and FreeCount oscillates 0 ↔ 1. Re-pinned to the observed semantics.
4. **Cycle-2 RED is pin-hardening.** Per impl-plan line 114, cycles 2–3 encode post-retune numbers; pre-retune RED evidence is the cycle-1 probe (wave-2 5 leaks at interval 30/s=3.0), documented in the worklog rather than re-run against reverted data.
5. **Smoke invocation needed the `--` separator.** First scripted-loop runs stalled at tick 1260: without `--`, `OS.GetCmdlineUserArgs()` is empty → `_scriptedLoop=false` → real-time-delta path; `Sim.Advance` is Combat-gated, so the sim parked Tending at 1296 and froze (CPU idle, no terminal lines). Harness-level fix only — no code change. Cross-probed with the QA-script hook (`-- --qa-script` seed/advance 1296/ready/dump-state → tick 1296, Combat, wave 2, SapLevel 88) which proved the sim layer green independently.

## Open issues

1. **M3a-004 shared evidence re-captured under retuned data** (`PROGRESS/shared/M3a-004-soloist-minimal-boss/evidence/TC-01.spawn-log.txt`, `TC-01.state.json` Sap 122 → 121, `TC-03.stats.txt`). It is wave-1 economy downstream of this retune; step 6b/7 should re-verify M3a-004's TCs against the new numbers or accept the re-capture.
2. **M3a-009 (downstream, same wave table)** must re-derive its pins from the deltas above (wave-1 clear 1284/1296, terminal 9403, RunCap 9411).
3. **WaveScriptTests' 176-entry spawn table** is the largest re-pin surface; it is stable against shipped data (316/316 green) but any future wave-table edit re-opens it.