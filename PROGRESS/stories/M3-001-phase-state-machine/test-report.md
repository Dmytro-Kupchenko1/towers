---
story-key: M3-001-phase-state-machine
step: 6b
subject: test-plan.md + impl-report.md
subject-revision: f120bf1 + 1b0b3515 + cb01f727
produced-at: 2026-12-22 22:39
---

# Manual QA Report: M3-001-phase-state-machine

## Verdict: PASS

All 14 planned test cases executed and passed. No bugs filed.

## Environment

- Branch: `sdlc/M3-001-phase-state-machine`, HEAD `f120bf1` (= `main`), working
  tree dirty with the uncommitted step-5 implementation (verified per the plan's
  environment contract before each case batch).
- Godot: 4.8.stable.mono (`/Applications/Godot_mono.app/Contents/MacOS/Godot`).
- Seed: **1234** everywhere (hardcoded in the harnesses and `Boot._Ready`).
- Stale-assembly checklist (AGENTS.md AC 3), executed before all runs:
  1. `dotnet run --project tools/SyncData` — synced `data/` → `src/Bloomfall.Game/res/data`.
  2. `dotnet build BLOOMFALL.sln` — **0 errors, 0 warnings** (solution build;
     includes `Bloomfall.Game` Debug assembly Godot loads).
  3. Fresh process runs (headless + GUI binary launches — each is a fresh
     in-memory assembly; no editor session was open to go stale).
- Baseline match with impl-report Cycle 9: build 0 errors; Sim.Tests 209/209;
  Game.Tests 34/34; boot line `Bloomfall boot — run seeded, phase=Combat`.

## Results

| Case | AC | Mode | Result | Evidence |
|------|----|------|--------|----------|
| TC-01 | AC 1 | headless | PASS — `PhaseStateMachine_ScoutingBeginWaveEntersCombat_TendingFrozen` (1/1): fresh run Scouting/Tick 0 after `Advance(10f)`; `BeginWave()` → Combat, Wave 1; leak-only wave 1 parks at tick 309, `LastRewardedWave == 1`; Ready → Wave 2, `WaveActiveSinceTick == 309`; first cinderling due 0 at T+1 (tick 310). | evidence/TC-01.log |
| TC-02 | AC 2 | headless | PASS — 3/3: `Wave1CompletionParksTending_ReadyArmsWave2`, `Wave2CompletionParksTending` (wave-2 leak-only park pin **185**), `WaveScript_RewardsOnceEach` (+30 once via `LastRewardedWave` gate; no auto `Wave++` in-tick). | evidence/TC-02.log |
| TC-03 | AC 3 | headless | PASS — `ReadySeam_ScoutingRejected_TendingAccepted_CombatRejected` (1/1): Scouting/Combat → `PhaseIllegal` with phase-naming detail; Tending → accepted, `Wave++`, `WaveActiveSinceTick` re-anchored, Phase Combat. | evidence/TC-03.log |
| TC-04 | AC 3, AC 5 | headless | PASS — 3/3: `Wave4CompletionVictoryIsTableDriven` (park unconditional via table-driven `HasWave(wave+1)`; impl-report deviation 1 honored), `SapOnlyWave5CompletesOnSapGate_LockedUntilTendingReady` (SapLevel ≥ 54 gate; **+54 granted once**, Phase Tending; locked below gate), `ReadyPreview_Wave1AndWave4`. Pins verified in test bodies: 309/185/2068 parks, `WaveSapRewards[5] == 54`. | evidence/TC-04.log |
| TC-05 | AC 4 | headless | PASS — 3/3: `ScoutingFrozen_TendingFrozen_VictoryFrozen`, `Trickle_ScoutingAndTending_ZeroAccrual`, `Trickle_AccumulatorPreservedAcrossFreeze` — Tick/trickle/decay/cooldowns/statuses frozen, accumulator preserved, no drift. | evidence/TC-05.log |
| TC-06 | AC 7 | headless | PASS — 2/2: `Cooldowns_TickOnlyInCombat` + `PhaseStateMachine_CommandMatrix_AcrossPhases` — sickle/shears cooldowns tick Combat-only; frozen across Tending, resume from frozen value. | evidence/TC-06.log |
| TC-07 | AC 6 | headless | PASS — 4/4: `PhaseStateMachine_CommandMatrix_AcrossPhases` + `Harvest_PhaseGate_ScoutingAndVictoryDefeatRejected` (parameterized theory): Plant/Harvest/UseTool/Prune/Feed legal Combat ✓ Tending ✓, `PhaseIllegal` elsewhere; Ready Tending-only; phase gate is validation step (1). | evidence/TC-07.log |
| TC-08 | AC 8 | headless | PASS — 2/2: `OverfeedCounterResetsAtTendingEntry` (fresh latch per Tending phase, `CompostFedThisPhase == 0`, `OverfeedTriggered == false`), `CombatFeedingNeverCountsTowardTendingLatch`; >40-Compost latch trips (per-stage spend 10 pinned, impl-report deviation 4). | evidence/TC-08.log |
| TC-09 | AC 9 | headless | PASS — `PhaseStateMachine_ReadyPreview_Wave1AndWave4` (1/1): wave 1 = 6 × cinderling / vent_north / +30; wave 4 = 8 × cinderling + 3 × corruptor / vent_east / Pressure / +45; sap-only waves 5–11 empty vents (no failure); pure lookup, `Phase`/`Wave`/`Tick` unchanged. | evidence/TC-09.log |
| TC-10 | AC 10 | headless | PASS — 3/3: `Determinism_TwoRunsWaves1To4_IdenticalState` (Wave==5, LastRewardedWave==4, WaveActiveSinceTick==2068, SapLevel 7, wallet 270), `Determinism_TwoRunsWithTransitions_IdenticalState` (tick 2098, wallet 150, compost 90, organisms 3), `RunState_SerializesAndRoundTrips` (no new fields). | evidence/TC-10.log |
| TC-11 | AC 2/3/4 regression | headless | PASS — 7/7: wave-1 spawns {1,30,60,90,120,150,290,319}; leak-only parks 309/738/1328/2068; planted completion 289 (WaveActiveSinceTick 289, Sap 70, SapLevel 98); wave-4 terminal; trickle 1 sap / 480 Combat ticks, 3600 → 7 sap, 5400 → 11 sap (wallet pins 277/281). | evidence/TC-11.log |
| TC-12 | all (suite) | headless | PASS — build 0 errors; **Sim.Tests 209/209**, **Game.Tests 34/34** (incl. `HudLabels_Format_IncludesPhase`, `Hud_PhaseLabelUpdatesOnTransition`, ViewSync `BeginWave()` harnesses). Exit 0. | evidence/TC-12.log |
| TC-13 | AC 11 | headless (Godot) | PASS — fresh `Godot --headless .` run, 15 s kill (exit 143, accepted): log contains `Bloomfall boot — run seeded, phase=Combat` (Boot kickoff via `Sim.BeginWave()`), `Bloomfall sim tick` lines through tick=300, **no** `SCRIPT ERROR` / `null instance` / `Cannot instantiate C# script`. Last tick line 300 < park 309 → no tick lines after the park crossing (park silence consistent). | evidence/TC-13.log |
| TC-14 | AC 11 | GUI + probe | PASS — `dotnet test --filter "FullyQualifiedName~Hud"` 5/5, with `HudLabels_Format_IncludesPhase` and `Hud_PhaseLabelUpdatesOnTransition` confirmed individually (Scouting → Combat → Tending → Combat walk, pin 309). GUI run of the binary without `--headless` (~30 s): no `SCRIPT ERROR` in console; screenshots captured at boot and ~22 s. Boot frame HUD reads `Sap Level 96 / Wave 1 / Compost 0 / Phase: Combat`; late frame reads `Phase: Tending` (wave 1 completed leak-only, parked at 309) — the label transition is visually confirmed. | evidence/TC-14.log, TC-14.gui.log, TC-14.boot.png, TC-14.late.png (+ crops) |

## Bugs found

None. No `bugs/` reports filed.

## Deviations

1. **TC-14 GUI run via the binary, not the editor** — the plan allows either
   ("Run the project in the Godot editor or via the binary without
   `--headless`"). A fresh binary process is a fresh in-memory assembly, so the
   stale-assembly checklist's restart/reload step is trivially satisfied (no
   editor session was open). Screenshots are full-screen captures (4112×2658);
   `TC-14.boot.crop.png` / `TC-14.late.crop.png` are crops centered on the game
   window for legibility.
2. **Build warnings** — the plan's expected baseline said "2 pre-existing
   xUnit2013 warnings accepted"; the solution build reported **0 warnings**
   (warnings surface only on the test-project build path). Favorable deviation;
   0 errors is the mechanical criterion and it holds.
3. **macOS has no coreutils `timeout`** (BACKLOG-004 knowledge) — headless/GUI
   kills used background PID + `sleep 15/30` + `kill`, exactly as the plan's
   environment contract prescribes; exit 143 accepted.

## Coverage

All 11 approved ACs covered per the plan's coverage map (TC-01…TC-14 + the
suite regression TC-11/TC-12). AC 3's Victory branch remains table-driven and
out of M3-001 scope (pinned by `Wave4CompletionVictoryIsTableDriven`); M3-002
owns the 12-wave table.