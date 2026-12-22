---
story-key: M2-001-corpse-decay-fertility
step: 7
subject: impl-plan.md + impl-report.md + test-report.md
subject-revision: f75cd7a + 77480cf4 + cfba0aee + 7a5f2a37
produced-at: 2026-12-22T09:16:00Z
---

# Review: M2-001-corpse-decay-fertility

## Verdict: APPROVED

Full-lane story. Branch `sdlc/M2-001-corpse-decay-fertility` @ `f75cd7a` (all M2-001
work uncommitted in the working tree — step 7 owns the commit, per test-plan.md
environment contract). QA re-run verdict PASS (15/15); BUG-01 (MINOR) RESOLVED.
No BLOCKER/MAJOR findings → commit + PR.

## Findings

Diff reviewed against `story-plan.md` (10 ACs), approved `impl-plan.md`
(evaluated APPROVED, `impl-plan-evaluation.md`), `impl-report.md` (incl. loop-2),
and `test-report.md` (PASS). Coverage map verified: every AC has ≥1 test cycle and
a linked QA case (AC 1→Cycles 3/TC-01, AC 2→C4/TC-02, AC 3→C5/TC-03, AC 4→C6/TC-04…07,
AC 5→C2/TC-08, AC 6→C1/TC-09/10, AC 7→C7/TC-11, AC 8→C8/TC-12, AC 9→C9/TC-13,
AC 10→C10/TC-14/15).

- **BLOCKER:** none.
- **MAJOR:** none.
- **MINOR:** none open. BUG-01 (merge-age doc comments, MINOR) was fixed in step 5
  loop 2 and re-verified by QA (TC-12b grep exits 1). Independently re-verified at
  review time: `grep -rn "min of merged" src/Bloomfall.Sim/ tests/` exits **1** —
  the wrong "min" rule is documented nowhere; the Max/0 rule is documented in
  `CorpsePile.cs` AgeSeconds docstring, `Sim.RecordCorpseDeath` docstring, and
  `CorpsePileTests.cs` class/inline comments.
- **NIT-1:** `CorpsePileState.RotTile` enum member is never assigned — piles are
  removed from `State.CorpsePiles` at the 90 s conversion, so the enum value is a
  transitional label only (documented in `CorpsePile.cs`). Harmless; keep for the
  three-state-machine doc contract.
- **NIT-2:** `ToxicSoilSeconds = 10` is a pinned code constant (`CorpseDecaySystem.cs:22`)
  — approved impl-plan deviation (Risk #5: no data key exists; a key belongs to
  M5-001). Documented in code; noted in PR description.
- **NIT-3:** GDD C.1's ">60% Fertility zones" parenthetical is not a gate here
  (evaluator note 3; ARCHITECTURE §3.4 has no fertility condition) — discrepancy
  recorded in `CorpseDecaySystem.cs` for the M5-001 knowledge entry.
- **NIT-4:** the `rot-feed` named RNG stream (ARCHITECTURE §3.14) is not wired —
  M2-001 draws no RNG anywhere (§3.14 compliant); the stream lands with M5-002
  (impl-report doc-drift note).

### Convention checks (AGENTS.md)

- Sim zero Godot deps: `CorpseDecaySystem`/`RotTile` are pure net8.0, no Godot
  references. PASS.
- Numbers in `data/`: all config values load from `data/fertility.json`
  (`corpse_pile`/`maw`/`fertility_bands` required, fail-fast AC 6); **no `data/`
  edits** — every key already existed (TC-10 jq pin + empty `git diff -- data/`).
  PASS.
- Seeded Rng / determinism: no RNG drawn in the story; twin-run test pins
  byte-identical `RunState` serialization for the scripted corpse path (TC-13).
  PASS.
- `RunState` serializable: `RotTiles` list + plain mutable fields, list-scan
  convention (no dictionary keys). PASS.
- Fixed-tick assumptions: 45 s = 2700 ticks, 90 s = 5400, 10 s = 600 at 60 Hz;
  threshold-crossing tests seed 44.9/89.9 and advance ~12 ticks (Risk #1 float
  drift pin). PASS.
- Dead code / scope creep: `GameCommandHarvestCorpsePile`/`HarvestOutcome` seams
  are plan-pinned (M1-004 InputMapper emits the same type); MawEat is the plan's
  AC-7 stub seam. No scope creep found.
- `tools/SyncData`: not needed — `data/` unchanged (no export build).

### Godot smoke gate (AC 1) — INACTIVE (verified)

`git diff --name-only -- src/Bloomfall.Game/ data/` is empty and no untracked
files exist under either path: the diff touches only `src/Bloomfall.Sim/`,
`tests/Bloomfall.Sim.Tests/`, and `PROGRESS/`. The gate is active iff the diff
touches `src/Bloomfall.Game/**` or `data/` shapes consumed by views — it does
not. impl-report's "sim-level tests are the gate" claim verified. (QA ran an
optional secondary boot smoke anyway: TC-15 PASS, evidence/TC-15.log.)

### `.tscn` diff eyeball (AC 4)

`git diff origin/main...HEAD -- '*.tscn'` — no scene files touched; nothing to eyeball.

## Verification

Re-run independently at review time (working tree, branch `sdlc/M2-001-corpse-decay-fertility`):

- `dotnet build BLOOMFALL.sln` — **succeeded, 0 warnings, 0 errors**.
- `dotnet test tests/Bloomfall.Sim.Tests` — **Passed! 160/160** (Failed 0, Skipped 0).
- `dotnet test tests/Bloomfall.Game.Tests` — **Passed! 37/37** (Failed 0, Skipped 0).
- `dotnet test tests/Bloomfall.Tool.Tests` — **Passed! 57/57** (Failed 0, Skipped 0).

Counts match QA's TC-14 re-run exactly (evidence/TC-14.*-rerun.log).

CI: checked once after PR creation (best effort) — `gh pr checks` run
2026-12-22T09:19Z: `build-test`, `data-sync`, `godot-boot` all **pending**
(run https://github.com/Dmytro-Kupchenko1/towers/actions/runs/51020216125).
Not blocking — awaiting CI is covered by the `in test` state.

## Manual QA

- `test-report.md` verdict: **PASS** (re-run after step 5 loop 2 fixed BUG-01;
  all 15 test cases PASS).
- Evidence spot-check: every PASS case TC-01…TC-15 links a file under
  `PROGRESS/shared/M2-001-corpse-decay-fertility/evidence/` (27 files incl.
  `-rerun` suffixes for re-run cases); spot-checked TC-12-grep-rerun.txt against
  the live grep result — consistent.
- BUG dispositions: **BUG-01 (MINOR) — RESOLVED** (step 5 loop 2 comments-only
  fix; QA re-verified TC-12b grep exits 1; independently re-verified at review).
  No other bug reports. No deferrals.
- Deviations recorded in test-report stand (OR-filter literals, TC-15
  background-kill shape per BACKLOG-004); none material.

## Commit

- SHA: `30692c1` (full: `30692c11e716d21962c732dc229ab800815f64b5`)
- Message: `feat(sim): M2-001 corpse decay → Compost + Fertility lifecycle (M2-001-corpse-decay-fertility)`
  (one conventional commit; story-key in subject per sdlc-commit helper; 50 files,
  +2851/−11).
- Scope: `src/Bloomfall.Sim/**` (9 modified + `Economy/CorpseDecaySystem.cs`,
  `Entities/RotTile.cs` new), `tests/Bloomfall.Sim.Tests/**` (2 modified +
  `CorpseDecayTests.cs` new), `PROGRESS/stories/M2-001-corpse-decay-fertility/**`
  (story.md state transition `todo → code review` + branch line via storyboard,
  all pipeline artifacts, bugs/BUG-01.md), `PROGRESS/shared/M2-001-corpse-decay-fertility/**`
  (QA evidence).
- Excluded (pre-existing dirt, not this story): `PROGRESS/INDEX.md` (regenerated
  board drift incl. BACKLOG-004 state flip), `PROGRESS/stories/BACKLOG-004-sdlc-smoke-gates-provenance/story.md`
  (different story's state transition). Left as working-tree dirt for the
  orchestrator.

## PR

- URL: https://github.com/Dmytro-Kupchenko1/towers/pull/10 (#10)
- Base: `main`; head: `sdlc/M2-001-corpse-decay-fertility` (pushed,
  commits `30692c1` + docs follow-up).
- Description: standard SDLC template (story summary, 10-AC checklist,
  verification incl. QA re-run PASS + BUG-01 resolution + smoke-gate-inactive
  note, plan deviations, artifact links).
- Not merged — humans/orchestrator merge-gate per sdlc-merge.

## Escalation

None — verdict APPROVED.