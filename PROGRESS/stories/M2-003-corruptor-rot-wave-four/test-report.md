---
story-key: M2-003-corruptor-rot-wave-four
step: 6b
subject: test-plan.md + impl-report.md
subject-revision: 08a22ea + effe5c32 + b2e05959
produced-at: 2026-12-22 17:44
---

# Manual QA Report: M2-003-corruptor-rot-wave-four

## Verdict: PASS

All 14 test cases (TC-01–TC-14) executed against the working tree per the
approved test plan; every mechanical pass criterion observed. No bugs filed.

## Environment

- **Branch:** `sdlc/M2-003-corruptor-rot-wave-four`, HEAD `08a22ea` (= `main`);
  all story changes uncommitted in the working tree (step-5 contract; verified
  `git status --porcelain` non-empty before each batch).
- **Godot:** 4.8.stable.mono.official.6b1d9928d (`/Applications/Godot_mono.app/Contents/MacOS/Godot`).
- **Stale-assembly checklist:** `dotnet run --project tools/SyncData` → synced
  (exit 0); `dotnet build BLOOMFALL.sln` → **0 errors, 0 warnings** (incremental;
  projects already up-to-date from the step-5 build, so the 5 pre-existing
  xUnit2013 warnings did not re-emit); fresh headless + GUI runs afterwards.
- **Seed:** 1234 (baked into the xunit probes and `Boot._Ready`; sim deterministic).
- **Harness:** BACKLOG-005 not implemented (story `todo`); all cases run with
  `dotnet test --filter` probes, headless/GUI log greps, and `screencapture`,
  exactly as the plan specifies.
- **Evidence dir:** `PROGRESS/shared/M2-003-corruptor-rot-wave-four/evidence/`
  (created by this step).

## Results

| Case | AC | Mode | Result | Evidence |
|------|----|------|--------|----------|
| TC-01 | AC 1 enemy stats data | headless | PASS — 2/2 (`Run_LoadsHuskCorruptorStats`, `Run_WaveEnemyIdsHaveStats`) | evidence/TC-01.log, TC-01.tests.txt |
| TC-02 | AC 2 walk-poison happy | headless | PASS — 1/1 `CorruptorPoison_LaysRotOnTileTransition` | evidence/TC-02.log, TC-02.tests.txt |
| TC-03 | AC 2 boundary/negative | headless | PASS — 1/1 + 1/1 (`_IdempotentOnRotTile`, `_NoCompostNoFertility`) | evidence/TC-03.log (+a/b), TC-03.tests.txt |
| TC-04 | AC 3 harvest source branch | headless | PASS — 3/3 (`Harvest_CorpseRotPays12`, `_CorruptorRotPays0`, `_CorruptorRotCleared`) | evidence/TC-04.log, TC-04.tests.txt |
| TC-05 | AC 4 bloom happy | headless | PASS — 1/1 + 1/1 (`_AboveThreshold_ConvertsPile`, `_BypassesDecayTimers`) | evidence/TC-05.log (+a/b), TC-05.tests.txt |
| TC-06 | AC 4 boundary/negative | headless | PASS — 1/1 + 1/1 (`_AtOrBelowThreshold_PileSurvives`, `_LatchFiresOnce`) | evidence/TC-06.log (+a/b), TC-06.tests.txt |
| TC-07 | AC 8 bloom via decay grants | headless | PASS — 1/1 `_DriveFertilityViaDecayGrants` | evidence/TC-07.log, TC-07.tests.txt |
| TC-08 | AC 5 waves 2–4 data | headless | PASS — `Run_LoadsWaves2To4_FromData` 1/1; greps: `"pressure": true` count **1**, sap_rewards 30/35/40/45 (waves 1–4; 54–90 are the sap-only waves 5–11), `vents_by_wave` present | evidence/TC-08.log, TC-08.tests.txt |
| TC-09 | AC 6 wave script | headless | PASS — 5/5 (`_Waves1To4_ExactSpawns`, `_RewardsOnceEach`, `_WaveProgression`, `_Wave4Terminal`, `Wave4PressureE2E`) | evidence/TC-09.log, TC-09-10.tests.txt |
| TC-10 | AC 7 wave-4 pressure E2E | headless | PASS — 1/1 `Wave4PressureE2E` (planted pins: completions 289/717/1307/2047, SapLevel 52, wallet 190, releases 1308–1517 + 1547/1577/1607) | evidence/TC-10.log, TC-10.tests.txt |
| TC-11 | AC 9 determinism | headless | PASS — 1/1 `Determinism_TwoRunsWaves1To4_IdenticalState` | evidence/TC-11.log, TC-11.tests.txt |
| TC-12 | AC 6/10 regression | headless | PASS — Sim **197/197**, Game **32/32**, Tool **57/57**; `WaveOneLoopTests` 2/2 (`WaveOne_FullPlaythrough_Pinned`, `SameSeed_DoubleRun_IdenticalState`) | evidence/TC-12.sim.log, TC-12.game.log, TC-12.tool.log, TC-12.wave1.log |
| TC-13 | AC 10 build + suites + smoke | headless | PASS — build exit 0 (0 errors); SyncData exit 0; smoke log: boot line `phase=Combat`, 15 × `Bloomfall sim tick`, 2 × `Bloomfall wave advance` (1→2, 2→3), **0** error canaries | evidence/TC-13.build.log, TC-13.smoke.log |
| TC-14 | AC 10 GUI progression | gui (best-effort) | PASS — GUI run (display available, fresh assembly): log 23 × `Bloomfall sim tick`, 3 × `Bloomfall wave advance` (1→2, 2→3, 3→4), **0** error canaries; screenshot 9.18 MB (4112×2658) non-zero; HUD crop reads `Sap Level: 16 / Wave: 4 / Tick: 1762 / Wave 3 cleared — Sap banked` — honest per `HudLabels.Format` (wave 4 activates at tick 1307, capture at tick 1762) | evidence/TC-14.log, TC-14.png, TC-14.crop.png, TC-14.crop2.png |

## Bugs found

None.

## Deviations

1. **TC-03/05/06 log layout:** each case's two planned filter runs were executed
   as separate commands and concatenated into `TC-NN.log` (plus per-run `TC-NNa/b.log`);
   counts and names match the plan exactly (1/1 + 1/1 each).
2. **TC-08 sap_reward grep:** the on-disk grep also lists 54/60/66/72/78/84/90 —
   those are the sap-only waves 5–11 in `data/waves/heartwood.json`, consistent
   with the plan ("sap_rewards include 35/40/45 alongside wave 1's 30"); no deviation.
3. **TC-13 build warnings:** the solution build was incremental (all projects
   up-to-date after step 5), so it reported 0 warnings rather than re-emitting
   the 5 pre-existing xUnit2013 warnings; the mechanical criterion (0 errors)
   holds and the warnings are compile-time-only, benign, pre-existing.
4. **TC-14 capture:** `screencapture -x` grabs the full display (no window-targeted
   capture without a window-id tool); the Godot window is centred in the frame and
   two crops (`TC-14.crop.png`, `TC-14.crop2.png`) isolate it for the HUD read.
   Display was available, so no headless fallback was needed.

## Visual notes (bounded, per plan)

- HUD honest: `Wave: 4` + `Wave 3 cleared — Sap banked` hint match the log's
  wave-advance beats; `Sap Level: 16` at tick 1762 is consistent with the
  planted-run leak drain in progress (wave-4 leaks accruing toward the pinned
  terminal 52).
- Grid renders paths (brown lanes), planted organisms (green dots), marching
  enemies (red/orange dots on the east lane) and vents (red squares).
- Corruptor renders via the guarded `SpriteTextures` placeholder (no
  `corruptor.png` on disk) — known view gap, not a story defect.
- Rot trail / bloom not rendered (zero RotTile references in the view) — known
  view gap; state-level rot/bloom coverage stands via TC-02/TC-05/TC-07/TC-10.
- AC 8 empirical crossing wave remains unobservable with current tooling
  (plan Risk 2; BACKLOG-005 `--qa-script` needed); mechanics fully pinned by
  TC-05/TC-06/TC-07.

## Harness upgrades noted for BACKLOG-005

- TC-07 empirical crossing → scripted banking run with `dump-state`
  (Fertility > 0.6, `FirstRotBloomFired = true`).
- TC-14 → scripted `--qa-screenshot` with state-dump criteria.
- TC-02 rot trail → `dump-state` tile scan.