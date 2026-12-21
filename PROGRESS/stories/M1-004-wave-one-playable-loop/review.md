---
story-key: M1-004-wave-one-playable-loop
step: 6
subject: PROGRESS/stories/M1-004-wave-one-playable-loop/impl-report.md
subject-revision: 5174d22 + 16c294dd
produced-at: 2026-12-21 21:52
---

# Review: M1-004-wave-one-playable-loop

## Verdict: APPROVED

All acceptance criteria verified against the approved plans (story-evaluation
APPROVED, impl-plan-evaluation APPROVED). No BLOCKER/MAJOR findings. One MINOR
(warning hygiene in the story's own test file) fixed at review time; two NITs
documented below. PR opened for human review/merge.

## Findings

### BLOCKER

None.

### MAJOR

None.

### MINOR

1. **impl-report "0 warnings" claim false for the story's own code** — a clean
   full rebuild (`--no-incremental`) showed 7 warnings: 5 × xUnit2013 in
   `tests/Bloomfall.Game.Tests/ViewSyncEntityTests.cs` (new in this branch,
   despite commit a7659ef claiming "xUnit warning cleanup") + 2 × CS8600 in
   `src/Bloomfall.Sim/Core/Sim.cs` (pre-existing on main; the branch touches no
   Sim files per AC 9, so out of scope here). **Fixed at review time**
   (commit `39ac0cf`: `Assert.Equal(1, …Count)` → `Assert.Single`,
   `Assert.Equal(0, …Count)` → `Assert.Empty`); rebuild after fix: 0 errors,
   only the 2 pre-existing Sim.cs CS8600 remain; Game tests still 37/37.

### NIT

1. impl-report says "12 commits"; the branch carried 13 from base `19c7989`
   (the a9711d7 docs commit was uncounted). Cosmetic.
2. Working tree had an editor-induced whitespace-only conversion of
   `src/Bloomfall.Game/View/EnemyView.cs` (4 spaces → tabs, inconsistent with
   the repo's uniform 4-space style). Reverted to the committed version before
   the review commit; no content change.

## Verification

Re-run at review time (2026-12-21 ~21:45, branch HEAD 5174d22 + review commits):

- `dotnet build BLOOMFALL.sln` — **0 errors**; after the MINOR-1 fix, only 2
  pre-existing CS8600 warnings in Sim.cs (untouched by this branch).
- `dotnet test tests/Bloomfall.Sim.Tests` — **134/134 passed** (net8.0).
- `dotnet test tests/Bloomfall.Game.Tests` — **37/37 passed** (net10.0).
- `dotnet test tests/Bloomfall.Tool.Tests` — **56/56 passed** (net8.0).
- Headless smoke gate (diff touches `src/Bloomfall.Game/**`): SyncData →
  `dotnet build src/Bloomfall.Game` → Godot 4.8 headless run, killed at 12 s
  (exit 143, accepted equivalent of 124): **11 × `Bloomfall sim tick`** lines,
  **0 ×** `SCRIPT ERROR` / `Invalid set index` / `null instance` /
  `Cannot instantiate C# script`, boot line `phase=Combat` (kickoff live).
  No `*.tscn` changes in the branch (view nodes are code-built) — nothing to
  eyeball there.
- **AC 9 hard constraint**: `git diff --stat main...HEAD -- src/Bloomfall.Sim
  data` is **empty** — zero sim/data changes. Bloomfall.Sim stays net8.0 with
  zero Godot references (grep finds Godot only in comments).
- **AC 4 sprites**: all 5 PNGs committed
  (`src/Bloomfall.Game/res/sprites/frames/{bulb_s0,stalk_s0,maw_s0}.png`,
  `enemies/{cinderling,husk}.png`). `tools/sprite_cut/cut.py` re-run by the
  reviewer: exit 0, **byte-identical sha256** for all 5 outputs — deterministic
  as claimed.
- Conventions: no unseeded `System.Random` in sim/game code; `.godot/` not
  committed; data-driven numbers (wave schedule parsed from
  `data/waves/heartwood.json`, not hardcoded — Boot's `150` fallback is
  documented as a pin).
- Approved deviations confirmed present: Risk-3 Boot-side kickoff
  (`Phase = Combat; Wave = 1` in `Boot._Ready`), D3 one-shot
  `GrantWaveReward(1)` via pure `WaveRewardGate` (+30 Sap, HUD hint),
  D4 96×96 bottom-center sprite cells, TDD deviation cycles 8–10 documented
  per M1-003 knowledge #6.
- Wave-1 empirical pins (spawns [1,30,60,90,120,150]; kills (100,(12,5)),
  (160,(12,6)), (215,(12,7)), (276,(12,7)); leaks (249,2), (309,2); piles
  (12,5)×1 age 4.0 + (12,7)×3 age 64/60; SapLevel 96; wallet 40; organisms 2;
  projectiles empty) are pinned in `WaveOneLoopTests` and green.
- Knowledge entry `PROGRESS/knowledge/2026-12-m1-004-wave-one-playable-loop.md`:
  `verified-on: 2026-12-21` present; D1 art-pipeline decision (billboard
  sprites via `SpriteRegistry` static `res://` paths + guarded load) recorded
  as items 1–2.
- `gh pr checks https://github.com/Dmytro-Kupchenko1/towers/pull/9` — run once
  after PR creation (best effort per dispatch): `build-test` **pass** (24 s),
  `data-sync` **pass** (13 s), `godot-boot` **pending** at check time. The
  godot-boot result is not a merge gate for this review; if it fails post-merge
  the orchestrator should re-run the headless smoke locally.

## Commit

- `39ac0cf` — `test(game): xUnit2013 cleanup — Assert.Single/Empty in
  ViewSyncEntityTests (M1-004-wave-one-playable-loop)` (review MINOR-1 fix).
- `f256040` — `chore(sdlc): M1-004 board state → code review + Godot
  .uid/.import artifacts (M1-004-wave-one-playable-loop)` (orchestrator's
  INDEX.md/story.md transition; 6 new `.cs.uid` + 5 sprite `.png.import`
  files per repo convention).
- This review.md lands as a follow-up docs commit on the same branch.
- Branch: `sdlc/M1-004-wave-one-playable-loop`, base `19c7989` (main at dispatch
  time; main has since advanced with M1-003 merge — PR diffs against current
  main).

## PR

https://github.com/Dmytro-Kupchenko1/towers/pull/9 (base `main`, head
`sdlc/M1-004-wave-one-playable-loop`; not merged — human reviews/merges).

## Escalation

None — no human decision required. Story state transition (`code review` →
done) is the orchestrator's via `storyboard set` after PR merge.