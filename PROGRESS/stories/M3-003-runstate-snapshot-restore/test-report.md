---
story-key: M3-003-runstate-snapshot-restore
step: 6b
subject: PROGRESS/stories/M3-003-runstate-snapshot-restore/test-plan.md + PROGRESS/stories/M3-003-runstate-snapshot-restore/impl-report.md
subject-revision: 9185076 + cf3a04d7 + 6cbc1304
produced-at: 2026-12-23 17:22
---

# Manual QA Report: M3-003-runstate-snapshot-restore

## Verdict: PASS

13/13 cases pass. No bugs filed. One documented deviation (TC-05 count drift,
investigated — see Deviations).

## Environment

- Branch: `sdlc/M3-003-runstate-snapshot-restore` @ `9185076` (verified via
  `git rev-parse --abbrev-ref HEAD` / `--short HEAD`; working tree dirty only
  with expected story artifacts: pipeline.json, worklog.md, untracked
  test-plan.md).
- Stale-assembly checklist: `dotnet run --project tools/SyncData` — synced
  (`data/` unchanged by this story, no diff expected); `dotnet build
  BLOOMFALL.sln` — exit 0, 0 errors, 12 pre-existing xUnit warnings;
  `dotnet build src/Bloomfall.Game` — exit 0, 0 errors.
- Godot: 4.8.stable.mono.official.6b1d9928d
  (`/Applications/Godot_mono.app/Contents/MacOS/Godot`).
- Seeds: pinned inside the tests (golden run seed 1234; M3-002 DeterminismTests
  drive harness) — QA chose no seeds, per plan.
- Subject hashes verified at run time: test-plan.md sha256-8 `cf3a04d7`,
  impl-report.md sha256-8 `6cbc1304` (match dispatch).
- Harness: BACKLOG-005 absent — all cases executed with current tooling
  (`dotnet test --filter` probes, full suites, headless smoke), as the plan
  states.

## Results

| Case | AC | Mode | Result | Evidence |
|------|----|------|--------|----------|
| TC-01 | AC 1 (fresh-Run restore, mutate-every-field) | headless test probe | PASS — `Passed: 1, Failed: 0`, exit 0 | evidence/TC-01.log |
| TC-02 | AC 2 (JSON envelope byte-identical re-serialize) | headless test probe | PASS — `Passed: 1, Failed: 0`, exit 0 | evidence/TC-02.log |
| TC-03 | AC 2 (negative: bogus schema_version throws loudly) | headless test probe | PASS — `Passed: 1, Failed: 0`, exit 0 | evidence/TC-03.log |
| TC-04 | AC 3 (next-draw identity, five named streams + main) | headless test probe | PASS — `Passed: 1, Failed: 0`, exit 0 | evidence/TC-04.log |
| TC-05 | AC 3 (Rng round-trip + stream derivation determinism) | headless test probe | PASS — `Passed: 7, Failed: 0`, exit 0 (all 6 planned RngTests tests ran+passed per detailed log; 1 extra over-match, see Deviations) | evidence/TC-05.log |
| TC-06 | AC 4 (hash round-trip equal; Sap +1 different) | headless test probe | PASS — `Passed: 1, Failed: 0`, exit 0 | evidence/TC-06.log |
| TC-07 | AC 5 (wave-11 checkpoint bit-identical) | headless test probe | PASS — `Passed: 1, Failed: 0`, exit 0 (139 ms, well under the ~2 min allowance) | evidence/TC-07.log |
| TC-08 | AC 6 (mid-combat restore, projectiles in flight, dual-run K=300) | headless test probe | PASS — `Passed: 1, Failed: 0`, exit 0 | evidence/TC-08.log |
| TC-09 | AC 7 (M6-002 public API surface) | headless test probe | PASS — `Passed: 1, Failed: 0`, exit 0 | evidence/TC-09.log |
| TC-10 | AC 8 (no Godot types in serialized graph + boundaries) | headless test probe | PASS — `Passed: 5, Failed: 0`, exit 0 (matches planned count exactly) | evidence/TC-10.log |
| TC-11 | AC 1/4/5/6 regression (full Sim suite) | headless test probe | PASS — `Passed: 241, Failed: 0`, exit 0 (matches impl-report count exactly) | evidence/TC-11.log |
| TC-12 | Regression (Game suite) | headless test probe | PASS — `Passed: 34, Failed: 0`, exit 0 (matches impl-report count exactly) | evidence/TC-12.log |
| TC-13 | Regression (headless smoke post-implementation) | headless Godot run | PASS — exit=143 (harness SIGTERM, not a crash), `SCRIPT ERROR` count 0, `Bloomfall sim tick` count 5 (≥ 1; matches impl-report's ×5 in 8 s) | evidence/TC-13.log |

Evidence dir: `PROGRESS/shared/M3-003-runstate-snapshot-restore/evidence/`
(TC-01.log … TC-13.log, full stdout/stderr + appended exit codes).

## Bugs found

None.

## Deviations

- **TC-05 (count drift, investigated per env contract):** the plan expected
  `Passed: 6` for `--filter "FullyQualifiedName~Rng"`, but the substring filter
  also matches `CombatTests.CombatPath_DrawsNoRng` (tests/Bloomfall.Sim.Tests/
  CombatTests.cs:602 — method name contains "Rng"), yielding `Passed: 7,
  Failed: 0`. The 6 planned RngTests tests (SameSeed_ProducesSameSequence,
  DifferentSeed_ProducesDifferentSequence, NextDouble01_StaysInRange,
  RngState_ExportImport_RoundTrips, RngStreams_SameSeed_SameDerivation,
  RngStreams_ExposesFiveNamedStreams) all ran and passed — verified by
  re-running the exact planned command with `--logger
  console;verbosity=detailed`, so TC-05.log enumerates every test name. The
  plan's expected count was wrong about its own filter; no case waived.
- No other deviations: every case ran with the plan's exact command/filter/seed
  convention. No GUI cases in the plan (no "see X" ACs), so no GUI fallbacks
  were needed.

## AC coverage

All 8 ACs verified: AC 1 (TC-01, TC-11), AC 2 (TC-02, TC-03), AC 3 (TC-04,
TC-05), AC 4 (TC-06, TC-07, TC-11), AC 5 (TC-07), AC 6 (TC-08), AC 7 (TC-09),
AC 8 (TC-10, TC-11); regression via TC-11/TC-12/TC-13. Matches the plan's
coverage map.