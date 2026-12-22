---
story-key: M2-002-sickle-feeding-growth
step: 6b
subject: test-plan.md + impl-report.md
subject-revision: b0f5432 + c7f6f9de + 70b67071
produced-at: 2026-12-22T12:27:33Z
---

# Manual QA Report: M2-002-sickle-feeding-growth

## Verdict: PASS

All 20 test cases executed and passed. No bugs found. One plan-side deviation
recorded (TC-12 filter class typo — see Deviations).

## Environment

- **Branch:** `sdlc/M2-002-sickle-feeding-growth` (verified via `git branch --show-current`)
- **HEAD:** `b0f5432` (main base), with the 25 uncommitted working-tree changes present as
  described in impl-report "Files touched" (`git status --short` confirmed; tree NOT stashed,
  committed, or cleaned — step 7 owns the commit)
- **Godot:** `/Applications/Godot_mono.app/Contents/MacOS/Godot` — `4.8.stable.mono.official.6b1d9928d`
- **SyncData:** `dotnet run --project tools/SyncData` run and confirmed;
  `src/Bloomfall.Game/res/data/tools.json` verified byte-identical to `data/tools.json`
  (evidence/TC-20.syncdata.log)
- **Builds:** `dotnet build BLOOMFALL.sln` → Build succeeded, 0 Warning(s), 0 Error(s);
  `dotnet build src/Bloomfall.Game` → 0 errors (Debug assembly, stale-assembly checklist step)
- **Seeds:** pinned tests use `Run(seed: 1234, GoldenDataDir)` inside the tests; headless smoke
  uses Boot's default seed (no seed argument) per plan. No case deviated from its pinned seed.
- **Evidence root:** `PROGRESS/shared/M2-002-sickle-feeding-growth/evidence/`

## Results

| Case | AC | Mode | Result | Evidence |
|------|----|------|--------|----------|
| TC-01 | AC-1 | headless | PASS — Belt_LoadsSevenTools_InOrder 1/1; ToolCatalog_MissingKeys_FailFast 1/1 | evidence/TC-01.log |
| TC-02 | AC-2 | headless | PASS — Cooldowns_TickOnlyInCombat 1/1 | evidence/TC-02.log |
| TC-03 | AC-3 | headless | PASS — verbatim spaced filter `Attunement_AppliesToSickleAndShears Only` matched 1 test (D1 IL rename fired; not "No test matches"), 1/1 | evidence/TC-03.log |
| TC-04 | AC-4 | headless | PASS — Sickle_HarvestsPilesInRadius_Yields12 1/1; Sickle_AttunedYieldIs18 1/1 | evidence/TC-04.log |
| TC-05 | AC-5 | headless | PASS — Sickle_CooldownBlocksImmediateReuse 1/1 | evidence/TC-05.log |
| TC-06 | AC-6 | headless | PASS — PruneShears_StubOk_SpendsCooldown 1/1 | evidence/TC-06.log |
| TC-07 | AC-7 | headless | PASS — StubTools_LiveCommands 1/1 | evidence/TC-07.log |
| TC-08 | AC-8 | headless | PASS — Feed_AdvancesStage_Costs10PerStage 1/1; Feed_Rejections 1/1 | evidence/TC-08.log |
| TC-09 | AC-9 | headless | PASS — Feed_AncientIsCap 1/1 | evidence/TC-09.log |
| TC-10 | AC-10 | headless | PASS — BandMultiplier_ScalesThornDmgRate 1/1 (Dmg 15 / 49-tick measured interval per D3); BandMultiplier_Boundary_FirstMatchWins 1/1 | evidence/TC-10.log |
| TC-11 | AC-11 | headless | PASS — Overfeed_LatchesAbove40_ResetsOnSeam 1/1 | evidence/TC-11.log |
| TC-12 | AC-12 | headless | PASS — RunState_RoundTrips_BeltAndOverfeed 1/1 (corrected filter, see Deviations); Determinism_SameSeedSameCommands 1/1 | evidence/TC-12.log |
| TC-13 | AC-13 | headless | PASS — Sim 177/177, Game 37/37, Tool 57/57 — all match impl-report pins exactly | evidence/TC-13.log |
| TC-14 | AC-13 (M2-001 regression) | headless | PASS — CorpseDecayTests 21/21 | evidence/TC-14.log |
| TC-15 | AC-10 (C10 pins regression) | headless | PASS — CombatTests 18/18 | evidence/TC-15.log |
| TC-16 | AC-10 (D4 wave-1 rewrite regression) | headless | PASS — WaveOneLoopTests 2/2 (5 kills / 1 leak contract) | evidence/TC-16.log |
| TC-17 | AC-8 (Economy feeding regression) | headless | PASS — EconomyTests 24/24 | evidence/TC-17.log |
| TC-18 | AC-13 (Planting C1 regression) | headless | PASS — PlantingTests Failed: 0, Total: 30 (count not pinned in impl-report; recorded here per plan) | evidence/TC-18.log |
| TC-19 | AC-13 build gate | headless | PASS — Build succeeded, 0 Warning(s), 0 Error(s) | evidence/TC-19.log |
| TC-20 | Headless Godot smoke (data/tools.json gate) | headless engine | PASS — exit 143 (SIGTERM after 8 s); 7 `Bloomfall sim tick` lines with tick advancing 60→420 (matches impl-report's 7 lines); zero `SCRIPT ERROR` and zero `ERROR` lines | evidence/TC-20.log + evidence/TC-20.syncdata.log |

## Bugs found

None.

## Deviations

1. **TC-12 — plan filter class typo (plan-side, not an implementation bug).** The plan pins
   the first filter as `FullyQualifiedName~ToolBeltTests.RunState_RoundTrips_BeltAndOverfeed`;
   that filter returns "No test matches" because both C12 tests
   (`RunState_RoundTrips_BeltAndOverfeed`, `Determinism_SameSeedSameCommands`) live in
   `FeedingTests.cs` (verified by grep of the test sources and corroborated by impl-report's
   inventory: `--filter "FullyQualifiedName~FeedingTests"` → 6/6 covering C8–C9, C11–C12).
   Re-ran with the corrected filter
   `FullyQualifiedName~FeedingTests.RunState_RoundTrips_BeltAndOverfeed` → 1/1 Passed;
   mechanical criterion met. Both runs (original failing-filter output and the corrected
   retry) are preserved in evidence/TC-12.log. Recorded per the plan's "do not re-pin
   silently" rule; not filed as a bug because the implementation matches the impl-report and
   the test exists and passes.
2. **TC-18 — unpinned count.** Per plan, execution count for PlantingTests was not pinned in
   impl-report; actual recorded: **Total: 30, Failed: 0** (included in the TC-13 177 total).
3. **No GUI cases.** The plan states all 13 ACs are sim-state observable with no "see X"
   ACs, so no GUI frame captures were required; TC-20 (headless engine boot/tick health) is
   the only Godot-binary case, executed headless per plan.

## Impl-report deviations cross-check

- **D1 (spaced-name IL rename):** verified live — the verbatim spaced filter matched exactly
  1 test (TC-03), confirming the `RenameSpacedTestMethods` target fired.
- **D2 (green-immediately C7/C9):** plan-sanctioned; tests pass (TC-07, TC-09).
- **D3 (49-tick measured interval):** pinned test passes with the measured 49 convention
  value (TC-10); not "corrected" to 48 per plan note.
- **D4 (wave-1 5 kills / 1 leak):** WaveOneLoopTests 2/2 green under the ×1.25 golden band
  (TC-16); CombatTests 18/18 with updated Dmg 12→15 / hp pins (TC-15).

## Coverage

All 13 ACs covered per the test plan's coverage map; no gaps. All pinned counts matched
exactly (Sim 177, Game 37, Tool 57, CorpseDecay 21, Combat 18, WaveOneLoop 2, Economy 24).