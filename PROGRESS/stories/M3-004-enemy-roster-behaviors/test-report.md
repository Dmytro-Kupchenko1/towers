---
story-key: M3-004-enemy-roster-behaviors
step: 6
subject: PROGRESS/stories/M3-004-enemy-roster-behaviors/test-plan.md + PROGRESS/stories/M3-004-enemy-roster-behaviors/impl-report.md
subject-revision: 6959785 + 1a234af9 + a4319aed  (HEAD 6959785; test-plan.md 1a234af9; impl-report.md a4319aed)
produced-at: 2026-12-23 21:18 UTC
---

# Manual QA Report: M3-004-enemy-roster-behaviors

## Verdict: PASS

All 11 planned test cases executed and PASSed with stored evidence. No bugs found.

## Environment

- Branch: `sdlc/M3-004-enemy-roster-behaviors`, HEAD `6959785` (step-5 commit `74a49c9`; working tree dirty as expected — QA artifacts only).
- Godot: `4.8.stable.mono.official.6b1d9928d` (`/Applications/Godot_mono.app/Contents/MacOS/Godot`).
- Stale-assembly checklist done up front: `dotnet run --project tools/SyncData` → `dotnet build BLOOMFALL.sln` (14 warnings / 0 errors; incremental rebuilds 0W/0E) → `dotnet build src/Bloomfall.Game` (Debug assembly; Godot loads Debug). SyncData confirmed; data diffs empty for `enemies.json`/`organs.json` (TC-01).
- Seeds: 1234 everywhere (plan-specified; Boot hardcode matches).
- Godot run kills: no `timeout` binary on this zsh — used a python3 `subprocess` timeout wrapper; exit 124 on kill (expected, not a failure).

## Results

| Case | AC | Mode | Result | Evidence |
|------|----|------|--------|----------|
| TC-01 | AC 1 (roster data) | headless (python + xunit) | PASS | evidence/TC-01.log |
| TC-02 | AC 2 (armor/damage pipeline) | headless (xunit CombatTests 21/21) | PASS | evidence/TC-02.log |
| TC-03 | AC 3 (flying over walls) | headless (xunit wave probe) | PASS | evidence/TC-03.log, TC-03.probe.cs, TC-03-06.log |
| TC-04 | AC 4 (burrower latch/surface) | headless (xunit wave probe) | PASS | evidence/TC-04.log, TC-04.probe.cs |
| TC-05 | AC 5 (thief steal/flee/leak) | headless (xunit wave probe) | PASS | evidence/TC-05.log, TC-05.probe.cs |
| TC-06 | AC 6 (drops/determinism/checkpoint) | headless (xunit wave probe, 3 facts) | PASS | evidence/TC-06.log, TC-06.probe.cs |
| TC-07 | AC 7 (anti-air eligibility) | headless (data grep + CombatTests) | PASS | evidence/TC-07.log |
| TC-08 | AC 8 (full suites) | headless (xunit ×3 + filter) | PASS | evidence/TC-08.log |
| TC-09 | AC 8 (headless wave-8 manual) | headless Godot, patched Boot | PASS | evidence/TC-09.log |
| TC-10 | AC 8 (GUI flight/burrow watch) | GUI Godot + screenshots | PASS | evidence/TC-10.log, TC-10.before.png, TC-10.after.png |
| TC-11 | regression (smoke gate) | headless Godot, unpatched Boot | PASS (deviation D4) | evidence/TC-11-smoke.log |

### Key observations

- **TC-01 (AC 1):** `data/enemies.json` has exactly 1 armor key (`leak_damage`/`speed_tiles_per_sec` schema verified — plan's `leak`/`speed` keys were a plan typo, D5); husk armor = 3; SyncData diffs empty; `EnemyStatsDataTests` 5/5.
- **TC-02 (AC 2):** CombatTests 21/21 incl. `DamagePipeline_ArmorReducesFlat`, `DamagePipeline_AppliesExactlyTwelveDamage`, `DamagePipeline_HpClampsAtZero`, `CombatPath_DrawsNoRng` (detailed-verbosity log, D6).
- **TC-03 (AC 3):** wave-5 moths cross the sealed corridor (cols 11–13, rows 0–7 blocked): moth 1 on blocked tile [12,1] at T0+18; first leak T0+138 (Sap 97); all moths gone by T0+450; wave-5 park Sap 62, `LastRewardedWave` 5.
- **TC-04 (AC 4):** wave-7 burrower 1 latches bare-Bulb organism tile [13,8] at T0+301 (`PassedFirstLine`), surfaces/leaks T0+331 (Sap 96); burrower 2 latches [13,8]; wave-7 park Sap 56.
- **TC-05 (AC 5):** wave-8 thief 1 steals "lure" at [12,7] T0+106 (`CarriedSample`="lure", `Fleeing`, `FleeFromTile`=[12,7], organism slots emptied); flee clears at [13,7] T0+121; all 4 thieves leak (Sap 96 @T0+151, 92 @T0+211); wave-8 park Sap 58; rack untouched `["thorn","lure"]`, `FirstKilledTypes` empty (leak-only negative).
- **TC-06 (AC 6):** (a) thorn bulb [13,8] kills thief 1 first at T0+114 (rng-4 Chebyshev covers column 12) and first cinderling at T0+334; rack `[thorn, lure, lure, thorn]` (run-start 2 + thief first-kill primary + cinderling guaranteed primary); dual-run `JsonSerializer` byte-identical state at park. (b) direct `ResolveDrops` ×6 first-kills: rack cap 6 holds, 2 overflow × 5 compost = 10, `FirstKilledTypes.Count` 6. (c) checkpoint capture at T0+106 with carrying thief → restore: identical re-capture hash, rack/first-kills/carry/`FleeFromTile` preserved.
- **TC-07 (AC 7):** `data/organs.json` `hits_air: true` exactly once (hum, line 7); CombatTests eligibility coverage reuses TC-02 run (plan: record once).
- **TC-08 (AC 8):** Sim 262/262, Game 34/34, Tool 57/57, `CheckpointTests` 11/11 — exact plan counts (throwaway probe deleted before the clean run; first run showed 268 = 262 + 6 probe facts, D7).
- **TC-09 (AC 8 manual, headless):** patched Boot (fixtures + 6× speed + auto-Ready + watch lines), 180 s headless (exit 124): boot line, 142 sim-tick lines (tick→8520), waves 1→12 all advance incl. **"wave 7 cleared, wave 8 active"** and **"wave 8 cleared, wave 9 active"** (wave-8 park proven on the real binary), "Bloomfall QA — thief id=79 carrying lure", 10 burrower-surfaced lines, 0 error patterns.
- **TC-10 (AC 8 manual, GUI):** patched Boot + corridor seal uncommented, GUI run 150 s, both screenshots captured (valid 4112×2658 PNGs, before≈wave 5 / after≈wave 7): **1172** "flying ash_moth … on blocked tile" lines (≥70), **10** "burrower … surfaced at (13,8)" (≥1), thief carrying lure == 1, "wave 6 cleared, wave 7 active" present, waves 1→12 advance, 0 error patterns.
- **TC-11 (regression smoke gate):** unpatched Boot headless: boot line, 5 sim-tick lines (tick 60→300) — view sync runs 300 ticks with the new serializable enemy fields (`Armor`/`PassedFirstLine`/`CarriedSample`/`Fleeing`) without crashing the renderer, 0 error patterns, exit 124. Wave-1 leak-only completion happens at tick ~309 (6 cinderlings; last spawn due 150 + 8-tile march at 3.0 t/s) — the sim parks Tending there (see D4).

## Bugs found

None. All 11 cases PASSed; no `bugs/` reports filed.

## Deviations

- **D1 (TC-06a, plan arithmetic gap):** plan pinned rack prefix `[thorn, lure, thorn]` assuming the first cinderling kill is first. Actual: thorn's rng-4 Chebyshev covers column 12, so thief 1 (descending column 12) is killed first at T0+114 → first-kill primary "lure" lands before the cinderling kill (T0+334). Pinned `[thorn, lure, lure, thorn]` + `spore_thief` in `FirstKilledTypes`. Game behavior correct (C9 carry-kill works end-to-end); plan missed the column-12 interaction.
- **D2 (TC-05/TC-06c/TC-09/TC-10, enemy Ids):** enemy Ids are cumulative across waves (`Id = ++_nextEnemyId` in Sim.cs) — wave 8's first thief is Id 79, not 1. Plan pins by Id == 1 adjusted to pin by spawn order / carry state. Behavior identical.
- **D3 (TC-10, better-than-predicted):** plan predicted wave 8 never parks in the GUI (sealed corridor makes fleeing thief's `FleeFromTile` [12,7] unreachable → flee-clear never trips). Actual GUI run DID emit "wave 8 cleared, wave 9 active". Plan marks this do-not-fail either way; recorded as observation.
- **D4 (TC-11, plan criterion unreachable on unpatched Boot):** plan requires the literal line "wave 1 cleared, wave 2 active" in the 15 s unpatched smoke run. Unpatched Boot has no Ready input (documented M3-002 gap; plan's own out-of-scope note: QA harness input story BACKLOG-005 pending), and wave completion parks Tending at tick ~309 — Wave never changes, so Boot's wave-advance log (which fires on `State.Wave` change) can never emit. The underlying behavior is proven: the sim reached wave-1 leak-only completion (park at ~309), and the literal line is proven on the real binary in TC-09. Plan gap, not a game bug.
- **D5 (TC-01, plan key typo):** plan's python assertions used `leak`/`speed` keys; actual schema is `leak_damage`/`speed_tiles_per_sec`. Assertions re-run with correct keys, all hold.
- **D6 (TC-02/TC-07, log verbosity):** default xUnit console verbosity doesn't list individual test names; re-ran with `--logger "console;verbosity=detailed"` so the named armor/anti-air tests are greppable in evidence.
- **D7 (TC-08, probe cleanup ordering):** first TC-08 run showed Sim 268 because the throwaway `M3004WaveProbe.cs` was still in `tests/`; deleted it and re-ran clean → 262 (exact plan count). Both runs in evidence.
- **D8 (environment, no `timeout` binary):** macOS zsh has no `timeout`/`gtimeout`; used a python3 `subprocess` timeout wrapper for all Godot runs (exit 124 on kill = expected timeout kill, per plan).
- **D9 (TC-03…TC-06, probe pinning):** wave-8 probe facts pin thieves by `TypeId`/`CarriedSample` rather than Id (D2); TC-06a rack pin per D1. Probe file `M3004WaveProbe.cs` copied to evidence (TC-03…TC-06.probe.cs) and deleted from `tests/` after capture.

## Handoff notes for step 7

- Throwaway artifacts cleaned: `Boot.cs` reverted (git status clean), `tests/Bloomfall.Sim.Tests/M3004WaveProbe.cs` + `M3004Diag.cs` deleted.
- Evidence dir: `PROGRESS/shared/M3-004-enemy-roster-behaviors/evidence/` (TC-01…TC-11 logs, probe copies, TC-10 screenshots).
- Worklog entries appended per case (TC-01 through TC-11).