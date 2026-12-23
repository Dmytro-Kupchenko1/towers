---
story-key: M3-003-runstate-snapshot-restore
step: 7
subject: PROGRESS/stories/M3-003-runstate-snapshot-restore/impl-plan.md + PROGRESS/stories/M3-003-runstate-snapshot-restore/impl-report.md + PROGRESS/stories/M3-003-runstate-snapshot-restore/test-report.md
subject-revision: 9185076 + 6ef27e7a + 6cbc1304 + 3aeb7a24
produced-at: 2026-12-23 17:29
---

# Review: M3-003-runstate-snapshot-restore

## Verdict: APPROVED

Full lane. Steps 1–6b complete (worklog.md); step 7 re-ran verification,
reviewed the diff (8e50fbf..HEAD + QA artifact commit), committed the QA
artifacts, and opened the PR.

## Findings

No BLOCKER / MAJOR findings. The implementation matches the approved
impl-plan.md's pinned decisions 1–10 one-for-one:

- **Envelope** (`src/Bloomfall.Sim/RunCheckpoint.cs`): schema_version gate
  fails loudly; `CheckpointEnvelope` v1 carries seed, tick, map
  (map_id + base64 Blocked bitmap), all 17 RunState properties, Sim transient
  section (id counters, trickle accum, guard drip, pool ids), and all six RNG
  states (main + five §3.14 streams). DreamEvents deliberately OUT (pinned
  decision 2, documented in XML doc); SpawnQueue derived, not snapshotted
  (pinned decision 3) with the `Tick >= WaveActiveSinceTick + 1` capture
  convention enforced by a loud debug assert in `Capture`.
- **RNG** (`Core/Rng.cs`, `Core/RngStreams.cs`): full xoshiro256** state
  export/import; five streams derived via SplitMix64 chain from the run seed,
  wired on Sim from day one, unused until M3-004+ (pinned decision 8).
  Derivation pinned in RngTests; no unseeded `System.Random`, no
  transcendentals.
- **Boundaries**: zero Godot refs added to `Bloomfall.Sim` (net8.0 intact —
  `ArchitectureTests.CheckpointApi_HasNoGodotTypes` + existing
  `SimProject_HasZeroGodotReferences` green); no `data/` changes (no new game
  numbers — the +20 Sap mercy value stays M6-002's); `RunState` stays a
  serializable POCO aggregate (byte-identical re-serialize test).
- **TDD evidence**: 10 cycles, each with red→green evidence in impl-report.md;
  tests assert behavior (byte-identical envelopes, hash equality, dual-run
  tick-by-tick equality, field-by-field restore equality), not
  implementation details.

MINOR/NIT (non-blocking, no fixes required):

1. **NIT** — `RunCheckpoint.cs:281` `MapIdOf` hardcodes `maps/heartwood.json`.
   Fine for the single-map golden data and pinned decision 6 (map id
   "heartwood"); the envelope's map section is the documented single change
   point for future maps.
2. **NIT** — Stale "sap-only waves 5–11" comments in `Sim.cs`/`Run.cs` remain;
   explicitly out of scope per impl-plan ("note for a later story") — behavior
   is already correct on golden data.
3. **NIT** — The capture-convention guard is `Debug.Assert` (no-op in Release);
   matches the plan's "loud debug assert" wording, and TC-07/TC-08 pin the
   convention in tests, so violations are caught in the test suite regardless.

Scope check: no scope creep — mercy logic (+20 Sap application, first-loss
detection), save/load UI, and dream/feral/season envelope sections are all
explicitly out of scope per the plan and absent from the diff.

## Verification (re-run at step 7, 2026-12-23 17:25–17:29)

- `dotnet build BLOOMFALL.sln` — exit 0, 0 errors, 0 warnings.
- `dotnet test tests/Bloomfall.Sim.Tests` — **241 passed**, 0 failed
  (matches impl-report and TC-11 exactly).
- `dotnet test tests/Bloomfall.Game.Tests` — **34 passed**, 0 failed
  (matches TC-12 exactly).
- `dotnet test tests/Bloomfall.Tool.Tests` — **57 passed**, 0 failed
  (matches impl-report exactly).
- Headless smoke (precautionary — diff touches only `src/Bloomfall.Sim`, so
  the AC-1 gate is not strictly active): SyncData → build Game →
  `Godot --headless` background-killed after 8 s (macOS has no `timeout`;
  BACKLOG-004 pattern) — exit 143 (harness SIGTERM), 0 SCRIPT ERROR /
  Invalid set index / null instance / Cannot instantiate C# script,
  `Bloomfall sim tick` ×5. Matches TC-13.
- `.tscn` eyeball (AC 4): diff touches no `.tscn` files — gate N/A.
- GUI frame capture (AC 2): no "see X" ACs (all outcomes sim-observable, per
  test-plan) — N/A, consistent with QA.
- CI (`gh pr checks` on PR #15, once, best effort): **pending** —
  build-test, data-sync, godot-boot all queued/running
  (run 51382076170). Awaiting CI is the `in test` state; the skill does not
  direct a state transition here, so the orchestrator owns it (board rules).
- Subject hashes verified at review time: impl-plan.md `6ef27e7a`,
  impl-report.md `6cbc1304`, test-report.md `3aeb7a24` — match dispatch.

## Manual QA

- `test-report.md` verdict: **PASS — 13/13**, no bugs filed.
- Evidence spot-checked (TC-01, TC-05, TC-07, TC-11, TC-13): all present under
  `PROGRESS/shared/M3-003-runstate-snapshot-restore/evidence/` (TC-01.log …
  TC-13.log, all 13 files committed in 18e4f7b) and consistent with the
  report's claims (TC-11 `Passed: 241`; TC-13 exit 143, tick ×5, 0 SCRIPT
  ERROR).
- BUG-NN dispositions: none — no bugs found.
- Deviation (TC-05 count drift, 7 vs planned 6): investigated in the report —
  the substring filter also matches `CombatTests.CombatPath_DrawsNoRng`; all
  6 planned RngTests tests ran+passed per the detailed-verbosity log.
  Disposition: accepted, no waiver needed.

## Commit

On branch `sdlc/M3-003-runstate-snapshot-restore`:

- `214f529` — chore(progress): M3-003 impl plan + approved evaluation (steps 1–4)
- `bb10b12` — feat(sim): full RunState snapshot/restore checkpoint envelope
- `9185076` — chore(progress): M3-003 step 5 impl report + worklog
- `18e4f7b` — chore(progress): M3-003 QA artifacts — test plan, test report
  (13/13 PASS), evidence logs (step 7)
- (follow-up commit: this review.md + worklog step-7 entry)

## PR

https://github.com/Dmytro-Kupchenko1/towers/pull/15 (base `main`, opened by
step 7; CI pending at review time — see Verification).

## Escalation

None.