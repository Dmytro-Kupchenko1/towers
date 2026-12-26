---
story-key: M1-005-wave-one-killable-tuning
step: 6b
subject: PROGRESS/stories/M1-005-wave-one-killable-tuning/test-plan.md + PROGRESS/stories/M1-005-wave-one-killable-tuning/impl-report.md
subject-revision: 247b690 + ab88b690 + c8338b2c
produced-at: 2026-12-26 23:50
---

# Manual QA Report: M1-005-wave-one-killable-tuning

## Verdict: PASS

All 11 test cases PASS. No bugs filed. One documented deviation (TC-09 dump-B tick, a plan
artifact error — see Deviations), one environment note (pre-existing build warnings).

## Environment

- Branch `sdlc/M1-005-wave-one-killable-tuning`, HEAD `247b690`. Step-5 code/data/test changes
  **uncommitted** in the working tree (verified `git status --short`: data/enemies.json,
  data/waves/heartwood.json, res/data copies, WaveOneKillabilityTests.cs untracked, 15 re-pinned
  test files, M3a-004 evidence re-capture). QA ran against the working tree; nothing committed.
- Stale-assembly checklist: `dotnet run --project tools/SyncData` executed;
  `diff -rq data src/Bloomfall.Game/res/data` → **EMPTY** (in sync).
- `dotnet build BLOOMFALL.sln` → **0 Error(s)**. First (full) build emitted 19 pre-existing
  CS8619 nullability warnings in untouched test files (SpriteCoverageTests.cs etc.); the
  incremental rebuild showed 0 Warning(s). Warnings are pre-existing, not story-induced.
- Editor-PID pre-flight: no Godot editor running (clean shell).
- Godot: `/Applications/Godot_mono.app/Contents/MacOS/Godot` — v4.8.stable.mono.
  `--` separator used on every invocation (step-5 finding). Exit 143 (SIGTERM sleep+kill) is the
  expected termination — Boot has no auto-quit by design.
- Seed: **1234** everywhere.
- Evidence dir: `PROGRESS/shared/M1-005-wave-one-killable-tuning/evidence/`.

## Results

| Case | AC | Mode | Result | Evidence |
|------|----|------|--------|----------|
| TC-01 | AC 1 + AC 6 | headless (xunit) | PASS | evidence/TC-01.log |
| TC-02 | AC 2 | headless (xunit) | PASS | evidence/TC-02.log |
| TC-03 | AC 4 | headless (xunit) | PASS | evidence/TC-03.log |
| TC-04 | AC 5 (wave 2) | headless (xunit) | PASS | evidence/TC-04.log, evidence/TC-04b.log |
| TC-05 | AC 5 (wave 4 smoke) | headless (xunit) | PASS | evidence/TC-05.log |
| TC-06 | AC 3 | headless (doc/data audit) | PASS | evidence/TC-06.audit.txt |
| TC-07 | AC 7 (suites) | headless (build + xunit) | PASS | evidence/TC-07.log |
| TC-08 | AC 7 (scripted-loop smoke) | headless (Godot) | PASS | evidence/TC-08.log |
| TC-09 | AC 1/2/5 (harness dumps) | headless (Godot) | PASS | evidence/TC-09.log, TC-09B.log, TC-09.chain.json, TC-09.naive.json, TC-09.chain.qa.txt, TC-09.naive.qa.txt |
| TC-10 | Determinism re-run | headless (Godot) | PASS | evidence/TC-10.log, TC-10.chain2.json, TC-10.chain.qa.txt |
| TC-11 | Regression: M3a-004 evidence | headless (xunit + probe) | PASS | evidence/TC-11.log, TC-11.spawn-log.txt, TC-11.state.json |

### Per-case detail

- **TC-01 (AC 1 + AC 6):** `WaveOne_ThreeBulb_FrontRow_CleanClear_Pinned` and
  `WaveOne_ClearDuration_FeelBand` both `Passed! - Failed: 0, Passed: 1`, exit 0. 3-bulb
  (11,7)/(12,7)/(13,7) → 6 kills / 0 leaks / SapLevel 100 / clear (park) 1284 ticks = 21.4 s
  ∈ [1200, 2400].
- **TC-02 (AC 2):** `WaveOne_OneBulb_FrontRow_LeakFloor_Pinned` exit 0. 1 bulb (12,7) → 4 leaks
  ≥ 3 at {336, 576, 816, 1056}; SapLevel 92 ≤ 94; 2 kills (t86, t1285).
- **TC-03 (AC 4):** `FirstEngagement_AtLeast3TilesBeforeHeartwood_Pinned` exit 0. First thorn
  engagement on lane_north at (12,4) (t54): Chebyshev 4 ≥ 3 from Heartwood (12,8) — regression
  pin, geometry unchanged.
- **TC-04 (AC 5 wave 2):** `Wave2_ThreeBulb_AtMostThreeLeaks_Pinned` +
  `Wave2_FourthBulb_Unaffordable_Pinned` both exit 0, Passed 1. Wave-2 chained from park 1284:
  spawns {1285, 1344, 1404, 1464, 1464, 1494, 1524, 1584, 1644, 1704}; exactly 3 leaks
  {1596 E, 1620 N, 1626 E} ≤ 3; SapLevel 94 > 0 (no defeat); park 1788. Wallet 32 at arm,
  < 40 through every Combat tick → 4th bulb rejected InsufficientSap; completion wallet 68.
- **TC-05 (AC 5 wave 4 smoke):** `Wave4_Pressure_Smoke_NoCrash_NoSoftlock` exit 0, Passed 1.
  Chain w1→w4 (auto-Ready): wave 4 arms at the wave-3 park anchor, spawns exactly 11 at
  vent_east (23,8); no crash, no soft-lock (wave 4 parks Tending); SapLevel > 0 (no defeat).
- **TC-06 (AC 3):** doc/data audit (evidence/TC-06.audit.txt). (a) worklog cycle-1 entry +
  impl-report Decision record carry the 3-row lever table (3.0→5.0, 30→240, 30→60) with
  rationale. (b) data levers verified: cinderling `speed_tiles_per_sec` == 5.0
  (data/enemies.json); wave-1 `spawn_interval_ticks` == 240 and wave-2 `vent_north` group
  interval == 60 (data/waves/heartwood.json; vent_east stays 30/start_due 180). (c) GDD-pinned
  values unchanged: thorn 12 DMG / 1.0 RATE (data/organs.json), bulb `sap_cost` 40
  (data/frames.json), cinderling HP 20 / leak 2 (data/enemies.json), `starting_sap` 120
  (data/fertility.json). No GDD-pinned lever moved → **no CONSISTENCY_AUDIT row required**
  (stated explicitly in the Decision record).
- **TC-07 (AC 7 suites):** `dotnet build BLOOMFALL.sln` 0 Error(s); Sim **316/316**, Game
  **205/205**, Tool **58/58** — each `Passed! - Failed: 0`.
- **TC-08 (AC 7 scripted-loop smoke):** `Godot --headless . -- --scripted-loop`, exit 143
  (SIGTERM, expected). Log has `Bloomfall scripted loop — planted (11,8) ok=True` ×1,
  `Ready issued (ok=True)` ×1, `wave 2 active` ×2, `Bloomfall wave advance — wave 1 cleared,
  wave 2 active` ×1, **21×** `Bloomfall sim tick`, **0** `SCRIPT ERROR` / `null instance` /
  `Cannot instantiate` / `FAILED (`.
- **TC-09 (AC 1/2/5 harness dumps):** QA harness (`--qa-script`, BACKLOG-005).
  - **Dump A (competent chain)** — `seed 1234 / place bulb 11 7 / 12 7 / 13 7 / advance 1300 /
    ready / advance 600 / dump-state`: log shows `place ok` ×3, `advance ok` ×2, `ready ok`,
    `dump-state ok`, `Bloomfall QA preflight`, `wave 1 cleared, wave 2 active`. State:
    `Wave == 2`, `Phase == Tending (2)`, `tick == 1788`, `SapLevel == 94`, `Sap.Amount == 68`,
    `schema_version: 1`. 3 leaks occurred (100 − 3×2 = 94). ✓
  - **Dump B (naive)** — `seed 1234 / place bulb 12 7 / advance 1300 / dump-state`: log shows
    `place ok`, `advance ok`, `dump-state ok`. State: `Wave == 1`, `Phase == Tending (2)`,
    `tick == 1285`, `SapLevel == 92` (4 leaks × 2 = 8 Sap lost). ✓ on Wave/Phase/SapLevel;
    tick deviation recorded below.
- **TC-10 (determinism):** script A re-run verbatim → `cmp TC-09.chain.json TC-10.chain2.json`
  **exit 0** — dumps byte-identical (seed 1234; envelope carries no timestamp fields).
- **TC-11 (M3a-004 regression):** (a) `Wave12_EscortSquads_DuesCountsAndStatsPin` exit 0,
  Passed 1 — SoloistTests re-pinned (escort speed 5.0f, last escort leak 750+132=882).
  (b) Staleness confirmed: the **committed HEAD** baseline of
  `PROGRESS/shared/M3a-004-soloist-minimal-boss/evidence/TC-01.spawn-log.txt` / `TC-01.state.json`
  is pre-retune (escort `speed=3`, `Sap Amount 122`); the **working tree** was already re-captured
  by step 5 (`git status` shows them Modified; impl-report Files changed records it) with the
  post-retune values (`speed=5`, `Sap Amount 121`). (c) Independent re-capture via a throwaway
  probe (golden wave-12 arm, seed 1234, `WaveActiveSinceTick=0`, BeginWave, drive 970 ticks):
  17 spawns (soloist t1 [12,0] 300 HP + 16 cinderling escorts, dues 300/540); escorts `speed=5`;
  state Phase Victory(3), Wave 12, `Sap.Amount == 121`, `SapLevel == 43`. Trickle arithmetic
  explains 122→121: pre-retune wave-12 completion ~970 → 2 trickle pulses (ticks 480, 960) →
  Sap 122; post-retune last escort leaks at 750+132=882 → 1 pulse (480) → Sap 121.
  `TC-11.spawn-log.txt` / `TC-11.state.json` are **byte-identical** to step-5's re-capture
  (diff empty). M3a-004 evidence files were not modified by 6b beyond step-5's recorded
  re-capture.

## Bugs found

None.

## Golden evidence

Not applicable — sim-only surface, no view-ux ACs, no GUI-only cases (test-plan Out of scope:
step 6c not applicable to this story). All cases headless.

## Deviations

1. **TC-09 dump-B tick = 1285, plan said 1296.** 1296 is the wave-1 **leak-only** completion
   anchor (no plants). With the bulb planted on (12,7), the 6th cinderling (spawn 1200) is killed
   by the solo thorn at t1285 — before its leak at 1296 — so the wave parks at 1285. The plan is
   internally inconsistent here: its own TC-02 pins the t1285 kill. The canonical xunit pin
   (`WaveOne_OneBulb_FrontRow_LeakFloor_Pinned`) passes with the identical schedule (spawns
   {1,240,…,1200}, 2 deaths, leaks {336,576,816,1056}, SapLevel 92), and the harness dump
   matches it. **Plan artifact error, not a product bug** — AC 2 (≥ 3 leaks, SapLevel ≤ 94) is
   fully satisfied (4 leaks, SapLevel 92).
2. **Build warnings.** The first full `dotnet build BLOOMFALL.sln` emitted 19 CS8619 nullability
   warnings in pre-existing, untouched test files (e.g. SpriteCoverageTests.cs:144); the plan
   expected 0 Warning(s). The incremental rebuild showed 0 Warning(s). Warnings are pre-existing
   and story-independent; the gate criterion (0 Error(s) + green suites) is met.
3. **TC-04 second filter** logged to `TC-04b.log` (plan named a single `TC-04.log`; both filter
   outputs are preserved).
4. **TC-11 working-tree state differs from the plan's staleness claim.** The plan (written 23:34)
   recorded the M3a-004 evidence as stale (speed=3, Sap 122); that staleness applies to the
   **committed HEAD** baseline. Step 5's finish (23:42) had already re-captured the working-tree
   files to the post-retune values. 6b verified this independently with a fresh throwaway probe
   (byte-identical to step-5's re-capture) rather than re-modifying the M3a-004 files.
