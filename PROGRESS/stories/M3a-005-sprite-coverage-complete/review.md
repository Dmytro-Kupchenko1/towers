---
story-key: M3a-005-sprite-coverage-complete
step: 7
subject: PROGRESS/stories/M3a-005-sprite-coverage-complete/impl-plan.md + PROGRESS/stories/M3a-005-sprite-coverage-complete/impl-report.md + PROGRESS/stories/M3a-005-sprite-coverage-complete/test-report.md
subject-revision: c0e08ca + 9eeadd9d + 0e5bbaac + 51efbfca
produced-at: 2026-12-25 11:49
---

# Review: M3a-005-sprite-coverage-complete

## Verdict: APPROVED

## Findings

No BLOCKER / MAJOR / MINOR findings. NIT-level notes, all dispositioned:

- **NIT — TC-06.movie.avi is a 332-byte stub** (evidence/). The `--write-movie`
  fallback crashed on the dummy renderer (`Parameter "t" is null` at
  `texture_2d_get`); QA dropped it and used window-surface captures instead.
  The real GUI evidence is TC-06.early.png / TC-06.window.png + crops. Noted in
  the PR description as the evidence skeleton gap. No action.
- **NIT — Sim suite count 308 vs the plan's 284.** 284 is the pre-M3a-004 count;
  M3a-004 (7f4e1d7) added 24 Sim tests before this story branched. Sim diff vs
  c0e08ca is empty (verified: `git diff main -- src/Bloomfall.Sim/` = 0 lines).
  Bookkeeping follows the M3a-004 pattern. No action.
- **Accepted residual — TC-06 perceptual:** soloist/corruptor sit in the vent
  stack and are unresolvable at the 644×424 window scale (8 sprite renders, 5
  types individually resolved, zero placeholder pixels). M3a-004 TC-13 precedent
  (smaller window) passed; the limit is evidence resolution, not game behavior.
  M7 juice-pass territory. Accepted per test-report.md.
- **Accepted — maw_s3/bloom_s3 root interlace** at x1571–1651 (neighbour-root
  bleed), per plan Risk 1 mitigation; perfectionism is M7.
- **Follow-up (non-blocking) — Soloist D8 divergence:** sheet art (tall scythe
  warrior) governs over CONSISTENCY_AUDIT N2 (squat-bulbous). Knowledge/audit
  entry owed for M6-001 (impl-report open issue). Not this story's scope.

### Diff review vs ACs and decisions

- **AC 1:** 5 new enemy PNGs + `.import` on disk; cinderling/husk byte-stable
  (`git diff --exit-code` = 0, re-verified at step 7). 96×96 pinned via IHDR in
  SpriteCoverageTests. ✓
- **AC 2:** 20 frame PNGs (5 frames × s0–s3) + `.import`; count pinned by
  `FrameSprites_PinTwentyFramePngs`. cut.py region table is grid-derived with
  the eyeball-tightened boxes recorded in the worklog; the 5 committed M1-004
  boxes are untouched (byte-stable). ✓
- **AC 3:** SpriteTextures.cs D5 fallback (frame miss at stage>0 →
  `PathForFrame(id, 0)` retry, warn via `SpriteWarnLog` shim →
  `Godot.GD.PushWarning`, caches under the requested key per the D5
  cache-poisoning rule); OrganismViewNode.GrowthStage is a change-detecting
  property with `ApplySprite()` re-pick (CorpsePileViewNode.Members mirror,
  `_ready` guard for the pre-AddChild initializer fire, placeholder quad
  preserved per M0-003 bug-1); SyncViews assigns GrowthStage every sync via the
  sanctioned `(OrganismViewNode)view.Node` cast. Runtime fallback proven by TC-05
  (bulb_s2 moved aside → verbatim `WARNING: sprite fallback: bulb s2 missing → s0`). ✓
- **AC 4:** SpriteCoverageTests walks canonical data/enemies.json (8 ids minus
  pinned `{siege_bellow}` with the D4 comment) + frames.json 5×s0–s3 through
  SpriteRegistry; DataDrivenWalk 1/1 green (TC-03). ✓
- **AC 5:** `--sprite-qa` Boot hook (7 wave-reachable enemies at heartwood vents
  (12,0)/(23,8), bulb planted via the real mapper seam at (11,8),
  `Compost.Grant(20)` + 2× `FeedOrganism` at the fertility.json per-stage amount
  = s2, literal pinned log line). GUI smoke TC-06 PASS with window-surface
  capture; mechanical gates verbatim. ✓
- **AC 6:** all green gates re-run at step 7 (see Verification). ✓
- **D1–D8:** all implemented as pinned (D1 cut.py extension incl. soloist sheet;
  D2 stem convention unchanged; D3 all 5 frames × 4 stages; D4 siege_bellow
  exception; D5 fallback + re-pick; D6 PNGs in res/sprites + committed .import;
  D7 `--sprite-qa` hook; D8 sheet-governs with the M6-001 follow-up noted).

### AGENTS.md boundaries

- `src/Bloomfall.Sim` diff empty — zero-Godot/determinism contracts untouched. ✓
- `data/` diff empty — numbers still live in data/; no SyncData needed (QA ran
  it for the GUI stale-assembly checklist anyway). ✓
- Determinism: cut.py double-run byte-identical (TC-08, 54 lines); no Rng
  streams touched; the `--sprite-qa` hook is fully deterministic (no RNG). ✓
- No `.tscn` changes (diff empty). No Godot API in Sim. `RunState` untouched.

## Verification

Step-7 re-runs (fresh, on the uncommitted tree = committed tree):

- `dotnet build BLOOMFALL.sln` — Build succeeded, **0 warnings, 0 errors**.
- `dotnet test tests/Bloomfall.Sim.Tests` — **308 passed, 0 failed**.
- `dotnet test tests/Bloomfall.Game.Tests` — **120 passed, 0 failed**
  (107 baseline + 13 new: SpriteCoverage 5, SpriteWiring 4, SpriteQaHook 3,
  ViewSync +1).
- `dotnet test tests/Bloomfall.Tool.Tests` — **57 passed, 0 failed**.
- Godot smoke gate (diff touches src/Bloomfall.Game/** → active): independent
  step-7 headless boot — exit 143 (expected timeout-kill), **0** SCRIPT ERROR /
  Invalid set index / null instance / Cannot instantiate C#, `Bloomfall sim tick`
  present. Step 5 finish and QA TC-07 had already run both plain and `--sprite-qa`
  boots green on this identical uncommitted tree; the step-7 re-run confirms no
  churn. Log: /tmp/review-m3a005-smoke.log.
- Tracked-PNG byte-stability re-verified at step 7 (`git diff --exit-code` on
  res/sprites = 0).
- CI: `gh pr checks` recorded best-effort below — not awaited; the merge gate
  owns CI.

## Manual QA

- test-report.md verdict: **PASS** (10/10 cases, no bugs found).
- Evidence spot-check: every PASS case has a linked file under
  `PROGRESS/shared/M3a-005-sprite-coverage-complete/evidence/` (TC-01…TC-10;
  TC-06 has log + 3 captures + 6 crops; TC-08 has both sha1 runs; TC-10 montage).
  Skeleton gap: TC-06.movie.avi is a 332-byte stub (dropped movie-maker
  fallback) — noted above, real evidence is the PNG captures.
- No `bugs/BUG-NN.md` reports — nothing to disposition.
- QA deviations (window-surface capture, TC-10 ordering, two TC-06 runs) are
  recorded in test-report.md and are improvements/allowed reorderings, not gate
  gaps.

## Commit

- `e36fc38` — `feat(game): sprite coverage — 7 enemies + 5 frames × 4 stages, stage-swap wiring (M3a-005-sprite-coverage-complete)` (95 files: Boot.cs, SpriteTextures.cs, ViewSyncNode.cs, cut.py, 4 test files, 27 PNG + 27 .import + 7 .uid, PROGRESS story dir incl. pipeline.json, PROGRESS/shared evidence, INDEX.md + story.md state transition).
- `PROGRESS/stories/M3a-007-25d-depth-pass/` left untracked (unrelated intake; its INDEX row already exists in main).
- This review.md + worklog entry follow in a docs commit on the same branch (M3a-004 precedent).

## PR

https://github.com/Dmytro-Kupchenko1/towers/pull/22 (base main). CI: recorded
best-effort via `gh pr checks` — see worklog; not awaited. Not merged (merge
gate owns CI).

## Escalation

None — APPROVED.