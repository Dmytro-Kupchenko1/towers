---
story-key: M1-005-wave-one-killable-tuning
step: 7
subject: PROGRESS/stories/M1-005-wave-one-killable-tuning/impl-report.md + PROGRESS/stories/M1-005-wave-one-killable-tuning/test-report.md
subject-revision: 5341aeb + c8338b2c + 44d4238d
produced-at: 2026-12-26 23:59
---

# Review: M1-005-wave-one-killable-tuning

## Verdict: APPROVED

## Findings

No BLOCKER / MAJOR. One NIT fixed in-review, one NIT recorded:

- **NIT (fixed):** `WaveOneKillabilityTests.cs` `Wave2_ThreeBulb_AtMostThreeLeaks_Pinned`
  doc-comment listed wave-2 N spawn ticks `1285/1345/1405/1465/1525/1585/1645/1705`;
  the actual pins (and the worklog's corrected convention) are `1285/1344/1404/1464/
  1524/1584/1644/1704` (due 0 → anchor+1, due d ≥ 30 → anchor+d). Comment corrected;
  suite re-run green (7/7).
- **NIT (recorded, not fixed — out of story scope):** untracked `.local/` and `Library/`
  dirs (repo root + test projects) are Godot/editor local caches not covered by
  `.gitignore`. They were excluded from the commit; a `.gitignore` entry is a backlog item.
- Diff review: data levers exactly as documented (speed 3.0→5.0 + `$comment_m1_005_tuning`
  marker; wave-1 interval 30→240; wave-2 vent_north group 30→60, vent_east untouched at
  30/180); `$comment` headers updated to record the retune. `res/data` copies in sync
  (`diff -rq` empty). 15 re-pinned suites + 1 new test file; no sim code touched
  (`git diff` vs base shows zero `src/Bloomfall.Sim/` changes).
- TDD evidence: `WaveOneKillabilityTests.cs` (7 tests) asserts behavior (spawn/kill/leak
  schedules, gone accounting `pileDelta + sapDelta/2 == gone`, economy pins), not
  implementation details. Cycle-1 assertion-red documented (pre-retune: 5 kills/1 leak/98,
  clear 309); cycles 2–3 pin-hardening per impl-plan line 114 — sound for a data-only retune
  (step-4 evaluation accepted).
- QA gate: test-report.md verdict **PASS**, all 11 cases have evidence files under
  `PROGRESS/shared/M1-005-wave-one-killable-tuning/evidence/` (TC-01…TC-11, 21 files,
  verified present). No bugs filed → no BUG-NN dispositions needed.
- Visual gate (step 6c): not applicable — `surface: sim-only`, no view-ux ACs, no GUI-only
  cases (test-plan Out of scope).

## Verification

Re-run independently at HEAD 5341aeb + working tree (step-5 leftovers):

- `dotnet build BLOOMFALL.sln` — **0 Error(s)**, 19 pre-existing CS8619 warnings in
  untouched test files (matches QA deviation record; story-independent).
- `dotnet test tests/Bloomfall.Sim.Tests` — **316/316 PASS**.
- `dotnet test tests/Bloomfall.Game.Tests` — **205/205 PASS**.
- `dotnet test tests/Bloomfall.Tool.Tests` — **58/58 PASS**.
- Spot-check: `--filter WaveOneKillabilityTests` → 7/7 PASS (incl. after the NIT comment fix).
- **Godot smoke gate — PASS (re-run by reviewer):** SyncData → build →
  `Godot --headless . -- --scripted-loop`. Exit 143 (SIGTERM sleep+kill — expected; Boot has
  no auto-quit by design, `timeout`/`gtimeout` not installed). Log: `planted (11,8) ok=True`,
  `Ready issued (ok=True)`, `wave 2 active`, `Bloomfall wave advance — wave 1 cleared, wave 2
  active`, **21×** `Bloomfall sim tick`, **0** `SCRIPT ERROR` / `Invalid set index` /
  `null instance` / `Cannot instantiate C# script`. Step-5 evidence log
  (`PROGRESS/shared/m1005-smoke-gate.log`) matches.
- AGENTS.md boundaries: `src/Bloomfall.Sim` has zero Godot deps (grep-verified, comments
  only); numbers live in `data/` JSON with retune rationale in `$comment` fields; seeded Rng
  untouched (no RNG in combat/feasibility path); `RunState` untouched (serializable); bot
  inputs are `GameCommandPlantOrganism` commands only.
- GDD-pinned levers verified untouched: thorn 12 DMG / 1.0 RATE (`data/organs.json`),
  bulb `sap_cost` 40 (`data/frames.json`), cinderling hp 20 / leak_damage 2
  (`data/enemies.json`), `starting_sap` 120 (`data/fertility.json`). Only speed + wave
  intervals moved (invented tuning, M0-002 precedent) → **no CONSISTENCY_AUDIT row needed**
  (confirmed independently by QA TC-06; `git diff` shows CONSISTENCY_AUDIT.md untouched).
- `.tscn` diff: empty (no scene changes).
- M3a-004 shared evidence re-capture (impl-report open issue 1): committed in ebe90cc with
  speed=5 / Sap 121; QA TC-11 independently re-captured via throwaway probe — byte-identical.
  Accepted.
- CI (best effort, `gh pr checks` at review time): `build-test` / `data-sync` / `godot-boot`
  all **pending** — not blocking; `in test` state covers awaiting CI.

## Manual QA

- test-report.md verdict: **PASS** (11/11 cases, no bugs).
- Evidence: `PROGRESS/shared/M1-005-wave-one-killable-tuning/evidence/` (TC-01.log …
  TC-11.state.json; determinism TC-10 byte-identical re-run; TC-11 M3a-004 regression).
- Deviations accepted: TC-09 dump-B tick 1285 (plan artifact — 1296 is the leak-only anchor;
  xunit pin passes with the identical schedule), 19 pre-existing build warnings (0 errors),
  TC-04b.log split, TC-11 working-tree evidence already re-captured by step 5.
- BUG dispositions: none — no bugs filed.

## Commit

- `562c0c6` — `feat(sim): M1-005 wave-1 killable retune — cinderling 5.0 t/s, wave-1
  interval 240, wave-2 N interval 60` (21 files: 2 data + 2 res/data copies + 16 test files
  incl. new WaveOneKillabilityTests.cs + pipeline.json).
- Prior branch commits (steps 5/6a/6b/orchestrator): dea1457, 7ef6c2e, 247b690, ebe90cc,
  5341aeb — not duplicated.
- State/PR bookkeeping commit follows (storyboard set → `in test`).

## PR

https://github.com/Dmytro-Kupchenko1/towers/pull/29 (base `main`, head
`sdlc/M1-005-wave-one-killable-tuning`; CI pending at review time).

## Escalation

None — APPROVED.